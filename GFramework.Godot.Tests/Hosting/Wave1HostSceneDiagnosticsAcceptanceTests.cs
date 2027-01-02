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
    ///     验证 <see cref="GodotAcceptance" /> 增强：拒绝空白参数值、校验互斥参数组（Spec 声明与显式组）以及非抛异常 <c>TryParse</c>。
    /// </summary>
    [Test]
    public void GodotAcceptance_TryParseAndValidation_Should_RejectBlankValuesAndMutuallyExclusiveGroups()
    {
        var specs = CreateAcceptanceTestSpecs();
        var nullParsed = GodotAcceptance.TryParse(null, out var nullAcceptance, out var nullValidation);
        var blankParsed = GodotAcceptance.TryParse(["--capture", "   "], specs, out var blankAcceptance, out var blankValidation);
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
            Assert.That(blankParsed, Is.False);
            Assert.That(blankAcceptance, Is.Null);
            Assert.That(blankValidation.Errors, Has.Some.Contains("non-blank"));
            Assert.That(new GodotAcceptance(["--capture", "   "]).Value("--capture"), Is.Null);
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
        var borderIssues = UiBorderAuditProbe.EvaluateBorderBox(
            "/Root/Card",
            new Rect2(10, 10, 40, 20),
            new UiBoxMargins(2, 2, 2, 2),
            new UiBoxMargins(4, 4, 4, 4),
            borderStrict,
            cornerRadii: new UiBoxMargins(14, 14, 14, 14),
            focusDrawsCenter: true);
        var borderOverlapIssues = UiBorderAuditProbe.EvaluateSiblingBorderOverlaps(
            [
                new UiOverlapCandidate<string>("/Root/PanelA", "Layer0", new Rect2(0, 0, 100, 40)),
                new UiOverlapCandidate<string>("/Root/PanelB", "Layer0", new Rect2(80, 0, 100, 40)),
            ],
            borderStrict);

        Assert.Multiple(() =>
        {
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
        var tightLineHeight = UiReadabilityAnalyzer.CheckLineHeightRatio(
            "/Root/Paragraph",
            fontSizePx: 16,
            lineHeightPx: 16f,
            readabilityStrict.MinLineHeightRatio);
        var healthyLineHeight = UiReadabilityAnalyzer.CheckLineHeightRatio(
            "/Root/ParagraphOk",
            fontSizePx: 16,
            lineHeightPx: 20f,
            readabilityStrict.MinLineHeightRatio);

        Assert.Multiple(() =>
        {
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
}
