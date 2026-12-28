using Godot;
using TbsFramework.Scenes.Level.Control;
using TbsFramework.Scenes.Rendering;

namespace TbsFramework.Scenes.Data;

/// <summary>
/// Represents the part of a unit's status that changes as a result of interaction with other units.
/// More specifically, it can be copied during <see cref="AIController"/> action evaluation.
/// </summary>
[GlobalClass, Tool]
public abstract partial class TransientUnitStatus : UnitStatus
{
    /// <returns><c>true</c> if the unit with this status has not been defeated, and <c>false</c> if it has been defeated.</returns>
    public abstract bool IsHealthy();

    /// <summary>Set up the initial values of this status's properties.</summary>
    /// <param name="values">Status that can be used to derive the initial values.</param>
    /// <remarks>
    /// This method has a default implementation that checks <paramref name="values"/> for properties that have the same names as this
    /// status has and initializes this status' properties from those, but it is recommended to override it, especially if this status
    /// has values that should be initialized from properties that don't have the same name.
    /// </remarks>
    public virtual void Initialize(UnitStatus values)
    {
        foreach (Godot.Collections.Dictionary property in GetPropertyList())
        {
            StringName name = property["name"].AsStringName();
            Variant value = values.Get(name);
            if (value.VariantType != Variant.Type.Nil)
                Set(name, value);
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// <para>Note that this method is called in <see cref="Unit._Ready"/> and <see cref="UnitData.Clone"/> because it needs to be unique
    /// per each unit and copy of each unit created during <see cref="AIController"/> evaluation.</para>
    /// <para>This method has a default implementation using <see cref="Resource.DuplicateDeep"/>, but it is recommended to override it
    /// for reliability and performance.</para>
    /// </remarks>
    public override UnitStatus Clone() => (UnitStatus)DuplicateDeep(DeepDuplicateMode.All);
}