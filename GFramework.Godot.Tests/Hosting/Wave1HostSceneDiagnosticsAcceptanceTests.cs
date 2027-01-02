// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;
using GFramework.Game.Abstractions.Scene;
using GFramework.Godot.Acceptance;
using GFramework.Godot.Data;
using GFramework.Godot.Diagnostics;
using GFramework.Godot.Host;
using GFramework.Godot.Logging;
using GFramework.Godot.Scene;
using GFramework.Godot.UI;
using Godot;
using Microsoft.Extensions.Logging;

namespace GFramework.Godot.Tests.Hosting;

/// <summary>
///     验证 Wave 1 PR-W1B 分片 2C 新增的宿主非致命观测与逆序资源释放、淡入淡出转场幕布辅助、
///     异步场景注册表进度桥接、一站式诊断运行时与 Theme-aware 致命错误覆盖层、
///     以及 <see cref="GodotAcceptance" /> 参数解析与 4 套 UI 探针预设配置（全部纯内存零磁盘 I/O）。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class Wave1HostSceneDiagnosticsAcceptanceTests
{
    /// <summary>
    ///     验证 <see cref="HostOwnedResourceTracker" /> 按登记逆序幂等释放、去重相同引用、隔离单个清理异常并在释放后立即清理晚到注册。
    /// </summary>
    [Test]
    public void HostOwnedResourceTracker_Should_ReleaseInReverseOrderIdempotentlyAndIsolateErrors()
    {
        var tracker = new HostOwnedResourceTracker();
        var order = new List<string>();
        var errors = new List<Exception>();

        var first = new TrackingDisposable("first", order);
        var second = new TrackingDisposable("second", order, throwOnDispose: true);
        var third = new TrackingDisposable("third", order);

        var returned = tracker.Register(first, static d => d.Dispose());
        _ = tracker.Register(first, static d => d.Dispose());
        _ = tracker.Register(second, static d => d.Dispose());
        _ = tracker.Register(third, static d => d.Dispose());

        var countBeforeRelease = tracker.Count;
        var releasedFirst = tracker.ReleaseAll(errors.Add);
        var releasedSecond = tracker.ReleaseAll(errors.Add);

        var late = new TrackingDisposable("late", order);
        _ = tracker.Register(late, static d => d.Dispose(), errors.Add);
        // 停机后重复登记已释放对象与晚到对象均应按引用去重，不重复释放。
        _ = tracker.Register(first, static d => d.Dispose(), errors.Add);
        _ = tracker.Register(late, static d => d.Dispose(), errors.Add);

        Assert.Multiple(() =>
        {
            Assert.That(returned, Is.SameAs(first));
            Assert.That(countBeforeRelease, Is.EqualTo(3));
            Assert.That(releasedFirst, Is.EqualTo(3));
            Assert.That(releasedSecond, Is.Zero);
            Assert.That(tracker.IsReleased, Is.True);
            Assert.That(tracker.Count, Is.Zero);
            Assert.That(order, Is.EqualTo((string[])["third", "second", "first", "late"]));
            Assert.That(errors, Has.Count.EqualTo(1));
            Assert.That(errors[0].Message, Does.Contain("second"));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotGameHost.RunShutdownCoreAsync" /> 在释放自有资源前先向宿主生命周期报告停机异常，
    ///     确保登记为自有资源的 <see cref="GodotDiagnosticsRuntime" /> 正确记录崩溃且不误标正常退出。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task GodotGameHost_RunShutdownCoreAsync_Should_ReportShutdownFailureBeforeReleasingDiagnosticsRuntime()
    {
        var lifecycle = new GodotHostLifecycle();
        await lifecycle.StartAsync(static () => Task.CompletedTask).ConfigureAwait(false);
        var tracker = new HostOwnedResourceTracker();
        var crashReports = new List<string>();
        var cleanShutdownCalls = 0;
        var subscriptionsDetached = false;

        var provider = new RecordingLoggerProvider();
        var runtime = tracker.Register(
            new GodotDiagnosticsRuntime(
                new GodotDiagnosticsRuntimeOptions
                {
                    AttachGlobalCrashHandlers = false,
                    AttachGodotLogProvider = true,
                    MarkCleanShutdownOnDispose = true,
                },
                coordinator: null,
                loggerFactory: null,
                godotLogProviderOverride: provider,
                configureLoggingOverride: null,
                overlayPresenterOverride: static (_, _) => { },
                writeCrashReportOverride: (ex, ctx) => crashReports.Add($"{ctx}:{ex.Message}"),
                markCleanShutdownOverride: () => cleanShutdownCalls++),
            static d => d.Dispose());
        _ = runtime.AttachHostLifecycle(lifecycle);

        await GodotGameHost.RunShutdownCoreAsync(
            lifecycle,
            static () => Task.FromException(new InvalidOperationException("shutdown-boom")),
            static () => Task.CompletedTask,
            () => tracker.ReleaseAll(),
            () => subscriptionsDetached = true).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(lifecycle.ExitCode, Is.EqualTo(1));
            Assert.That(lifecycle.HasFailed, Is.True);
            Assert.That(runtime.HasObservedFailure, Is.True);
            Assert.That(runtime.IsDisposed, Is.True);
            Assert.That(subscriptionsDetached, Is.True);
            Assert.That(crashReports, Has.Count.EqualTo(1));
            Assert.That(crashReports[0], Does.Contain("shutdown-boom"));
            Assert.That(cleanShutdownCalls, Is.Zero);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotGameHost" /> 的同步与异步非致命 UI 动作观测核心忽略取消、路由异常且隔离坏回调。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task GodotGameHost_ObserveNonFatalUiAction_Should_ReportErrorsIgnoreCancellationAndIsolateCallbacks()
    {
        var reported = new List<(Exception Exception, string? Context)>();
        var localErrors = new List<Exception>();

        GodotGameHost.ObserveNonFatalSyncCore(
            static () => throw new OperationCanceledException("expected-cancel"),
            "sync-cancel",
            localErrors.Add,
            (ex, ctx) => reported.Add((ex, ctx)));

        GodotGameHost.ObserveNonFatalSyncCore(
            static () => throw new InvalidOperationException("sync-boom"),
            "sync-op",
            ex =>
            {
                localErrors.Add(ex);
                throw new InvalidOperationException("bad-local-callback");
            },
            (ex, ctx) => reported.Add((ex, ctx)));

        await GodotGameHost.ObserveNonFatalAsyncCore(
            static () => Task.FromCanceled(new CancellationToken(canceled: true)),
            "async-cancel",
            localErrors.Add,
            (ex, ctx) => reported.Add((ex, ctx))).ConfigureAwait(false);

        await GodotGameHost.ObserveNonFatalAsyncCore(
            static async () =>
            {
                await Task.Yield();
                throw new InvalidOperationException("async-boom");
            },
            "async-op",
            localErrors.Add,
            (ex, ctx) => reported.Add((ex, ctx))).ConfigureAwait(false);

        var formattedWithContext = GodotGameHost.FormatNonFatalUiActionMessage(new InvalidOperationException("x"), "  CopyBtn ");
        var formattedWithoutContext = GodotGameHost.FormatNonFatalUiActionMessage(new InvalidOperationException("y"), context: null);

        Assert.Multiple(() =>
        {
            Assert.That(localErrors, Has.Count.EqualTo(2));
            Assert.That(reported, Has.Count.EqualTo(2));
            Assert.That(reported[0].Context, Is.EqualTo("sync-op"));
            Assert.That(reported[0].Exception.Message, Is.EqualTo("sync-boom"));
            Assert.That(reported[1].Context, Is.EqualTo("async-op"));
            Assert.That(reported[1].Exception.Message, Is.EqualTo("async-boom"));
            Assert.That(formattedWithContext, Does.Contain("CopyBtn"));
            Assert.That(formattedWithoutContext, Does.Contain("Non-fatal UI action failed:"));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotFadeTransitionCurtain" /> 的时长规范化、透明度混合与层序夹取辅助方法。
    /// </summary>
    [Test]
    public void GodotFadeTransitionCurtain_PureHelpers_Should_NormalizeDurationAlphaAndLayer()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotFadeTransitionCurtain.NormalizeDurationSeconds(0.25), Is.EqualTo(0.25));
            Assert.That(GodotFadeTransitionCurtain.NormalizeDurationSeconds(-1.0), Is.Zero);
            Assert.That(GodotFadeTransitionCurtain.NormalizeDurationSeconds(double.NaN), Is.Zero);
            Assert.That(GodotFadeTransitionCurtain.NormalizeDurationSeconds(double.PositiveInfinity), Is.Zero);

            Assert.That(GodotFadeTransitionCurtain.ComputeEffectiveAlpha(0.5f, 0.8f), Is.EqualTo(0.4f).Within(0.0001f));
            Assert.That(GodotFadeTransitionCurtain.ComputeEffectiveAlpha(2.0f, 0.6f), Is.EqualTo(0.6f).Within(0.0001f));
            Assert.That(GodotFadeTransitionCurtain.ComputeEffectiveAlpha(float.NaN, 1.0f), Is.Zero);
            Assert.That(GodotFadeTransitionCurtain.ComputeEffectiveAlpha(1.0f, float.NaN), Is.EqualTo(1.0f));
            Assert.That(GodotFadeTransitionCurtain.ComputeBackdropModulate(1.0f, 0.5f).A, Is.EqualTo(0.5f).Within(0.0001f));

            Assert.That(GodotFadeTransitionCurtain.NormalizeOverlayLayer(110), Is.EqualTo(110));
            Assert.That(GodotFadeTransitionCurtain.NormalizeOverlayLayer(999), Is.EqualTo(128));
            Assert.That(GodotFadeTransitionCurtain.NormalizeOverlayLayer(-999), Is.EqualTo(-128));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotSceneRegistry.RegisterGodotSceneAsync{TNode}" /> 通过 <see cref="GodotThreadedResourceLoader" />
    ///     异步加载并注册场景，单调上报 <see cref="ISceneLoadingProgress" />，且仅在写入注册表后发出 <c>IsCompleted = true</c>。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task GodotSceneRegistry_RegisterGodotSceneAsync_Should_BridgeLoaderProgressAndRegisterBeforeCompletion()
    {
        var registry = new GodotSceneRegistry();
        var sceneShell = CreateManagedSceneShell();
        var backend = new FakeThreadedLoaderBackend(
            [
                (GodotThreadedLoadStatus.InProgress, 0.25f),
                (GodotThreadedLoadStatus.InProgress, 0.70f),
                (GodotThreadedLoadStatus.Loaded, 1.0f),
            ],
            sceneShell);
        var loader = new GodotThreadedResourceLoader(
            backend,
            delayAsync: static (_, _) => Task.CompletedTask,
            pollInterval: TimeSpan.FromMilliseconds(1));

        var snapshots = new List<ISceneLoadingProgress>();
        var registeredWhenCompleted = false;
        var progress = new InlineProgress<ISceneLoadingProgress>(report =>
        {
            snapshots.Add(report);
            if (report.IsCompleted)
            {
                registeredWhenCompleted = registry.Contains("arena");
            }
        });

        var chained = await registry.RegisterGodotSceneAsync<Node>(
            "arena",
            "res://scenes\\arena.tscn",
            loader,
            bind: static _ => { },
            progress: progress).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(chained, Is.SameAs(registry));
            Assert.That(registry.Get("arena"), Is.SameAs(sceneShell));
            Assert.That(registry.TryGetTypedBinder("arena", sceneShell, out var binder), Is.True);
            Assert.That(binder, Is.Not.Null);
            Assert.That(registeredWhenCompleted, Is.True);
            Assert.That(snapshots, Has.Count.EqualTo(3));
            Assert.That(snapshots[0].SceneKey, Is.EqualTo("arena"));
            Assert.That(snapshots[0].Progress, Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(snapshots[0].IsCompleted, Is.False);
            Assert.That(snapshots[1].Progress, Is.EqualTo(0.70f).Within(0.001f));
            Assert.That(snapshots[1].IsCompleted, Is.False);
            Assert.That(snapshots[2].Progress, Is.EqualTo(1.0f).Within(0.001f));
            Assert.That(snapshots[2].IsCompleted, Is.True);
        });

        // 重复场景键应在发起异步加载前快速失败，避免浪费加载器调用。
        var requestsBeforeDuplicate = backend.RequestCount;
        await Assert.ThrowsAsync<ArgumentException>(() =>
            registry.RegisterGodotSceneAsync("arena", "res://scenes/arena.tscn", loader)).ConfigureAwait(false);
        Assert.That(backend.RequestCount, Is.EqualTo(requestsBeforeDuplicate));
    }

    /// <summary>
    ///     验证 <see cref="GodotSceneRegistry" /> 复用默认加载器实例，且完成通知进度回调抛异常时已提交的注册不会失败。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task GodotSceneRegistry_RegisterGodotSceneAsync_Should_ReuseDefaultLoaderAndIsolateCompletionProgressErrors()
    {
        var registry = new GodotSceneRegistry();
        var otherRegistry = new GodotSceneRegistry();
        var defaultLoaderA = registry.GetOrCreateDefaultLoader();
        var defaultLoaderB = registry.GetOrCreateDefaultLoader();
        var otherDefaultLoader = otherRegistry.GetOrCreateDefaultLoader();

        var sceneShell = CreateManagedSceneShell();
        var backend = new FakeThreadedLoaderBackend([(GodotThreadedLoadStatus.Loaded, 1.0f)], sceneShell);
        var loader = new GodotThreadedResourceLoader(
            backend,
            delayAsync: static (_, _) => Task.CompletedTask,
            pollInterval: TimeSpan.FromMilliseconds(1));

        var observedErrors = new List<(string Message, Exception Ex)>();
        registry.CompletionProgressErrorObserver = (msg, ex) => observedErrors.Add((msg, ex));
        var throwingProgress = new InlineProgress<ISceneLoadingProgress>(report =>
        {
            if (report.IsCompleted)
            {
                throw new InvalidOperationException("progress-listener-failed");
            }
        });

        var result = await registry.RegisterGodotSceneAsync(
            "boss",
            "res://scenes/boss.tscn",
            loader,
            progress: throwingProgress).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(defaultLoaderB, Is.SameAs(defaultLoaderA));
            Assert.That(otherDefaultLoader, Is.Not.SameAs(defaultLoaderA));
            Assert.That(result, Is.SameAs(registry));
            Assert.That(registry.Get("boss"), Is.SameAs(sceneShell));
            Assert.That(observedErrors, Has.Count.EqualTo(1));
            Assert.That(observedErrors[0].Ex.Message, Is.EqualTo("progress-listener-failed"));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotFailureOverlay.ResolveEffectiveThemeTokens" /> 遵循显式令牌 &gt; 活动 Theme 读取器 &gt; 默认深色回退优先级。
    /// </summary>
    [Test]
    public void GodotFailureOverlay_ResolveEffectiveThemeTokens_Should_FollowThemePrecedenceAndFallback()
    {
        var customDanger = new Color(0.95f, 0.20f, 0.25f, 1f);
        var customSurface = new Color(0.12f, 0.14f, 0.18f, 0.95f);
        var source = new FakeThemeTokenSource(
            colors: new Dictionary<(string, string), Color>
            {
                [("danger", "ThemeTokens")] = customDanger,
                [("surface", "ThemeTokens")] = customSurface,
            },
            fontSizes: new Dictionary<(string, string), int>
            {
                [("font_size_subtitle", "ThemeTokens")] = 24,
            });
        var reader = new GodotThemeTokenReader(source, "ThemeTokens");

        var fromTheme = GodotFailureOverlay.ResolveEffectiveThemeTokens(explicitTokens: null, reader);
        var explicitOverride = GodotThemeTokens.CreateHighContrast();
        var fromExplicit = GodotFailureOverlay.ResolveEffectiveThemeTokens(explicitOverride, reader);
        var fromFallback = GodotFailureOverlay.ResolveEffectiveThemeTokens(explicitTokens: null, themeReader: null);

        Assert.Multiple(() =>
        {
            Assert.That(fromTheme.Danger, Is.EqualTo(customDanger));
            Assert.That(fromTheme.Surface, Is.EqualTo(customSurface));
            Assert.That(fromTheme.FontSizeSubtitle, Is.EqualTo(24));
            Assert.That(fromTheme.Warning, Is.EqualTo(GodotThemeTokens.CreateDefaultDark().Warning));
            Assert.That(fromExplicit, Is.SameAs(explicitOverride));
            Assert.That(fromFallback, Is.EqualTo(GodotThemeTokens.CreateDefaultDark()));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotDiagnosticsRuntime" /> 的一站式纯内存装配：
    ///     接线日志提供器且释放时不销毁共享提供器、优雅忽略已初始化日志配置异常、
    ///     转发 <see cref="GodotHostLifecycle.FailureObserved" /> 与全局崩溃到日志/观察回调/覆盖层展示桩。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task GodotDiagnosticsRuntime_Should_WireLoggingLifecycleAndOverlayWithoutDisposingSharedProvider()
    {
        var provider = new RecordingLoggerProvider();
        var observedFailures = new List<(Exception Ex, string Context)>();
        var overlayPresentations = new List<(Exception Ex, string Context)>();
        var configureInvoked = false;

        var options = new GodotDiagnosticsRuntimeOptions
        {
            AttachGlobalCrashHandlers = true,
            AttachGodotLogProvider = true,
            IgnoreAlreadyConfiguredLogging = true,
            MinimumLogLevel = LogLevel.Debug,
            ConfigureLogging = _ => configureInvoked = true,
            OnFailureObserved = (ex, ctx) => observedFailures.Add((ex, ctx)),
        };

        var lifecycle = new GodotHostLifecycle();
        await lifecycle.StartAsync(static () => Task.CompletedTask).ConfigureAwait(false);

        using (var runtime = new GodotDiagnosticsRuntime(
            options,
            coordinator: null,
            loggerFactory: null,
            godotLogProviderOverride: provider,
            configureLoggingOverride: cb =>
            {
                cb(new GodotLoggerOptions());
                throw new InvalidOperationException("Already configured.");
            },
            overlayPresenterOverride: (ex, ctx) => overlayPresentations.Add((ex, ctx))))
        {
            using var lifecycleSub = runtime.AttachHostLifecycle(lifecycle);
            var logger = runtime.CreateLogger("SmokeCategory");
            logger.LogInformation("Boot completed");

            await lifecycle.ObserveAsync(static () => Task.FromException(new InvalidOperationException("host-crash"))).ConfigureAwait(false);
            runtime.DispatchGlobalCrashForTesting("raw-crash-object", "AppDomain.UnhandledException");

            Assert.Multiple(() =>
            {
                Assert.That(configureInvoked, Is.True);
                Assert.That(runtime.Coordinator, Is.Null);
                Assert.That(runtime.HasObservedFailure, Is.True);
                Assert.That(runtime.LastObservedFailure?.Message, Is.EqualTo("raw-crash-object"));
                Assert.That(observedFailures, Has.Count.EqualTo(2));
                Assert.That(observedFailures[0].Context, Is.EqualTo("GodotHostLifecycle.FailureObserved"));
                Assert.That(observedFailures[1].Context, Is.EqualTo("AppDomain.UnhandledException"));
                Assert.That(overlayPresentations, Has.Count.EqualTo(2));
                Assert.That(provider.Messages, Has.Some.Contains("Boot completed"));
                Assert.That(provider.Messages, Has.Some.Contains("GodotHostLifecycle.FailureObserved"));
            });
        }

        Assert.That(provider.DisposedCount, Is.Zero);
    }

    /// <summary>
    ///     验证 <see cref="GodotDiagnosticsRuntime" /> 为实现 <see cref="ISupportExternalScope" /> 的附加日志提供器转发作用域，
    ///     并在并发故障上报与释放竞态下互斥保证崩溃会话不会被同时标记为正常退出。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task GodotDiagnosticsRuntime_Should_ForwardExternalScopesAndPreventCrashCleanShutdownRace()
    {
        var scopedProvider = new ScopedRecordingLoggerProvider();
        var crashCount = 0;
        var cleanCount = 0;

        using (var runtime = new GodotDiagnosticsRuntime(
            new GodotDiagnosticsRuntimeOptions
            {
                AttachGlobalCrashHandlers = false,
                AttachGodotLogProvider = false,
                AdditionalLoggerProviders = [scopedProvider],
                MarkCleanShutdownOnDispose = true,
            },
            coordinator: null,
            loggerFactory: null,
            godotLogProviderOverride: null,
            configureLoggingOverride: null,
            overlayPresenterOverride: static (_, _) => { },
            writeCrashReportOverride: (_, _) => Interlocked.Increment(ref crashCount),
            markCleanShutdownOverride: () => Interlocked.Increment(ref cleanCount)))
        {
            var logger = runtime.CreateLogger("ScopedCategory");
            using (logger.BeginScope("ScopeToken-42"))
            {
                logger.LogInformation("Scoped entry");
            }

            var reportTask = Task.Run(() => runtime.ReportFailure(new InvalidOperationException("race-crash"), "Race"));
            var disposeTask = Task.Run(runtime.Dispose);
            await Task.WhenAll(reportTask, disposeTask).ConfigureAwait(false);
            runtime.MarkCleanShutdown();
        }

        Assert.Multiple(() =>
        {
            Assert.That(scopedProvider.DisposedCount, Is.Zero);
            Assert.That(scopedProvider.Entries, Has.Some.Contains("[ScopeToken-42] Scoped entry"));
            Assert.That(crashCount + cleanCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotAcceptance" /> 增强：拒绝空白参数值、校验互斥参数组（Spec 声明与显式组）以及非抛异常 <c>TryParse</c>。
    /// </summary>
    [Test]
    public void GodotAcceptance_TryParseAndValidation_Should_RejectBlankValuesAndMutuallyExclusiveGroups()
    {
        var specs = CreateAcceptanceTestSpecs();
        var nullParsed = GodotAcceptance.TryParse(null, out var nullAcceptance, out var nullValidation);
        var emptyParsed = GodotAcceptance.TryParse([], out var emptyAcceptance, out var emptyValidation);
        var blankParsed = GodotAcceptance.TryParse(["--capture", "   "], specs, out var blankAcceptance, out var blankValidation);
        var adHocBlankAcceptance = new GodotAcceptance(["--tag", ""]);
        var adHocBlankValidation = adHocBlankAcceptance.ValidateArguments(
            [new AcceptanceFlagSpec("--tag", RequiresValue: true) { AllowBlankValue = true }]);
        var allowEmptyParsed = GodotAcceptance.TryParse(["--allow-empty-tag", ""], specs, out var allowEmptyAcceptance, out var allowEmptyValidation);
        var exclusiveParsed = GodotAcceptance.TryParse(["--smoke", "--capture", "frame.png"], specs, out var exclusiveAcceptance, out var exclusiveValidation);
        var explicitGroupParsed = GodotAcceptance.TryParse(
            ["--smoke", "--seed", "42"],
            specs,
            out var explicitGroupAcceptance,
            out var explicitGroupValidation,
            exclusiveGroups: [["--smoke", "--seed"]]);
        var validParsed = GodotAcceptance.TryParse(["--capture", "out/menu.png", "--seed", "77"], specs, out var validAcceptance, out var validValidation);

        Assert.Multiple(() =>
        {
            Assert.That(nullParsed, Is.False);
            Assert.That(nullAcceptance, Is.Null);
            Assert.That(nullValidation.IsValid, Is.False);
            Assert.That(emptyParsed, Is.True);
            Assert.That(emptyAcceptance, Is.Not.Null);
            Assert.That(emptyValidation.IsValid, Is.True);
            Assert.That(blankParsed, Is.False);
            Assert.That(blankAcceptance, Is.Null);
            Assert.That(blankValidation.Errors, Has.Some.Contains("non-blank"));
            Assert.That(new GodotAcceptance(["--capture", "   "]).Value("--capture"), Is.Null);
            Assert.That(adHocBlankValidation.IsValid, Is.True);
            Assert.That(adHocBlankAcceptance.Value("--tag"), Is.EqualTo(string.Empty));
            Assert.That(allowEmptyParsed, Is.True);
            Assert.That(allowEmptyValidation.IsValid, Is.True);
            Assert.That(allowEmptyAcceptance?.Value("--allow-empty-tag"), Is.EqualTo(string.Empty));
            Assert.That(exclusiveParsed, Is.False);
            Assert.That(exclusiveAcceptance, Is.Null);
            Assert.That(exclusiveValidation.Errors, Has.Some.Contains("Mutually exclusive"));
            Assert.That(exclusiveValidation.Errors, Has.Some.Contains("run-mode"));
            Assert.That(explicitGroupParsed, Is.False);
            Assert.That(explicitGroupAcceptance, Is.Null);
            Assert.That(explicitGroupValidation.Errors, Has.Some.Contains("Mutually exclusive"));
            Assert.That(validParsed, Is.True);
            Assert.That(validValidation.IsValid, Is.True);
            Assert.That(validAcceptance!.IsIsolated, Is.True);
            Assert.That(validAcceptance.Value("--capture"), Is.EqualTo("out/menu.png"));
            Assert.That(validAcceptance.Value("--seed"), Is.EqualTo("77"));
        });
    }

    /// <summary>
    ///     验证 <see cref="ModalTightnessAudit" /> 与 <see cref="UiBorderAuditProbe" /> 预设选项集、扩展规则与诊断报告格式化。
    /// </summary>
    [Test]
    public void ModalAndBorderAuditPresets_Should_EnforceThresholdsAndFormatDiagnostics()
    {
        var viewport = new Rect2(0, 0, 1280, 720);
        var modalIssues = ModalTightnessAudit.Evaluate(
            "/Root/Modal",
            new Rect2(10, 10, 1260, 700),
            [new Rect2(40, 40, 100, 40)],
            viewport,
            ModalTightnessAuditOptions.CreateStrict());
        var borderStrict = UiBorderAuditOptions.CreateStrict();
        var borderIssues = UiBorderAuditProbe.EvaluateBorderBoxWithOptions(
            "/Root/Card",
            new Rect2(10, 10, 40, 20),
            new UiBoxMargins(2, 2, 2, 2),
            new UiBoxMargins(4, 4, 4, 4),
            borderStrict,
            cornerRadii: new UiBoxMargins(14, 14, 14, 14),
            focusDrawsCenter: true);
        // 回归验证：原有 5 参位置 null 调用 EvaluateBorderBox 与 Inspect 不会产生重载二义性。
#pragma warning disable MA0003
        var legacyBorderNullCall = UiBorderAuditProbe.EvaluateBorderBox("/Root/LegacyCard", new Rect2(10, 10, 120, 48), new UiBoxMargins(1, 1, 1, 1), new UiBoxMargins(8, 6, 8, 6), null);
#pragma warning restore MA0003
        Func<Control, Viewport?, float, float, IReadOnlyList<UiReadabilityIssue>> legacyInspectRef = ModalTightnessAudit.Inspect;
        Func<Control, ModalTightnessAuditOptions?, Viewport?, IReadOnlyList<UiReadabilityIssue>> optionsInspectRef = ModalTightnessAudit.InspectWithOptions;
        var borderOverlapIssues = UiBorderAuditProbe.EvaluateSiblingBorderOverlaps(
            [
                new UiOverlapCandidate<string>("/Root/PanelA", "Layer0", new Rect2(0, 0, 100, 40)),
                new UiOverlapCandidate<string>("/Root/PanelB", "Layer0", new Rect2(80, 0, 100, 40)),
            ],
            borderStrict);

        Assert.Multiple(() =>
        {
            Assert.That(legacyBorderNullCall, Is.Empty);
            Assert.That(legacyInspectRef, Is.Not.Null);
            Assert.That(optionsInspectRef, Is.Not.Null);
            Assert.That(modalIssues.Select(static i => i.Category), Does.Contain("modal_viewport_width_ratio_exceeded"));
            Assert.That(modalIssues.Select(static i => i.Category), Does.Contain("modal_low_content_coverage"));
            Assert.That(ModalTightnessAudit.FormatDiagnostics(modalIssues), Does.Contain("ModalTightnessAudit:"));
            Assert.That(ModalTightnessAudit.FormatDiagnostics([]), Does.Contain("PASS"));

            Assert.That(borderIssues.Select(static i => i.Category), Does.Contain("border_corner_radius_overflow"));
            Assert.That(borderIssues.Select(static i => i.Category), Does.Contain("focus_ring_filled_center"));
            Assert.That(borderOverlapIssues.Select(static i => i.Category), Does.Contain("border_box_overlap"));
            Assert.That(UiBorderAuditProbe.FormatDiagnostics([.. borderIssues, .. borderOverlapIssues]), Does.Contain("UiBorderAuditProbe:"));
            Assert.That(UiBorderAuditProbe.FormatDiagnostics([]), Does.Contain("PASS"));
        });
    }

    /// <summary>
    ///     验证 <see cref="ModalTightnessAudit" /> 不静默抬高小于 <c>0.1</c> 的占屏比例上限，
    ///     且 <see cref="UiBorderAuditProbe.ShouldTrackForBorderOverlap" /> 排除无边框与空样式面板。
    /// </summary>
    [Test]
    public void ModalRatioBoundsAndBorderOverlapFilter_Should_RespectSmallRatiosAndExcludeBorderlessPanels()
    {
        var tightRatioIssues = ModalTightnessAudit.Evaluate(
            "/Root/SmallModal",
            new Rect2(470, 470, 60, 60),
            [new Rect2(475, 475, 50, 50)],
            new Rect2(0, 0, 1000, 1000),
            new ModalTightnessAuditOptions
            {
                MaxViewportWidthRatio = 0.05f,
                MaxViewportHeightRatio = 0.05f,
            });

        Assert.Multiple(() =>
        {
            Assert.That(tightRatioIssues.Select(static i => i.Category), Does.Contain("modal_viewport_width_ratio_exceeded"));
            Assert.That(tightRatioIssues.Select(static i => i.Category), Does.Contain("modal_viewport_height_ratio_exceeded"));
            Assert.That(UiBorderAuditProbe.ShouldTrackForBorderOverlap(default, isStyleBoxFlat: true, isStyleBoxEmpty: false), Is.False);
            Assert.That(UiBorderAuditProbe.ShouldTrackForBorderOverlap(default, isStyleBoxFlat: false, isStyleBoxEmpty: true), Is.False);
            Assert.That(UiBorderAuditProbe.ShouldTrackForBorderOverlap(new UiBoxMargins(1, 0, 0, 0), isStyleBoxFlat: true, isStyleBoxEmpty: false), Is.True);
            Assert.That(UiBorderAuditProbe.ShouldTrackForBorderOverlap(default, isStyleBoxFlat: false, isStyleBoxEmpty: false), Is.True);
        });
    }

    /// <summary>
    ///     验证 <see cref="UiBorderAuditProbe.EvaluateStationaryClipOverflow" /> 静止裁剪越界判定、
    ///     内置滚动/编辑控件豁免清单及 <see cref="UiBorderAuditOptions" /> 默认与严格预设开关。
    /// </summary>
    [Test]
    public void StationaryClipOverflowAudit_Should_DetectOverflowAndRespectExemptTypesAndPresets()
    {
        var hostRect = new Rect2(100f, 100f, 200f, 80f);
        var inside = UiBorderAuditProbe.EvaluateStationaryClipOverflow("/Root/LabelOk", new Rect2(104f, 104f, 190f, 72f), "/Root/Host", hostRect);
        var withinTol = UiBorderAuditProbe.EvaluateStationaryClipOverflow("/Root/LabelTol", new Rect2(98.5f, 100f, 200f, 81.5f), "/Root/Host", hostRect, tolerancePx: 2f);
        var overflowBottom = UiBorderAuditProbe.EvaluateStationaryClipOverflow("/Root/LabelBottom", new Rect2(104f, 160f, 180f, 40f), "/Root/Host", hostRect, tolerancePx: 2f);
        var overflowLeft = UiBorderAuditProbe.EvaluateStationaryClipOverflow("/Root/LabelLeft", new Rect2(90f, 110f, 80f, 20f), "/Root/Host", hostRect, tolerancePx: 2f);
        var collapsedHost = UiBorderAuditProbe.EvaluateStationaryClipOverflow("/Root/LabelHidden", new Rect2(104f, 160f, 180f, 40f), "/Root/HiddenHost", new Rect2(0f, 0f, 0f, 0f));

        Assert.Multiple(() =>
        {
            Assert.That(inside, Is.Null);
            Assert.That(withinTol, Is.Null);
            Assert.That(collapsedHost, Is.Null);
            Assert.That(overflowBottom, Is.Not.Null);
            Assert.That(overflowBottom!.Severity, Is.EqualTo("error"));
            Assert.That(overflowBottom.Category, Is.EqualTo("stationary_clip_overflow"));
            Assert.That(overflowLeft, Is.Not.Null);
            Assert.That(overflowLeft!.Category, Is.EqualTo("stationary_clip_overflow"));

            Assert.That(UiBorderAuditProbe.IsStationaryClipOverflowExemptControlType(typeof(ScrollContainer)), Is.True);
            Assert.That(UiBorderAuditProbe.IsStationaryClipOverflowExemptControlType(typeof(LineEdit)), Is.True);
            Assert.That(UiBorderAuditProbe.IsStationaryClipOverflowExemptControlType(typeof(RichTextLabel)), Is.True);
            Assert.That(UiBorderAuditProbe.IsStationaryClipOverflowExemptControlType(typeof(SubViewportContainer)), Is.True);
            Assert.That(UiBorderAuditProbe.IsStationaryClipOverflowExemptControlType(typeof(Control)), Is.False);
            Assert.That(UiBorderAuditProbe.IsStationaryClipOverflowExemptControlType(typeof(PanelContainer)), Is.False);

            Assert.That(UiBorderAuditOptions.CreateDefault().CheckStationaryClipOverflow, Is.False);
            Assert.That(UiBorderAuditOptions.CreateStrict().CheckStationaryClipOverflow, Is.True);
        });
    }

    /// <summary>
    ///     验证 <see cref="UiBorderAuditProbe.StepStationaryClipContext" /> 在嵌套裁剪宿主下沿树求交集、
    ///     处理不相交外层裁切，并在进入豁免滚动/编辑/动画边界时隔离外层裁剪上下文避免误报。
    /// </summary>
    [Test]
    public void StationaryClipContext_Should_IntersectNestedHostsAndResetAcrossExemptBoundaries()
    {
        var outer = UiBorderAuditProbe.StepStationaryClipContext(
            current: null,
            "/Root/OuterClip",
            new Rect2(0f, 0f, 200f, 100f),
            clipContents: true,
            isExemptBoundary: false);

        // 内层比外层更高：交集应保持外层高度 100，从而识别拟合内层却被外层截断的标签。
        var innerTaller = UiBorderAuditProbe.StepStationaryClipContext(
            outer,
            "/Root/OuterClip/InnerTall",
            new Rect2(0f, 0f, 200f, 220f),
            clipContents: true,
            isExemptBoundary: false);
        var clippedByOuter = UiBorderAuditProbe.EvaluateStationaryClipOverflow(
            "/Root/OuterClip/InnerTall/Label",
            new Rect2(10f, 110f, 100f, 24f),
            innerTaller!.Value.HostPath,
            innerTaller.Value.EffectiveRect);

        // 内层仅收紧右边界、外层收紧底边界：交集为共同可见区并串联路径。
        var partialOverlap = UiBorderAuditProbe.StepStationaryClipContext(
            outer,
            "/Root/OuterClip/InnerNarrow",
            new Rect2(0f, 0f, 120f, 160f),
            clipContents: true,
            isExemptBoundary: false);

        // 完全落于外层裁剪区外的内层宿主：保留外层裁剪边界而非退化为 0x0 跳过检查。
        var disjointInner = UiBorderAuditProbe.StepStationaryClipContext(
            outer,
            "/Root/OuterClip/OffscreenInner",
            new Rect2(0f, 150f, 200f, 80f),
            clipContents: true,
            isExemptBoundary: false);

        // 进入豁免滚动容器（如 ScrollContainer）后应清空外层裁剪继承，避免正常滚出视野的子标签产生误报。
        var insideScroll = UiBorderAuditProbe.StepStationaryClipContext(
            outer,
            "/Root/OuterClip/Scroll",
            new Rect2(0f, 0f, 200f, 100f),
            clipContents: true,
            isExemptBoundary: true);

        Assert.Multiple(() =>
        {
            Assert.That(innerTaller.Value.EffectiveRect, Is.EqualTo(new Rect2(0f, 0f, 200f, 100f)));
            Assert.That(innerTaller.Value.HostPath, Is.EqualTo("/Root/OuterClip"));
            Assert.That(clippedByOuter, Is.Not.Null);
            Assert.That(partialOverlap!.Value.EffectiveRect, Is.EqualTo(new Rect2(0f, 0f, 120f, 100f)));
            Assert.That(partialOverlap.Value.HostPath, Is.EqualTo("/Root/OuterClip -> /Root/OuterClip/InnerNarrow"));
            Assert.That(disjointInner, Is.EqualTo(outer));
            Assert.That(insideScroll, Is.Null);
        });
    }

    /// <summary>
    ///     验证 <see cref="FormWidthAudit" /> 与 <see cref="GodotUiReadabilityProbe" /> 预设选项集、列对齐漂移、行高比检测与诊断格式化。
    /// </summary>
    [Test]
    public void FormWidthAndReadabilityPresets_Should_EnforceThresholdsAndFormatDiagnostics()
    {
        var formIssues = FormWidthAudit.EvaluateFormRows(
            [
                new FormRowWidthMetrics("/Root/Form/RowA", 300f, 120f, 160f),
                new FormRowWidthMetrics("/Root/Form/RowB", 300f, 160f, 150f),
            ],
            FormWidthAuditOptions.CreateCompactViewport());
        var readabilityStrict = UiReadabilityOptions.CreateStrictAccessibility();
        var readabilityCompact = UiReadabilityOptions.CreateCompactViewport();
        var measuredZeroSpacingHeight = UiReadabilityAnalyzer.ComputeEffectiveLineHeight(
            effectiveFontSizePx: 16,
            measuredLineHeightPx: 20f,
            fontHeightPx: 19f,
            lineSpacingPx: 0f);
        var negativeSpacingHeight = UiReadabilityAnalyzer.ComputeEffectiveLineHeight(
            effectiveFontSizePx: 20,
            measuredLineHeightPx: 24f,
            fontHeightPx: 24f,
            lineSpacingPx: -6f);
        var tightLineHeight = UiReadabilityAnalyzer.CheckLineHeightRatio(
            "/Root/Paragraph",
            fontSizePx: 20,
            lineHeightPx: negativeSpacingHeight,
            readabilityStrict.MinLineHeightRatio);
        var healthyLineHeight = UiReadabilityAnalyzer.CheckLineHeightRatio(
            "/Root/ParagraphOk",
            fontSizePx: 16,
            lineHeightPx: measuredZeroSpacingHeight,
            readabilityStrict.MinLineHeightRatio);

        Assert.Multiple(() =>
        {
            Assert.That(measuredZeroSpacingHeight, Is.EqualTo(20f));
            Assert.That(negativeSpacingHeight, Is.EqualTo(18f));
            Assert.That(formIssues.Select(static i => i.Category), Does.Contain("form_row_horizontal_overflow"));
            Assert.That(formIssues.Select(static i => i.Category), Does.Contain("form_label_column_drift"));
            Assert.That(FormWidthAudit.FormatDiagnostics(formIssues), Does.Contain("FormWidthAudit:"));
            Assert.That(FormWidthAudit.FormatDiagnostics([]), Does.Contain("PASS"));

            Assert.That(readabilityStrict.RequireFocusVisibleOnInteractive, Is.True);
            Assert.That(readabilityStrict.DisallowEmptyInteractiveLabels, Is.True);
            Assert.That(readabilityCompact.CheckButtonChromeFit, Is.True);
            Assert.That(tightLineHeight?.Category, Is.EqualTo("line_height_too_tight"));
            Assert.That(healthyLineHeight, Is.Null);
            Assert.That(
                GodotUiReadabilityProbe.FormatDiagnostics(tightLineHeight is null ? [] : [tightLineHeight]),
                Does.Contain("GodotUiReadabilityProbe: 1 issue(s)"));
            Assert.That(GodotUiReadabilityProbe.FormatDiagnostics([]), Does.Contain("PASS"));
        });
    }

    private static AcceptanceFlagSpec[] CreateAcceptanceTestSpecs() =>
    [
        new("--smoke", RequiresValue: false, TriggersIsolation: true) { ExclusiveGroup = "run-mode" },
        new("--capture", RequiresValue: true, TriggersIsolation: true) { ExclusiveGroup = "run-mode" },
        new("--seed", RequiresValue: true, TriggersIsolation: false),
        new("--allow-empty-tag", RequiresValue: true, TriggersIsolation: false) { AllowBlankValue = true },
    ];

    private static PackedScene CreateManagedSceneShell()
    {
        var scene = (PackedScene)RuntimeHelpers.GetUninitializedObject(typeof(PackedScene));
#pragma warning disable CA1816 // Guard-only test shell without native Godot handle.
        GC.SuppressFinalize(scene);
#pragma warning restore CA1816
        return scene;
    }

    private sealed class TrackingDisposable(string name, List<string> order, bool throwOnDispose = false) : IDisposable
    {
        public void Dispose()
        {
            order.Add(name);
            if (throwOnDispose)
            {
                throw new InvalidOperationException($"Dispose failed for {name}");
            }
        }
    }

    private sealed class InlineProgress<T>(Action<T> handler) : IProgress<T>
    {
        public void Report(T value) => handler(value);
    }

    private sealed class FakeThreadedLoaderBackend(
        (GodotThreadedLoadStatus Status, float Progress)[] steps,
        object? result) : IGodotThreadedResourceLoaderBackend
    {
        private int _stepIndex;

        public int RequestCount
        {
            get;
            private set;
        }

        public Error RequestLoad(
            string resourcePath,
            string typeHint = "",
            bool useSubThreads = false,
            ResourceLoader.CacheMode cacheMode = ResourceLoader.CacheMode.Reuse)
        {
            RequestCount++;
            return Error.Ok;
        }

        public GodotThreadedLoadStatus GetStatus(string resourcePath, out float progress)
        {
            var idx = Math.Min(_stepIndex++, steps.Length - 1);
            progress = steps[idx].Progress;
            return steps[idx].Status;
        }

        public object? GetResource(string resourcePath) => result;
    }

    private sealed class FakeThemeTokenSource(
        Dictionary<(string, string), Color>? colors = null,
        Dictionary<(string, string), int>? fontSizes = null) : GodotThemeTokenReader.IThemeTokenSource
    {
        public int DefaultFontSize => 0;

        public bool TryGetColor(string name, string themeType, out Color value)
        {
            if (colors is not null && colors.TryGetValue((name, themeType), out value))
            {
                return true;
            }

            value = default;
            return false;
        }

        public bool TryGetConstant(string name, string themeType, out int value)
        {
            value = 0;
            return false;
        }

        public bool TryGetFontSize(string name, string themeType, out int value)
        {
            if (fontSizes is not null && fontSizes.TryGetValue((name, themeType), out value))
            {
                return true;
            }

            value = 0;
            return false;
        }

        public StyleBox? GetStylebox(string name, string themeType) => null;

        public Font? GetFont(string name, string themeType) => null;
    }

    private sealed class RecordingLoggerProvider : ILoggerProvider
    {
        public List<string> Messages { get; } = [];

        public int DisposedCount
        {
            get;
            private set;
        }

        public ILogger CreateLogger(string categoryName) => new RecordingLogger(Messages);

        public void Dispose() => DisposedCount++;

        private sealed class RecordingLogger(List<string> messages) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                messages.Add(formatter(state, exception));
            }
        }
    }

    private sealed class ScopedRecordingLoggerProvider : ILoggerProvider, ISupportExternalScope
    {
        private IExternalScopeProvider? _scopeProvider;

        public List<string> Entries { get; } = [];

        public int DisposedCount
        {
            get;
            private set;
        }

        public void SetScopeProvider(IExternalScopeProvider scopeProvider) => _scopeProvider = scopeProvider;

        public ILogger CreateLogger(string categoryName) => new ScopedLogger(this);

        public void Dispose() => DisposedCount++;

        private sealed class ScopedLogger(ScopedRecordingLoggerProvider owner) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => owner._scopeProvider?.Push(state);

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                var scopePrefix = string.Empty;
                var scopes = new List<string>();
                owner._scopeProvider?.ForEachScope(static (scope, acc) => acc.Add(scope?.ToString() ?? string.Empty), scopes);
                if (scopes.Count > 0)
                {
                    scopePrefix = $"[{string.Join('|', scopes)}] ";
                }

                owner.Entries.Add(scopePrefix + formatter(state, exception));
            }
        }
    }
}
