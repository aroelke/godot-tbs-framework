using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TbsFramework.Scenes.Level.Control.Evaluation;

/// <summary>Evaluates an action based on the actor's proximity to the closest among some set of cells.</summary>
public abstract partial class ProximityEvaluator : ActionEvaluator
{
    /// <summary><c>true</c> if being closer to the closest unit in the group results in a high value or <c>false</c> if being further away does.</summary>
    [Export] public bool MoveCloser = true;

    /// <summary>Strategy to use to measure the distance to the closest unit in the group.</summary>
    [Export] public DistanceStrategy EvaluationStrategy = DistanceStrategy.ManhattanDistance;

    /// <summary>Get the target cells on the action's grid to evaluate proximity to.</summary>
    /// <param name="action">Action whose resulting grid is to be evaluated.</param>
    /// <returns>The set of cells on <paramref name="action"/>'s resulting grid to evaluate proximity to.</returns>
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
            cost++; // increment cost to prevent 0 and make sure it gets a value different from 1
            if (MoveCloser)
                return 1.0/cost;
            else
                return 1 - 1.0/cost;
        }
    }
}