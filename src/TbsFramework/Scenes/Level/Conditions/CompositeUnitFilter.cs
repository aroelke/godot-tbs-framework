using System;
using System.Linq;
using Godot;
using Godot.Collections;
using TbsFramework.Extensions;
using TbsFramework.Scenes.Data;
using TbsFramework.Scenes.Rendering;

namespace TbsFramework.Scenes.Level.Conditions;

/// <summary>Represents a collection of units that could be from multiple factions or be multiple specific units.</summary>
[GlobalClass, Tool]
public partial class CompositeUnitFilter : UnitFilter
{
    /// <summary>Specific units that should be part of the collection.</summary>
    [Export] public StringName[] Units = [];

    /// <summary>Factions containing units that should be part of the collection.</summary>
    [Export] public Faction[] Factions = [];

    public override bool IsIncluded(UnitData unit) => Units.Contains(unit.PersistentStatus.Name) || Factions.Contains(unit.Faction);

    public override void _ValidateProperty(Dictionary property)
    {
        base._ValidateProperty(property);
        if (Engine.IsEditorHint() && property["name"].AsStringName() == PropertyName.Units)
        {
            property["hint"] = Variant.From(PropertyHint.TypeString);
            property["hint_string"] = $"{Variant.Type.StringName:D}/{PropertyHint.EnumSuggestion:D}:{string.Join(',', ((SceneTree)Engine.GetMainLoop()).Root.GetDescendants().OfType<Unit>().Select(Unit.GetName))}";
        }
    }
}