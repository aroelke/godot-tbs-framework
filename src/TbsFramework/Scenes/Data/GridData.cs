using System.Collections.Generic;
using System.Linq;
using Godot;
using TbsFramework.Collections;
using TbsFramework.Properties;
using TbsFramework.Scenes.Level.Conditions;
using TbsFramework.Scenes.Level.Control;
using TbsFramework.Scenes.Level.Control.Evaluation;

namespace TbsFramework.Scenes.Data;

/// <summary>Data structure for tracking information about the map and the objects on it.</summary>
public class GridData
{
    public static readonly Vector2I InvalidCell = -Vector2I.One;

    /// <summary>Handler for changes in a cell's terrain.</summary>
    /// <param name="cell">Cell where the terrain was changed.</param>
    /// <param name="old">Terrain before the change.</param>
    /// <param name="new">Terrain after the change.</param>
    public delegate void TerrainUpdatedEventHandler(Vector2I cell, Terrain old, Terrain @new);

    private readonly ObservableProperty<Vector2I> _size = new(Vector2I.One);
    private readonly ObservableDictionary<Vector2I, Terrain> _terrain = [];
    private readonly ObservableDictionary<Vector2I, UnitData> _occupants = [];
    private readonly HashSet<UnitData> _removed = [];
    private RectangleSet _all = null;

    private GridData(GridData original) : this()
    {
        _size = original._size;
        _all = original._all;
        DefaultTerrain = original.DefaultTerrain;
        foreach ((Vector2I cell, Terrain terrain) in original.Terrain)
            _terrain[cell] = terrain;
        foreach ((Vector2I cell, UnitData occupant) in original._occupants)
        {
            _occupants[cell] = occupant.Clone();
            _occupants[cell].Grid = this;
        }
        _removed = [.. original._removed.Select((u) => u.Clone())];
        foreach ((StringName name, IEnumerable<Vector2I> region) in original.Regions)
            Regions[name] = region;
        Turn = original.Turn;
        SwitchedBehaviors = [.. original.SwitchedBehaviors];

        PerformedActions = [];
        foreach ((UnitData unit, Dictionary<UnitAction, int> actions) in original.PerformedActions)
        {
            if (!_occupants.TryGetValue(unit.Cell, out UnitData mine))
                mine = _removed.FirstOrDefault((u) => u.PersistentStatus.Name == unit.PersistentStatus.Name, unit.Clone());
            if (!PerformedActions.ContainsKey(mine))
                PerformedActions[mine] = [];
            foreach ((UnitAction action, int count) in actions)
                PerformedActions[mine][action] = count;
        }
    }

    /// <summary>
    /// Signals that the grid's size has been updated. If the grid shrinks, <see cref="GridObjectData"/>s that are now outside the grid
    /// are not moved. The handler should handle that.
    /// </summary>
    public event PropertyChangedEventHandler<Vector2I> SizeUpdated
    {
        add    => _size.ValueChanged += value;
        remove => _size.ValueChanged -= value;
    }

    /// <summary>Signals that the terrain of a cell has been changed.</summary>
    public event TerrainUpdatedEventHandler TerrainUpdated;

    /// <summary>Size of the grid in cells.</summary>
    public Vector2I Size
    {
        get => _size.Value;
        set => _size.Value = value;
    }

    /// <summary>
    /// Linear collection of all valid cell indices in this grid. Typically <see cref="Contains"/> should be used to check if an index is valid; this is
    /// mainly used for <see cref="Path"/> to be usable for computing paths independently of unit traversal range.
    /// </summary>
    public IEnumerable<Vector2I> AllCells => _all ??= new(new(Vector2I.Zero, _size));

    /// <summary>Terrain of the grid cells. This array is sparse, so only cells whose terrain isn't <see cref="DefaultTerrain"/> are present.</summary>
    public IDictionary<Vector2I, Terrain> Terrain => _terrain;

    /// <summary>Terrain to use for cells not present in <see cref="Terrain"/>.</summary>
    public Terrain DefaultTerrain = new();

    /// <summary>Objects occupying the grid. Only one object tracked by this can be in a grid cell at a time.</summary>
    public IDictionary<Vector2I, UnitData> Occupants => _occupants;

    // Set of units that have been removed from the grid, presumably because they've been defeated.
    public IReadOnlySet<UnitData> Removed => _removed;

    /// <summary>Regions that have been marked on the map. They don't have to be visible.</summary>
    public readonly ObservableDictionary<StringName, IEnumerable<Vector2I>> Regions = [];

    /// <summary>Indicates the current turn for this grid.</summary>
    public int Turn = 1;

