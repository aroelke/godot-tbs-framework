using System.Collections.Generic;
using System.Linq;
using Godot;
using TbsFramework.Scenes.Data;

namespace TbsFramework.Scenes.Level.Conditions;

/// <summary>
/// Represents a collection of units on the map that is defined relative to the properties of another unit (which could itself be part of
/// the collection).
/// </summary>
[GlobalClass, Tool]
public abstract partial class RelativeUnitFilter : Resource
{
    /// <summary>Determine if a unit is part of the collection.</summary>
    /// <param name="source">Unit whose properties are used to help define the collection.</param>
    /// <param name="target">Unit to test for presence in the collection.</param>
    /// <returns><c>true</c> if <paramref name="target"/> is in the collection, and <c>false</c> otherwise.returns>
    public abstract bool IsIncluded(UnitData source, UnitData target);

    /// <summary>Filter a list of units to contain only the ones that are part of the collection.</summary>
    /// <param name="source">Unit whose properties are used to help define the collection.</param>
    /// <param name="targets">Collection of units to filter based on presence in the collection.</param>
    /// <returns>A collection of units that are all part of this collection.</returns>
    public virtual IEnumerable<UnitData> Filter(UnitData source, IEnumerable<UnitData> targets) => targets.Where((u) => IsIncluded(source, u));

    /// <summary>Get the units on a grid that are part of this collection.</summary>
    /// <param name="source">Unit whose properties are used to help define the collection.</param>
    /// <param name="grid">Grid containing units to filter.</param>
    /// <returns>A collection of units on <paramref name="grid"/> that are part of this collection.</returns>
    public virtual IEnumerable<UnitData> GetUnits(UnitData source, GridData grid) => Filter(source, grid.Occupants.Values);
}