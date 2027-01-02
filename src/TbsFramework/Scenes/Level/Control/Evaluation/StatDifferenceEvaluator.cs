using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TbsFramework.Scenes.Data;
using TbsFramework.Scenes.Level.Conditions;

namespace TbsFramework.Scenes.Level.Control.Evaluation;

/// <summary>Evaluates a grid based on the total health lost by a collection of units.</summary>
[GlobalClass, Tool]
public partial class StatDifferenceEvaluator : ActionEvaluator
{
    /// <summary>Name of the property of both transient and persistent statuses to compare with.</summary>
    [Export] public StringName Property = "";

    /// <summary>Units to count health difference for.</summary>
    [Export] public UnitFilter Included = null;

    /// <summary>Indicates whether or not units that are allies or enemies of the acting unit should be counted.</summary>
    [Export] public AllianceUnitFilter Allied = null;

    /// <summary>
    /// Exclude units whose transient values of the compare property are below this number. Note that this value
    /// is inclusive.
    /// </summary>
    [Export] public double MinimumIncluded = double.NegativeInfinity;

    /// <summary>
    /// Exclude untis whose transient values of the compare property are above this number. Note that this value
    /// is inclusive.
    /// </summary>
    [Export] public double MaximumIncluded = double.PositiveInfinity;

    /// <summary>
    /// Only count a number of units with the most health lost. If there are fewer than that many units in the group,
    /// count all of them.
    /// </summary>
    [Export(PropertyHint.Range, "0,5,1,or_greater")] public int TakeLargest = 0;

    /// <summary>If there are no units in the included group, use this value to evaluate the grid. Should be between 0 and 1.</summary>
    [Export(PropertyHint.Range, "0,1,0.01")] public double NoUnitsValue = 0;

    public override double Evaluate(SimulatedAction action)
    {
        bool IsIncluded(UnitData u)
        {
            double value = u.TransientStatus.Get(Property).AsDouble();
            if (value < MinimumIncluded || value > MaximumIncluded)
                return false;
            if (Included?.IsIncluded(u) ?? false)
                return true;
            if (Allied?.IsIncluded(action.Actor, u) ?? false)
                return true;
            return false;
        }

        // Units could be removed for reasons other than being defeated, so make sure to only try to include ones that are defeated
        IEnumerable<UnitData> included = [..action.Result.Occupants.Values, ..action.Result.Removed.Where((u) => !u.TransientStatus.IsHealthy())];
        included = included.Where(IsIncluded);

        if (!included.Any())
            return NoUnitsValue;
        else
        {
            if (TakeLargest > 0 && included.Count() > TakeLargest)
                included = included.OrderByDescending((u) => u.PersistentStatus.GetFullStatusValue(u, Property).AsDouble() - u.TransientStatus.Get(Property).AsDouble()).Take(TakeLargest);
            double value = included.Sum((u) => u.PersistentStatus.GetFullStatusValue(u, Property).AsDouble() - u.TransientStatus.Get(Property).AsDouble())/included.Sum((u) => u.PersistentStatus.GetFullStatusValue(u, Property).AsDouble());
            return value;
        }
    }
}