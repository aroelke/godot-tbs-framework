using System;
using System.Linq;
using Godot;

namespace TbsFramework.Extensions;

public static class VariantExtensions
{
    /// <summary>Compare the values of two <see cref="Variant"/>s.</summary>
    /// <returns>
    /// <c>true</c> if <paramref name="left"/> and <paramref name="right"/> are the same type and their values are equal, and
    /// <c>false</c> otherwise.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">If the <see cref="Variant"/>s are not of a recognized type.</exception>
    public static bool ValueEquals(this Variant left, Variant right) => left.VariantType == right.VariantType && left.VariantType switch
    {
        Variant.Type.Nil => true,
        Variant.Type.Bool => left.AsBool().Equals(right.AsBool()),
        Variant.Type.Int => left.AsInt64().Equals(right.AsInt64()),
        Variant.Type.Float => left.AsDouble().Equals(right.AsDouble()),
        Variant.Type.String => left.AsString().Equals(right.AsString()),
        Variant.Type.Vector2 => left.AsVector2().Equals(right.AsVector2()),
        Variant.Type.Vector2I => left.AsVector2I().Equals(right.AsVector2I()),
        Variant.Type.Rect2 => left.AsRect2().Equals(right.AsRect2()),
        Variant.Type.Rect2I => left.AsRect2I().Equals(right.AsRect2I()),
        Variant.Type.Vector3 => left.AsVector3().Equals(right.AsVector3()),
        Variant.Type.Vector3I => left.AsVector3I().Equals(right.AsVector3I()),
        Variant.Type.Transform2D => left.AsTransform2D().Equals(right.AsTransform2D()),
        Variant.Type.Vector4 => left.AsVector4().Equals(right.AsVector4()),
        Variant.Type.Vector4I => left.AsVector4I().Equals(right.AsVector4I()),
        Variant.Type.Plane => left.AsPlane().Equals(right.AsPlane()),
        Variant.Type.Quaternion => left.AsQuaternion().Equals(right.AsQuaternion()),
        Variant.Type.Aabb => left.AsAabb().Equals(right.AsAabb()),
        Variant.Type.Basis => left.AsBasis().Equals(right.AsBasis()),
        Variant.Type.Transform3D => left.AsTransform3D().Equals(right.AsTransform3D()),
        Variant.Type.Projection => left.AsProjection().Equals(right.AsProjection()),
        Variant.Type.Color => left.AsColor().Equals(right.AsColor()),
        Variant.Type.StringName => left.AsStringName().Equals(right.AsStringName()),
        Variant.Type.NodePath => left.AsNodePath().Equals(right.AsNodePath()),
        Variant.Type.Rid => left.AsRid().Equals(right.AsRid()),
        Variant.Type.Object => left.AsGodotObject().Equals(right.AsGodotObject()),
        Variant.Type.Callable => left.AsCallable().Equals(right.AsCallable()),
        Variant.Type.Signal => left.AsSignal().Equals(right.AsSignal()),
        Variant.Type.Dictionary => left.AsGodotDictionary().Count == right.AsGodotDictionary().Count && left.AsGodotDictionary().All((l) => right.AsGodotDictionary().TryGetValue(l.Key, out Variant v) && l.Value.ValueEquals(v)),
        Variant.Type.Array => left.AsGodotArray().Zip(right.AsGodotArray()).All((p) => p.First.ValueEquals(p.Second)),
        Variant.Type.PackedByteArray => left.AsByteArray().SequenceEqual(right.AsByteArray()),
        Variant.Type.PackedInt32Array => left.AsInt32Array().SequenceEqual(right.AsInt32Array()),
        Variant.Type.PackedInt64Array => left.AsInt64Array().SequenceEqual(right.AsInt64Array()),
        Variant.Type.PackedFloat32Array => left.AsFloat32Array().SequenceEqual(right.AsFloat32Array()),
        Variant.Type.PackedFloat64Array => left.AsFloat64Array().SequenceEqual(right.AsFloat64Array()),
        Variant.Type.PackedStringArray => left.AsStringArray().SequenceEqual(right.AsStringArray()),
        Variant.Type.PackedVector2Array => left.AsVector2Array().SequenceEqual(right.AsVector2Array()),
        Variant.Type.PackedVector3Array => left.AsVector3Array().SequenceEqual(right.AsVector3Array()),
        Variant.Type.PackedColorArray => left.AsColorArray().Equals(right.AsColorArray()),
        _ => throw new ArgumentOutOfRangeException(left.VariantType.ToString())
    };

