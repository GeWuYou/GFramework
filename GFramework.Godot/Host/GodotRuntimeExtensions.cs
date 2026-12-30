// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Abstractions.Pause;
using GFramework.Core.Architectures;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Scene;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.Runtime;
using GFramework.Game.Scene;
using GFramework.Game.UI;
using GFramework.Godot.Pause;
using GFramework.Godot.UI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GFramework.Godot.Host;

/// <summary>显式组合宿主 UI、场景与可选转场，不接管业务依赖。</summary>
public static class GodotRuntimeExtensions
{
    /// <summary>注册调度器及统一停止的运行时模块。传入帷幕时启用转场，并自动装配暂停处理器与可选输入桥接。</summary>
    /// <param name="services">组合根的服务集合。</param>
    /// <param name="dispatcher">调度到宿主线程的实例。</param>
    /// <param name="routes">页面注册表。</param>
    /// <param name="uiRoot">借用的 UI 宿主。</param>
    /// <param name="scenes">场景工厂。</param>
    /// <param name="sceneRoot">借用的场景根。</param>
    /// <param name="curtain">非空时登记转场协调器。</param>
    /// <param name="skipAnimation">是否默认跳过动画。</param>
    /// <param name="options">可选运行时选项；为空时启用默认配置（自动装配 <see cref="GodotUiInputBridge" /> 并接入宿主动作边界）。</param>
    /// <returns>包含运行时模块的原集合。</returns>
    /// <exception cref="InvalidOperationException">UI 或场景等服务已单独注册。</exception>
    /// <exception cref="ArgumentNullException">服务集合、调度器、路由、场景工厂或原生根节点为空引用。</exception>
    /// <remarks>在唯一组合根中配置一次。不得同时单独登记 UI 或场景服务，注册冲突不会留下部分服务。注册后由 GameRuntimeModule 按生命周期顺序停止各项服务。</remarks>
    public static IServiceCollection AddGodotGameRuntime(this IServiceCollection services,
        IGameDispatcher dispatcher, UiRegistry routes, IUiHost uiRoot, ISceneFactory scenes, ISceneRoot sceneRoot,
        ISceneTransitionCurtain? curtain = null, bool skipAnimation = false, GodotRuntimeOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(routes);
        ArgumentNullException.ThrowIfNull(scenes);
        return AddGodotGameRuntimeCore(
            services,
            dispatcher,
            registerUi: runtime => runtime.AddGameUi(routes, uiRoot, dispatcher),
            registerScenes: runtime => runtime.AddGameScenes(scenes, sceneRoot, dispatcher),
            uiRoot,
            sceneRoot,
            curtain,
            skipAnimation,
            options);
    }

    /// <summary>
    ///     使用 DI 回调延迟配置 UI 路由并组合宿主场景、转场、暂停处理器与可选输入桥接；
    ///     适用于路由回调需要解析已注册服务而又避免组合根提前捕获容器的场景。
    /// </summary>
    /// <param name="services">组合根的服务集合。</param>
    /// <param name="dispatcher">调度到宿主线程的实例。</param>
    /// <param name="configureRoutes">接收 <see cref="UiRegistry" /> 与 <see cref="IServiceProvider" /> 的延迟路由配置回调。</param>
    /// <param name="uiRoot">借用的 UI 宿主。</param>
    /// <param name="scenes">场景工厂。</param>
    /// <param name="sceneRoot">借用的场景根。</param>
    /// <param name="curtain">非空时登记转场协调器。</param>
    /// <param name="skipAnimation">是否默认跳过动画。</param>
    /// <param name="options">可选运行时选项。</param>
    /// <returns>包含运行时模块的原集合。</returns>
    public static IServiceCollection AddGodotGameRuntime(this IServiceCollection services,
        IGameDispatcher dispatcher, Action<UiRegistry, IServiceProvider> configureRoutes, IUiHost uiRoot,
        ISceneFactory scenes, ISceneRoot sceneRoot, ISceneTransitionCurtain? curtain = null,
        bool skipAnimation = false, GodotRuntimeOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(configureRoutes);
        ArgumentNullException.ThrowIfNull(scenes);
        return AddGodotGameRuntimeCore(
            services,
            dispatcher,
            registerUi: runtime => runtime.AddGameUi(configureRoutes, uiRoot, dispatcher),
            registerScenes: runtime => runtime.AddGameScenes(scenes, sceneRoot, dispatcher),
            uiRoot,
            sceneRoot,
            curtain,
            skipAnimation,
            options);
    }

