using Godot;
using TbsFramework.Scenes.Level.Control;

namespace TbsFramework.Scenes.Data;

/// <summary>
/// Represents the component of a unit's status that generally remains unchanged by interactions between
/// units. More specifically, it will not be copied during action evaluation by <see cref="AIController"/>.
/// </summary>
[GlobalClass, Tool]
public abstract partial class PersistentUnitStatus : UnitStatus
{
    /// <summary>Derive a complete unit status from this status and the transient status of that unit.</summary>
    /// <param name="other">Transient status to combine with this one.</param>
    /// <returns>
    /// A new status whose properties and property values express the combined persistent and transient statuses
    /// of a unit.
    /// </returns>
    public abstract UnitStatus GetFullStatus(TransientUnitStatus other);
}