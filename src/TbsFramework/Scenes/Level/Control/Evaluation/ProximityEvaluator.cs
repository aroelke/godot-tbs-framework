using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TbsFramework.Scenes.Level.Control.Evaluation;

public abstract partial class ProximityEvaluator : ActionEvaluator
{
    [Export] public bool MoveCloser = true;

    [Export] public DistanceStrategy EvaluationStrategy = DistanceStrategy.ManhattanDistance;

    public abstract IEnumerable<Vector2I> GetTargetCells(SimulatedAction action);

    public override double Evaluate(SimulatedAction action)
    {
        IEnumerable<Vector2I> cells = GetTargetCells(action);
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
}