---
title: "Runtime Performance Monitoring & Diagnostic Bundles"
description: "Low-overhead runtime frame monitoring, watchdog alerting, and self-contained ZIP diagnostic bundle export for GFramework.Core and GFramework.Godot."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions", "GeWuYou.GFramework.Godot"]
host: "any-dotnet"
key_apis: ["IRuntimePerformanceMonitor", "RuntimePerformanceMonitor", "RuntimePerformanceOptions", "ExclusiveScopeTracker", "EmaHitchDetector", "DiagnosticSessionJournal", "DiagnosticTextSanitizer", "IDiagnosticBundleWriter", "ZipDiagnosticBundleWriter", "DiagnosticBundleBudgetOptions", "DiagnosticEventRingBuffer", "HitchRingBuffer<TSample>", "FrameTimeHistogram", "NamedLatencyTracker", "DiagnosticExportWatermark", "GodotPerformanceMonitorNode", "GodotDiagnosticsCoordinator", "EngineGaugePeakTracker", "DiagnosticSummaryOptions", "GodotEngineLogCollector", "GodotDiagnosticEnvironmentCollector"]
difficulty: "intermediate"
---

# Runtime Performance Monitoring & Diagnostic Bundles

`GFramework.Core` and `GFramework.Godot` provide low-overhead runtime frame monitoring, watchdog alerting, and self-contained `.zip` diagnostic bundle export suitable for both development profiling and player bug reports.

## Key Capabilities

- **Low-Overhead Default Monitoring**: Uses a fixed-size ring buffer and pre-indexed scope/gauge slots to keep steady-state frame recording at **0 bytes allocated**, making it safe to enable by default in Release builds and toggle off in game settings. Configure `RuntimePerformanceOptions.StartupWarmupFrames` (range `0..600`) to skip cold-start shader compilation and asset warmup frames without triggering false severe-stall alerts.
- **Opt-In Detailed Profiling**: Enable `DetailedScopesEnabled` for per-stage `BeginScope(...)` breakdowns and `GcTrackingEnabled` for GC collection / managed allocation tracking.
- **Rate-Limited Watchdog & Suppressions**: Detects frame spikes, severe stalls, sustained frame-time degradation, scope budget overruns, and GC spikes with per-category cooldowns and named suppressions (`Suppress("focus_loss")`, `Suppress("scene_transition")`). `GcSpike` alerts and `FormatAlertLine` include per-frame GC generation deltas and managed allocation size (`alloc=...KB`), while snapshot gauges and `FormatSummary` retain cumulative GC counts (`gc.total_gen0/1/2`), peak per-frame allocation (`gc.peak_alloc_bytes`), and per-kind alert counters (`alerts.*`).
- **Cross-Session Diagnostic Journaling & Text Sanitization**: `DiagnosticSessionJournal` atomically persists session metadata (`meta.json`), crash reports (`crash_report.json`), and custom artifacts under `<rootDir>/sessions/<SessionId>/`, handles rolling retention cleanup, and detects prior abnormal exits at startup (`PreviousUncleanSession`). Pair it with `DiagnosticTextSanitizer` to strip UTF-8 BOMs, redact cross-platform user home directory prefixes, and safely read log tails.
- **Exclusive Scope Attribution, EMA Hitch Detection & Engine Gauge Peaks**: Use `ExclusiveScopeTracker` (`ExclusiveScopeToken`, `ExclusiveScopeFrameSample`) to attribute nested frame timings without double-counting child scopes (0 bytes allocated in steady state after scope names are first registered); pair `EmaHitchDetector` (`EmaHitchDetectorOptions`, `EmaHitchEvaluation`) with `HitchRingBuffer<TSample>` for adaptive hitch detection, and use `EngineGaugePeakTracker` / `DiagnosticSummaryOptions` inside `GodotDiagnosticsCoordinator` for session peak summaries.
- **One-Click Diagnostic Bundle Export**: `ZipDiagnosticBundleWriter` (`IDiagnosticBundleWriter`) validates relative entry paths against traversal and atomically writes performance snapshots, warning logs, sanitized environment info, engine logs, and recent session artifacts into a `.zip` archive.

