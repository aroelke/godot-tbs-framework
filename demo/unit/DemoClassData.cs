using System.Collections.Generic;
using Godot;
using TbsFramework.Scenes.Data;

namespace TbsFramework.Demo;

[GlobalClass, Tool]
public partial class DemoClassData : UnitStatus
{
    public override int MoveDistance => 0;

    [Export] public Godot.Collections.Dictionary<Terrain, int> TerrainCostModifiers = [];

    public override int GetTerrainCostModifier(Terrain terrain) => TerrainCostModifiers.GetValueOrDefault(terrain, 0);

    // Intentionally left unimplemented because class data is never copied
    public override UnitStatus Clone() => throw new System.NotImplementedException();
}