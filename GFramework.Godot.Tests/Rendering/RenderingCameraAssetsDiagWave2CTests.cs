// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Diagnostics;
using GFramework.Godot.Camera;
using GFramework.Godot.Data;
using GFramework.Godot.Diagnostics;
using GFramework.Godot.Rendering;
using Godot;

namespace GFramework.Godot.Tests.Rendering;

/// <summary>
///     验证 Wave 2C 纯内存渲染门控、节流视口、分辨率 MSAA 选配、资产缓存图集切片/缺失钩子、
///     俯视相机修饰键抑制与探测探针，以及诊断监控器纯托管辅助契约（无磁盘 I/O）。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class RenderingCameraAssetsDiagWave2CTests
{
    /// <summary>验证 <see cref="SubViewportBakeGate" /> 保持 <c>void RequestBake(int?)</c> 二进制兼容签名、4 态屏障、重入守卫与可注入探针。</summary>
    [Test]
    public void SubViewportBakeGate_Should_EnforceFourStateBarrierDrawGuardAndProbe()
    {
        var currentMode = RenderingServer.ViewportUpdateMode.Once;
        var gate = new SubViewportBakeGate(
            requiredFrames: 1,
            stallWatchdogFrames: 4,
            isHeadless: false,
            updateModeProbe: () => currentMode);

        // 显式验证 RequestBake(int?) 保持 void 返回签名（二进制与 Action<int?> 源码兼容）。
        Action<int?> legacyRequestBake = gate.RequestBake;
        legacyRequestBake(null);
        Assert.That(gate.BakeSerial, Is.EqualTo(1L));
        Assert.That(gate.State, Is.EqualTo(SubViewportBakeState.PendingDraw));

        Assert.That(gate.TryBeginDraw(out var outerScope), Is.True);
        using (outerScope)
        {
            Assert.Multiple(() =>
            {
                Assert.That(SubViewportBakeGate.IsInsideDraw, Is.True);
                Assert.That(gate.State, Is.EqualTo(SubViewportBakeState.DrawSubmitted));
                Assert.That(gate.TryBeginDraw(out var nestedScope), Is.False);
                Assert.That(nestedScope.Entered, Is.False);
            });
        }

        Assert.That(SubViewportBakeGate.IsInsideDraw, Is.False);
        Assert.That(gate.OnFrameRendered(), Is.False);
        Assert.That(gate.StallFramesElapsed, Is.EqualTo(1));

        currentMode = RenderingServer.ViewportUpdateMode.Disabled;
        Assert.That(gate.OnFrameRendered(), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(gate.State, Is.EqualTo(SubViewportBakeState.Ready));
            Assert.That(gate.HasReadyTexture, Is.True);
            Assert.That(gate.ReadySerial, Is.EqualTo(1L));
            Assert.That(gate.WasCompletedByWatchdog, Is.False);
        });
    }

    /// <summary>验证 <see cref="SubViewportBakeGate" /> 的序列号失效、4 帧卡死看门狗兜底以及无头渲染快速完成回退。</summary>
    [Test]
    public void SubViewportBakeGate_Should_EnforceSerialInvalidationWatchdogAndHeadlessFallback()
    {
        var gate = new SubViewportBakeGate(
            requiredFrames: 1,
            stallWatchdogFrames: 4,
            isHeadless: false,
            updateModeProbe: static () => RenderingServer.ViewportUpdateMode.Once);

        var serial = gate.RequestBakeWithSerial();
        Assert.That(gate.MarkDrawSubmitted(), Is.True);
        Assert.That(gate.HasReadyTexture, Is.False);
        Assert.That(gate.OnFrameRendered(), Is.False);
        Assert.That(gate.OnFrameRendered(), Is.False);
        Assert.That(gate.OnFrameRendered(), Is.False);
        Assert.That(gate.OnFrameRendered(), Is.True);

        var nextSerial = gate.RequestBakeWithSerial();
        var headlessGate = new SubViewportBakeGate(
            requiredFrames: 1,
            stallWatchdogFrames: 4,
            isHeadless: true,
            updateModeProbe: static () => RenderingServer.ViewportUpdateMode.Once);
        headlessGate.RequestBake();
        var headlessCompleted = headlessGate.OnFrameRendered();

        Assert.Multiple(() =>
        {
            Assert.That(serial, Is.EqualTo(1L));
            Assert.That(gate.ReadySerial, Is.EqualTo(1L));
            Assert.That(gate.WatchdogFallbackCount, Is.EqualTo(1L));
            Assert.That(nextSerial, Is.EqualTo(2L));
            Assert.That(gate.HasReadyTexture, Is.False);
            Assert.That(headlessCompleted, Is.True);
            Assert.That(headlessGate.HasReadyTexture, Is.True);
            Assert.That(headlessGate.WasCompletedByWatchdog, Is.False);
        });
    }

    /// <summary>验证 <see cref="ThrottledSubViewportController" /> 的暂停穿透单次刷新与连续预热帧计数，以及 <see cref="GodotSubViewportResolution" /> MSAA 选配解析。</summary>
    [Test]
    public void ThrottledSubViewportAndResolutionMsaa_Should_SupportOneShotWarmupAndSafeMsaa()
    {
        using var controller = new ThrottledSubViewportController(targetFps: 5.0, warmupFrames: 2);
        Assert.Multiple(() =>
        {
            Assert.That(controller.WarmupFramesRemaining, Is.EqualTo(2));
            Assert.That(controller.Step(0.001), Is.True);
            Assert.That(controller.Step(0.001), Is.True);
            Assert.That(controller.WarmupFramesRemaining, Is.Zero);
            Assert.That(controller.Step(0.05), Is.False);
        });

        controller.IsPaused = true;
        controller.MarkDirty();
        Assert.That(controller.Step(1.0), Is.False);

        controller.RequestOneShotRefresh();
        Assert.Multiple(() =>
        {
            Assert.That(controller.HasPendingOneShotRefresh, Is.True);
            Assert.That(controller.Step(0.001), Is.True);
            Assert.That(controller.HasPendingOneShotRefresh, Is.False);
            Assert.That(controller.Step(1.0), Is.False);
        });

        var (compatSafe2D, compatSafe3D) = GodotSubViewportResolution.ResolveRequestedMsaa(
            Viewport.Msaa.Msaa8X,
            requestedMsaa3D: Viewport.Msaa.Msaa8X,
            renderingMethod: "gl_compatibility",
            isHeadless: false);
        var (headlessSafe2D, headlessSafe3D) = GodotSubViewportResolution.ResolveRequestedMsaa(
            Viewport.Msaa.Msaa4X,
            Viewport.Msaa.Msaa2X,
            renderingMethod: "forward_plus",
            isHeadless: true);
        Assert.Multiple(() =>
        {
            Assert.That(compatSafe2D, Is.EqualTo(Viewport.Msaa.Disabled));
            Assert.That(compatSafe3D, Is.EqualTo(Viewport.Msaa.Msaa4X));
            Assert.That(headlessSafe2D, Is.EqualTo(Viewport.Msaa.Disabled));
            Assert.That(headlessSafe3D, Is.EqualTo(Viewport.Msaa.Disabled));
            Assert.That(
                () => GodotSubViewportResolution.Sync(host: null!, viewport: null, minPixels: 64, maxPixels: 4096, Viewport.Msaa.Msaa4X),
                Throws.Nothing);
        });
    }

    /// <summary>验证 <see cref="GodotAssetCache" /> 的图集单元格矩形计算、缓存切片与底图路径联动失效。</summary>
    [Test]
    public void GodotAssetCache_AtlasCell_Should_CacheComputeRectAndInvalidateWithSourcePath()
    {
        var atlas = new FakeAtlas(Width: 128, Height: 64);
        var backend = new FakeBackend
        {
            Assets = { ["res://sheets/icons.png"] = atlas },
        };
        using var cache = new GodotAssetCache(backend, cacheMissing: true);
        var factoryCalls = 0;

        bool QueryCell(int index, out FakeAtlasCell? cell) => cache.TryGetAtlasCellCore<FakeAtlas, FakeAtlasCell>(
            "res://sheets/icons.png",
            index,
            columns: 4,
            cellWidth: 32,
            cellHeight: 32,
            static a => (a.Width, a.Height),
            (a, rect) =>
            {
                factoryCalls++;
                return new FakeAtlasCell(a, rect);
            },
            out cell);

        var ok1 = QueryCell(5, out var cell1);
        var ok2 = QueryCell(5, out var cell2);
        var outOfBounds = QueryCell(8, out _);
        var invalidated = cache.Invalidate("res://sheets/icons.png");
        var okAfterInvalidate = QueryCell(5, out _);

        Assert.Multiple(() =>
        {
            Assert.That(ok1, Is.True);
            Assert.That(ok2, Is.True);
            Assert.That(cell1, Is.SameAs(cell2));
            Assert.That(cell1!.Region, Is.EqualTo(new Rect2(32f, 32f, 32f, 32f)));
            Assert.That(outOfBounds, Is.False);
            Assert.That(invalidated, Is.True);
            Assert.That(okAfterInvalidate, Is.True);
            Assert.That(factoryCalls, Is.EqualTo(2));
        });
    }

    /// <summary>验证 <see cref="GodotAssetCache" /> 缺失资产遥测回调与占位回退工厂钩子。</summary>
    [Test]
    public void GodotAssetCache_MissingAssetHooks_Should_RecordTelemetryAndReturnPlaceholder()
    {
        var placeholder = new FakeAtlas(Width: 16, Height: 16);
        var missingEvents = new List<(string Path, Type AssetType)>();
        using var cache = new GodotAssetCache(new FakeBackend(), cacheMissing: true)
        {
            OnMissingAsset = (path, type) => missingEvents.Add((path, type)),
            MissingAssetPlaceholderFactory = (path, type) =>
                string.Equals(path, "res://sheets/placeholder.png", StringComparison.Ordinal) && type == typeof(FakeAtlas)
                    ? placeholder
                    : null,
        };

        var missingPlain = cache.TryGet<FakeAtlas>("res://sheets/missing.png", out _);
        var missingWithFallback = cache.TryGet<FakeAtlas>("res://sheets/placeholder.png", out var resolved);

        Assert.Multiple(() =>
        {
            Assert.That(missingPlain, Is.False);
            Assert.That(missingWithFallback, Is.True);
            Assert.That(resolved, Is.SameAs(placeholder));
            Assert.That(cache.MissingAssetCount, Is.EqualTo(2L));
            Assert.That(missingEvents, Has.Count.EqualTo(2));
        });
    }

    /// <summary>验证 <see cref="GodotTopDownCamera2D" /> 的修饰键抑制（键盘与活跃中/右键拖拽均生效且松开无跳变）与确定性探测探针。</summary>
    [Test]
    public void GodotTopDownCamera2D_ModifierSuppressionAndActiveDragBaseline_Should_GateInputWithoutJump()
    {
        var options = new GodotTopDownCameraOptions
        {
            SuppressInputModifiers = CameraInputModifiers.Ctrl,
            SuppressDragModifiers = CameraInputModifiers.Shift,
            KeyboardPanSpeed = 400f,
            BoundsPaddingPx = 0f,
        };
        var bounds = new Rect2(0f, 0f, 1000f, 1000f);
        var ctrlMods = GodotTopDownCamera2D.CombineModifiers(ctrlPressed: true);
        var shiftMods = GodotTopDownCamera2D.CombineModifiers(ctrlPressed: false, shiftPressed: true);

        var (suppressedPos, _, _, _) = GodotTopDownCamera2D.StepDeterministicFrame(
            new Vector2(500f, 500f), 1f, 1f, bounds, options, 0.05, Vector2.Right, activeModifiers: ctrlMods);
        var (allowedPos, allowedZoom, _, allowedCooldown) = GodotTopDownCamera2D.StepDeterministicFrame(
            new Vector2(500f, 500f), 1f, 1.5f, bounds, options, 0.05, Vector2.Right, CameraInputModifiers.None, edgePanCooldownRemaining: 0.20f);

        // 活跃中键拖拽期间按下抑制修饰键：不产生平移且基线同步到新光标，松开修饰键后的首帧只计算增量不跳变。
        var (_, supDelta, supNextLast, supDidPan) = GodotTopDownCamera2D.ResolveDragMotionStep(
            middleDragging: true, rightPending: false, rightDragging: false, Vector2.Zero,
            new Vector2(100f, 100f), new Vector2(300f, 200f), 6f, isModifierSuppressed: true);
        var (_, resumeDelta, _, resumeDidPan) = GodotTopDownCamera2D.ResolveDragMotionStep(
            middleDragging: true, rightPending: false, rightDragging: false, Vector2.Zero,
            supNextLast, new Vector2(310f, 205f), 6f, isModifierSuppressed: false);

        Assert.Multiple(() =>
        {
            Assert.That(GodotTopDownCamera2D.IsModifierSuppressed(ctrlMods, options.SuppressInputModifiers), Is.True);
            Assert.That(GodotTopDownCamera2D.IsModifierSuppressed(shiftMods, options.SuppressInputModifiers, options.SuppressDragModifiers), Is.True);
            Assert.That(GodotTopDownCamera2D.IsModifierSuppressed(shiftMods, options.SuppressInputModifiers, options.SuppressZoomModifiers), Is.False);
            Assert.That(suppressedPos, Is.EqualTo(new Vector2(500f, 500f)));
            Assert.That(allowedPos.X, Is.GreaterThan(500f));
            Assert.That(allowedZoom, Is.GreaterThan(1f));
            Assert.That(allowedCooldown, Is.EqualTo(0.15f).Within(1e-4f));
            Assert.That(supDidPan, Is.False);
            Assert.That(supDelta, Is.EqualTo(Vector2.Zero));
            Assert.That(supNextLast, Is.EqualTo(new Vector2(300f, 200f)));
            Assert.That(resumeDidPan, Is.True);
            Assert.That(resumeDelta, Is.EqualTo(new Vector2(10f, 5f)));
        });
    }

    /// <summary>验证常驻 GC 增量、0.5 秒引擎峰值追踪器以及监控器替换时的暂停抑制迁移。</summary>
    [Test]
    public void PerformanceMonitorHelpers_Should_TrackGcDeltasEnginePeaksAndTransferPauseSuppression()
    {
        var last0 = 0;
        var last1 = 0;
        var last2 = 0;
        var initialized = false;
        var firstGc = GodotPerformanceMonitorNode.ComputeGcDeltas(10, 2, 1, ref last0, ref last1, ref last2, ref initialized);
        var secondGc = GodotPerformanceMonitorNode.ComputeGcDeltas(13, 3, 2, ref last0, ref last1, ref last2, ref initialized);

        var oldMonitor = new RuntimePerformanceMonitor();
        var newMonitor = new RuntimePerformanceMonitor();
        var focusActive = false;
        var pauseActive = true;
        oldMonitor.Suppress("pause");
        GodotPerformanceMonitorNode.TransferMonitorSuppressions(
            oldMonitor,
            newMonitor,
            suppressOnFocusLoss: true,
            isApplicationFocused: true,
            suppressOnPause: true,
            isSceneTreePaused: true,
            isInsideTree: true,
            ref focusActive,
            ref pauseActive);

        var peakTracker = new EngineGaugePeakTracker();
        peakTracker.RecordSample(5.0, 2.0, 120, 4000, 1024, 500, 120, 80, 0, 16_000_000, 64_000_000);
        peakTracker.RecordSample(12.5, 1.5, 280, 9500, 2048, 650, 180, 90, 3, 24_000_000, 72_000_000);
        peakTracker.PublishToMonitor(oldMonitor);
        var peaks = peakTracker.CaptureSnapshot();

        Assert.Multiple(() =>
        {
            Assert.That(firstGc, Is.EqualTo((0, 0, 0)));
            Assert.That(secondGc, Is.EqualTo((3, 1, 1)));
            Assert.That(oldMonitor.IsSuppressed, Is.False);
            Assert.That(newMonitor.IsSuppressed, Is.True);
            Assert.That(pauseActive, Is.True);
            Assert.That(peaks.PeakDrawCalls, Is.EqualTo(280));
        });
    }

    /// <summary>验证恢复宽限帧数精确支持 0/1 帧，以及显式外部 <c>hitchSequenceProvider</c> 绝不被监控告警计数覆盖。</summary>
    [Test]
    public void PerformanceMonitorAndWatermarkHelpers_Should_HonorExactGraceFramesAndIsolatedExternalHitchSequence()
    {
        // 验证 PostResumeHitchSuppressionFrames 设为 0 或 1 时精确生效，不会被默认 2 帧覆盖。
        var detectorZero = new EmaHitchDetector(new EmaHitchDetectorOptions { WarmupFrames = 0, PostResumeSuppressionFrames = 0 });
        detectorZero.Suppress("pause");
        GodotPerformanceMonitorNode.ReleaseHitchDetectorSuppression(detectorZero, "pause", postResumeHitchSuppressionFrames: 0);

        var detectorOne = new EmaHitchDetector(new EmaHitchDetectorOptions { WarmupFrames = 0, PostResumeSuppressionFrames = 0 });
        detectorOne.Suppress("pause");
        GodotPerformanceMonitorNode.ReleaseHitchDetectorSuppression(detectorOne, "pause", postResumeHitchSuppressionFrames: 1);

        // 显式外部 hitchSequenceProvider (3) 绝不被无关监控告警计数 (100) 覆盖。
        var explicitSeq = GodotDiagnosticsCoordinator.ResolveEffectiveHitchSequence(
            previousHitchSequence: 0L,
            fallbackMonitorHitchSequence: 100L,
            hitchSequenceProvider: static () => 3L);
        var fallbackSeq = GodotDiagnosticsCoordinator.ResolveEffectiveHitchSequence(
            previousHitchSequence: 0L,
            fallbackMonitorHitchSequence: 100L,
            hitchSequenceProvider: null);

        Assert.Multiple(() =>
        {
            Assert.That(detectorZero.GraceFramesRemaining, Is.Zero);
            Assert.That(detectorOne.GraceFramesRemaining, Is.EqualTo(1));
            Assert.That(explicitSeq, Is.EqualTo(3L));
            Assert.That(fallbackSeq, Is.EqualTo(100L));
        });
    }

    private sealed record FakeAtlas(int Width, int Height);

    private sealed record FakeAtlasCell(FakeAtlas Atlas, Rect2 Region);

    private sealed class FakeBackend : IGodotResourceLoaderBackend
    {
        public Dictionary<string, object> Assets { get; } = new(StringComparer.Ordinal);

        public bool Exists(string resourcePath) => Assets.ContainsKey(resourcePath);

        public object? Load(string resourcePath, Type resourceType) =>
            Assets.TryGetValue(resourcePath, out var value) && resourceType.IsInstanceOfType(value)
                ? value
                : null;
    }
}