    /// <returns>The hash code of the value held by the <see cref="Variant"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">If the <see cref="Variant"/> is not of a recognized type.</exception>
    public static int ValueHashCode(this Variant left) => left.VariantType switch {
        Variant.Type.Nil => 0,
        Variant.Type.Bool => left.AsBool().GetHashCode(),
        Variant.Type.Int => left.AsInt64().GetHashCode(),
        Variant.Type.Float => left.AsDouble().GetHashCode(),
        Variant.Type.String => left.AsString().GetHashCode(),
        Variant.Type.Vector2 => left.AsVector2().GetHashCode(),
        Variant.Type.Vector2I => left.AsVector2I().GetHashCode(),
        Variant.Type.Rect2 => left.AsRect2().GetHashCode(),
        Variant.Type.Rect2I => left.AsRect2I().GetHashCode(),
        Variant.Type.Vector3 => left.AsVector3().GetHashCode(),
        Variant.Type.Vector3I => left.AsVector3I().GetHashCode(),
        Variant.Type.Transform2D => left.AsTransform2D().GetHashCode(),
        Variant.Type.Vector4 => left.AsVector4().GetHashCode(),
        Variant.Type.Vector4I => left.AsVector4I().GetHashCode(),
        Variant.Type.Plane => left.AsPlane().GetHashCode(),
        Variant.Type.Quaternion => left.AsQuaternion().GetHashCode(),
        Variant.Type.Aabb => left.AsAabb().GetHashCode(),
        Variant.Type.Basis => left.AsBasis().GetHashCode(),
        Variant.Type.Transform3D => left.AsTransform3D().GetHashCode(),
        Variant.Type.Projection => left.AsProjection().GetHashCode(),
        Variant.Type.Color => left.AsColor().GetHashCode(),
        Variant.Type.StringName => left.AsStringName().GetHashCode(),
        Variant.Type.NodePath => left.AsNodePath().GetHashCode(),
        Variant.Type.Rid => left.AsRid().GetHashCode(),
        Variant.Type.Object => left.AsGodotObject().GetHashCode(),
        Variant.Type.Callable => left.AsCallable().GetHashCode(),
        Variant.Type.Signal => left.AsSignal().GetHashCode(),
        Variant.Type.Dictionary => left.AsGodotDictionary().Aggregate(new HashCode(), (h, i) => { h.Add(i.Key.ValueHashCode()); h.Add(i.Value.ValueHashCode()); return h; }).ToHashCode(), //.Count == right.AsGodotDictionary().Count && left.AsGodotDictionary().All((l) => right.AsGodotDictionary().TryGetValue(l.Key, out Variant v) && l.Value.ValueEquals(v)),
        Variant.Type.Array => left.AsGodotArray().Aggregate(new HashCode(), (h, i) => { h.Add(i.ValueHashCode()); return h; }).ToHashCode(),
        Variant.Type.PackedByteArray => left.AsByteArray().Aggregate(new HashCode(), (h, b) => { h.Add(b); return h; }).ToHashCode(),
        Variant.Type.PackedInt32Array => left.AsInt32Array().Aggregate(new HashCode(), (h, i) => { h.Add(i); return h; }).ToHashCode(),
        Variant.Type.PackedInt64Array => left.AsInt64Array().Aggregate(new HashCode(), (h, i) => { h.Add(i); return h; }).ToHashCode(),
        Variant.Type.PackedFloat32Array => left.AsFloat32Array().Aggregate(new HashCode(), (h, n) => { h.Add(n); return h; }).ToHashCode(),
        Variant.Type.PackedFloat64Array => left.AsFloat64Array().Aggregate(new HashCode(), (h, n) => { h.Add(n); return h; }).ToHashCode(),
        Variant.Type.PackedStringArray => left.AsStringArray().Aggregate(new HashCode(), (h, s) => { h.Add(s); return h; }).ToHashCode(),
        Variant.Type.PackedVector2Array => left.AsVector2Array().Aggregate(new HashCode(), (h, v) => { h.Add(v); return h; }).ToHashCode(),
        Variant.Type.PackedVector3Array => left.AsVector3Array().Aggregate(new HashCode(), (h, v) => { h.Add(v); return h; }).ToHashCode(),
        Variant.Type.PackedColorArray => left.AsColorArray().Aggregate(new HashCode(), (h, c) => { h.Add(c); return h; }).ToHashCode(),
        _ => throw new ArgumentOutOfRangeException(left.VariantType.ToString())
    };
}