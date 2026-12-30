// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Abstractions.Pause;
using GFramework.Core.Architectures;
using GFramework.Game.Abstractions.Input;
using GFramework.Godot.Localization;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Scene;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.Runtime;
using GFramework.Game.UI;
using GFramework.Godot.Host;
using GFramework.Godot.Pause;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;
using GFramework.Godot.UI;
using GFramework.Godot.Acceptance;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace GFramework.Godot.Tests.Host;

/// <summary>通过公开组合根检查容器解析、转场和重复装配，所有宿主对象均由测试借出。</summary>
[TestFixture]
[Category("Integration")]
public sealed class GodotRuntimeExtensionsTests
{
    /// <summary>未配置帷幕时仍可独立解析调度器、页面和场景。</summary>
    /// <returns>断言及异步清理全部完成时结束的任务。</returns>
    [Test]
    public async Task RegistersRuntimeWithoutTransition()
    {
        var services = new ServiceCollection();
        var dispatcher = new InlineGameDispatcher();
        var configured = services.AddGodotGameRuntime(dispatcher, new UiRegistry(), Mock.Of<IUiHost>(),
            Mock.Of<ISceneFactory>(), Mock.Of<ISceneRoot>());
        Assert.That(configured, Is.SameAs(services));
        var provider = services.BuildServiceProvider();
        await using var lifetime = provider.ConfigureAwait(false);
        Assert.That(provider.GetRequiredService<IGameDispatcher>(), Is.SameAs(dispatcher));
        Assert.That(provider.GetRequiredService<IPauseStackManager>(), Is.Not.Null);
        Assert.That(provider.GetRequiredService<IUiService>(), Is.SameAs(provider.GetRequiredService<IUiService>()));
        Assert.That(provider.GetRequiredService<ISceneRouter>(), Is.SameAs(provider.GetRequiredService<ISceneRouter>()));
        Assert.That(provider.GetService<ISceneTransitionCoordinator>(), Is.Null);
    }

    /// <summary>验证 AddGodotGameRuntime 支持通过 GodotRuntimeOptions 关闭 WireUiInputBridge 并自动装配 IPauseStackManager 与 IGodotUiInputBridgeAccessor。</summary>
    /// <returns>断言及异步清理全部完成时结束的任务。</returns>
    [Test]
    public async Task RegistersRuntimeWithWireInputBridgeDisabled()
    {
        var services = new ServiceCollection();
        services.AddGodotGameRuntime(
            new InlineGameDispatcher(),
            new UiRegistry(),
            Mock.Of<IUiHost>(),
            Mock.Of<ISceneFactory>(),
            Mock.Of<ISceneRoot>(),
            options: new GodotRuntimeOptions
            {
                WireUiInputBridge = false,
            });
        var provider = services.BuildServiceProvider();
        await using var lifetime = provider.ConfigureAwait(false);
        var accessor = provider.GetRequiredService<IGodotUiInputBridgeAccessor>();
        Assert.Multiple(() =>
        {
            Assert.That(provider.GetService<IPauseStackManager>(), Is.Not.Null);
            Assert.That(provider.GetRequiredService<IUiService>(), Is.Not.Null);
            Assert.That(accessor.Current, Is.Null);
            Assert.That(accessor.IsAttached, Is.False);
        });
    }

    /// <summary>验证 GodotRuntimeOptions 默认值、空值守卫与快照隔离。</summary>
    [Test]
    public void GodotRuntimeOptions_Should_HonorDefaultsAndIsolateClones()
    {
        var options = new GodotRuntimeOptions();
        Assert.Multiple(() =>
        {
            Assert.That(options.WireUiInputBridge, Is.True);
            Assert.That(options.UiInputBridge.CancelAction, Is.EqualTo("ui_cancel"));
            Assert.That(options.UiInputBridge.ConfirmAction, Is.EqualTo("ui_accept"));
            Assert.That(options.UiInputBridge.NavigationActions, Is.Null);
            Assert.That(options.UiInputBridge.DispatchInInputPhase, Is.True);
            Assert.That(options.UiInputBridge.GateWorldInput, Is.True);
            Assert.That(options.UiInputBridge.EnableFocusRecovery, Is.True);
            Assert.Throws<ArgumentNullException>(() => options.UiInputBridge = null!);
        });

        options.UiInputBridge.CancelAction = "pause_toggle";
        options.UiInputBridge.ConfirmAction = "confirm_action";
        options.UiInputBridge.NavigationActions = ["nav_up", "nav_down"];
        options.UiInputBridge.EnableFocusRecovery = false;
        var clone = options.Clone();
        options.WireUiInputBridge = false;
        options.UiInputBridge.CancelAction = "mutated_after_clone";

        Assert.Multiple(() =>
        {
            Assert.That(clone.WireUiInputBridge, Is.True);
            Assert.That(clone.UiInputBridge.CancelAction, Is.EqualTo("pause_toggle"));
            Assert.That(clone.UiInputBridge.ConfirmAction, Is.EqualTo("confirm_action"));
            Assert.That(clone.UiInputBridge.NavigationActions, Is.EqualTo((string[])["nav_up", "nav_down"]));
            Assert.That(clone.UiInputBridge.EnableFocusRecovery, Is.False);
        });
    }

