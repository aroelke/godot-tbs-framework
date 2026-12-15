using Godot;
using TbsFramework.Scenes.Data;

namespace TbsFramework.Scenes.Level.Conditions;

[GlobalClass, Tool]
public partial class AllianceUnitFilter : RelativeUnitFilter
{
    [Export] public bool Allies = false;

    [Export] public bool Enemies = false;

    public override bool IsIncluded(UnitData source, UnitData target)
    {
        if (Allies && source.Faction.AlliedTo(target))
            return true;
        if (Enemies && !source.Faction.AlliedTo(target))
            return true;
        return false;
    }
}