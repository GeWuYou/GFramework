// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Scene;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.Runtime;
using GFramework.Game.UI;
using GFramework.Godot.Host;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace GFramework.Godot.Tests.Host;

/// <summary>
///     验证 v5.4.0 <see cref="GodotRuntimeExtensions" /> DI 回调重载、转场自动暂停选项与
///     <see cref="GodotRuntimeOptions.BindSceneMountRootToGameplayPause" /> 生命周期装配。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class GodotRuntimeV54Tests
{
    private static readonly string[] ExpectedLifecycleOrder =
    [
        "resolve-handler",
        "register-handler",
        "bind-gameplay-pause",
        "attach-bridge",
        "dispose-gameplay-pause",
        "unregister-handler",
        "detach-bridge",
    ];

    private static readonly string[] ExpectedRollbackOrder =
    [
        "register-handler",
        "bind-before-failure",
        "rolled-back-binding",
        "unregister-handler",
    ];

    /// <summary>验证接收 <c>Action&lt;UiRegistry, IServiceProvider&gt;</c> 的重载可从容器解析依赖并完成路由注册。</summary>
    [Test]
    public async Task AddGodotGameRuntime_WithDiRouteCallback_ShouldResolveDependencies()
    {
        var services = new ServiceCollection();
        var dependency = new StubRouteDependency("injected-token");
        services.AddSingleton(dependency);

        var route = new UiRoute<string>("di-page");
        string? observedToken = null;
        var dispatcher = new InlineGameDispatcher();

        services.AddGodotGameRuntime(
            dispatcher,
            (routes, provider) =>
            {
                var resolved = provider.GetRequiredService<StubRouteDependency>();
                routes.Register(route, (_, _, _) =>
                {
                    observedToken = resolved.Token;
                    return Task.FromResult<IUiView>(new StubView());
                });
            },
            Mock.Of<IUiHost>(),
            Mock.Of<ISceneFactory>(),
            Mock.Of<ISceneRoot>(),
            options: new GodotRuntimeOptions { WireUiInputBridge = false });

        var provider = services.BuildServiceProvider();
        await using var lifetime = provider.ConfigureAwait(false);
        var uiService = provider.GetRequiredService<IUiService>();
        _ = await uiService.PushAsync(route, "open").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(observedToken, Is.EqualTo("injected-token"));
            Assert.That(uiService.IsOpen("di-page"), Is.True);
            Assert.Throws<ArgumentNullException>(() =>
                new ServiceCollection().AddGodotGameRuntime(
                    dispatcher,
                    (Action<UiRegistry, IServiceProvider>)null!,
                    Mock.Of<IUiHost>(),
                    Mock.Of<ISceneFactory>(),
                    Mock.Of<ISceneRoot>()));
        });
    }

    /// <summary>验证同时接收 DI 路由回调与 DI 场景工厂回调的重载可延迟解析依赖、校验重复注册与空返回值。</summary>
    [Test]
    public async Task AddGodotGameRuntime_WithDiSceneFactoryCallback_ShouldResolveAndValidateDuplicates()
    {
        var services = new ServiceCollection();
        var dependency = new StubRouteDependency("scene-di");
        services.AddSingleton(dependency);

        var sceneFactoryResolved = false;
        var dispatcher = new InlineGameDispatcher();
        services.AddGodotGameRuntime(
            dispatcher,
            static (_, _) => { },
            Mock.Of<IUiHost>(),
            provider =>
            {
                var resolved = provider.GetRequiredService<StubRouteDependency>();
                sceneFactoryResolved = string.Equals(resolved.Token, "scene-di", StringComparison.Ordinal);
                return Mock.Of<ISceneFactory>();
            },
            Mock.Of<ISceneRoot>(),
            options: new GodotRuntimeOptions { WireUiInputBridge = false });

        var provider = services.BuildServiceProvider();
        await using var lifetime = provider.ConfigureAwait(false);
        var router = provider.GetRequiredService<ISceneRouter>();

        Assert.Multiple(() =>
        {
            Assert.That(router, Is.Not.Null);
            Assert.That(sceneFactoryResolved, Is.True);
        });

        var duplicateServices = new ServiceCollection();
        duplicateServices.AddSingleton(Mock.Of<ISceneRouter>());
        var originalCount = duplicateServices.Count;
        Assert.Throws<InvalidOperationException>(() =>
            duplicateServices.AddGodotGameRuntime(
                dispatcher,
                static (_, _) => { },
                Mock.Of<IUiHost>(),
                static _ => Mock.Of<ISceneFactory>(),
                Mock.Of<ISceneRoot>()));
        Assert.That(duplicateServices, Has.Count.EqualTo(originalCount));

        var nullFactoryServices = new ServiceCollection();
        nullFactoryServices.AddGodotGameRuntime(
            dispatcher,
            static (_, _) => { },
            Mock.Of<IUiHost>(),
            static _ => null!,
            Mock.Of<ISceneRoot>(),
            options: new GodotRuntimeOptions { WireUiInputBridge = false });
        var nullFactoryProvider = nullFactoryServices.BuildServiceProvider();
        await using var nullFactoryLifetime = nullFactoryProvider.ConfigureAwait(false);
        Assert.Throws<InvalidOperationException>(() => nullFactoryProvider.GetRequiredService<ISceneRouter>());
    }

    /// <summary>验证 v5.4.0 新增运行时暂停配置默认全部关闭以保持严格兼容，且 Clone 彼此隔离。</summary>
    [Test]
    public void GodotRuntimeOptions_V54PauseFlags_ShouldDefaultFalseAndCloneIndependently()
    {
        var defaults = new GodotRuntimeOptions();
        Assert.Multiple(() =>
        {
            Assert.That(defaults.PauseDuringTransition, Is.False);
            Assert.That(defaults.TransitionPauseGroup, Is.EqualTo(PauseGroup.Gameplay));
            Assert.That(defaults.BindSceneMountRootToGameplayPause, Is.False);
        });

        defaults.PauseDuringTransition = true;
        defaults.TransitionPauseGroup = PauseGroup.Global;
        defaults.BindSceneMountRootToGameplayPause = true;

        var clone = defaults.Clone();
        defaults.PauseDuringTransition = false;
        defaults.TransitionPauseGroup = PauseGroup.Gameplay;
        defaults.BindSceneMountRootToGameplayPause = false;

        Assert.Multiple(() =>
        {
            Assert.That(clone.PauseDuringTransition, Is.True);
            Assert.That(clone.TransitionPauseGroup, Is.EqualTo(PauseGroup.Global));
            Assert.That(clone.BindSceneMountRootToGameplayPause, Is.True);
        });
    }

    /// <summary>验证启用 <see cref="GodotRuntimeOptions.PauseDuringTransition" /> 后，转场协调器在帷幕期间自动暂停并恢复指定暂停组。</summary>
    [Test]
    public async Task AddGodotGameRuntime_PauseDuringTransition_ShouldPauseConfiguredGroupDuringCurtain()
    {
        var services = new ServiceCollection();
        var dispatcher = new InlineGameDispatcher();
        var curtain = new ObservingCurtain();

        services.AddGodotGameRuntime(
            dispatcher,
            new UiRegistry(),
            Mock.Of<IUiHost>(),
            Mock.Of<ISceneFactory>(),
            Mock.Of<ISceneRoot>(),
            curtain: curtain,
            options: new GodotRuntimeOptions
            {
                WireUiInputBridge = false,
                PauseDuringTransition = true,
                TransitionPauseGroup = PauseGroup.Global,
            });

        var provider = services.BuildServiceProvider();
        await using var lifetime = provider.ConfigureAwait(false);
        var pauseManager = provider.GetRequiredService<IPauseStackManager>();
        var coordinator = provider.GetRequiredService<ISceneTransitionCoordinator>();

        var pausedDuringAction = false;
        curtain.OnClose = () => curtain.PausedOnClose = pauseManager.IsPaused(PauseGroup.Global);
        curtain.OnOpen = () => curtain.PausedOnOpen = pauseManager.IsPaused(PauseGroup.Global);

        await coordinator.RunAsync(_ =>
        {
            pausedDuringAction = pauseManager.IsPaused(PauseGroup.Global);
            return Task.CompletedTask;
        }).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(curtain.PausedOnClose, Is.True);
            Assert.That(pausedDuringAction, Is.True);
            Assert.That(curtain.PausedOnOpen, Is.True);
            Assert.That(pauseManager.IsPaused(PauseGroup.Global), Is.False);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotRuntimeExtensions.GodotRuntimeBridgeLifecycle" /> 在启用玩法暂停绑定时，
    ///     先注册处理器再绑定场景根，停机时先释放绑定再注销处理器。
    /// </summary>
    [Test]
    public async Task GodotRuntimeBridgeLifecycle_BindGameplayPause_ShouldOrderInitializeAndDestroy()
    {
        var events = new List<string>();
        var dispatcher = new InlineGameDispatcher();
        var pauseManagerMock = new Mock<IPauseStackManager>();
        pauseManagerMock.Setup(m => m.RegisterHandler(It.IsAny<IPauseHandler>()))
            .Callback(() => events.Add("register-handler"));
        pauseManagerMock.Setup(m => m.UnregisterHandler(It.IsAny<IPauseHandler>()))
            .Callback(() => events.Add("unregister-handler"));
        var pauseManager = pauseManagerMock.Object;
        var handler = Mock.Of<IPauseHandler>();

        var lifecycle = new GodotRuntimeExtensions.GodotRuntimeBridgeLifecycle(
            dispatcher,
            pauseManager,
            resolvePauseHandler: () =>
            {
                events.Add("resolve-handler");
                return handler;
            },
            attachInputBridge: () =>
            {
                events.Add("attach-bridge");
                return () => events.Add("detach-bridge");
            },
            bindGameplayPause: (registeredHandler, manager) =>
            {
                Assert.That(registeredHandler, Is.SameAs(handler));
                Assert.That(manager, Is.SameAs(pauseManager));
                events.Add("bind-gameplay-pause");
                return new CallbackDisposable(() => events.Add("dispose-gameplay-pause"));
            });

        await lifecycle.InitializeAsync().ConfigureAwait(false);
        await lifecycle.DestroyAsync().ConfigureAwait(false);

        Assert.That(events, Is.EqualTo(ExpectedLifecycleOrder));
    }

    /// <summary>
    ///     验证当输入桥接挂载失败抛出异常时，停机清理仍会完整释放已创建的玩法暂停绑定并注销处理器。
    /// </summary>
    [Test]
    public async Task GodotRuntimeBridgeLifecycle_WhenAttachBridgeThrows_ShouldRollbackGameplayPauseBinding()
    {
        var rollbackEvents = new List<string>();
        var rollbackPauseMock = new Mock<IPauseStackManager>();
        rollbackPauseMock.Setup(m => m.RegisterHandler(It.IsAny<IPauseHandler>()))
            .Callback(() => rollbackEvents.Add("register-handler"));
        rollbackPauseMock.Setup(m => m.UnregisterHandler(It.IsAny<IPauseHandler>()))
            .Callback(() => rollbackEvents.Add("unregister-handler"));
        var handler = Mock.Of<IPauseHandler>();

        var failingLifecycle = new GodotRuntimeExtensions.GodotRuntimeBridgeLifecycle(
            new InlineGameDispatcher(),
            rollbackPauseMock.Object,
            resolvePauseHandler: () => handler,
            attachInputBridge: () => throw new InvalidOperationException("Simulated bridge failure."),
            bindGameplayPause: (_, _) =>
            {
                rollbackEvents.Add("bind-before-failure");
                return new CallbackDisposable(() => rollbackEvents.Add("rolled-back-binding"));
            });

        _ = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            failingLifecycle.InitializeAsync()).ConfigureAwait(false);
        await failingLifecycle.DestroyAsync().ConfigureAwait(false);

        Assert.That(rollbackEvents, Is.EqualTo(ExpectedRollbackOrder));
    }

    /// <summary>
    ///     验证 <see cref="GodotRuntimeExtensions.GodotRuntimeBridgeLifecycle.SharedPauseBindingRegistry{THandler, TTarget}" />
    ///     对共享 <c>(handler, target)</c> 暂停绑定执行引用计数，仅在最后一个运行时释放租约后才真正解绑，且租约释放幂等。
    /// </summary>
    [Test]
    public void SharedPauseBindingRegistry_ShouldKeepBindingActiveUntilLastRuntimeReleases()
    {
        var registry = new GodotRuntimeExtensions.GodotRuntimeBridgeLifecycle.SharedPauseBindingRegistry<object, object>();
        var handler = new object();
        var target = new object();
        var created = 0;
        var disposed = 0;

        IDisposable CreateBinding()
        {
            created++;
            return new CallbackDisposable(() => disposed++);
        }

        var lease1 = registry.Acquire(handler, target, CreateBinding);
        var lease2 = registry.Acquire(handler, target, CreateBinding);

        var createdWhileShared = created;
        lease1.Dispose();
        lease1.Dispose();
        var disposedAfterFirst = disposed;
        var activeAfterFirst = registry.ActiveBindingCount;

        lease2.Dispose();
        var disposedAfterSecond = disposed;
        var activeAfterSecond = registry.ActiveBindingCount;

        using var lease3 = registry.Acquire(handler, target, CreateBinding);

        Assert.Multiple(() =>
        {
            Assert.That(createdWhileShared, Is.EqualTo(1));
            Assert.That(disposedAfterFirst, Is.Zero);
            Assert.That(activeAfterFirst, Is.EqualTo(1));
            Assert.That(disposedAfterSecond, Is.EqualTo(1));
            Assert.That(activeAfterSecond, Is.Zero);
            Assert.That(created, Is.EqualTo(2));
        });
    }

    private sealed record StubRouteDependency(string Token);

    private sealed class StubView : IUiView
    {
        public bool IsAlive => true;

        public Task OpenAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task CloseAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void SetVisible(bool visible)
        {
        }

        public void SetActive(bool active)
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class ObservingCurtain : ISceneTransitionCurtain
    {
        public Action? OnClose
        {
            get; set;
        }

        public Action? OnOpen
        {
            get; set;
        }

        public bool PausedOnClose
        {
            get; set;
        }

        public bool PausedOnOpen
        {
            get; set;
        }

        public Task CloseAsync(CancellationToken cancellationToken = default)
        {
            OnClose?.Invoke();
            return Task.CompletedTask;
        }

        public Task OpenAsync(CancellationToken cancellationToken = default)
        {
            OnOpen?.Invoke();
            return Task.CompletedTask;
        }
    }

    private sealed class CallbackDisposable(Action onDispose) : IDisposable
    {
        public void Dispose() => onDispose();
    }
}
