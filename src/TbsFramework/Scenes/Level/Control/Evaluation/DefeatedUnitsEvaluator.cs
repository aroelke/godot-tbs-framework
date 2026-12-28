using System.Linq;
using Godot;
using TbsFramework.Scenes.Data;
using TbsFramework.Scenes.Level.Conditions;

namespace TbsFramework.Scenes.Level.Control.Evaluation;

/// <summary>Evaluates actions based on the number of defeated units on the grid as the result of an action.</summary>
[GlobalClass, Tool]
public partial class DefeatedUnitsEvaluator : ActionEvaluator
{
    /// <summary>Units to include when counting defeated units.</summary>
    [Export] public UnitFilter Included = null;

    /// <summary>Indicates whether or not units that are allies or enemies of the acting unit should be counted.</summary>
    [Export] public AllianceUnitFilter Allied = null;

    public override double Evaluate(SimulatedAction action)
    {
        bool IsIncluded(UnitData u)
        {
            if (Included?.IsIncluded(u) ?? false)
                return true;
            if (Allied?.IsIncluded(action.Actor, u) ?? false)
                return true;
            return false;
        }
        double alive = action.Result.Occupants.Values.Count(IsIncluded);
        double dead = action.Result.Removed.Count((u) => IsIncluded(u) && !u.TransientStatus.IsHealthy()); // Units could be removed for other reasons
        return (dead > 0) ? dead/(alive + dead) : 0;
    }
}