    /// <summary>
    ///     使用 DI 回调同时延迟配置 UI 路由与场景工厂，组合宿主运行时、转场、暂停处理器与可选输入桥接。
    /// </summary>
    /// <param name="services">组合根的服务集合。</param>
    /// <param name="dispatcher">调度到宿主线程的实例。</param>
    /// <param name="configureRoutes">接收 <see cref="UiRegistry" /> 与 <see cref="IServiceProvider" /> 的延迟路由配置回调。</param>
    /// <param name="uiRoot">借用的 UI 宿主。</param>
    /// <param name="sceneFactoryProvider">基于 <see cref="IServiceProvider" /> 创建 <see cref="ISceneFactory" /> 的工厂委托。</param>
    /// <param name="sceneRoot">借用的场景根。</param>
    /// <param name="curtain">非空时登记转场协调器。</param>
    /// <param name="skipAnimation">是否默认跳过动画。</param>
    /// <param name="options">可选运行时选项。</param>
    /// <returns>包含运行时模块的原集合。</returns>
    public static IServiceCollection AddGodotGameRuntime(this IServiceCollection services,
        IGameDispatcher dispatcher, Action<UiRegistry, IServiceProvider> configureRoutes, IUiHost uiRoot,
        Func<IServiceProvider, ISceneFactory> sceneFactoryProvider, ISceneRoot sceneRoot,
        ISceneTransitionCurtain? curtain = null, bool skipAnimation = false, GodotRuntimeOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(configureRoutes);
        ArgumentNullException.ThrowIfNull(sceneFactoryProvider);
        ArgumentNullException.ThrowIfNull(sceneRoot);
        return AddGodotGameRuntimeCore(
            services,
            dispatcher,
            registerUi: runtime => runtime.AddGameUi(configureRoutes, uiRoot, dispatcher),
            registerScenes: runtime =>
            {
                if (runtime.Any(static descriptor => descriptor.ServiceType == typeof(ISceneRouter)))
                {
                    throw new InvalidOperationException("A scene navigator is already registered in this collection.");
                }

                runtime.AddSingleton<ISceneRouter>(provider =>
                {
                    var factory = sceneFactoryProvider(provider)
                        ?? throw new InvalidOperationException("Scene factory provider returned null.");
                    return new SceneRouter(factory, sceneRoot, dispatcher, provider.GetService<ILogger<SceneRouter>>());
                });
            },
            uiRoot,
            sceneRoot,
            curtain,
            skipAnimation,
            options);
    }

    private static IServiceCollection AddGodotGameRuntimeCore(
        IServiceCollection services,
        IGameDispatcher dispatcher,
        Action<IServiceCollection> registerUi,
        Action<IServiceCollection> registerScenes,
        IUiHost uiRoot,
        ISceneRoot sceneRoot,
        ISceneTransitionCurtain? curtain,
        bool skipAnimation,
        GodotRuntimeOptions? options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(uiRoot);
        ArgumentNullException.ThrowIfNull(sceneRoot);
        var runtimeOptions = options?.Clone() ?? new GodotRuntimeOptions();
        var bridgeAccessor = new GodotUiInputBridgeAccessor();

        // 先在描述符副本上执行模块自身的校验。任一登记被拒绝时，调用方可继续使用原集合。
        IServiceCollection pending = new ServiceCollection();
        foreach (var descriptor in services)
        {
            pending.Add(descriptor);
        }

        pending.AddSingleton(dispatcher);
        pending.AddSingleton<IGodotUiInputBridgeAccessor>(bridgeAccessor);
        pending.AddModule(new GameRuntimeModule(dispatcher, runtime =>
        {
            runtime.AddGamePause();
            registerUi(runtime);
            registerScenes(runtime);
            if (curtain is not null)
            {
                runtime.AddSceneTransitionCoordinator(
                    curtain,
                    skipAnimation,
                    dispatcher,
                    runtimeOptions.PauseDuringTransition,
                    runtimeOptions.TransitionPauseGroup);
            }

            runtime.AddComponent(provider => GodotRuntimeBridgeLifecycle.CreateForRuntime(
                dispatcher,
                uiRoot,
                sceneRoot,
                uiService: provider.GetRequiredService<IUiService>(),
                runtimeOptions,
                bridgeAccessor,
                provider), order: 25);
        }));

        for (var index = services.Count; index < pending.Count; index++)
        {
            services.Add(pending[index]);
        }

        return services;
    }

    /// <summary>
    ///     为运行时自动装配的 <see cref="GodotUiInputBridge" /> 提供线程安全、强类型的存活状态访问器。
    /// </summary>
    /// <param name="isInstanceValid">可选的存活校验谓词；为空时使用 Godot 原生有效性及未入删除队列检查。</param>
    internal sealed class GodotUiInputBridgeAccessor(Func<GodotUiInputBridge, bool>? isInstanceValid = null) : IGodotUiInputBridgeAccessor
    {
        private readonly Func<GodotUiInputBridge, bool> _isInstanceValid = isInstanceValid ?? IsLiveBridgeValid;
        private GodotUiInputBridge? _current;

        /// <inheritdoc />
        public GodotUiInputBridge? Current
        {
            get
            {
                var current = Volatile.Read(ref _current);
                if (current is null)
                {
                    return null;
                }

                if (!_isInstanceValid(current))
                {
                    Interlocked.CompareExchange(ref _current, value: null, comparand: current);
                    return null;
                }

                return current;
            }
        }

