// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.UI;
using GFramework.Game.UI;

namespace GFramework.Godot.UI;

/// <summary>Registers ordinary Control factories and PackedScene resources without generated page-provider code.</summary>
public static class GodotUiRegistrationExtensions
{
    private static readonly MountedControlRegistry<Control> ActiveExternalControls = new();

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
            return Task.FromResult<IUiView>(new GodotUiView(create(args, context), route.Options, ownsControl: true, route.Key));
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
            return Task.FromResult<IUiView>(new GodotUiView(create(args, context), route.Options, ownsControl: true, route.Key));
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
    ///     注册一个保留实例的常驻 Godot 控件路由：关闭/弹出时仅隐藏并暂停交互而不执行 <see cref="Node.QueueFree" />，
    ///     再次打开时复用同一控件实例。
    /// </summary>
    /// <param name="registry">UI 路由注册表。</param>
    /// <param name="routeKey">稳定路由键。</param>
    /// <param name="instance">预创建的 <see cref="Control" /> 实例。</param>
    /// <param name="options">可选路由策略配置（将自动启用 <see cref="UiRouteOptions.RetainInstance" />）。</param>
    /// <param name="ownsControl">
    ///     为 <see langword="true" /> 时将控件释放权移交给框架，在 <see cref="UiService.StopAsync" /> 时自动安全释放（即使从未打开）；
    ///     默认 <see langword="false" /> 保留调用方所有权，停机时仅卸载、恢复输入属性并隐藏。
    /// </param>
    /// <returns>已注册的无参 <see cref="UiRoute" /> 定义，可直接传入 <see cref="IUiService" /> 打开。</returns>
    public static UiRoute RegisterGodotRetained(
        this UiRegistry registry,
        string routeKey,
        Control instance,
        UiRouteOptions? options = null,
        bool ownsControl = false)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentException.ThrowIfNullOrWhiteSpace(routeKey);
        ArgumentNullException.ThrowIfNull(instance);

