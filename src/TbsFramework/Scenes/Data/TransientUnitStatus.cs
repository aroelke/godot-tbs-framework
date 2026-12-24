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
    public abstract void Initialize(UnitStatus values);

    /// <summary>Update the values of this transient status to restrict them to be within specified ranges.</summary>
    /// <param name="ranges">Status that can be used to derive the ranges the values of this status's properties should be in.</param>
    public abstract void Clamp(UnitStatus ranges);

    /// <summary>Create a copy of this status. Changes to the copy will not be reflected in this one and vice versa.</summary>
    /// <returns>A deep copy of this status.</returns>
    public abstract TransientUnitStatus Clone();
}