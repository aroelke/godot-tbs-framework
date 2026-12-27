using System;
using Godot;
using TbsFramework.Extensions;

namespace TbsFramework.Scenes.Data;

/// <summary>
/// Defines common properties and methods used to specify the status of a unit. In some cases, one instance of this class
/// can be combined with another to determine an overall status. Additionally, any defined properties of this status should
/// call <see cref="Resource.EmitChanged"/> when their values are updated or listeners to status updates may not know the
/// change has occurred.
/// </summary>
[GlobalClass, Tool]
public abstract partial class UnitStatus : Resource, IEquatable<UnitStatus>
{
    public static bool operator ==(UnitStatus a, UnitStatus b) => (a is null && b is null) || (a?.Equals(b) ?? false);
    public static bool operator !=(UnitStatus a, UnitStatus b) => !(a == b);

    /// <summary>The total cost of cells a unit with this status can move through in a single movement.</summary>
    public abstract int MoveDistance { get; }

    /// <summary>Get any changes to the cost a unit with this status should have when moving on a specific terrain.</summary>
    /// <param name="terrain">Terrain to check.</param>
    /// <returns>The modifier for moving onto <paramref name="terrain"/> or 0 if there is no modifier.</returns>
    public abstract int GetTerrainCostModifier(Terrain terrain);

    /// <summary>Create a copy of this status. Changes to the copy will not be reflected in this one and vice versa.</summary>
    /// <returns>A deep copy of this status.</returns>
    public abstract UnitStatus Clone();

    /// <inheritdoc/>
    /// <remarks>
    /// This method has a default implementation that checks the values of properties using <see cref="GodotObject.GetPropertyList"/>,
    /// but it is recommended that it be overridden for accuracy and performance.
    /// </remarks>
    public virtual bool Equals(UnitStatus other)
    {
        if (other is null)
            return false;
        if (ReferenceEquals(this, other))
            return true;
        if (other.GetType() != GetType())
            return false;
        foreach (Godot.Collections.Dictionary property in GetPropertyList())
        {
            StringName name = property["name"].AsStringName();
            if (!other.Get(name).ValueEquals(Get(name)))
                return false;
        }
        return true;
    }

    public override bool Equals(object other) => other is not null && other is UnitStatus s && Equals(s);

    /// <inheritdoc/>
    /// <remarks>
    /// This method has a default implementation that checks the values of properties using <see cref="GodotObject.GetPropertyList"/>,
    /// but it is recommended that it be overridden for accuracy and performance.
    /// </remarks>
    public override int GetHashCode()
    {
        HashCode hc = new();
        foreach (Godot.Collections.Dictionary property in GetPropertyList())
            hc.Add(Get(property["name"].AsStringName()).ValueHashCode());
        return hc.ToHashCode();
    }
}