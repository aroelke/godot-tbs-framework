using System.Collections.Generic;
using Godot;
using TbsFramework.Scenes.Rendering;

namespace TbsFramework.Scenes.Level.Control.Evaluation;

/// <summary>Evaluates an action based on the actor's proximity to the closest among a set of cells in a defined region on the map.</summary>
[GlobalClass, Tool]
public partial class RegionProximityEvaluator : ProximityEvaluator
{
    /// <summary>Name of the region to use for evaluation.</summary>
    [Export] public StringName RegionName = "";

    public override IEnumerable<Vector2I> GetTargetCells(SimulatedAction action) => action.Result.Regions.GetValueOrDefault(RegionName, []);

    public override void _ValidateProperty(Godot.Collections.Dictionary property)
    {
        base._ValidateProperty(property);
        if (Engine.IsEditorHint() && property["name"].AsStringName() == PropertyName.RegionName)
            HighlightedRegion.AddRegionsToProperty(property);
    }
}