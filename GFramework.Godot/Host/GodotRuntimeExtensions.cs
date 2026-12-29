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
using GFramework.Game.UI;
using GFramework.Godot.Pause;
using GFramework.Godot.Testing;
using GFramework.Godot.UI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GFramework.Godot.Host;

/// <summary>显式组合宿主 UI、场景与可选转场，不接管业务依赖。</summary>
public static class GodotRuntimeExtensions
{
    /// <summary>
    ///     为旧版本二进制调用方保留的运行时组合重载，默认启用输入桥接与暂停处理器自动装配。
    /// </summary>
    /// <param name="services">组合根的服务集合。</param>
    /// <param name="dispatcher">调度到宿主线程的实例。</param>
    /// <param name="routes">页面注册表。</param>
    /// <param name="uiRoot">借用的 UI 宿主。</param>
    /// <param name="scenes">场景工厂。</param>
    /// <param name="sceneRoot">借用的场景根。</param>
    /// <param name="curtain">非空时登记转场协调器。</param>
    /// <param name="skipAnimation">是否默认跳过动画。</param>
    /// <returns>包含运行时模块的原集合。</returns>
    public static IServiceCollection AddGodotGameRuntime(this IServiceCollection services,
        IGameDispatcher dispatcher, UiRegistry routes, IUiHost uiRoot, ISceneFactory scenes, ISceneRoot sceneRoot,
        ISceneTransitionCurtain? curtain, bool skipAnimation)
    {
        return services.AddGodotGameRuntime(
            dispatcher,
            routes,
            uiRoot,
            scenes,
            sceneRoot,
            curtain,
            skipAnimation,
            wireInputBridge: true);
    }

    /// <summary>注册调度器及统一停止的运行时模块。传入帷幕时启用转场，并自动装配暂停处理器与可选输入桥接。</summary>
    /// <param name="services">组合根的服务集合。</param>
    /// <param name="dispatcher">调度到宿主线程的实例。</param>
    /// <param name="routes">页面注册表。</param>
    /// <param name="uiRoot">借用的 UI 宿主。</param>
    /// <param name="scenes">场景工厂。</param>
    /// <param name="sceneRoot">借用的场景根。</param>
    /// <param name="curtain">非空时登记转场协调器。</param>
    /// <param name="skipAnimation">是否默认跳过动画。</param>
    /// <param name="wireInputBridge">为 <see langword="true" /> 时自动在 <see cref="GodotUiRoot" /> 下装配启用 <c>_Input</c> 优先级、Confirm/Cancel 与世界输入门控的 <see cref="GodotUiInputBridge" />。</param>
    /// <returns>包含运行时模块的原集合。</returns>
    /// <exception cref="InvalidOperationException">UI 或场景等服务已单独注册。</exception>
    /// <exception cref="ArgumentNullException">服务集合、调度器、路由、场景工厂或原生根节点为空引用。</exception>
    /// <remarks>在唯一组合根中配置一次。不得同时单独登记 UI 或场景服务，注册冲突不会留下部分服务。注册后由 GameRuntimeModule 按生命周期顺序停止各项服务。</remarks>
    public static IServiceCollection AddGodotGameRuntime(this IServiceCollection services,
        IGameDispatcher dispatcher, UiRegistry routes, IUiHost uiRoot, ISceneFactory scenes, ISceneRoot sceneRoot,
        ISceneTransitionCurtain? curtain = null, bool skipAnimation = false, bool wireInputBridge = true)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(dispatcher);
        // 先在描述符副本上执行模块自身的校验。任一登记被拒绝时，调用方可继续使用原集合。
        IServiceCollection pending = new ServiceCollection();
        foreach (var descriptor in services)
        {
            pending.Add(descriptor);
        }

        pending.AddSingleton(dispatcher);
        pending.AddModule(new GameRuntimeModule(dispatcher, runtime =>
        {
            runtime.AddGamePause();
            runtime.AddGameUi(routes, uiRoot, dispatcher);
            runtime.AddGameScenes(scenes, sceneRoot, dispatcher);
            if (curtain is not null)
            {
                runtime.AddSceneTransitionCoordinator(curtain, skipAnimation, dispatcher);
            }

            runtime.AddComponent(provider => GodotRuntimeBridgeLifecycle.CreateForRuntime(
                dispatcher,
                uiRoot,
                sceneRoot,
                uiService: provider.GetRequiredService<IUiService>(),
                wireInputBridge,
                provider), order: 25);
        }));

        for (var index = services.Count; index < pending.Count; index++)
        {
            services.Add(pending[index]);
        }

