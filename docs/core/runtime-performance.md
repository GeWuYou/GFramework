---
title: "Runtime Performance Monitoring & Diagnostic Bundles"
description: "Low-overhead runtime frame monitoring, watchdog alerting, and self-contained ZIP diagnostic bundle export for GFramework.Core and GFramework.Godot."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions", "GeWuYou.GFramework.Godot"]
host: "any-dotnet"
key_apis: ["IRuntimePerformanceMonitor", "RuntimePerformanceMonitor", "RuntimePerformanceOptions", "IDiagnosticBundleWriter", "ZipDiagnosticBundleWriter", "DiagnosticBundleBudgetOptions", "DiagnosticEventRingBuffer", "HitchRingBuffer<TSample>", "FrameTimeHistogram", "NamedLatencyTracker", "DiagnosticExportWatermark", "GodotPerformanceMonitorNode", "GodotDiagnosticsCoordinator", "GodotEngineLogCollector", "GodotDiagnosticEnvironmentCollector"]
difficulty: "intermediate"
---

# Runtime Performance Monitoring & Diagnostic Bundles

`GFramework.Core` and `GFramework.Godot` provide low-overhead runtime frame monitoring, watchdog alerting, and self-contained `.zip` diagnostic bundle export suitable for both development profiling and player bug reports.

## Key Capabilities

- **Low-Overhead Default Monitoring**: Uses a fixed-size ring buffer and pre-indexed scope/gauge slots to keep steady-state frame recording at **0 bytes allocated**, making it safe to enable by default in Release builds and toggle off in game settings.
- **Opt-In Detailed Profiling**: Enable `DetailedScopesEnabled` for per-stage `BeginScope(...)` breakdowns and `GcTrackingEnabled` for GC collection / managed allocation tracking.
- **Rate-Limited Watchdog & Suppressions**: Detects frame spikes, severe stalls, sustained frame-time degradation, scope budget overruns, and GC spikes with per-category cooldowns and named suppressions (`Suppress("focus_loss")`, `Suppress("scene_transition")`). `GcSpike` alerts and `FormatAlertLine` include per-frame GC generation deltas and managed allocation size (`alloc=...KB`), while snapshot gauges and `FormatSummary` retain cumulative GC counts (`gc.total_gen0/1/2`), peak per-frame allocation (`gc.peak_alloc_bytes`), and per-kind alert counters (`alerts.*`).
- **One-Click Diagnostic Bundle Export**: `ZipDiagnosticBundleWriter` (`IDiagnosticBundleWriter`) validates relative entry paths against traversal and atomically writes UTF-8 diagnostic entries into a `.zip` archive.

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
});
services.AddDiagnosticBundleWriter();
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

1. Mount `GodotPerformanceMonitorNode` to sample Godot `Performance` and .NET runtime gauges (`render.draw_calls`, `render.primitives`, `render.video_mem_bytes`, `godot.objects`, `godot.nodes`, `godot.resources`, `godot.orphan_nodes`, `memory.static_bytes`, `memory.managed_bytes`, `memory.working_set_bytes`) every `0.5s` (and immediately refresh them on watchdog alerts so draw-call and memory metrics align with the spike frame), auto-suppress alerts on focus loss, and emit warnings via `GD.PushWarning` plus an optional rotating log directory.
2. Optionally attach the monitor to `GodotFpsOverlay` via `AttachPerformanceMonitor(monitor, showDetailedMetrics: true)` without changing default pure-FPS behavior.
3. Assemble and export a sanitized `.zip` diagnostic bundle with `GodotDiagnosticEnvironmentCollector.CollectCurrent()`, `BuildBundleEntries(...)`, and `IDiagnosticBundleWriter.WriteZip(...)`.

## Structured Telemetry Primitives, Exclusive Scope Timing & Budgeted Export {#telemetry-and-budget}

- **Exclusive Scope Timings**: With `RuntimePerformanceOptions.CollectExclusiveScopeTime` (enabled by default), `RuntimePerformanceMonitor` tracks self-exclusive durations for nested `BeginScope(...)` regions (`PerformanceScopeStats.TotalExclusiveMs`, `AverageExclusiveMs`, `MaxExclusiveMs`) while keeping steady-state frame recording at **0 bytes allocated**.
- **Telemetry Primitives**:
  - `DiagnosticEventRingBuffer` (`DiagnosticEventEntry`): bounded ring buffer for structured diagnostic events with timestamps, categories, severity levels, and message truncation.
  - `HitchRingBuffer<TSample>`: threshold-gated ring buffer that invokes `sampleFactory` lazily only on hitches (zero allocation on normal frames) and rejects re-entrant mutations inside the callback.
  - `FrameTimeHistogram` (`FrameHistogramSnapshot`): lock-free resettable frame-time distribution histogram.
  - `NamedLatencyTracker` (`LatencyCounterSnapshot`): named operation latency totals, peaks, and latest samples.
  - `DiagnosticExportWatermark` (`DiagnosticExportWatermarkSnapshot`): monotonic export watermark tracking last exported alert/hitch/event sequences and engine log byte offset to avoid duplicating log slices.
- **Budget-Bounded ZIP Export**: `ZipDiagnosticBundleWriter.WriteZipWithBudget(outputPath, entries, budgetOptions)` enforces `DiagnosticBundleBudgetOptions` (`MaxBundleBytes`, `DroppablePrefixes`, `TrimmableEntryPaths`, `FallbackTailMaxChars`). It builds the archive in memory, drops droppable prefixes and progressively trims/halves/drops trimmable entries as needed, throws `InvalidOperationException` without writing `outputPath` if still over budget, and otherwise publishes atomically.
- **Godot Incremental Log Reading & Coordinator**: `GodotEngineLogCollector.ReadSliceSince(...)` reads incremental `godot.log` slices while trimming trailing incomplete multi-byte UTF-8 sequences; `GodotDiagnosticsCoordinator` ties performance monitoring, session journaling, watermarked log slices, and budgeted ZIP export together into a structured `GodotDiagnosticExportResult`.
