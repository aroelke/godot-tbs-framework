using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TbsFramework.Extensions;
using TbsFramework.Scenes.Level.Control;
using TbsFramework.Properties;
using TbsFramework.Scenes.Rendering;
using TbsFramework.Scenes.Level.Control.Evaluation;

namespace TbsFramework.Scenes.Data;

/// <summary>Data structure tracking information about a unit on the map.</summary>
public class UnitData : GridObjectData
{
    /// <summary>Signals that the unit has become active or inactive.</summary>
    public event Action<bool> AvailabilityUpdated;
    /// <summary>Signals that the unit's faction has been changed.</summary>
    public event PropertyChangedEventHandler<Faction> FactionUpdated;
    /// <summary>Signals that the unit's class has been changed.</summary>
    public event PropertyChangedEventHandler<Class> ClassUpdated;

    private bool _active = true;
    private Faction _faction = null;
    private Class _class = null;
    private PersistentUnitStatus _persistent = null;
    private TransientUnitStatus _transient = null;

    private void Initialize()
    {
        CellChanged += (from, to) => {
            if ((Grid?.Occupants.TryGetValue(to, out UnitData occupant) ?? false) && occupant != this)
                throw new ArgumentException($"Cell {to} is already occupied");
            if (Grid is not null)
            {
                Grid.Occupants.Remove(from);
                Grid.Occupants[to] = this;
            }
        };
        GridChanged += (from, to) => {
            from?.Occupants.Remove(Cell);
            if (to is not null)
            {
                Cell = to.Clamp(Cell);
                to.Occupants[Cell] = this;
            }
        };
    }

    /// <summary>Whether or not the unit is available to act.</summary>
    public bool Active
    {
        get => _active;
        set
        {
            if (_active != value)
            {
                _active = value;
                if (AvailabilityUpdated is not null)
                    AvailabilityUpdated(_active);
            }
        }
    }

    /// <summary>Faction this unit belongs to.</summary>
    public Faction Faction
    {
        get => _faction;
        set
        {
            if (_faction != value)
            {
                Faction old = _faction;
                _faction = value;
                if (FactionUpdated is not null)
                    FactionUpdated(old, _faction);
            }
        }
    }

    /// <summary>Class this unit has.</summary>
    public Class Class
    {
        get => _class;
        set
        {
            if (_class != value)
            {
                Class old = _class;
                _class = value;
                if (ClassUpdated is not null)
                    ClassUpdated(old, _class);
            }
        }
    }

    /// <summary>
    /// Persistent part of this unit's status which is shared among all copies of this unit created by <see cref="Clone"/>
    /// Can only be assigned once and never to <c>null</c>.
    /// </summary>
    public PersistentUnitStatus PersistentStatus
    {
        get => _persistent;
        set
        {
            if (_persistent is not null)
                throw new InvalidOperationException("Persistent status can only be set once");
            ArgumentNullException.ThrowIfNull(value);
            _persistent = value;
        }
    }

    /// <summary>
    /// Transient part of this unit's status which is duplicated whenever <see cref="Clone"/> is called. Can only be assigned
    /// once and never to <c>null</c>. Make sure it is a unique reference not shared by any other unit or duplicates created
    /// by <see cref="AIController"/> evaluation may not behave properly.
    /// </summary>
    public TransientUnitStatus TransientStatus
    {
        get => _transient;
        set
        {
            if (_transient is not null)
                throw new InvalidOperationException("Transient status can only be set once");
            ArgumentNullException.ThrowIfNull(value);
            _transient = value;
        }
    }

    /// <summary>The unit's behavior if CPU-controlled. Ignored for player-controlled units.</summary>
    public Behavior Behavior = null;

    /// <summary>
    /// Special movement range for this unit. How this is combined with those specified by status and
    /// class is up to the implementor of <see cref="PersistentUnitStatus"/>.
    /// </summary>
    public int Move = -1;

    /// <summary>
    /// Special costs to move onto certain types of terrain for this unit. How this is combined with
    /// class and status terrain costs is up to the implementor of <see cref="PersistentUnitStatus"/>.
    /// </summary>
    public Dictionary<Terrain, int> TerrainCosts = [];

    /// <summary>Reference to the <see cref="Unit"/> rendering the unit's state on the map.</summary>
    public Unit Renderer = null;

    /// <summary>Represents the identity of this unit. See <see cref="DataIdentity{T}"/>.</summary>
    public UnitIdentity Identity = null;

    public UnitData() : base() => Initialize();

    private UnitData(UnitData original) : base(original)
    {
        _active = original._active;
        _faction = original._faction;
        _class = original._class;
        _persistent = original._persistent;
        _transient = (TransientUnitStatus)original._transient.Clone();
        Behavior = original.Behavior;

        Initialize();

        Renderer = original.Renderer;
        Identity = original.Identity;
    }

    /// <summary>Compute the movement cost for this unit to move into a cell.</summary>
    /// <param name="cell">Cell to get the movement cost for.</param>
    /// <returns>The movement cost for this unit to move into <paramref name="cell"/></returns>
    public int CellCost(Vector2I cell) => PersistentStatus.GetCellCost(cell, this);

    /// <summary>
    /// Calculate the total movement cost of a list of cells on the unit's grid. If the list of cells starts with this unit's cell, the cost of that
    /// cell is ignored.
    /// </summary>
    /// </remarks>The cells do not have to be adjacent or start with this unit's cell.</summary>
    public int PathCost(IReadOnlyList<Vector2I> path) => path.Count switch {
        0 => 0,
        1 => path[0] == Cell ? 0 : CellCost(path[0]),
        _ => (path[0] == Cell ? path.TakeLast(path.Count - 1) : path).Sum(CellCost)
    };

    /// <summary>
    /// If the total cost of <paramref name="path"/> is greater than this unit's movement range, create a new path within the same set of cells representing the shortest
    /// path between the starting and ending cells of <paramref name="path"/>.
    /// </summary>
    /// <remarks><b>Note</b>: if the shortest path is still too costly, it's still returned.</remarks>
    public Path ClampPath(Path path) => PathCost(path) > _persistent.GetFullMoveDistance(this) ? path.Clear().Add(path[0]).Add(path[^1]) : path;

    /// <returns><c>true</c> if this unit can move into or through <paramref name="cell"/>, and <c>false</c> otherwise.</returns>
    public bool IsCellTraversable(Vector2I cell) => !Grid.Occupants.TryGetValue(cell, out UnitData unit) || unit.Faction.AlliedTo(Faction);

    /// <returns>The set of cells this unit can move into or through based on terrain and its movement stat.</returns>
    public IEnumerable<Vector2I> GetTraversableCells()
    {
        int move = PersistentStatus.GetFullMoveDistance(this);
        int max = 2*(move + 1)*(move + 1) - 2*move - 1;

        Dictionary<Vector2I, int> cells = new(max) {{ Cell, 0 }};
        Queue<Vector2I> potential = new(max);

        potential.Enqueue(Cell);
        while (potential.Count > 0)
        {
            Vector2I current = potential.Dequeue();

            foreach (Vector2I neighbor in Grid.GetNeighbors(current))
            {
                int cost = cells[current] + CellCost(neighbor);
                if ((!cells.TryGetValue(neighbor, out int c) || c > cost) && IsCellTraversable(neighbor) && cost <= move) // cost to get to cell is within range
                {
                    cells[neighbor] = cost;
                    potential.Enqueue(neighbor);
                }
            }
        }

        return cells.Keys;
    }

    /// <returns>A copy of this unit, except it maintains the same references to its faction, class, stats, and behavior.</returns>
    public UnitData Clone() => new(this);
}