        return services;
    }

    /// <summary>
    ///     创建并将 <see cref="GodotAcceptance" /> 及其只读契约 <see cref="IAcceptanceContext" /> 注册为单例服务，
    ///     使下游模块可通过依赖注入读取隔离状态与命令行参数。
    /// </summary>
    /// <param name="services">组合根的服务集合。</param>
    /// <param name="arguments">宿主用户命令行参数。</param>
    /// <param name="additionalFlags">除内置验收标志外会触发隔离的选项。</param>
    /// <returns>包含验收上下文服务的原集合。</returns>
    public static IServiceCollection AddGodotAcceptance(
        this IServiceCollection services,
        string[] arguments,
        params string[] additionalFlags)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddGodotAcceptance(new GodotAcceptance(arguments, additionalFlags));
    }

    /// <summary>
    ///     使用结构化验收标志规格创建并注册 <see cref="GodotAcceptance" /> 及其只读契约 <see cref="IAcceptanceContext" />。
    /// </summary>
    /// <param name="services">组合根的服务集合。</param>
    /// <param name="arguments">宿主用户命令行参数。</param>
    /// <param name="flagSpecs">除内置验收标志外附加的验收标志规格集合。</param>
    /// <returns>包含验收上下文服务的原集合。</returns>
    public static IServiceCollection AddGodotAcceptance(
        this IServiceCollection services,
        string[] arguments,
        IEnumerable<AcceptanceFlagSpec> flagSpecs)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddGodotAcceptance(new GodotAcceptance(arguments, flagSpecs));
    }

    /// <summary>
    ///     将既有的 <see cref="GodotAcceptance" /> 实例及其只读契约 <see cref="IAcceptanceContext" /> 注册为单例服务。
    /// </summary>
    /// <param name="services">组合根的服务集合。</param>
    /// <param name="acceptance">已创建的验收上下文实例。</param>
    /// <returns>包含验收上下文服务的原集合。</returns>
    public static IServiceCollection AddGodotAcceptance(
        this IServiceCollection services,
        GodotAcceptance acceptance)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(acceptance);
        services.AddSingleton(acceptance);
        services.AddSingleton<IAcceptanceContext>(acceptance);
        return services;
    }

    /// <summary>
    ///     管理 Godot 原生 <see cref="GodotPauseHandler" /> 与可选 <see cref="GodotUiInputBridge" /> 的自动装配与清理；
    ///     初始化与销毁均经由 <see cref="IGameDispatcher" /> 派发回宿主线程，避免前置或停机异步延续落到工作线程后
    ///     触发引擎场景树原生线程断言。在无引擎单元测试（传入模拟宿主接口）下安全退化为空操作。
    /// </summary>
    /// <param name="dispatcher">绑定到 Godot 宿主线程的框架调度器。</param>
    /// <param name="pauseManager">可选暂停栈管理器；为空时不注册暂停处理器。</param>
    /// <param name="resolvePauseHandler">在宿主线程上解析或创建暂停处理器的工厂委托。</param>
    /// <param name="attachInputBridge">在宿主线程上挂载可选输入桥接并返回其解绑回调的工厂委托。</param>
    internal sealed class GodotRuntimeBridgeLifecycle(
        IGameDispatcher dispatcher,
        IPauseStackManager? pauseManager,
        Func<IPauseHandler?> resolvePauseHandler,
        Func<Action?> attachInputBridge) : IAsyncInitializable, IAsyncDestroyable
    {
        private readonly IGameDispatcher _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        private readonly IPauseStackManager? _pauseManager = pauseManager;
        private readonly Func<IPauseHandler?> _resolvePauseHandler = resolvePauseHandler ?? throw new ArgumentNullException(nameof(resolvePauseHandler));
        private readonly Func<Action?> _attachInputBridge = attachInputBridge ?? throw new ArgumentNullException(nameof(attachInputBridge));
        private IPauseHandler? _registeredPauseHandler;
        private Action? _detachOwnedBridge;

        /// <summary>
        ///     为 <see cref="AddGodotGameRuntime(IServiceCollection, IGameDispatcher, UiRegistry, IUiHost, ISceneFactory, ISceneRoot, ISceneTransitionCurtain?, bool, bool)" />
        ///     构造绑定宿主节点的运行时桥接生命周期组件。
        /// </summary>
        /// <param name="dispatcher">绑定到 Godot 宿主线程的框架调度器。</param>
        /// <param name="uiRoot">借用的 UI 宿主。</param>
        /// <param name="sceneRoot">借用的场景根。</param>
        /// <param name="uiService">运行时 UI 服务。</param>
        /// <param name="wireInputBridge">为 <see langword="true" /> 时自动在 <see cref="GodotUiRoot" /> 下创建并挂载 <see cref="GodotUiInputBridge" />。</param>
        /// <param name="provider">用于解析可选暂停服务与日志器的服务提供者。</param>
        /// <returns>配置完成的生命周期组件实例。</returns>
        public static GodotRuntimeBridgeLifecycle CreateForRuntime(
            IGameDispatcher dispatcher,
            IUiHost uiRoot,
            ISceneRoot sceneRoot,
            IUiService uiService,
            bool wireInputBridge,
            IServiceProvider provider)
        {
            ArgumentNullException.ThrowIfNull(dispatcher);
            ArgumentNullException.ThrowIfNull(provider);
            var pauseManager = provider.GetService<IPauseStackManager>();
            var existingPauseHandler = provider.GetService<GodotPauseHandler>();
            var pauseLogger = provider.GetService<ILogger<GodotPauseHandler>>();
            return new GodotRuntimeBridgeLifecycle(
                dispatcher,
                pauseManager,
                resolvePauseHandler: () => ResolvePauseHandlerIfLive(uiRoot, sceneRoot, existingPauseHandler, pauseLogger),
                attachInputBridge: () => WireInputBridgeIfLive(uiRoot, uiService, wireInputBridge));
        }

        /// <inheritdoc />
        public Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return _dispatcher.InvokeAsync(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                // 先记录已注册的暂停处理器再挂载输入桥接，确保挂载抛错时后续 DestroyAsync 仍能回滚注销。
                if (_pauseManager is not null && _resolvePauseHandler() is { } handler)
                {
                    _pauseManager.RegisterHandler(handler);
                    _registeredPauseHandler = handler;
                }

                _detachOwnedBridge = _attachInputBridge();
                return Task.CompletedTask;
            }, cancellationToken);
        }

        /// <inheritdoc />
        public async ValueTask DestroyAsync()
        {
            var handler = Interlocked.Exchange(ref _registeredPauseHandler, value: null);
            var detachBridge = Interlocked.Exchange(ref _detachOwnedBridge, value: null);
            if (handler is null && detachBridge is null)
            {
                return;
            }

            // Architecture 在异步组件销毁链中使用 ConfigureAwait(false)，必须显式切回宿主线程再注销与移除子节点。
            await _dispatcher.InvokeAsync(() =>
            {
                try
                {
                    if (handler is not null && _pauseManager is not null)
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
                finally
                {
                    detachBridge?.Invoke();
                }

                return Task.CompletedTask;
            }).ConfigureAwait(false);
        }

        [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Node hierarchy.")]
        private static GodotPauseHandler? ResolvePauseHandlerIfLive(
            IUiHost uiRoot,
            ISceneRoot sceneRoot,
            GodotPauseHandler? existingPauseHandler,
            ILogger<GodotPauseHandler>? pauseLogger)
        {
            if (existingPauseHandler is not null)
            {
                return existingPauseHandler;
            }

            var tree = ResolveSceneTree(uiRoot) ?? ResolveSceneTree(sceneRoot);
            if (tree is null)
            {
                return null;
            }

            return new GodotPauseHandler(tree, pauseLogger);
        }

        [ExcludeFromCodeCoverage(Justification = "Requires live Godot Node hierarchy.")]
        private static Action? WireInputBridgeIfLive(IUiHost uiRoot, IUiService uiService, bool wireInputBridge)
        {
            if (uiRoot is not GodotUiRoot godotUiRoot || !GodotObject.IsInstanceValid(godotUiRoot))
            {
                return null;
            }

            godotUiRoot.UiService ??= uiService;
            if (!wireInputBridge)
            {
                return null;
            }

            var bridge = new GodotUiInputBridge
            {
                Name = "GodotUiInputBridge",
                Service = uiService,
                DispatchInInputPhase = true,
                GateWorldInput = true,
                RunAction = RunObservedUiAction,
            };
            godotUiRoot.AddChild(bridge);
            return () => DetachOwnedInputBridge(bridge);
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
        private static void DetachOwnedInputBridge(GodotUiInputBridge bridge)
        {
            if (!GodotObject.IsInstanceValid(bridge))
            {
                return;
            }

            // 在离树与延迟释放前切断回调与服务引用，避免停机尾帧触发残留悬空调用。
            bridge.UnhandledCancelAsync = null;
            bridge.Service = null!;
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