        var retainedOptions = (options ?? new UiRouteOptions()) with
        {
            RetainInstance = true,
            AllowMultiple = false,
        };
        var route = new UiRoute(routeKey, retainedOptions);
        registry.RegisterGodotRetained(route, instance, onBind: null, ownsControl);
        return route;
    }

    /// <summary>
    ///     将现成 <see cref="Control" /> 实例注册到指定的无参保留路由上；关闭/弹出时仅隐藏而不销毁。
    /// </summary>
    /// <param name="registry">UI 路由注册表。</param>
    /// <param name="route">路由定义（注册时强制启用 <see cref="UiRouteOptions.RetainInstance" /> 并禁用 <see cref="UiRouteOptions.AllowMultiple" />）。</param>
    /// <param name="instance">预创建的 <see cref="Control" /> 实例。</param>
    /// <param name="onBind">可选的每次打开及重开前绑定回调，接收当次打开的新 <see cref="UiViewContext" />。</param>
    /// <param name="ownsControl">
    ///     为 <see langword="true" /> 时由框架在 <see cref="UiService.StopAsync" /> 期间释放该控件（含从未打开的情况）；
    ///     默认 <see langword="false" /> 由调用方保有释放权。
    /// </param>
    public static void RegisterGodotRetained(
        this UiRegistry registry,
        UiRoute route,
        Control instance,
        Action<UiViewContext>? onBind = null,
        bool ownsControl = false)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(instance);

        var retainedOptions = route.Options with
        {
            RetainInstance = true,
            AllowMultiple = false,
        };
        registry.RegisterRetained(
            route,
            (context, token) =>
            {
                token.ThrowIfCancellationRequested();
                onBind?.Invoke(context);
                // 预创建控件的释放权归属路由注册级停机回调（onDisposeOnStop），单次打开包装视图保持 ownsControl: false，
                // 避免首次 OpenAsync 取消或失败回滚时提前 QueueFree 导致后续无法重试打开。
                return Task.FromResult<IUiView>(new GodotUiView(instance, retainedOptions, ownsControl: false, route.Key));
            },
            onBind is null
                ? null
                : (_, context, token) =>
                {
                    token.ThrowIfCancellationRequested();
                    onBind(context);
                    return Task.CompletedTask;
                },
            onDisposeOnStop: ownsControl ? _ => DisposeUnusedRetainedControl(instance) : null);
    }

    /// <summary>
    ///     将现成 <see cref="Control" /> 实例注册到指定的强类型参数保留路由上；关闭/弹出时仅隐藏而不销毁。
    /// </summary>
    /// <typeparam name="TArgs">路由参数类型。</typeparam>
    /// <param name="registry">UI 路由注册表。</param>
    /// <param name="route">带参路由定义。</param>
    /// <param name="instance">预创建的 <see cref="Control" /> 实例。</param>
    /// <param name="onBind">可选的每次打开前绑定回调。</param>
    /// <param name="ownsControl">
    ///     为 <see langword="true" /> 时由框架在 <see cref="UiService.StopAsync" /> 期间释放该控件（含从未打开的情况）；
    ///     默认 <see langword="false" /> 由调用方保有释放权。
    /// </param>
    public static void RegisterGodotRetained<TArgs>(
        this UiRegistry registry,
        UiRoute<TArgs> route,
        Control instance,
        Action<TArgs, UiViewContext>? onBind = null,
        bool ownsControl = false)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(instance);

        var retainedOptions = route.Options with
        {
            RetainInstance = true,
            AllowMultiple = false,
        };
        registry.RegisterRetained(
            route,
            (args, context, token) =>
            {
                token.ThrowIfCancellationRequested();
                onBind?.Invoke(args, context);
                // 预创建控件的释放权归属路由注册级停机回调（onDisposeOnStop），单次打开包装视图保持 ownsControl: false，
                // 避免首次 OpenAsync 取消或失败回滚时提前 QueueFree 导致后续无法重试打开。
                return Task.FromResult<IUiView>(new GodotUiView(instance, retainedOptions, ownsControl: false, route.Key));
            },
            onBind is null
                ? null
                : (_, args, context, token) =>
                {
                    token.ThrowIfCancellationRequested();
                    onBind(args, context);
                    return Task.CompletedTask;
                },
            onDisposeOnStop: ownsControl ? _ => DisposeUnusedRetainedControl(instance) : null);
    }

    /// <summary>
    ///     注册一个按需创建并保留实例的无参 Godot 控件路由：首次打开时调用工厂创建控件，关闭/弹出时隐藏保留，
    ///     停机时按 <paramref name="ownsControl" /> 决定是否释放该控件（默认由框架拥有并释放）。
    /// </summary>
    /// <param name="registry">UI 路由注册表。</param>
    /// <param name="route">无参路由定义。</param>
    /// <param name="create">首次打开时创建游离 <see cref="Control" /> 的工厂委托。</param>
    /// <param name="onRebind">后续重开时刷新保留控件与最新 <see cref="UiViewContext" /> 的可选回调。</param>
    /// <param name="ownsControl">为 <see langword="true" />（默认）时在 <see cref="UiService.StopAsync" /> 期间释放创建的控件。</param>
    public static void RegisterGodotRetained(
        this UiRegistry registry,
        UiRoute route,
        Func<UiViewContext, Control> create,
        Action<Control, UiViewContext>? onRebind = null,
        bool ownsControl = true)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(create);

        var retainedOptions = route.Options with
        {
            RetainInstance = true,
            AllowMultiple = false,
        };
        registry.RegisterRetained(
            route,
            (context, token) =>
            {
                token.ThrowIfCancellationRequested();
                return Task.FromResult<IUiView>(new GodotUiView(create(context), retainedOptions, ownsControl, route.Key));
            },
            onRebind is null
                ? null
                : (view, context, token) =>
                {
                    token.ThrowIfCancellationRequested();
                    onRebind(((GodotUiView)view).Control, context);
                    return Task.CompletedTask;
                });
    }

    /// <summary>
    ///     注册一个按需创建并保留实例的强类型参数 Godot 控件路由：首次打开时调用工厂创建控件，关闭/弹出时隐藏保留，
    ///     停机时按 <paramref name="ownsControl" /> 决定是否释放该控件（默认由框架拥有并释放）。
    /// </summary>
    /// <typeparam name="TArgs">路由参数类型。</typeparam>
    /// <param name="registry">UI 路由注册表。</param>
    /// <param name="route">带参路由定义。</param>
    /// <param name="create">首次打开时创建游离 <see cref="Control" /> 的工厂委托。</param>
    /// <param name="onRebind">后续重开时刷新保留控件、最新参数与 <see cref="UiViewContext" /> 的可选回调。</param>
    /// <param name="ownsControl">为 <see langword="true" />（默认）时在 <see cref="UiService.StopAsync" /> 期间释放创建的控件。</param>
    public static void RegisterGodotRetained<TArgs>(
        this UiRegistry registry,
        UiRoute<TArgs> route,
        Func<TArgs, UiViewContext, Control> create,
        Action<Control, TArgs, UiViewContext>? onRebind = null,
        bool ownsControl = true)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(create);

        var retainedOptions = route.Options with
        {
            RetainInstance = true,
            AllowMultiple = false,
        };
        registry.RegisterRetained(
            route,
            (args, context, token) =>
            {
                token.ThrowIfCancellationRequested();
                return Task.FromResult<IUiView>(new GodotUiView(create(args, context), retainedOptions, ownsControl, route.Key));
            },
            onRebind is null
                ? null
                : (view, args, context, token) =>
                {
                    token.ThrowIfCancellationRequested();
                    onRebind(((GodotUiView)view).Control, args, context);
                    return Task.CompletedTask;
                });
    }

    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    private static ValueTask DisposeUnusedRetainedControl(Control instance)
    {
        var isValid = GodotObject.IsInstanceValid(instance);
        var isQueuedForDeletion = isValid && instance.IsQueuedForDeletion();
        var isInsideTree = isValid && instance.IsInsideTree();
        _ = GodotUiView.TryDisposeUnusedControl(
            isValid,
            isQueuedForDeletion,
            isInsideTree,
            instance.QueueFree,
            instance.Free);
        return ValueTask.CompletedTask;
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

    /// <summary>
    ///     注册内置的纯 <see cref="Control" /> 三态确认对话框路由（确认 / 次级操作 / 取消），
    ///     通过 <see cref="IUiService.ShowDialogAsync" /> 返回 <see cref="ConfirmDialogChoice" />。
    /// </summary>
    /// <param name="registry">UI 路由注册表。</param>
    /// <param name="route">返回 <see cref="ConfirmDialogChoice" /> 的确认对话框路由定义。</param>
    /// <param name="options">可选对话框外观、防抖、动效与音频选项。</param>
    public static void RegisterGodotConfirmDialog(
        this UiRegistry registry,
        UiDialogRoute<ConfirmDialogArgs, ConfirmDialogChoice> route,
        GodotConfirmDialogOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(route);
        registry.RegisterGodotDialog(route, (args, context) => new GodotConfirmDialog(args, context, options));
    }

    /// <summary>
    ///     将场景自持的原生 <see cref="Control" />（如局内玩法模态覆层）直接挂载到统一 <see cref="IUiService" /> 栈上，
    ///     使其复用统一模态屏蔽、取消返回、暂停策略与焦点恢复而无需预先注册静态路由。
    /// </summary>
    /// <param name="service">目标 UI 服务。</param>
    /// <param name="control">要挂载的 Godot <see cref="Control" />。</param>
    /// <param name="options">可选路由策略；为空时默认作为支持返回关闭的模态窗口挂载。</param>
    /// <param name="ownsControl">为 <see langword="true" /> 时由框架在卸载时释放控件；默认 <see langword="false" /> 保留调用方所有权并仅恢复输入与隐藏。</param>
    /// <param name="routeKey">可选稳定路由键，便于通过 <see cref="IUiService.IsOpen(string)" /> 与 <see cref="IUiService.CloseByRouteKeyAsync(string, CancellationToken)" /> 管理。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>释放时幂等卸载该外部视图的异步句柄。</returns>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Wraps a live Godot Control into GodotUiView.")]
    public static Task<IAsyncDisposable> MountExternalControlAsync(
        this IUiService service,
        Control control,
        UiRouteOptions? options = null,
        bool ownsControl = false,
        string? routeKey = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(control);
        var effectiveOptions = (options ?? new UiRouteOptions
        {
            Kind = UiRouteKind.Window,
            Modal = true,
            AllowBack = true,
            BlocksWorldPointerInput = true,
            BlocksWorldActionInput = true,
            CapturedActions = UiInputActionMask.Cancel,
        }) with
        {
            Kind = UiRouteKind.Window,
            RetainInstance = false,
        };
        return MountExternalControlCoreAsync(
            ActiveExternalControls,
            control,
            getVisible: () => GodotObject.IsInstanceValid(control) && control.Visible,
            setVisible: visible =>
            {
                if (GodotObject.IsInstanceValid(control) && !control.IsQueuedForDeletion())
                {
                    control.Visible = visible;
                }
            },
            ownsControl,
            mountWithRelease: releaseClaim =>
            {
                var normalizedRouteKey = string.IsNullOrWhiteSpace(routeKey) ? null : routeKey.Trim();
                var view = new GodotUiView(control, effectiveOptions, ownsControl, normalizedRouteKey, hideImmediately: false, onDisposed: releaseClaim);
                var task = normalizedRouteKey is null
                    ? service.MountExternalViewAsync(view, effectiveOptions, cancellationToken)
                    : service.MountExternalViewAsync(view, normalizedRouteKey, effectiveOptions, cancellationToken);
                return (task, () => view.HasOpened);
            });
    }

    /// <summary>
    ///     保护外部控件在重复挂载、被守卫拒绝、取消或异常中断时的所有权与可见性一致性（纯托管可测试辅助）：
    ///     1) 在读取或修改控件可见性、父节点前校验并声明独占挂载权，阻止同一控件被重复包装挂载；
    ///     2) 若挂载被守卫拒绝或抛错则立即释放占位并按所有权恢复原有可见性。
    /// </summary>
    internal static async Task<IAsyncDisposable> MountExternalControlCoreAsync<TControl>(
        MountedControlRegistry<TControl> registry,
        TControl control,
        Func<bool> getVisible,
        Action<bool> setVisible,
        bool ownsControl,
        Func<Action, (Task<IAsyncDisposable> MountTask, Func<bool> DidOpen)> mountWithRelease)
        where TControl : class
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(getVisible);
        ArgumentNullException.ThrowIfNull(setVisible);
        ArgumentNullException.ThrowIfNull(mountWithRelease);

        if (!registry.TryClaim(control))
        {
            throw new InvalidOperationException("The external UI control is already mounted.");
        }

        var released = 0;
        void ReleaseClaim()
        {
            if (Interlocked.Exchange(ref released, 1) == 0)
            {
                registry.Release(control);
            }
        }

        var wasVisible = getVisible();
        try
        {
            var (mountTask, didOpen) = mountWithRelease(ReleaseClaim);
            var handle = await mountTask.ConfigureAwait(true);
            if (!didOpen())
            {
                ReleaseClaim();
                return handle;
            }

            return new ReleasingExternalMountHandle(handle, ReleaseClaim);
        }
        catch
        {
            ReleaseClaim();
            if (!ownsControl && getVisible() != wasVisible)
            {
                setVisible(wasVisible);
            }

            throw;
        }
    }

    /// <summary>
    ///     保护外部控件在挂载被拒绝、取消或异常中断时不被意外隐藏（纯托管可测试辅助）：
    ///     挂载前延迟修改可见性，若挂载失败且调用方保留控件所有权则恢复原有可见状态。
    /// </summary>
    /// <param name="getVisible">读取控件原始可见性的委托。</param>
    /// <param name="setVisible">恢复控件可见性的委托。</param>
    /// <param name="ownsControl">框架是否接管控件所有权。</param>
    /// <param name="mountAsync">实际提交至 <see cref="IUiService" /> 的异步挂载委托。</param>
    /// <returns>成功挂载后的卸载句柄。</returns>
    internal static Task<IAsyncDisposable> MountExternalViewWithVisibilityGuardAsync(
        Func<bool> getVisible,
        Action<bool> setVisible,
        bool ownsControl,
        Func<Task<IAsyncDisposable>> mountAsync)
    {
        ArgumentNullException.ThrowIfNull(mountAsync);
        return MountExternalControlCoreAsync(
            new MountedControlRegistry<object>(),
            new object(),
            getVisible,
            setVisible,
            ownsControl,
            _ => (mountAsync(), static () => true));
    }

    /// <summary>线程安全的已挂载外部控件独占登记表，防止同一原生控件被重复包装为多个视图句柄。</summary>
    /// <typeparam name="TControl">控件引用类型。</typeparam>
    internal sealed class MountedControlRegistry<TControl>
        where TControl : class
    {
        private readonly Lock _gate = new();
        private readonly HashSet<TControl> _mounted = new(ReferenceEqualityComparer.Instance);

        /// <summary>尝试声明对 <paramref name="control" /> 的独占挂载权；已被挂载时返回 <see langword="false" />。</summary>
        public bool TryClaim(TControl control)
        {
            lock (_gate)
            {
                return _mounted.Add(control);
            }
        }

        /// <summary>释放对 <paramref name="control" /> 的独占挂载权。</summary>
        public void Release(TControl control)
        {
            lock (_gate)
            {
                _ = _mounted.Remove(control);
            }
        }

        /// <summary>检查 <paramref name="control" /> 当前是否已被登记为外部挂载控件。</summary>
        public bool IsMounted(TControl control)
        {
            lock (_gate)
            {
                return _mounted.Contains(control);
            }
        }
    }

    private sealed class ReleasingExternalMountHandle(IAsyncDisposable inner, Action releaseClaim) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            try
            {
                await inner.DisposeAsync().ConfigureAwait(true);
            }
            finally
            {
                releaseClaim();
            }
        }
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
