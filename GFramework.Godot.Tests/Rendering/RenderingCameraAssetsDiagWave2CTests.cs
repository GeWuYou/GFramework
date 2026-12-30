// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO.Compression;
using GFramework.Core.Diagnostics;
using GFramework.Godot.Camera;
using GFramework.Godot.Data;
using GFramework.Godot.Diagnostics;
using GFramework.Godot.Rendering;
using Godot;

namespace GFramework.Godot.Tests.Rendering;

/// <summary>
///     验证 Wave 2C 渲染门控、节流视口、分辨率 MSAA 选配、资产缓存图集切片/缺失钩子、
///     俯视相机修饰键抑制与探测探针，以及诊断监控器/协调器增强契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class RenderingCameraAssetsDiagWave2CTests
{
    /// <summary>验证 <see cref="SubViewportBakeGate" /> 的 4 态 GPU 屏障、线程静态重入保护与可注入探针完成信号。</summary>
    [Test]
    public void SubViewportBakeGate_Should_EnforceFourStateBarrierDrawGuardAndProbe()
    {
        var currentMode = RenderingServer.ViewportUpdateMode.Once;
        var gate = new SubViewportBakeGate(
            requiredFrames: 1,
            stallWatchdogFrames: 4,
            isHeadless: false,
            updateModeProbe: () => currentMode);

        Assert.That(gate.State, Is.EqualTo(SubViewportBakeState.Idle));
        Assert.That(gate.HasReadyTexture, Is.False);

        var serial1 = gate.RequestBake();
        Assert.That(serial1, Is.EqualTo(1L));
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

        var serial = gate.RequestBake();
        Assert.That(gate.MarkDrawSubmitted(), Is.True);
        Assert.That(gate.HasReadyTexture, Is.False);
        Assert.That(gate.OnFrameRendered(), Is.False);
        Assert.That(gate.OnFrameRendered(), Is.False);
        Assert.That(gate.OnFrameRendered(), Is.False);
        Assert.That(gate.OnFrameRendered(), Is.True);

        var nextSerial = gate.RequestBake();
        var headlessGate = new SubViewportBakeGate(
            requiredFrames: 1,
            stallWatchdogFrames: 4,
            isHeadless: true,
            updateModeProbe: static () => RenderingServer.ViewportUpdateMode.Once);
        _ = headlessGate.RequestBake();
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
            requestedMsaa3D: null,
            renderingMethod: "gl_compatibility",
            isHeadless: false);
        var (headlessSafe2D, headlessSafe3D) = GodotSubViewportResolution.ResolveRequestedMsaa(
            Viewport.Msaa.Msaa4X,
            Viewport.Msaa.Msaa2X,
            renderingMethod: "forward_plus",
            isHeadless: true);
        Assert.Multiple(() =>
        {
            Assert.That(compatSafe2D, Is.EqualTo(Viewport.Msaa.Msaa4X));
            Assert.That(compatSafe3D, Is.Null);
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

    /// <summary>验证 <see cref="GodotTopDownCamera2D" /> 的修饰键抑制（如 Ctrl）与确定性单帧探测探针。</summary>
    [Test]
    public void GodotTopDownCamera2D_ModifierSuppressionAndDeterministicProbe_Should_GateInputCorrectly()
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
            position: new Vector2(500f, 500f),
            zoom: 1f,
            targetZoom: 1f,
            worldBounds: bounds,
            options: options,
            deltaSeconds: 0.05,
            keyboardDirection: Vector2.Right,
            activeModifiers: ctrlMods);
        var (allowedPos, allowedZoom, _, allowedCooldown) = GodotTopDownCamera2D.StepDeterministicFrame(
            position: new Vector2(500f, 500f),
            zoom: 1f,
            targetZoom: 1.5f,
            worldBounds: bounds,
            options: options,
            deltaSeconds: 0.05,
            keyboardDirection: Vector2.Right,
            activeModifiers: CameraInputModifiers.None,
            edgePanCooldownRemaining: 0.20f);

        Assert.Multiple(() =>
        {
            Assert.That(GodotTopDownCamera2D.IsModifierSuppressed(ctrlMods, options.SuppressInputModifiers), Is.True);
            Assert.That(GodotTopDownCamera2D.IsModifierSuppressed(shiftMods, options.SuppressInputModifiers, options.SuppressDragModifiers), Is.True);
            Assert.That(GodotTopDownCamera2D.IsModifierSuppressed(shiftMods, options.SuppressInputModifiers, options.SuppressZoomModifiers), Is.False);

            Assert.That(suppressedPos, Is.EqualTo(new Vector2(500f, 500f)));
            Assert.That(allowedPos.X, Is.GreaterThan(500f));
            Assert.That(allowedZoom, Is.GreaterThan(1f));
            Assert.That(allowedCooldown, Is.EqualTo(0.15f).Within(1e-4f));
        });
    }

    /// <summary>验证常驻 GC 增量、0.5 秒引擎峰值追踪器与暂停 2 帧宽限抑制下的 EMA 卡顿采集。</summary>
    [Test]
    public void PerformanceMonitorHelpers_Should_TrackGcDeltasEnginePeaksAndHitchGraceSuppression()
    {
        var last0 = 0;
        var last1 = 0;
        var last2 = 0;
        var initialized = false;
        var firstGc = GodotPerformanceMonitorNode.ComputeGcDeltas(10, 2, 1, ref last0, ref last1, ref last2, ref initialized);
        var secondGc = GodotPerformanceMonitorNode.ComputeGcDeltas(13, 3, 2, ref last0, ref last1, ref last2, ref initialized);

        var monitor = new RuntimePerformanceMonitor();
        var peakTracker = new EngineGaugePeakTracker();
        peakTracker.RecordSample(5.0, 2.0, 120, 4000, 1024, 500, 120, 80, 0, 16_000_000, 64_000_000);
        peakTracker.RecordSample(12.5, 1.5, 280, 9500, 2048, 650, 180, 90, 3, 24_000_000, 72_000_000);
        peakTracker.PublishToMonitor(monitor);
        monitor.RecordFrame(0.016);
        var perfSnapshot = monitor.CaptureSnapshot();
        var peaks = peakTracker.CaptureSnapshot();

        var detector = new EmaHitchDetector(new EmaHitchDetectorOptions
        {
            WarmupFrames = 3,
            PostResumeSuppressionFrames = 2,
        });
        var hitches = new HitchRingBuffer<GodotHitchRecord>(capacity: 8);
        for (var i = 0; i < 4; i++)
        {
            _ = GodotPerformanceMonitorNode.EvaluateAndRecordHitch(detector, hitches, 16.0, 0, 0, 0, DateTime.UtcNow);
        }

        detector.Suppress("pause");
        detector.Resume("pause");
        var suppressed1 = GodotPerformanceMonitorNode.EvaluateAndRecordHitch(detector, hitches, 80.0, 1, 0, 0, DateTime.UtcNow);
        var suppressed2 = GodotPerformanceMonitorNode.EvaluateAndRecordHitch(detector, hitches, 80.0, 1, 0, 0, DateTime.UtcNow);
        var recordedHitch = GodotPerformanceMonitorNode.EvaluateAndRecordHitch(detector, hitches, 65.0, 2, 1, 1, DateTime.UtcNow);

        Assert.Multiple(() =>
        {
            Assert.That(firstGc, Is.EqualTo((0, 0, 0)));
            Assert.That(secondGc, Is.EqualTo((3, 1, 1)));
            Assert.That(peaks.SampleCount, Is.EqualTo(2));
            Assert.That(peaks.PeakDrawCalls, Is.EqualTo(280));
            Assert.That(perfSnapshot.Gauges["peak.draw_calls"], Is.EqualTo(280));
            Assert.That(suppressed1, Is.False);
            Assert.That(suppressed2, Is.False);
            Assert.That(recordedHitch, Is.True);
            Assert.That(hitches.Count, Is.EqualTo(1));
            Assert.That(hitches.Snapshot()[0].GcGen2Delta, Is.EqualTo(1));
        });
    }

    /// <summary>验证诊断协调器 <c>hitchSequenceProvider</c> 同步与异步水印同步，以及版本号覆盖解析。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task DiagnosticsCoordinator_HitchSequenceProvider_Should_AdvanceWatermarkSyncAndAsync()
    {
        long hitchSeq = 1L;
        var tempRoot = Path.Combine(Path.GetTempPath(), $"gf_diag_2c_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            using var coordinator = new GodotDiagnosticsCoordinator(tempRoot, appVersion: "5.4.0", skipEngineLogCollection: true);
            var syncResult = coordinator.ExportBundleWithWatermark("diag", hitchSequenceProvider: () => hitchSeq);
            var afterSync = coordinator.Watermark.Capture();

            hitchSeq = 2L;
            var asyncResult = await coordinator.ExportBundleWithWatermarkAsync("diag", hitchSequenceProvider: () => hitchSeq)
                .ConfigureAwait(false);
            var afterAsync = coordinator.Watermark.Capture();

            var resolvedOverride = GodotDiagnosticEnvironmentCollector.ResolveApplicationVersion("5.4.0-rc1\n", "1.0.0");
            var resolvedFallback = GodotDiagnosticEnvironmentCollector.ResolveApplicationVersion("   ", "1.2.3");

            Assert.Multiple(() =>
            {
                Assert.That(syncResult.Succeeded, Is.True);
                Assert.That(afterSync.LastExportedHitchSequence, Is.EqualTo(1L));
                Assert.That(asyncResult.Succeeded, Is.True);
                Assert.That(afterAsync.LastExportedHitchSequence, Is.EqualTo(2L));
                Assert.That(resolvedOverride, Is.EqualTo("5.4.0-rc1"));
                Assert.That(resolvedFallback, Is.EqualTo("1.2.3"));
            });
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    /// <summary>验证标准脱敏 <c>summary.txt</c> 构建器正确融合会话、引擎峰值、卡顿统计、水印计数与脱敏扩展段落。</summary>
    [Test]
    public void DiagnosticsCoordinator_StandardSummaryBuilder_Should_IncludePeaksHitchesCountersAndSanitize()
    {
        var monitor = new RuntimePerformanceMonitor();
        monitor.RecordFrame(0.016);
        var perfSnapshot = monitor.CaptureSnapshot();
        var peaks = new GodotEngineGaugePeaksSnapshot(2, 12.5, 2.0, 280, 9500, 2048, 650, 180, 90, 3, 24_000_000, 72_000_000);
        var env = new GodotEnvironmentSummary("5.4.0-rc1", "Release", "4.8.0", "Linux", 8, "gl_compatibility", "MockGPU");

        var tempRoot = Path.Combine(Path.GetTempPath(), $"gf_diag_sum_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            using var coordinator = new GodotDiagnosticsCoordinator(tempRoot, appVersion: "5.4.0", skipEngineLogCollection: true);
            coordinator.SetWatermarkCounter("entities", 42);
            var summaryEntry = coordinator.CreateStandardSummaryEntry(
                env,
                perfSnapshot,
                new DiagnosticSummaryOptions
                {
                    EnginePeaks = peaks,
                    TotalHitchCount = 1L,
                    LatestHitchSequence = 1L,
                    ExtraMetadata = new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        ["save_path"] = "/home/alice/secret/save.json",
                    },
                    ExtraSections = ["Custom Section\nLine 2"],
                });

            var result = coordinator.ExportBundleWithWatermark("diag", extraEntries: [summaryEntry]);
            var extracted = ReadZipEntryText(result.FilePath, "summary.txt");

            Assert.Multiple(() =>
            {
                Assert.That(result.Succeeded, Is.True);
                Assert.That(extracted, Is.Not.Null);
                Assert.That(extracted, Does.Contain("SessionId"));
                Assert.That(extracted, Does.Contain("Engine Peaks (2 samples)"));
                Assert.That(extracted, Does.Contain("Hitches      : total=1 latestSeq=1"));
                Assert.That(extracted, Does.Contain("entities: 42"));
                Assert.That(extracted, Does.Contain("<USER_DIR>/secret/save.json"));
                Assert.That(extracted, Does.Not.Contain("/home/alice"));
                Assert.That(extracted, Does.Contain("Custom Section"));
            });
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    private static string? ReadZipEntryText(string zipPath, string entryName)
    {
        using var zip = ZipFile.OpenRead(zipPath);
        var entry = zip.GetEntry(entryName);
        if (entry is null)
        {
            return null;
        }

        using var reader = new StreamReader(entry.Open());
        return reader.ReadToEnd();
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