    /// <summary>List of non-reverting conditional behaviors that have switched for this grid.</summary>
    public readonly HashSet<ConditionalBehavior> SwitchedBehaviors = [];

    /// <summary>Tracker for actions that have been performed by individual units.</summary>
    public readonly Dictionary<UnitData, Dictionary<UnitAction, int>> PerformedActions = [];

    public GridData()
    {
        _size.ValueChanged += (_, _) => _all = null;
        _occupants.ItemsAdded += (items) => _removed.ExceptWith(items.Select((i) => i.Value));
        _occupants.ItemsRemoved += (items) => _removed.UnionWith(items.Select((i) => i.Value));
        _terrain.ItemsAdded += (items) => {
            if (TerrainUpdated is not null)
                foreach ((Vector2I cell, Terrain terrain) in items)
                    TerrainUpdated(cell, DefaultTerrain, terrain);
        };
        _terrain.ItemsRemoved += (items) => {
            if (TerrainUpdated is not null)
                foreach ((Vector2I cell, Terrain removed) in items)
                    TerrainUpdated(cell, removed, DefaultTerrain);
        };
        _terrain.ItemReplaced += (cell, old, @new) => { if (TerrainUpdated is not null) TerrainUpdated(cell, old, @new); };
    }

    /// <returns><c>true</c> if <paramref name="cell"/> is inside the grid bounds, and <c>false</c> otherwise.</returns>
    public bool Contains(Vector2I cell) => cell.X >= 0 && cell.X < Size.X && cell.Y >= 0 && cell.Y < Size.Y;

    /// <summary>Clamp a cell value to be within the grid bounds.</summary>
    public Vector2I Clamp(Vector2I cell) => cell.Clamp(Vector2I.Zero, Size - Vector2I.One);

    /// <returns>A collection containing the indices of all cells within grid bounds that are exactly the the given distance from a center cell.</returns>
    public IEnumerable<Vector2I> GetCellsAtDistance(Vector2I center, int distance)
    {
        HashSet<Vector2I> cells = [];
        for (int i = 0; i < distance; i++)
        {
            Vector2I target;
            if (Contains(target = center + new Vector2I(-distance + i, -i)))
                cells.Add(target);
            if (Contains(target = center + new Vector2I(i, -distance + i)))
                cells.Add(target);
            if (Contains(target = center + new Vector2I(distance - i, i)))
                cells.Add(target);
            if (Contains(target = center + new Vector2I(-i, distance - i)))
                cells.Add(target);
        }
        return cells;
    }

    /// <returns>A collection containing the indices of all cells adjacent to a given cell.</returns>
    public IEnumerable<Vector2I> GetNeighbors(Vector2I cell) => GetCellsAtDistance(cell, 1);

    /// <returns>A collection containing the indices of all cells within grid bounds at each distance from a center cell.</returns>
    public IEnumerable<Vector2I> GetCellsInRange(Vector2I center, IEnumerable<int> distances) => distances.SelectMany((r) => GetCellsAtDistance(center, r)).ToHashSet();

    /// <summary>Log an action performed by a unit.</summary>
    /// <param name="action">Action that was performed.</param>
    /// <param name="actor">Unit that performed the action.</param>
    /// <param name="amount">Amount of times the action was performed (normally 1).</param>
    public void AddPerformedAction(UnitAction action, UnitData actor, int amount = 1)
    {
        if (!PerformedActions.ContainsKey(actor))
            PerformedActions[actor] = [];
        PerformedActions[actor][action] = PerformedActions[actor].GetValueOrDefault(action, 0) + amount;
    }

    /// <summary>Get the collective number of times each action was performed by a set of units.</summary>
    /// <param name="units">Units to count actions for.</param>
    /// <returns>A dictionary containing the actions that were performed and the number of times the specified units performed them.</returns>
    public Dictionary<UnitAction, int> GetPerformedActions(UnitFilter units)
    {
        Dictionary<UnitAction, int> performed = [];
        foreach ((UnitData unit, Dictionary<UnitAction, int> actions) in PerformedActions)
            if (units.IsIncluded(unit))
                foreach ((UnitAction action, int count) in actions)
                    performed[action] = performed.GetValueOrDefault(action, 0) + count;
        return performed;
    }

    /// <summary>Compute the total number of times an action was performed.</summary>
    /// <param name="action">Action to track.</param>
    /// <returns>The total number of times <paramref name="action"/> was performed by any unit.</returns>
    public int GetTotalPerformances(UnitAction action) => PerformedActions.Values.Sum((v) => v.GetValueOrDefault(action, 0));

    /// <returns>A new grid of the same size with copies of all of the objects and other structures on it.</returns>
    public GridData Clone() => new(this);
}