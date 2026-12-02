// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.UI;
using GFramework.Game.UI;

namespace GFramework.Godot.UI;

/// <summary>Registers ordinary Control factories and PackedScene resources without generated page-provider code.</summary>
public static class GodotUiRegistrationExtensions
{
    /// <summary>Registers a native view factory with strongly typed route arguments and instance actions.</summary>
    /// <typeparam name="TArgs">Business argument type.</typeparam>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Definition shared with callers.</param>
    /// <param name="create">Creates an unparented Control and binds business arguments.</param>
    public static void RegisterGodot<TArgs>(this UiRegistry registry, UiRoute<TArgs> route,
        Func<TArgs, UiViewContext, Control> create)
    {
        ArgumentNullException.ThrowIfNull(create);
        registry.Register(route, (args, context, token) =>
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult<IUiView>(new GodotUiView(create(args, context), route.Options));
        });
    }
    /// <summary>Registers a typed native dialog.</summary>
    /// <typeparam name="TArgs">Opening argument type.</typeparam>
    /// <typeparam name="TResult">Submitted business result type.</typeparam>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Dialog definition.</param>
    /// <param name="create">Creates a detached Control connected to its typed completion context.</param>
    public static void RegisterGodotDialog<TArgs, TResult>(this UiRegistry registry, UiDialogRoute<TArgs, TResult> route,
        Func<TArgs, UiDialogContext<TResult>, Control> create)
    {
        ArgumentNullException.ThrowIfNull(create);
        registry.Register(route, (args, context, token) =>
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult<IUiView>(new GodotUiView(create(args, context), route.Options));
        });
    }
    /// <summary>Registers a scene with a <see cref="Control"/> root and optional binding.</summary>
    /// <typeparam name="TArgs">Opening argument type.</typeparam>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Route definition.</param>
    /// <param name="scene">Packed Control scene.</param>
    /// <param name="bind">Optional callback to configure the detached root before mounting.</param>
    /// <remarks>The view factory frees the new root if its type is invalid or binding throws.</remarks>
    public static void RegisterGodotScene<TArgs>(this UiRegistry registry, UiRoute<TArgs> route, PackedScene scene,
        Action<Control, TArgs, UiViewContext>? bind = null) =>
        RegisterGodotSceneCore(registry, route, scene, bind);

    /// <summary>Registers a scene with a typed <see cref="Control"/> root and required binding.</summary>
    /// <typeparam name="TControl">Root node type expected when the route opens.</typeparam>
    /// <typeparam name="TArgs">Opening argument type.</typeparam>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Route definition.</param>
    /// <param name="scene">Packed scene with a root assignable to <typeparamref name="TControl"/>.</param>
    /// <param name="bind">Configures the detached root before the UI service mounts it.</param>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> or <paramref name="scene"/> is null.</exception>
    /// <remarks>
    /// The view factory checks the root type at each instantiation and frees the new root on mismatch or binding failure.
    /// Leave the new root detached and let the UI service own it after a successful bind.
    /// </remarks>
    public static void RegisterGodotScene<TControl, TArgs>(this UiRegistry registry, UiRoute<TArgs> route, PackedScene scene,
        Action<TControl, TArgs, UiViewContext> bind) where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(bind);
        RegisterGodotSceneCore(registry, route, scene, bind);
    }

    private static void RegisterGodotSceneCore<TControl, TArgs>(UiRegistry registry, UiRoute<TArgs> route,
        PackedScene scene, Action<TControl, TArgs, UiViewContext>? bind) where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(scene);
        registry.RegisterGodot(route, (args, context) =>
        {
            var node = scene.Instantiate();
            try
            {
                if (node is not TControl control)
                {
                    var actualType = node?.GetType().FullName ?? "no root";
                    throw new InvalidOperationException(
                        $"UI route '{route.Key}' requires a scene root assignable to '{typeof(TControl).FullName}', " +
                        $"but instantiated {actualType}.");
                }
                bind?.Invoke(control, args, context);
                return control;
            }
            catch
            {
                // Ownership only transfers after binding returns. A callback may already have freed the root.
                if (GodotObject.IsInstanceValid(node))
                    node.Free();
                throw;
            }
        });
    }
}
