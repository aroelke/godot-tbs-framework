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
    public event Action<UnitStatus, UnitStatus> StatusUpdated;

    private bool _active = true;
    private Faction _faction = null;
    private Class _class = null;
    private PersistentUnitStatus _persistent = null;
    private TransientUnitStatus _transient = null;
    private UnitStatus _combined = null;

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

    private void OnPersistentStatusUpdated()
    {
        if (_persistent is not null && _transient is not null)
        {
            _transient.Clamp(_persistent);
            _combined = _persistent.GetFullStatus(_transient);
            if (StatusUpdated is not null)
                StatusUpdated(_persistent, _transient);
        }
    }

    private void OnTransientStatusUpdated()
    {
        if (_persistent is not null && _transient is not null)
        {
            _combined = _persistent.GetFullStatus(_transient);
            if (StatusUpdated is not null)
                StatusUpdated(_persistent, _transient);
        }
    }

    private void UpdateStatus(PersistentUnitStatus persistent, TransientUnitStatus transient)
    {
        if ((_persistent is not null && persistent is null) || (_transient is not null && transient is null))
            throw new ArgumentException("A unit's status can never be null after initialization");

        bool init = _persistent is null || _transient is null;
        bool perm = !ReferenceEquals(_persistent, persistent);
        bool tran = !ReferenceEquals(_transient, transient);
        if (perm)
        {
            if (_persistent is not null)
                _persistent.Changed -= OnPersistentStatusUpdated;
            _persistent = persistent;
            _persistent.Changed += OnPersistentStatusUpdated;
        }
        if (tran)
        {
            if (_transient is not null)
                _transient.Changed -= OnTransientStatusUpdated;
            _transient = transient;
            _transient.Changed += OnTransientStatusUpdated;
        }
        if (perm || tran)
        {
            if (_persistent is not null && _transient is not null)
            {
                if (init)
                    _transient.Initialize(_persistent);
                else
                    _transient.Clamp(_persistent);
                _combined = _persistent.GetFullStatus(_transient);
                if (StatusUpdated is not null)
                    StatusUpdated(_persistent, _transient);
            }
        }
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

    /// <summary>Persistent part of this unit's status which is shared among all copies of this unit created by <see cref="Clone"/>.</summary>
    public PersistentUnitStatus PersistentStatus
    {
        get => _persistent;
        set => UpdateStatus(value, _transient);
    }

    /// <summary>Transient part of this unit's status which is duplicated whenever <see cref="Clone"/> is called.</summary>
    public TransientUnitStatus TransientStatus
    {
        get => _transient;
        set => UpdateStatus(_persistent, value);
    }

    /// <summary>The unit's behavior if CPU-controlled. Leave <c>null</c> for player-controlled units.</summary>
    public Behavior Behavior = null;

    /// <summary>Additional costs to move onto certain types of terrain for this unit.</summary>
    public Dictionary<Terrain, int> UniqueTerrainModifiers = [];

    /// <summary>Reference to the <see cref="Unit"/> rendering the unit's state on the map.</summary>
    public Unit Renderer = null;

    /// <summary>Represents the identity of this unit. See <see cref="DataIdentity{T}"/>.</summary>
    public UnitIdentity Identity = null;

    /// <summary>This unit's full status derived from <see cref="PersistentStatus"/> and <see cref="TransientStatus"/>.</summary>
    public UnitStatus FullStatus => _combined;

    /// <summary>Total cost of cells this unit can move through derived from <see cref="PersistentStatus"/> and <see cref="TransientStatus"/>.</summary>
    public int MoveDistance => _combined.MoveDistance;

    public UnitData() : base() => Initialize();

    private UnitData(UnitData original) : base(original)
    {
        _active = original._active;
        _faction = original._faction;
        _class = original._class;
        _persistent = original._persistent;
        _persistent.Changed += OnPersistentStatusUpdated;
        _transient = original._transient.Clone();
        _transient.Changed += OnTransientStatusUpdated;
        _combined = _persistent.GetFullStatus(_transient);
        Behavior = original.Behavior;

        Initialize();

        Renderer = original.Renderer;
        Identity = original.Identity;
    }

    public int CellCost(Vector2I cell)
    {
        Terrain terrain = Grid.Terrain.TryGetValue(cell, out Terrain t) ? t : Grid.DefaultTerrain;
        return terrain.Cost +
            (Class.TerrainCostModifiers.TryGetValue(terrain, out int cc) ? cc : 0) +
            (UniqueTerrainModifiers.TryGetValue(terrain, out int uc) ? uc : 0) +
            _combined.GetTerrainCostModifier(terrain);
    }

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
    public Path ClampPath(Path path) => PathCost(path) > _combined.MoveDistance ? path.Clear().Add(path[0]).Add(path[^1]) : path;

    /// <returns><c>true</c> if this unit can move into or through <paramref name="cell"/>, and <c>false</c> otherwise.</returns>
    public bool IsCellTraversable(Vector2I cell) => !Grid.Occupants.TryGetValue(cell, out UnitData unit) || unit.Faction.AlliedTo(Faction);

    /// <returns>The set of cells this unit can move into or through based on terrain and its movement stat.</returns>
    public IEnumerable<Vector2I> GetTraversableCells()
    {
        int max = 2*(MoveDistance + 1)*(MoveDistance + 1) - 2*MoveDistance - 1;

        Dictionary<Vector2I, int> cells = new(max) {{ Cell, 0 }};
        Queue<Vector2I> potential = new(max);

        potential.Enqueue(Cell);
        while (potential.Count > 0)
        {
            Vector2I current = potential.Dequeue();

            foreach (Vector2I neighbor in Grid.GetNeighbors(current))
            {
                int cost = cells[current] + CellCost(neighbor);
                if ((!cells.TryGetValue(neighbor, out int c) || c > cost) && IsCellTraversable(neighbor) && cost <= MoveDistance) // cost to get to cell is within range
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