        /// <inheritdoc />
        public bool IsAttached => Current is not null;

        /// <summary>更新当前挂载的输入桥接引用。</summary>
        /// <param name="bridge">已挂载的桥接实例或 <see langword="null" />。</param>
        public void SetCurrent(GodotUiInputBridge? bridge) => Volatile.Write(ref _current, bridge);

        /// <summary>仅当当前引用与指定实例相同时将其清空。</summary>
        /// <param name="bridge">待清除的桥接实例。</param>
        public void ClearIfSame(GodotUiInputBridge bridge) =>
            Interlocked.CompareExchange(ref _current, value: null, comparand: bridge);

        [ExcludeFromCodeCoverage(Justification = "Requires live Godot native object validity checks.")]
        private static bool IsLiveBridgeValid(GodotUiInputBridge bridge) =>
            GodotObject.IsInstanceValid(bridge) && !bridge.IsQueuedForDeletion();
    }

    /// <summary>
    ///     为托管输入桥接挂接离树清理回调（纯托管可测试辅助），确保外部调用方提前移除或释放节点时同步清空宿主与访问器引用。
    /// </summary>
    /// <param name="bridge">已发布的输入桥接实例。</param>
    /// <param name="bridgeAccessor">DI 输入桥接访问器。</param>
    /// <param name="clearRootBridge">清空宿主 UI 根节点桥接引用的同实例清理回调。</param>
    internal static void AttachBridgeExitCleanup(
        GodotUiInputBridge bridge,
        GodotUiInputBridgeAccessor bridgeAccessor,
        Action<GodotUiInputBridge> clearRootBridge)
    {
        ArgumentNullException.ThrowIfNull(bridge);
        ArgumentNullException.ThrowIfNull(bridgeAccessor);
        ArgumentNullException.ThrowIfNull(clearRootBridge);

        bridge.ExitedTreeCallback = exited =>
        {
            bridgeAccessor.ClearIfSame(exited);
            clearRootBridge(exited);
        };
    }

    /// <summary>
    ///     判定在宿主互斥动作槽位繁忙或关闭确认期间，是否仍应放行指定语义 UI 动作的分发（例如确认对话框接收其实际捕获的 Cancel/Confirm）。
    /// </summary>
    /// <param name="snapshot">当前 UI 服务快照。</param>
    /// <param name="action">当前触发的语义 UI 动作。</param>
    /// <returns>UI 服务未停机且存在明确捕获 <paramref name="action" /> 的活动可见视图时返回 <see langword="true" />。</returns>
    internal static bool ShouldDispatchDuringBusyHost(UiSnapshot? snapshot, UiInputAction action) =>
        GodotUiInputBridge.HasCapturingView(snapshot, action);

    /// <summary>
    ///     解析输入桥接的语义动作执行边界（纯托管可测试辅助）：
    ///     优先级为显式 <see cref="GodotUiInputBridgeOptions.RunAction" /> &gt; 宿主受控动作边界（<see cref="GodotGameHost.RequestAction" />，
    ///     在关闭确认或动作等待模态对话框期间仅针对当前活跃视图实际捕获的语义动作回退至宿主观测边界，且禁用 <c>UnhandledCancelAsync</c> 回退）&gt; 默认观测执行器。
    /// </summary>
    /// <param name="bridgeOptions">输入桥接选项。</param>
    /// <param name="sceneRoot">注册时传入的场景根实例。</param>
    /// <param name="uiService">关联的运行时 UI 服务，用于判定当前是否存在活跃且捕获该具体语义动作的视图。</param>
    /// <param name="fallbackRunAction">未配置显式执行边界且场景根非 <see cref="GodotGameHost" /> 时的默认观测执行器。</param>
    /// <returns>带语义动作上下文与未处理回退权限的执行委托。</returns>
    internal static Action<UiInputAction, Func<bool, Task>> ResolveBridgeSemanticAction(
        GodotUiInputBridgeOptions bridgeOptions,
        ISceneRoot sceneRoot,
        IUiService uiService,
        Action<Func<Task>> fallbackRunAction)
    {
        ArgumentNullException.ThrowIfNull(bridgeOptions);
        ArgumentNullException.ThrowIfNull(sceneRoot);
        ArgumentNullException.ThrowIfNull(uiService);
        ArgumentNullException.ThrowIfNull(fallbackRunAction);

        if (bridgeOptions.RunAction is { } configured)
        {
            return (_, operation) =>
            {
                ArgumentNullException.ThrowIfNull(operation);
                configured(() => operation(arg: true));
            };
        }

        if (sceneRoot is IGodotHostActionBoundary hostBoundary)
        {
            return (semanticAction, operation) =>
            {
                ArgumentNullException.ThrowIfNull(operation);
                if (hostBoundary.TryRequestHostAction(() => operation(arg: true)))
                {
                    return;
                }

                // 关闭确认或受控动作等待对话框期间，仅放行当前活跃视图明确捕获的该具体动作，
                // 并关闭 UnhandledCancelAsync 回退，防止未捕获的取消（例如打开暂停菜单）绕过宿主门控。
                if (ShouldDispatchDuringBusyHost(uiService.Snapshot, semanticAction))
                {
                    hostBoundary.ObserveUiAction(() => operation(arg: false));
                }
            };
        }

        return (_, operation) =>
        {
            ArgumentNullException.ThrowIfNull(operation);
            fallbackRunAction(() => operation(arg: true));
        };
    }

