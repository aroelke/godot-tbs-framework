using System.Collections.Generic;
using System.Linq;
using Godot;
using TbsFramework.Scenes.Data;
using TbsFramework.Scenes.Level.Conditions;

namespace TbsFramework.Scenes.Level.Control.Evaluation;

/// <summary>Evaluates an action based on the actor's proximity to the unit in a specified group that's closest to it.</summary>
[GlobalClass, Tool]
public partial class UnitProximityEvaluator : ProximityEvaluator
{
    private bool _allies = false, _enemies = false;

    /// <summary>Units to count proximity to.</summary>
    [Export] public UnitFilter Included = null;

    /// <summary>Indicates whether or not units that are allies or enemies of the acting unit should be counted.</summary>
    [Export] public AllianceUnitFilter Allied = null;

    public override IEnumerable<Vector2I> GetTargetCells(SimulatedAction action)
    {
        bool IsIncluded(UnitData u)
        {
            if (Included?.IsIncluded(u) ?? false)
                return true;
            if (Allied?.IsIncluded(action.Actor, u) ?? false)
                return true;
            return false;
        }
        return action.Result.Occupants.Values.Where((u) => u != action.Actor && u.TransientStatus.IsHealthy() && IsIncluded(u)).Select((u) => u.Cell);
    }

    public override void _ValidateProperty(Godot.Collections.Dictionary property)
    {
        base._ValidateProperty(property);
        if (property["name"].AsStringName() == PropertyName.Included && _allies && _enemies)
            property["usage"] = (int)PropertyUsageFlags.NoEditor;
    }
}