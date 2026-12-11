using System.Collections.Generic;
using Godot;
using TbsFramework.Scenes.Rendering;

namespace TbsFramework.Scenes.Level.Control.Evaluation;

public partial class RegionProximityEvaluator : ProximityEvaluator
{
    [Export] public StringName RegionName = "";

    public override IEnumerable<Vector2I> GetTargetCells(SimulatedAction action) => action.Result.Regions.GetValueOrDefault(RegionName, []);

    public override void _ValidateProperty(Godot.Collections.Dictionary property)
    {
        base._ValidateProperty(property);
        if (Engine.IsEditorHint() && property["name"].AsStringName() == PropertyName.RegionName)
            HighlightedRegion.AddRegionsToProperty(property);
    }
}