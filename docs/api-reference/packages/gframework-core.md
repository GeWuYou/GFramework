---
title: "GFramework.Core API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Core."
packages:
  - "GeWuYou.GFramework.Core"
doc_type: "reference"
generated: true
---

# GFramework.Core {#overview}

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Core` |
| Assembly | `GFramework.Core` |
| Target Frameworks | `net10.0` |
| Namespaces | 29 |
| Documented Types | 157 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-core) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Core.Architectures`](#ns-gframework-core-architectures) | 3 |
| [`GFramework.Core.Concurrency`](#ns-gframework-core-concurrency) | 1 |
| [`GFramework.Core.Constants`](#ns-gframework-core-constants) | 1 |
| [`GFramework.Core.Coroutine`](#ns-gframework-core-coroutine) | 9 |
| [`GFramework.Core.Coroutine.Extensions`](#ns-gframework-core-coroutine-extensions) | 3 |
| [`GFramework.Core.Coroutine.Instructions`](#ns-gframework-core-coroutine-instructions) | 25 |
| [`GFramework.Core.Diagnostics`](#ns-gframework-core-diagnostics) | 21 |
| [`GFramework.Core.Events`](#ns-gframework-core-events) | 14 |
| [`GFramework.Core.Events.Filters`](#ns-gframework-core-events-filters) | 2 |
| [`GFramework.Core.Extensions`](#ns-gframework-core-extensions) | 14 |
| [`GFramework.Core.Functional`](#ns-gframework-core-functional) | 4 |
| [`GFramework.Core.Functional.Async`](#ns-gframework-core-functional-async) | 1 |
| [`GFramework.Core.Functional.Control`](#ns-gframework-core-functional-control) | 1 |
| [`GFramework.Core.Functional.Functions`](#ns-gframework-core-functional-functions) | 1 |
| [`GFramework.Core.Functional.Pipe`](#ns-gframework-core-functional-pipe) | 1 |
| [`GFramework.Core.Localization`](#ns-gframework-core-localization) | 8 |
| [`GFramework.Core.Localization.Formatters`](#ns-gframework-core-localization-formatters) | 3 |
| [`GFramework.Core.Logging`](#ns-gframework-core-logging) | 5 |
| [`GFramework.Core.Logging.Appenders`](#ns-gframework-core-logging-appenders) | 5 |
| [`GFramework.Core.Logging.Filters`](#ns-gframework-core-logging-filters) | 4 |
| [`GFramework.Core.Logging.Formatters`](#ns-gframework-core-logging-formatters) | 2 |
| [`GFramework.Core.Pause`](#ns-gframework-core-pause) | 3 |
| [`GFramework.Core.Pool`](#ns-gframework-core-pool) | 7 |
| [`GFramework.Core.Property`](#ns-gframework-core-property) | 2 |
| [`GFramework.Core.Resource`](#ns-gframework-core-resource) | 3 |
| [`GFramework.Core.State`](#ns-gframework-core-state) | 4 |
| [`GFramework.Core.StateManagement`](#ns-gframework-core-statemanagement) | 5 |
| [`GFramework.Core.Time`](#ns-gframework-core-time) | 2 |
| [`GFramework.Core.Utility.Numeric`](#ns-gframework-core-utility-numeric) | 3 |

## `GFramework.Core.Architectures` {#ns-gframework-core-architectures}

### `Architecture` {#type-gframework-core-architectures-architecture}

`public abstract class Architecture`

Owns one DI provider and optionally orchestrates explicitly registered lifecycle participants.

> Configuration only records descriptions. Startup is single-use, and failure/cancellation cleans partial startup before completing callers. Stop is a shared, idempotent result; business stopping precedes DI resource release. Ordinary services need no framework base class, role marker, or architecture reference.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Architecture(IArchitectureConfiguration? configuration)` | Creates an instance owner without constructing or activating application services. |
| Property | `ArchitecturePhase CurrentPhase { get; }` | The current operation state; observation does not grant permission to add registrations. |
| Property | `bool IsReady { get; }` | Whether startup completed and new work is still accepted. |
| Property | `bool PreserveSynchronizationContext { get; set; }` | — |
| Property | `IServiceProvider Services { get; }` | Guarded root access, including keyed services; unavailable before build or during external stop. |
| Method | `IDisposable BeginPreserveSynchronizationContextScope(bool preserve)` | — |
| Method | `Task InitializeAsync(CancellationToken cancellationToken)` | Builds once, starts participants in explicit order, then attaches the host. Returns: The unique startup result. |
| Method | `Task WaitUntilReadyAsync()` | Waits for readiness or for failed/cancelled startup cleanup to finish. Returns: The shared readiness result. |
| Method | `ValueTask DestroyAsync()` | Cancels and joins startup, then waits for one shared reverse-stop and provider disposal result. Returns: The shared terminal cleanup result. |
| Method | `ValueTask DisposeAsync()` | Shares standard async disposal with business shutdown. Returns: The same terminal task as DestroyAsync. |
| Method | `ValueTask OnStoppedAsync()` | Detaches host resources after business stop and before the provider is disposed. Returns: Completion of host detachment. |
| Method | `ValueTask OnStoppingAsync()` | Stops host admission before participant cleanup, preserving dependencies needed to stop them. Returns: Completion of host admission shutdown. |
| Method | `void ConfigureServices(IServiceCollection services)` | Records application descriptions; this hook must not perform IO or resolve services. |
| Method | `void Initialize()` | Starts only synchronous participants; asynchronous work must use InitializeAsync. |
| Method | `void OnStarted()` | Connects a synchronous host after participants have started. |
| Event | `event EventHandler<ArchitecturePhaseChangedEventArgs>? PhaseChanged` | Observes state changes; subscriber failures are diagnosed and never change lifecycle results. |

### `ArchitectureConfiguration` {#type-gframework-core-architectures-architectureconfiguration}

`public sealed class ArchitectureConfiguration`

Instance-specific logging options for the optional architecture owner.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ArchitectureConfiguration()` | — |
| Property | `LoggerProperties LoggerProperties { get; set; }` | Inherited documentation. |

### `ArchitectureServiceCollectionExtensions` {#type-gframework-core-architectures-architectureservicecollectionextensions}

`public static class ArchitectureServiceCollectionExtensions`

Describes optional lifecycle participants using standard DI registrations.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IServiceCollection AddComponent<T>(IServiceCollection services, int order)` | Registers one container-owned singleton participant under its concrete key. Returns: The original collection. |
| Method | `IServiceCollection AddComponent<TService, TImplementation>(IServiceCollection services, int order)` | Registers one container-owned singleton using one canonical service key. Returns: The original collection. |
| Method | `IServiceCollection AddComponent<TService>(IServiceCollection services, Func<IServiceProvider, TService> factory, int order)` | Registers a factory-owned participant without adding interface aliases. Returns: The original collection. |
| Method | `IServiceCollection AddComponent<TService>(IServiceCollection services, TService instance, int order)` | Registers a borrowed singleton participant; the caller retains final Dispose ownership. Returns: The original collection. |
| Method | `IServiceCollection AddModule(IServiceCollection services, IArchitectureModule module)` | Executes one explicit module's description phase; it has no separate startup lifetime. Returns: The original collection. |

## `GFramework.Core.Concurrency` {#ns-gframework-core-concurrency}

### `AsyncKeyLockManager` {#type-gframework-core-concurrency-asynckeylockmanager}

`public sealed class AsyncKeyLockManager`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AsyncKeyLockManager(TimeSpan? cleanupInterval, TimeSpan? lockTimeout)` | — |
| Method | `IAsyncLockHandle AcquireLock(string key)` | — |
| Method | `IReadOnlyDictionary<string, LockInfo> GetActiveLocks()` | — |
| Method | `LockStatistics GetStatistics()` | — |
| Method | `ValueTask<IAsyncLockHandle> AcquireLockAsync(string key, CancellationToken cancellationToken)` | — |
| Method | `void Dispose()` | — |

## `GFramework.Core.Constants` {#ns-gframework-core-constants}

### `GFrameworkConstants` {#type-gframework-core-constants-gframeworkconstants}

`public static class GFrameworkConstants`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `const string FrameworkName` | — |

## `GFramework.Core.Coroutine` {#ns-gframework-core-coroutine}

### `CoroutineContext` {#type-gframework-core-coroutine-coroutinecontext}

`public sealed class CoroutineContext`

A live flow's explicit child-ownership boundary; do not retain it beyond the parent task's lifetime.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CancellationToken CancellationToken { get; }` | A lazily created token cancelled when the flow terminates unsuccessfully. |
| Property | `CoroutineHandle Handle { get; }` | The parent flow's identity. |
| Property | `CoroutineScheduler Scheduler { get; }` | The driver which executes this flow. |
| Property | `CoroutineScope Scope { get; }` | The lifetime container shared with descendants. |
| Method | `CoroutineHandle RunChild(Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, string? tag, CoroutinePriority priority, string? group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool? ignorePause, CoroutineFailurePolicy childFailurePolicy)` | Starts an owned child factory with access to its own context. Returns: The owned child's identity. |
| Method | `CoroutineHandle RunChild(IEnumerator<IYieldInstruction>? coroutine, string? tag, CoroutinePriority priority, string? group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool? ignorePause, CoroutineFailurePolicy childFailurePolicy)` | Starts an owned child, inheriting phase and pause behavior unless explicitly changed. Returns: The owned child's identity. |
| Method | `IEnumerator<IYieldInstruction> TryWithTimeout(IEnumerator<IYieldInstruction> coroutine, double timeoutSeconds, Action? onTimeout, bool realtime)` | — |
| Method | `IEnumerator<IYieldInstruction> WhenAll(IEnumerable<IEnumerator<IYieldInstruction>> coroutines)` | Runs children concurrently, joining all results and propagating any failure after cleanup. Returns: An iterator to yield or compose inside this flow. |
| Method | `IEnumerator<IYieldInstruction> WhenAny(IEnumerable<IEnumerator<IYieldInstruction>> coroutines)` | — |
| Method | `IEnumerator<IYieldInstruction> WhenAny(params IEnumerator<IYieldInstruction>[] coroutines)` | — |
| Method | `IEnumerator<IYieldInstruction> WithTimeout(IEnumerator<IYieldInstruction> coroutine, double timeoutSeconds, bool realtime)` | — |
| Method | `void CancelWhen(CancellationToken cancellationToken)` | Adds an external lifetime to this flow. Callbacks only enqueue cancellation; disposal remains on the driver thread. |

### `CoroutineExceptionEventArgs` {#type-gframework-core-coroutine-coroutineexceptioneventargs}

`public sealed class CoroutineExceptionEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoroutineExceptionEventArgs(CoroutineHandle handle, Exception exception)` | — |
| Property | `CoroutineHandle Handle { get; }` | — |
| Property | `Exception Exception { get; }` | — |

### `CoroutineFinishedEventArgs` {#type-gframework-core-coroutine-coroutinefinishedeventargs}

`public sealed class CoroutineFinishedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoroutineFinishedEventArgs(CoroutineHandle handle, CoroutineCompletionStatus completionStatus, Exception? exception)` | — |
| Property | `CoroutineCompletionStatus CompletionStatus { get; }` | — |
| Property | `CoroutineHandle Handle { get; }` | — |
| Property | `Exception? Exception { get; }` | — |

### `CoroutineHandle` {#type-gframework-core-coroutine-coroutinehandle}

`public readonly struct CoroutineHandle`

Opaque scheduler identity. Its generation prevents a released slot's handle from controlling its replacement.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsValid { get; }` | Whether the value was issued by a scheduler; a valid handle may already have completed. |
| Property | `long SchedulerId { get; }` | Identifies the owning scheduler without a host-count limit. |
| Method | `string ToString()` | Returns a diagnostic identity. |

### `CoroutineHelper` {#type-gframework-core-coroutine-coroutinehelper}

`public static class CoroutineHelper`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Delay WaitForSeconds(double seconds)` | — |
| Method | `IEnumerator<IYieldInstruction> DelayedCall(double delay, Action? action)` | — |
| Method | `IEnumerator<IYieldInstruction> RepeatCall(double interval, int count, Action? action)` | — |
| Method | `IEnumerator<IYieldInstruction> RepeatCallForever(double interval, Action? action, CancellationToken token)` | — |
| Method | `IEnumerator<IYieldInstruction> RepeatCallForever(double interval, Action? action, Func<bool>? shouldContinue)` | — |
| Method | `WaitForFrames WaitForFrames(int frames)` | — |
| Method | `WaitForProgress WaitForProgress(double duration, Action<float> onProgress)` | — |
| Method | `WaitOneFrame WaitForOneFrame()` | — |
| Method | `WaitUntil WaitUntil(Func<bool> predicate)` | — |
| Method | `WaitWhile WaitWhile(Func<bool> predicate)` | — |

### `CoroutineResult` {#type-gframework-core-coroutine-coroutineresult}

`public readonly struct CoroutineResult`

The immutable outcome retained by joins and completion tasks.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoroutineResult(CoroutineCompletionStatus Status, Exception? Exception)` | The immutable outcome retained by joins and completion tasks. |
| Property | `CoroutineCompletionStatus Status { get; init; }` | Terminal state, or Unknown when the identity has no retained outcome. |
| Property | `Exception? Exception { get; init; }` | The original failure, including any additional cleanup failures. |
| Method | `void ThrowIfFailed()` | Propagates failure or cancellation; an unknown/evicted outcome cannot establish successful completion. |

### `CoroutineScheduler` {#type-gframework-core-coroutine-coroutinescheduler}

`public sealed class CoroutineScheduler`

Single-driver coroutine runtime with explicit flow ownership and host phases. Control and update APIs belong to the construction thread; only cancellation-token callbacks may enter from other threads, and they merely enqueue identities for the next host update.

> Iteration snapshots contain generation-bearing handles, so callbacks may start, stop, or clear tasks safely. Update itself is never reentrant.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoroutineScheduler(ITimeSource timeSource, int initialCapacity, bool enableStatistics, ITimeSource? realtimeTimeSource, CoroutineExecutionStage executionStage, ILogger? logger, IReadOnlyCollection<CoroutineExecutionStage>? supportedStages)` | Creates a runtime. The default host supports only its default phase; multi-phase hosts explicitly declare all phases they drive. |
| Property | `bool IsDisposed { get; }` | Whether the runtime is closed to new work and host advancement; retained outcomes remain readable. |
| Property | `CoroutineExecutionStage ExecutionStage { get; }` | Default initial and parameterless-update phase. |
| Property | `CoroutineScope RootScope { get; }` | Independent task container; one root failure never cancels other roots. |
| Property | `double DeltaTime { get; }` | Scaled delta from the most recent host advancement. |
| Property | `double RealtimeDeltaTime { get; }` | Unscaled delta from the most recent host advancement. |
| Property | `ICoroutineStatistics? Statistics { get; }` | Optional diagnostics. Snapshot queries themselves are not allocation-free operations. |
| Property | `int ActiveCoroutineCount { get; }` | Number of live tasks, including parents joining their children. |
| Property | `int AllocatedSlotCount { get; }` | High-water number of allocated slots, including currently free reusable slots. |
| Property | `int SlotCapacity { get; }` | Retained slot storage capacity, governed by concurrent peak demand rather than lifetime starts. |
| Property | `long SchedulerId { get; }` | Stable owner identity used by host-side handle routing. |
| Method | `AwaitCoroutine Await(CoroutineHandle handle)` | Creates a non-owning wait which propagates failure and cancellation to its awaiting flow. |
| Method | `bool HasStageWork(CoroutineExecutionStage stage)` | — |
| Method | `bool IsCoroutineAlive(CoroutineHandle handle)` | Whether the exact generation remains owned by this runtime. |
| Method | `bool Kill(CoroutineHandle handle)` | Cancels a task and its owned descendants; executing user code unwinds before disposal. |
| Method | `bool Pause(CoroutineHandle handle)` | Sets the task's own pause request; descendants inherit it without losing their independent requests. |
| Method | `bool Resume(CoroutineHandle handle)` | Clears only the task's own pause request. |
| Method | `bool TryGetCompletionStatus(CoroutineHandle handle, out CoroutineCompletionStatus status)` | Reads a retained terminal status. |
| Method | `bool TryGetResult(CoroutineHandle handle, out CoroutineResult result)` | Reads a retained immutable outcome; terminal history is bounded to 1024 entries. |
| Method | `bool TryGetSnapshot(CoroutineHandle handle, out CoroutineSnapshot snapshot)` | Reads an exact live generation's current phase, ownership and wait state. |
| Method | `CoroutineHandle Run(Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, string? tag, CoroutinePriority priority, string? group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool ignorePause, CoroutineFailurePolicy childFailurePolicy)` | Runs a flow factory with explicit access to child ownership. Returns: The new flow's identity, including synchronous failures. |
| Method | `CoroutineHandle Run(IEnumerator<IYieldInstruction>? coroutine, string? tag, CoroutinePriority priority, string? group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool ignorePause, CoroutineFailurePolicy childFailurePolicy)` | Runs an independently owned iterator, advancing synchronously to its first wait. Returns: A generation-bearing identity, or default for null/already-cancelled input. |
| Method | `CoroutineScope CreateScope(CoroutineFailurePolicy policy)` | Creates an independent lifetime container. Use Supervisor for node/scene containers and FailFast for one operation. Returns: An empty container owned by this scheduler. |
| Method | `double GetGroupTimeScale(string group)` | — |
| Method | `int Clear()` | Cancels the current task set; cleanup callbacks cannot add work while the clear operation is active. |
| Method | `int CountCoroutines(CoroutineExecutionStage stage, bool? ignorePause)` | — |
| Method | `int GetGroupCount(string group)` | Counts live group members without assigning ownership semantics to the label. |
| Method | `int KillByTag(string tag)` | Cancels tagged tasks and their descendants. |
| Method | `int KillGroup(string group)` | Cancels group members and their descendants. |
| Method | `int PauseGroup(string group)` | Pauses independently labelled group members. |
| Method | `int ResumeGroup(string group)` | Resumes independently labelled group members. |
| Method | `IReadOnlyList<CoroutineSnapshot> GetActiveSnapshots()` | Returns an allocating diagnostic snapshot of all active tasks. |
| Method | `JoinCoroutine Join(CoroutineHandle handle)` | Creates a non-owning wait which exposes an outcome without propagating it. |
| Method | `Task<CoroutineCompletionStatus> WaitForCompletionAsync(CoroutineHandle handle)` | Obtains the terminal-status task without allocating task objects for unobserved coroutines. |
| Method | `Task<CoroutineResult> WaitForResultAsync(CoroutineHandle handle)` | Obtains a lazily allocated completion task; a task obtained while alive survives history eviction. |
| Method | `ValueTask DelayAsync(double seconds, CoroutineExecutionStage? stage, bool ignorePause, bool realtime, CancellationToken cancellationToken)` | — |
| Method | `ValueTask WaitFramesAsync(int frames, CoroutineExecutionStage? stage, bool ignorePause, CancellationToken cancellationToken)` | — |
| Method | `ValueTask WaitNextFrameAsync(CoroutineExecutionStage? stage, bool ignorePause, CancellationToken cancellationToken)` | — |
| Method | `ValueTask WaitUntilAsync(Func<bool> predicate, CoroutineExecutionStage? stage, bool ignorePause, CancellationToken cancellationToken)` | — |
| Method | `void Dispose()` | Closes the runtime before cancelling tasks, preventing cleanup callbacks from launching replacement work in any scope. |
| Method | `void ResetGroupTimeScale(string group)` | — |
| Method | `void SetGroupTimeScale(string group, double timeScale)` | — |
| Method | `void Update()` | Advances the configured default time sources and default phase. |
| Method | `void Update(CoroutineExecutionStage stage, double deltaTime, double realtimeDeltaTime, bool isPaused)` | Advances one actual host phase. Cancellation cleanup runs even when the host is paused. |
| Method | `void WaitForCoroutine(CoroutineHandle current, CoroutineHandle target)` | Installs a real non-owning dependency. Self, cyclic and cross-runtime dependencies are rejected. |
| Event | `event EventHandler<CoroutineExceptionEventArgs>? OnCoroutineException` | Raised on the driver thread after a failure has been retained; each subscriber is isolated. |
| Event | `event EventHandler<CoroutineFinishedEventArgs>? OnCoroutineFinished` | Raised on the driver thread after terminal cleanup and result publication; subscriber failures are logged. |

### `CoroutineScope` {#type-gframework-core-coroutine-coroutinescope}

`public sealed class CoroutineScope`

Owns the lifetime of a set of tasks, including their descendants. Use FailFast for one operation and Supervisor for independent object tasks. All operations belong to the scheduler's driver thread. Disposing the scope cancels its tasks and prevents new work.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsDisposed { get; }` | Whether this container has been closed to new tasks. |
| Property | `CoroutineFailurePolicy FailurePolicy { get; }` | The immutable failure behavior between independent member tasks. |
| Property | `CoroutineScheduler Scheduler { get; }` | The scheduler responsible for this scope's execution and cleanup. |
| Property | `int ActiveCount { get; }` | Number of live member tasks, including descendants. |
| Method | `CoroutineHandle Run(Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, string? tag, CoroutinePriority priority, string? group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool ignorePause, CoroutineFailurePolicy childFailurePolicy)` | Starts a flow which can create explicitly owned children through its context. Returns: The identity, including when the factory fails synchronously. |
| Method | `CoroutineHandle Run(IEnumerator<IYieldInstruction>? coroutine, string? tag, CoroutinePriority priority, string? group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool ignorePause, CoroutineFailurePolicy childFailurePolicy)` | Starts an iterator owned by this scope. The first step executes synchronously. Returns: The new identity, or default for null or already-cancelled input. |
| Method | `int Cancel()` | Cancels current members while keeping the scope reusable. New work during cancellation is rejected. Returns: The number of live tasks present when cancellation began. |
| Method | `void Dispose()` | Closes this scope before cancellation so cleanup callbacks cannot attach new work. |

### `CoroutineSnapshot` {#type-gframework-core-coroutine-coroutinesnapshot}

`public readonly struct CoroutineSnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoroutineSnapshot(CoroutineHandle Handle, CoroutineState State, CoroutinePriority Priority, string? Tag, string? Group, double StartTimeMs, bool IsWaiting, Type? WaitingInstructionType, CoroutineExecutionStage ExecutionStage, bool IgnorePause, CoroutineHandle Parent, double LifetimeMs, double ExecutionTimeMs)` | — |
| Property | `bool IgnorePause { get; init; }` | — |
| Property | `bool IsWaiting { get; init; }` | — |
| Property | `CoroutineExecutionStage ExecutionStage { get; init; }` | — |
| Property | `CoroutineHandle Handle { get; init; }` | — |
| Property | `CoroutineHandle Parent { get; init; }` | — |
| Property | `CoroutinePriority Priority { get; init; }` | — |
| Property | `CoroutineState State { get; init; }` | — |
| Property | `double ExecutionTimeMs { get; init; }` | — |
| Property | `double LifetimeMs { get; init; }` | — |
| Property | `double StartTimeMs { get; init; }` | — |
| Property | `string? Group { get; init; }` | — |
| Property | `string? Tag { get; init; }` | — |
| Property | `Type? WaitingInstructionType { get; init; }` | — |

## `GFramework.Core.Coroutine.Extensions` {#ns-gframework-core-coroutine-extensions}

### `CoroutineComposeExtensions` {#type-gframework-core-coroutine-extensions-coroutinecomposeextensions}

`public static class CoroutineComposeExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IEnumerator<IYieldInstruction> Then(IEnumerator<IYieldInstruction> first, Action next)` | — |
| Method | `IEnumerator<IYieldInstruction> Then(IEnumerator<IYieldInstruction> first, IEnumerator<IYieldInstruction> second)` | — |

### `CoroutineExtensions` {#type-gframework-core-coroutine-extensions-coroutineextensions}

`public static class CoroutineExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IEnumerator<IYieldInstruction> ExecuteAfter(double delay, Action? action)` | — |
| Method | `IEnumerator<IYieldInstruction> ParallelCoroutines(CoroutineContext context, params IEnumerator<IYieldInstruction>[] coroutines)` | — |
| Method | `IEnumerator<IYieldInstruction> RepeatEvery(double interval, Action? action, int? count)` | — |
| Method | `IEnumerator<IYieldInstruction> Sequence(params IEnumerator<IYieldInstruction>[] coroutines)` | — |
| Method | `IEnumerator<IYieldInstruction> WaitForSecondsWithProgress(double totalTime, Action<float>? onProgress)` | — |

### `TaskCoroutineExtensions` {#type-gframework-core-coroutine-extensions-taskcoroutineextensions}

`public static class TaskCoroutineExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CoroutineHandle StartTaskAsCoroutine(CoroutineScheduler scheduler, Func<CancellationToken, Task> taskFactory, CancellationToken cancellationToken)` | — |
| Method | `CoroutineHandle StartTaskAsCoroutine(CoroutineScheduler scheduler, Task task)` | — |
| Method | `CoroutineHandle StartTaskAsCoroutine(CoroutineScope scope, Func<CancellationToken, Task> taskFactory, CancellationToken cancellationToken)` | — |
| Method | `CoroutineHandle StartTaskAsCoroutine<T>(CoroutineScheduler scheduler, Task<T> task)` | — |
| Method | `IEnumerator<IYieldInstruction> ToCoroutineEnumerator(Task task)` | — |
| Method | `IEnumerator<IYieldInstruction> ToCoroutineEnumerator<T>(Task<T> task)` | — |
| Method | `WaitForTask AsCoroutineInstruction(Task task)` | — |
| Method | `WaitForTask<T> AsCoroutineInstruction<T>(Task<T> task)` | — |

## `GFramework.Core.Coroutine.Instructions` {#ns-gframework-core-coroutine-instructions}

### `AsyncOperation` {#type-gframework-core-coroutine-instructions-asyncoperation}

`public sealed class AsyncOperation`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AsyncOperation()` | — |
| Property | `bool IsCompleted { get; }` | — |
| Property | `bool IsDone { get; }` | Inherited documentation. |
| Property | `Task<object?> Task { get; }` | — |
| Method | `TaskAwaiter<object?> GetAwaiter()` | — |
| Method | `void SetCanceled(CancellationToken cancellationToken)` | — |
| Method | `void SetCompleted()` | — |
| Method | `void SetException(Exception exception)` | — |
| Method | `void Update(double deltaTime)` | Inherited documentation. |

### `AwaitCoroutine` {#type-gframework-core-coroutine-instructions-awaitcoroutine}

`public sealed class AwaitCoroutine`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AwaitCoroutine(CoroutineScheduler scheduler, CoroutineHandle handle)` | — |

### `CoroutineYield` {#type-gframework-core-coroutine-instructions-coroutineyield}

`public static class CoroutineYield`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `IYieldInstruction NextFrame { get; }` | — |
| Property | `IYieldInstruction SwitchToDeferred { get; }` | — |
| Property | `IYieldInstruction SwitchToFixedUpdate { get; }` | — |
| Property | `IYieldInstruction SwitchToUpdate { get; }` | — |
| Method | `IYieldInstruction SwitchTo(CoroutineExecutionStage stage)` | — |

### `Delay` {#type-gframework-core-coroutine-instructions-delay}

`public sealed class Delay`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Delay(double seconds)` | — |
| Property | `bool IsDone { get; }` | — |
| Method | `void Update(double deltaTime)` | — |

### `JoinCoroutine` {#type-gframework-core-coroutine-instructions-joincoroutine}

`public class JoinCoroutine`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `JoinCoroutine(CoroutineScheduler scheduler, CoroutineHandle handle, bool propagateFailure)` | — |
| Property | `bool IsDone { get; }` | Inherited documentation. |
| Property | `CoroutineResult Result { get; }` | — |
| Method | `void Update(double deltaTime)` | Inherited documentation. |

### `SwitchTo` {#type-gframework-core-coroutine-instructions-switchto}

`public sealed class SwitchTo`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SwitchTo(CoroutineExecutionStage stage)` | — |
| Property | `bool IsDone { get; }` | Inherited documentation. |
| Property | `CoroutineExecutionStage Stage { get; }` | — |
| Method | `void Update(double deltaTime)` | Inherited documentation. |

### `WaitForAllCoroutines` {#type-gframework-core-coroutine-instructions-waitforallcoroutines}

`public sealed class WaitForAllCoroutines`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForAllCoroutines(CoroutineScheduler scheduler, IReadOnlyList<CoroutineHandle> handles)` | — |
| Property | `bool IsDone { get; }` | — |
| Method | `void Update(double deltaTime)` | — |

### `WaitForAnyCoroutine` {#type-gframework-core-coroutine-instructions-waitforanycoroutine}

`public sealed class WaitForAnyCoroutine`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForAnyCoroutine(CoroutineScheduler scheduler, IReadOnlyList<CoroutineHandle> handles)` | — |
| Property | `bool IsDone { get; }` | — |
| Property | `CoroutineHandle CompletedHandle { get; }` | — |
| Property | `int CompletedIndex { get; }` | — |
| Method | `void Update(double deltaTime)` | — |

### `WaitForConditionChange` {#type-gframework-core-coroutine-instructions-waitforconditionchange}

`public sealed class WaitForConditionChange`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForConditionChange(Func<bool> conditionGetter, bool waitForTransitionTo)` | — |
| Property | `bool IsDone { get; }` | — |
| Method | `void Update(double deltaTime)` | — |

### `WaitForCoroutine` {#type-gframework-core-coroutine-instructions-waitforcoroutine}

`public sealed class WaitForCoroutine`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForCoroutine(IEnumerator<IYieldInstruction> coroutine)` | — |
| Property | `bool IsDone { get; }` | — |
| Property | `CoroutineResult Result { get; }` | — |
| Method | `void Update(double delta)` | — |

### `WaitForEvent<TEvent>` {#type-gframework-core-coroutine-instructions-waitforevent-1}

`public sealed class WaitForEvent<TEvent>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForEvent(IEventBus eventBus)` | — |
| Property | `bool IsDone { get; }` | Inherited documentation. |
| Property | `TEvent? EventData { get; }` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void Update(double deltaTime)` | Inherited documentation. |

### `WaitForEventWithTimeout<TEvent>` {#type-gframework-core-coroutine-instructions-waitforeventwithtimeout-1}

`public sealed class WaitForEventWithTimeout<TEvent>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForEventWithTimeout(WaitForEvent<TEvent> waitForEvent, float timeout)` | — |
| Property | `bool IsDone { get; }` | Inherited documentation. |
| Property | `bool IsTimeout { get; }` | — |
| Property | `TEvent? EventData { get; }` | — |
| Method | `void Dispose()` | — |
| Method | `void Update(double deltaTime)` | Inherited documentation. |

### `WaitForFrames` {#type-gframework-core-coroutine-instructions-waitforframes}

`public sealed class WaitForFrames`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForFrames(int frames)` | — |
| Property | `bool IsDone { get; }` | — |
| Method | `void Update(double deltaTime)` | — |

### `WaitForMultipleEvents<TEvent1, TEvent2>` {#type-gframework-core-coroutine-instructions-waitformultipleevents-2}

`public sealed class WaitForMultipleEvents<TEvent1, TEvent2>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForMultipleEvents(IEventBus eventBus)` | — |
| Property | `bool IsDone { get; }` | Inherited documentation. |
| Property | `int TriggeredBy { get; }` | — |
| Property | `TEvent1? FirstEventData { get; }` | — |
| Property | `TEvent2? SecondEventData { get; }` | — |
| Method | `void Dispose()` | — |
| Method | `void Update(double deltaTime)` | Inherited documentation. |

### `WaitForNextFrame` {#type-gframework-core-coroutine-instructions-waitfornextframe}

`public sealed class WaitForNextFrame`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForNextFrame()` | — |
| Property | `bool IsDone { get; }` | — |
| Method | `void Update(double deltaTime)` | — |

### `WaitForPredicate` {#type-gframework-core-coroutine-instructions-waitforpredicate}

`public sealed class WaitForPredicate`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForPredicate(Func<bool> predicate, bool waitForTrue)` | — |
| Property | `bool IsDone { get; }` | — |
| Method | `void Update(double deltaTime)` | — |

### `WaitForProgress` {#type-gframework-core-coroutine-instructions-waitforprogress}

`public class WaitForProgress`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForProgress(double duration, Action<float> onProgress)` | — |
| Property | `bool IsDone { get; }` | — |
| Method | `void Update(double deltaTime)` | — |

### `WaitForSecondsRealtime` {#type-gframework-core-coroutine-instructions-waitforsecondsrealtime}

`public sealed class WaitForSecondsRealtime`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForSecondsRealtime(double seconds)` | — |
| Property | `bool IsDone { get; }` | — |
| Method | `void Update(double deltaTime)` | — |

### `WaitForSecondsScaled` {#type-gframework-core-coroutine-instructions-waitforsecondsscaled}

`public sealed class WaitForSecondsScaled`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForSecondsScaled(double seconds)` | — |
| Property | `bool IsDone { get; }` | — |
| Method | `void Update(double deltaTime)` | — |

### `WaitForTask` {#type-gframework-core-coroutine-instructions-waitfortask}

`public sealed class WaitForTask`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForTask(Task task)` | — |
| Property | `bool IsDone { get; }` | Inherited documentation. |
| Property | `Exception? Exception { get; }` | — |
| Method | `void Update(double deltaTime)` | Inherited documentation. |

### `WaitForTask<T>` {#type-gframework-core-coroutine-instructions-waitfortask-1}

`public sealed class WaitForTask<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForTask(Task<T> task)` | — |
| Property | `bool IsDone { get; }` | Inherited documentation. |
| Property | `Exception? Exception { get; }` | — |
| Property | `T Result { get; }` | — |
| Method | `void Update(double deltaTime)` | Inherited documentation. |

### `WaitOneFrame` {#type-gframework-core-coroutine-instructions-waitoneframe}

`public sealed class WaitOneFrame`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitOneFrame()` | — |
| Property | `bool IsDone { get; }` | — |
| Method | `void Update(double deltaTime)` | — |

### `WaitUntil` {#type-gframework-core-coroutine-instructions-waituntil}

`public sealed class WaitUntil`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitUntil(Func<bool> predicate)` | — |
| Property | `bool IsDone { get; }` | — |
| Method | `void Update(double deltaTime)` | — |

### `WaitUntilOrTimeout` {#type-gframework-core-coroutine-instructions-waituntilortimeout}

`public sealed class WaitUntilOrTimeout`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitUntilOrTimeout(Func<bool> predicate, double timeoutSeconds)` | — |
| Property | `bool ConditionMet { get; }` | — |
| Property | `bool IsDone { get; }` | — |
| Property | `bool IsTimedOut { get; }` | — |
| Method | `void Update(double deltaTime)` | — |

### `WaitWhile` {#type-gframework-core-coroutine-instructions-waitwhile}

`public sealed class WaitWhile`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitWhile(Func<bool> predicate)` | — |
| Property | `bool IsDone { get; }` | — |
| Method | `void Update(double deltaTime)` | — |

## `GFramework.Core.Diagnostics` {#ns-gframework-core-diagnostics}

### `DiagnosticCrashReport` {#type-gframework-core-diagnostics-diagnosticcrashreport}

`public sealed class DiagnosticCrashReport`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticCrashReport(DateTime OccurredUtc, string SessionId, string ExceptionType, string Message, string StackTrace, string? ContextSummary)` | — |
| Property | `DateTime OccurredUtc { get; init; }` | — |
| Property | `string ExceptionType { get; init; }` | — |
| Property | `string Message { get; init; }` | — |
| Property | `string SessionId { get; init; }` | — |
| Property | `string StackTrace { get; init; }` | — |
| Property | `string? ContextSummary { get; init; }` | — |

### `DiagnosticEventRingBuffer` {#type-gframework-core-diagnostics-diagnosticeventringbuffer}

`public sealed class DiagnosticEventRingBuffer`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticEventRingBuffer(int capacity)` | — |
| Property | `int Capacity { get; }` | — |
| Property | `long LatestSequence { get; }` | — |
| Method | `DiagnosticEventEntry? Record(string category, string severity, string message, DateTime? timestampUtc)` | — |
| Method | `DiagnosticEventEntry[] GetSince(long sinceSequence)` | — |
| Method | `DiagnosticEventEntry[] Snapshot()` | — |
| Method | `void Clear(bool resetSequence)` | — |

### `DiagnosticExportWatermark` {#type-gframework-core-diagnostics-diagnosticexportwatermark}

`public sealed class DiagnosticExportWatermark`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticExportWatermark()` | — |
| Method | `bool Commit(int exportIndex, DateTime exportedUtc, long lastAlertSequence, long lastHitchSequence, long lastEventSequence, long engineLogByteOffset)` | — |
| Method | `DiagnosticExportWatermarkSnapshot Capture()` | — |
| Method | `ValueTuple<int, DiagnosticExportWatermarkSnapshot> ReserveNextExport()` | — |
| Method | `void Reset()` | — |

### `DiagnosticSessionJournal` {#type-gframework-core-diagnostics-diagnosticsessionjournal}

`public sealed class DiagnosticSessionJournal`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticSessionJournal(string rootDirectory, int maxRetainedSessions, string? sessionId, DateTime? startedUtc)` | — |
| Property | `DateTime StartedUtc { get; }` | — |
| Property | `DiagnosticSessionMetadata? CurrentMetadata { get; }` | — |
| Property | `DiagnosticSessionMetadata? PreviousUncleanSession { get; }` | — |
| Property | `int MaxRetainedSessions { get; }` | — |
| Property | `string RootDirectory { get; }` | — |
| Property | `string SessionDirectory { get; }` | — |
| Property | `string SessionId { get; }` | — |
| Property | `string SessionsRootDirectory { get; }` | — |
| Method | `bool WriteCrashReport(Exception? exception, string? contextSummary)` | — |
| Method | `DiagnosticSessionMetadata? StartSession(string appVersion)` | — |
| Method | `IReadOnlyList<DiagnosticSessionSnapshot> EnumerateRecentSessions(int maxCount, bool excludeCurrent)` | — |
| Method | `string GenerateSessionId(DateTime? utcNow)` | — |
| Method | `string WriteArtifact(string relativeFileName, string content)` | — |
| Method | `void Dispose()` | — |
| Method | `void MarkCleanShutdown()` | — |
| Field | `const int DefaultMaxRetainedSessions` | — |
| Field | `const string CrashReportFileName` | — |
| Field | `const string MetadataFileName` | — |

### `DiagnosticSessionMetadata` {#type-gframework-core-diagnostics-diagnosticsessionmetadata}

`public sealed class DiagnosticSessionMetadata`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticSessionMetadata(string SessionId, string AppVersion, DateTime StartedUtc, DateTime? EndedUtc, bool CleanShutdown, bool CrashDetected, string? CrashSummary)` | — |
| Property | `bool CleanShutdown { get; init; }` | — |
| Property | `bool CrashDetected { get; init; }` | — |
| Property | `DateTime StartedUtc { get; init; }` | — |
| Property | `DateTime? EndedUtc { get; init; }` | — |
| Property | `string AppVersion { get; init; }` | — |
| Property | `string SessionId { get; init; }` | — |
| Property | `string? CrashSummary { get; init; }` | — |

### `DiagnosticSessionSnapshot` {#type-gframework-core-diagnostics-diagnosticsessionsnapshot}

`public sealed class DiagnosticSessionSnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticSessionSnapshot(DiagnosticSessionMetadata Metadata, string SessionDirectory, IReadOnlyDictionary<string, string> Artifacts)` | — |
| Property | `DiagnosticSessionMetadata Metadata { get; init; }` | — |
| Property | `IReadOnlyDictionary<string, string> Artifacts { get; init; }` | — |
| Property | `string SessionDirectory { get; init; }` | — |
| Method | `string? TryReadArtifact(string relativeFileName, int maxBytes, bool sanitize)` | — |

### `DiagnosticTextSanitizer` {#type-gframework-core-diagnostics-diagnostictextsanitizer}

`public static class DiagnosticTextSanitizer`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string ReadUtf8Tail(string filePath, int maxBytes, bool sanitize)` | — |
| Method | `string SanitizePathAndSecrets(string? text)` | — |
| Method | `string StripUtf8Bom(string? text)` | — |

### `EmaHitchDetector` {#type-gframework-core-diagnostics-emahitchdetector}

`public sealed class EmaHitchDetector`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `EmaHitchDetector(EmaHitchDetectorOptions? options)` | — |
| Property | `bool IsSuppressed { get; }` | — |
| Property | `double EmaFrameMs { get; }` | — |
| Property | `int GraceFramesRemaining { get; }` | — |
| Property | `int ObservedFrames { get; }` | — |
| Property | `long SevereHitchCount { get; }` | — |
| Property | `long TotalHitchCount { get; }` | — |
| Method | `bool EvaluateFrame(double frameMs, out EmaHitchEvaluation evaluation)` | — |
| Method | `void Reset()` | — |
| Method | `void Resume(string reason)` | — |
| Method | `void Suppress(string reason)` | — |
| Method | `void TriggerGraceFrames(int frames)` | — |

### `EmaHitchDetectorOptions` {#type-gframework-core-diagnostics-emahitchdetectoroptions}

`public sealed class EmaHitchDetectorOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `EmaHitchDetectorOptions()` | — |
| Property | `double AbsoluteThresholdMs { get; set; }` | — |
| Property | `double EmaAlpha { get; set; }` | — |
| Property | `double EmaUpdateClampMs { get; set; }` | — |
| Property | `double RelativeMultiplier { get; set; }` | — |
| Property | `double SevereThresholdMs { get; set; }` | — |
| Property | `int PostResumeSuppressionFrames { get; set; }` | — |
| Property | `int WarmupFrames { get; set; }` | — |

### `EmaHitchEvaluation` {#type-gframework-core-diagnostics-emahitchevaluation}

`public readonly struct EmaHitchEvaluation`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `EmaHitchEvaluation(bool IsHitch, bool IsSevere, bool WasSuppressed, double FrameMs, double EmaBaselineMs, double EffectiveThresholdMs, double RatioToEma)` | — |
| Property | `bool IsHitch { get; init; }` | — |
| Property | `bool IsSevere { get; init; }` | — |
| Property | `bool WasSuppressed { get; init; }` | — |
| Property | `double EffectiveThresholdMs { get; init; }` | — |
| Property | `double EmaBaselineMs { get; init; }` | — |
| Property | `double FrameMs { get; init; }` | — |
| Property | `double RatioToEma { get; init; }` | — |

### `ExclusiveScopeFrameSample` {#type-gframework-core-diagnostics-exclusivescopeframesample}

`public readonly struct ExclusiveScopeFrameSample`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ExclusiveScopeFrameSample(string Name, double InclusiveMs, double ExclusiveMs, int HitCount)` | — |
| Property | `double ExclusiveMs { get; init; }` | — |
| Property | `double InclusiveMs { get; init; }` | — |
| Property | `int HitCount { get; init; }` | — |
| Property | `string Name { get; init; }` | — |

### `ExclusiveScopeToken` {#type-gframework-core-diagnostics-exclusivescopetoken}

`public readonly struct ExclusiveScopeToken`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsActive { get; }` | — |
| Property | `ExclusiveScopeToken Empty { get; }` | — |
| Method | `void Dispose()` | — |

### `ExclusiveScopeTracker` {#type-gframework-core-diagnostics-exclusivescopetracker}

`public sealed class ExclusiveScopeTracker`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ExclusiveScopeTracker(int initialSlotCapacity, int maxNestingDepth, Func<long>? timestampProvider)` | — |
| Property | `bool IsEnabled { get; set; }` | — |
| Property | `int CurrentDepth { get; }` | — |
| Property | `int RegisteredScopeCount { get; }` | — |
| Method | `bool TryGetFrameSample(string scopeName, out ExclusiveScopeFrameSample sample)` | — |
| Method | `ExclusiveScopeToken BeginScope(string scopeName)` | — |
| Method | `int CopyTopExclusiveScopes(Span<ExclusiveScopeFrameSample> destination)` | — |
| Method | `void BeginFrame()` | — |

### `FrameTimeHistogram` {#type-gframework-core-diagnostics-frametimehistogram}

`public sealed class FrameTimeHistogram`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FrameTimeHistogram(int percentileWindowSize)` | — |
| Property | `long TotalFrames { get; }` | — |
| Method | `FrameHistogramSnapshot CaptureSnapshot()` | — |
| Method | `void Record(double frameMs)` | — |
| Method | `void Reset()` | — |
| Field | `static readonly IReadOnlyList<string> DefaultBucketLabels` | — |

### `HitchRingBuffer<TSample>` {#type-gframework-core-diagnostics-hitchringbuffer-1}

`public sealed class HitchRingBuffer<TSample>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HitchRingBuffer(int capacity)` | — |
| Property | `int Capacity { get; }` | — |
| Property | `int Count { get; }` | — |
| Property | `long LatestSequence { get; }` | — |
| Property | `long TotalRecordedCount { get; }` | — |
| Method | `long Record(TSample sample)` | — |
| Method | `TSample Record(Func<long, TSample> sampleFactory)` | — |
| Method | `TSample[] GetSince(long sinceSequence)` | — |
| Method | `TSample[] Snapshot()` | — |
| Method | `void Clear(bool resetSequence)` | — |

### `NamedLatencyTracker` {#type-gframework-core-diagnostics-namedlatencytracker}

`public sealed class NamedLatencyTracker`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NamedLatencyTracker(int windowSizePerOperation)` | — |
| Method | `LatencyCounterSnapshot[] CaptureSnapshots()` | — |
| Method | `NamedLatencyTracker.LatencyOperationToken BeginOperation(string operationName)` | — |
| Method | `void Record(string operationName, double elapsedMs)` | — |
| Method | `void Reset()` | — |

### `NamedLatencyTracker.LatencyOperationToken` {#type-gframework-core-diagnostics-namedlatencytracker-latencyoperationtoken}

`public readonly struct NamedLatencyTracker.LatencyOperationToken`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LatencyOperationToken(NamedLatencyTracker? tracker, string? operationName, long startTimestamp)` | — |
| Method | `void Dispose()` | — |

### `RuntimePerformanceMonitor` {#type-gframework-core-diagnostics-runtimeperformancemonitor}

`public sealed class RuntimePerformanceMonitor`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RuntimePerformanceMonitor(RuntimePerformanceOptions? options, ILogger? logger)` | — |
| Property | `bool IsDetailedScopeSamplingActive { get; }` | Inherited documentation. |
| Property | `bool IsEnabled { get; }` | Inherited documentation. |
| Property | `bool IsSuppressed { get; }` | Inherited documentation. |
| Property | `RuntimePerformanceOptions Options { get; }` | Inherited documentation. |
| Method | `PerformanceScopeToken BeginScope(string scopeName)` | Inherited documentation. |
| Method | `RuntimePerformanceSnapshot CaptureSnapshot()` | Inherited documentation. |
| Method | `string FormatAlertLine(PerformanceAlert alert, RuntimePerformanceSnapshot snapshot)` | — |
| Method | `string FormatSummary(RuntimePerformanceSnapshot snapshot)` | — |
| Method | `void Configure(Action<RuntimePerformanceOptions> configure)` | Inherited documentation. |
| Method | `void EndScope(string scopeName, long startTimestamp)` | Inherited documentation. |
| Method | `void RecordFrame(double frameDeltaSeconds)` | Inherited documentation. |
| Method | `void RecordScope(string scopeName, long elapsedTimestampTicks)` | Inherited documentation. |
| Method | `void Reset()` | Inherited documentation. |
| Method | `void Resume(string reason)` | Inherited documentation. |
| Method | `void SetGauge(string key, double value)` | Inherited documentation. |
| Method | `void Suppress(string reason)` | Inherited documentation. |
| Event | `event EventHandler<PerformanceAlertEventArgs>? AlertRaised` | Inherited documentation. |

### `RuntimePerformanceMonitorTimingSink` {#type-gframework-core-diagnostics-runtimeperformancemonitortimingsink}

`public sealed class RuntimePerformanceMonitorTimingSink`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RuntimePerformanceMonitorTimingSink(IRuntimePerformanceMonitor monitor)` | — |
| Property | `bool IsActive { get; }` | Inherited documentation. |
| Method | `SimulationTimingScope BeginScope(string scopeName)` | Inherited documentation. |
| Method | `void RecordDuration(string scopeName, double milliseconds)` | Inherited documentation. |
| Method | `void RecordElapsedTicks(string scopeName, long elapsedTimestampTicks)` | Inherited documentation. |

### `RuntimePerformanceServiceCollectionExtensions` {#type-gframework-core-diagnostics-runtimeperformanceservicecollectionextensions}

`public static class RuntimePerformanceServiceCollectionExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IServiceCollection AddDiagnosticBundleWriter(IServiceCollection services)` | — |
| Method | `IServiceCollection AddRuntimePerformanceMonitor(IServiceCollection services, Action<RuntimePerformanceOptions>? configure)` | — |

### `ZipDiagnosticBundleWriter` {#type-gframework-core-diagnostics-zipdiagnosticbundlewriter}

`public sealed class ZipDiagnosticBundleWriter`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ZipDiagnosticBundleWriter()` | — |
| Method | `long WriteZip(string outputPath, IEnumerable<DiagnosticBundleEntry> entries)` | Inherited documentation. |
| Method | `long WriteZipWithBudget(string outputPath, IEnumerable<DiagnosticBundleEntry> entries, DiagnosticBundleBudgetOptions? budgetOptions)` | — |
| Method | `string NormalizeEntryPath(string entryPath)` | — |

## `GFramework.Core.Events` {#ns-gframework-core-events}

### `EasyEvent` {#type-gframework-core-events-easyevent}

`public class EasyEvent`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `EasyEvent()` | — |
| Method | `IDisposable Register(Action onEvent)` | — |
| Method | `void Trigger()` | — |
| Method | `void UnRegister(Action onEvent)` | — |

### `EasyEvents` {#type-gframework-core-events-easyevents}

`public class EasyEvents`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `EasyEvents()` | — |
| Method | `T GetEvent<T>()` | — |
| Method | `T GetOrAddEvent<T>()` | — |
| Method | `void AddEvent<T>()` | — |

### `Event<T, TK>` {#type-gframework-core-events-event-2}

`public class Event<T, TK>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Event()` | — |
| Method | `IDisposable Register(Action<T, TK> onEvent)` | — |
| Method | `int GetListenerCount()` | — |
| Method | `void Trigger(T t, TK k)` | — |
| Method | `void UnRegister(Action<T, TK> onEvent)` | — |

### `Event<T>` {#type-gframework-core-events-event-1}

`public class Event<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Event()` | — |
| Method | `IDisposable Register(Action<T> onEvent)` | — |
| Method | `int GetListenerCount()` | — |
| Method | `void Trigger(T t)` | — |
| Method | `void UnRegister(Action<T> onEvent)` | — |

### `EventBus` {#type-gframework-core-events-eventbus}

`public sealed class EventBus`

An instance-local bus with one priority-ordered channel per notification type.

> Registry locking does not serialize callbacks or marshal them to a host thread. Each publication owns its snapshot and handled flag, including nested publications.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `EventBus(bool enableStatistics)` | An instance-local bus with one priority-ordered channel per notification type. |
| Property | `IEventStatistics? Statistics { get; }` | Optional per-instance notification statistics. |
| Method | `IDisposable Subscribe<T>(Action<T> handler, int priority)` | Inherited documentation. |
| Method | `IDisposable SubscribeWithContext<T>(Action<EventContext<T>> handler, int priority)` | Inherited documentation. |
| Method | `void Publish<T>(T value, EventPropagation propagation)` | Inherited documentation. |

### `EventListenerScope<TEvent>` {#type-gframework-core-events-eventlistenerscope-1}

`public sealed class EventListenerScope<TEvent>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `EventListenerScope(IEventBus eventBus)` | — |
| Property | `bool IsTriggered { get; }` | — |
| Property | `TEvent? EventData { get; }` | — |
| Method | `void Dispose()` | — |

### `EventStatistics` {#type-gframework-core-events-eventstatistics}

`public sealed class EventStatistics`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `EventStatistics()` | — |
| Property | `int ActiveEventTypes { get; }` | Inherited documentation. |
| Property | `int ActiveListeners { get; }` | Inherited documentation. |
| Property | `long TotalFailed { get; }` | Inherited documentation. |
| Property | `long TotalHandled { get; }` | Inherited documentation. |
| Property | `long TotalPublished { get; }` | Inherited documentation. |
| Method | `int GetListenerCount(string eventType)` | Inherited documentation. |
| Method | `long GetPublishCount(string eventType)` | Inherited documentation. |
| Method | `string GenerateReport()` | Inherited documentation. |
| Method | `void RecordFailure()` | — |
| Method | `void RecordHandle()` | — |
| Method | `void RecordPublish(string eventType)` | — |
| Method | `void Reset()` | Inherited documentation. |
| Method | `void UpdateListenerCount(string eventType, int count)` | — |

### `FilterableEvent<T>` {#type-gframework-core-events-filterableevent-1}

`public sealed class FilterableEvent<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FilterableEvent(EventStatistics? statistics)` | — |
| Method | `IDisposable Register(Action<T> onEvent)` | — |
| Method | `int GetListenerCount()` | — |
| Method | `void AddFilter(IEventFilter<T> filter)` | — |
| Method | `void ClearFilters()` | — |
| Method | `void RemoveFilter(IEventFilter<T> filter)` | — |
| Method | `void Trigger(T data)` | — |
| Method | `void UnRegister(Action<T> onEvent)` | — |

### `ObserverNotification` {#type-gframework-core-events-observernotification}

`public static class ObserverNotification`

Delivers observation-only notifications without changing an already committed operation.

> Each direct subscriber is attempted independently on the calling thread, outside the owner's locks. Use normal calls for required work, guards and lifecycle hooks: their failures must remain observable to callers. An opaque publisher callback remains responsible for its own downstream subscribers.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void Notify<T>(Action<T>? observers, T value, ILogger? logger, Action<Exception>? reportError)` | Notifies each direct action subscriber and reports failures without throwing. |
| Method | `void Notify<TEventArgs>(EventHandler<TEventArgs>? observers, object sender, TEventArgs args, ILogger? logger, Action<Exception>? reportError)` | Notifies each direct event subscriber, preserving sender and payload identity. |

### `OrEvent` {#type-gframework-core-events-orevent}

`public sealed class OrEvent`

Forwards several source events into a locally owned notification.

> Dispose the composition to detach its sources; disposing one listener does not detach other listeners.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `OrEvent()` | — |
| Method | `IDisposable Register(Action onEvent)` | Inherited documentation. |
| Method | `OrEvent Or(IEvent source)` | Attach another source, whose subscription is owned by this composition. Returns: This composition. |
| Method | `void Dispose()` | Detach source subscriptions once. |
| Method | `void UnRegister(Action onEvent)` | Detach a local listener without changing upstream ownership. |

### `PriorityEvent<T>` {#type-gframework-core-events-priorityevent-1}

`public sealed class PriorityEvent<T>`

A local priority notification using the same snapshot and propagation rules as EventBus.

> Subscriptions own their registrations; callbacks run synchronously on the triggering thread.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PriorityEvent()` | — |
| Method | `IDisposable Register(Action<T> onEvent, int priority)` | Subscribe at the given priority; equal priorities retain insertion order across callback kinds. Returns: An idempotent token for this registration. |
| Method | `IDisposable RegisterWithContext(Action<EventContext<T>> onEvent, int priority)` | Subscribe with a publication-local handled context. Returns: An idempotent token for this registration. |
| Method | `int GetListenerCount()` | Count currently attached local registrations. Returns: The listener count. |
| Method | `void Trigger(T value, EventPropagation propagation)` | Publish synchronously with an independent snapshot and handled flag. |
| Method | `void UnRegister(Action<T> onEvent)` | Detach ordinary callback registrations matching the supplied delegate. |
| Method | `void UnRegisterContext(Action<EventContext<T>> onEvent)` | Detach context callback registrations matching the supplied delegate. |

### `Subscription` {#type-gframework-core-events-subscription}

`public sealed class Subscription`

A subscription whose cancellation runs at most once, including concurrent disposal.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Subscription(Action unsubscribe)` | A subscription whose cancellation runs at most once, including concurrent disposal. |
| Method | `void Dispose()` | Detach this registration. Repeated calls have no effect. |

### `SubscriptionScope` {#type-gframework-core-events-subscriptionscope}

`public sealed class SubscriptionScope`

Owns tokens and detaches them in reverse registration order.

> Adding after disposal immediately disposes the token. Cleanup executes outside the lock.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SubscriptionScope()` | — |
| Method | `void Add(IDisposable subscription)` | Transfer a token into this scope. |
| Method | `void Dispose()` | Detach once, attempting every cleanup even if one fails. |

### `WeakEvent<T>` {#type-gframework-core-events-weakevent-1}

`public sealed class WeakEvent<T>`

A standalone synchronous event retaining instance targets weakly.

> A live target continues receiving notifications even if its temporary delegate is collected. Holding a token does not keep an instance target alive. Static callbacks remain until explicitly detached.
> When `RuntimeFeature.IsDynamicCodeSupported` is `true`, instance registrations build and cache an open invoker (`Action<object, T>`) once during `WeakEvent<T>.Register(Action<T>)`, and `WeakEvent<T>.Trigger(T)` reuses pooled or stack-local snapshot storage so steady-state publication allocates zero bytes per listener. When dynamic code is unavailable (such as NativeAOT) or an open invoker cannot be created for the target method, `WeakEvent<T>.Trigger(T)` falls back to binding `MethodInfo.CreateDelegate<Action<T>>(target)` directly without dynamic generic instantiation.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WeakEvent(EventStatistics? statistics)` | A standalone synchronous event retaining instance targets weakly. |
| Property | `EventStatistics? Statistics { get; }` | Optional local statistics, keyed by the notification type name. |
| Method | `IDisposable Register(Action<T> handler)` | Register a weak instance target or a strongly held static callback. Returns: An idempotent token which does not root instance targets. |
| Method | `void Cleanup()` | Remove registrations whose instance targets have been collected. |
| Method | `void Trigger(T value)` | Publish to a live snapshot on the current thread; observer errors propagate. |
| Method | `void UnRegister(Action<T> handler)` | Detach matching callbacks and prune expired instance targets. |

## `GFramework.Core.Events.Filters` {#ns-gframework-core-events-filters}

### `PredicateEventFilter<T>` {#type-gframework-core-events-filters-predicateeventfilter-1}

`public sealed class PredicateEventFilter<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PredicateEventFilter(Func<T, bool> predicate)` | — |
| Method | `bool ShouldFilter(T eventData)` | Inherited documentation. |

### `SamplingEventFilter<T>` {#type-gframework-core-events-filters-samplingeventfilter-1}

`public sealed class SamplingEventFilter<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SamplingEventFilter(double samplingRate)` | — |
| Method | `bool ShouldFilter(T eventData)` | Inherited documentation. |

## `GFramework.Core.Extensions` {#ns-gframework-core-extensions}

### `ArrayExtensions` {#type-gframework-core-extensions-arrayextensions}

`public static class ArrayExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool IsInBounds<T>(T[,] array, int x, int y)` | — |
| Method | `bool TryGet<T>(T[,] array, int x, int y, out T value)` | — |
| Method | `IEnumerable<ValueTuple<int, int, T>> Enumerate<T>(T[,] array)` | — |
| Method | `IEnumerable<ValueTuple<int, int>> GetNeighbors4<T>(T[,] array, int x, int y)` | — |
| Method | `IEnumerable<ValueTuple<int, int>> GetNeighbors8<T>(T[,] array, int x, int y)` | — |
| Method | `int Height<T>(T[,] array)` | — |
| Method | `int Width<T>(T[,] array)` | — |
| Method | `T GetOr<T>(T[,] array, int x, int y, T fallback)` | — |
| Method | `T? GetOrDefault<T>(T[,] array, int x, int y)` | — |

### `ArrayPoolExtensions` {#type-gframework-core-extensions-arraypoolextensions}

`public static class ArrayPoolExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ArrayPoolExtensions.ScopedArray<T> GetScoped<T>(ArrayPool<T> pool, int minimumLength, bool clearOnReturn)` | — |
| Method | `T[] RentArray<T>(ArrayPool<T> pool, int minimumLength)` | — |
| Method | `void ReturnArray<T>(ArrayPool<T> pool, T[] array, bool clearArray)` | — |

### `ArrayPoolExtensions.ScopedArray<T>` {#type-gframework-core-extensions-arraypoolextensions-scopedarray-1}

`public ref struct ArrayPoolExtensions.ScopedArray<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `int Length { get; }` | — |
| Property | `ref T this[int index] { get; }` | — |
| Property | `T[] Array { get; }` | — |
| Method | `Span<T> AsSpan()` | — |
| Method | `Span<T> AsSpan(int start, int length)` | — |
| Method | `void Dispose()` | — |

### `AsyncExtensions` {#type-gframework-core-extensions-asyncextensions}

`public static class AsyncExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task WithTimeoutAsync(Func<CancellationToken, Task> taskFactory, TimeSpan timeout, CancellationToken cancellationToken)` | — |
| Method | `Task<T> WithFallbackAsync<T>(Task<T> task, Func<Exception, T> fallback)` | — |
| Method | `Task<T> WithFallbackAsync<T>(Task<T> task, Func<Exception, T> fallback, CancellationToken cancellationToken)` | — |
| Method | `Task<T> WithTimeoutAsync<T>(Func<CancellationToken, Task<T>> taskFactory, TimeSpan timeout, CancellationToken cancellationToken)` | — |

### `CollectionExtensions` {#type-gframework-core-extensions-collectionextensions}

`public static class CollectionExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool IsNullOrEmpty<T>(IEnumerable<T>? source)` | — |
| Method | `Dictionary<TKey, TValue> ToDictionarySafe<T, TKey, TValue>(IEnumerable<T> source, Func<T, TKey> keySelector, Func<T, TValue> valueSelector)` | — |
| Method | `IEnumerable<T> WhereNotNull<T>(IEnumerable<T?> source)` | — |
| Method | `void ForEach<T>(IEnumerable<T> source, Action<T> action)` | — |

### `GuardExtensions` {#type-gframework-core-extensions-guardextensions}

`public static class GuardExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IEnumerable<T> ThrowIfEmpty<T>(IEnumerable<T>? source, string? paramName)` | — |
| Method | `string ThrowIfNullOrEmpty(string? value, string? paramName)` | — |
| Method | `string ThrowIfNullOrWhiteSpace(string? value, string? paramName)` | — |
| Method | `T ThrowIfNull<T>(T? value, string? paramName)` | — |

### `NumericDisplayExtensions` {#type-gframework-core-extensions-numericdisplayextensions}

`public static class NumericDisplayExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string ToCompactString<T>(T value, int maxDecimalPlaces, IFormatProvider? formatProvider)` | — |
| Method | `string ToDisplayString<T>(T value, NumericFormatOptions? options)` | — |

### `NumericExtensions` {#type-gframework-core-extensions-numericextensions}

`public static class NumericExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool Between<T>(T value, T min, T max, bool inclusive)` | — |
| Method | `float InverseLerp(float value, float from, float to)` | — |
| Method | `float Lerp(float from, float to, float t)` | — |

### `ObjectExtensions` {#type-gframework-core-extensions-objectextensions}

`public static class ObjectExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool IfType<T>(object obj, Action<T> action)` | — |
| Method | `bool IfType<T>(object obj, Func<T, bool> predicate, Action<T> action)` | — |
| Method | `T? As<T>(object obj)` | — |
| Method | `TResult? IfType<T, TResult>(object obj, Func<T, TResult> func)` | — |
| Method | `void IfType<T>(object obj, Action<T> whenMatch, Action<object>? whenNotMatch)` | — |
| Method | `void SwitchType(object obj, params ValueTuple<Type, Action<object>>[] handlers)` | — |

### `OrEventExtensions` {#type-gframework-core-extensions-oreventextensions}

`public static class OrEventExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `OrEvent Or(IEvent self, IEvent e)` | — |

### `SpanExtensions` {#type-gframework-core-extensions-spanextensions}

`public static class SpanExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool TryParseValue<T>(ReadOnlySpan<char> span, out T? result)` | — |
| Method | `int CountOccurrences<T>(ReadOnlySpan<T> span, T value)` | — |

### `StoreEventBusExtensions` {#type-gframework-core-extensions-storeeventbusextensions}

`public static class StoreEventBusExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IDisposable BridgeDispatchesToEventBus<TState>(Store<TState> store, IEventBus eventBus)` | — |
| Method | `IDisposable BridgeStateChangesToEventBus<TState>(IReadonlyStore<TState> store, IEventBus eventBus)` | — |
| Method | `IDisposable BridgeToEventBus<TState>(Store<TState> store, IEventBus eventBus, bool publishDispatches, bool publishStateChanges)` | — |

### `StoreExtensions` {#type-gframework-core-extensions-storeextensions}

`public static class StoreExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IReadonlyBindableProperty<TSelected> ToBindableProperty<TState, TSelected>(IReadonlyStore<TState> store, Func<TState, TSelected> selector, IEqualityComparer<TSelected>? comparer)` | — |
| Method | `StoreSelection<TState, TSelected> Select<TState, TSelected>(IReadonlyStore<TState> store, Func<TState, TSelected> selector)` | — |
| Method | `StoreSelection<TState, TSelected> Select<TState, TSelected>(IReadonlyStore<TState> store, Func<TState, TSelected> selector, IEqualityComparer<TSelected>? comparer)` | — |
| Method | `StoreSelection<TState, TSelected> Select<TState, TSelected>(IReadonlyStore<TState> store, IStateSelector<TState, TSelected> selector, IEqualityComparer<TSelected>? comparer)` | — |

### `StringExtensions` {#type-gframework-core-extensions-stringextensions}

`public static class StringExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string Join(IEnumerable<string> values, string separator)` | — |
| Method | `string Truncate(string str, int maxLength, string suffix)` | — |
| Method | `string? NullIfEmpty(string? str)` | — |

## `GFramework.Core.Functional` {#ns-gframework-core-functional}

### `Option<T>` {#type-gframework-core-functional-option-1}

`public readonly struct Option<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsNone { get; }` | — |
| Property | `bool IsSome { get; }` | — |
| Property | `Option<T> None { get; }` | — |
| Method | `bool Equals(object? obj)` | — |
| Method | `bool Equals(Option<T> other)` | — |
| Method | `bool operator !=(Option<T> left, Option<T> right)` | — |
| Method | `bool operator ==(Option<T> left, Option<T> right)` | — |
| Method | `IEnumerable<T> ToEnumerable()` | — |
| Method | `implicit operator Option<T>(T value)` | — |
| Method | `int GetHashCode()` | — |
| Method | `Option<T> Filter(Func<T, bool> predicate)` | — |
| Method | `Option<T> Some(T value)` | — |
| Method | `Option<TResult> Bind<TResult>(Func<T, Option<TResult>> binder)` | — |
| Method | `Option<TResult> Map<TResult>(Func<T, TResult> mapper)` | — |
| Method | `Result<T> ToResult(string errorMessage)` | — |
| Method | `string ToString()` | — |
| Method | `T GetOrElse(Func<T> factory)` | — |
| Method | `T GetOrElse(T defaultValue)` | — |
| Method | `TResult Match<TResult>(Func<T, TResult> some, Func<TResult> none)` | — |
| Method | `void Match(Action<T> some, Action none)` | — |

### `Result` {#type-gframework-core-functional-result}

`public readonly struct Result`

Represents success without a value, or a failure carrying an exception.

> The default value is a failure with a shared uninitialized-result error. Mapping and binding propagate delegate exceptions; only explicit Try methods capture ordinary exceptions. Cancellation is never captured.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsFailure { get; }` | Gets whether the operation failed, including an uninitialized default value. |
| Property | `bool IsSuccess { get; }` | Gets whether the operation succeeded. |
| Property | `Exception Error { get; }` | Gets the failure cause; access on a successful result throws. |
| Method | `bool Equals(object? obj)` | Inherited documentation. |
| Method | `bool Equals(Result other)` | Compares successful status, or failure type and ordinal message. Returns: Whether both results have the same value semantics. |
| Method | `bool operator !=(Result left, Result right)` | Compares result values for inequality. |
| Method | `bool operator ==(Result left, Result right)` | Compares result values for equality. |
| Method | `int GetHashCode()` | Inherited documentation. |
| Method | `Result Failure(Exception error)` | Constructs a failure without losing its exception identity. Returns: A failed result. |
| Method | `Result Failure(string message)` | Constructs a failure describing an invalid operation. Returns: A failed result. |
| Method | `Result Success()` | Constructs an explicit successful result. Returns: A successful result. |
| Method | `Result Try(Action action)` | Explicitly captures ordinary action exceptions; cancellation continues as cancellation. Returns: Success or the captured failure. |
| Method | `Result<T> Bind<T>(Func<Result<T>> binder)` | Chains a result-returning operation without capturing delegate exceptions. Returns: The continuation result or the original failure. |
| Method | `Result<T> Map<T>(Func<T> mapper)` | Maps success to a value; the delegate is not invoked for failure. Returns: The mapped result or the original failure. |
| Method | `Result<T> ToResult<T>(T value)` | Adds a value to a success while preserving an existing failure. Returns: A typed result. |
| Method | `string ToString()` | Inherited documentation. |
| Method | `Task<Result> TryAsync(Func<Task> action)` | Explicitly captures an asynchronous operation's ordinary exceptions while preserving cancellation. Returns: Success or the captured failure. |
| Method | `TResult Match<TResult>(Func<TResult> onSuccess, Func<Exception, TResult> onFailure)` | Chooses the successful or failed branch; branch exceptions propagate to the caller. Returns: The selected branch result. |

### `Result<T>` {#type-gframework-core-functional-result-1}

`public readonly struct Result<T>`

Represents an explicit successful value or a failure carrying its original exception.

> Default is a failure, never an additional Bottom state. Map and Bind propagate delegate exceptions; explicit Try/TryAsync capture ordinary exceptions while cancellation propagates. Failures compare by exception type and ordinal message, without imposing an arbitrary order on results.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsFailure { get; }` | Gets whether the result is failed, including an uninitialized default value. |
| Property | `bool IsSuccess { get; }` | Gets whether a successful value is present. |
| Property | `Exception Error { get; }` | Gets the failure cause; successful results reject error access. |
| Method | `bool Equals(object? obj)` | Inherited documentation. |
| Method | `bool Equals(Result<T> other)` | Compares successful values, or failure type and ordinal message. Returns: Whether both results have the same value semantics. |
| Method | `bool operator !=(Result<T> left, Result<T> right)` | Compares result values for inequality. |
| Method | `bool operator ==(Result<T> left, Result<T> right)` | Compares result values for equality. |
| Method | `implicit operator Result<T>(T value)` | Converts a value to a success, including a value whose type is Exception. |
| Method | `int GetHashCode()` | Inherited documentation. |
| Method | `Result<T> Failure(Exception error)` | Constructs a failure while preserving exception identity. Returns: A failed result. |
| Method | `Result<T> Failure(string message)` | Constructs a failure describing an invalid operation. Returns: A failed result. |
| Method | `Result<T> Success(T value)` | Constructs a success; the value may be null when T permits it. Returns: A successful result. |
| Method | `Result<T> Try(Func<T> function)` | Explicitly captures ordinary function exceptions; cancellation propagates. Returns: Its successful value or captured failure. |
| Method | `Result<TResult> Bind<TResult>(Func<T, Result<TResult>> binder)` | Chains a result-returning continuation without capturing its exceptions. Returns: The continuation result or original failure. |
| Method | `Result<TResult> Map<TResult>(Func<T, TResult> mapper)` | Maps the successful value without capturing mapper exceptions. Returns: The mapped success or original failure. |
| Method | `string ToString()` | Inherited documentation. |
| Method | `T IfFail(Func<Exception, T> fallback)` | Returns the successful value or derives a fallback from its failure. Returns: The successful value or fallback. |
| Method | `T IfFail(T defaultValue)` | Returns the successful value or an explicit fallback. Returns: The successful value or fallback. |
| Method | `Task<Result<T>> TryAsync(Func<Task<T>> function)` | Explicitly captures ordinary asynchronous function exceptions; cancellation propagates. Returns: Its successful value or captured failure. |
| Method | `Task<Result<TResult>> BindAsync<TResult>(Func<T, Task<Result<TResult>>> binder)` | Chains asynchronously with the same exception propagation as synchronous Bind. Returns: The continuation result or original failure. |
| Method | `Task<Result<TResult>> MapAsync<TResult>(Func<T, Task<TResult>> mapper)` | Maps asynchronously with the same exception propagation as synchronous Map. Returns: The mapped success or original failure. |
| Method | `TResult Match<TResult>(Func<T, TResult> succ, Func<Exception, TResult> fail)` | Chooses one branch, with default results always selecting failure. Returns: The selected branch result. |
| Method | `void IfFail(Action<Exception> action)` | Observes any failure, including a default result. |
| Method | `void IfSucc(Action<T> action)` | Observes a successful value. |
| Method | `void Match(Action<T> succ, Action<Exception> fail)` | Executes one branch; delegate exceptions propagate. |

### `ResultExtensions` {#type-gframework-core-functional-resultextensions}

`public static class ResultExtensions`

Aggregates, validates and observes result values without hiding exceptions from application delegates.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Result<List<T>> Combine<T>(IEnumerable<Result<T>> results)` | Combines successful values in enumeration order and returns the first failure, including defaults. Returns: The accumulated values, or the first failure. |
| Method | `Result<T> Ensure<T>(Result<T> result, Func<T, bool> predicate, Func<T, Exception> exceptionFactory)` | Checks a successful value; predicate and error-factory exceptions propagate. Returns: The original value or a failed validation. |
| Method | `Result<T> Ensure<T>(Result<T> result, Func<T, bool> predicate, string errorMessage)` | Checks a successful value without changing an existing failure. Returns: The original value or a failed validation. |
| Method | `Result<T> OnFailure<T>(Result<T> result, Action<Exception> action)` | Observes a failure, including a default result, and returns the same result. Returns: The original result. |
| Method | `Result<T> OnSuccess<T>(Result<T> result, Action<T> action)` | Observes a success and returns the same result for composition. Returns: The original result. |
| Method | `Result<T> ToResult<T>(T? value, string errorMessage)` | Converts a present nullable value to success and null to an explicit failure. Returns: A successful value or failure. |
| Method | `Result<T> ToResult<T>(T? value, string errorMessage)` | Converts a nonnull reference to success and null to an explicit failure. Returns: A successful reference or failure. |
| Method | `T? ToNullable<T>(Result<T> result)` | Converts a successful value type to a nullable value and a failure to null. Returns: The successful value, or null. |

## `GFramework.Core.Functional.Async` {#ns-gframework-core-functional-async}

### `AsyncFunctionalExtensions` {#type-gframework-core-functional-async-asyncfunctionalextensions}

`public static class AsyncFunctionalExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task<Result<T>> TryAsync<T>(Func<Task<T>> func)` | — |
| Method | `Task<T> WithRetryAsync<T>(Func<Task<T>> taskFactory, int maxRetries, TimeSpan delay, Func<Exception, bool>? shouldRetry, bool throwOriginal)` | — |

## `GFramework.Core.Functional.Control` {#ns-gframework-core-functional-control}

### `ControlExtensions` {#type-gframework-core-functional-control-controlextensions}

`public static class ControlExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `TResult Retry<TResult>(Func<TResult> func, int maxRetries, int delayMilliseconds)` | — |
| Method | `TSource RepeatUntil<TSource>(TSource value, Func<TSource, TSource> func, Func<TSource, bool> predicate, int maxIterations)` | — |
| Method | `TSource When<TSource>(TSource value, Func<TSource, bool> predicate, Action<TSource> action)` | — |
| Method | `TSource? TakeIf<TSource>(TSource value, Func<TSource, bool> predicate)` | — |
| Method | `TSource? TakeIfValue<TSource>(TSource value, Func<TSource, bool> predicate)` | — |
| Method | `TSource? TakeUnless<TSource>(TSource value, Func<TSource, bool> predicate)` | — |
| Method | `TSource? TakeUnlessValue<TSource>(TSource value, Func<TSource, bool> predicate)` | — |

## `GFramework.Core.Functional.Functions` {#ns-gframework-core-functional-functions}

### `FunctionExtensions` {#type-gframework-core-functional-functions-functionextensions}

`public static class FunctionExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Func<T, TResult> AndThen<T, TIntermediate, TResult>(Func<T, TIntermediate> f, Func<TIntermediate, TResult> g)` | — |
| Method | `Func<T, TResult> Compose<T, TIntermediate, TResult>(Func<TIntermediate, TResult> f, Func<T, TIntermediate> g)` | — |
| Method | `Func<T1, Func<T2, Func<T3, TResult>>> Curry<T1, T2, T3, TResult>(Func<T1, T2, T3, TResult> func)` | — |
| Method | `Func<T1, Func<T2, TResult>> Curry<T1, T2, TResult>(Func<T1, T2, TResult> func)` | — |
| Method | `Func<T1, T2, TResult> Uncurry<T1, T2, TResult>(Func<T1, Func<T2, TResult>> func)` | — |
| Method | `Func<T2, TResult> Partial<T1, T2, TResult>(Func<T1, T2, TResult> func, T1 firstArg)` | — |
| Method | `Func<TResult> Once<TResult>(Func<TResult> func)` | — |
| Method | `Func<TSource, TResult> MemoizeUnbounded<TSource, TResult>(Func<TSource, TResult> func)` | — |
| Method | `Lazy<TResult> Defer<TResult>(Func<TResult> func)` | — |
| Method | `Result<TResult> Try<TSource, TResult>(TSource value, Func<TSource, TResult> func)` | Executes a value transformation and captures ordinary exceptions in a Result; cancellation propagates. |
| Method | `T Repeat<T>(T value, int times, Func<T, T> func)` | — |

## `GFramework.Core.Functional.Pipe` {#ns-gframework-core-functional-pipe}

### `PipeExtensions` {#type-gframework-core-functional-pipe-pipeextensions}

`public static class PipeExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `T Also<T>(T value, Action<T> action)` | — |
| Method | `T Tap<T>(T value, Action<T> action)` | — |
| Method | `TResult Let<TSource, TResult>(TSource value, Func<TSource, TResult> transform)` | — |
| Method | `TResult Pipe<TSource, TResult>(TSource value, Func<TSource, TResult> func)` | — |
| Method | `TResult PipeIf<TSource, TResult>(TSource value, Func<TSource, bool> predicate, Func<TSource, TResult> ifTrue, Func<TSource, TResult> ifFalse)` | — |

## `GFramework.Core.Localization` {#ns-gframework-core-localization}

### `Bcp47LocaleFallbackChain` {#type-gframework-core-localization-bcp47localefallbackchain}

`public static class Bcp47LocaleFallbackChain`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IReadOnlyList<string> Build(string locale, string? fallbackLocale)` | — |

### `CldrPluralRuleResolver` {#type-gframework-core-localization-cldrpluralruleresolver}

`public sealed class CldrPluralRuleResolver`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CldrPluralRuleResolver()` | — |
| Property | `CldrPluralRuleResolver Default { get; }` | — |
| Method | `LocalizationPluralCategory Resolve(CultureInfo culture, decimal count)` | Inherited documentation. |
| Method | `LocalizationPluralCategory Resolve(CultureInfo culture, long count)` | Inherited documentation. |

### `FileLocalizationTableSource` {#type-gframework-core-localization-filelocalizationtablesource}

`public sealed class FileLocalizationTableSource`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FileLocalizationTableSource(string rootPath)` | — |
| Property | `string RootPath { get; }` | — |
| Method | `IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LoadLocaleTables(string locale)` | Inherited documentation. |
| Method | `IReadOnlyList<string> GetAvailableLocales()` | Inherited documentation. |

### `InMemoryLocalizationTableSource` {#type-gframework-core-localization-inmemorylocalizationtablesource}

`public sealed class InMemoryLocalizationTableSource`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InMemoryLocalizationTableSource()` | — |
| Method | `bool RemoveLocale(string locale)` | — |
| Method | `InMemoryLocalizationTableSource AddTable(string locale, string tableName, IReadOnlyDictionary<string, string> entries)` | — |
| Method | `InMemoryLocalizationTableSource SetEntry(string locale, string tableName, string key, string value)` | — |
| Method | `IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LoadLocaleTables(string locale)` | Inherited documentation. |
| Method | `IReadOnlyList<string> GetAvailableLocales()` | Inherited documentation. |

### `JsonLocalizationTableSource` {#type-gframework-core-localization-jsonlocalizationtablesource}

`public sealed class JsonLocalizationTableSource`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `JsonLocalizationTableSource()` | — |
| Method | `IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LoadLocaleTables(string locale)` | Inherited documentation. |
| Method | `IReadOnlyList<string> GetAvailableLocales()` | Inherited documentation. |
| Method | `JsonLocalizationTableSource AddTableJson(string locale, string tableName, string json)` | — |

### `LocalizationManager` {#type-gframework-core-localization-localizationmanager}

`public class LocalizationManager`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationManager(LocalizationConfig? config)` | — |
| Constructor | `LocalizationManager(LocalizationConfig? config, ILocalizationTableSource tableSource, IPluralRuleResolver? pluralRuleResolver)` | — |
| Property | `CultureInfo CurrentCulture { get; }` | Inherited documentation. |
| Property | `IPluralRuleResolver PluralRuleResolver { get; }` | — |
| Property | `IReadOnlyList<string> AvailableLocales { get; }` | Inherited documentation. |
| Property | `string CurrentLocale { get; }` | Inherited documentation. |
| Method | `bool SetLocale(string? locale)` | Inherited documentation. |
| Method | `bool TryGet(string key, out string text)` | Inherited documentation. |
| Method | `bool TryGetText(string table, string key, out string text)` | Inherited documentation. |
| Method | `ILocalizationFormatter? GetFormatter(string name)` | Inherited documentation. |
| Method | `ILocalizationString GetString(string table, string key)` | Inherited documentation. |
| Method | `ILocalizationTable GetTable(string tableName)` | Inherited documentation. |
| Method | `LocalizationManager FromSource(ILocalizationTableSource tableSource, LocalizationConfig? config, IPluralRuleResolver? pluralRuleResolver)` | — |
| Method | `LocalizationPluralCategory ResolvePluralCategory(decimal count)` | — |
| Method | `LocalizationPluralCategory ResolvePluralCategory(long count)` | — |
| Method | `string Get(LocalizedMessage? message)` | Inherited documentation. |
| Method | `string Get(string? key, params object?[] arguments)` | Inherited documentation. |
| Method | `string GetPlural(IReadOnlyDictionary<LocalizationPluralCategory, string> categoryKeys, long count, params object?[] arguments)` | — |
| Method | `string GetPlural(string keyBase, long count, params object?[] arguments)` | — |
| Method | `string GetPlural(string singularKey, string pluralKey, long count, params object?[] arguments)` | Inherited documentation. |
| Method | `string GetText(string table, string key)` | Inherited documentation. |
| Method | `string NormalizeLocale(string? locale)` | Inherited documentation. |
| Method | `string SelectPluralKey(string singularKey, string pluralKey, long count, CultureInfo culture)` | — |
| Method | `void Destroy()` | Inherited documentation. |
| Method | `void Initialize()` | Inherited documentation. |
| Method | `void RegisterFormatter(string name, ILocalizationFormatter formatter)` | Inherited documentation. |
| Method | `void Reload()` | — |
| Event | `event EventHandler<LocaleChangedEventArgs>? LocaleChanged` | Inherited documentation. |

### `LocalizationString` {#type-gframework-core-localization-localizationstring}

`public class LocalizationString`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationString(ITableLocalizationService manager, string table, string key)` | — |
| Property | `string Key { get; }` | Inherited documentation. |
| Property | `string Table { get; }` | Inherited documentation. |
| Method | `bool Exists()` | — |
| Method | `ILocalizationString WithVariable(string name, object value)` | — |
| Method | `ILocalizationString WithVariables(params ValueTuple<string, object>[] variables)` | — |
| Method | `string Format()` | — |
| Method | `string GetRaw()` | — |

### `LocalizationTable` {#type-gframework-core-localization-localizationtable}

`public class LocalizationTable`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationTable(string name, string language, IReadOnlyDictionary<string, string> data, ILocalizationTable? fallback)` | — |
| Property | `ILocalizationTable? Fallback { get; }` | — |
| Property | `string Language { get; }` | — |
| Property | `string Name { get; }` | — |
| Method | `bool ContainsKey(string key)` | — |
| Method | `IEnumerable<string> GetKeys()` | — |
| Method | `string GetRawText(string key)` | — |
| Method | `void Merge(IReadOnlyDictionary<string, string> overrides)` | — |

## `GFramework.Core.Localization.Formatters` {#ns-gframework-core-localization-formatters}

### `CompactNumberLocalizationFormatter` {#type-gframework-core-localization-formatters-compactnumberlocalizationformatter}

`public sealed class CompactNumberLocalizationFormatter`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CompactNumberLocalizationFormatter()` | — |
| Property | `string Name { get; }` | — |
| Method | `bool TryFormat(string format, object value, IFormatProvider? provider, out string result)` | — |

### `ConditionalFormatter` {#type-gframework-core-localization-formatters-conditionalformatter}

`public class ConditionalFormatter`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ConditionalFormatter()` | — |
| Property | `string Name { get; }` | Inherited documentation. |
| Method | `bool TryFormat(string format, object value, IFormatProvider? provider, out string result)` | Inherited documentation. |

### `PluralFormatter` {#type-gframework-core-localization-formatters-pluralformatter}

`public class PluralFormatter`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PluralFormatter(IPluralRuleResolver? pluralRuleResolver)` | — |
| Property | `string Name { get; }` | Inherited documentation. |
| Method | `bool TryFormat(string format, object value, IFormatProvider? provider, out string result)` | Inherited documentation. |

## `GFramework.Core.Logging` {#ns-gframework-core-logging}

### `AppenderConfiguration` {#type-gframework-core-logging-appenderconfiguration}

`public sealed class AppenderConfiguration`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AppenderConfiguration()` | — |
| Property | `AppenderConfiguration? InnerAppender { get; set; }` | — |
| Property | `bool UseColors { get; set; }` | — |
| Property | `FilterConfiguration? Filter { get; set; }` | — |
| Property | `int BufferSize { get; set; }` | — |
| Property | `int MaxFileCount { get; set; }` | — |
| Property | `long MaxFileSize { get; set; }` | — |
| Property | `string Formatter { get; set; }` | — |
| Property | `string Type { get; set; }` | — |
| Property | `string? FilePath { get; set; }` | — |

### `AppenderLoggerProvider` {#type-gframework-core-logging-appenderloggerprovider}

`public sealed class AppenderLoggerProvider`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AppenderLoggerProvider(IEnumerable<ILogAppender> appenders)` | — |
| Method | `ILogger CreateLogger(string categoryName)` | Inherited documentation. |
| Method | `void Dispose()` | — |

### `FilterConfiguration` {#type-gframework-core-logging-filterconfiguration}

`public sealed class FilterConfiguration`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FilterConfiguration()` | — |
| Property | `List<FilterConfiguration>? Filters { get; set; }` | — |
| Property | `List<string>? Namespaces { get; set; }` | — |
| Property | `LogLevel? MinLevel { get; set; }` | — |
| Property | `string Type { get; set; }` | — |

### `LoggingConfiguration` {#type-gframework-core-logging-loggingconfiguration}

`public sealed class LoggingConfiguration`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LoggingConfiguration()` | — |
| Property | `Dictionary<string, LogLevel> LoggerLevels { get; set; }` | — |
| Property | `List<AppenderConfiguration> Appenders { get; set; }` | — |
| Property | `LogLevel MinLevel { get; set; }` | — |

### `LoggingConfigurationLoader` {#type-gframework-core-logging-loggingconfigurationloader}

`public static class LoggingConfigurationLoader`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ILoggerFactory CreateFactory(LoggingConfiguration config)` | — |
| Method | `LoggingConfiguration LoadFromJson(string filePath)` | — |
| Method | `LoggingConfiguration LoadFromJsonString(string json)` | — |

## `GFramework.Core.Logging.Appenders` {#ns-gframework-core-logging-appenders}

### `AsyncLogAppender` {#type-gframework-core-logging-appenders-asynclogappender}

`public sealed class AsyncLogAppender`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AsyncLogAppender(ILogAppender innerAppender, int bufferSize, Action<Exception>? processingErrorHandler)` | — |
| Property | `bool IsCompleted { get; }` | — |
| Property | `int PendingCount { get; }` | — |
| Property | `long DroppedCount { get; }` | — |
| Method | `bool Flush(TimeSpan? timeout)` | — |
| Method | `ValueTask DisposeAsync()` | — |
| Method | `void Append(LogEntry entry)` | — |
| Method | `void Dispose()` | — |
| Event | `event EventHandler<AsyncLogFlushCompletedEventArgs>? OnFlushCompleted` | — |

### `ConsoleAppender` {#type-gframework-core-logging-appenders-consoleappender}

`public sealed class ConsoleAppender`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ConsoleAppender(ILogFormatter formatter, TextWriter? writer, bool useColors, ILogFilter? filter)` | — |
| Method | `void Append(LogEntry entry)` | — |
| Method | `void Dispose()` | — |
| Method | `void Flush()` | — |

### `FileAppender` {#type-gframework-core-logging-appenders-fileappender}

`public sealed class FileAppender`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FileAppender(string filePath, ILogFormatter? formatter, ILogFilter? filter)` | — |
| Method | `void Append(LogEntry entry)` | — |
| Method | `void Dispose()` | — |
| Method | `void Flush()` | — |

### `RollingFileAppender` {#type-gframework-core-logging-appenders-rollingfileappender}

`public sealed class RollingFileAppender`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RollingFileAppender(string baseFilePath, long maxFileSize, int maxFileCount, ILogFormatter? formatter, ILogFilter? filter)` | — |
| Method | `void Append(LogEntry entry)` | — |
| Method | `void Dispose()` | — |
| Method | `void Flush()` | — |

### `StatisticsAppender` {#type-gframework-core-logging-appenders-statisticsappender}

`public sealed class StatisticsAppender`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatisticsAppender(ITimeProvider? timeProvider)` | — |
| Property | `DateTime StartTime { get; }` | — |
| Property | `double ErrorRate { get; }` | — |
| Property | `long ErrorCount { get; }` | — |
| Property | `long TotalCount { get; }` | — |
| Property | `TimeSpan Uptime { get; }` | — |
| Method | `IReadOnlyDictionary<LogLevel, long> GetLevelCounts()` | — |
| Method | `IReadOnlyDictionary<string, long> GetLoggerCounts()` | — |
| Method | `long GetCountByLevel(LogLevel level)` | — |
| Method | `long GetCountByLogger(string loggerName)` | — |
| Method | `string GenerateReport()` | — |
| Method | `void Append(LogEntry entry)` | — |
| Method | `void Dispose()` | — |
| Method | `void Flush()` | — |
| Method | `void Reset()` | — |

## `GFramework.Core.Logging.Filters` {#ns-gframework-core-logging-filters}

### `CompositeFilter` {#type-gframework-core-logging-filters-compositefilter}

`public sealed class CompositeFilter`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CompositeFilter(params ILogFilter[] filters)` | — |
| Method | `bool ShouldLog(LogEntry entry)` | — |

### `LogLevelFilter` {#type-gframework-core-logging-filters-loglevelfilter}

`public sealed class LogLevelFilter`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LogLevelFilter(LogLevel minLevel)` | — |
| Method | `bool ShouldLog(LogEntry entry)` | — |

### `NamespaceFilter` {#type-gframework-core-logging-filters-namespacefilter}

`public sealed class NamespaceFilter`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NamespaceFilter(params string[] allowedPrefixes)` | — |
| Method | `bool ShouldLog(LogEntry entry)` | — |

### `SamplingFilter` {#type-gframework-core-logging-filters-samplingfilter}

`public sealed class SamplingFilter`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SamplingFilter(int sampleRate, TimeSpan timeWindow, int maxLoggers, ITimeProvider? timeProvider)` | — |
| Method | `bool ShouldLog(LogEntry entry)` | — |
| Method | `void CleanupStaleStates(TimeSpan staleThreshold)` | — |

## `GFramework.Core.Logging.Formatters` {#ns-gframework-core-logging-formatters}

### `DefaultLogFormatter` {#type-gframework-core-logging-formatters-defaultlogformatter}

`public sealed class DefaultLogFormatter`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DefaultLogFormatter()` | — |
| Method | `string Format(LogEntry entry)` | — |

### `JsonLogFormatter` {#type-gframework-core-logging-formatters-jsonlogformatter}

`public sealed class JsonLogFormatter`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `JsonLogFormatter()` | — |
| Method | `string Format(LogEntry entry)` | — |

## `GFramework.Core.Pause` {#ns-gframework-core-pause}

### `PauseScope` {#type-gframework-core-pause-pausescope}

`public class PauseScope`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PauseScope(IPauseStackManager manager, string reason, PauseGroup group)` | — |
| Method | `void Dispose()` | — |
| Method | `void Dispose(bool disposing)` | — |

### `PauseStackManager` {#type-gframework-core-pause-pausestackmanager}

`public class PauseStackManager`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PauseStackManager(ILogger? logger)` | — |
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
| Method | `ValueTask DestroyAsync()` | Stops this manager and releases its synchronization resources once. Returns: The completed shutdown operation. |
| Method | `ValueTask DisposeAsync()` | — |
| Method | `void ClearAll()` | — |
| Method | `void ClearGroup(PauseGroup group)` | — |
| Method | `void RegisterHandler(IPauseHandler handler)` | — |
| Method | `void UnregisterHandler(IPauseHandler handler)` | — |
| Event | `event EventHandler<PauseStateChangedEventArgs>? OnPauseStateChanged` | — |

### `SharedPauseScope` {#type-gframework-core-pause-sharedpausescope}

`public sealed class SharedPauseScope`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SharedPauseScope(IPauseStackManager manager, string reason, PauseGroup group)` | — |
| Method | `void Dispose()` | — |

## `GFramework.Core.Pool` {#ns-gframework-core-pool}

### `AbstractObjectPoolSystem<TKey, TObject>` {#type-gframework-core-pool-abstractobjectpoolsystem-2}

`public abstract class AbstractObjectPoolSystem<TKey, TObject>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AbstractObjectPoolSystem()` | — |
| Method | `int GetActiveCount(TKey key)` | — |
| Method | `int GetPoolSize(TKey key)` | — |
| Method | `PoolStatistics GetStatistics(TKey key)` | — |
| Method | `TObject Acquire(TKey key)` | — |
| Method | `TObject Create(TKey key)` | — |
| Method | `void Clear()` | — |
| Method | `void Destroy()` | — |
| Method | `void Initialize()` | Starts the optional object-pool participant. |
| Method | `void OnInit()` | Allows a pool to prepare game-specific state without requiring a framework role. |
| Method | `void Prewarm(TKey key, int count)` | — |
| Method | `void Release(TKey key, TObject obj)` | — |
| Method | `void SetMaxCapacity(TKey key, int maxCapacity)` | — |
| Field | `readonly IDictionary<TKey, AbstractObjectPoolSystem<TKey, TObject>.PoolInfo> Pools` | — |

### `AbstractObjectPoolSystem<TKey, TObject>.PoolInfo` {#type-gframework-core-pool-abstractobjectpoolsystem-2-poolinfo}

`protected class AbstractObjectPoolSystem<TKey, TObject>.PoolInfo`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PoolInfo()` | — |
| Property | `int ActiveCount { get; set; }` | — |
| Property | `int MaxCapacity { get; set; }` | — |
| Property | `int TotalAcquired { get; set; }` | — |
| Property | `int TotalCreated { get; set; }` | — |
| Property | `int TotalDestroyed { get; set; }` | — |
| Property | `int TotalReleased { get; set; }` | — |
| Property | `Stack<TObject> Stack { get; }` | — |

### `ObjectPool<T>` {#type-gframework-core-pool-objectpool-1}

`public sealed class ObjectPool<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ObjectPool(Func<T> createFunc, Action<T>? onGet, Action<T>? onRelease, Action<T>? onDestroy, int maxCapacity, bool threadSafe)` | — |
| Property | `bool IsThreadSafe { get; }` | — |
| Property | `int CountActive { get; }` | — |
| Property | `int CountAll { get; }` | — |
| Property | `int CountInactive { get; }` | — |
| Property | `int MaxCapacity { get; }` | — |
| Method | `PooledObject<T> Get(out T value)` | — |
| Method | `PooledObject<T> GetScoped()` | — |
| Method | `PoolStatistics GetStatistics()` | — |
| Method | `T Get()` | — |
| Method | `void Clear()` | — |
| Method | `void Dispose()` | — |
| Method | `void Prewarm(int count)` | — |
| Method | `void Release(T item)` | — |

### `PooledObject<T>` {#type-gframework-core-pool-pooledobject-1}

`public readonly struct PooledObject<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `T Value { get; }` | — |
| Method | `void Dispose()` | — |

### `StringBuilderPool` {#type-gframework-core-pool-stringbuilderpool}

`public static class StringBuilderPool`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `StringBuilder Rent(int capacity)` | — |
| Method | `StringBuilderPool.RentScope RentScoped(int capacity)` | — |
| Method | `StringBuilderPool.ScopedStringBuilder GetScoped(int capacity)` | — |
| Method | `void Return(StringBuilder builder)` | — |

### `StringBuilderPool.RentScope` {#type-gframework-core-pool-stringbuilderpool-rentscope}

`public readonly struct StringBuilderPool.RentScope`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `StringBuilder Value { get; }` | — |
| Method | `void Dispose()` | — |

### `StringBuilderPool.ScopedStringBuilder` {#type-gframework-core-pool-stringbuilderpool-scopedstringbuilder}

`public sealed class StringBuilderPool.ScopedStringBuilder`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `StringBuilder Value { get; }` | — |
| Method | `void Dispose()` | — |

## `GFramework.Core.Property` {#ns-gframework-core-property}

### `BindableProperty<T>` {#type-gframework-core-property-bindableproperty-1}

`public class BindableProperty<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `BindableProperty(T defaultValue, ILogger? observerLogger)` | — |
| Property | `T Value { get; set; }` | — |
| Method | `BindableProperty<T> WithComparer(Func<T, T, bool> comparer)` | — |
| Method | `IDisposable Register(Action<T> onValueChanged)` | — |
| Method | `IDisposable RegisterWithInitValue(Action<T> action)` | — |
| Method | `string ToString()` | — |
| Method | `T GetValue()` | — |
| Method | `void SetValue(T newValue)` | — |
| Method | `void SetValueWithoutEvent(T newValue)` | — |
| Method | `void UnRegister(Action<T> onValueChanged)` | — |
| Field | `T MValue` | — |

### `BindablePropertyUnRegister<T>` {#type-gframework-core-property-bindablepropertyunregister-1}

`public class BindablePropertyUnRegister<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `BindablePropertyUnRegister(BindableProperty<T> bindableProperty, Action<T> onValueChanged)` | — |
| Property | `Action<T>? OnValueChanged { get; set; }` | — |
| Property | `BindableProperty<T>? BindableProperty { get; set; }` | — |
| Method | `void Dispose()` | — |

## `GFramework.Core.Resource` {#ns-gframework-core-resource}

### `AutoReleaseStrategy` {#type-gframework-core-resource-autoreleasestrategy}

`public class AutoReleaseStrategy`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AutoReleaseStrategy()` | — |
| Method | `bool ShouldRelease(string path, int refCount)` | — |

### `ManualReleaseStrategy` {#type-gframework-core-resource-manualreleasestrategy}

`public class ManualReleaseStrategy`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ManualReleaseStrategy()` | — |
| Method | `bool ShouldRelease(string path, int refCount)` | — |

### `ResourceManager` {#type-gframework-core-resource-resourcemanager}

`public sealed class ResourceManager`

Owns one cache entry per resource type/path and issues independent leases on that ownership. Loading and releasing resources is delegated to externally owned loaders.

> The operation lock protects cache identities, pending acquisitions and lease counts. Loader callbacks run outside that lock. One shared load is retained even when individual waiters cancel. Closing waits for loads and releases already in progress, but does not wait for consumer-held leases: those remain valid and release their resource when disposed. Keep loader release capabilities alive until every lease is returned, including after shutdown completes. Prefer asynchronous acquisition and disposal whenever a loader can suspend.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ResourceManager()` | — |
| Property | `int LoadedResourceCount { get; }` | Inherited documentation. |
| Method | `bool IsLoaded<T>(string path)` | Inherited documentation. |
| Method | `bool Unload<T>(string path)` | Inherited documentation. |
| Method | `IResourceHandle<T> Acquire<T>(string path)` | Inherited documentation. |
| Method | `Task PreloadAsync<T>(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IResourceHandle<T>> AcquireAsync<T>(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `ValueTask DisposeAsync()` | Rejects new acquisitions, waits for shared loads and in-flight releases, and releases entries without leases. Repeated calls observe the same shutdown task; active leases remain valid until individually disposed. Returns: The shared shutdown operation. |
| Method | `void Dispose()` | Closes the manager synchronously when no load or release is pending. Use DisposeAsync otherwise, so a loader awaiting a host synchronization context is never blocked by synchronous shutdown. |
| Method | `void RegisterLoader<T>(IResourceLoader<T> loader)` | Inherited documentation. |
| Method | `void SetReleaseStrategy(IResourceReleaseStrategy strategy)` | Inherited documentation. |
| Method | `void UnloadAll()` | Inherited documentation. |
| Method | `void UnregisterLoader<T>()` | Inherited documentation. |

## `GFramework.Core.State` {#ns-gframework-core-state}

### `AsyncStateBase` {#type-gframework-core-state-asyncstatebase}

`public abstract class AsyncStateBase`

Optional asynchronous state convenience without context lookup or resource ownership.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AsyncStateBase()` | — |
| Method | `Task OnEnterAsync(IState? from, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task OnExitAsync(IState? to, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> CanTransitionToAsync(IState target, CancellationToken cancellationToken)` | Inherited documentation. |

### `StateBase` {#type-gframework-core-state-statebase}

`public abstract class StateBase`

Optional synchronous state convenience; dependencies belong in the subclass constructor.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StateBase()` | — |
| Method | `bool CanTransitionTo(IState target)` | Inherited documentation. |
| Method | `void OnEnter(IState? from)` | Inherited documentation. |
| Method | `void OnExit(IState? to)` | Inherited documentation. |

### `StateChangedEvent` {#type-gframework-core-state-statechangedevent}

`public sealed class StateChangedEvent`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StateChangedEvent()` | — |
| Property | `IState? NewState { get; init; }` | — |
| Property | `IState? OldState { get; init; }` | — |

### `StateMachine` {#type-gframework-core-state-statemachine}

`public class StateMachine`

A standalone state machine with serialized transitions, hierarchical states, typed payloads, queued transitions, explicit failures and bounded successful history.

> Construct states with their dependencies before registration. Callbacks run outside metadata locks and retain the calling synchronization context. Hosts own thread dispatch and states' IDisposable resources. A callback may not await another operation on this machine: reentry fails instead of deadlocking. Use `StateMachine.QueueTransition<T>(bool)` to schedule follow-up transitions safely from within callbacks.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StateMachine(int maxHistorySize, ILogger? observerLogger, int maxQueuedTransitionDepth)` | Create a machine retaining at most the requested number of successful previous states. |
| Property | `Exception? Fault { get; }` | Inherited documentation. |
| Property | `int QueuedTransitionCount { get; }` | Inherited documentation. |
| Property | `IReadOnlyList<IState> ActiveStateHierarchy { get; }` | Inherited documentation. |
| Property | `IState? Current { get; }` | Inherited documentation. |
| Method | `bool IsInState(Type stateType)` | Inherited documentation. |
| Method | `bool IsInState<TState>()` | Inherited documentation. |
| Method | `bool IsRegistered<T>()` | Inherited documentation. |
| Method | `bool Unregister<T>()` | Inherited documentation. |
| Method | `IEnumerable<Type> GetRegisteredStateTypes()` | Inherited documentation. |
| Method | `IReadOnlyList<IState> GetStateHistory()` | Inherited documentation. |
| Method | `IState? GetPreviousState()` | Inherited documentation. |
| Method | `IStateMachine Register(IState state)` | Inherited documentation. |
| Method | `T? GetState<T>()` | Inherited documentation. |
| Method | `Task<bool> CanChangeToAsync<T>(bool allowSelfTransition, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> CanChangeToAsync<T>(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> ChangeToAsync<T>(bool allowSelfTransition, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> ChangeToAsync<T>(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> ChangeToAsync<TState, TPayload>(TPayload payload, bool allowSelfTransition, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> GoBackAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<int> ProcessQueuedTransitionsAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `ValueTask DestroyAsync()` | Inherited documentation. |
| Method | `ValueTask DisposeAsync()` | Inherited documentation. |
| Method | `ValueTask StopAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `void ClearHistory()` | Inherited documentation. |
| Method | `void QueueTransition(Type targetStateType, bool allowSelfTransition)` | Inherited documentation. |
| Method | `void QueueTransition<TState, TPayload>(TPayload payload, bool allowSelfTransition)` | Inherited documentation. |
| Method | `void QueueTransition<TState>(bool allowSelfTransition)` | Inherited documentation. |
| Event | `event EventHandler<StateChangedEvent>? StateChanged` | Raised after a successful transition; observer failures never fault the machine. |
| Field | `const int DefaultMaxQueuedTransitionDepth` | Gets the default maximum number of queued transitions drained during a single transition or drain operation. |

## `GFramework.Core.StateManagement` {#ns-gframework-core-statemanagement}

### `Store<TState>` {#type-gframework-core-statemanagement-store-1}

`public sealed class Store<TState>`

Contains observation delivery after Store commits; reducers and middleware retain normal failure semantics.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Store(TState initialState, IEqualityComparer<TState>? comparer, int historyCapacity, StoreActionMatchingMode actionMatchingMode, ILogger? observerLogger)` | — |
| Property | `bool CanRedo { get; }` | — |
| Property | `bool CanUndo { get; }` | — |
| Property | `bool IsBatching { get; }` | — |
| Property | `DateTimeOffset? LastStateChangedAt { get; }` | — |
| Property | `int HistoryCapacity { get; }` | — |
| Property | `int HistoryCount { get; }` | — |
| Property | `int HistoryIndex { get; }` | — |
| Property | `int SubscriberCount { get; }` | — |
| Property | `StoreActionMatchingMode ActionMatchingMode { get; }` | — |
| Property | `StoreDispatchRecord<TState>? LastDispatchRecord { get; }` | — |
| Property | `TState State { get; }` | — |
| Property | `Type? LastActionType { get; }` | — |
| Method | `IDisposable RegisterMiddleware(IStoreMiddleware<TState> middleware)` | — |
| Method | `IDisposable RegisterReducerHandle<TAction>(Func<TState, TAction, TState> reducer)` | — |
| Method | `IDisposable RegisterReducerHandle<TAction>(IReducer<TState, TAction> reducer)` | — |
| Method | `IDisposable Subscribe(Action<TState> listener)` | — |
| Method | `IDisposable SubscribeWithInitValue(Action<TState> listener)` | — |
| Method | `IReadOnlyList<StoreHistoryEntry<TState>> GetHistoryEntriesSnapshot()` | — |
| Method | `Store<TState> RegisterReducer<TAction>(Func<TState, TAction, TState> reducer)` | — |
| Method | `Store<TState> RegisterReducer<TAction>(IReducer<TState, TAction> reducer)` | — |
| Method | `Store<TState> UseMiddleware(IStoreMiddleware<TState> middleware)` | — |
| Method | `StoreBuilder<TState> CreateBuilder()` | — |
| Method | `StoreSelection<TState, TSelected> GetOrCreateBindableProperty<TSelected>(string key, Func<TState, TSelected> selector, IEqualityComparer<TSelected>? comparer)` | — |
| Method | `StoreSelection<TState, TSelected> GetOrCreateSelection<TSelected>(string key, Func<TState, TSelected> selector, IEqualityComparer<TSelected>? comparer)` | — |
| Method | `void ClearHistory()` | — |
| Method | `void Dispatch<TAction>(TAction action)` | — |
| Method | `void Redo()` | — |
| Method | `void RunInBatch(Action batchAction)` | — |
| Method | `void TimeTravelTo(int historyIndex)` | — |
| Method | `void Undo()` | — |
| Method | `void UnSubscribe(Action<TState> listener)` | — |

### `StoreBuilder<TState>` {#type-gframework-core-statemanagement-storebuilder-1}

`public sealed class StoreBuilder<TState>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StoreBuilder()` | — |
| Method | `IStore<TState> Build(TState initialState)` | — |
| Method | `IStoreBuilder<TState> AddReducer<TAction>(Func<TState, TAction, TState> reducer)` | — |
| Method | `IStoreBuilder<TState> AddReducer<TAction>(IReducer<TState, TAction> reducer)` | — |
| Method | `IStoreBuilder<TState> UseMiddleware(IStoreMiddleware<TState> middleware)` | — |
| Method | `IStoreBuilder<TState> WithActionMatching(StoreActionMatchingMode actionMatchingMode)` | — |
| Method | `IStoreBuilder<TState> WithComparer(IEqualityComparer<TState> comparer)` | — |
| Method | `IStoreBuilder<TState> WithHistoryCapacity(int historyCapacity)` | — |

### `StoreDispatchedEvent<TState>` {#type-gframework-core-statemanagement-storedispatchedevent-1}

`public sealed class StoreDispatchedEvent<TState>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StoreDispatchedEvent(StoreDispatchRecord<TState> dispatchRecord)` | — |
| Property | `StoreDispatchRecord<TState> DispatchRecord { get; }` | — |

### `StoreSelection<TState, TSelected>` {#type-gframework-core-statemanagement-storeselection-2}

`public sealed class StoreSelection<TState, TSelected>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StoreSelection(IReadonlyStore<TState> store, Func<TState, TSelected> selector, IEqualityComparer<TSelected>? comparer, ILogger? observerLogger)` | — |
| Property | `TSelected Value { get; }` | — |
| Method | `IDisposable Register(Action<TSelected> onValueChanged)` | — |
| Method | `IDisposable RegisterWithInitValue(Action<TSelected> action)` | — |
| Method | `void UnRegister(Action<TSelected> onValueChanged)` | — |

### `StoreStateChangedEvent<TState>` {#type-gframework-core-statemanagement-storestatechangedevent-1}

`public sealed class StoreStateChangedEvent<TState>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StoreStateChangedEvent(TState state, DateTimeOffset changedAt)` | — |
| Property | `DateTimeOffset ChangedAt { get; }` | — |
| Property | `TState State { get; }` | — |

## `GFramework.Core.Time` {#ns-gframework-core-time}

### `SystemTimeProvider` {#type-gframework-core-time-systemtimeprovider}

`public sealed class SystemTimeProvider`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SystemTimeProvider()` | — |
| Property | `DateTime UtcNow { get; }` | — |

### `TimeProviderTimeSource` {#type-gframework-core-time-timeprovidertimesource}

`public sealed class TimeProviderTimeSource`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TimeProviderTimeSource(TimeProvider? timeProvider)` | — |
| Property | `double CurrentTime { get; }` | Inherited documentation. |
| Property | `double DeltaTime { get; }` | Inherited documentation. |
| Method | `void Update()` | Inherited documentation. |

## `GFramework.Core.Utility.Numeric` {#ns-gframework-core-utility-numeric}

### `NumericDisplay` {#type-gframework-core-utility-numeric-numericdisplay}

`public static class NumericDisplay`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string Format(object value, NumericFormatOptions? options)` | — |
| Method | `string Format<T>(T value, NumericFormatOptions? options)` | — |
| Method | `string FormatCompact(object value, int maxDecimalPlaces, IFormatProvider? formatProvider)` | — |
| Method | `string FormatCompact<T>(T value, int maxDecimalPlaces, IFormatProvider? formatProvider)` | — |

### `NumericDisplayFormatter` {#type-gframework-core-utility-numeric-numericdisplayformatter}

`public sealed class NumericDisplayFormatter`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NumericDisplayFormatter()` | — |
| Constructor | `NumericDisplayFormatter(INumericFormatRule defaultRule)` | — |
| Method | `string Format(object value, NumericFormatOptions? options)` | — |
| Method | `string Format<T>(T value, NumericFormatOptions? options)` | Inherited documentation. |

### `NumericSuffixFormatRule` {#type-gframework-core-utility-numeric-numericsuffixformatrule}

`public sealed class NumericSuffixFormatRule`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NumericSuffixFormatRule(string name, IEnumerable<NumericSuffixThreshold> thresholds)` | — |
| Property | `NumericSuffixFormatRule InternationalCompact { get; }` | — |
| Property | `string Name { get; }` | — |
| Method | `bool TryFormat<T>(T value, NumericFormatOptions options, out string result)` | — |