    /// <summary>验证输入桥接动作边界解析优先级（显式覆盖 &gt; GodotGameHost 边界 &gt; 回退执行器）与导航动作规范化。</summary>
    [Test]
    public void ResolveBridgeRunAction_And_NavigationActions_Should_FollowPrecedence()
    {
        var explicitCalls = 0;
        var hostBoundaryCalls = 0;
        var fallbackCalls = 0;
        var hostRoot = new StubHostActionSceneRoot(() => hostBoundaryCalls++);
        var plainRoot = Mock.Of<ISceneRoot>();

        var explicitRunner = GodotRuntimeExtensions.ResolveBridgeRunAction(
            new GodotUiInputBridgeOptions { RunAction = _ => explicitCalls++ },
            hostRoot,
            _ => fallbackCalls++);
        explicitRunner(static () => Task.CompletedTask);

        var hostRunner = GodotRuntimeExtensions.ResolveBridgeRunAction(
            new GodotUiInputBridgeOptions(),
            hostRoot,
            _ => fallbackCalls++);
        hostRunner(static () => Task.CompletedTask);

        var fallbackRunner = GodotRuntimeExtensions.ResolveBridgeRunAction(
            new GodotUiInputBridgeOptions(),
            plainRoot,
            _ => fallbackCalls++);
        fallbackRunner(static () => Task.CompletedTask);

        var navDefault = GodotUiInputBridge.ResolveNavigationActionNames(configuredActions: null);
        var navEmpty = GodotUiInputBridge.ResolveNavigationActionNames([]);
        var navCustom = GodotUiInputBridge.ResolveNavigationActionNames([" move_up ", " ", "move_down", "move_up"]);

        Assert.Multiple(() =>
        {
            Assert.That(explicitCalls, Is.EqualTo(1));
            Assert.That(hostBoundaryCalls, Is.EqualTo(1));
            Assert.That(fallbackCalls, Is.EqualTo(1));
            Assert.That(navDefault, Has.Count.EqualTo(7));
            Assert.That(navEmpty, Is.Empty);
            Assert.That(navCustom, Is.EqualTo((string[])["move_up", "move_down"]));
        });
    }

