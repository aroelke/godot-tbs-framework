using Godot;
using TbsFramework.Scenes.Level.Control;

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

    /// <summary>Update the values of this transient status to restrict them to be within specified ranges.</summary>
    /// <param name="ranges">Status that can be used to derive the ranges the values of this status's properties should be in.</param>
    public abstract void Clamp(UnitStatus ranges);

    /// <summary>Create a copy of this status. Changes to the copy will not be reflected in this one and vice versa.</summary>
    /// <returns>A deep copy of this status.</returns>
    /// <remarks>
    /// This method has a default implementation using <see cref="Resource.Duplicate"/>, but it is recommended to override it for
    /// reliability and performance.
    /// </remarks>
    public virtual TransientUnitStatus Clone() => (TransientUnitStatus)Duplicate(true);
}