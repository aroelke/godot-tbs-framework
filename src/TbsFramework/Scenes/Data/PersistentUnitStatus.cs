using System.Collections.Generic;
using Godot;
using TbsFramework.Scenes.Level.Control;
using TbsFramework.Scenes.Rendering;

namespace TbsFramework.Scenes.Data;

/// <summary>
/// Represents the component of a unit's status that generally remains unchanged by interactions between
/// units. More specifically, it will not be copied during action evaluation by <see cref="AIController"/>.
/// </summary>
[GlobalClass, Tool]
public abstract partial class PersistentUnitStatus : UnitStatus
{
    /// <summary>Unique string that allows for referring to a unit in-game across copies made.</summary>
    /// <remarks>
    /// Using a reference to a resource saved to disk is cumbersome and doesn't work in the case of status
    /// resources because they get cloned during <see cref="Unit"/> initialization to ensure uniqueness
    /// (see <see cref="Clone"/>).
    /// </remarks>
    [Export] public StringName Name = "";

    public virtual Variant GetFullStatusValue(UnitData unit, StringName property) => unit.PersistentStatus.Get(property).AsDouble() + unit.Class.ClassData.Get(property).AsDouble();

    /// <summary>
    /// Compute the final movement range a unit has based on all of its stats, status, class data, and
    /// special movement value.
    /// </summary>
    /// <param name="unit">Unit whose move range is to be calculated.</param>
    /// <returns>The total cost of cells <paramref name="unit"/> can move through.</returns>
    public virtual int GetFullMoveDistance(UnitData unit) => unit.Move >= 0 ? unit.Move : MoveDistance + (unit.Class.ClassData?.MoveDistance ?? 0) + unit.TransientStatus.MoveDistance;

    /// <summary>Compute the total cost for a unit to move into a cell.</summary>
    /// <param name="cell">Cell to move into.</param>
    /// <param name="unit">Unit to compute the cost for.</param>
    /// <returns>The total cost for <paramref name="unit"/> to move into <paramref name="cell"/>.</returns>
    public virtual int GetCellCost(Vector2I cell, UnitData unit)
    {
        Terrain terrain = unit.Grid.Terrain.TryGetValue(cell, out Terrain t) ? t : unit.Grid.DefaultTerrain;
        return unit.TerrainCosts.GetValueOrDefault(terrain, terrain.Cost + GetTerrainCostModifier(terrain) + (unit.Class.ClassData?.GetTerrainCostModifier(terrain) ?? 0) + unit.TransientStatus.GetTerrainCostModifier(terrain));
    }

    /// <inheritdoc/>
    /// <remarks>
    /// <para>Note that this method is only ever called once, in <see cref="Unit._Ready"/>, to ensure that each unit has a unique status resource.
    /// Copies made using <see cref="UnitData.Clone"/> will all share the same one.</para>
    /// <para>This method has a default implementation using <see cref="Resource.DuplicateDeep"/>, but it is recommended to override it
    /// for reliability and performance.</para>
    /// </remarks>
    public override UnitStatus Clone() => (UnitStatus)DuplicateDeep(DeepDuplicateMode.All);
}