    /// <summary>
    ///     解析输入桥接的公开 <see cref="GodotUiInputBridge.RunAction" /> 兼容委托（供直接调用 <c>RunAction</c> 的外部或测试代码使用）。
    /// </summary>
    /// <param name="bridgeOptions">输入桥接选项。</param>
    /// <param name="sceneRoot">注册时传入的场景根实例。</param>
    /// <param name="fallbackRunAction">未配置显式执行边界且场景根非 <see cref="GodotGameHost" /> 时的默认观测执行器。</param>
    /// <returns>生效的动作执行边界委托。</returns>
    internal static Action<Func<Task>> ResolveBridgeRunAction(
        GodotUiInputBridgeOptions bridgeOptions,
        ISceneRoot sceneRoot,
        Action<Func<Task>> fallbackRunAction)
    {
        ArgumentNullException.ThrowIfNull(bridgeOptions);
        ArgumentNullException.ThrowIfNull(sceneRoot);
        ArgumentNullException.ThrowIfNull(fallbackRunAction);

        if (bridgeOptions.RunAction is { } configured)
        {
            return configured;
        }

        if (sceneRoot is IGodotHostActionBoundary hostBoundary)
        {
            return action =>
            {
                ArgumentNullException.ThrowIfNull(action);
                _ = hostBoundary.TryRequestHostAction(action);
            };
        }

        return fallbackRunAction;
    }

