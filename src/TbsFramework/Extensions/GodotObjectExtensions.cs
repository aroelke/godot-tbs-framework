using System;
using System.Threading.Tasks;
using Godot;

namespace TbsFramework.Extensions;

/// <summary>Extensions for <see cref="GodotObject"/>.</summary>
public static class GodotObjectExtensions
{
    /// <summary>
    /// Creates a <see cref="Callable"/> from <paramref name="f"/> and calls <see cref="Callable.CallDeferred(Variant[])"/> with <paramref name="arg"/>
    /// as its only argument.
    /// </summary>
    public static Variant CallDeferred<[MustBeVariant] T>(Action<T> f, T arg) { Callable.From(f).CallDeferred(Variant.From(arg)); return Variant.From<T>(default); }

    /// <summary>
    /// Creates a <see cref="Callable"/> form <paramref name="f"/> and calls <see cref="Callable.CallDeferred(Variant[])"/> with <paramref name="arg0"/>
    /// and <paramref name="arg1"/> as its arguments.
    /// </summary>
    public static Variant CallDeferred<[MustBeVariant] T0, [MustBeVariant] T1>(Action<T0, T1> f, T0 arg0, T1 arg1) { Callable.From(f).CallDeferred(Variant.From(arg0), Variant.From(arg1)); return Variant.From<T0>(default); }

    /// <inheritdoc cref="GodotObject.Connect(StringName, Callable, uint)"/>
    public static Error Connect(this GodotObject obj, StringName signal, Action action, uint flags=0) => obj.Connect(signal, Callable.From(action), flags);

    /// <inheritdoc cref="GodotObject.Connect(StringName, Callable, uint)"/>
    public static Error Connect<[MustBeVariant] T>(this GodotObject obj, StringName signal, Action<T> action, uint flags=0) => obj.Connect(signal, Callable.From(action), flags);

    /// <inheritdoc cref="GodotObject.Connect(StringName, Callable, uint)"/>
    public static Error Connect<[MustBeVariant] T, [MustBeVariant] U>(this GodotObject obj, StringName signal, Action<T, U> action, uint flags=0) =>
        obj.Connect(signal, Callable.From(action), flags);

    /// <returns>A task that can be awaited that completes when the specified signal is raised.</returns>
    public static async Task AwaitSignal(this GodotObject @this, GodotObject source, StringName signal) => await @this.ToSignal(source, signal);
}