## Core Setup

```csharp
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

services.AddRuntimePerformanceMonitor(options =>
{
    options.Enabled = true;
    options.DetailedScopesEnabled = false;
    options.GcTrackingEnabled = false;
    options.AutoLogWarnings = true;
    options.StartupWarmupFrames = 60;
});
services.AddDiagnosticBundleWriter();
```

To record crashes and abnormal exits across sessions, keep `DiagnosticSessionJournal` alive for the full application lifetime and update it from your exception and shutdown handlers:

```csharp
// Keep _journal alive on your application/host root until the process exits:
_journal = new DiagnosticSessionJournal(diagnosticsRootPath, maxRetainedSessions: 5);
var previousUnclean = _journal.StartSession(appVersion);
if (previousUnclean is not null)
{
    // The previous run exited abnormally; prompt the player to export a diagnostic bundle or archive it automatically.
}

// In your unhandled exception handler (thread-safe, never throws):
void OnUnhandledException(Exception exception)
{
    _journal.WriteCrashReport(exception, contextSummary: "scene=gameplay");
}

// In your clean shutdown handler (Dispose releases the active session lock):
void OnApplicationExiting()
{
    _journal.MarkCleanShutdown();
    _journal.Dispose();
}
```

Record frame deltas and optional scopes inside the main loop:

```csharp
using (monitor.BeginScope("sim.step"))
{
    StepSimulation(deltaSeconds);
}

monitor.RecordFrame(deltaSeconds);
```

## Godot Adapter

1. Mount `GodotPerformanceMonitorNode` to sample Godot `Performance` and .NET runtime gauges (`render.draw_calls`, `render.primitives`, `render.video_mem_bytes`, `godot.objects`, `godot.nodes`, `godot.resources`, `godot.orphan_nodes`, `memory.static_bytes`, `memory.managed_bytes`, `memory.working_set_bytes`) every `0.5s` (and immediately refresh them on watchdog alerts so draw-call and memory metrics align with the spike frame), and auto-suppress alerts on focus loss. Align `SessionId` with `DiagnosticSessionJournal.SessionId`, append environment headers via `SessionLogHeaderProvider`, and call `FlushLogWriter()` before export or shutdown to flush safely without closing the background log channel:

```csharp
var perfNode = new GodotPerformanceMonitorNode
{
    Monitor = monitor,
    SessionId = journal.SessionId,
    StartupWarmupFrames = 60,
    LogDirectoryPath = ProjectSettings.GlobalizePath("user://perf_logs"),
    SessionLogHeaderProvider = () => $"# Version={appVersion}"
};
AddChild(perfNode);
```

2. Optionally attach the monitor to `GodotFpsOverlay` via `AttachPerformanceMonitor(monitor, showDetailedMetrics: true)` to show average/P95 frame time and alert counts alongside FPS without changing default pure-FPS behavior:

```csharp
fpsOverlay.AttachPerformanceMonitor(monitor, showDetailedMetrics: true);
```

3. Collect the current and previous rotated Godot engine logs (`godot.log` / `godot*.log`) via `GodotEngineLogCollector`, combine them with sanitized historical session artifacts, and export a self-contained `.zip` diagnostic bundle:

```csharp
perfNode.FlushLogWriter();
var env = GodotDiagnosticEnvironmentCollector.CollectCurrent();
var snapshot = perfNode.CaptureSnapshotWithEngineGauges();
var (currentLog, previousLog) = GodotEngineLogCollector.CollectCurrent();

var extraEntries = new List<DiagnosticBundleEntry>
{
    new("settings_sanitized.json", sanitizedSettingsJson)
};
if (currentLog is not null)
{
    extraEntries.Add(new DiagnosticBundleEntry($"engine_logs/{currentLog.FileName}", currentLog.Content));
}
if (previousLog is not null)
{
    extraEntries.Add(new DiagnosticBundleEntry($"engine_logs/{previousLog.FileName}", previousLog.Content));
}

foreach (var session in journal.EnumerateRecentSessions(maxCount: 2, excludeCurrent: true))
{
    foreach (var (artifactName, artifactContent) in session.Artifacts)
    {
        var safeContent = DiagnosticTextSanitizer.SanitizePathAndSecrets(artifactContent);
        extraEntries.Add(new DiagnosticBundleEntry(
            $"recent_sessions/{session.Metadata.SessionId}/{artifactName}",
            safeContent));
    }
}

var entries = GodotDiagnosticEnvironmentCollector.BuildBundleEntries(
    env,
    snapshot,
    perfNode.GetBufferedWarningLines(),
    extraEntries: extraEntries);

bundleWriter.WriteZip(outputZipPath, entries);
```

