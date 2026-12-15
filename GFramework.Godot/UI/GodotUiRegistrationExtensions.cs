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
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(create);
        registry.Register(route, (args, context, token) =>
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult<IUiView>(new GodotUiView(create(args, context), route.Options));
        });
    }

    /// <summary>Registers a parameterless native view factory without placeholder route arguments.</summary>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Parameterless route definition.</param>
    /// <param name="create">Creates an unparented Control for the route.</param>
    /// <exception cref="ArgumentNullException"><paramref name="registry"/>, <paramref name="route"/>, or <paramref name="create"/> is null.</exception>
    public static void RegisterGodot(this UiRegistry registry, UiRoute route,
        Func<UiViewContext, Control> create)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(create);
        registry.RegisterGodot<UiNoArgs>(route, (_, context) => create(context));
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
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(create);
        registry.Register(route, (args, context, token) =>
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult<IUiView>(new GodotUiView(create(args, context), route.Options));
        });
    }

    /// <summary>Registers a parameterless typed native dialog.</summary>
    /// <typeparam name="TResult">Submitted business result type.</typeparam>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Parameterless dialog definition.</param>
    /// <param name="create">Creates a detached Control connected to its typed completion context.</param>
    /// <exception cref="ArgumentNullException"><paramref name="registry"/>, <paramref name="route"/>, or <paramref name="create"/> is null.</exception>
    public static void RegisterGodotDialog<TResult>(this UiRegistry registry, UiDialogRoute<TResult> route,
        Func<UiDialogContext<TResult>, Control> create)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(create);
        registry.RegisterGodotDialog<UiNoArgs, TResult>(route, (_, context) => create(context));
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

    /// <summary>Registers a parameterless scene with a <see cref="Control"/> root and optional binding.</summary>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Parameterless route definition.</param>
    /// <param name="scene">Packed Control scene.</param>
    /// <param name="bind">Optional callback to configure the detached root before mounting.</param>
    /// <exception cref="ArgumentNullException"><paramref name="registry"/>, <paramref name="route"/>, or <paramref name="scene"/> is null.</exception>
    /// <remarks>When the route opens, the factory throws <see cref="InvalidOperationException"/> and frees the new node if the instantiated root is not a <see cref="Control"/>.</remarks>
    public static void RegisterGodotScene(this UiRegistry registry, UiRoute route, PackedScene scene,
        Action<Control, UiViewContext>? bind = null)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(scene);
        RegisterGodotSceneCore<Control, UiNoArgs>(
            registry,
            route,
            scene,
            bind is null ? null : (control, _, context) => bind(control, context));
    }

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

    /// <summary>Registers a parameterless scene with a typed <see cref="Control"/> root and required binding.</summary>
    /// <typeparam name="TControl">Root node type expected when the route opens.</typeparam>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Parameterless route definition.</param>
    /// <param name="scene">Packed scene with a root assignable to <typeparamref name="TControl"/>.</param>
    /// <param name="bind">Configures the detached root before the UI service mounts it.</param>
    /// <exception cref="ArgumentNullException"><paramref name="registry"/>, <paramref name="route"/>, <paramref name="scene"/>, or <paramref name="bind"/> is null.</exception>
    /// <remarks>When the route opens, the factory throws <see cref="InvalidOperationException"/> and frees the new node if the instantiated root is not assignable to <typeparamref name="TControl"/>.</remarks>
    public static void RegisterGodotScene<TControl>(this UiRegistry registry, UiRoute route, PackedScene scene,
        Action<TControl, UiViewContext> bind) where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(bind);
        RegisterGodotSceneCore<TControl, UiNoArgs>(registry, route, scene, (control, _, context) => bind(control, context));
    }

    /// <summary>Registers a dialog scene with a <see cref="Control"/> root and optional binding.</summary>
    /// <typeparam name="TArgs">Opening argument type.</typeparam>
    /// <typeparam name="TResult">Submitted dialog result type.</typeparam>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Dialog route definition.</param>
    /// <param name="scene">Packed Control scene.</param>
    /// <param name="bind">Optional callback to configure the detached dialog root before mounting.</param>
    /// <exception cref="ArgumentNullException"><paramref name="registry"/>, <paramref name="route"/>, or <paramref name="scene"/> is null.</exception>
    /// <remarks>When the dialog opens, the factory throws <see cref="InvalidOperationException"/> and frees the new node if the instantiated root is not a <see cref="Control"/>.</remarks>
    public static void RegisterGodotDialogScene<TArgs, TResult>(
        this UiRegistry registry,
        UiDialogRoute<TArgs, TResult> route,
        PackedScene scene,
        Action<Control, TArgs, UiDialogContext<TResult>>? bind = null) =>
        RegisterGodotDialogSceneCore(registry, route, scene, bind);

    /// <summary>Registers a dialog scene with a typed <see cref="Control"/> root and required binding.</summary>
    /// <typeparam name="TControl">Root node type expected when the dialog opens.</typeparam>
    /// <typeparam name="TArgs">Opening argument type.</typeparam>
    /// <typeparam name="TResult">Submitted dialog result type.</typeparam>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Dialog route definition.</param>
    /// <param name="scene">Packed scene with a root assignable to <typeparamref name="TControl"/>.</param>
    /// <param name="bind">Configures the detached dialog root and connects its completion context.</param>
    /// <exception cref="ArgumentNullException"><paramref name="registry"/>, <paramref name="route"/>, <paramref name="scene"/>, or <paramref name="bind"/> is null.</exception>
    /// <remarks>When the dialog opens, the factory throws <see cref="InvalidOperationException"/> and frees the new node if the instantiated root is not assignable to <typeparamref name="TControl"/>.</remarks>
    public static void RegisterGodotDialogScene<TControl, TArgs, TResult>(
        this UiRegistry registry,
        UiDialogRoute<TArgs, TResult> route,
        PackedScene scene,
        Action<TControl, TArgs, UiDialogContext<TResult>> bind) where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(bind);
        RegisterGodotDialogSceneCore(registry, route, scene, bind);
    }

    /// <summary>Registers a parameterless dialog scene with a <see cref="Control"/> root and optional binding.</summary>
    /// <typeparam name="TResult">Submitted dialog result type.</typeparam>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Parameterless dialog route definition.</param>
    /// <param name="scene">Packed Control scene.</param>
    /// <param name="bind">Optional callback to configure the detached dialog root before mounting.</param>
    /// <exception cref="ArgumentNullException"><paramref name="registry"/>, <paramref name="route"/>, or <paramref name="scene"/> is null.</exception>
    /// <remarks>When the dialog opens, the factory throws <see cref="InvalidOperationException"/> and frees the new node if the instantiated root is not a <see cref="Control"/>.</remarks>
    public static void RegisterGodotDialogScene<TResult>(
        this UiRegistry registry,
        UiDialogRoute<TResult> route,
        PackedScene scene,
        Action<Control, UiDialogContext<TResult>>? bind = null)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(scene);
        RegisterGodotDialogSceneCore<Control, UiNoArgs, TResult>(
            registry,
            route,
            scene,
            bind is null ? null : (control, _, context) => bind(control, context));
    }

    /// <summary>Registers a parameterless dialog scene with a typed <see cref="Control"/> root and required binding.</summary>
    /// <typeparam name="TControl">Root node type expected when the dialog opens.</typeparam>
    /// <typeparam name="TResult">Submitted dialog result type.</typeparam>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Parameterless dialog route definition.</param>
    /// <param name="scene">Packed scene with a root assignable to <typeparamref name="TControl"/>.</param>
    /// <param name="bind">Configures the detached dialog root and connects its completion context.</param>
    /// <exception cref="ArgumentNullException"><paramref name="registry"/>, <paramref name="route"/>, <paramref name="scene"/>, or <paramref name="bind"/> is null.</exception>
    /// <remarks>When the dialog opens, the factory throws <see cref="InvalidOperationException"/> and frees the new node if the instantiated root is not assignable to <typeparamref name="TControl"/>.</remarks>
    public static void RegisterGodotDialogScene<TControl, TResult>(
        this UiRegistry registry,
        UiDialogRoute<TResult> route,
        PackedScene scene,
        Action<TControl, UiDialogContext<TResult>> bind) where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(bind);
        RegisterGodotDialogSceneCore<TControl, UiNoArgs, TResult>(
            registry,
            route,
            scene,
            (control, _, context) => bind(control, context));
    }

    /// <summary>Registers a DI-backed native view factory with strongly typed route arguments.</summary>
    /// <typeparam name="TArgs">Business argument type.</typeparam>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Route definition.</param>
    /// <param name="services">Service provider forwarded into the factory on open.</param>
    /// <param name="create">Creates an unparented Control using DI services, arguments, and view context.</param>
    public static void RegisterGodot<TArgs>(
        this UiRegistry registry,
        UiRoute<TArgs> route,
        IServiceProvider services,
        Func<IServiceProvider, TArgs, UiViewContext, Control> create)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(create);
        registry.RegisterGodot(route, (args, context) => create(services, args, context));
    }

    /// <summary>Registers a DI-backed parameterless native view factory.</summary>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Parameterless route definition.</param>
    /// <param name="services">Service provider forwarded into the factory on open.</param>
    /// <param name="create">Creates an unparented Control using DI services and view context.</param>
    public static void RegisterGodot(
        this UiRegistry registry,
        UiRoute route,
        IServiceProvider services,
        Func<IServiceProvider, UiViewContext, Control> create)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(create);
        registry.RegisterGodot(route, context => create(services, context));
    }

    /// <summary>Registers a DI-backed typed native dialog factory.</summary>
    /// <typeparam name="TArgs">Opening argument type.</typeparam>
    /// <typeparam name="TResult">Submitted dialog result type.</typeparam>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Dialog definition.</param>
    /// <param name="services">Service provider forwarded into the factory on open.</param>
    /// <param name="create">Creates an unparented dialog Control using DI services.</param>
    public static void RegisterGodotDialog<TArgs, TResult>(
        this UiRegistry registry,
        UiDialogRoute<TArgs, TResult> route,
        IServiceProvider services,
        Func<IServiceProvider, TArgs, UiDialogContext<TResult>, Control> create)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(create);
        registry.RegisterGodotDialog(route, (args, context) => create(services, args, context));
    }

    /// <summary>Registers a DI-backed scene with a typed <see cref="Control"/> root and binding callback.</summary>
    /// <typeparam name="TControl">Expected root control type.</typeparam>
    /// <typeparam name="TArgs">Opening argument type.</typeparam>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Route definition.</param>
    /// <param name="scene">Packed scene.</param>
    /// <param name="services">Service provider forwarded into the binding callback.</param>
    /// <param name="bind">Configures the detached root with DI services and route arguments.</param>
    public static void RegisterGodotScene<TControl, TArgs>(
        this UiRegistry registry,
        UiRoute<TArgs> route,
        PackedScene scene,
        IServiceProvider services,
        Action<TControl, IServiceProvider, TArgs, UiViewContext> bind) where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(bind);
        registry.RegisterGodotScene<TControl, TArgs>(route, scene, (control, args, context) => bind(control, services, args, context));
    }

    /// <summary>Registers a DI-backed parameterless scene with a typed <see cref="Control"/> root.</summary>
    /// <typeparam name="TControl">Expected root control type.</typeparam>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Parameterless route definition.</param>
    /// <param name="scene">Packed scene.</param>
    /// <param name="services">Service provider forwarded into the binding callback.</param>
    /// <param name="bind">Configures the detached root with DI services.</param>
    public static void RegisterGodotScene<TControl>(
        this UiRegistry registry,
        UiRoute route,
        PackedScene scene,
        IServiceProvider services,
        Action<TControl, IServiceProvider, UiViewContext> bind) where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(bind);
        registry.RegisterGodotScene<TControl>(route, scene, (control, context) => bind(control, services, context));
    }

    /// <summary>Registers a DI-backed dialog scene with a typed <see cref="Control"/> root.</summary>
    /// <typeparam name="TControl">Expected dialog root control type.</typeparam>
    /// <typeparam name="TArgs">Opening argument type.</typeparam>
    /// <typeparam name="TResult">Submitted dialog result type.</typeparam>
    /// <param name="registry">Service route registry.</param>
    /// <param name="route">Dialog route definition.</param>
    /// <param name="scene">Packed dialog scene.</param>
    /// <param name="services">Service provider forwarded into the binding callback.</param>
    /// <param name="bind">Configures the detached dialog root with DI services.</param>
    public static void RegisterGodotDialogScene<TControl, TArgs, TResult>(
        this UiRegistry registry,
        UiDialogRoute<TArgs, TResult> route,
        PackedScene scene,
        IServiceProvider services,
        Action<TControl, IServiceProvider, TArgs, UiDialogContext<TResult>> bind) where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(bind);
        registry.RegisterGodotDialogScene<TControl, TArgs, TResult>(
            route,
            scene,
            (control, args, context) => bind(control, services, args, context));
    }

    /// <summary>
    ///     注册内置的纯 <see cref="Control" /> 主题确认对话框路由，通过 <see cref="IUiService.ShowDialogAsync" /> 返回布尔确认结果。
    /// </summary>
    /// <param name="registry">UI 路由注册表。</param>
    /// <param name="route">返回 <see cref="bool" /> 的确认对话框路由定义。</param>
    /// <param name="options">可选对话框外观与尺寸选项。</param>
    public static void RegisterGodotConfirmDialog(
        this UiRegistry registry,
        UiDialogRoute<ConfirmDialogArgs, bool> route,
        GodotConfirmDialogOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(route);
        registry.RegisterGodotDialog(route, (args, context) => new GodotConfirmDialog(args, context, options));
    }

    private static void RegisterGodotSceneCore<TControl, TArgs>(UiRegistry registry, UiRoute<TArgs> route,
        PackedScene scene, Action<TControl, TArgs, UiViewContext>? bind) where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(scene);
        registry.RegisterGodot(route, (args, context) =>
            InstantiateAndBind<TControl>(
                route.Key,
                scene,
                bind is null ? null : control => bind(control, args, context)));
    }

    private static void RegisterGodotDialogSceneCore<TControl, TArgs, TResult>(
        UiRegistry registry,
        UiDialogRoute<TArgs, TResult> route,
        PackedScene scene,
        Action<TControl, TArgs, UiDialogContext<TResult>>? bind) where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(scene);
        registry.RegisterGodotDialog(route, (args, context) =>
            InstantiateAndBind<TControl>(
                route.Key,
                scene,
                bind is null ? null : control => bind(control, args, context)));
    }

    private static TControl InstantiateAndBind<TControl>(
        string routeKey,
        PackedScene scene,
        Action<TControl>? bind) where TControl : Control
    {
        var node = scene.Instantiate();
        try
        {
            if (node is not TControl control)
            {
                var actualType = node?.GetType().FullName ?? "no root";
                throw new InvalidOperationException(
                    $"UI route '{routeKey}' requires a scene root assignable to '{typeof(TControl).FullName}', " +
                    $"but instantiated {actualType}.");
            }

            bind?.Invoke(control);
            return control;
        }
        catch
        {
            // Ownership only transfers after binding returns. A callback may already have freed the root.
            if (GodotObject.IsInstanceValid(node))
            {
                node.Free();
            }

            throw;
        }
    }
}
