---
title: "GFramework.Core.Abstractions API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Core.Abstractions."
packages:
  - "GeWuYou.GFramework.Core.Abstractions"
doc_type: "reference"
generated: true
---

# GFramework.Core.Abstractions {#overview}

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Core.Abstractions` |
| Assembly | `GFramework.Core.Abstractions` |
| Target Frameworks | `net10.0` |
| Namespaces | 24 |
| Documented Types | 119 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-core-abstractions) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Core.Abstractions.Architectures`](#ns-gframework-core-abstractions-architectures) | 5 |
| [`GFramework.Core.Abstractions.Bases`](#ns-gframework-core-abstractions-bases) | 4 |
| [`GFramework.Core.Abstractions.Concurrency`](#ns-gframework-core-abstractions-concurrency) | 4 |
| [`GFramework.Core.Abstractions.Coroutine`](#ns-gframework-core-abstractions-coroutine) | 9 |
| [`GFramework.Core.Abstractions.Data`](#ns-gframework-core-abstractions-data) | 1 |
| [`GFramework.Core.Abstractions.Diagnostics`](#ns-gframework-core-abstractions-diagnostics) | 18 |
| [`GFramework.Core.Abstractions.Enums`](#ns-gframework-core-abstractions-enums) | 1 |
| [`GFramework.Core.Abstractions.Events`](#ns-gframework-core-abstractions-events) | 6 |
| [`GFramework.Core.Abstractions.Lifecycle`](#ns-gframework-core-abstractions-lifecycle) | 6 |
| [`GFramework.Core.Abstractions.Localization`](#ns-gframework-core-abstractions-localization) | 15 |
| [`GFramework.Core.Abstractions.Logging`](#ns-gframework-core-abstractions-logging) | 5 |
| [`GFramework.Core.Abstractions.Pause`](#ns-gframework-core-abstractions-pause) | 5 |
| [`GFramework.Core.Abstractions.Pool`](#ns-gframework-core-abstractions-pool) | 3 |
| [`GFramework.Core.Abstractions.Properties`](#ns-gframework-core-abstractions-properties) | 1 |
| [`GFramework.Core.Abstractions.Property`](#ns-gframework-core-abstractions-property) | 2 |
| [`GFramework.Core.Abstractions.Registries`](#ns-gframework-core-abstractions-registries) | 2 |
| [`GFramework.Core.Abstractions.Resource`](#ns-gframework-core-abstractions-resource) | 4 |
| [`GFramework.Core.Abstractions.Serializer`](#ns-gframework-core-abstractions-serializer) | 2 |
| [`GFramework.Core.Abstractions.State`](#ns-gframework-core-abstractions-state) | 6 |
| [`GFramework.Core.Abstractions.StateManagement`](#ns-gframework-core-abstractions-statemanagement) | 11 |
| [`GFramework.Core.Abstractions.Storage`](#ns-gframework-core-abstractions-storage) | 2 |
| [`GFramework.Core.Abstractions.Time`](#ns-gframework-core-abstractions-time) | 1 |
| [`GFramework.Core.Abstractions.Utility.Numeric`](#ns-gframework-core-abstractions-utility-numeric) | 5 |
| [`GFramework.Core.Abstractions.Versioning`](#ns-gframework-core-abstractions-versioning) | 1 |

## `GFramework.Core.Abstractions.Architectures` {#ns-gframework-core-abstractions-architectures}

### `ArchitecturePhaseChangedEventArgs` {#type-gframework-core-abstractions-architectures-architecturephasechangedeventargs}

`public sealed class ArchitecturePhaseChangedEventArgs`

An observation of one architecture's operation state.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ArchitecturePhaseChangedEventArgs(ArchitecturePhase phase)` | An observation of one architecture's operation state. |
| Property | `ArchitecturePhase Phase { get; }` | The newly entered state. |

### `IArchitecture` {#type-gframework-core-abstractions-architectures-iarchitecture}

`public interface IArchitecture`

Optional owner of one service provider and an explicitly ordered startup/stop operation.

> Business objects receive their dependencies directly; only composition roots should resolve through Services.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `IServiceProvider Services { get; }` | Root service access, including standard keyed resolution; rejected before build and during external stop. |
| Method | `Task WaitUntilReadyAsync()` | Waits for startup, including failure cleanup; cancellation and failure remain observable. Returns: The unique readiness result. |

### `IArchitectureConfiguration` {#type-gframework-core-abstractions-architectures-iarchitectureconfiguration}

`public interface IArchitectureConfiguration`

Optional instance configuration; container and lifecycle safety cannot be disabled.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `LoggerProperties LoggerProperties { get; set; }` | The externally owned logger factory, or null for a framework-owned instance factory. |

### `IArchitectureModule` {#type-gframework-core-abstractions-architectures-iarchitecturemodule}

`public interface IArchitectureModule`

Groups service descriptions without performing activation, IO, or process-wide registration.

> Runtime work belongs to explicitly registered components, not to a second module lifecycle.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void ConfigureServices(IServiceCollection services)` | Adds this module's descriptions to the current composition root. |

### `IAsyncArchitectureHost` {#type-gframework-core-abstractions-architectures-iasyncarchitecturehost}

`public interface IAsyncArchitectureHost`

Declares that a composition root requires asynchronous host attachment.

> Implement explicitly on asynchronous hosts. Architecture invokes this capability once, after components start; callers must use InitializeAsync. Thread-affine hosts dispatch their own native operations. Ordinary business services do not implement this interface.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ValueTask StartHostAsync(CancellationToken cancellationToken)` | Attaches the host after component startup and before readiness is published. Returns: Completion of required host setup; failures trigger normal startup rollback. |

## `GFramework.Core.Abstractions.Bases` {#ns-gframework-core-abstractions-bases}

### `IHasKey<TKey>` {#type-gframework-core-abstractions-bases-ihaskey-1}

`public interface IHasKey<TKey>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `TKey Key { get; }` | — |

### `IKeyValue<TKey, TValue>` {#type-gframework-core-abstractions-bases-ikeyvalue-2}

`public interface IKeyValue<TKey, TValue>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `TKey Key { get; }` | — |
| Property | `TValue Value { get; }` | — |

### `IPrioritized` {#type-gframework-core-abstractions-bases-iprioritized}

`public interface IPrioritized`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `int Priority { get; }` | — |

### `PriorityGroup` {#type-gframework-core-abstractions-bases-prioritygroup}

`public static class PriorityGroup`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `const int Critical` | — |
| Field | `const int Deferred` | — |
| Field | `const int High` | — |
| Field | `const int Low` | — |
| Field | `const int Normal` | — |

## `GFramework.Core.Abstractions.Concurrency` {#ns-gframework-core-abstractions-concurrency}

### `IAsyncKeyLockManager` {#type-gframework-core-abstractions-concurrency-iasynckeylockmanager}

`public interface IAsyncKeyLockManager`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IAsyncLockHandle AcquireLock(string key)` | — |
| Method | `IReadOnlyDictionary<string, LockInfo> GetActiveLocks()` | — |
| Method | `LockStatistics GetStatistics()` | — |
| Method | `ValueTask<IAsyncLockHandle> AcquireLockAsync(string key, CancellationToken cancellationToken)` | — |

### `IAsyncLockHandle` {#type-gframework-core-abstractions-concurrency-iasynclockhandle}

`public interface IAsyncLockHandle`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `long AcquiredTicks { get; }` | — |
| Property | `string Key { get; }` | — |

### `LockInfo` {#type-gframework-core-abstractions-concurrency-lockinfo}

`public readonly struct LockInfo`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `int ReferenceCount { get; init; }` | — |
| Property | `int WaitingCount { get; init; }` | — |
| Property | `long LastAccessTicks { get; init; }` | — |
| Property | `string Key { get; init; }` | — |

### `LockStatistics` {#type-gframework-core-abstractions-concurrency-lockstatistics}

`public readonly struct LockStatistics`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `int ActiveLockCount { get; init; }` | — |
| Property | `int TotalAcquired { get; init; }` | — |
| Property | `int TotalCleaned { get; init; }` | — |
| Property | `int TotalReleased { get; init; }` | — |

## `GFramework.Core.Abstractions.Coroutine` {#ns-gframework-core-abstractions-coroutine}

### `CoroutineCompletionStatus` {#type-gframework-core-abstractions-coroutine-coroutinecompletionstatus}

`public enum CoroutineCompletionStatus`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Cancelled` | — |
| Field | `Completed` | — |
| Field | `Faulted` | — |
| Field | `Unknown` | — |

### `CoroutineExecutionStage` {#type-gframework-core-abstractions-coroutine-coroutineexecutionstage}

`public enum CoroutineExecutionStage`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Deferred` | — |
| Field | `FixedUpdate` | — |
| Field | `Update` | — |

### `CoroutineFailurePolicy` {#type-gframework-core-abstractions-coroutine-coroutinefailurepolicy}

`public enum CoroutineFailurePolicy`

Failure propagation between tasks with a common owner; cancellation always flows downwards.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `FailFast` | A failing child fails its flow and cancels its siblings. |
| Field | `Supervisor` | Independent tasks retain their results; one failure does not cancel siblings. |

### `CoroutinePriority` {#type-gframework-core-abstractions-coroutine-coroutinepriority}

`public enum CoroutinePriority`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `High` | — |
| Field | `Highest` | — |
| Field | `Low` | — |
| Field | `Lowest` | — |
| Field | `Normal` | — |

### `CoroutineState` {#type-gframework-core-abstractions-coroutine-coroutinestate}

`public enum CoroutineState`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Cancelled` | — |
| Field | `Completed` | — |
| Field | `Paused` | — |
| Field | `Running` | — |

### `ICoroutineCancellationSource` {#type-gframework-core-abstractions-coroutine-icoroutinecancellationsource}

`public interface ICoroutineCancellationSource`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CancellationToken CancellationToken { get; }` | — |

### `ICoroutineStatistics` {#type-gframework-core-abstractions-coroutine-icoroutinestatistics}

`public interface ICoroutineStatistics`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `double AverageExecutionTimeMs { get; }` | — |
| Property | `double AverageLifetimeMs { get; }` | — |
| Property | `double LastUpdateElapsedMs { get; }` | — |
| Property | `double MaxExecutionTimeMs { get; }` | — |
| Property | `double MaxLifetimeMs { get; }` | — |
| Property | `int ActiveCount { get; }` | — |
| Property | `int PausedCount { get; }` | — |
| Property | `long TotalCancelled { get; }` | — |
| Property | `long TotalCompleted { get; }` | — |
| Property | `long TotalFailed { get; }` | — |
| Property | `long TotalStarted { get; }` | — |
| Method | `int GetCountByPriority(CoroutinePriority priority)` | — |
| Method | `int GetCountByTag(string tag)` | — |
| Method | `string GenerateReport()` | — |
| Method | `void Reset()` | — |

### `ITimeSource` {#type-gframework-core-abstractions-coroutine-itimesource}

`public interface ITimeSource`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `double CurrentTime { get; }` | — |
| Property | `double DeltaTime { get; }` | — |
| Method | `void Update()` | — |

### `IYieldInstruction` {#type-gframework-core-abstractions-coroutine-iyieldinstruction}

`public interface IYieldInstruction`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsDone { get; }` | — |
| Method | `void Update(double deltaTime)` | — |

## `GFramework.Core.Abstractions.Data` {#ns-gframework-core-abstractions-data}

### `ILoadableFrom<T>` {#type-gframework-core-abstractions-data-iloadablefrom-1}

`public interface ILoadableFrom<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void LoadFrom(T source)` | — |

## `GFramework.Core.Abstractions.Diagnostics` {#ns-gframework-core-abstractions-diagnostics}

### `DiagnosticBundleBudgetOptions` {#type-gframework-core-abstractions-diagnostics-diagnosticbundlebudgetoptions}

`public sealed class DiagnosticBundleBudgetOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticBundleBudgetOptions()` | — |
| Property | `int FallbackTailMaxChars { get; set; }` | — |
| Property | `IReadOnlyList<string> DroppablePrefixes { get; set; }` | — |
| Property | `IReadOnlyList<string> TrimmableEntryPaths { get; set; }` | — |
| Property | `long MaxBundleBytes { get; set; }` | — |

### `DiagnosticBundleEntry` {#type-gframework-core-abstractions-diagnostics-diagnosticbundleentry}

`public readonly struct DiagnosticBundleEntry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticBundleEntry(string EntryPath, string Content)` | — |
| Property | `string Content { get; init; }` | — |
| Property | `string EntryPath { get; init; }` | — |

### `DiagnosticEventEntry` {#type-gframework-core-abstractions-diagnostics-diagnosticevententry}

`public sealed class DiagnosticEventEntry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticEventEntry(long Sequence, DateTime TimestampUtc, string Category, string Severity, string Message)` | — |
| Property | `DateTime TimestampUtc { get; init; }` | — |
| Property | `long Sequence { get; init; }` | — |
| Property | `string Category { get; init; }` | — |
| Property | `string Message { get; init; }` | — |
| Property | `string Severity { get; init; }` | — |

### `DiagnosticExportWatermarkSnapshot` {#type-gframework-core-abstractions-diagnostics-diagnosticexportwatermarksnapshot}

`public sealed class DiagnosticExportWatermarkSnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticExportWatermarkSnapshot(int ExportIndex, DateTime? LastExportedUtc, long LastExportedAlertSequence, long LastExportedHitchSequence, long LastExportedEventSequence, long LastEngineLogByteOffset)` | — |
| Property | `DateTime? LastExportedUtc { get; init; }` | — |
| Property | `int ExportIndex { get; init; }` | — |
| Property | `long LastEngineLogByteOffset { get; init; }` | — |
| Property | `long LastExportedAlertSequence { get; init; }` | — |
| Property | `long LastExportedEventSequence { get; init; }` | — |
| Property | `long LastExportedHitchSequence { get; init; }` | — |

### `FrameHistogramSnapshot` {#type-gframework-core-abstractions-diagnostics-framehistogramsnapshot}

`public sealed class FrameHistogramSnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FrameHistogramSnapshot(long TotalFrames, IReadOnlyList<string> BucketLabels, IReadOnlyList<long> BucketCounts, double P50Ms, double P95Ms, double P99Ms, double MaxMs)` | — |
| Property | `double MaxMs { get; init; }` | — |
| Property | `double P50Ms { get; init; }` | — |
| Property | `double P95Ms { get; init; }` | — |
| Property | `double P99Ms { get; init; }` | — |
| Property | `IReadOnlyList<long> BucketCounts { get; init; }` | — |
| Property | `IReadOnlyList<string> BucketLabels { get; init; }` | — |
| Property | `long TotalFrames { get; init; }` | — |

### `IDiagnosticBundleWriter` {#type-gframework-core-abstractions-diagnostics-idiagnosticbundlewriter}

`public interface IDiagnosticBundleWriter`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `long WriteZip(string outputPath, IEnumerable<DiagnosticBundleEntry> entries)` | — |

### `IRuntimePerformanceMonitor` {#type-gframework-core-abstractions-diagnostics-iruntimeperformancemonitor}

`public interface IRuntimePerformanceMonitor`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsDetailedScopeSamplingActive { get; }` | — |
| Property | `bool IsEnabled { get; }` | — |
| Property | `bool IsSuppressed { get; }` | — |
| Property | `RuntimePerformanceOptions Options { get; }` | — |
| Method | `PerformanceScopeToken BeginScope(string scopeName)` | — |
| Method | `RuntimePerformanceSnapshot CaptureSnapshot()` | — |
| Method | `void Configure(Action<RuntimePerformanceOptions> configure)` | — |
| Method | `void EndScope(string scopeName, long startTimestamp)` | — |
| Method | `void RecordFrame(double frameDeltaSeconds)` | — |
| Method | `void RecordScope(string scopeName, long elapsedTimestampTicks)` | — |
| Method | `void Reset()` | — |
| Method | `void Resume(string reason)` | — |
| Method | `void SetGauge(string key, double value)` | — |
| Method | `void Suppress(string reason)` | — |
| Event | `event EventHandler<PerformanceAlertEventArgs>? AlertRaised` | — |

### `ISimulationTimingSink` {#type-gframework-core-abstractions-diagnostics-isimulationtimingsink}

`public interface ISimulationTimingSink`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsActive { get; }` | — |
| Method | `SimulationTimingScope BeginScope(string scopeName)` | — |
| Method | `void RecordDuration(string scopeName, double milliseconds)` | — |
| Method | `void RecordElapsedTicks(string scopeName, long elapsedTimestampTicks)` | — |

### `LatencyCounterSnapshot` {#type-gframework-core-abstractions-diagnostics-latencycountersnapshot}

`public sealed class LatencyCounterSnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LatencyCounterSnapshot(string Name, long Count, double AverageMs, double P95Ms, double MaxMs)` | — |
| Property | `double AverageMs { get; init; }` | — |
| Property | `double MaxMs { get; init; }` | — |
| Property | `double P95Ms { get; init; }` | — |
| Property | `long Count { get; init; }` | — |
| Property | `string Name { get; init; }` | — |

### `NullSimulationTimingSink` {#type-gframework-core-abstractions-diagnostics-nullsimulationtimingsink}

`public sealed class NullSimulationTimingSink`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsActive { get; }` | Inherited documentation. |
| Property | `NullSimulationTimingSink Instance { get; }` | — |
| Method | `SimulationTimingScope BeginScope(string scopeName)` | Inherited documentation. |
| Method | `void RecordDuration(string scopeName, double milliseconds)` | Inherited documentation. |
| Method | `void RecordElapsedTicks(string scopeName, long elapsedTimestampTicks)` | Inherited documentation. |

### `PerformanceAlert` {#type-gframework-core-abstractions-diagnostics-performancealert}

`public readonly struct PerformanceAlert`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PerformanceAlert(DateTime TimestampUtc, PerformanceAlertKind Kind, double FrameMs, double AverageFrameMs, double P95FrameMs, double Fps, string TopScopeName, double TopScopeMs, string Message)` | — |
| Property | `DateTime TimestampUtc { get; init; }` | — |
| Property | `double AverageFrameMs { get; init; }` | — |
| Property | `double Fps { get; init; }` | — |
| Property | `double FrameMs { get; init; }` | — |
| Property | `double P95FrameMs { get; init; }` | — |
| Property | `double TopScopeMs { get; init; }` | — |
| Property | `PerformanceAlertKind Kind { get; init; }` | — |
| Property | `string Message { get; init; }` | — |
| Property | `string TopScopeName { get; init; }` | — |

### `PerformanceAlertEventArgs` {#type-gframework-core-abstractions-diagnostics-performancealerteventargs}

`public sealed class PerformanceAlertEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PerformanceAlertEventArgs(PerformanceAlert alert)` | — |
| Property | `PerformanceAlert Alert { get; }` | — |

### `PerformanceAlertKind` {#type-gframework-core-abstractions-diagnostics-performancealertkind}

`public enum PerformanceAlertKind`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `FrameSpike` | — |
| Field | `GcSpike` | — |
| Field | `ScopeBudgetExceeded` | — |
| Field | `SevereFrameSpike` | — |
| Field | `SustainedDegradation` | — |

### `PerformanceScopeStats` {#type-gframework-core-abstractions-diagnostics-performancescopestats}

`public readonly struct PerformanceScopeStats`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PerformanceScopeStats(string Name, double LastMs, double AverageMs, double MaxMs, long SampleCount)` | — |
| Property | `double AverageMs { get; init; }` | — |
| Property | `double ExclusiveAverageMs { get; init; }` | — |
| Property | `double ExclusiveLastMs { get; init; }` | — |
| Property | `double ExclusiveMaxMs { get; init; }` | — |
| Property | `double LastMs { get; init; }` | — |
| Property | `double MaxMs { get; init; }` | — |
| Property | `long SampleCount { get; init; }` | — |
| Property | `string Name { get; init; }` | — |

### `PerformanceScopeToken` {#type-gframework-core-abstractions-diagnostics-performancescopetoken}

`public readonly struct PerformanceScopeToken`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PerformanceScopeToken(IRuntimePerformanceMonitor? monitor, string? scopeName, long startTimestamp)` | — |
| Method | `void Dispose()` | — |

### `RuntimePerformanceOptions` {#type-gframework-core-abstractions-diagnostics-runtimeperformanceoptions}

`public sealed class RuntimePerformanceOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RuntimePerformanceOptions()` | — |
| Property | `bool AlwaysTrackGcDeltas { get; set; }` | — |
| Property | `bool AutoLogWarnings { get; set; }` | — |
| Property | `bool DetailedScopesEnabled { get; set; }` | — |
| Property | `bool Enabled { get; set; }` | — |
| Property | `bool GcTrackingEnabled { get; set; }` | — |
| Property | `double GcAllocAlertBytesPerFrame { get; set; }` | — |
| Property | `double ScopeBudgetMs { get; set; }` | — |
| Property | `double SevereSpikeFrameMs { get; set; }` | — |
| Property | `double SpikeAlertCooldownSeconds { get; set; }` | — |
| Property | `double SpikeFrameMs { get; set; }` | — |
| Property | `double SustainedAlertCooldownSeconds { get; set; }` | — |
| Property | `double SustainedAvgFrameMs { get; set; }` | — |
| Property | `double SustainedDurationSeconds { get; set; }` | — |
| Property | `int MaxAlertHistory { get; set; }` | — |
| Property | `int RollingWindowFrames { get; set; }` | — |
| Property | `int StartupWarmupFrames { get; set; }` | — |

### `RuntimePerformanceSnapshot` {#type-gframework-core-abstractions-diagnostics-runtimeperformancesnapshot}

`public sealed class RuntimePerformanceSnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RuntimePerformanceSnapshot(DateTime CapturedAtUtc, int SampledFrames, long TotalFrames, double LastFrameMs, double AverageFrameMs, double P95FrameMs, double MaxFrameMs, double EstimatedFps, int GcGen0Delta, int GcGen1Delta, int GcGen2Delta, long AllocatedBytesLastFrame, long TotalAlertCount, IReadOnlyList<PerformanceScopeStats> Scopes, IReadOnlyDictionary<string, double> Gauges, IReadOnlyList<PerformanceAlert> RecentAlerts)` | — |
| Property | `DateTime CapturedAtUtc { get; init; }` | — |
| Property | `double AverageFrameMs { get; init; }` | — |
| Property | `double EstimatedFps { get; init; }` | — |
| Property | `double LastFrameMs { get; init; }` | — |
| Property | `double MaxFrameMs { get; init; }` | — |
| Property | `double P95FrameMs { get; init; }` | — |
| Property | `int GcGen0Delta { get; init; }` | — |
| Property | `int GcGen1Delta { get; init; }` | — |
| Property | `int GcGen2Delta { get; init; }` | — |
| Property | `int SampledFrames { get; init; }` | — |
| Property | `IReadOnlyDictionary<string, double> Gauges { get; init; }` | — |
| Property | `IReadOnlyList<PerformanceAlert> RecentAlerts { get; init; }` | — |
| Property | `IReadOnlyList<PerformanceScopeStats> Scopes { get; init; }` | — |
| Property | `long AllocatedBytesLastFrame { get; init; }` | — |
| Property | `long TotalAlertCount { get; init; }` | — |
| Property | `long TotalFrames { get; init; }` | — |

### `SimulationTimingScope` {#type-gframework-core-abstractions-diagnostics-simulationtimingscope}

`public readonly struct SimulationTimingScope`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SimulationTimingScope(ISimulationTimingSink? sink, string? scopeName, long startTimestamp)` | — |
| Property | `SimulationTimingScope Empty { get; }` | — |
| Method | `void Dispose()` | Inherited documentation. |

## `GFramework.Core.Abstractions.Enums` {#ns-gframework-core-abstractions-enums}

### `ArchitecturePhase` {#type-gframework-core-abstractions-enums-architecturephase}

`public enum ArchitecturePhase`

Observable architecture operation state; component order is independent of business naming.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Configuring` | Only service descriptions may be added. |
| Field | `Created` | No initialization has been attempted. |
| Field | `Faulted` | Startup or shutdown failed; this architecture cannot restart. |
| Field | `Initializing` | The unique provider exists and explicit participants are starting. |
| Field | `Ready` | Components and host are ready to accept work. |
| Field | `Stopped` | All cleanup attempts have completed successfully. |
| Field | `Stopping` | New external resolutions are rejected and cleanup is in progress. |

## `GFramework.Core.Abstractions.Events` {#ns-gframework-core-abstractions-events}

### `EventContext<T>` {#type-gframework-core-abstractions-events-eventcontext-1}

`public class EventContext<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `EventContext(T data)` | — |
| Property | `bool IsHandled { get; }` | — |
| Property | `T Data { get; }` | — |
| Method | `void MarkAsHandled()` | — |

### `EventPropagation` {#type-gframework-core-abstractions-events-eventpropagation}

`public enum EventPropagation`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `All` | — |
| Field | `Highest` | — |
| Field | `UntilHandled` | — |

### `IEvent` {#type-gframework-core-abstractions-events-ievent}

`public interface IEvent`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IDisposable Register(Action onEvent)` | — |

### `IEventBus` {#type-gframework-core-abstractions-events-ieventbus}

`public interface IEventBus`

Instance-local synchronous notifications delivered on the publishing thread.

> Each publication snapshots registrations. Callback exceptions stop delivery and propagate.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IDisposable Subscribe<T>(Action<T> handler, int priority)` | Subscribe until the token is disposed; higher priorities run first, ties retain insertion order. Returns: An independently owned idempotent token. |
| Method | `IDisposable SubscribeWithContext<T>(Action<EventContext<T>> handler, int priority)` | Subscribe with access to this publication's handled flag. Returns: An independently owned idempotent token. |
| Method | `void Publish<T>(T value, EventPropagation propagation)` | Publish to ordinary and priority subscribers in one channel. |

### `IEventFilter<T>` {#type-gframework-core-abstractions-events-ieventfilter-1}

`public interface IEventFilter<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool ShouldFilter(T eventData)` | — |

### `IEventStatistics` {#type-gframework-core-abstractions-events-ieventstatistics}

`public interface IEventStatistics`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `int ActiveEventTypes { get; }` | — |
| Property | `int ActiveListeners { get; }` | — |
| Property | `long TotalFailed { get; }` | — |
| Property | `long TotalHandled { get; }` | — |
| Property | `long TotalPublished { get; }` | — |
| Method | `int GetListenerCount(string eventType)` | — |
| Method | `long GetPublishCount(string eventType)` | — |
| Method | `string GenerateReport()` | — |
| Method | `void Reset()` | — |

## `GFramework.Core.Abstractions.Lifecycle` {#ns-gframework-core-abstractions-lifecycle}

### `IAsyncDestroyable` {#type-gframework-core-abstractions-lifecycle-iasyncdestroyable}

`public interface IAsyncDestroyable`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ValueTask DestroyAsync()` | — |

### `IAsyncInitializable` {#type-gframework-core-abstractions-lifecycle-iasyncinitializable}

`public interface IAsyncInitializable`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task InitializeAsync(CancellationToken cancellationToken)` | — |

### `IAsyncLifecycle` {#type-gframework-core-abstractions-lifecycle-iasynclifecycle}

`public interface IAsyncLifecycle`

### `IDestroyable` {#type-gframework-core-abstractions-lifecycle-idestroyable}

`public interface IDestroyable`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void Destroy()` | — |

### `IInitializable` {#type-gframework-core-abstractions-lifecycle-iinitializable}

`public interface IInitializable`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void Initialize()` | — |

### `ILifecycle` {#type-gframework-core-abstractions-lifecycle-ilifecycle}

`public interface ILifecycle`

## `GFramework.Core.Abstractions.Localization` {#ns-gframework-core-abstractions-localization}

### `ILocalizationFormatter` {#type-gframework-core-abstractions-localization-ilocalizationformatter}

`public interface ILocalizationFormatter`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `string Name { get; }` | — |
| Method | `bool TryFormat(string format, object value, IFormatProvider? provider, out string result)` | — |

### `ILocalizationService` {#type-gframework-core-abstractions-localization-ilocalizationservice}

`public interface ILocalizationService`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CultureInfo CurrentCulture { get; }` | — |
| Property | `IReadOnlyList<string> AvailableLocales { get; }` | — |
| Property | `string CurrentLocale { get; }` | — |
| Method | `bool SetLocale(string? locale)` | — |
| Method | `bool TryGet(string key, out string text)` | — |
| Method | `ILocalizationFormatter? GetFormatter(string name)` | — |
| Method | `string Get(LocalizedMessage? message)` | — |
| Method | `string Get(string? key, params object?[] arguments)` | — |
| Method | `string GetPlural(string singularKey, string pluralKey, long count, params object?[] arguments)` | — |
| Method | `string NormalizeLocale(string? locale)` | — |
| Method | `void RegisterFormatter(string name, ILocalizationFormatter formatter)` | — |
| Event | `event EventHandler<LocaleChangedEventArgs>? LocaleChanged` | — |

### `ILocalizationString` {#type-gframework-core-abstractions-localization-ilocalizationstring}

`public interface ILocalizationString`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `string Key { get; }` | — |
| Property | `string Table { get; }` | — |
| Method | `bool Exists()` | — |
| Method | `ILocalizationString WithVariable(string name, object value)` | — |
| Method | `ILocalizationString WithVariables(params ValueTuple<string, object>[] variables)` | — |
| Method | `string Format()` | — |
| Method | `string GetRaw()` | — |

### `ILocalizationTable` {#type-gframework-core-abstractions-localization-ilocalizationtable}

`public interface ILocalizationTable`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ILocalizationTable? Fallback { get; }` | — |
| Property | `string Language { get; }` | — |
| Property | `string Name { get; }` | — |
| Method | `bool ContainsKey(string key)` | — |
| Method | `IEnumerable<string> GetKeys()` | — |
| Method | `string GetRawText(string key)` | — |
| Method | `void Merge(IReadOnlyDictionary<string, string> overrides)` | — |

### `ILocalizationTableSource` {#type-gframework-core-abstractions-localization-ilocalizationtablesource}

`public interface ILocalizationTableSource`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LoadLocaleTables(string locale)` | — |
| Method | `IReadOnlyList<string> GetAvailableLocales()` | — |

### `IPluralRuleResolver` {#type-gframework-core-abstractions-localization-ipluralruleresolver}

`public interface IPluralRuleResolver`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `LocalizationPluralCategory Resolve(CultureInfo culture, decimal count)` | — |
| Method | `LocalizationPluralCategory Resolve(CultureInfo culture, long count)` | — |

### `ITableLocalizationService` {#type-gframework-core-abstractions-localization-itablelocalizationservice}

`public interface ITableLocalizationService`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool TryGetText(string table, string key, out string text)` | — |
| Method | `ILocalizationString GetString(string table, string key)` | — |
| Method | `ILocalizationTable GetTable(string tableName)` | — |
| Method | `string GetText(string table, string key)` | — |

### `LocaleChangedEventArgs` {#type-gframework-core-abstractions-localization-localechangedeventargs}

`public sealed class LocaleChangedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocaleChangedEventArgs(string previousLocale, string currentLocale, CultureInfo currentCulture)` | — |
| Property | `CultureInfo CurrentCulture { get; }` | — |
| Property | `string CurrentLocale { get; }` | — |
| Property | `string PreviousLocale { get; }` | — |

### `LocalizationConfig` {#type-gframework-core-abstractions-localization-localizationconfig}

`public class LocalizationConfig`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationConfig()` | — |
| Property | `bool EnableHotReload { get; set; }` | — |
| Property | `bool ValidateOnLoad { get; set; }` | — |
| Property | `string DefaultLanguage { get; set; }` | — |
| Property | `string FallbackLanguage { get; set; }` | — |
| Property | `string LocalizationPath { get; set; }` | — |
| Property | `string OverridePath { get; set; }` | — |

### `LocalizationException` {#type-gframework-core-abstractions-localization-localizationexception}

`public class LocalizationException`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationException()` | — |
| Constructor | `LocalizationException(string message)` | — |
| Constructor | `LocalizationException(string message, Exception innerException)` | — |

### `LocalizationKeyNotFoundException` {#type-gframework-core-abstractions-localization-localizationkeynotfoundexception}

`public class LocalizationKeyNotFoundException`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationKeyNotFoundException(string tableName, string key)` | — |
| Property | `string Key { get; }` | — |
| Property | `string TableName { get; }` | — |

### `LocalizationPluralCategory` {#type-gframework-core-abstractions-localization-localizationpluralcategory}

`public enum LocalizationPluralCategory`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Few` | — |
| Field | `Many` | — |
| Field | `One` | — |
| Field | `Other` | — |
| Field | `Two` | — |
| Field | `Zero` | — |

### `LocalizationTableNotFoundException` {#type-gframework-core-abstractions-localization-localizationtablenotfoundexception}

`public class LocalizationTableNotFoundException`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationTableNotFoundException(string tableName)` | — |
| Property | `string TableName { get; }` | — |

### `LocalizedMessage` {#type-gframework-core-abstractions-localization-localizedmessage}

`public sealed class LocalizedMessage`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizedMessage(string key, IReadOnlyList<LocalizedMessageArg>? arguments)` | — |
| Property | `bool IsEmpty { get; }` | — |
| Property | `IReadOnlyList<LocalizedMessageArg> Arguments { get; }` | — |
| Property | `LocalizedMessage Empty { get; }` | — |
| Property | `string Key { get; }` | — |
| Method | `bool Equals(LocalizedMessage? other)` | Inherited documentation. |
| Method | `implicit operator LocalizedMessage(string? key)` | — |
| Method | `int GetHashCode()` | Inherited documentation. |
| Method | `LocalizedMessage From(LocalizedMessage? message)` | — |
| Method | `LocalizedMessage From(string? key)` | — |
| Method | `LocalizedMessage Join(string separatorKey, IEnumerable<LocalizedMessage> parts)` | — |
| Method | `LocalizedMessage Of(string key, params LocalizedMessageArg[]? arguments)` | — |

### `LocalizedMessageArg` {#type-gframework-core-abstractions-localization-localizedmessagearg}

`public readonly struct LocalizedMessageArg`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizedMessageArg(string? Text, long? Integer, double? Number, bool? Boolean, LocalizedMessage? Message)` | — |
| Property | `bool? Boolean { get; init; }` | — |
| Property | `double? Number { get; init; }` | — |
| Property | `LocalizedMessage? Message { get; init; }` | — |
| Property | `long? Integer { get; init; }` | — |
| Property | `string? Text { get; init; }` | — |
| Method | `implicit operator LocalizedMessageArg(bool value)` | — |
| Method | `implicit operator LocalizedMessageArg(double value)` | — |
| Method | `implicit operator LocalizedMessageArg(LocalizedMessage? value)` | — |
| Method | `implicit operator LocalizedMessageArg(long value)` | — |
| Method | `implicit operator LocalizedMessageArg(string? value)` | — |
| Method | `LocalizedMessageArg FromBoolean(bool value)` | — |
| Method | `LocalizedMessageArg FromInteger(long value)` | — |
| Method | `LocalizedMessageArg FromMessage(LocalizedMessage? value)` | — |
| Method | `LocalizedMessageArg FromNumber(double value)` | — |
| Method | `LocalizedMessageArg FromText(string? value)` | — |
| Method | `object? ToFormatValue(Func<LocalizedMessage, string> translate)` | — |

## `GFramework.Core.Abstractions.Logging` {#ns-gframework-core-abstractions-logging}

### `AsyncLogFlushCompletedEventArgs` {#type-gframework-core-abstractions-logging-asynclogflushcompletedeventargs}

`public sealed class AsyncLogFlushCompletedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AsyncLogFlushCompletedEventArgs(bool success)` | — |
| Property | `bool Success { get; }` | — |

### `ILogAppender` {#type-gframework-core-abstractions-logging-ilogappender}

`public interface ILogAppender`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void Append(LogEntry entry)` | — |
| Method | `void Flush()` | — |

### `ILogFilter` {#type-gframework-core-abstractions-logging-ilogfilter}

`public interface ILogFilter`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool ShouldLog(LogEntry entry)` | — |

### `ILogFormatter` {#type-gframework-core-abstractions-logging-ilogformatter}

`public interface ILogFormatter`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string Format(LogEntry entry)` | — |

### `LogEntry` {#type-gframework-core-abstractions-logging-logentry}

`public sealed class LogEntry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LogEntry(DateTime Timestamp, LogLevel Level, string LoggerName, string Message, Exception? Exception, IReadOnlyDictionary<string, object?>? Properties)` | — |
| Property | `DateTime Timestamp { get; init; }` | — |
| Property | `Exception? Exception { get; init; }` | — |
| Property | `IReadOnlyDictionary<string, object?>? Properties { get; init; }` | — |
| Property | `LogLevel Level { get; init; }` | — |
| Property | `string LoggerName { get; init; }` | — |
| Property | `string Message { get; init; }` | — |
| Method | `IReadOnlyDictionary<string, object?> GetAllProperties()` | — |

## `GFramework.Core.Abstractions.Pause` {#ns-gframework-core-abstractions-pause}

### `IPauseHandler` {#type-gframework-core-abstractions-pause-ipausehandler}

`public interface IPauseHandler`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `int Priority { get; }` | — |
| Method | `void OnPauseStateChanged(PauseGroup group, bool isPaused)` | — |

### `IPauseStackManager` {#type-gframework-core-abstractions-pause-ipausestackmanager}

`public interface IPauseStackManager`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool Acquire(string key, PauseGroup group)` | — |
| Method | `bool HasReason(string reason, PauseGroup group)` | — |
| Method | `bool HasReasonInAnyGroup(string reason)` | — |
| Method | `bool IsPaused(PauseGroup group)` | — |
| Method | `bool Pop(PauseToken token)` | — |
| Method | `bool PopShared(string reason, PauseGroup group)` | — |
| Method | `bool Release(string key)` | — |
| Method | `IDisposable AcquireSharedScope(string reason, PauseGroup group)` | — |
| Method | `IDisposable PauseScope(string reason, PauseGroup group)` | — |
| Method | `int GetPauseDepth(PauseGroup group)` | — |
| Method | `int GetSharedReasonCount(string reason, PauseGroup group)` | — |
| Method | `int PushShared(string reason, PauseGroup group)` | — |
| Method | `IReadOnlyList<string> GetPauseReasons(PauseGroup group)` | — |
| Method | `PauseToken Push(string reason, PauseGroup group)` | — |
| Method | `void ClearAll()` | — |
| Method | `void ClearGroup(PauseGroup group)` | — |
| Method | `void RegisterHandler(IPauseHandler handler)` | — |
| Method | `void UnregisterHandler(IPauseHandler handler)` | — |
| Event | `event EventHandler<PauseStateChangedEventArgs>? OnPauseStateChanged` | — |

### `PauseGroup` {#type-gframework-core-abstractions-pause-pausegroup}

`public enum PauseGroup`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Animation` | — |
| Field | `Audio` | — |
| Field | `Custom1` | — |
| Field | `Custom2` | — |
| Field | `Custom3` | — |
| Field | `Gameplay` | — |
| Field | `Global` | — |

### `PauseStateChangedEventArgs` {#type-gframework-core-abstractions-pause-pausestatechangedeventargs}

`public sealed class PauseStateChangedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PauseStateChangedEventArgs(PauseGroup group, bool isPaused)` | — |
| Property | `bool IsPaused { get; }` | — |
| Property | `PauseGroup Group { get; }` | — |

### `PauseToken` {#type-gframework-core-abstractions-pause-pausetoken}

`public readonly struct PauseToken`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PauseToken(Guid id)` | — |
| Property | `bool IsValid { get; }` | — |
| Property | `Guid Id { get; }` | — |
| Property | `PauseToken Invalid { get; }` | — |
| Method | `bool Equals(object? obj)` | — |
| Method | `bool Equals(PauseToken other)` | — |
| Method | `bool operator !=(PauseToken left, PauseToken right)` | — |
| Method | `bool operator ==(PauseToken left, PauseToken right)` | — |
| Method | `int GetHashCode()` | — |
| Method | `string ToString()` | — |

## `GFramework.Core.Abstractions.Pool` {#ns-gframework-core-abstractions-pool}

### `IObjectPoolSystem<TKey, TObject>` {#type-gframework-core-abstractions-pool-iobjectpoolsystem-2}

`public interface IObjectPoolSystem<TKey, TObject>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `int GetActiveCount(TKey key)` | — |
| Method | `int GetPoolSize(TKey key)` | — |
| Method | `PoolStatistics GetStatistics(TKey key)` | — |
| Method | `TObject Acquire(TKey key)` | — |
| Method | `void Clear()` | — |
| Method | `void Prewarm(TKey key, int count)` | — |
| Method | `void Release(TKey key, TObject obj)` | — |
| Method | `void SetMaxCapacity(TKey key, int maxCapacity)` | — |

### `IPoolableObject` {#type-gframework-core-abstractions-pool-ipoolableobject}

`public interface IPoolableObject`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void OnAcquire()` | — |
| Method | `void OnPoolDestroy()` | — |
| Method | `void OnRelease()` | — |

### `PoolStatistics` {#type-gframework-core-abstractions-pool-poolstatistics}

`public class PoolStatistics`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PoolStatistics()` | — |
| Property | `int ActiveCount { get; init; }` | — |
| Property | `int AvailableCount { get; init; }` | — |
| Property | `int MaxCapacity { get; init; }` | — |
| Property | `int TotalAcquired { get; init; }` | — |
| Property | `int TotalCreated { get; init; }` | — |
| Property | `int TotalDestroyed { get; init; }` | — |
| Property | `int TotalReleased { get; init; }` | — |

## `GFramework.Core.Abstractions.Properties` {#ns-gframework-core-abstractions-properties}

### `LoggerProperties` {#type-gframework-core-abstractions-properties-loggerproperties}

`public sealed class LoggerProperties`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LoggerProperties()` | — |
| Property | `ILoggerFactory? LoggerFactory { get; set; }` | — |

## `GFramework.Core.Abstractions.Property` {#ns-gframework-core-abstractions-property}

### `IBindableProperty<T>` {#type-gframework-core-abstractions-property-ibindableproperty-1}

`public interface IBindableProperty<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `T Value { get; set; }` | — |
| Method | `void SetValueWithoutEvent(T newValue)` | — |

### `IReadonlyBindableProperty<T>` {#type-gframework-core-abstractions-property-ireadonlybindableproperty-1}

`public interface IReadonlyBindableProperty<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `T Value { get; }` | — |
| Method | `IDisposable Register(Action<T> onValueChanged)` | — |
| Method | `IDisposable RegisterWithInitValue(Action<T> action)` | — |
| Method | `void UnRegister(Action<T> onValueChanged)` | — |

## `GFramework.Core.Abstractions.Registries` {#ns-gframework-core-abstractions-registries}

### `IRegistry<T, Tr>` {#type-gframework-core-abstractions-registries-iregistry-2}

`public interface IRegistry<T, Tr>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `IEnumerable<T> Keys { get; }` | — |
| Property | `int Count { get; }` | — |
| Method | `bool Contains(T key)` | — |
| Method | `bool Unregister(T key)` | — |
| Method | `IReadOnlyCollection<Tr> Values()` | — |
| Method | `IReadOnlyDictionary<T, Tr> GetAll()` | — |
| Method | `IRegistry<T, Tr> Registry(IKeyValue<T, Tr> mapping)` | — |
| Method | `IRegistry<T, Tr> Registry(T key, Tr value)` | — |
| Method | `Tr Get(T key)` | — |

### `KeyValueRegistryBase<TKey, TValue>` {#type-gframework-core-abstractions-registries-keyvalueregistrybase-2}

`public abstract class KeyValueRegistryBase<TKey, TValue>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `KeyValueRegistryBase(IEqualityComparer<TKey>? comparer)` | — |
| Property | `IEnumerable<TKey> Keys { get; }` | — |
| Property | `int Count { get; }` | — |
| Method | `bool Contains(TKey key)` | — |
| Method | `bool Unregister(TKey key)` | — |
| Method | `IReadOnlyCollection<TValue> Values()` | — |
| Method | `IReadOnlyDictionary<TKey, TValue> GetAll()` | — |
| Method | `IRegistry<TKey, TValue> Registry(IKeyValue<TKey, TValue> mapping)` | — |
| Method | `IRegistry<TKey, TValue> Registry(TKey key, TValue value)` | — |
| Method | `TValue Get(TKey key)` | — |
| Field | `readonly IDictionary<TKey, TValue> Map` | — |

## `GFramework.Core.Abstractions.Resource` {#ns-gframework-core-abstractions-resource}

### `IResourceHandle<T>` {#type-gframework-core-abstractions-resource-iresourcehandle-1}

`public interface IResourceHandle<T>`

One independently disposable lease on a resource. Keep it alive for the entire use of the resource.

> Disposal releases exactly one manager reference; the loader releases the underlying resource. Consumers must coordinate concurrent use and disposal of the same lease. Retain creates a separately owned lease.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsValid { get; }` | Gets whether this lease has not been disposed. |
| Property | `string Path { get; }` | Gets the loader-specific path. |
| Property | `T Resource { get; }` | Gets the leased resource; access after this lease is disposed throws. |
| Method | `IResourceHandle<T> Retain()` | Creates an independent lease on the same resource. Returns: A new lease whose disposal does not invalidate this lease. |

### `IResourceLoader<T>` {#type-gframework-core-abstractions-resource-iresourceloader-1}

`public interface IResourceLoader<T>`

Loads resources and owns their matching release, including native or disposable state.

> The manager does not dispose registered loaders. The owner must keep each loader and its release capability alive until the last lease has been returned, even after manager shutdown completes. Callbacks obey their host's thread requirements. A loader sharing instances across different identities must retain/release its ownership for each successful load.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool CanLoad(string path)` | Reports whether the loader accepts a path. Returns: Whether loading is supported. |
| Method | `T Load(string path)` | Loads one resource ownership and propagates failures. Returns: A nonnull resource. |
| Method | `Task<T> LoadAsync(string path, CancellationToken cancellationToken)` | Loads one resource ownership asynchronously. Returns: A nonnull resource. |
| Method | `void Unload(T resource)` | Releases ownership returned by a successful load, exactly once per cache entry. |

### `IResourceManager` {#type-gframework-core-abstractions-resource-iresourcemanager}

`public interface IResourceManager`

Coordinates typed resource loading, caching and leases independently of Architecture.

> Cache identity is the requested type and ordinal path. Requests share one in-flight load for each identity. Closing rejects new work, waits for in-flight loads and releases, and releases unleased resources. Existing leases remain usable until disposed. Externally registered loaders and policies remain owned by the caller; their release capabilities must outlive every issued lease. Return leases before disposing a DI provider that owns loaders. Callbacks are not automatically dispatched to an engine thread; loaders must arrange their required thread affinity.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `int LoadedResourceCount { get; }` | Gets the number of loaded entries, including those held by active leases. |
| Method | `bool IsLoaded<T>(string path)` | Checks whether a typed cache entry has completed loading. Returns: Whether the entry is loaded. |
| Method | `bool Unload<T>(string path)` | Unloads an identity only when no lease or pending acquisition holds it. Returns: Whether a loaded entry was removed. |
| Method | `IResourceHandle<T> Acquire<T>(string path)` | Loads or retrieves a resource and atomically acquires one lease. Returns: An independently disposable lease. |
| Method | `Task PreloadAsync<T>(string path, CancellationToken cancellationToken)` | Pins a loaded entry until explicit unloading or manager closure without issuing a lease. Returns: The preload operation. |
| Method | `Task<IResourceHandle<T>> AcquireAsync<T>(string path, CancellationToken cancellationToken)` | Shares a load and acquires a lease; cancellation affects only this caller's wait. Returns: An independently disposable lease. |
| Method | `void RegisterLoader<T>(IResourceLoader<T> loader)` | Registers the loader used for future loads of a type. |
| Method | `void SetReleaseStrategy(IResourceReleaseStrategy strategy)` | Sets the policy for releasing the last lease; explicit preloads remain pinned. |
| Method | `void UnloadAll()` | Unloads all entries without leases or pending acquisitions, attempting every eligible release. |
| Method | `void UnregisterLoader<T>()` | Removes a loader for future requests; existing entries keep their original release operation. |

### `IResourceReleaseStrategy` {#type-gframework-core-abstractions-resource-iresourcereleasestrategy}

`public interface IResourceReleaseStrategy`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool ShouldRelease(string path, int refCount)` | — |

## `GFramework.Core.Abstractions.Serializer` {#ns-gframework-core-abstractions-serializer}

### `IRuntimeTypeSerializer` {#type-gframework-core-abstractions-serializer-iruntimetypeserializer}

`public interface IRuntimeTypeSerializer`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `object Deserialize(string data, Type type)` | — |
| Method | `string Serialize(object obj, Type type)` | — |

### `ISerializer` {#type-gframework-core-abstractions-serializer-iserializer}

`public interface ISerializer`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string Serialize<T>(T value)` | — |
| Method | `T Deserialize<T>(string data)` | — |

## `GFramework.Core.Abstractions.State` {#ns-gframework-core-abstractions-state}

### `IAsyncPayloadState<TPayload>` {#type-gframework-core-abstractions-state-iasyncpayloadstate-1}

`public interface IAsyncPayloadState<TPayload>`

Defines an asynchronous state that accepts a strongly typed payload when entered.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task OnEnterAsync(IState? from, TPayload payload, CancellationToken cancellationToken)` | Asynchronously called when the state becomes active with a strongly typed transition payload. Returns: A task representing entry completion. |

### `IAsyncState` {#type-gframework-core-abstractions-state-iasyncstate}

`public interface IAsyncState`

Asynchronous state callbacks selected in preference to synchronous callbacks.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task OnEnterAsync(IState? from, CancellationToken cancellationToken)` | Enter from the previous state; honor cancellation while acquiring resources. Returns: Entry completion. |
| Method | `Task OnExitAsync(IState? to, CancellationToken cancellationToken)` | Exit to the next state; null indicates terminal cleanup. Returns: Exit completion. |
| Method | `Task<bool> CanTransitionToAsync(IState target, CancellationToken cancellationToken)` | Check whether leaving for the target is allowed. Returns: Whether the transition is allowed. |

### `IHierarchicalState` {#type-gframework-core-abstractions-state-ihierarchicalstate}

`public interface IHierarchicalState`

Marks a state that belongs to a parent state inside a hierarchical state machine.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Type? ParentStateType { get; }` | Gets the registered concrete parent state type, or `null` if this state is a root state. |

### `IPayloadState<TPayload>` {#type-gframework-core-abstractions-state-ipayloadstate-1}

`public interface IPayloadState<TPayload>`

Defines a synchronous state that accepts a strongly typed payload when entered.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void OnEnter(IState? from, TPayload payload)` | Called when the state becomes active with a strongly typed transition payload. |

### `IState` {#type-gframework-core-abstractions-state-istate}

`public interface IState`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool CanTransitionTo(IState target)` | — |
| Method | `void OnEnter(IState? from)` | — |
| Method | `void OnExit(IState? to)` | — |

### `IStateMachine` {#type-gframework-core-abstractions-state-istatemachine}

`public interface IStateMachine`

Serializes state transitions and terminal cleanup. Registration freezes at the first transition.

> Registered states are borrowed: the machine invokes business cleanup but never disposes their resources. Callbacks retain the caller synchronization context; hosts must dispatch operations onto their owning thread.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Exception? Fault { get; }` | The first callback failure; a faulted machine only permits cleanup. |
| Property | `int QueuedTransitionCount { get; }` | Gets the number of transition requests currently waiting in the FIFO transition queue. |
| Property | `IReadOnlyList<IState> ActiveStateHierarchy { get; }` | Gets a root-to-leaf snapshot of the currently active state hierarchy, or an empty list when no state is active. |
| Property | `IState? Current { get; }` | The active leaf state, or `null` before entry and after stopping. |
| Method | `bool IsInState(Type stateType)` | Check whether the specified concrete state type is active as the current state or any active ancestor. Returns: `true` when the state is present in `IStateMachine.ActiveStateHierarchy`; otherwise, `false`. |
| Method | `bool IsInState<TState>()` | Check whether the specified concrete state type is active as the current state or any active ancestor. Returns: `true` when the state is present in `IStateMachine.ActiveStateHierarchy`; otherwise, `false`. |
| Method | `bool IsRegistered<T>()` | Check whether a state type is registered. Returns: `true` if registered; otherwise, `false`. |
| Method | `bool Unregister<T>()` | Remove a state during configuration. Returns: `true` if a registration was removed; otherwise, `false`. |
| Method | `IEnumerable<Type> GetRegisteredStateTypes()` | Snapshot registered types. Returns: An immutable membership snapshot. |
| Method | `IReadOnlyList<IState> GetStateHistory()` | Snapshot history, most recent first. Returns: Borrowed state references. |
| Method | `IState? GetPreviousState()` | Read the latest successful previous state. Returns: Previous state or `null`. |
| Method | `IStateMachine Register(IState state)` | Register a unique concrete state type before the first transition. Returns: This machine. |
| Method | `T? GetState<T>()` | Read a borrowed state registration. Returns: The state or `null`. |
| Method | `Task<bool> CanChangeToAsync<T>(bool allowSelfTransition, CancellationToken cancellationToken)` | Check a transition without entering or exiting states, optionally allowing a self-transition. Returns: `true` when the current state permits the registered target; otherwise, `false`. |
| Method | `Task<bool> CanChangeToAsync<T>(CancellationToken cancellationToken)` | Check a transition without entering or exiting states. Returns: `true` when the current state permits the registered target; otherwise, `false`. |
| Method | `Task<bool> ChangeToAsync<T>(bool allowSelfTransition, CancellationToken cancellationToken)` | Enter a registered target after its outgoing guard accepts, optionally allowing a self-transition. Returns: `false` for a rejected or disallowed same-state transition; otherwise, `true`. |
| Method | `Task<bool> ChangeToAsync<T>(CancellationToken cancellationToken)` | Enter a registered target after its outgoing guard accepts. Returns: `false` for a rejected or same-state transition; otherwise, `true`. |
| Method | `Task<bool> ChangeToAsync<TState, TPayload>(TPayload payload, bool allowSelfTransition, CancellationToken cancellationToken)` | Enter a registered target state with a strongly typed payload. Returns: `false` for a rejected or disallowed same-state transition; otherwise, `true`. |
| Method | `Task<bool> GoBackAsync(CancellationToken cancellationToken)` | Return to the latest previous state using the same guards and notifications. Returns: `true` if a transition succeeded; otherwise, `false`. |
| Method | `Task<int> ProcessQueuedTransitionsAsync(CancellationToken cancellationToken)` | Drains any pending transitions from the FIFO transition queue sequentially. Returns: The number of queued transitions that succeeded. |
| Method | `ValueTask StopAsync(CancellationToken cancellationToken)` | Stop once, waiting for the active transition and attempting every started state's cleanup. Returns: The shared terminal cleanup result. |
| Method | `void ClearHistory()` | Clear history without changing registrations or the active state. |
| Method | `void QueueTransition(Type targetStateType, bool allowSelfTransition)` | Safely enqueues a transition request by runtime state type into the FIFO transition queue. May be called re-entrantly from inside state callbacks; queued requests drain automatically after the active transition finishes, or on demand via `IStateMachine.ProcessQueuedTransitionsAsync(CancellationToken)` when idle. |
| Method | `void QueueTransition<TState, TPayload>(TPayload payload, bool allowSelfTransition)` | Safely enqueues a payload transition request into the FIFO transition queue. May be called re-entrantly from inside state callbacks; queued requests drain automatically after the active transition finishes, or on demand via `IStateMachine.ProcessQueuedTransitionsAsync(CancellationToken)` when idle. |
| Method | `void QueueTransition<TState>(bool allowSelfTransition)` | Safely enqueues a transition request into the FIFO transition queue. May be called re-entrantly from inside state callbacks; queued requests drain automatically after the active transition finishes, or on demand via `IStateMachine.ProcessQueuedTransitionsAsync(CancellationToken)` when idle. |

## `GFramework.Core.Abstractions.StateManagement` {#ns-gframework-core-abstractions-statemanagement}

### `IReadonlyStore<TState>` {#type-gframework-core-abstractions-statemanagement-ireadonlystore-1}

`public interface IReadonlyStore<TState>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `TState State { get; }` | — |
| Method | `IDisposable Subscribe(Action<TState> listener)` | — |
| Method | `IDisposable SubscribeWithInitValue(Action<TState> listener)` | — |
| Method | `void UnSubscribe(Action<TState> listener)` | — |

### `IReducer<TState, TAction>` {#type-gframework-core-abstractions-statemanagement-ireducer-2}

`public interface IReducer<TState, TAction>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `TState Reduce(TState currentState, TAction action)` | — |

### `IStateSelector<TState, TSelected>` {#type-gframework-core-abstractions-statemanagement-istateselector-2}

`public interface IStateSelector<TState, TSelected>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `TSelected Select(TState state)` | — |

### `IStore<TState>` {#type-gframework-core-abstractions-statemanagement-istore-1}

`public interface IStore<TState>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool CanRedo { get; }` | — |
| Property | `bool CanUndo { get; }` | — |
| Method | `void ClearHistory()` | — |
| Method | `void Dispatch<TAction>(TAction action)` | — |
| Method | `void Redo()` | — |
| Method | `void RunInBatch(Action batchAction)` | — |
| Method | `void TimeTravelTo(int historyIndex)` | — |
| Method | `void Undo()` | — |

### `IStoreBuilder<TState>` {#type-gframework-core-abstractions-statemanagement-istorebuilder-1}

`public interface IStoreBuilder<TState>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IStore<TState> Build(TState initialState)` | — |
| Method | `IStoreBuilder<TState> AddReducer<TAction>(Func<TState, TAction, TState> reducer)` | — |
| Method | `IStoreBuilder<TState> AddReducer<TAction>(IReducer<TState, TAction> reducer)` | — |
| Method | `IStoreBuilder<TState> UseMiddleware(IStoreMiddleware<TState> middleware)` | — |
| Method | `IStoreBuilder<TState> WithActionMatching(StoreActionMatchingMode actionMatchingMode)` | — |
| Method | `IStoreBuilder<TState> WithComparer(IEqualityComparer<TState> comparer)` | — |
| Method | `IStoreBuilder<TState> WithHistoryCapacity(int historyCapacity)` | — |

### `IStoreDiagnostics<TState>` {#type-gframework-core-abstractions-statemanagement-istorediagnostics-1}

`public interface IStoreDiagnostics<TState>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsBatching { get; }` | — |
| Property | `DateTimeOffset? LastStateChangedAt { get; }` | — |
| Property | `int HistoryCapacity { get; }` | — |
| Property | `int HistoryCount { get; }` | — |
| Property | `int HistoryIndex { get; }` | — |
| Property | `int SubscriberCount { get; }` | — |
| Property | `StoreActionMatchingMode ActionMatchingMode { get; }` | — |
| Property | `StoreDispatchRecord<TState>? LastDispatchRecord { get; }` | — |
| Property | `Type? LastActionType { get; }` | — |
| Method | `IReadOnlyList<StoreHistoryEntry<TState>> GetHistoryEntriesSnapshot()` | — |

### `IStoreMiddleware<TState>` {#type-gframework-core-abstractions-statemanagement-istoremiddleware-1}

`public interface IStoreMiddleware<TState>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void Invoke(StoreDispatchContext<TState> context, Action next)` | — |

### `StoreActionMatchingMode` {#type-gframework-core-abstractions-statemanagement-storeactionmatchingmode}

`public enum StoreActionMatchingMode`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `ExactTypeOnly` | — |
| Field | `IncludeAssignableTypes` | — |

### `StoreDispatchContext<TState>` {#type-gframework-core-abstractions-statemanagement-storedispatchcontext-1}

`public sealed class StoreDispatchContext<TState>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StoreDispatchContext(object action, TState previousState)` | — |
| Property | `bool HasStateChanged { get; set; }` | — |
| Property | `DateTimeOffset DispatchedAt { get; }` | — |
| Property | `object Action { get; }` | — |
| Property | `TState NextState { get; set; }` | — |
| Property | `TState PreviousState { get; }` | — |
| Property | `Type ActionType { get; }` | — |

### `StoreDispatchRecord<TState>` {#type-gframework-core-abstractions-statemanagement-storedispatchrecord-1}

`public sealed class StoreDispatchRecord<TState>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StoreDispatchRecord(object action, TState previousState, TState nextState, bool hasStateChanged, DateTimeOffset dispatchedAt)` | — |
| Property | `bool HasStateChanged { get; }` | — |
| Property | `DateTimeOffset DispatchedAt { get; }` | — |
| Property | `object Action { get; }` | — |
| Property | `TState NextState { get; }` | — |
| Property | `TState PreviousState { get; }` | — |
| Property | `Type ActionType { get; }` | — |

### `StoreHistoryEntry<TState>` {#type-gframework-core-abstractions-statemanagement-storehistoryentry-1}

`public sealed class StoreHistoryEntry<TState>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StoreHistoryEntry(TState state, DateTimeOffset recordedAt, object? action)` | — |
| Property | `DateTimeOffset RecordedAt { get; }` | — |
| Property | `object? Action { get; }` | — |
| Property | `TState State { get; }` | — |
| Property | `Type? ActionType { get; }` | — |

## `GFramework.Core.Abstractions.Storage` {#ns-gframework-core-abstractions-storage}

### `IStorage` {#type-gframework-core-abstractions-storage-istorage}

`public interface IStorage`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task CreateDirectoryAsync(string path, CancellationToken cancellationToken)` | — |
| Method | `Task DeleteAsync(string key, CancellationToken cancellationToken)` | — |
| Method | `Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken)` | — |
| Method | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | — |
| Method | `Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken)` | — |
| Method | `Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)` | — |
| Method | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | — |
| Method | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path, CancellationToken cancellationToken)` | — |
| Method | `Task<IReadOnlyList<string>> ListFilesAsync(string path, CancellationToken cancellationToken)` | — |
| Method | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | — |
| Method | `Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken)` | — |

### `StorageSnapshot` {#type-gframework-core-abstractions-storage-storagesnapshot}

`public sealed class StorageSnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StorageSnapshot(byte[] bytes)` | — |
| Constructor | `StorageSnapshot(ReadOnlySpan<byte> bytes)` | — |
| Property | `int Length { get; }` | — |
| Property | `string Fingerprint { get; }` | — |
| Method | `byte[] ToArray()` | — |
| Method | `ReadOnlySpan<byte> AsSpan()` | — |
| Method | `string ReadText()` | — |

## `GFramework.Core.Abstractions.Time` {#ns-gframework-core-abstractions-time}

### `ITimeProvider` {#type-gframework-core-abstractions-time-itimeprovider}

`public interface ITimeProvider`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `DateTime UtcNow { get; }` | — |

## `GFramework.Core.Abstractions.Utility.Numeric` {#ns-gframework-core-abstractions-utility-numeric}

### `INumericDisplayFormatter` {#type-gframework-core-abstractions-utility-numeric-inumericdisplayformatter}

`public interface INumericDisplayFormatter`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string Format<T>(T value, NumericFormatOptions? options)` | — |

### `INumericFormatRule` {#type-gframework-core-abstractions-utility-numeric-inumericformatrule}

`public interface INumericFormatRule`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `string Name { get; }` | — |
| Method | `bool TryFormat<T>(T value, NumericFormatOptions options, out string result)` | — |

### `NumericDisplayStyle` {#type-gframework-core-abstractions-utility-numeric-numericdisplaystyle}

`public enum NumericDisplayStyle`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Compact` | — |

### `NumericFormatOptions` {#type-gframework-core-abstractions-utility-numeric-numericformatoptions}

`public sealed class NumericFormatOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NumericFormatOptions()` | — |
| Property | `bool TrimTrailingZeros { get; init; }` | — |
| Property | `bool UseGroupingBelowThreshold { get; init; }` | — |
| Property | `decimal CompactThreshold { get; init; }` | — |
| Property | `IFormatProvider? FormatProvider { get; init; }` | — |
| Property | `int MaxDecimalPlaces { get; init; }` | — |
| Property | `int MinDecimalPlaces { get; init; }` | — |
| Property | `INumericFormatRule? Rule { get; init; }` | — |
| Property | `MidpointRounding MidpointRounding { get; init; }` | — |
| Property | `NumericDisplayStyle Style { get; init; }` | — |

### `NumericSuffixThreshold` {#type-gframework-core-abstractions-utility-numeric-numericsuffixthreshold}

`public readonly struct NumericSuffixThreshold`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NumericSuffixThreshold(decimal Divisor, string Suffix)` | — |
| Property | `decimal Divisor { get; init; }` | — |
| Property | `string Suffix { get; init; }` | — |

## `GFramework.Core.Abstractions.Versioning` {#ns-gframework-core-abstractions-versioning}

### `IVersioned` {#type-gframework-core-abstractions-versioning-iversioned}

`public interface IVersioned`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `int Version { get; }` | — |