    /// <summary>
    ///     管理 Godot 原生 <see cref="GodotPauseHandler" /> 与可选 <see cref="GodotUiInputBridge" /> 的自动装配与清理；
    ///     初始化与销毁均经由 <see cref="IGameDispatcher" /> 派发回宿主线程，避免前置或停机异步延续落到工作线程后
    ///     触发引擎场景树原生线程断言。按 <c>(IPauseStackManager, SceneTree)</c> 引用计数去重暂停处理器注册：
    ///     借用的非 DI 手动处理器在停机时保持原样不被注销，共享注册仅在最后一个运行时停止时才执行注销。
    ///     在无引擎单元测试（传入模拟宿主接口）下安全退化为空操作。
    /// </summary>
    /// <param name="dispatcher">绑定到 Godot 宿主线程的框架调度器。</param>
    /// <param name="pauseManager">可选暂停栈管理器；为空时不注册暂停处理器。</param>
    /// <param name="resolvePauseHandler">在宿主线程上解析或创建暂停处理器的工厂委托。</param>
    /// <param name="attachInputBridge">在宿主线程上挂载可选输入桥接并返回其解绑回调的工厂委托。</param>
    /// <param name="acquirePauseRegistration">
    ///     可选的共享注册租约获取回调：返回 <c>(EffectiveHandler, ShouldRegister, ShouldReleaseOnDestroy)</c>，
    ///     保留共享注册实际绑定的处理器句柄以便停机时匹配释放与注销。
    /// </param>
    /// <param name="releasePauseRegistration">
    ///     可选的共享注册租约释放回调；仅当最后一个持有者释放时返回 <see langword="true" />，指示调用方执行注销。
    /// </param>
    /// <param name="bindGameplayPause">
    ///     可选的玩法暂停组绑定回调；当启用 <see cref="GodotRuntimeOptions.BindSceneMountRootToGameplayPause" /> 时用于将场景挂载根绑定至 <see cref="PauseGroup.Gameplay" />。
    /// </param>
    internal sealed class GodotRuntimeBridgeLifecycle(
        IGameDispatcher dispatcher,
        IPauseStackManager? pauseManager,
        Func<IPauseHandler?> resolvePauseHandler,
        Func<Action?> attachInputBridge,
        Func<IPauseStackManager, IPauseHandler, (IPauseHandler EffectiveHandler, bool ShouldRegister, bool ShouldReleaseOnDestroy)>? acquirePauseRegistration = null,
        Func<IPauseStackManager, IPauseHandler, bool>? releasePauseRegistration = null,
        Func<IPauseHandler, IPauseStackManager, IDisposable?>? bindGameplayPause = null) : IAsyncInitializable, IAsyncDestroyable
    {
        private static readonly SharedPauseBindingRegistry<GodotPauseHandler, Node> SharedGameplayPauseBindings = new();

        private readonly IGameDispatcher _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        private readonly IPauseStackManager? _pauseManager = pauseManager;
        private readonly Func<IPauseHandler?> _resolvePauseHandler = resolvePauseHandler ?? throw new ArgumentNullException(nameof(resolvePauseHandler));
        private readonly Func<Action?> _attachInputBridge = attachInputBridge ?? throw new ArgumentNullException(nameof(attachInputBridge));
        private readonly Func<IPauseStackManager, IPauseHandler, (IPauseHandler EffectiveHandler, bool ShouldRegister, bool ShouldReleaseOnDestroy)> _acquirePauseRegistration =
            acquirePauseRegistration ?? DefaultAcquirePauseRegistration;
        private readonly Func<IPauseStackManager, IPauseHandler, bool> _releasePauseRegistration =
            releasePauseRegistration ?? DefaultReleasePauseRegistration;
        private readonly Func<IPauseHandler, IPauseStackManager, IDisposable?>? _bindGameplayPause = bindGameplayPause;
        private IPauseHandler? _registeredPauseHandler;
        private IDisposable? _gameplayPauseBinding;
        private Action? _detachOwnedBridge;
        private int _destroyed;

        /// <summary>
        ///     为 <see cref="AddGodotGameRuntime(IServiceCollection, IGameDispatcher, UiRegistry, IUiHost, ISceneFactory, ISceneRoot, ISceneTransitionCurtain?, bool, GodotRuntimeOptions?)" />
        ///     构造绑定宿主节点的运行时桥接生命周期组件。
        /// </summary>
        /// <param name="dispatcher">绑定到 Godot 宿主线程的框架调度器。</param>
        /// <param name="uiRoot">借用的 UI 宿主。</param>
        /// <param name="sceneRoot">借用的场景根。</param>
        /// <param name="uiService">运行时 UI 服务。</param>
        /// <param name="runtimeOptions">隔离后的运行时选项快照。</param>
        /// <param name="bridgeAccessor">用于发布托管桥接实例的类型化访问器。</param>
        /// <param name="provider">用于解析可选暂停服务与日志器的服务提供者。</param>
        /// <returns>配置完成的生命周期组件实例。</returns>
        public static GodotRuntimeBridgeLifecycle CreateForRuntime(
            IGameDispatcher dispatcher,
            IUiHost uiRoot,
            ISceneRoot sceneRoot,
            IUiService uiService,
            GodotRuntimeOptions runtimeOptions,
            GodotUiInputBridgeAccessor bridgeAccessor,
            IServiceProvider provider)
        {
            ArgumentNullException.ThrowIfNull(dispatcher);
            ArgumentNullException.ThrowIfNull(runtimeOptions);
            ArgumentNullException.ThrowIfNull(bridgeAccessor);
            ArgumentNullException.ThrowIfNull(provider);
            var pauseManager = provider.GetService<IPauseStackManager>();
            var existingPauseHandler = provider.GetService<GodotPauseHandler>();
            var pauseLogger = provider.GetService<ILogger<GodotPauseHandler>>();
            var ownership = PauseHandlerOwnership.None;
            return new GodotRuntimeBridgeLifecycle(
                dispatcher,
                pauseManager,
                resolvePauseHandler: () => ResolvePauseHandlerIfLive(
                    uiRoot,
                    sceneRoot,
                    existingPauseHandler,
                    pauseLogger,
                    out ownership),
                attachInputBridge: () => WireInputBridgeIfLive(uiRoot, sceneRoot, uiService, runtimeOptions, bridgeAccessor),
                acquirePauseRegistration: (manager, handler) =>
                    AcquireRuntimePauseRegistration(manager, handler, ownership),
                releasePauseRegistration: (manager, handler) =>
                    ReleaseRuntimePauseRegistration(manager, handler, ownership),
                bindGameplayPause: runtimeOptions.BindSceneMountRootToGameplayPause
                    ? (handler, manager) => BindSceneMountRootIfLive(uiRoot, sceneRoot, handler, manager)
                    : null);
        }

        /// <inheritdoc />
        public Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return _dispatcher.InvokeAsync(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (Volatile.Read(ref _destroyed) != 0)
                {
                    return Task.CompletedTask;
                }

                // 先记录已注册的暂停处理器再绑定场景根与挂载输入桥接，确保后续任一步骤抛错时 DestroyAsync 仍能完整回滚。
                if (_pauseManager is not null && _resolvePauseHandler() is { } candidateHandler)
                {
                    var (effectiveHandler, shouldRegister, shouldReleaseOnDestroy) =
                        _acquirePauseRegistration(_pauseManager, candidateHandler);
                    if (shouldRegister)
                    {
                        try
                        {
                            _pauseManager.RegisterHandler(effectiveHandler);
                        }
                        catch
                        {
                            if (shouldReleaseOnDestroy)
                            {
                                _ = _releasePauseRegistration(_pauseManager, effectiveHandler);
                            }

                            throw;
                        }
                    }

                    if (shouldReleaseOnDestroy)
                    {
                        Volatile.Write(ref _registeredPauseHandler, effectiveHandler);
                    }

                    if (_bindGameplayPause is not null)
                    {
                        Volatile.Write(ref _gameplayPauseBinding, _bindGameplayPause(effectiveHandler, _pauseManager));
                    }
                }

                Volatile.Write(ref _detachOwnedBridge, _attachInputBridge());
                return Task.CompletedTask;
            }, cancellationToken);
        }

        /// <inheritdoc />
        public async ValueTask DestroyAsync()
        {
            Interlocked.Exchange(ref _destroyed, 1);
            var handler = Interlocked.Exchange(ref _registeredPauseHandler, value: null);
            var gameplayBinding = Interlocked.Exchange(ref _gameplayPauseBinding, value: null);
            var detachBridge = Interlocked.Exchange(ref _detachOwnedBridge, value: null);
            if (handler is null && gameplayBinding is null && detachBridge is null)
            {
                return;
            }

            // Architecture 在异步组件销毁链中使用 ConfigureAwait(false)，必须显式切回宿主线程再解绑与移除子节点。
            await _dispatcher.InvokeAsync(() =>
            {
                try
                {
                    try
                    {
                        gameplayBinding?.Dispose();
                    }
                    finally
                    {
                        if (handler is not null && _pauseManager is not null &&
                            _releasePauseRegistration(_pauseManager, handler))
                        {
                            try
                            {
                                _pauseManager.UnregisterHandler(handler);
                            }
                            catch (ObjectDisposedException)
                            {
                                // 停机阶段暂停管理器可能已先释放。
                            }
                        }
                    }
                }
                finally
                {
                    detachBridge?.Invoke();
                }

                return Task.CompletedTask;
            }).ConfigureAwait(false);
        }

        [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneMountRoot and GodotPauseHandler runtime.")]
        private static IDisposable? BindSceneMountRootIfLive(
            IUiHost uiRoot,
            ISceneRoot sceneRoot,
            IPauseHandler handler,
            IPauseStackManager pauseManager)
        {
            if (handler is not GodotPauseHandler godotPauseHandler)
            {
                return null;
            }

            var targetNode = ResolveSceneMountRootForGameplayPause(uiRoot, sceneRoot);
            if (targetNode is null)
            {
                return null;
            }

            return SharedGameplayPauseBindings.Acquire(
                godotPauseHandler,
                targetNode,
                () => godotPauseHandler.BindGroup(
                    PauseGroup.Gameplay,
                    targetNode,
                    pausedMode: Node.ProcessModeEnum.Disabled,
                    resumedMode: null,
                    currentlyPaused: pauseManager.IsPaused(PauseGroup.Gameplay)));
        }

        /// <summary>
        ///     按 <c>(handler, target)</c> 引用计数共享玩法暂停组绑定（纯托管可测试辅助）：
        ///     多个运行时共享同一暂停处理器与场景挂载根时复用唯一绑定，仅在最后一个运行时释放租约后才解绑。
        /// </summary>
        /// <typeparam name="THandler">暂停处理器引用类型。</typeparam>
        /// <typeparam name="TTarget">场景挂载目标引用类型。</typeparam>
        internal sealed class SharedPauseBindingRegistry<THandler, TTarget>
            where THandler : class
            where TTarget : class
        {
            private readonly Lock _gate = new();
            private readonly Dictionary<(THandler Handler, TTarget Target), SharedEntry> _entries = new(PairComparer.Instance);

            /// <summary>获取共享绑定的引用计数租约；首次获取时调用 <paramref name="createBinding" />。</summary>
            public IDisposable Acquire(THandler handler, TTarget target, Func<IDisposable> createBinding)
            {
                ArgumentNullException.ThrowIfNull(handler);
                ArgumentNullException.ThrowIfNull(target);
                ArgumentNullException.ThrowIfNull(createBinding);

                lock (_gate)
                {
                    var key = (handler, target);
                    if (_entries.TryGetValue(key, out var existing))
                    {
                        existing.RefCount++;
                        return new Lease(this, key);
                    }

                    var binding = createBinding();
                    _entries[key] = new SharedEntry(binding);
                    return new Lease(this, key);
                }
            }

            /// <summary>获取当前活跃的共享绑定条目数量。</summary>
            public int ActiveBindingCount
            {
                get
                {
                    lock (_gate)
                    {
                        return _entries.Count;
                    }
                }
            }

            private void Release((THandler Handler, TTarget Target) key)
            {
                IDisposable? toDispose = null;
                lock (_gate)
                {
                    if (!_entries.TryGetValue(key, out var entry))
                    {
                        return;
                    }

                    entry.RefCount--;
                    if (entry.RefCount <= 0)
                    {
                        _entries.Remove(key);
                        toDispose = entry.Binding;
                    }
                }

                toDispose?.Dispose();
            }

            private sealed class SharedEntry(IDisposable binding)
            {
                public IDisposable Binding { get; } = binding;
                public int RefCount { get; set; } = 1;
            }

            private sealed class Lease(SharedPauseBindingRegistry<THandler, TTarget> owner, (THandler Handler, TTarget Target) key) : IDisposable
            {
                private int _disposed;

                public void Dispose()
                {
                    if (Interlocked.Exchange(ref _disposed, 1) == 0)
                    {
                        owner.Release(key);
                    }
                }
            }

            private sealed class PairComparer : IEqualityComparer<(THandler Handler, TTarget Target)>
            {
                public static readonly PairComparer Instance = new();

                public bool Equals((THandler Handler, TTarget Target) x, (THandler Handler, TTarget Target) y) =>
                    ReferenceEquals(x.Handler, y.Handler) && ReferenceEquals(x.Target, y.Target);

                public int GetHashCode((THandler Handler, TTarget Target) obj) =>
                    HashCode.Combine(
                        System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj.Handler),
                        System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj.Target));
            }
        }

        [ExcludeFromCodeCoverage(Justification = "Inspects live Godot Node hierarchy for SceneMountRoot.")]
        private static Node? ResolveSceneMountRootForGameplayPause(IUiHost uiRoot, ISceneRoot sceneRoot)
        {
            if (uiRoot is GodotUiRoot { SceneMountRoot: { } uiSceneMount } &&
                GodotObject.IsInstanceValid(uiSceneMount) &&
                !uiSceneMount.IsQueuedForDeletion())
            {
                return uiSceneMount;
            }

            if (sceneRoot is GodotGameHost gameHost && gameHost.TryGetSceneMountRoot() is { } hostSceneMount)
            {
                return hostSceneMount;
            }

            if (sceneRoot is Node rootNode &&
                GodotObject.IsInstanceValid(rootNode) &&
                !rootNode.IsQueuedForDeletion())
            {
                return rootNode;
            }

            return null;
        }

        private static (IPauseHandler EffectiveHandler, bool ShouldRegister, bool ShouldReleaseOnDestroy) AcquireRuntimePauseRegistration(
            IPauseStackManager pauseManager,
            IPauseHandler handler,
            PauseHandlerOwnership ownership)
        {
            // 借用业务代码在 DI 外手动构造的处理器时仅幂等确保其已注册，停机阶段绝不主动注销调用方持有的处理器。
            if (ownership == PauseHandlerOwnership.BorrowedManual)
            {
                return (EffectiveHandler: handler, ShouldRegister: true, ShouldReleaseOnDestroy: false);
            }

            return DefaultAcquirePauseRegistration(pauseManager, handler);
        }

        private static bool ReleaseRuntimePauseRegistration(
            IPauseStackManager pauseManager,
            IPauseHandler handler,
            PauseHandlerOwnership ownership)
        {
            if (ownership == PauseHandlerOwnership.BorrowedManual)
            {
                return false;
            }

            var isLastUser = DefaultReleasePauseRegistration(pauseManager, handler);
            if (isLastUser && handler is GodotPauseHandler godotHandler)
            {
                _ = GodotPauseHandler.SharedTreeTracker.UntrackPrimaryIfRuntimeManaged(
                    godotHandler.TargetTree,
                    godotHandler);
            }

            return isLastUser;
        }

        private static (IPauseHandler EffectiveHandler, bool ShouldRegister, bool ShouldReleaseOnDestroy) DefaultAcquirePauseRegistration(
            IPauseStackManager pauseManager,
            IPauseHandler handler)
        {
            if (handler is GodotPauseHandler godotHandler)
            {
                var isFirst = GodotPauseHandler.SharedTreeTracker.TryAcquireRegistration(
                    pauseManager,
                    godotHandler.TargetTree,
                    godotHandler,
                    out var existingHandler);
                return (EffectiveHandler: existingHandler ?? godotHandler, ShouldRegister: isFirst, ShouldReleaseOnDestroy: true);
            }

            return (EffectiveHandler: handler, ShouldRegister: true, ShouldReleaseOnDestroy: true);
        }

        private static bool DefaultReleasePauseRegistration(IPauseStackManager pauseManager, IPauseHandler handler)
        {
            if (handler is GodotPauseHandler godotHandler)
            {
                return GodotPauseHandler.SharedTreeTracker.ReleaseRegistration(
                    pauseManager,
                    godotHandler.TargetTree,
                    godotHandler);
            }

            return true;
        }

        [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Node hierarchy.")]
        private static GodotPauseHandler? ResolvePauseHandlerIfLive(
            IUiHost uiRoot,
            ISceneRoot sceneRoot,
            GodotPauseHandler? existingPauseHandler,
            ILogger<GodotPauseHandler>? pauseLogger,
            out PauseHandlerOwnership ownership)
        {
            if (existingPauseHandler is not null)
            {
                ownership = PauseHandlerOwnership.ManagedFromDi;
                return existingPauseHandler;
            }

            var tree = ResolveSceneTree(uiRoot) ?? ResolveSceneTree(sceneRoot);
            if (tree is null)
            {
                ownership = PauseHandlerOwnership.None;
                return null;
            }

            // 若业务代码已为同一 SceneTree 在 DI 外手动实例化 GodotPauseHandler，则借用同一实例且停机时不移除；
            // 若命中此前由其他运行时创建的托管主处理器，则共同参与引用计数租约，直到最后一个运行时停止后再注销。
            if (GodotPauseHandler.TryGetTrackedForTree(tree, out var existingForTree, out var isRuntimeManaged))
            {
                ownership = isRuntimeManaged
                    ? PauseHandlerOwnership.CreatedByRuntime
                    : PauseHandlerOwnership.BorrowedManual;
                return existingForTree;
            }

            ownership = PauseHandlerOwnership.CreatedByRuntime;
            return GodotPauseHandler.CreateRuntimeManaged(tree, pauseLogger);
        }

        private enum PauseHandlerOwnership
        {
            None = 0,
            CreatedByRuntime = 1,
            ManagedFromDi = 2,
            BorrowedManual = 3,
        }

        [ExcludeFromCodeCoverage(Justification = "Requires live Godot Node hierarchy.")]
        private static Action? WireInputBridgeIfLive(
            IUiHost uiRoot,
            ISceneRoot sceneRoot,
            IUiService uiService,
            GodotRuntimeOptions runtimeOptions,
            GodotUiInputBridgeAccessor bridgeAccessor)
        {
            if (uiRoot is not GodotUiRoot godotUiRoot || !GodotObject.IsInstanceValid(godotUiRoot))
            {
                return null;
            }

            godotUiRoot.UiService ??= uiService;
            if (!runtimeOptions.WireUiInputBridge)
            {
                bridgeAccessor.SetCurrent(bridge: null);
                return null;
            }

            var bridgeOptions = runtimeOptions.UiInputBridge;
            var bridge = new GodotUiInputBridge
            {
                Name = "GodotUiInputBridge",
            };
            try
            {
                bridge.ApplyOptions(bridgeOptions);
                bridge.Service = uiService;
                bridge.RunAction = ResolveBridgeRunAction(bridgeOptions, sceneRoot, RunObservedUiAction);
                bridge.RunSemanticAction = ResolveBridgeSemanticAction(bridgeOptions, sceneRoot, uiService, RunObservedUiAction);
                bridgeOptions.Configure?.Invoke(bridge);
                godotUiRoot.AddChild(bridge);
                godotUiRoot.InputBridge = bridge;
                bridgeAccessor.SetCurrent(bridge);
                AttachBridgeExitCleanup(bridge, bridgeAccessor, exited =>
                {
                    if (GodotObject.IsInstanceValid(godotUiRoot))
                    {
                        godotUiRoot.ClearOwnedInputBridge(exited);
                    }
                });
                return () => DetachOwnedInputBridge(godotUiRoot, bridgeAccessor, bridge);
            }
            catch
            {
                DetachOwnedInputBridge(godotUiRoot, bridgeAccessor, bridge);
                throw;
            }
        }

        [ExcludeFromCodeCoverage(Justification = "Requires live Godot Node hierarchy.")]
        private static SceneTree? ResolveSceneTree(object candidate)
        {
            if (candidate is Node node && GodotObject.IsInstanceValid(node) && node.IsInsideTree())
            {
                return node.GetTree();
            }

            return null;
        }

        [ExcludeFromCodeCoverage(Justification = "Requires live Godot Node hierarchy.")]
        private static void DetachOwnedInputBridge(
            GodotUiRoot godotUiRoot,
            GodotUiInputBridgeAccessor bridgeAccessor,
            GodotUiInputBridge bridge)
        {
            bridgeAccessor.ClearIfSame(bridge);
            if (GodotObject.IsInstanceValid(godotUiRoot))
            {
                godotUiRoot.ClearOwnedInputBridge(bridge);
            }

            if (!GodotObject.IsInstanceValid(bridge))
            {
                return;
            }

            // 在离树与延迟释放前切断回调与服务引用，避免停机尾帧触发残留悬空调用。
            bridge.ExitedTreeCallback = null;
            bridge.UnhandledCancelAsync = null;
            bridge.FocusRecoveryFallback = null;
            bridge.RecordBufferedInput = null;
            bridge.ShouldAllowCoyoteAction = null;
            bridge.Service = null!;
            bridge.RunSemanticAction = null;
            bridge.RunAction = null!;
            bridge.GetParent()?.RemoveChild(bridge);
            if (!bridge.IsQueuedForDeletion())
            {
                bridge.QueueFree();
            }
        }

        [ExcludeFromCodeCoverage(Justification = "Invokes live Godot error reporting on unhandled UI action failure.")]
        private static void RunObservedUiAction(Func<Task> action)
        {
            _ = ExecuteObservedAsync(action);
        }

        private static async Task ExecuteObservedAsync(Func<Task> action)
        {
            try
            {
                await action().ConfigureAwait(true);
            }
            catch (OperationCanceledException)
            {
                // 取消属于预期控制流。
            }
            catch (Exception ex)
            {
                GD.PushError($"[GodotUiInputBridge] UI action failed: {ex}");
            }
        }
    }
}
