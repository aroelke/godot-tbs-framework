using System.Collections.Generic;
using System.Linq;
using Godot;
using TbsFramework.Scenes.Rendering;

namespace TbsFramework.Scenes.Level.Control.Evaluation;

public partial class RegionProximityEvaluator : ActionEvaluator
{
    [Export] public StringName RegionName = "";

    [Export] public bool MoveCloser = true;

    [Export] public DistanceStrategy EvaluationStrategy = DistanceStrategy.ManhattanDistance;

    public override double Evaluate(SimulatedAction action)
    {
        IEnumerable<Vector2I> cells = action.Result.Regions.GetValueOrDefault(RegionName, []);
        if (!cells.Any())
            return 0;
        else
        {
            Vector2I destination = action.Traversed[^1];
            int cost = cells.Min((c) => EvaluationStrategy.GetCost(destination, c, action.Result.AllCells, action.Actor));
            if (MoveCloser)
                return cost == 0 ? 1 : 1.0/cost;
            else
                return cost == 0 ? 0 : 1 - 1.0/cost;
        }
    }

    public override void _ValidateProperty(Godot.Collections.Dictionary property)
    {
        base._ValidateProperty(property);
        if (Engine.IsEditorHint() && property["name"].AsStringName() == PropertyName.RegionName)
            HighlightedRegion.AddRegionsToProperty(property);
    }
}