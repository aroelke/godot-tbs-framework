using System.Collections.Generic;
using Godot;
using TbsFramework.Scenes.Data;

namespace TbsFramework.Demo;

[GlobalClass, Tool]
public partial class DemoPersistentStatus : PersistentUnitStatus
{
    public static DemoPersistentStatus GetStats(UnitData unit) => (DemoPersistentStatus)unit.PersistentStatus;

    /// <summary>Max health stat. Determines the amount of damage a unit can take before being defeated.</summary>
    [Export] public int Health = 10;

    /// <summary>Temporary attack stat. Determines the amount of damage a unit deals whenn it attacks.</summary>
    [Export] public int Attack = 1;

    /// <summary>Temporary defense stat. Reduce damage taken from attacks.</summary>
    [Export] public int Defense = 0;

    /// <summary>Temporary healing stat. Determines amount of HP restored when supporting.</summary>
    [Export] public int Healing = 0;

    /// <summary>Temporary accuracy stat. Increases chance of hitting when attacking.</summary>
    [Export] public int Accuracy = 100;

    /// <summary>Temporary evasion stat. Decreases chance of being hit when attacking.</summary>
    [Export] public int Evasion = 0;

    /// <summary>Temporary agility stat. When higher than an enemy's, allows for a follow-up attack in combat.</summary>
    [Export] public int Agility = 1;

    /// <summary>Movement range.</summary>
    [Export] public int Move = 5;

    /// <summary>Distance at which the unit can attack an enemy.</summary>
    /// <remarks>Don't directly change the values of the array elements, as this won't raise <see cref="DemoValuesChanged"/>.</remarks>
    [Export] public int[] AttackRange = [1];

    /// <summary>Distance at which the unit can support an enemy.</summary>
    /// <remarks>Don't directly change the values of the array elements, as this won't raise <see cref="DemoValuesChanged"/>.</remarks>
    [Export] public int[] SupportRange = [];

    /// <summary>Cost modifiers to move onto different types of terrain.</summary>
    /// <remark>Don't directly change the value of the dictionary elements, as this won't raise <see cref="DemoValuesChanged"/>.</remarks>
    [Export] public Godot.Collections.Dictionary<Terrain, int> TerrainCostModifiers = [];

    public override int MoveDistance => Move;
    public override Variant GetFullStatusValue(UnitData unit, StringName property) => unit.PersistentStatus.Get(property);
    public override int GetTerrainCostModifier(Terrain terrain) => TerrainCostModifiers.GetValueOrDefault(terrain, 0);
}