## Structured Telemetry Primitives, Exclusive Scope Timing & Budgeted Export {#telemetry-and-budget}

- **Exclusive Scope Timings**: With `RuntimePerformanceOptions.DetailedScopesEnabled`, `RuntimePerformanceMonitor` tracks self-exclusive durations for nested `BeginScope(...)` regions (`PerformanceScopeStats.ExclusiveLastMs`, `ExclusiveAverageMs`, `ExclusiveMaxMs`) while keeping steady-state frame recording at **0 bytes allocated**.
- **Telemetry Primitives**:
  - `DiagnosticEventRingBuffer` (`DiagnosticEventEntry`): bounded ring buffer for structured diagnostic events with timestamps, categories, severity levels, and message truncation.
  - `HitchRingBuffer<TSample>`: threshold-gated ring buffer that invokes `sampleFactory` lazily only on hitches (zero allocation on normal frames) and rejects re-entrant mutations inside the callback.
  - `FrameTimeHistogram` (`FrameHistogramSnapshot`): lock-free resettable frame-time distribution histogram.
  - `NamedLatencyTracker` (`LatencyCounterSnapshot`): named operation latency totals, peaks, and latest samples.
  - `DiagnosticExportWatermark` (`DiagnosticExportWatermarkSnapshot`): monotonic export watermark tracking last exported alert/hitch/event sequences and engine log byte offset to avoid duplicating log slices.
- **Budget-Bounded ZIP Export**: `ZipDiagnosticBundleWriter.WriteZipWithBudget(outputPath, entries, budgetOptions)` enforces `DiagnosticBundleBudgetOptions` (`MaxBundleBytes`, `DroppablePrefixes`, `TrimmableEntryPaths`, `FallbackTailMaxChars`). It builds the archive in memory, drops droppable prefixes and progressively trims/halves/drops trimmable entries as needed, throws `InvalidOperationException` without writing `outputPath` if still over budget, and otherwise publishes atomically.
- **Godot Incremental Log Reading, One-Call Watermark Export & FPS Overlay Extensions**: `GodotEngineLogCollector.ReadSliceSince(...)` reads incremental `godot.log` slices while trimming trailing incomplete multi-byte UTF-8 sequences; `GodotDiagnosticsCoordinator.ExportBundleWithWatermark(...)` and `ExportBundleWithWatermarkAsync(...)` own watermark reservation, delta log/event capture (`godot_engine_delta.log` / `diagnostic_events.log`), budget-capped ZIP writing, and watermark commit internally; `GodotFpsOverlay.ExtraLinesProvider` appends dynamic diagnostic lines beneath the FPS readout and automatically invalidates its text cache when cleared.

```csharp
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Godot.Diagnostics;
using GFramework.Godot.UI;

// One-call async export: reserves watermark, captures delta logs & events, writes budgeted ZIP, and commits watermark
var result = await coordinator.ExportBundleWithWatermarkAsync(
    fileNamePrefix: "diag",
    entryFactory: prev => [new DiagnosticBundleEntry("summary.txt", $"PrevExport={prev.ExportIndex}")],
    monitorNode: perfMonitorNode);

// Append live diagnostic lines beneath the FPS badge (back on the Godot main thread)
fpsOverlay.ExtraLinesProvider = () => $"Entities: {activeEntities}\nActiveViewports: {activeViewports}";
```