    /// <summary>验证关闭确认（IsClosing == true）打开路由对话框时，默认桥接仍能将 Cancel 派发给对话框而不死锁，且无对话框时不触发未处理取消。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task ResolveBridgeRunAction_DuringConfirmShutdownDialog_Should_DispatchCancelWithoutDeadlock()
    {
        var (lifecycle, hostRoot, uiService, confirmRoute) = await CreateDialogHostFixtureAsync().ConfigureAwait(false);
        await using var uiScope = uiService.ConfigureAwait(false);

        var shutdownCoreRan = false;
        var runSemantic = GodotRuntimeExtensions.ResolveBridgeSemanticAction(
            new GodotUiInputBridgeOptions(),
            hostRoot,
            uiService,
            static _ => Assert.Fail("Host boundary should handle UI bridge execution."));

        var shutdownTask = lifecycle.RequestShutdownAsync(
            confirmShutdownAsync: async () =>
            {
                var decision = await uiService.ShowDialogAsync(confirmRoute).ConfigureAwait(false);
                return decision.Accepted && decision.Value;
            },
            shutdownCoreAsync: () =>
            {
                shutdownCoreRan = true;
                return Task.CompletedTask;
            });

        await WaitForConditionAsync(() => lifecycle.IsClosing && GodotUiInputBridge.HasCapturingView(uiService.Snapshot, UiInputAction.Cancel))
            .ConfigureAwait(false);

        // 模拟按下 Cancel：虽然 lifecycle.IsClosing == true，但对话框捕获了 Cancel，必须放行至 UI 服务关闭对话框且禁止未处理回退。
        var allowUnhandledObserved = true;
        runSemantic(UiInputAction.Cancel, async allowUnhandled =>
        {
            allowUnhandledObserved = allowUnhandled;
            _ = await uiService.DispatchActionAsync(UiInputAction.Cancel).ConfigureAwait(false);
        });
        await shutdownTask.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        // 当关闭确认没有打开任何对话框时，未处理的 Cancel 不应绕过宿主关闭门控执行。
        var unhandledCalled = 0;
        var holdConfirm = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondShutdown = lifecycle.RequestShutdownAsync(
            confirmShutdownAsync: () => holdConfirm.Task,
            shutdownCoreAsync: static () => Task.CompletedTask);
        runSemantic(UiInputAction.Cancel, _ =>
        {
            unhandledCalled++;
            return Task.CompletedTask;
        });
        holdConfirm.TrySetResult(false);
        await secondShutdown.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(shutdownCoreRan, Is.False);
            Assert.That(lifecycle.IsClosing, Is.False);
            Assert.That(allowUnhandledObserved, Is.False);
            Assert.That(unhandledCalled, Is.Zero);
        });
    }

    /// <summary>验证受控动作（RequestAction）等待 ShowDialogAsync 期间，默认桥接仍可将 Cancel 派发给该对话框而不死锁。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task ResolveBridgeRunAction_DuringActiveRequestActionDialog_Should_DispatchCancelWithoutDeadlock()
    {
        var (lifecycle, hostRoot, uiService, confirmRoute) = await CreateDialogHostFixtureAsync().ConfigureAwait(false);
        await using var uiScope = uiService.ConfigureAwait(false);

        DialogResult<bool> observedResult = default;
        var runSemantic = GodotRuntimeExtensions.ResolveBridgeSemanticAction(
            new GodotUiInputBridgeOptions(),
            hostRoot,
            uiService,
            static _ => Assert.Fail("Host boundary should handle UI bridge execution."));

        var admitted = lifecycle.TryRequestAction(async () =>
        {
            observedResult = await uiService.ShowDialogAsync(confirmRoute).ConfigureAwait(false);
        });

        await WaitForConditionAsync(() => lifecycle.IsActionRunning && GodotUiInputBridge.HasCapturingView(uiService.Snapshot, UiInputAction.Cancel))
            .ConfigureAwait(false);

        runSemantic(UiInputAction.Cancel, async _ => _ = await uiService.DispatchActionAsync(UiInputAction.Cancel).ConfigureAwait(false));
        await lifecycle.WaitForCurrentActionAsync().WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(admitted, Is.True);
            Assert.That(observedResult.Accepted, Is.False);
            Assert.That(lifecycle.IsActionRunning, Is.False);
            Assert.That(lifecycle.HasFailed, Is.False);
        });
    }

    /// <summary>验证宿主繁忙或关闭确认期间，若活跃视图仅捕获 Confirm 而不捕获 Cancel，则 Confirm 正常放行，而 Cancel 被阻断且绝不触发 UnhandledCancelAsync。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task ResolveBridgeSemanticAction_WhenActiveViewCapturesOnlyConfirm_Should_AllowConfirmAndBlockCancelDuringBusyHost()
    {
        var lifecycle = new GodotHostLifecycle();
        await lifecycle.StartAsync(static () => Task.CompletedTask).ConfigureAwait(false);
        var hostRoot = new LifecycleBackedSceneRoot(lifecycle);
        var confirmOnlyRoute = new UiDialogRoute<bool>("confirm_only", new UiRouteOptions
        {
            Kind = UiRouteKind.Window,
            Modal = true,
            AllowBack = false,
            CapturedActions = UiInputActionMask.Confirm,
        });
        var registry = new UiRegistry().Register(
            confirmOnlyRoute,
            static (ctx, _) => Task.FromResult<IUiView>(new ConfirmActionDialogView(ctx)));
        var uiService = new UiService(registry, Mock.Of<IUiHost>(), new InlineGameDispatcher());
        await using var uiScope = uiService.ConfigureAwait(false);

        var runSemantic = GodotRuntimeExtensions.ResolveBridgeSemanticAction(
            new GodotUiInputBridgeOptions(),
            hostRoot,
            uiService,
            static _ => Assert.Fail("Host boundary should handle UI bridge execution."));

        DialogResult<bool> observedResult = default;
        var admitted = lifecycle.TryRequestAction(async () =>
        {
            observedResult = await uiService.ShowDialogAsync(confirmOnlyRoute).ConfigureAwait(false);
        });

        await WaitForConditionAsync(() => lifecycle.IsActionRunning && GodotUiInputBridge.HasCapturingView(uiService.Snapshot, UiInputAction.Confirm))
            .ConfigureAwait(false);

        // Cancel 未被该视图捕获且宿主繁忙：既不应放行，也绝不可调用 UnhandledCancelAsync。
        var unhandledCancelCalls = 0;
        runSemantic(UiInputAction.Cancel, async allowUnhandled =>
        {
            if (!await uiService.DispatchActionAsync(UiInputAction.Cancel).ConfigureAwait(false) && allowUnhandled)
            {
                unhandledCancelCalls++;
            }
        });

        // Confirm 被该视图捕获：放行并完成对话框。
        runSemantic(UiInputAction.Confirm, async _ => _ = await uiService.DispatchActionAsync(UiInputAction.Confirm).ConfigureAwait(false));
        await lifecycle.WaitForCurrentActionAsync().WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(admitted, Is.True);
            Assert.That(unhandledCancelCalls, Is.Zero);
            Assert.That(observedResult.Accepted, Is.True);
            Assert.That(observedResult.Value, Is.True);
            Assert.That(lifecycle.IsActionRunning, Is.False);
        });
    }

    /// <summary>验证外部移除或释放输入桥接节点时，离树清理与存活校验会同步清空 GodotUiRoot.InputBridge 与 IGodotUiInputBridgeAccessor，且不影响已被替换的新桥接。</summary>
    [Test]
    public void BridgeExitCleanup_And_AccessorValidity_Should_ClearPublishedReferencesWhenRemovedOrInvalidated()
    {
        var uiRoot = CreateManagedShell<GodotUiRoot>();
        var bridge1 = CreateManagedShell<GodotUiInputBridge>();
        var bridge2 = CreateManagedShell<GodotUiInputBridge>();
        var isBridgeValid = true;
        var accessor = new GodotRuntimeExtensions.GodotUiInputBridgeAccessor(_ => isBridgeValid);

        uiRoot.InputBridge = bridge1;
        accessor.SetCurrent(bridge1);
        GodotRuntimeExtensions.AttachBridgeExitCleanup(bridge1, accessor, uiRoot.ClearOwnedInputBridge);

        Assert.Multiple(() =>
        {
            Assert.That(accessor.IsAttached, Is.True);
            Assert.That(accessor.Current, Is.SameAs(bridge1));
            Assert.That(uiRoot.RawInputBridge, Is.SameAs(bridge1));
        });

        // 模拟外部调用 RemoveChild / QueueFree 触发 _ExitTree。
        bridge1.NotifyExitedTree();
        Assert.Multiple(() =>
        {
            Assert.That(accessor.IsAttached, Is.False);
            Assert.That(accessor.Current, Is.Null);
            Assert.That(uiRoot.RawInputBridge, Is.Null);
        });

        // 同实例保护：旧桥接离树不得清空调用方已替换上的新桥接。
        uiRoot.InputBridge = bridge2;
        accessor.SetCurrent(bridge2);
        GodotRuntimeExtensions.AttachBridgeExitCleanup(bridge1, accessor, uiRoot.ClearOwnedInputBridge);
        bridge1.NotifyExitedTree();
        Assert.Multiple(() =>
        {
            Assert.That(accessor.Current, Is.SameAs(bridge2));
            Assert.That(uiRoot.RawInputBridge, Is.SameAs(bridge2));
        });

        // 即使尚未触发 _ExitTree（例如同帧 QueueFree），访问器的存活校验也会立即返回 null 并自愈清空槽位。
        isBridgeValid = false;
        Assert.Multiple(() =>
        {
            Assert.That(accessor.Current, Is.Null);
            Assert.That(accessor.IsAttached, Is.False);
        });
    }

    /// <summary>验证在销毁已发生后迟到的 InitializeAsync 不会再注册暂停处理器或挂载输入桥接。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task GodotRuntimeBridgeLifecycle_Should_IgnoreInitializeAfterDestroy()
    {
        using var dispatcher = new DedicatedThreadGameDispatcher();
        var pauseManager = new Mock<IPauseStackManager>();
        var resolvedPause = 0;
        var attachedBridge = 0;

        var lifecycle = new GodotRuntimeExtensions.GodotRuntimeBridgeLifecycle(
            dispatcher,
            pauseManager.Object,
            () =>
            {
                resolvedPause++;
                return Mock.Of<IPauseHandler>();
            },
            () =>
            {
                attachedBridge++;
                return static () => { };
            });

        await lifecycle.DestroyAsync().ConfigureAwait(false);
        await lifecycle.InitializeAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(resolvedPause, Is.Zero);
            Assert.That(attachedBridge, Is.Zero);
            pauseManager.Verify(m => m.RegisterHandler(It.IsAny<IPauseHandler>()), Times.Never);
        });
    }

    /// <summary>可选转场由同一容器管理，验收模式只跳过动画。</summary>
    /// <param name="skip">是否跳过帷幕动画。</param>
    /// <returns>断言及异步清理全部完成时结束的任务。</returns>
    [TestCase(false)]
    [TestCase(true)]
    public async Task RoutesTransitionThroughConfiguredCurtain(bool skip)
    {
        var curtain = new Mock<ISceneTransitionCurtain>();
        var services = new ServiceCollection();
        services.AddGodotGameRuntime(new InlineGameDispatcher(), new UiRegistry(), Mock.Of<IUiHost>(),
            Mock.Of<ISceneFactory>(), Mock.Of<ISceneRoot>(), curtain.Object, skip);
        var provider = services.BuildServiceProvider();
        await using var lifetime = provider.ConfigureAwait(false);
        var coordinator = provider.GetRequiredService<ISceneTransitionCoordinator>();
        var count = 0;
        await coordinator.RunAsync(_ =>
        {
            count++;
            return Task.CompletedTask;
        }).ConfigureAwait(false);
        Assert.That(count, Is.EqualTo(1));
        var times = skip ? Times.Never() : Times.Once();
        curtain.Verify(c => c.CloseAsync(It.IsAny<CancellationToken>()), times);
        curtain.Verify(c => c.OpenAsync(It.IsAny<CancellationToken>()), times);
    }

    /// <summary>拒绝重复注册时，保留现有调度器和服务集合，不残留部分登记。</summary>
    [Test]
    public void RejectsDuplicateWithoutChangingServices()
    {
        var dispatcher = new InlineGameDispatcher();
        var services = new ServiceCollection();
        void Register() => services.AddGodotGameRuntime(dispatcher, new UiRegistry(), Mock.Of<IUiHost>(),
            Mock.Of<ISceneFactory>(), Mock.Of<ISceneRoot>());
        Register();
        var before = services.ToArray();
        Assert.Throws<InvalidOperationException>(Register);
        Assert.That(services, Is.EqualTo(before));

        services.Clear();
        services.AddGameScenes(Mock.Of<ISceneFactory>(), Mock.Of<ISceneRoot>(), dispatcher);
        var scenesOnly = services.ToArray();
        Assert.Throws<InvalidOperationException>(Register);
        Assert.That(services, Is.EqualTo(scenesOnly));
    }

    /// <summary>验收存储与可选设置应用器可在不启动引擎的条件下装配。</summary>
    [Test]
    public void CreatesOnlySelectedSettingsApplicators()
    {
        var mode = new GodotAcceptance(["--smoke"]);
        var serializer = GodotTestsJsonContext.CreateSerializer();
        var model = GodotSettings.CreateModel(mode.CreateStorage(serializer), serializer, "settings.json",
            new InlineGameDispatcher(), audio: new AudioBusMap());
        Assert.That(model.GetApplicator<GodotAudioSettings>(), Is.Not.Null);
        Assert.That(model.GetApplicator<GodotGraphicsSettings>(), Is.Null);

        var all = GodotSettings.CreateModel(mode.CreateStorage(serializer), serializer, "all.json",
            new InlineGameDispatcher(), audio: new AudioBusMap(),
            localization: (new LocalizationMap(), new GodotLocalizationService()),
            input: Mock.Of<IInputBindingStore>(), graphics: new GodotGraphicsSettingsOptions());
        Assert.That(all.GetApplicator<GodotAudioSettings>(), Is.Not.Null);
        Assert.That(all.GetApplicator<GodotGraphicsSettings>(), Is.Not.Null);
        Assert.That(all.GetApplicator<GodotInputBindingsSettings>(), Is.Not.Null);
        Assert.That(all.GetApplicator<GodotLocalizationSettings>(), Is.Not.Null);
    }

    /// <summary>验证桥接组件从工作线程启动与销毁时，暂停处理器与输入桥接的所有回调均派发到调度器宿主线程且销毁幂等。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task GodotRuntimeBridgeLifecycle_Should_MarshalInitializeAndDestroyOntoDispatcherThread()
    {
        using var dispatcher = new DedicatedThreadGameDispatcher();
        var pauseManager = new Mock<IPauseStackManager>();
        var pauseHandler = Mock.Of<IPauseHandler>();
        var callThreads = new List<(string Step, int ThreadId)>();
        var dispatchCountBeforeSecondDestroy = 0;

        var lifecycle = new GodotRuntimeExtensions.GodotRuntimeBridgeLifecycle(
            dispatcher,
            pauseManager.Object,
            () =>
            {
                callThreads.Add(("resolvePause", Environment.CurrentManagedThreadId));
                return pauseHandler;
            },
            () =>
            {
                callThreads.Add(("attachBridge", Environment.CurrentManagedThreadId));
                return () => callThreads.Add(("detachBridge", Environment.CurrentManagedThreadId));
            });

        pauseManager
            .Setup(m => m.RegisterHandler(pauseHandler))
            .Callback(() => callThreads.Add(("registerPause", Environment.CurrentManagedThreadId)));
        pauseManager
            .Setup(m => m.UnregisterHandler(pauseHandler))
            .Callback(() => callThreads.Add(("unregisterPause", Environment.CurrentManagedThreadId)));

        await Task.Run(() => lifecycle.InitializeAsync()).ConfigureAwait(false);
        await Task.Run(() => lifecycle.DestroyAsync().AsTask()).ConfigureAwait(false);
        dispatchCountBeforeSecondDestroy = dispatcher.InvokeCount;
        await Task.Run(() => lifecycle.DestroyAsync().AsTask()).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(callThreads.Select(item => item.Step), Is.EqualTo((string[])
            [
                "resolvePause",
                "registerPause",
                "attachBridge",
                "unregisterPause",
                "detachBridge",
            ]));
            Assert.That(callThreads.TrueForAll(item => item.ThreadId == dispatcher.ThreadId), Is.True);
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(dispatchCountBeforeSecondDestroy));
            pauseManager.Verify(m => m.RegisterHandler(pauseHandler), Times.Once);
            pauseManager.Verify(m => m.UnregisterHandler(pauseHandler), Times.Once);
        });
    }

    /// <summary>验证注销暂停处理器抛出已释放或非预期异常时，输入桥接仍会在宿主线程执行解绑。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task GodotRuntimeBridgeLifecycle_Should_StillDetachBridgeWhenPauseUnregisterThrows()
    {
        using var dispatcher = new DedicatedThreadGameDispatcher();
        var pauseHandler = Mock.Of<IPauseHandler>();

        var disposedPause = new Mock<IPauseStackManager>();
        disposedPause
            .Setup(m => m.UnregisterHandler(pauseHandler))
            .Throws(new ObjectDisposedException("pause"));
        var detachedOnDisposed = -1;
        var disposedLifecycle = new GodotRuntimeExtensions.GodotRuntimeBridgeLifecycle(
            dispatcher,
            disposedPause.Object,
            () => pauseHandler,
            () => () => detachedOnDisposed = Environment.CurrentManagedThreadId);
        await disposedLifecycle.InitializeAsync().ConfigureAwait(false);
        await Task.Run(() => disposedLifecycle.DestroyAsync().AsTask()).ConfigureAwait(false);

        var failingPause = new Mock<IPauseStackManager>();
        failingPause
            .Setup(m => m.UnregisterHandler(pauseHandler))
            .Throws(new InvalidOperationException("unregister-boom"));
        var detachedOnFailure = -1;
        var failingLifecycle = new GodotRuntimeExtensions.GodotRuntimeBridgeLifecycle(
            dispatcher,
            failingPause.Object,
            () => pauseHandler,
            () => () => detachedOnFailure = Environment.CurrentManagedThreadId);
        await failingLifecycle.InitializeAsync().ConfigureAwait(false);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Task.Run(() => failingLifecycle.DestroyAsync().AsTask())).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(detachedOnDisposed, Is.EqualTo(dispatcher.ThreadId));
            Assert.That(error?.Message, Is.EqualTo("unregister-boom"));
            Assert.That(detachedOnFailure, Is.EqualTo(dispatcher.ThreadId));
        });
    }

    /// <summary>验证预取消令牌不会派发到宿主线程，且部分初始化失败后销毁仍会在宿主线程回滚注销暂停处理器。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task GodotRuntimeBridgeLifecycle_Should_RollbackPauseHandlerOnPartialInitFailure_AndRespectPreCancellation()
    {
        using var dispatcher = new DedicatedThreadGameDispatcher();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync().ConfigureAwait(false);

        var pauseManager = new Mock<IPauseStackManager>();
        var pauseHandler = Mock.Of<IPauseHandler>();
        var unregisteredThread = -1;
        pauseManager
            .Setup(m => m.UnregisterHandler(pauseHandler))
            .Callback(() => unregisteredThread = Environment.CurrentManagedThreadId);

        var lifecycle = new GodotRuntimeExtensions.GodotRuntimeBridgeLifecycle(
            dispatcher,
            pauseManager.Object,
            () => pauseHandler,
            () => throw new InvalidOperationException("bridge-attach-boom"));

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => lifecycle.InitializeAsync(cancelled.Token)).ConfigureAwait(false);
        Assert.That(dispatcher.InvokeCount, Is.Zero);

        var initError = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Task.Run(() => lifecycle.InitializeAsync(CancellationToken.None), CancellationToken.None)).ConfigureAwait(false);
        await Task.Run(() => lifecycle.DestroyAsync().AsTask(), CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(initError?.Message, Is.EqualTo("bridge-attach-boom"));
            Assert.That(unregisteredThread, Is.EqualTo(dispatcher.ThreadId));
            pauseManager.Verify(m => m.RegisterHandler(pauseHandler), Times.Once);
            pauseManager.Verify(m => m.UnregisterHandler(pauseHandler), Times.Once);
        });
    }

    /// <summary>验证存在异步前置组件切换线程后，Architecture 会在启动阶段经调度器派发桥接组件初始化并安全完成销毁。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task AddGodotGameRuntime_ArchitectureLifecycle_Should_DispatchBridgeStartupAcrossAsyncPreComponent()
    {
        using var dispatcher = new DedicatedThreadGameDispatcher();
        var arch = new BridgeDispatchTestArchitecture(dispatcher);

        await arch.InitializeAsync().ConfigureAwait(false);
        var startupDispatchCount = dispatcher.InvokeCount;
        var startupCallbackThreads = dispatcher.SnapshotCallbackThreads();
        await arch.DestroyAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            // 仅在 InitializeAsync 期间断言调度次数，避免 DestroyAsync 中暂停管理器的释放调用掩盖桥接启动派发缺失。
            Assert.That(startupDispatchCount, Is.EqualTo(1));
            Assert.That(startupCallbackThreads, Is.EqualTo((int[])[dispatcher.ThreadId]));
            Assert.That(arch.PreComponentCompletedOnThreadId, Is.Not.EqualTo(dispatcher.ThreadId));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotPauseHandler.SceneTreeRegistrationTracker{TTree, THandler}" /> 按场景树独立追踪主暂停处理器，
    ///     不覆写既有主实例，并在显式解除追踪后允许重新登记。
    /// </summary>
    [Test]
    public void GodotPauseHandler_TreeRegistrationTracker_Should_TrackPrimaryPerSceneTree()
    {
        var tracker = new GodotPauseHandler.SceneTreeRegistrationTracker<object, IPauseHandler>();
        var treeA = new object();
        var treeB = new object();
        var primaryHandler = Mock.Of<IPauseHandler>();
        var duplicateHandler = Mock.Of<IPauseHandler>();
        var treeBHandler = Mock.Of<IPauseHandler>();

        Assert.Multiple(() =>
        {
            Assert.That(tracker.TryTrackPrimary(treeA, primaryHandler), Is.True);
            Assert.That(tracker.TryTrackPrimary(treeA, duplicateHandler), Is.False);
            Assert.That(tracker.TryGetPrimary(treeA, out var resolvedA), Is.True);
            Assert.That(resolvedA, Is.SameAs(primaryHandler));
            Assert.That(tracker.TryTrackPrimary(treeB, treeBHandler), Is.True);
            Assert.That(tracker.UntrackPrimary(treeA, duplicateHandler), Is.False);
            Assert.That(tracker.UntrackPrimary(treeA, primaryHandler), Is.True);
            Assert.That(tracker.TryTrackPrimary(treeA, duplicateHandler), Is.True);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotRuntimeExtensions.GodotRuntimeBridgeLifecycle" /> 按 <c>(IPauseStackManager, SceneTree)</c>
    ///     执行共享引用计数去重：首个运行时停机但第二个运行时仍存活时绝不提前注销共享处理器，直到最后一个运行时停止后才注销一次；
    ///     并验证借用的外部手动处理器在运行时停机时保持原样不被注销。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotPauseHandler_PerSceneTreeDeduplication_Should_ReleaseOnlyOnLastUserAndKeepBorrowedIntact()
    {
        using var dispatcher = new DedicatedThreadGameDispatcher();
        var tracker = new GodotPauseHandler.SceneTreeRegistrationTracker<object, IPauseHandler>();
        var sharedTree = new object();
        var borrowedTree = new object();
        var sharedHandler = Mock.Of<IPauseHandler>();
        var borrowedManualHandler = Mock.Of<IPauseHandler>();
        tracker.TryTrackPrimary(sharedTree, sharedHandler, isRuntimeManaged: true);
        tracker.TryTrackPrimary(borrowedTree, borrowedManualHandler, isRuntimeManaged: false);

        var pauseManager = new Mock<IPauseStackManager>();
        var registerCount = 0;
        var unregisterCount = 0;
        pauseManager.Setup(m => m.RegisterHandler(It.IsAny<IPauseHandler>())).Callback(() => registerCount++);
        pauseManager.Setup(m => m.UnregisterHandler(It.IsAny<IPauseHandler>())).Callback(() => unregisterCount++);

        var first = CreateTrackedPauseLifecycle(dispatcher, pauseManager.Object, tracker, sharedTree);
        var second = CreateTrackedPauseLifecycle(dispatcher, pauseManager.Object, tracker, sharedTree);
        var borrowed = CreateTrackedPauseLifecycle(dispatcher, pauseManager.Object, tracker, borrowedTree);

        await first.InitializeAsync().ConfigureAwait(false);
        await second.InitializeAsync().ConfigureAwait(false);
        await borrowed.InitializeAsync().ConfigureAwait(false);

        await first.DestroyAsync().ConfigureAwait(false);
        await first.DestroyAsync().ConfigureAwait(false);
        var unregisterWhileSecondStillAlive = unregisterCount;

        await borrowed.DestroyAsync().ConfigureAwait(false);
        var unregisterAfterBorrowedDestroy = unregisterCount;

        await second.DestroyAsync().ConfigureAwait(false);
        var unregisterAfterLastSharedDestroy = unregisterCount;

        Assert.Multiple(() =>
        {
            Assert.That(registerCount, Is.EqualTo(2));
            Assert.That(unregisterWhileSecondStillAlive, Is.Zero);
            Assert.That(unregisterAfterBorrowedDestroy, Is.Zero);
            Assert.That(unregisterAfterLastSharedDestroy, Is.EqualTo(1));
            pauseManager.Verify(m => m.RegisterHandler(sharedHandler), Times.Once);
            pauseManager.Verify(m => m.UnregisterHandler(sharedHandler), Times.Once);
            pauseManager.Verify(m => m.UnregisterHandler(borrowedManualHandler), Times.Never);
        });
    }

    /// <summary>
    ///     验证两个独立运行时容器为同一 <c>(IPauseStackManager, SceneTree)</c> 传入不同 DI 暂停处理器实例时，
    ///     第二个运行时会保留共享注册返回的原始处理器句柄，从而在两个运行时全部停机后正确将引用计数归零并注销原始处理器。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotPauseHandler_DistinctHandlersForSameTree_Should_ReleaseSharedOriginalWhenLastStops()
    {
        using var dispatcher = new DedicatedThreadGameDispatcher();
        var tracker = new GodotPauseHandler.SceneTreeRegistrationTracker<object, IPauseHandler>();
        var sharedTree = new object();
        var handlerA = Mock.Of<IPauseHandler>();
        var handlerB = Mock.Of<IPauseHandler>();
        var pauseManager = new Mock<IPauseStackManager>();
        var unregisterCount = 0;
        pauseManager.Setup(m => m.UnregisterHandler(It.IsAny<IPauseHandler>())).Callback(() => unregisterCount++);

        GodotRuntimeExtensions.GodotRuntimeBridgeLifecycle CreateDiLifecycle(IPauseHandler diHandler) =>
            new(
                dispatcher,
                pauseManager.Object,
                resolvePauseHandler: () => diHandler,
                attachInputBridge: static () => null,
                acquirePauseRegistration: (mgr, candidate) =>
                {
                    var isFirst = tracker.TryAcquireRegistration(mgr, sharedTree, candidate, out var existing);
                    return (EffectiveHandler: existing ?? candidate, ShouldRegister: isFirst, ShouldReleaseOnDestroy: true);
                },
                releasePauseRegistration: (mgr, effective) => tracker.ReleaseRegistration(mgr, sharedTree, effective));

        var runtime1 = CreateDiLifecycle(handlerA);
        var runtime2 = CreateDiLifecycle(handlerB);

        await runtime1.InitializeAsync().ConfigureAwait(false);
        await runtime2.InitializeAsync().ConfigureAwait(false);

        await runtime1.DestroyAsync().ConfigureAwait(false);
        var unregisterAfterFirstStops = unregisterCount;

        await runtime2.DestroyAsync().ConfigureAwait(false);
        var unregisterAfterSecondStops = unregisterCount;

        Assert.Multiple(() =>
        {
            Assert.That(unregisterAfterFirstStops, Is.Zero);
            Assert.That(unregisterAfterSecondStops, Is.EqualTo(1));
            pauseManager.Verify(m => m.RegisterHandler(handlerA), Times.Once);
            pauseManager.Verify(m => m.RegisterHandler(handlerB), Times.Never);
            pauseManager.Verify(m => m.UnregisterHandler(handlerA), Times.Once);
            pauseManager.Verify(m => m.UnregisterHandler(handlerB), Times.Never);
        });
    }

    private static GodotRuntimeExtensions.GodotRuntimeBridgeLifecycle CreateTrackedPauseLifecycle(
        IGameDispatcher dispatcher,
        IPauseStackManager pauseManager,
        GodotPauseHandler.SceneTreeRegistrationTracker<object, IPauseHandler> tracker,
        object tree) =>
        new(
            dispatcher,
            pauseManager,
            resolvePauseHandler: () => tracker.TryGetPrimary(tree, out var existing, out _) ? existing : null,
            attachInputBridge: static () => null,
            acquirePauseRegistration: (mgr, handler) =>
            {
                _ = tracker.TryGetPrimary(tree, out _, out var isRuntimeManaged);
                if (!isRuntimeManaged)
                {
                    return (EffectiveHandler: handler, ShouldRegister: true, ShouldReleaseOnDestroy: false);
                }

                var isFirst = tracker.TryAcquireRegistration(mgr, tree, handler, out var existing);
                return (EffectiveHandler: existing ?? handler, ShouldRegister: isFirst, ShouldReleaseOnDestroy: true);
            },
            releasePauseRegistration: (mgr, handler) => tracker.ReleaseRegistration(mgr, tree, handler));

    /// <summary>模拟 Godot 单一主线程的专用调度器，确保回调线程与 ThreadPool 工作线程严格区分。</summary>
    private sealed class DedicatedThreadGameDispatcher : IGameDispatcher, IDisposable
    {
        private readonly BlockingCollection<Action> _queue = [];
        private readonly ConcurrentQueue<int> _callbackThreads = [];
        private readonly Thread _thread;
        private int _invokeCount;
        private int _disposed;

        /// <summary>创建并启动专用调度线程。</summary>
        public DedicatedThreadGameDispatcher()
        {
            _thread = new Thread(RunLoop)
            {
                IsBackground = true,
                Name = "DedicatedTestHostThread",
            };
            _thread.Start();
        }

        /// <summary>获取专用宿主线程的托管线程标识。</summary>
        public int ThreadId => _thread.ManagedThreadId;

        /// <summary>获取累计派发调用次数。</summary>
        public int InvokeCount => Volatile.Read(ref _invokeCount);

        /// <summary>获取已执行回调所在的托管线程标识快照。</summary>
        /// <returns>按执行顺序记录的线程标识数组。</returns>
        public int[] SnapshotCallbackThreads() => [.. _callbackThreads];

        /// <inheritdoc />
        public Task InvokeAsync(Func<Task> callback, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(callback);
            cancellationToken.ThrowIfCancellationRequested();
            Interlocked.Increment(ref _invokeCount);
            if (Environment.CurrentManagedThreadId == _thread.ManagedThreadId)
            {
                _callbackThreads.Enqueue(Environment.CurrentManagedThreadId);
                return callback();
            }

            var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _queue.Add(() =>
            {
                try
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    _callbackThreads.Enqueue(Environment.CurrentManagedThreadId);
                    callback().GetAwaiter().GetResult();
                    tcs.TrySetResult();
                }
                catch (OperationCanceledException ex)
                {
                    tcs.TrySetCanceled(ex.CancellationToken);
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
            }, CancellationToken.None);
            return tcs.Task;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            _queue.CompleteAdding();
            _thread.Join();
            _queue.Dispose();
        }

        private void RunLoop()
        {
            foreach (var work in _queue.GetConsumingEnumerable())
            {
                work();
            }
        }
    }

    private static async Task WaitForConditionAsync(Func<bool> predicate)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
        while (!predicate())
        {
            if (DateTime.UtcNow >= deadline)
            {
                Assert.Fail("Timed out waiting for expected UI dialog and host lifecycle state.");
            }

            await Task.Delay(5).ConfigureAwait(false);
        }
    }

    private static async Task<(GodotHostLifecycle Lifecycle, LifecycleBackedSceneRoot HostRoot, UiService UiService, UiDialogRoute<bool> ConfirmRoute)> CreateDialogHostFixtureAsync()
    {
        var lifecycle = new GodotHostLifecycle();
        await lifecycle.StartAsync(static () => Task.CompletedTask).ConfigureAwait(false);
        var confirmRoute = new UiDialogRoute<bool>("confirm_quit", new UiRouteOptions
        {
            Kind = UiRouteKind.Window,
            Modal = true,
            AllowBack = true,
            CapturedActions = UiInputActionMask.Cancel | UiInputActionMask.Confirm,
        });
        var registry = new UiRegistry().Register(confirmRoute, static (_, _) => Task.FromResult<IUiView>(new StubDialogView()));
        var uiService = new UiService(registry, Mock.Of<IUiHost>(), new InlineGameDispatcher());
        return (lifecycle, new LifecycleBackedSceneRoot(lifecycle), uiService, confirmRoute);
    }

    private static T CreateManagedShell<T>() where T : class
    {
        var instance = (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
#pragma warning disable CA1816 // Guard-only test shell never acquires a Godot native handle.
        GC.SuppressFinalize(instance);
#pragma warning restore CA1816
        return instance;
    }

    private sealed class ConfirmActionDialogView(UiDialogContext<bool> context) : IUiView, IUiActionTarget
    {
        /// <inheritdoc />
        public bool IsAlive => true;

        /// <inheritdoc />
        public Task OpenAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public Task CloseAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void SetVisible(bool visible)
        {
        }

        /// <inheritdoc />
        public void SetActive(bool active)
        {
        }

        /// <inheritdoc />
        public async Task<bool> HandleActionAsync(UiInputAction action, CancellationToken cancellationToken = default)
        {
            if (action != UiInputAction.Confirm)
            {
                return false;
            }

            _ = await context.CompleteAsync(result: true, cancellationToken).ConfigureAwait(false);
            return true;
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class StubDialogView : IUiView
    {
        /// <inheritdoc />
        public bool IsAlive => true;

        /// <inheritdoc />
        public Task OpenAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public Task CloseAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void SetVisible(bool visible)
        {
        }

        /// <inheritdoc />
        public void SetActive(bool active)
        {
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class LifecycleBackedSceneRoot(GodotHostLifecycle lifecycle) : ISceneRoot, IGodotHostActionBoundary
    {
        /// <inheritdoc />
        public void AddScene(ISceneBehavior scene)
        {
        }

        /// <inheritdoc />
        public void RemoveScene(ISceneBehavior scene)
        {
        }

        /// <inheritdoc />
        public bool TryRequestHostAction(Func<Task> action) => lifecycle.TryRequestAction(action);

        /// <inheritdoc />
        public void ObserveUiAction(Func<Task> action) => _ = lifecycle.ObserveAsync(action);
    }

    private sealed class StubHostActionSceneRoot(Action onAction) : ISceneRoot, IGodotHostActionBoundary
    {
        /// <inheritdoc />
        public void AddScene(ISceneBehavior scene)
        {
        }

        /// <inheritdoc />
        public void RemoveScene(ISceneBehavior scene)
        {
        }

        /// <inheritdoc />
        public bool TryRequestHostAction(Func<Task> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            onAction();
            return true;
        }

        /// <inheritdoc />
        public void ObserveUiAction(Func<Task> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            onAction();
        }
    }

    private sealed class YieldingAsyncPreComponent(Action<int> onCompletedThread) : IAsyncInitializable
    {
        /// <inheritdoc />
        public async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            await Task.Run(static () => Task.Yield(), cancellationToken).ConfigureAwait(false);
            onCompletedThread(Environment.CurrentManagedThreadId);
        }
    }

    private sealed class BridgeDispatchTestArchitecture(IGameDispatcher dispatcher) : Architecture
    {
        /// <summary>获取前置异步组件完成时所在的托管线程 ID。</summary>
        public int PreComponentCompletedOnThreadId { get; private set; } = -1;

        /// <inheritdoc />
        protected override void ConfigureServices(IServiceCollection services)
        {
            services.AddComponent(
                _ => new YieldingAsyncPreComponent(id => PreComponentCompletedOnThreadId = id),
                order: 10);
            services.AddGodotGameRuntime(
                dispatcher,
                new UiRegistry(),
                Mock.Of<IUiHost>(),
                Mock.Of<ISceneFactory>(),
                Mock.Of<ISceneRoot>());
        }
    }
}
