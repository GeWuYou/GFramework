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
| Target Frameworks | `net8.0;net9.0;net10.0` |
| Namespaces | 31 |
| Documented Types | 224 |

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Core.Architectures`](#ns-gframework-core-architectures) | 5 |
| [`GFramework.Core.Concurrency`](#ns-gframework-core-concurrency) | 3 |
| [`GFramework.Core.Constants`](#ns-gframework-core-constants) | 1 |
| [`GFramework.Core.Coroutine`](#ns-gframework-core-coroutine) | 27 |
| [`GFramework.Core.Coroutine.Async`](#ns-gframework-core-coroutine-async) | 2 |
| [`GFramework.Core.Coroutine.Extensions`](#ns-gframework-core-coroutine-extensions) | 4 |
| [`GFramework.Core.Coroutine.Instructions`](#ns-gframework-core-coroutine-instructions) | 27 |
| [`GFramework.Core.Diagnostics`](#ns-gframework-core-diagnostics) | 16 |
| [`GFramework.Core.Events`](#ns-gframework-core-events) | 18 |
| [`GFramework.Core.Events.Filters`](#ns-gframework-core-events-filters) | 2 |
| [`GFramework.Core.Extensions`](#ns-gframework-core-extensions) | 14 |
| [`GFramework.Core.Functional`](#ns-gframework-core-functional) | 5 |
| [`GFramework.Core.Functional.Async`](#ns-gframework-core-functional-async) | 1 |
| [`GFramework.Core.Functional.Control`](#ns-gframework-core-functional-control) | 1 |
| [`GFramework.Core.Functional.Functions`](#ns-gframework-core-functional-functions) | 1 |
| [`GFramework.Core.Functional.Pipe`](#ns-gframework-core-functional-pipe) | 1 |
| [`GFramework.Core.Localization`](#ns-gframework-core-localization) | 10 |
| [`GFramework.Core.Localization.Formatters`](#ns-gframework-core-localization-formatters) | 3 |
| [`GFramework.Core.Logging`](#ns-gframework-core-logging) | 7 |
| [`GFramework.Core.Logging.Appenders`](#ns-gframework-core-logging-appenders) | 7 |
| [`GFramework.Core.Logging.Filters`](#ns-gframework-core-logging-filters) | 5 |
| [`GFramework.Core.Logging.Formatters`](#ns-gframework-core-logging-formatters) | 2 |
| [`GFramework.Core.Pause`](#ns-gframework-core-pause) | 5 |
| [`GFramework.Core.Pool`](#ns-gframework-core-pool) | 7 |
| [`GFramework.Core.Property`](#ns-gframework-core-property) | 3 |
| [`GFramework.Core.Resource`](#ns-gframework-core-resource) | 6 |
| [`GFramework.Core.State`](#ns-gframework-core-state) | 8 |
| [`GFramework.Core.StateManagement`](#ns-gframework-core-statemanagement) | 15 |
| [`GFramework.Core.Time`](#ns-gframework-core-time) | 2 |
| [`GFramework.Core.Utility.Numeric`](#ns-gframework-core-utility-numeric) | 3 |
| [`System.Text.RegularExpressions.Generated`](#ns-system-text-regularexpressions-generated) | 13 |

## `GFramework.Core.Architectures` {#ns-gframework-core-architectures}

### `Architecture` {#type-gframework-core-architectures-architecture}

Owns one DI provider and optionally orchestrates explicitly registered lifecycle participants.

> Configuration only records descriptions. Startup is single-use, and failure/cancellation cleans partial startup before completing callers. Stop is a shared, idempotent result; business stopping precedes DI resource release. Ordinary services need no framework base class, role marker, or architecture reference.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Architecture(IArchitectureConfiguration configuration)` | Creates an instance owner without constructing or activating application services. |
| Property | `CurrentPhase` | The current operation state; observation does not grant permission to add registrations. |
| Property | `IsReady` | Whether startup completed and new work is still accepted. |
| Property | `Services` | Guarded root access, including keyed services; unavailable before build or during external stop. |
| Method | `AttemptAsync(Func<ValueTask>, List<Exception>)` | Preserves later cleanup even when one participant fails. |
| Method | `CompleteCleanupAsync(TaskCompletionSource)` | Attempts every cleanup phase and aggregates failures after the provider and logger are handled. |
| Method | `CompleteDestructionAsync(TaskCompletionSource, Task, CancellationTokenSource)` | Waits for startup's own failure cleanup, then reuses that result instead of running stop twice. |
| Method | `CompleteInitializationAsync(TaskCompletionSource, bool, CancellationToken, CancellationToken)` | Publishes success only after the final host callback; failures wait for shared cleanup first. |
| Method | `ConfigureAndStartAsync(bool, CancellationToken)` | Builds standard DI once; the provider owns type/factory services and never owns passed instances. |
| Method | `ConfigureServices(IServiceCollection services)` | Records application descriptions; this hook must not perform IO or resolve services. |
| Method | `DestroyAsync()` | Cancels and joins startup, then waits for one shared reverse-stop and provider disposal result. Returns: The shared terminal cleanup result. |
| Method | `DisposeAsync()` | Shares standard async disposal with business shutdown. Returns: The same terminal task as DestroyAsync. |
| Method | `EnsureCleanupAsync()` | Publishes one cleanup task without executing user code while holding the publication lock. |
| Method | `Initialize()` | Starts only synchronous participants; asynchronous work must use InitializeAsync. |
| Method | `InitializeAsync(CancellationToken cancellationToken)` | Builds once, starts participants in explicit order, then attaches the host. Returns: The unique startup result. |
| Method | `OnStarted()` | Connects a synchronous host after participants have started. |
| Method | `OnStoppedAsync()` | Detaches host resources after business stop and before the provider is disposed. Returns: Completion of host detachment. |
| Method | `OnStoppingAsync()` | Stops host admission before participant cleanup, preserving dependencies needed to stop them. Returns: Completion of host admission shutdown. |
| Method | `PrepareObserverDiagnostics(IServiceProvider provider)` | Prepares optional diagnostics separately from required provider and component activation. |
| Method | `PublishTerminalPhase(ArchitecturePhase)` | Publishes each terminal phase once without introducing a second lifecycle failure source. |
| Method | `ResolveKeyedService(Type serviceType, object serviceKey)` | Resolves a standard keyed service through the same root admission window. Returns: The service, or null when no binding exists. |
| Method | `ResolveService(Type serviceType)` | Resolves through the valid instance window; cleanup callbacks alone retain access while stopping. Returns: The registered service, or null for an unknown key. |
| Method | `SetPhase(ArchitecturePhase)` | Publishes state before isolated observer delivery; required lifecycle work lives in hooks. |
| Method | `StartInitialization(bool, CancellationToken)` | Publishes the startup operation before executing any user callbacks. |
| Method | `ValidateComponentRegistrations(IServiceCollection)` | Validates the completed composition before any provider or participant is activated. Modules may append, remove or replace descriptions after AddComponent, so registration-time checks alone cannot protect the canonical singleton identity shared by startup and ordinary consumers. |
| Method | `WaitUntilReadyAsync()` | Waits for readiness or for failed/cancelled startup cleanup to finish. Returns: The shared readiness result. |
| Event | `PhaseChanged` | Observes state changes; subscriber failures are diagnosed and never change lifecycle results. |

### `ArchitectureConfiguration` {#type-gframework-core-architectures-architectureconfiguration}

Instance-specific logging options for the optional architecture owner.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `LoggerProperties` | Inherited documentation. |

### `ArchitectureServiceAccess` {#type-gframework-core-architectures-architectureserviceaccess}

Exposes standard root resolution only inside the owner's valid access window.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ArchitectureServiceAccess(Architecture owner)` | Exposes standard root resolution only inside the owner's valid access window. |
| Method | `GetKeyedService(Type, object)` | Inherited documentation. |
| Method | `GetRequiredKeyedService(Type, object)` | Inherited documentation. |
| Method | `GetService(Type)` | Inherited documentation. |

### `ArchitectureServiceCollectionExtensions` {#type-gframework-core-architectures-architectureservicecollectionextensions}

Describes optional lifecycle participants using standard DI registrations.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AddComponent<T>(IServiceCollection services, int order)` | Registers one container-owned singleton participant under its concrete key. Returns: The original collection. |
| Method | `AddComponent<TService, TImplementation>(IServiceCollection services, int order)` | Registers one container-owned singleton using one canonical service key. Returns: The original collection. |
| Method | `AddComponent<TService>(IServiceCollection services, Func<IServiceProvider, TService> factory, int order)` | Registers a factory-owned participant without adding interface aliases. Returns: The original collection. |
| Method | `AddComponent<TService>(IServiceCollection services, TService instance, int order)` | Registers a borrowed singleton participant; the caller retains final Dispose ownership. Returns: The original collection. |
| Method | `AddModule(IServiceCollection services, IArchitectureModule module)` | Executes one explicit module's description phase; it has no separate startup lifetime. Returns: The original collection. |
| Method | `EnsureKeyAvailable<T>(IServiceCollection)` | Rejects accidental replacement of a canonical participant binding. |

### `ComponentRegistration` {#type-gframework-core-architectures-componentregistration}

References the one owning DI key; it never creates a second alias or resource owner.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ComponentRegistration(ServiceDescriptor Descriptor, int Order)` | References the one owning DI key; it never creates a second alias or resource owner. |
| Property | `Descriptor` | The original owning binding; later replacement is rejected. |
| Property | `Order` | Startup order; equal values preserve registration order. |
| Property | `ServiceType` | The original canonical DI service key. |

## `GFramework.Core.Concurrency` {#ns-gframework-core-concurrency}

### `AsyncKeyLockManager` {#type-gframework-core-concurrency-asynckeylockmanager}

工业级异步键锁管理器，支持自动清理、统计和调试

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AsyncKeyLockManager(TimeSpan? cleanupInterval, TimeSpan? lockTimeout)` | 初始化锁管理器 |
| Method | `AcquireLock(string)` | 同步获取指定键的锁（同步阻塞调用，优先使用 AcquireLockAsync） |
| Method | `AcquireLockAsync(string key, CancellationToken cancellationToken)` | 异步获取指定键的锁 Returns: 锁句柄，释放后归还对应键的互斥锁。 |
| Method | `CleanupUnusedLocks(object)` | 清理未使用的锁；仅对引用计数原子归零并成功驱逐的条目执行精确移除与销毁。 |
| Method | `Dispose()` | 释放资源 |
| Method | `GetActiveLocks()` | 获取活跃锁信息 |
| Method | `GetStatistics()` | 获取统计信息 |
| Method | `ReleaseLock(string, LockEntry)` | 释放指定键的锁 |

### `AsyncKeyLockManager.LockEntry` {#type-gframework-core-concurrency-asynckeylockmanager-lockentry}

锁条目，包含信号量、访问时间戳以及位打包的引用计数与销毁状态。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `LastAccessTicks` | 获取或设置最后一次访问时间戳。 |
| Property | `ReferenceCount` | 获取当前活跃引用计数。 |
| Method | `Dispose()` | 释放底层信号量资源。 |
| Method | `MarkForDisposal()` | 标记条目进入销毁状态；若当前无活跃引用则立即释放信号量，否则延后至最后一次引用释放时销毁。 |
| Method | `ReleaseReference()` | 归还一次引用计数；若条目已标记销毁且本次归还使计数归零，则安全释放信号量。 |
| Method | `TryAcquireReference()` | 在条目尚未被驱逐或销毁的前提下原子增加引用计数。 Returns: 成功获取引用返回 `true`；否则返回 `false`。 |
| Method | `TryEvict()` | 仅当引用计数为 0 时原子将条目置为已驱逐状态，阻止并发获取复用该条目。 Returns: 成功驱逐返回 `true`；否则返回 `false`。 |

### `AsyncLockHandle` {#type-gframework-core-concurrency-asynclockhandle}

异步锁句柄实现

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AsyncLockHandle(AsyncKeyLockManager, string, LockEntry, long)` | 异步锁句柄实现 |

## `GFramework.Core.Constants` {#ns-gframework-core-constants}

### `GFrameworkConstants` {#type-gframework-core-constants-gframeworkconstants}

GFramework框架常量定义类

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `FrameworkName` | 框架名称常量 |

## `GFramework.Core.Coroutine` {#ns-gframework-core-coroutine}

### `CoroutineChildrenEnumerator` {#type-gframework-core-coroutine-coroutinechildrenenumerator}

Owns parallel inputs until transferred to child tasks, including disposal before first advancement.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoroutineChildrenEnumerator(CoroutineContext, IReadOnlyList<IEnumerator<IYieldInstruction>>)` | Validates all entries before accepting ownership of the collection. |
| Property | `CompletionStatus` | Inherited documentation. |
| Property | `Current` | Inherited documentation. |
| Property | `Current` | Inherited documentation. |
| Method | `Dispose()` | Disposes unstarted inputs and stops the operation's own children on early termination. |
| Method | `MoveNext()` | Inherited documentation. |
| Method | `Reset()` | Inherited documentation. |

### `CoroutineContext` {#type-gframework-core-coroutine-coroutinecontext}

A live flow's explicit child-ownership boundary; do not retain it beyond the parent task's lifetime.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoroutineContext(CoroutineScheduler, CoroutineHandle, CoroutineScope)` | Binds a context before invoking the task factory. |
| Property | `CancellationToken` | A lazily created token cancelled when the flow terminates unsuccessfully. |
| Property | `Handle` | The parent flow's identity. |
| Property | `Scheduler` | The driver which executes this flow. |
| Property | `Scope` | The lifetime container shared with descendants. |
| Method | `CancelWhen(CancellationToken cancellationToken)` | Adds an external lifetime to this flow. Callbacks only enqueue cancellation; disposal remains on the driver thread. |
| Method | `RunChild(Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, string tag, CoroutinePriority priority, string group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool? ignorePause, Co...` | Starts an owned child factory with access to its own context. Returns: The owned child's identity. |
| Method | `RunChild(IEnumerator<IYieldInstruction> coroutine, string tag, CoroutinePriority priority, string group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool? ignorePause, CoroutineFailurePolicy c...` | Starts an owned child, inheriting phase and pause behavior unless explicitly changed. Returns: The owned child's identity. |
| Method | `RunChildObserved(IEnumerator<IYieldInstruction> coroutine, CoroutineRaceGroup raceGroup, ref Task<CoroutineResult> result)` | 启动显式观察结果的受管子协程，并可选绑定竞速组以在终结瞬间取消兄弟句柄。 Returns: 子协程句柄。 |
| Method | `RunChildObserved(IEnumerator<IYieldInstruction> coroutine, ref Task<CoroutineResult> result)` | Starts an explicitly observed child, installing its result source before start-time callbacks can evict diagnostic history. Returns: The child identity, using the same default options as an ordinary child start. |
| Method | `TryWithTimeout(IEnumerator<IYieldInstruction> coroutine, double timeoutSeconds, Action onTimeout, bool realtime)` | 在指定超时窗口内尝试运行子协程；超时后取消目标并调用可选回调，不会使父流程因超时而故障。 Returns: 受超时边界约束的枚举器。 |
| Method | `WhenAll(IEnumerable<IEnumerator<IYieldInstruction>> coroutines)` | Runs children concurrently, joining all results and propagating any failure after cleanup. Returns: An iterator to yield or compose inside this flow. |
| Method | `WhenAny(IEnumerable<IEnumerator<IYieldInstruction>> coroutines)` | 并发竞速多个子协程；首个完成后立即取消其余败者，并传播胜者故障/取消及败者清理异常。 Returns: 可在父流程中让出或组合的竞速枚举器。 |
| Method | `WhenAny(IEnumerator<IYieldInstruction>[] coroutines)` | 并发竞速多个子协程；首个完成后立即取消其余败者，并传播胜者故障/取消及败者清理异常。 Returns: 可在父流程中让出或组合的竞速枚举器。 |
| Method | `WithTimeout(IEnumerator<IYieldInstruction> coroutine, double timeoutSeconds, bool realtime)` | 在指定超时窗口内运行子协程；若目标在启动阶段同步完成则优先判定成功，超时后取消目标并抛出 `TimeoutException`。 Returns: 受超时边界约束的枚举器。 |

### `CoroutineContext.CoroutineTimeoutEnumerator` {#type-gframework-core-coroutine-coroutinecontext-coroutinetimeoutenumerator}

将单个目标子协程与定时子协程组合为结构化超时边界，并保证未推进即释放时仍回收目标枚举器。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoroutineTimeoutEnumerator(CoroutineContext, IEnumerator<IYieldInstruction>, double, bool, bool, Action)` | 将单个目标子协程与定时子协程组合为结构化超时边界，并保证未推进即释放时仍回收目标枚举器。 |
| Property | `CompletionStatus` | Inherited documentation. |
| Property | `Current` | Inherited documentation. |
| Property | `Current` | Inherited documentation. |
| Method | `Dispose()` | Inherited documentation. |
| Method | `MoveNext()` | Inherited documentation. |
| Method | `Reset()` | Inherited documentation. |

### `CoroutineExceptionEventArgs` {#type-gframework-core-coroutine-coroutineexceptioneventargs}

表示协程异常事件的数据。 该类型用于把失败协程的句柄与实际异常一起传递给订阅者。

> 初始化 `CoroutineExceptionEventArgs` 的新实例。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoroutineExceptionEventArgs(CoroutineHandle handle, Exception exception)` | 表示协程异常事件的数据。 该类型用于把失败协程的句柄与实际异常一起传递给订阅者。 |
| Property | `Exception` | 获取协程执行过程中抛出的异常。 |
| Property | `Handle` | 获取发生异常的协程句柄。 |

### `CoroutineFinishedEventArgs` {#type-gframework-core-coroutine-coroutinefinishedeventargs}

表示协程结束事件的数据。 该类型统一描述协程完成、取消或失败后的最终结果。

> 初始化 `CoroutineFinishedEventArgs` 的新实例。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoroutineFinishedEventArgs(CoroutineHandle handle, CoroutineCompletionStatus completionStatus, Exception exception)` | 表示协程结束事件的数据。 该类型统一描述协程完成、取消或失败后的最终结果。 |
| Property | `CompletionStatus` | 获取协程最终结果。 |
| Property | `Exception` | 获取协程失败时对应的异常对象。 对于完成或取消结果，该值为 `null`。 |
| Property | `Handle` | 获取已结束的协程句柄。 |

### `CoroutineHandle` {#type-gframework-core-coroutine-coroutinehandle}

Opaque scheduler identity. Its generation prevents a released slot's handle from controlling its replacement.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoroutineHandle(long, int, ulong)` | Creates a scheduler-owned identity; callers obtain handles through Run. |
| Property | `Generation` | Distinguishes successive occupants of the same storage slot. |
| Property | `IsValid` | Whether the value was issued by a scheduler; a valid handle may already have completed. |
| Property | `SchedulerId` | Identifies the owning scheduler without a host-count limit. |
| Property | `SlotIndex` | Identifies the reusable storage slot inside the owning scheduler. |
| Method | `ToString()` | Returns a diagnostic identity. |

### `CoroutineHelper` {#type-gframework-core-coroutine-coroutinehelper}

协程辅助方法

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `DelayedCall(double delay, Action action)` | 延迟调用指定的委托 Returns: 返回一个枚举器，用于协程执行 |
| Method | `RepeatCall(double interval, int count, Action action)` | 重复调用指定的委托指定次数 Returns: 返回一个枚举器，用于协程执行 |
| Method | `RepeatCallForever(double interval, Action action, CancellationToken token)` | 无限重复调用指定的委托，直到取消令牌被触发 Returns: 返回一个枚举器，用于协程执行 |
| Method | `RepeatCallForever(double interval, Action action, Func<bool> shouldContinue)` | 无限重复调用指定的委托，直到条件不满足 Returns: 返回一个枚举器，用于协程执行 |
| Method | `WaitForFrames(int frames)` | 等待指定帧数 Returns: 等待帧数指令 |
| Method | `WaitForOneFrame()` | 等待一帧 Returns: 等待一帧的指令 |
| Method | `WaitForProgress(double duration, Action<float> onProgress)` | 等待指定时间并提供进度回调 Returns: 等待进度指令 |
| Method | `WaitForSeconds(double seconds)` | 等待指定秒数 Returns: 延迟等待指令 |
| Method | `WaitUntil(Func<bool> predicate)` | 等待直到条件满足 Returns: 等待条件指令 |
| Method | `WaitWhile(Func<bool> predicate)` | 等待当条件为真时持续等待 Returns: 等待条件指令 |

### `CoroutineRaceEnumerator` {#type-gframework-core-coroutine-coroutineraceenumerator}

拥有并发竞速子协程输入直至转移给调度器（含首次推进前释放），并在首个子协程完成后取消全部其余败者。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoroutineRaceEnumerator(CoroutineContext context, IReadOnlyList<IEnumerator<IYieldInstruction>> coroutines)` | 在接管所有权前校验竞速列表非空且不包含 `null` 项。 |
| Property | `CompletionStatus` | Inherited documentation. |
| Property | `Current` | Inherited documentation. |
| Property | `Current` | Inherited documentation. |
| Method | `Dispose()` | 释放未启动的输入枚举器，并在提前终止或失败时取消尚未完成的子协程。 |
| Method | `MoveNext()` | Inherited documentation. |
| Method | `Reset()` | Inherited documentation. |

### `CoroutineRaceGroup` {#type-gframework-core-coroutine-coroutineracegroup}

绑定一次 `WhenAny`、`WithTimeout` 或 `TryWithTimeout` 竞速的全部兄弟子协程， 在首个子协程终结的瞬间立即取消其余兄弟句柄，防止延迟预热或同帧靠后败者继续推进。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoroutineRaceGroup(CoroutineScheduler)` | 绑定一次 `WhenAny`、`WithTimeout` 或 `TryWithTimeout` 竞速的全部兄弟子协程， 在首个子协程终结的瞬间立即取消其余兄弟句柄，防止延迟预热或同帧靠后败者继续推进。 |
| Property | `IsSettled` | 获取是否已有首个子协程终结并锁定胜者。 |
| Property | `WinnerIndex` | 获取首个终结子协程的注册索引；尚未终结时为 `-1`。 |
| Property | `WinnerResult` | 获取首个终结子协程的结果快照。 |
| Method | `EnsureKillFlags()` | 在直接调用 `CoroutineRaceGroup` 外完成判定前确保取消标记列表与句柄数量对齐。 |
| Method | `NotifyChildCompleted(CoroutineHandle handle, CoroutineResult result)` | 由调度器在子协程终结时调用；首个到达者锁定胜者并立即取消其余仍存活的兄弟句柄。 |
| Method | `Register(CoroutineHandle handle)` | 在子协程工厂执行或预热前登记句柄，确保任何同步终结都能映射回精确索引。 |
| Method | `WasKilledByRace(CoroutineHandle handle)` | 查询指定句柄是否由本竞速组在胜者终结时主动取消。 Returns: 若曾由本竞速组调用 `Kill` 则返回 `true`。 |
| Method | `WasKilledByRace(int index)` | 查询指定索引的兄弟子协程是否由本竞速组在胜者终结时主动取消。 Returns: 若曾由本竞速组调用 `Kill` 则返回 `true`。 |

### `CoroutineResult` {#type-gframework-core-coroutine-coroutineresult}

The immutable outcome retained by joins and completion tasks.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoroutineResult(CoroutineCompletionStatus Status, Exception Exception)` | The immutable outcome retained by joins and completion tasks. |
| Property | `Exception` | The original failure, including any additional cleanup failures. |
| Property | `Status` | Terminal state, or Unknown when the identity has no retained outcome. |
| Method | `ThrowIfFailed()` | Propagates failure or cancellation; an unknown/evicted outcome cannot establish successful completion. |

### `CoroutineScheduler` {#type-gframework-core-coroutine-coroutinescheduler}

Single-driver coroutine runtime with explicit flow ownership and host phases. Control and update APIs belong to the construction thread; only cancellation-token callbacks may enter from other threads, and they merely enqueue identities for the next host update.

> Iteration snapshots contain generation-bearing handles, so callbacks may start, stop, or clear tasks safely. Update itself is never reentrant.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoroutineScheduler(ITimeSource timeSource, int initialCapacity, bool enableStatistics, ITimeSource realtimeTimeSource, CoroutineExecutionStage executionStage, ILogger logger, IReadOnlyCollection<CoroutineExecutionStag...` | Creates a runtime. The default host supports only its default phase; multi-phase hosts explicitly declare all phases they drive. |
| Property | `ActiveCoroutineCount` | Number of live tasks, including parents joining their children. |
| Property | `AllocatedSlotCount` | High-water number of allocated slots, including currently free reusable slots. |
| Property | `DeltaTime` | Scaled delta from the most recent host advancement. |
| Property | `ExecutionStage` | Default initial and parameterless-update phase. |
| Property | `IsDisposed` | Whether the runtime is closed to new work and host advancement; retained outcomes remain readable. |
| Property | `RealtimeDeltaTime` | Unscaled delta from the most recent host advancement. |
| Property | `RootScope` | Independent task container; one root failure never cancels other roots. |
| Property | `SchedulerId` | Stable owner identity used by host-side handle routing. |
| Property | `SlotCapacity` | Retained slot storage capacity, governed by concurrent peak demand rather than lifetime starts. |
| Property | `Statistics` | Optional diagnostics. Snapshot queries themselves are not allocation-free operations. |
| Method | `AcquireYieldedInstruction(CoroutineSlot, IYieldInstruction)` | 接收已经由 MoveNext 创建的等待资源；任务在同一步终止时只取得清理责任，不再启动工作。 |
| Method | `AssertDriverThread()` | Enforces the single-driver contract before state-changing operations. |
| Method | `Await(CoroutineHandle)` | Creates a non-owning wait which propagates failure and cancellation to its awaiting flow. |
| Method | `BindCoroutineCancellation(CoroutineSlot)` | 在用户枚举器取得执行机会前绑定其宿主生命周期；令牌访问失败也保留枚举器清理责任。 |
| Method | `Clear()` | Cancels the current task set; cleanup callbacks cannot add work while the clear operation is active. |
| Method | `CountCoroutines(CoroutineExecutionStage stage, bool? ignorePause)` | 以零分配 O(1) 方式统计指定宿主阶段中的活跃协程数量。 Returns: 匹配的活跃协程数量。 |
| Method | `CreateScope(CoroutineFailurePolicy policy)` | Creates an independent lifetime container. Use Supervisor for node/scene containers and FailFast for one operation. Returns: An empty container owned by this scheduler. |
| Method | `DelayAsync(double seconds, CoroutineExecutionStage? stage, bool ignorePause, bool realtime, CancellationToken cancellationToken)` | 异步等待指定的缩放时间或真实时间秒数，由调度器四时钟最小堆驱动。 Returns: 在对应单调时钟到达目标时刻后完成的 `ValueTask`。 |
| Method | `Dispose()` | Closes the runtime before cancelling tasks, preventing cleanup callbacks from launching replacement work in any scope. |
| Method | `GetActiveSnapshots()` | Returns an allocating diagnostic snapshot of all active tasks. |
| Method | `GetContextCancellationToken(CoroutineHandle)` | Creates cancellation infrastructure only when user code requests a token for an asynchronous operation. |
| Method | `GetGroupCount(string)` | Counts live group members without assigning ownership semantics to the label. |
| Method | `GetGroupTimeScale(string group)` | 获取指定分组当前配置的时间缩放倍率；未单独配置时返回 `1.0`。 Returns: 分组时间缩放倍率。 |
| Method | `HasStageWork(CoroutineExecutionStage stage)` | 以零分配方式判断指定宿主阶段当前是否存在待推进的活跃协程、定时等待或异步帧等待。 Returns: 若该阶段至少存在一项活跃、定时或异步等待工作则返回 `true`。 |
| Method | `IsCoroutineAlive(CoroutineHandle)` | Whether the exact generation remains owned by this runtime. |
| Method | `Join(CoroutineHandle)` | Creates a non-owning wait which exposes an outcome without propagating it. |
| Method | `Kill(CoroutineHandle)` | Cancels a task and its owned descendants; executing user code unwinds before disposal. |
| Method | `KillByTag(string)` | Cancels tagged tasks and their descendants. |
| Method | `KillGroup(string)` | Cancels group members and their descendants. |
| Method | `Pause(CoroutineHandle)` | Sets the task's own pause request; descendants inherit it without losing their independent requests. |
| Method | `PauseGroup(string)` | Pauses independently labelled group members. |
| Method | `RegisterContextCancellation(CoroutineHandle, CancellationToken)` | Registers an additional external lifetime without permitting cross-thread state mutation. |
| Method | `ResetGroupTimeScale(string group)` | 将指定分组的时间缩放倍率重置为默认 `1.0`，并将该分组下受缩放影响的活动定时等待重新停泊回最小堆。 |
| Method | `Resume(CoroutineHandle)` | Clears only the task's own pause request. |
| Method | `ResumeGroup(string)` | Resumes independently labelled group members. |
| Method | `ReturnAsyncWaiter(PooledFrameValueTaskSource waiter)` | 将消费完毕的池化异步等待器归还至当前调度器池；非驱动线程或已释放宿主直接丢弃。 |
| Method | `Run(Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, string tag, CoroutinePriority priority, string group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool ignorePause, Coroutin...` | Runs a flow factory with explicit access to child ownership. Returns: The new flow's identity, including synchronous failures. |
| Method | `Run(IEnumerator<IYieldInstruction> coroutine, string tag, CoroutinePriority priority, string group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool ignorePause, CoroutineFailurePolicy childFa...` | Runs an independently owned iterator, advancing synchronously to its first wait. Returns: A generation-bearing identity, or default for null/already-cancelled input. |
| Method | `SetGroupTimeScale(string group, double timeScale)` | 设置指定分组的时间缩放倍率；倍率为 `1.0` 时恢复默认最小堆定时停泊，非 `1.0` 时将缩放定时等待迁出最小堆按组倍率推进。 |
| Method | `Start(CoroutineScope, CoroutineHandle, IEnumerator<IYieldInstruction>, Func<CoroutineContext, IEnumerator<IYieldInstruction>>, string, CoroutinePriority, string, CoroutineExecutionStage?, bool, CoroutineFailurePolicy...` | Creates and registers a generation before running factory or iterator code. |
| Method | `StartChild(CoroutineHandle, IEnumerator<IYieldInstruction>, Func<CoroutineContext, IEnumerator<IYieldInstruction>>, string, CoroutinePriority, string, CoroutineExecutionStage?, bool?, CoroutineFailurePolicy, TaskCompl...` | Starts a child after checking that its parent is still accepting owned work. |
| Method | `TryGetCompletionStatus(CoroutineHandle, ref CoroutineCompletionStatus)` | Reads a retained terminal status. |
| Method | `TryGetResult(CoroutineHandle, ref CoroutineResult)` | Reads a retained immutable outcome; terminal history is bounded to 1024 entries. |
| Method | `TryGetSnapshot(CoroutineHandle, ref CoroutineSnapshot)` | Reads an exact live generation's current phase, ownership and wait state. |
| Method | `Update()` | Advances the configured default time sources and default phase. |
| Method | `Update(CoroutineExecutionStage stage, double deltaTime, double realtimeDeltaTime, bool isPaused)` | Advances one actual host phase. Cancellation cleanup runs even when the host is paused. |
| Method | `ValidateStartOptions(CoroutinePriority, CoroutineExecutionStage?, CoroutineFailurePolicy)` | Validates launch options before reserving any task identity or ownership. |
| Method | `WaitForCompletionAsync(CoroutineHandle)` | Obtains the terminal-status task without allocating task objects for unobserved coroutines. |
| Method | `WaitForCoroutine(CoroutineHandle, CoroutineHandle)` | Installs a real non-owning dependency. Self, cyclic and cross-runtime dependencies are rejected. |
| Method | `WaitForResultAsync(CoroutineHandle)` | Obtains a lazily allocated completion task; a task obtained while alive survives history eviction. |
| Method | `WaitFramesAsync(int frames, CoroutineExecutionStage? stage, bool ignorePause, CancellationToken cancellationToken)` | 异步等待指定数量的宿主阶段帧。 Returns: 在指定帧数推进完成后完成的 `ValueTask`。 |
| Method | `WaitNextFrameAsync(CoroutineExecutionStage? stage, bool ignorePause, CancellationToken cancellationToken)` | 异步等待当前或指定宿主阶段的下一帧，稳态复用池化 `IValueTaskSource`。 Returns: 在目标阶段下一帧完成的 `ValueTask`。 |
| Method | `WaitUntilAsync(Func<bool> predicate, CoroutineExecutionStage? stage, bool ignorePause, CancellationToken cancellationToken)` | 异步等待给定谓词在驱动线程上返回 `true`。 Returns: 在条件成立时完成的 `ValueTask`。 |
| Event | `OnCoroutineException` | Raised on the driver thread after a failure has been retained; each subscriber is isolated. |
| Event | `OnCoroutineFinished` | Raised on the driver thread after terminal cleanup and result publication; subscriber failures are logged. |

### `CoroutineScheduler.AsyncTimerEntry` {#type-gframework-core-coroutine-coroutinescheduler-asynctimerentry}

异步定时器最小堆条目，以代际隔离已取消或已复用的等待源。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AsyncTimerEntry(PooledFrameValueTaskSource Source, int Generation)` | 异步定时器最小堆条目，以代际隔离已取消或已复用的等待源。 |
| Property | `Generation` | 入堆时的等待源代际编号。 |
| Property | `Source` | 关联的池化等待源。 |

### `CoroutineScheduler.AsyncWaiterQueue` {#type-gframework-core-coroutine-coroutinescheduler-asyncwaiterqueue}

面向异步帧与谓词等待源的侵入式双向链表队列；仅允许在调度器驱动线程访问。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AddLast(PooledFrameValueTaskSource waiter)` | 幂等地将等待源追加至队尾。 |
| Method | `Remove(PooledFrameValueTaskSource waiter)` | 幂等地将等待源从队列中移除。 |
| Field | `Count` | 获取当前位于队列中的等待源数量。 |
| Field | `Head` | 获取队列头节点。 |
| Field | `Tail` | 获取队列尾节点。 |

### `CoroutineScheduler.BulkSlotAction` {#type-gframework-core-coroutine-coroutinescheduler-bulkslotaction}

分组与标签批量操作类型，避免为每次批量操作分配委托闭包。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Kill` | 终止匹配槽位。 |
| Field | `Pause` | 暂停匹配槽位。 |
| Field | `Resume` | 恢复匹配槽位。 |

### `CoroutineScheduler.PendingAsyncCancel` {#type-gframework-core-coroutine-coroutinescheduler-pendingasynccancel}

跨线程排队至驱动线程的异步等待取消请求。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PendingAsyncCancel(PooledFrameValueTaskSource Source, int Generation)` | 跨线程排队至驱动线程的异步等待取消请求。 |
| Property | `Generation` | 注册取消回调时的代际编号。 |
| Property | `Source` | 目标池化等待源。 |

### `CoroutineScheduler.PendingAsyncCancelState` {#type-gframework-core-coroutine-coroutinescheduler-pendingasynccancelstate}

不可变的跨线程异步取消回调状态，避免为每次 `CancellationToken.Register` 分配闭包。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PendingAsyncCancelState(ConcurrentQueue<PendingAsyncCancel> queue, PooledFrameValueTaskSource source, int generation)` | 不可变的跨线程异步取消回调状态，避免为每次 `CancellationToken.Register` 分配闭包。 |
| Field | `Generation` | 防止回调误取消已回池复用等待源的代际编号。 |
| Field | `Queue` | 接收跨线程取消请求的调度器队列。 |
| Field | `Source` | 关联的池化等待源实例；在驱动线程消费前须校验 `PendingAsyncCancelState.Generation`。 |

### `CoroutineScheduler.PendingKillState` {#type-gframework-core-coroutine-coroutinescheduler-pendingkillstate}

不可变的跨线程取消回调状态，携带代际句柄以确保旧令牌不会误取消已复用的槽位。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PendingKillState(ConcurrentQueue<CoroutineHandle> queue, CoroutineHandle handle)` | 不可变的跨线程取消回调状态，携带代际句柄以确保旧令牌不会误取消已复用的槽位。 |
| Field | `Handle` | 带代际标识的目标协程句柄，由驱动线程在下一次 `Update` 中校验并终止。 |
| Field | `Queue` | 接收跨线程取消请求的调度器队列。 |

### `CoroutineScheduler.PendingPushWake` {#type-gframework-core-coroutine-coroutinescheduler-pendingpushwake}

跨线程排队至驱动线程的推模式等待唤醒请求。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PendingPushWake(CoroutineHandle Handle, int PushWakeVersion)` | 跨线程排队至驱动线程的推模式等待唤醒请求。 |
| Property | `Handle` | 注册时的代际协程句柄。 |
| Property | `PushWakeVersion` | 注册时的推模式等待版本号。 |

### `CoroutineScheduler.PendingPushWakeState` {#type-gframework-core-coroutine-coroutinescheduler-pendingpushwakestate}

不可变的推模式唤醒回调状态，避免为事件唤醒分配闭包。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PendingPushWakeState(ConcurrentQueue<PendingPushWake> queue, CoroutineHandle handle, int pushWakeVersion)` | 不可变的推模式唤醒回调状态，避免为事件唤醒分配闭包。 |
| Field | `Handle` | 目标代际协程句柄。 |
| Field | `PushWakeVersion` | 防止旧回调误唤醒已替换或已复用等待槽位的版本号。 |
| Field | `Queue` | 接收推模式唤醒请求的调度器队列。 |

### `CoroutineScope` {#type-gframework-core-coroutine-coroutinescope}

Owns the lifetime of a set of tasks, including their descendants. Use FailFast for one operation and Supervisor for independent object tasks. All operations belong to the scheduler's driver thread. Disposing the scope cancels its tasks and prevents new work.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoroutineScope(CoroutineScheduler, CoroutineFailurePolicy)` | Creates a lifetime container attached to exactly one scheduler. |
| Property | `ActiveCount` | Number of live member tasks, including descendants. |
| Property | `FailurePolicy` | The immutable failure behavior between independent member tasks. |
| Property | `IsDisposed` | Whether this container has been closed to new tasks. |
| Property | `Scheduler` | The scheduler responsible for this scope's execution and cleanup. |
| Method | `Cancel()` | Cancels current members while keeping the scope reusable. New work during cancellation is rejected. Returns: The number of live tasks present when cancellation began. |
| Method | `Dispose()` | Closes this scope before cancellation so cleanup callbacks cannot attach new work. |
| Method | `OnFailure()` | A failure closes a FailFast scope; supervisor members retain independent results. |
| Method | `Register(CoroutineHandle)` | Registers lifetime ownership before any user code runs. |
| Method | `Run(Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, string tag, CoroutinePriority priority, string group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool ignorePause, Coroutin...` | Starts a flow which can create explicitly owned children through its context. Returns: The identity, including when the factory fails synchronously. |
| Method | `Run(IEnumerator<IYieldInstruction> coroutine, string tag, CoroutinePriority priority, string group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool ignorePause, CoroutineFailurePolicy childFa...` | Starts an iterator owned by this scope. The first step executes synchronously. Returns: The new identity, or default for null or already-cancelled input. |
| Method | `Unregister(CoroutineHandle)` | Removes ownership before completion notification. |

### `CoroutineSlot` {#type-gframework-core-coroutine-coroutineslot}

One live generation; detached from indexes before user cleanup executes and recycled through a bounded pool.

> 热路径遍历与推进字段集中排布在对象前部，冷字段与诊断元数据置于后部以改善缓存行利用率。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `BodyCompleted` | Whether the iterator has ended and is joining children. |
| Property | `CancellationRequested` | Whether the flow's asynchronous operation token has been cancelled. |
| Property | `ChildrenCancellationRequested` | Whether descendants have received the terminal cancellation request. |
| Property | `EffectivePaused` | Whether this slot is effectively paused via its own `CoroutineSlot.Paused` flag or a paused ancestor. |
| Property | `Executing` | Whether user code is currently on the stack. |
| Property | `HasParkedTimer` | Whether this slot owns a parked timer wait (either scheduled in a heap or suspended while paused). |
| Property | `IgnorePause` | Whether host pause leaves this task running. |
| Property | `InActiveQueue` | Whether this slot currently belongs to its phase/priority active queue. |
| Property | `ParkedOnPushWait` | Whether this slot is currently parked on a push-mode wait instruction. |
| Property | `ParkedOnWaiter` | Whether this slot is currently parked on a live coroutine wait target instead of sitting in an active queue. |
| Property | `Paused` | Independent pause request, preserved when an ancestor resumes. |
| Property | `TimerIgnorePause` | Whether the parked timer uses the pause-ignoring clock. |
| Property | `TimerQueued` | Whether a live heap entry for the current `CoroutineSlot.TimerVersion` is counted in the scheduler's stage counter. |
| Property | `TimerRealtime` | Whether the parked timer uses the unscaled realtime clock. |
| Property | `TimerSuspended` | Whether the parked timer is currently suspended due to this slot or an ancestor being paused. |
| Method | `Reset()` | 重置所有字段并清空全部引用，避免池化槽位泄露枚举器、委托、作用域或集合引用。 |
| Field | `_flags` | Packed boolean state bits to keep hot-path slot memory compact. |
| Field | `AdditionalCancellationRegistrations` | Additional factory-provided lifetimes; allocated only when requested. |
| Field | `AdditionalCancellationTokens` | Intrinsic and additional lifetimes checked on the driver thread before any continuation advances. |
| Field | `CancellationRegistration` | External registration; its callback only enqueues an identity. |
| Field | `CancellationSource` | Lazily created cancellation source for task factories. |
| Field | `CancellationToken` | Token visible to task factories and descendants. |
| Field | `ChildFailurePolicy` | Child failure behavior, independent of the container's peer policy. |
| Field | `Children` | Children joined before successful completion; allocated lazily when the first child starts. |
| Field | `Enumerator` | The owned iterator, released exactly once. |
| Field | `ExecutionTimeMs` | Cumulative time spent inside iterator and instruction code. |
| Field | `Group` | Batch-management label without lifetime semantics. |
| Field | `Handle` | The identity checked after callbacks and snapshot traversal. |
| Field | `LastAdvancedTickId` | The scheduler update tick during which this slot was last advanced, preventing unbounded same-tick re-entry. |
| Field | `Next` | Intrusive active-queue next node. |
| Field | `Parent` | The direct owning flow, if any. |
| Field | `PendingResult` | Termination deferred until executing code unwinds. |
| Field | `Prev` | Intrusive active-queue previous node. |
| Field | `Priority` | Order within the phase. |
| Field | `PushWaitStage` | The stage counter that owns the current parked push wait. |
| Field | `PushWakeVersion` | Monotonic token invalidated whenever a push-mode wait is cancelled, replaced, or woken. |
| Field | `RaceGroup` | Optional race group notified immediately upon child finalization to cancel siblings. |
| Field | `Scope` | The common lifetime container. |
| Field | `Stage` | Current host phase. |
| Field | `StartedTimestamp` | Monotonic wall-clock lifetime origin. |
| Field | `Tag` | Diagnostic label without lifetime semantics. |
| Field | `TimerRemainingSeconds` | Remaining seconds saved while a parked timer is suspended. |
| Field | `TimerStage` | The stage whose clock owns the parked timer. |
| Field | `TimerVersion` | Monotonic token invalidated whenever a parked timer is suspended, cancelled, or woken. |
| Field | `TimerWakeTime` | The target monotonic wake time when `CoroutineSlot.HasParkedTimer` is true and `CoroutineSlot.TimerSuspended` is false. |
| Field | `Waiters` | Non-owning observers waiting for this task; allocated lazily when the first waiter attaches. |
| Field | `Waiting` | The current owned wait instruction. |
| Field | `WaitTarget` | The dependency installed by the current wait. |

### `CoroutineSlotFlags` {#type-gframework-core-coroutine-coroutineslotflags}

压缩在 `CoroutineSlot` 上的高频布尔状态位，减少槽位体积并提升大规模遍历时的缓存局部性。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `BodyCompleted` | 迭代器主体已结束，正在等待拥有的子协程收尾。 |
| Field | `CancellationRequested` | 已取消该协程上下文的异步取消源。 |
| Field | `ChildrenCancellationRequested` | 已向所有子协程发送终结取消请求。 |
| Field | `EffectivePaused` | 槽位因自身或存活祖先被暂停而处于有效暂停态，用于 O(1) 暂停查询与增量统计。 |
| Field | `Executing` | 用户迭代器或工厂代码当前位于调用栈上。 |
| Field | `HasParkedTimer` | 槽位拥有停泊定时器（位于最小堆中或因暂停而挂起）。 |
| Field | `IgnorePause` | 宿主暂停时仍继续推进该协程。 |
| Field | `InActiveQueue` | 槽位当前位于某个阶段与优先级的侵入式活跃队列中。 |
| Field | `None` | 无任何状态标志置位。 |
| Field | `ParkedOnPushWait` | 槽位停泊在推模式事件等待指令上，不位于活跃队列。 |
| Field | `ParkedOnWaiter` | 槽位停泊在另一个存活协程的等待观察者集合上。 |
| Field | `Paused` | 协程自身独立的暂停请求。 |
| Field | `TimerIgnorePause` | 停泊定时器使用忽略宿主暂停的单调时钟。 |
| Field | `TimerQueued` | 当前定时器版本在最小堆中持有已计数的活跃条目。 |
| Field | `TimerRealtime` | 停泊定时器使用真实时间单调时钟。 |
| Field | `TimerSuspended` | 停泊定时器当前因自身或祖先暂停而处于挂起态。 |

### `CoroutineSlotQueue` {#type-gframework-core-coroutine-coroutineslotqueue}

轻量级侵入式双向链表队列，直接复用 `CoroutineSlot` 上的链表指针，避免 `LinkedListNode<T>` 堆分配。

> 所有操作均假设在调度器驱动线程上执行。`CoroutineSlotQueue.AddLast(CoroutineSlot)` 与 `CoroutineSlotQueue.Remove(CoroutineSlot)` 通过 `CoroutineSlot.InActiveQueue` 保持幂等。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AddLast(CoroutineSlot slot)` | 将尚未入队的槽位追加到队尾。 |
| Method | `Remove(CoroutineSlot slot)` | 将槽位从队列中移除；若槽位当前不在活跃队列中则直接返回。 |
| Field | `Count` | 获取当前位于该队列中的节点数量。 |
| Field | `Head` | 获取队列头节点。 |
| Field | `Tail` | 获取队列尾节点。 |

### `CoroutineSnapshot` {#type-gframework-core-coroutine-coroutinesnapshot}

表示某个活跃协程在调度器中的只读运行快照。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoroutineSnapshot(CoroutineHandle Handle, CoroutineState State, CoroutinePriority Priority, string Tag, string Group, double StartTimeMs, bool IsWaiting, Type WaitingInstructionType, CoroutineExecutionStage ExecutionS...` | 表示某个活跃协程在调度器中的只读运行快照。 |
| Property | `ExecutionStage` | 当前执行阶段。 |
| Property | `ExecutionTimeMs` | 实际执行等待指令和枚举器代码的累计耗时。 |
| Property | `Group` | 可选分组。 |
| Property | `Handle` | 协程句柄。 |
| Property | `IgnorePause` | 是否忽略宿主暂停。 |
| Property | `IsWaiting` | 当前是否正被等待指令阻塞。 |
| Property | `LifetimeMs` | 单调时钟测量的存活时间，包含等待和暂停。 |
| Property | `Parent` | 拥有此任务的父流程；独立任务为空句柄。 |
| Property | `Priority` | 当前协程优先级。 |
| Property | `StartTimeMs` | 协程启动时间，单位为毫秒。 |
| Property | `State` | 当前协程状态。 |
| Property | `Tag` | 可选标签。 |
| Property | `WaitingInstructionType` | 当前等待指令的具体类型。 若协程当前未处于等待状态，则该值为 `null`。 |

### `CoroutineStatistics` {#type-gframework-core-coroutine-coroutinestatistics}

协程统计信息实现类 线程安全：使用 Interlocked 操作确保计数器的原子性

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ActiveCount` | Inherited documentation. |
| Property | `AverageExecutionTimeMs` | Inherited documentation. |
| Property | `AverageLifetimeMs` | Inherited documentation. |
| Property | `LastUpdateElapsedMs` | Inherited documentation. |
| Property | `MaxExecutionTimeMs` | Inherited documentation. |
| Property | `MaxLifetimeMs` | Inherited documentation. |
| Property | `PausedCount` | Inherited documentation. |
| Property | `TotalCancelled` | Inherited documentation. |
| Property | `TotalCompleted` | Inherited documentation. |
| Property | `TotalFailed` | Inherited documentation. |
| Property | `TotalStarted` | Inherited documentation. |
| Method | `GenerateReport()` | Inherited documentation. |
| Method | `GetCountByPriority(CoroutinePriority)` | Inherited documentation. |
| Method | `GetCountByTag(string)` | Inherited documentation. |
| Method | `RecordComplete(double executionTimeMs, CoroutinePriority priority, string tag)` | 记录协程完成 |
| Method | `RecordFailure(CoroutinePriority priority, string tag)` | 记录协程失败 |
| Method | `RecordStart(CoroutinePriority priority, string tag)` | 记录协程启动 |
| Method | `RecordTermination(CoroutineCompletionStatus status, double executionTimeMs, double lifetimeMs, CoroutinePriority priority, string tag)` | Records every terminal path with consistent active-label accounting and separate wall-clock lifetime. |
| Method | `Reset()` | Inherited documentation. |

### `ICoroutineCompletionConsumer` {#type-gframework-core-coroutine-icoroutinecompletionconsumer}

消费已经观察到完成的异步等待结果，避免完成发生在 Update 与 IsDone 之间时丢失失败或取消。

> 调度器只在 IsDone 返回 true 后调用，不重复推进等待指令或触发业务回调。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ConsumeCompletion()` | 在驱动线程消费终结结果，并传播原始失败或取消；调用时底层操作必须已经完成。 |

### `ICoroutineCompletionStatusSource` {#type-gframework-core-coroutine-icoroutinecompletionstatussource}

Preserves a known task outcome when its original exception type also represents cooperative cancellation.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CompletionStatus` | The underlying operation's explicit status; Unknown leaves classification to the coroutine exception contract. |

## `GFramework.Core.Coroutine.Async` {#ns-gframework-core-coroutine-async}

### `PooledFrameValueTaskSource` {#type-gframework-core-coroutine-async-pooledframevaluetasksource}

面向单驱动线程协程调度器的可池化 `IValueTaskSource` 等待器， 支持帧数、缩放/真实时间延迟与谓词等待，在稳态循环下避免 `TaskCompletionSource` 与状态机分配。

> `ManualResetValueTaskSourceCore<T>.Version` 作为 `ValueTask` 令牌守卫， `PooledFrameValueTaskSource.Generation` 防止已回收实例被旧取消回调或定时器堆墓碑条目误操作。 所有完成回调均在驱动线程内联执行（`ManualResetValueTaskSourceCore<T>.RunContinuationsAsynchronously` 为 `false`）。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Token` | 获取与当前代际关联的 `ValueTask` 令牌。 |
| Method | `GetResult(short)` | Inherited documentation. |
| Method | `GetStatus(short)` | Inherited documentation. |
| Method | `Initialize(CoroutineScheduler owner, CoroutineExecutionStage stage, bool ignorePause, bool realtime, WaitKind kind, int remainingFrames, double wakeTime, Func<bool> predicate, CancellationToken cancellationToken)` | 将池化等待器初始化为新的等待请求。 |
| Method | `OnCompleted(Action<object>, object, short, ValueTaskSourceOnCompletedFlags)` | Inherited documentation. |
| Method | `ReleaseRegistration()` | 释放取消注册并清空所有引用字段，准备在 `PooledFrameValueTaskSource.GetResult(short)` 后回池复用。 |
| Method | `ResetForPool()` | 重置内核并清空全部引用字段，确保回池后不持有外部对象或委托。 |
| Method | `TrySetCanceled(CancellationToken cancellationToken)` | 在驱动线程上以取消状态完成该等待器。 |
| Method | `TrySetCompleted()` | 在驱动线程上以成功状态完成该等待器。 |
| Method | `TrySetException(Exception exception)` | 在驱动线程上以异常状态完成该等待器。 |
| Field | `CancellationRegistration` | 外部取消令牌注册句柄。 |
| Field | `CancellationToken` | 外部取消令牌。 |
| Field | `Completed` | 指示该等待器是否已经向 `PooledFrameValueTaskSource._core` 交付了终态。 |
| Field | `Detached` | 指示该等待器是否已脱离所有调度器队列与定时器堆。 |
| Field | `EnrolledTickId` | 在驱动线程推进中创建该等待器时的 tick 编号，防止同帧被提前消费。 |
| Field | `Generation` | 当前等待器的代际编号，用于隔离过期取消与堆墓碑。 |
| Field | `IgnorePause` | 指示宿主暂停时是否仍推进该等待器。 |
| Field | `InQueue` | 指示该等待器当前是否挂接在帧或谓词侵入式队列中。 |
| Field | `Kind` | 获取或设置当前等待类型。 |
| Field | `Next` | 获取或设置侵入式等待队列的后继指针。 |
| Field | `Predicate` | 用于 `WaitKind.Predicate` 的轮询条件。 |
| Field | `Prev` | 获取或设置侵入式等待队列的前驱指针。 |
| Field | `Realtime` | 指示延迟等待是否使用真实时间时钟。 |
| Field | `RemainingFrames` | 剩余等待帧数（用于 `WaitKind.Frames`）。 |
| Field | `Stage` | 指示该等待器是否属于调度器当前推进的宿主阶段。 |
| Field | `TimerQueued` | 指示该等待器当前是否在异步定时器堆中占有一条有效计数。 |
| Field | `WakeTime` | 目标唤醒时间戳（用于 `WaitKind.Delay`）。 |

### `PooledFrameValueTaskSource.WaitKind` {#type-gframework-core-coroutine-async-pooledframevaluetasksource-waitkind}

描述当前等待器所驱动的异步等待模式。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Delay` | 等待缩放或真实单调时钟到达目标唤醒时刻。 |
| Field | `Frames` | 等待指定数量的阶段推进帧。 |
| Field | `Predicate` | 每帧评估谓词直到返回 `true`。 |

## `GFramework.Core.Coroutine.Extensions` {#ns-gframework-core-coroutine-extensions}

### `CoroutineComposeExtensions` {#type-gframework-core-coroutine-extensions-coroutinecomposeextensions}

组合协程，并将内部枚举器的释放责任转交给组合结果。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Then(IEnumerator<IYieldInstruction> first, Action next)` | 等待首个协程自然结束后执行动作；取消或失败时不执行动作。 Returns: 拥有内部枚举器的组合结果。 |
| Method | `Then(IEnumerator<IYieldInstruction> first, IEnumerator<IYieldInstruction> second)` | 顺序执行两个协程；提前停止时也释放尚未开始的后续枚举器。 Returns: 拥有两个内部枚举器的组合结果。 |

### `CoroutineExtensions` {#type-gframework-core-coroutine-extensions-coroutineextensions}

协程相关的扩展方法

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ExecuteAfter(double delay, Action action)` | 在指定延迟后执行动作的协程 Returns: 协程枚举器 |
| Method | `ParallelCoroutines(CoroutineContext context, IEnumerator<IYieldInstruction>[] coroutines)` | 并行运行当前流程的子任务，并保留结构化父子取消与失败策略。 Returns: 等待全部子任务收尾的枚举器。 |
| Method | `RepeatEvery(double interval, Action action, int? count)` | 在指定时间间隔内重复执行动作的协程 Returns: 协程枚举器 |
| Method | `Sequence(IEnumerator<IYieldInstruction>[] coroutines)` | 顺序执行多个协程，并拥有所有传入枚举器的释放责任。 Returns: 协程枚举器 |
| Method | `WaitForSecondsWithProgress(double totalTime, Action<float> onProgress)` | 带进度回调的等待协程 Returns: 协程枚举器 |

### `OwnedCoroutineEnumerator` {#type-gframework-core-coroutine-extensions-ownedcoroutineenumerator}

顺序组合枚举器的唯一资源所有者，连尚未开始的后续枚举器也会释放。

> 使用显式枚举器代替迭代器 finally，保证开始前释放、异常和取消路径行为一致。 多个资源释放失败会汇总，避免后续资源因前一个异常而泄漏。 当前持有的任一枚举器取消时终止整个组合；自然结束的组件在释放前解除取消关联，后续取消不影响剩余步骤。 取消回调只操作托管令牌源，不访问宿主或调度器。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `OwnedCoroutineEnumerator(IReadOnlyList<IEnumerator<IYieldInstruction>> coroutines, Action onCompleted)` | 转交一组枚举器的所有权，并复制集合以防调用方随后修改数组。 |
| Property | `CancellationToken` | 按需链接当前持有枚举器的生命周期；普通组合不分配取消令牌源。 |
| Property | `CompletionStatus` | 将内部操作已经确认的失败分类传递给外层组合和调度器。 |
| Property | `Current` | Inherited documentation. |
| Property | `Current` | Inherited documentation. |
| Method | `Dispose()` | 释放所有仍持有的枚举器；不会执行完成动作。 |
| Method | `DisposeAll(Exception)` | 在尝试释放每一项资源后汇总主异常与清理异常。 |
| Method | `MoveNext()` | Inherited documentation. |
| Method | `Reset()` | Inherited documentation. |

### `TaskCoroutineExtensions` {#type-gframework-core-coroutine-extensions-taskcoroutineextensions}

Task与协程之间的扩展方法

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AsCoroutineInstruction(Task task)` | 将Task转换为协程等待指令 Returns: 等待Task的协程指令 |
| Method | `AsCoroutineInstruction<T>(Task<T> task)` | 将泛型Task转换为协程等待指令 Returns: 等待Task的协程指令 |
| Method | `StartTaskAsCoroutine(CoroutineScheduler scheduler, Func<CancellationToken, Task> taskFactory, CancellationToken cancellationToken)` | 在流程内创建 Task，并把流程生命周期令牌传给底层操作。 Returns: 观察任务结果的协程句柄。 |
| Method | `StartTaskAsCoroutine(CoroutineScheduler scheduler, Task task)` | 在调度器中观察已有 Task，并等待其真实终结结果。 Returns: 协程句柄 |
| Method | `StartTaskAsCoroutine(CoroutineScope scope, Func<CancellationToken, Task> taskFactory, CancellationToken cancellationToken)` | 在指定作用域中创建响应生命周期取消的 Task。 Returns: 观察任务结果的协程句柄。 |
| Method | `StartTaskAsCoroutine<T>(CoroutineScheduler scheduler, Task<T> task)` | 在调度器中观察已有泛型 Task，并等待其真实终结结果。 Returns: 协程句柄 |
| Method | `ToCoroutineEnumerator(Task task)` | 将Task转换为协程枚举器 Returns: 协程枚举器 |
| Method | `ToCoroutineEnumerator<T>(Task<T> task)` | 将泛型Task转换为协程枚举器 Returns: 协程枚举器 |
| Method | `WaitForTaskEnumerator(Task)` | 在普通手工枚举与调度器推进两种路径中都观察 Task 的真实终结结果。 |

## `GFramework.Core.Coroutine.Instructions` {#ns-gframework-core-coroutine-instructions}

### `AsyncOperation` {#type-gframework-core-coroutine-instructions-asyncoperation}

把外部完成通知同时暴露为协程等待与标准 Task awaiter。

> 完成可以由任意线程竞争，首次终结获胜。Task 管理延续注册及异常传播； 异步延续不会在设置结果的线程内联执行。引擎对象仍须由宿主线程访问。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CompletionStatus` | 保留显式失败与显式取消的区别，即使失败异常本身是 OperationCanceledException。 |
| Property | `IsCompleted` | 获取外部操作是否已成功、失败或取消。 |
| Property | `IsDone` | Inherited documentation. |
| Property | `Task` | 获取可重复等待且保留终结结果的任务。 |
| Method | `ConsumeCompletion()` | Inherited documentation. |
| Method | `GetAwaiter()` | 返回标准 Task awaiter，避免复制延续竞争和结果传播逻辑。 Returns: 由 Task 实现的 awaiter。 |
| Method | `SetCanceled(CancellationToken cancellationToken)` | 尝试以取消状态终结操作。 |
| Method | `SetCompleted()` | 尝试完成操作；重复或竞争的终结请求不会覆盖已有结果。 |
| Method | `SetException(Exception exception)` | 尝试以异常终结操作。 |
| Method | `Update(double)` | Inherited documentation. |

### `AwaitCoroutine` {#type-gframework-core-coroutine-instructions-awaitcoroutine}

等待已有协程，并将目标的失败或取消传播给等待者。

> 与 Join 相同，该指令不拥有或取消目标任务。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AwaitCoroutine(CoroutineScheduler scheduler, CoroutineHandle handle)` | 等待已有协程，并将目标的失败或取消传播给等待者。 |

### `CoroutineYield` {#type-gframework-core-coroutine-instructions-coroutineyield}

提供可跨协程安全复用的无状态等待指令实例，避免热路径重复堆分配。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `NextFrame` | 获取无状态的下一帧等待指令单例。 |
| Property | `SwitchToDeferred` | 获取切换到 `CoroutineExecutionStage.Deferred` 阶段的无状态等待指令单例。 |
| Property | `SwitchToFixedUpdate` | 获取切换到 `CoroutineExecutionStage.FixedUpdate` 阶段的无状态等待指令单例。 |
| Property | `SwitchToUpdate` | 获取切换到 `CoroutineExecutionStage.Update` 阶段的无状态等待指令单例。 |
| Method | `SwitchTo(CoroutineExecutionStage stage)` | 根据目标执行阶段返回可复用的 `CoroutineYield.SwitchTo(CoroutineExecutionStage)` 单例实例。 Returns: 对应的无状态阶段切换指令。 |

### `CoroutineYield.StatelessNextFrameInstruction` {#type-gframework-core-coroutine-instructions-coroutineyield-statelessnextframeinstruction}

始终报告已就绪的无状态单帧指令实现。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `IsDone` | Inherited documentation. |
| Method | `Update(double)` | Inherited documentation. |

### `Delay` {#type-gframework-core-coroutine-instructions-delay}

延迟等待指令，实现IYieldInstruction接口，用于协程中的时间延迟

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Delay(double seconds)` | 延迟等待指令，实现IYieldInstruction接口，用于协程中的时间延迟 |
| Property | `IsDone` | 获取延迟是否完成 |
| Property | `RemainingSeconds` | 获取当前剩余等待秒数，供调度器将定时器压入最小堆。 |
| Method | `CompleteTimer()` | 由调度器在最小堆定时到期时直接标记完成。 |
| Method | `SetRemainingSeconds(double remaining)` | 由调度器在定时器从最小堆退回活跃队列时写回精确剩余秒数。 |
| Method | `Update(double deltaTime)` | 更新延迟计时器 |
| Field | `_remaining` | 剩余等待时间 |

### `IPushWakeYieldInstruction` {#type-gframework-core-coroutine-instructions-ipushwakeyieldinstruction}

支持推模式唤醒的内部等待指令契约，允许调度器在等待尚未完成时将协程移出活跃队列， 仅在事件源触发时经由无锁队列安全唤醒。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ClearWake()` | 解除已注册的唤醒回调引用，供调度器在取消、替换或终结时调用。 |
| Method | `TryRegisterWake(Action<object> callback, object state)` | 尝试注册一次性唤醒回调；若指令已完成或已释放则必须返回 `false`。 Returns: 成功挂载唤醒回调时返回 `true`；否则返回 `false`。 |

### `JoinCoroutine` {#type-gframework-core-coroutine-instructions-joincoroutine}

等待已启动的协程并保存其结果，不取得目标任务的生命周期所有权。

> 取消等待者不会取消目标。结果由调度器主动交付，因此完成历史淘汰不会使等待挂起。 若需要失败或取消向等待者传播，请使用 `AwaitCoroutine`。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `JoinCoroutine(CoroutineScheduler scheduler, CoroutineHandle handle, bool propagateFailure)` | 等待已启动的协程并保存其结果，不取得目标任务的生命周期所有权。 |
| Property | `Handle` | 获取等待的句柄。 |
| Property | `IsDone` | Inherited documentation. |
| Property | `PropagateFailure` | 获取结果交付后是否需要传播失败和取消。 |
| Property | `Result` | 获取最终结果；完成前返回 Unknown。 |
| Property | `Scheduler` | 获取目标所属调度器，供安装等待依赖时验证边界。 |
| Method | `Complete(CoroutineResult result)` | 由调度器交付一次最终结果。 |
| Method | `Update(double)` | Inherited documentation. |

### `SwitchTo` {#type-gframework-core-coroutine-instructions-switchto}

将协程移动到指定宿主阶段，并保持该阶段直到再次显式切换。

> 调度器验证宿主支持该阶段；恢复发生在目标阶段的下一次推进中。 Deferred 表示延迟调用阶段，不表示渲染完成。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SwitchTo(CoroutineExecutionStage stage)` | 将协程移动到指定宿主阶段，并保持该阶段直到再次显式切换。 |
| Property | `IsDone` | Inherited documentation. |
| Property | `Stage` | 获取切换目标；调度器负责解释该值并移动协程。 |
| Method | `Update(double)` | Inherited documentation. |

### `WaitForAllCoroutines` {#type-gframework-core-coroutine-instructions-waitforallcoroutines}

等待所有协程完成的等待指令

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForAllCoroutines(CoroutineScheduler scheduler, IReadOnlyList<CoroutineHandle> handles)` | 等待所有协程完成的等待指令 |
| Property | `IsDone` | 获取一个值，指示所有协程是否已完成执行 Returns: 当所有协程都已完成时返回true，否则返回false |
| Method | `Update(double deltaTime)` | 更新方法，在每一帧调用 |

### `WaitForAnyCoroutine` {#type-gframework-core-coroutine-instructions-waitforanycoroutine}

等待一组协程中的任意一个完成（不再存活），并记录首个观察到的完成索引与句柄。

> 完成检查使用零分配索引循环，仅在调度器驱动线程使用。该指令本身不拥有或取消其余未完成的协程； 需要结构化取消败者子协程时，请使用 `CoroutineContext.WhenAny(IEnumerable<IEnumerator<IYieldInstruction>>)`。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForAnyCoroutine(CoroutineScheduler scheduler, IReadOnlyList<CoroutineHandle> handles)` | 创建等待任意协程完成的指令。 |
| Property | `CompletedHandle` | 获取首个观察到完成的协程句柄；尚未完成时为 `default`。 |
| Property | `CompletedIndex` | 获取首个观察到完成的协程在 `handles` 中的索引；尚未完成时为 `-1`。 |
| Property | `IsDone` | 获取一个值，指示列表中是否至少有一个协程已不再存活。 |
| Method | `Update(double deltaTime)` | 更新方法；该指令在读取 `WaitForAnyCoroutine.IsDone` 时直接完成检查。 |

### `WaitForConditionChange` {#type-gframework-core-coroutine-instructions-waitforconditionchange}

等待条件状态发生变化的指令 当条件从一种状态切换到另一种状态时完成

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForConditionChange(Func<bool> conditionGetter, bool waitForTransitionTo)` | 等待条件状态发生变化的指令 当条件从一种状态切换到另一种状态时完成 |
| Property | `IsDone` | 获取等待是否已完成（条件发生了期望的状态转换） |
| Method | `Update(double deltaTime)` | 更新方法，检测条件变化 |

### `WaitForCoroutine` {#type-gframework-core-coroutine-instructions-waitforcoroutine}

启动并等待一个归属于当前流程的子协程。

> 该指令只能使用一次。父取消会取消子任务，子失败通过当前流程的失败路径传播。 等待已经启动且不属于本流程的句柄时使用 JoinCoroutine 或 AwaitCoroutine。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForCoroutine(IEnumerator<IYieldInstruction> coroutine)` | 启动并等待一个归属于当前流程的子协程。 |
| Property | `Coroutine` | 获取内部协程枚举器 |
| Property | `IsDone` | 获取当前等待的协程是否已完成 |
| Property | `Result` | 获取子协程的终结结果；结束前为 Unknown。 |
| Method | `Complete(CoroutineResult result)` | 在唤醒前交付子协程结果，显式等待不受 Supervisor 故障隔离策略影响。 |
| Method | `Update(double delta)` | 更新方法，用于处理协程等待逻辑 |

### `WaitForEvent<TEvent>` {#type-gframework-core-coroutine-instructions-waitforevent-1}

等待首次事件，并在调度线程推进或释放时注销监听器。

> 事件回调允许来自其他线程，仅发布数据；它不操作调度器或注销事件总线。 Dispose 与事件竞争时，由先取得锁的一方决定是否接收数据。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForEvent(IEventBus eventBus)` | 订阅事件。指令从创建起拥有订阅，调用方须交给调度器或主动释放。 |
| Property | `EventData` | 获取首次收到的事件数据；未收到事件时为默认值。 |
| Property | `IsDone` | Inherited documentation. |
| Method | `ClearWake()` | Inherited documentation. |
| Method | `Dispose()` | Inherited documentation. |
| Method | `OnEventTriggered(TEvent)` | 只发布首次事件；volatile 完成位使读取方能观察完整的数据写入。 |
| Method | `StopIfPending()` | 关闭尚未完成的等待，供超时包装器与事件回调原子地竞争结果。 Returns: 若关闭时尚未收到事件，则返回 true。 |
| Method | `TryRegisterWake(Action<object>, object)` | Inherited documentation. |
| Method | `Update(double)` | Inherited documentation. |

### `WaitForEventWithTimeout<TEvent>` {#type-gframework-core-coroutine-instructions-waitforeventwithtimeout-1}

等待事件或超时，并拥有所包装事件订阅的释放责任。

> Update 和 Dispose 应由同一调度线程调用；事件回调可以来自其他线程。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForEventWithTimeout(WaitForEvent<TEvent> waitForEvent, float timeout)` | 等待事件或超时，并拥有所包装事件订阅的释放责任。 |
| Property | `EventData` | 获取接收到的事件数据。 |
| Property | `IsDone` | Inherited documentation. |
| Property | `IsTimeout` | 获取事件尚未到达时是否达到超时。 |
| Method | `Dispose()` | 在完成、超时、取消或外部释放时解除内部事件订阅。 |
| Method | `Update(double)` | Inherited documentation. |

### `WaitForFrames` {#type-gframework-core-coroutine-instructions-waitforframes}

等待指定帧数的等待指令类

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForFrames(int frames)` | 等待指定帧数的等待指令类 |
| Property | `IsDone` | 获取等待是否完成的状态 |
| Method | `Update(double deltaTime)` | 更新方法，在每一帧调用时减少剩余帧数 |
| Field | `_remaining` | 剩余等待帧数 |

### `WaitForMultipleEvents<TEvent1, TEvent2>` {#type-gframework-core-coroutine-instructions-waitformultipleevents-2}

等待两个事件中的首个事件，原子地保留胜出的数据与事件编号。

> 回调只捕获数据；注册和注销由创建或驱动线程完成，不从事件回调进入调度器。 调用方须将该指令交给调度器或主动 Dispose。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForMultipleEvents(IEventBus eventBus)` | 订阅两种事件；第二个注册失败时也释放第一个注册。 |
| Property | `FirstEventData` | 获取第一种事件的数据；仅第一种事件胜出时有值。 |
| Property | `IsDone` | Inherited documentation. |
| Property | `SecondEventData` | 获取第二种事件的数据；仅第二种事件胜出时有值。 |
| Property | `TriggeredBy` | 获取首次事件编号：0 为尚未触发，1 或 2 为胜出的事件。 |
| Method | `Dispose()` | 原子地停止接收事件，并尝试释放两项订阅；重复释放不重复注销。 |
| Method | `OnFirstEvent(TEvent1)` | 在首次事件获胜后发布第一种事件数据。 |
| Method | `OnSecondEvent(TEvent2)` | 在首次事件获胜后发布第二种事件数据。 |
| Method | `Update(double)` | Inherited documentation. |

### `WaitForNextFrame` {#type-gframework-core-coroutine-instructions-waitfornextframe}

等待下一帧的指令（与WaitOneFrame功能相同，提供另一种命名选择） 用于需要明确表达"等待到下一帧开始"的场景

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `IsDone` | 获取当前等待指令是否已完成 |
| Method | `Update(double deltaTime)` | 更新方法，在下一帧被调用时将完成状态设置为true |

### `WaitForPredicate` {#type-gframework-core-coroutine-instructions-waitforpredicate}

通用谓词等待指令 支持自定义比较逻辑，可以替代 WaitUntil 和 WaitWhile

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForPredicate(Func<bool> predicate, bool waitForTrue)` | 通用谓词等待指令 支持自定义比较逻辑，可以替代 WaitUntil 和 WaitWhile |
| Property | `IsDone` | 获取协程指令是否已完成 |
| Method | `Update(double deltaTime)` | 更新协程状态 |

### `WaitForProgress` {#type-gframework-core-coroutine-instructions-waitforprogress}

带进度回调的等待指令

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForProgress(double duration, Action<float> onProgress)` | 初始化等待进度指令 |
| Property | `IsDone` | 获取等待是否已完成 |
| Method | `Update(double deltaTime)` | 更新方法 |

### `WaitForSecondsRealtime` {#type-gframework-core-coroutine-instructions-waitforsecondsrealtime}

基于真实时间的等待指令（不受时间缩放影响） 适用于需要精确计时的场景，如UI动画、计时器等

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForSecondsRealtime(double seconds)` | 基于真实时间的等待指令（不受时间缩放影响） 适用于需要精确计时的场景，如UI动画、计时器等 |
| Property | `IsDone` | 获取延迟是否完成 |
| Property | `RemainingSeconds` | 获取当前剩余等待秒数，供调度器将定时器压入最小堆。 |
| Method | `CompleteTimer()` | 由调度器在最小堆定时到期时直接标记完成。 |
| Method | `Update(double deltaTime)` | 更新延迟计时器（使用真实时间） |
| Field | `_remaining` | 剩余等待时间（真实时间） |

### `WaitForSecondsScaled` {#type-gframework-core-coroutine-instructions-waitforsecondsscaled}

受时间缩放影响的等待指令 明确表示会受到游戏时间缩放的影响

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForSecondsScaled(double seconds)` | 受时间缩放影响的等待指令 明确表示会受到游戏时间缩放的影响 |
| Property | `IsDone` | 获取延迟是否完成 |
| Property | `RemainingSeconds` | 获取当前剩余等待秒数，供调度器将定时器压入最小堆。 |
| Method | `CompleteTimer()` | 由调度器在最小堆定时到期时直接标记完成。 |
| Method | `SetRemainingSeconds(double remaining)` | 由调度器在定时器从最小堆退回活跃队列时写回精确剩余秒数。 |
| Method | `Update(double deltaTime)` | 更新延迟计时器（受时间缩放影响） |
| Field | `_remaining` | 剩余等待时间（受时间缩放影响） |

### `WaitForTask` {#type-gframework-core-coroutine-instructions-waitfortask}

在调度线程上等待 Task，并传播其失败或取消。

> 仅观察传入任务，不拥有或取消它；停止协程不会取消外部 Task。 直接读取完成状态无需分配延续，也不会从后台线程调用调度器。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForTask(Task task)` | 在调度线程上等待 Task，并传播其失败或取消。 |
| Property | `CompletionStatus` | 保留底层 Task 的终结分类，避免把 Faulted Task 中的取消异常误判为正常取消。 |
| Property | `Exception` | 获取任务持有的异常；该属性不重新抛出异常。 |
| Property | `IsDone` | Inherited documentation. |
| Method | `ConsumeCompletion()` | Inherited documentation. |
| Method | `Update(double)` | Inherited documentation. |

### `WaitForTask<T>` {#type-gframework-core-coroutine-instructions-waitfortask-1}

等待带返回值的 Task，并在调度线程上传播任务失败或取消。

> 该等待不拥有外部任务的取消权。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitForTask(Task<T> task)` | 等待带返回值的 Task，并在调度线程上传播任务失败或取消。 |
| Property | `CompletionStatus` | 向调度器交付底层 Task 的真实分类，不根据异常类型推断取消。 |
| Property | `Exception` | 获取任务持有的异常；该属性不重新抛出异常。 |
| Property | `IsDone` | Inherited documentation. |
| Property | `Result` | 获取已完成任务的结果。未完成时明确失败，避免阻塞游戏线程。 |
| Method | `ConsumeCompletion()` | Inherited documentation. |
| Method | `Update(double)` | Inherited documentation. |

### `WaitOneFrame` {#type-gframework-core-coroutine-instructions-waitoneframe}

表示等待一帧的等待指令实现 实现IYieldInstruction接口，用于协程中等待一个游戏帧的执行

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `IsDone` | 获取当前等待指令是否已完成 |
| Method | `Update(double deltaTime)` | 更新方法，在每一帧被调用时将完成状态设置为true |

### `WaitUntil` {#type-gframework-core-coroutine-instructions-waituntil}

表示一个等待直到指定条件满足的协程指令

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitUntil(Func<bool> predicate)` | 表示一个等待直到指定条件满足的协程指令 |
| Property | `IsDone` | 获取协程指令是否已完成 |
| Method | `Update(double deltaTime)` | 更新协程状态（此实现中不需要处理时间） |

### `WaitUntilOrTimeout` {#type-gframework-core-coroutine-instructions-waituntilortimeout}

带超时的条件等待指令 当条件满足或超时时间到达时完成

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitUntilOrTimeout(Func<bool> predicate, double timeoutSeconds)` | 带超时的条件等待指令 当条件满足或超时时间到达时完成 |
| Property | `ConditionMet` | 获取是否因条件满足而完成 |
| Property | `IsDone` | 获取等待是否已完成（条件满足或超时） |
| Property | `IsTimedOut` | 获取是否因超时而完成 |
| Method | `Update(double deltaTime)` | 更新方法，累计时间和检查条件 |

### `WaitWhile` {#type-gframework-core-coroutine-instructions-waitwhile}

表示一个等待条件为假时才完成的协程指令

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WaitWhile(Func<bool> predicate)` | 表示一个等待条件为假时才完成的协程指令 |
| Property | `IsDone` | 获取协程指令是否已完成 当谓词函数返回false时，表示条件不再满足，指令完成 |
| Method | `Update(double deltaTime)` | 更新协程状态（此实现中为空方法） |

## `GFramework.Core.Diagnostics` {#ns-gframework-core-diagnostics}

### `DiagnosticCrashReport` {#type-gframework-core-diagnostics-diagnosticcrashreport}

脱敏后的异常与崩溃留痕报告（序列化至 `crash_report.json`）。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticCrashReport(DateTime OccurredUtc, string SessionId, string ExceptionType, string Message, string StackTrace, string ContextSummary)` | 脱敏后的异常与崩溃留痕报告（序列化至 `crash_report.json`）。 |
| Property | `ContextSummary` | 可选的脱敏业务上下文摘要。 |
| Property | `ExceptionType` | 脱敏后的异常类型全名。 |
| Property | `Message` | 脱敏后的异常消息。 |
| Property | `OccurredUtc` | 异常捕获 UTC 时间。 |
| Property | `SessionId` | 所属会话标识符。 |
| Property | `StackTrace` | 脱敏后的异常调用栈与详情。 |

### `DiagnosticEventRingBuffer` {#type-gframework-core-diagnostics-diagnosticeventringbuffer}

线程安全的有界结构化诊断事件环形缓冲区（通过 `DiagnosticTextSanitizer.SanitizePathAndSecrets(string)` 自动执行 UTF-8 BOM 清理与用户主目录路径脱敏，并分配单调递增序列号）。

> 线程安全契约：所有公开方法通过内部互斥锁保护，可在任意业务、存储或宿主线程安全记录事件并供诊断包导出线程读取快照。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticEventRingBuffer(int capacity)` | 使用指定容量初始化结构化诊断事件环形缓冲区。 |
| Property | `Capacity` | 获取缓冲区最大保留条数。 |
| Property | `LatestSequence` | 获取最近一次记录事件的单调序列号；尚未记录时为 `0`。 |
| Method | `Clear(bool resetSequence)` | 清空当前缓冲中的所有事件条目。 |
| Method | `GetSince(long sinceSequence)` | 获取序列号严格大于 `sinceSequence` 的新增诊断事件副本。 Returns: 新增事件条目数组。 |
| Method | `Record(string category, string severity, string message, DateTime? timestampUtc)` | 记录一条脱敏后的结构化诊断事件；空或纯空白消息将被忽略。 Returns: 成功入队时返回对应条目；空白消息返回 `null`。 |
| Method | `Snapshot()` | 获取当前缓冲区内保留的全部诊断事件副本（按序列号升序排列）。 Returns: 事件条目数组。 |

### `DiagnosticExportWatermark` {#type-gframework-core-diagnostics-diagnosticexportwatermark}

线程安全的单调诊断包导出水位游标管理器： 在并发或连续导出场景下分配严格递增的导出序号，并在导出成功后单调推进告警、卡顿、事件与引擎日志字节偏移水位。

> 线程安全契约：所有公开方法均受内部互斥锁保护；`DiagnosticExportWatermark.Commit(int, DateTime, long, long, long, long)` 忽略过期序号（`exportIndex < _lastCommittedExportIndex`）， 确保乱序完成的后台导出任务不会倒退已提交的水位游标。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Capture()` | 捕获当前已提交的水位游标只读快照。 Returns: 当前水位游标快照。 |
| Method | `Commit(int exportIndex, DateTime exportedUtc, long lastAlertSequence, long lastHitchSequence, long lastEventSequence, long engineLogByteOffset)` | 在导出写盘成功后提交本次已覆盖的水位边界；若已有更新序号的导出先一步提交，则忽略该过期提交以防止水位倒退。 Returns: 水位已更新返回 `true`；过期序号被忽略返回 `false`。 |
| Method | `ReserveNextExport()` | 为即将执行的新一次诊断导出预分配下一个单调递增导出序号，并返回导出前的已提交水位快照。 Returns: 包含新分配导出序号与上次已提交水位快照的元组。 |
| Method | `Reset()` | 将导出序号与全部增量水位重置为初始状态。 |

### `DiagnosticSessionJournal` {#type-gframework-core-diagnostics-diagnosticsessionjournal}

跨会话持久化诊断日志器： 在 `<rootDir>/sessions/<SessionId>/` 目录结构下原子管理会话元数据、 崩溃报告、滚动保留策略与上次异常退出检测，所有文件统一以无 BOM 的 UTF-8 编码落盘。

> 线程安全与多实例契约：所有公开方法均可跨线程安全调用（内部通过互斥锁保护元数据更新与原子替换写入）； 每个活动会话在调用 `DiagnosticSessionJournal.StartSession(string)` 时持有专属锁文件（`.active.lock`）， 因此共享同一诊断根目录的多个并发实例不会将彼此的活动会话误判为异常退出或提前清理。 正常退出前应调用 `DiagnosticSessionJournal.MarkCleanShutdown()`，并在实例生命周期结束时调用 `DiagnosticSessionJournal.Dispose()` 释放活动锁； `DiagnosticSessionJournal.WriteCrashReport(Exception, string)` 捕获格式化、脱敏、序列化与文件系统等非致命异常，保证永不向外抛出，适合在未处理异常处理器或退出钩子中直接调用。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticSessionJournal(string rootDirectory, int maxRetainedSessions, string sessionId, DateTime? startedUtc)` | 初始化跨会话诊断日志器。 |
| Property | `CurrentMetadata` | 获取当前会话最新落盘的元数据快照；在调用 `DiagnosticSessionJournal.StartSession(string)` 之前可能为 `null`。 |
| Property | `MaxRetainedSessions` | 获取最多保留的会话目录数量上限。 |
| Property | `PreviousUncleanSession` | 获取启动当前会话时检测到的最近一次异常退出会话元数据；若所有历史会话均正常退出则为 `null`。 |
| Property | `RootDirectory` | 获取诊断根目录的完整规范路径。 |
| Property | `SessionDirectory` | 获取当前会话目录的完整路径。 |
| Property | `SessionId` | 获取当前会话标识符。 |
| Property | `SessionsRootDirectory` | 获取所有会话目录所在的 `sessions` 目录完整路径。 |
| Property | `StartedUtc` | 获取当前会话启动 UTC 时间。 |
| Method | `Dispose()` | 释放当前会话持有的活动锁文件句柄（幂等）。不会主动将未调用 `DiagnosticSessionJournal.MarkCleanShutdown()` 的会话标记为正常退出。 |
| Method | `EnumerateRecentSessions(int maxCount, bool excludeCurrent)` | 按时间从新到旧枚举最近的诊断会话快照，并自动剥离产物文本中的 UTF-8 BOM。 Returns: 按启动时间降序排列的只读会话快照列表。 |
| Method | `GenerateSessionId(DateTime? utcNow)` | 按 `yyyyMMdd_HHmmss_<4hex>` 约定生成新的会话标识符。 Returns: 格式规范且文件系统安全的会话标识符。 |
| Method | `MarkCleanShutdown()` | 线程安全地将当前会话标记为正常退出，原子更新 `meta.json` 的退出时间与状态，并释放当前会话活动锁。 |
| Method | `StartSession(string appVersion)` | 启动当前诊断会话：创建会话目录并持有活动锁、按保留上限裁剪最旧非活动会话、原子写入初始 `meta.json`， 并返回最近一次未正常退出的历史非活动会话元数据。 Returns: 最近一次 `DiagnosticSessionMetadata.CleanShutdown` 为 `false` 且当前未处于活动状态的历史会话元数据；若无则返回 `null`。 |
| Method | `WriteArtifact(string relativeFileName, string content)` | 校验相对路径安全性后，将文本产物以无 BOM UTF-8 编码原子写入当前会话目录。 Returns: 实际写入的目标文件完整路径。 |
| Method | `WriteCrashReport(Exception exception, string contextSummary)` | 线程安全地将异常详情脱敏后原子写入 `crash_report.json`，并同步更新 `meta.json` 的崩溃标记； 该方法捕获格式化、脱敏、序列化与 I/O 等所有非致命异常，永不向外抛出。 Returns: 成功落盘返回 `true`；发生错误或参数为空时返回 `false`。 |
| Field | `CrashReportFileName` | 崩溃留痕报告文件名。 |
| Field | `DefaultMaxRetainedSessions` | 默认保留的最近会话目录数量上限。 |
| Field | `MetadataFileName` | 会话元数据文件名。 |

### `DiagnosticSessionJournalJsonContext` {#type-gframework-core-diagnostics-diagnosticsessionjournaljsoncontext}

诊断会话日志的零反射 AOT 源生成 JSON 序列化上下文。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticSessionJournalJsonContext()` | Inherited documentation. |
| Constructor | `DiagnosticSessionJournalJsonContext(JsonSerializerOptions)` | Inherited documentation. |
| Property | `Boolean` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `DateTime` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `Default` | The default `JsonSerializerContext` associated with a default `JsonSerializerOptions` instance. |
| Property | `DiagnosticCrashReport` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `DiagnosticSessionMetadata` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `GeneratedSerializerOptions` | The source-generated options associated with this context. |
| Property | `NullableDateTime` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `String` | Defines the source generated JSON serialization contract metadata for a given type. |
| Method | `GetTypeInfo(Type)` | Inherited documentation. |

### `DiagnosticSessionMetadata` {#type-gframework-core-diagnostics-diagnosticsessionmetadata}

单次运行会话的持久化元数据记录（序列化至 `meta.json`）。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticSessionMetadata(string SessionId, string AppVersion, DateTime StartedUtc, DateTime? EndedUtc, bool CleanShutdown, bool CrashDetected, string CrashSummary)` | 单次运行会话的持久化元数据记录（序列化至 `meta.json`）。 |
| Property | `AppVersion` | 脱敏后的应用版本号。 |
| Property | `CleanShutdown` | 标记该会话是否完成了预期正常退出流程。 |
| Property | `CrashDetected` | 标记该会话是否记录过未处理异常或崩溃报告。 |
| Property | `CrashSummary` | 脱敏后的单行崩溃摘要；未发生崩溃时为 `null`。 |
| Property | `EndedUtc` | 会话正常结束 UTC 时间；异常退出或运行中时为 `null`。 |
| Property | `SessionId` | 全局唯一会话标识符。 |
| Property | `StartedUtc` | 会话启动 UTC 时间。 |

### `DiagnosticSessionSnapshot` {#type-gframework-core-diagnostics-diagnosticsessionsnapshot}

历史诊断会话的只读快照视图，包含元数据、物理目录路径及已去 BOM 的文本产物集合。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticSessionSnapshot(DiagnosticSessionMetadata Metadata, string SessionDirectory, IReadOnlyDictionary<string, string> Artifacts)` | 历史诊断会话的只读快照视图，包含元数据、物理目录路径及已去 BOM 的文本产物集合。 |
| Property | `Artifacts` | 以正斜杠相对路径为键、去除 UTF-8 BOM 后的文本内容为值的只读产物映射。 |
| Property | `Metadata` | 该会话的持久化元数据。 |
| Property | `SessionDirectory` | 该会话对应的本地目录路径。 |
| Method | `TryReadArtifact(string relativeFileName, int maxBytes, bool sanitize)` | 安全读取指定相对路径的会话产物文本并剥离 UTF-8 BOM；路径非法、越界或文件不存在时返回 `null`。 Returns: 读取并去除 BOM 后的文本内容；不可读或不存在时返回 `null`。 |

### `DiagnosticTextSanitizer` {#type-gframework-core-diagnostics-diagnostictextsanitizer}

诊断文本与日志读取清洗工具： 使用编译期生成正则对 Windows、Linux 与 macOS 用户目录前缀执行零反射脱敏， 并提供带 UTF-8 BOM 剥离与并发共享读取支持的尾部日志读取能力。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `LinuxUserHomeRegex()` | — |
| Method | `MacOsUserHomeRegex()` | — |
| Method | `ReadUtf8Tail(string filePath, int maxBytes, bool sanitize)` | 以 `FileShare.ReadWrite` 并发共享模式读取 UTF-8 文本文件的尾部内容， 在超出字节上限时自动对齐到首个换行符之后并前置截断提示，同时剥离 UTF-8 BOM 并按需执行路径脱敏。 Returns: 读取并清洗后的 UTF-8 文本内容。 |
| Method | `ReplacePrefixAtBoundaries(string text, string prefix, StringComparison comparison)` | 仅在满足前后路径/词法边界的位置将指定前缀替换为 `<USER_DIR>`， 并在跳过无效部分匹配时完整保留前导与中间原文。 Returns: 替换后的文本；若不存在合法边界匹配则返回原文。 |
| Method | `SanitizePathAndSecrets(string text)` | 移除前导 UTF-8 BOM 并将本机用户主目录前缀脱敏为 `<USER_DIR>`，同时保留相对子路径以便问题定位。 Returns: 完成 BOM 清理与用户目录脱敏后的文本。 |
| Method | `StripUtf8Bom(string text)` | 移除字符串开头的 UTF-8 字节顺序标记（`\uFEFF`）。 Returns: 移除前导 BOM 后的文本。 |
| Method | `WindowsUserHomeRegex()` | — |

### `FrameTimeHistogram` {#type-gframework-core-diagnostics-frametimehistogram}

零稳态分配的 8 桶帧耗时直方图与滚动分位统计器（P50 / P95 / P99 / Max）。

> 线程安全契约：所有公开方法通过内部互斥锁保护，可在主帧循环记录并从诊断导出或 UI 线程安全抓取只读快照； `FrameTimeHistogram.Record(double)` 仅写入预分配数组，不产生托管堆分配。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FrameTimeHistogram(int percentileWindowSize)` | 使用指定分位统计滚动窗口容量初始化帧耗时直方图。 |
| Property | `TotalFrames` | 获取已累计记录的总帧数。 |
| Method | `CaptureSnapshot()` | 捕获当前直方图与滚动分位统计的不可变快照。 Returns: 包含 8 桶计数与 P50/P95/P99/Max 的快照对象。 |
| Method | `Record(double frameMs)` | 记录单帧耗时（毫秒），更新对应耗时桶计数、滚动分位窗口与历史峰值。 |
| Method | `Reset()` | 清空全部统计桶、滚动窗口与峰值记录。 |
| Field | `DefaultBucketLabels` | 8 个默认帧耗时统计桶的可读标签（单位：毫秒）。 |

### `HitchRingBuffer<TSample>` {#type-gframework-core-diagnostics-hitchringbuffer-1}

带单调递增序列号的有界环形卡顿样本缓冲区，支持增量水位切片查询与线程安全快照读取。

> 线程安全契约：所有公开方法通过内部互斥锁保护，可在主循环写入并在诊断导出线程并发抓取不可变副本； 达到容量上限后按 FIFO 覆盖最旧条目，同时保持 `HitchRingBuffer<T>.TotalRecordedCount` 与序列号单调递增。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HitchRingBuffer(int capacity)` | 使用指定容量初始化有界卡顿样本环形缓冲区。 |
| Property | `Capacity` | 获取缓冲区可保留的最大样本条数。 |
| Property | `LatestSequence` | 获取最近一次写入样本分配的单调序列号；尚未记录时为 `0`。 |
| Property | `TotalRecordedCount` | 获取自创建或清空以来累计写入的总样本数（等价于最新序列号）。 |
| Method | `Clear(bool resetSequence)` | 清空当前缓冲内容（保留已分配的单调序列号语义以防与外部导出水位倒退）。 |
| Method | `GetSince(long sinceSequence)` | 按时间从旧到新返回序列号严格大于 `sinceSequence` 的新增样本副本。 Returns: 新增样本数组。 |
| Method | `Record(Func<long, TSample> sampleFactory)` | 先分配单调递增序列号，再通过工厂委托构造携带该序列号的样本并写入缓冲区。 Returns: 写入后的样本实例。 |
| Method | `Record(TSample sample)` | 分配下一个单调序列号并写入给定卡顿样本。 Returns: 本次写入分配的单调递增序列号。 |
| Method | `Snapshot()` | 按时间从旧到新返回当前缓冲区中保留的全部样本副本。 Returns: 按序列号升序排列的样本数组。 |

### `NamedLatencyTracker` {#type-gframework-core-diagnostics-namedlatencytracker}

通用命名低频关键操作耗时统计器（如存档导出、序列化写盘、关卡生成、字形预热）： 按名称维护累计次数、平均耗时、近期滚动窗口 P95 与历史峰值。

> 线程安全契约：所有公开方法均通过内部互斥锁保护，支持多线程并发记录与诊断快照采集； 首次注册某操作名称后，稳态 `NamedLatencyTracker.Record(string, double)` 与 `NamedLatencyTracker.BeginOperation(string)` 均不产生托管堆分配。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NamedLatencyTracker(int windowSizePerOperation)` | 使用指定单操作 P95 滚动窗口容量初始化命名延迟追踪器。 |
| Method | `BeginOperation(string operationName)` | 开启一次带 `using` 自动计时的低频关键操作作用域。 Returns: 释放时自动提交耗时至当前追踪器的值类型令牌。 |
| Method | `CaptureSnapshots()` | 采集所有已记录操作的不可变统计快照（按操作名称字典序排列）。 Returns: 按名称有序的统计快照数组。 |
| Method | `EndOperation(string operationName, long startTimestamp)` | 结束由 `NamedLatencyTracker.BeginOperation(string)` 开启的计时作用域，并将自 `startTimestamp` 起经过的耗时（毫秒）提交至当前追踪器；耗时非正时忽略。 |
| Method | `Record(string operationName, double elapsedMs)` | 直接记录指定操作的耗时（毫秒）。 |
| Method | `Reset()` | 清空全部操作统计记录。 |

### `NamedLatencyTracker.LatencyOperationToken` {#type-gframework-core-diagnostics-namedlatencytracker-latencyoperationtoken}

由 `NamedLatencyTracker.BeginOperation(string)` 返回的零分配计时令牌。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LatencyOperationToken(NamedLatencyTracker tracker, string operationName, long startTimestamp)` | 由 `NamedLatencyTracker.BeginOperation(string)` 返回的零分配计时令牌。 |
| Method | `Dispose()` | 结束本次操作计时并将耗时提交至所属 `NamedLatencyTracker`。 |

### `RuntimePerformanceMonitor` {#type-gframework-core-diagnostics-runtimeperformancemonitor}

零稳态分配运行时性能监控器与看门狗实现： 使用固定环形缓冲、预索引阶段槽位与冷却限流，在不触发告警的稳态帧循环中不产生托管堆分配。

> 线程安全契约：所有公开方法均可跨线程安全调用（内部通过互斥锁保护共享状态）； `RuntimePerformanceMonitor.RecordFrame(double)` 假定由主帧循环按帧顺序调用； `RuntimePerformanceMonitor.AlertRaised` 与可选 `ILogger` 日志输出均在释放内部锁后于触发 `RuntimePerformanceMonitor.RecordFrame(double)` 的调用线程上同步派发，避免订阅方回调造成死锁。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RuntimePerformanceMonitor(RuntimePerformanceOptions options, ILogger logger)` | 使用指定配置与可选标准日志器初始化运行时性能监控器。 |
| Property | `IsDetailedScopeSamplingActive` | Inherited documentation. |
| Property | `IsEnabled` | Inherited documentation. |
| Property | `IsSuppressed` | Inherited documentation. |
| Property | `Options` | Inherited documentation. |
| Method | `BeginScope(string)` | Inherited documentation. |
| Method | `CaptureSnapshot()` | Inherited documentation. |
| Method | `Configure(Action<RuntimePerformanceOptions>)` | Inherited documentation. |
| Method | `EndScope(string, long)` | Inherited documentation. |
| Method | `EnterExternalScope(string scopeName, long startTimestamp)` | 为外部计时桥接（如 `RuntimePerformanceMonitorTimingSink`）压入当前线程作用域帧，使其参与嵌套独占耗时统计。 |
| Method | `ExitExternalScope(string scopeName, long elapsedTicks)` | 结束由 `RuntimePerformanceMonitor.EnterExternalScope(string, long)` 压入的外部作用域并提交包含/独占耗时；若栈中无匹配帧则按普通 `RuntimePerformanceMonitor.RecordScope(string, long)` 记入。 |
| Method | `FormatAlertLine(PerformanceAlert alert, RuntimePerformanceSnapshot snapshot)` | 将单条告警记录与当前快照指标格式化为单行结构化日志。 Returns: 单行结构化告警日志文本。 |
| Method | `FormatSummary(RuntimePerformanceSnapshot snapshot)` | 将性能快照格式化为可读的多行文本摘要。 Returns: 格式化后的多行诊断文本。 |
| Method | `NormalizeCopy(RuntimePerformanceOptions source)` | 创建独立的配置副本，并将窗口容量、历史上限与告警阈值限制在支持的范围内。 Returns: 经过边界钳制且不与原对象共享状态的配置副本。 |
| Method | `RecordFrame(double)` | Inherited documentation. |
| Method | `RecordScope(string, long)` | Inherited documentation. |
| Method | `Reset()` | Inherited documentation. |
| Method | `Resume(string)` | Inherited documentation. |
| Method | `SetGauge(string, double)` | Inherited documentation. |
| Method | `Suppress(string)` | Inherited documentation. |
| Event | `AlertRaised` | Inherited documentation. |

### `RuntimePerformanceMonitorTimingSink` {#type-gframework-core-diagnostics-runtimeperformancemonitortimingsink}

将纯模拟层的 `ISimulationTimingSink` 零分配桥接到 `IRuntimePerformanceMonitor`， 使纯 C# 领域逻辑的细分阶段耗时直接进入运行时性能快照与看门狗告警。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RuntimePerformanceMonitorTimingSink(IRuntimePerformanceMonitor monitor)` | 将纯模拟层的 `ISimulationTimingSink` 零分配桥接到 `IRuntimePerformanceMonitor`， 使纯 C# 领域逻辑的细分阶段耗时直接进入运行时性能快照与看门狗告警。 |
| Property | `IsActive` | Inherited documentation. |
| Method | `BeginScope(string)` | Inherited documentation. |
| Method | `RecordDuration(string, double)` | Inherited documentation. |
| Method | `RecordElapsedTicks(string, long)` | Inherited documentation. |

### `RuntimePerformanceServiceCollectionExtensions` {#type-gframework-core-diagnostics-runtimeperformanceservicecollectionextensions}

运行时性能监控与诊断包写入器的标准依赖注入注册扩展。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AddDiagnosticBundleWriter(IServiceCollection services)` | 向依赖注入容器注册单例 `IDiagnosticBundleWriter`。 Returns: 原始服务集合，便于链式调用。 |
| Method | `AddRuntimePerformanceMonitor(IServiceCollection services, Action<RuntimePerformanceOptions> configure)` | 向依赖注入容器注册单例 `IRuntimePerformanceMonitor`。 Returns: 原始服务集合，便于链式调用。 |

### `ZipDiagnosticBundleWriter` {#type-gframework-core-diagnostics-zipdiagnosticbundlewriter}

基于标准 `ZipArchive` 的通用诊断包写入器： 校验相对路径防止目录穿越，并通过临时文件原子替换落盘。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `NormalizeEntryPath(string entryPath)` | 校验并规范化压缩包内相对路径，拒绝空路径、绝对路径与目录穿越段。 Returns: 以正斜杠分隔的安全相对路径。 |
| Method | `WriteZip(string, IEnumerable<DiagnosticBundleEntry>)` | Inherited documentation. |
| Method | `WriteZipWithBudget(string outputPath, IEnumerable<DiagnosticBundleEntry> entries, DiagnosticBundleBudgetOptions budgetOptions)` | 按给定体积硬预算写入诊断压缩包：先在内存中压缩评估体积，超出预算时依次按配置移除低优先级前缀条目、 截断可裁剪条目尾部（必要时继续减半或移除可裁剪条目）；仅当最终体积严格不超过 `DiagnosticBundleBudgetOptions.MaxBundleBytes` 时才原子落盘，避免发布超限文件。 Returns: 最终生成的压缩包字节数。 |

## `GFramework.Core.Events` {#ns-gframework-core-events}

### `EasyEvent` {#type-gframework-core-events-easyevent}

简单事件类，用于注册、注销和触发无参事件回调

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Register(Action onEvent)` | 注册事件回调函数 Returns: 用于注销事件的 unregister 对象 |
| Method | `Trigger()` | 触发所有已注册的事件回调函数 |
| Method | `UnRegister(Action onEvent)` | 注销已注册的事件回调函数 |

### `EasyEvents` {#type-gframework-core-events-easyevents}

实例级事件管理器类，用于按事件类型注册、获取和管理强类型事件实例。 提供了类型安全的事件容器，支持泛型事件的按需创建与检索。 线程安全：所有公共方法均为线程安全。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AddEvent<T>()` | 添加指定类型的事件到事件字典中 |
| Method | `GetEvent<T>()` | 获取指定类型的事件实例 Returns: 指定类型的事件实例，如果不存在则返回默认值 |
| Method | `GetOrAddEvent<T>()` | 获取指定类型的事件实例，如果不存在则创建并添加到事件字典中 Returns: 指定类型的事件实例 |
| Field | `_mTypeEvents` | 存储事件类型与事件实例映射关系的字典（线程安全） |

### `Event<T, TK>` {#type-gframework-core-events-event-2}

支持两个泛型参数 `T` 和 `TK` 的事件类。 提供事件注册、注销和触发功能。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetListenerCount()` | 获取当前已注册的监听器数量。 Returns: 监听器数量。 |
| Method | `Register(Action onEvent)` | 显式实现 `IEvent` 接口中的 `Register` 方法。 允许使用无参 `Action` 来订阅当前带参事件。 Returns: `IDisposable` 对象，用于稍后注销该事件监听器。 |
| Method | `Register(Action<T, TK> onEvent)` | 注册一个接受两个参数的事件监听器，并返回可用于取消注册的对象。 Returns: `IDisposable` 对象，用于稍后注销该事件监听器。 |
| Method | `Trigger(T t, TK k)` | 触发所有已注册的事件处理程序，并传递参数 `t` 和 `k`。 |
| Method | `UnRegister(Action<T, TK> onEvent)` | 取消指定的双参数事件监听器。 |
| Field | `_mOnEvent` | 存储已注册的双参数事件处理委托。 未注册监听器时保持 `null`，从而让监听器计数与真实订阅数量保持一致。 |

### `Event<T>` {#type-gframework-core-events-event-1}

泛型事件类，支持一个泛型参数 `T` 的事件注册、注销与触发。 实现了 `IEvent` 接口以提供统一的事件操作接口。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetListenerCount()` | 获取当前已注册的监听器数量。 Returns: 监听器数量。 |
| Method | `Register(Action onEvent)` | 显式实现 `IEvent` 接口中的 `Register` 方法。 允许使用无参 `Action` 来订阅当前带参事件。 Returns: `IDisposable` 对象，用于稍后注销该事件监听器。 |
| Method | `Register(Action<T> onEvent)` | 注册一个事件监听器，并返回可用于取消注册的对象。 Returns: `IDisposable` 对象，用于稍后注销该事件监听器。 |
| Method | `Trigger(T t)` | 触发所有已注册的事件处理程序，并传递参数 `t`。 |
| Method | `UnRegister(Action<T> onEvent)` | 取消指定的事件监听器。 |
| Field | `_mOnEvent` | 存储已注册的事件处理委托。 未注册监听器时保持 `null`，从而让监听器计数与真实订阅数量保持一致。 |

### `EventBus` {#type-gframework-core-events-eventbus}

An instance-local bus with one priority-ordered channel per notification type.

> Registry locking does not serialize callbacks or marshal them to a host thread. Each publication owns its snapshot and handled flag, including nested publications.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `EventBus(bool enableStatistics)` | An instance-local bus with one priority-ordered channel per notification type. |
| Property | `ActiveChannelCount` | Number of event-type channels currently retained in the bus (used for diagnostics and pruning verification). |
| Property | `Statistics` | Optional per-instance notification statistics. |
| Method | `Publish<T>(TMethod, EventPropagation)` | Inherited documentation. |
| Method | `Subscribe<T>(Action<TMethod>, int)` | Inherited documentation. |
| Method | `SubscribeWithContext<T>(Action<EventContext<TMethod>>, int)` | Inherited documentation. |

### `EventBus.Channel<T>` {#type-gframework-core-events-eventbus-channel-1}

Locks protect mutations only; publish reads an immutable sorted snapshot lock-free.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Channel(Action<int>)` | Locks protect mutations only; publish reads an immutable sorted snapshot lock-free. |
| Property | `Count` | Number of active registrations. |
| Method | `Remove(Registration<T>, ConcurrentDictionary<Type, object>)` | Detach this exact registration, publish a new snapshot, and prune the channel from `channels` when empty. |
| Method | `Snapshot()` | Return the current immutable priority-ordered snapshot without locking or allocating. |
| Method | `TryAdd(Registration<T>)` | Insert a registration in stable descending priority order and publish a new snapshot. Returns `false` if this channel has already been pruned so the caller can retry against a fresh channel. |

### `EventBus.Registration<T>` {#type-gframework-core-events-eventbus-registration-1}

Reference identity allows independently detaching duplicate delegates.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Registration(Action<T>, Action<EventContext<T>>, int)` | Reference identity allows independently detaching duplicate delegates. |
| Property | `ContextHandler` | Context-aware callback registered via `EventBus.SubscribeWithContext<T>(Action<EventContext<TMethod>>, int)`. |
| Property | `DirectHandler` | Direct value callback registered via `EventBus.Subscribe<T>(Action<TMethod>, int)`. |
| Property | `Priority` | Higher values run earlier; equal priorities preserve registration order. |

### `EventListenerScope<TEvent>` {#type-gframework-core-events-eventlistenerscope-1}

事件监听器作用域，用于监听特定类型的事件并在触发时提供事件数据

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `EventListenerScope(IEventBus eventBus)` | 初始化事件监听器作用域的新实例 |
| Property | `EventData` | 获取接收到的事件数据 |
| Property | `IsTriggered` | 获取事件是否已被触发 |
| Method | `Dispose()` | 释放资源，取消事件监听器的注册 |
| Method | `OnEventTriggered(TEvent eventData)` | 事件触发时的回调方法，用于存储事件数据并标记已触发状态 |

### `EventStatistics` {#type-gframework-core-events-eventstatistics}

事件统计信息实现类 线程安全：使用 Interlocked 操作确保计数器的原子性

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ActiveEventTypes` | Inherited documentation. |
| Property | `ActiveListeners` | Inherited documentation. |
| Property | `TotalFailed` | Inherited documentation. |
| Property | `TotalHandled` | Inherited documentation. |
| Property | `TotalPublished` | Inherited documentation. |
| Method | `GenerateReport()` | Inherited documentation. |
| Method | `GetListenerCount(string)` | Inherited documentation. |
| Method | `GetPublishCount(string)` | Inherited documentation. |
| Method | `RecordFailure()` | 记录事件处理失败 |
| Method | `RecordHandle()` | 记录事件处理 |
| Method | `RecordPublish(string eventType)` | 记录事件发布 |
| Method | `Reset()` | Inherited documentation. |
| Method | `UpdateListenerCount(string eventType, int count)` | 更新事件类型的监听器数量 |

### `FilterableEvent<T>` {#type-gframework-core-events-filterableevent-1}

支持过滤器和统计的泛型事件类 线程安全：使用锁保护监听器列表和过滤器列表的修改

> 构造函数

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FilterableEvent(EventStatistics statistics)` | 支持过滤器和统计的泛型事件类 线程安全：使用锁保护监听器列表和过滤器列表的修改 |
| Method | `AddFilter(IEventFilter<T> filter)` | 添加事件过滤器 |
| Method | `ClearFilters()` | 清除所有过滤器 |
| Method | `GetListenerCount()` | 获取当前监听器数量 |
| Method | `Register(Action<T> onEvent)` | 注册事件监听器 Returns: 反注册接口 |
| Method | `RemoveFilter(IEventFilter<T> filter)` | 移除事件过滤器 |
| Method | `Trigger(T data)` | 触发事件 |
| Method | `UnRegister(Action<T> onEvent)` | 注销事件监听器 |
| Method | `UpdateListenerCount()` | 更新监听器数量统计 |

### `ObserverNotification` {#type-gframework-core-events-observernotification}

Delivers observation-only notifications without changing an already committed operation.

> Each direct subscriber is attempted independently on the calling thread, outside the owner's locks. Use normal calls for required work, guards and lifecycle hooks: their failures must remain observable to callers. An opaque publisher callback remains responsible for its own downstream subscribers.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Notify<T>(Action<T> observers, T value, ILogger logger, Action<Exception> reportError)` | Notifies each direct action subscriber and reports failures without throwing. |
| Method | `Notify<TEventArgs>(EventHandler<TEventArgs> observers, object sender, TEventArgs args, ILogger logger, Action<Exception> reportError)` | Notifies each direct event subscriber, preserving sender and payload identity. |
| Method | `Report(Exception error, ILogger logger, Action<Exception> reportError)` | Contains diagnostic failures as well; diagnostics must never veto a committed operation. |

### `OrEvent` {#type-gframework-core-events-orevent}

Forwards several source events into a locally owned notification.

> Dispose the composition to detach its sources; disposing one listener does not detach other listeners.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Dispose()` | Detach source subscriptions once. |
| Method | `Or(IEvent source)` | Attach another source, whose subscription is owned by this composition. Returns: This composition. |
| Method | `Register(Action)` | Inherited documentation. |
| Method | `UnRegister(Action onEvent)` | Detach a local listener without changing upstream ownership. |

### `PriorityEvent<T>` {#type-gframework-core-events-priorityevent-1}

A local priority notification using the same snapshot and propagation rules as EventBus.

> Subscriptions own their registrations; callbacks run synchronously on the triggering thread.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetListenerCount()` | Count currently attached local registrations. Returns: The listener count. |
| Method | `Register(Action)` | Inherited documentation. |
| Method | `Register(Action<T> onEvent, int priority)` | Subscribe at the given priority; equal priorities retain insertion order across callback kinds. Returns: An idempotent token for this registration. |
| Method | `RegisterWithContext(Action<EventContext<T>> onEvent, int priority)` | Subscribe with a publication-local handled context. Returns: An idempotent token for this registration. |
| Method | `RemoveMatching(Delegate)` | Remove metadata under the lock and detach subscriptions outside it. |
| Method | `Track(Delegate, Func<IDisposable>)` | Give the wrapper its own identity without changing the underlying delivery registration. |
| Method | `Trigger(T value, EventPropagation propagation)` | Publish synchronously with an independent snapshot and handled flag. |
| Method | `UnRegister(Action<T> onEvent)` | Detach ordinary callback registrations matching the supplied delegate. |
| Method | `UnRegisterContext(Action<EventContext<T>> onEvent)` | Detach context callback registrations matching the supplied delegate. |

### `PriorityEvent<T>.Registration` {#type-gframework-core-events-priorityevent-1-registration}

Metadata for manually detaching a local callback.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Registration(Delegate, IDisposable)` | Metadata for manually detaching a local callback. |

### `Subscription` {#type-gframework-core-events-subscription}

A subscription whose cancellation runs at most once, including concurrent disposal.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Subscription(Action unsubscribe)` | A subscription whose cancellation runs at most once, including concurrent disposal. |
| Method | `Dispose()` | Detach this registration. Repeated calls have no effect. |

### `SubscriptionScope` {#type-gframework-core-events-subscriptionscope}

Owns tokens and detaches them in reverse registration order.

> Adding after disposal immediately disposes the token. Cleanup executes outside the lock.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Add(IDisposable subscription)` | Transfer a token into this scope. |
| Method | `Dispose()` | Detach once, attempting every cleanup even if one fails. |

### `WeakEvent<T>` {#type-gframework-core-events-weakevent-1}

A standalone synchronous event retaining instance targets weakly.

> A live target continues receiving notifications even if its temporary delegate is collected. Holding a token does not keep an instance target alive. Static callbacks remain until explicitly detached.
> When `RuntimeFeature.IsDynamicCodeSupported` is `true`, instance registrations build and cache an open invoker (`Action<object, T>`) once during `WeakEvent<T>.Register(Action<T>)`, and `WeakEvent<T>.Trigger(T)` reuses pooled or stack-local snapshot storage so steady-state publication allocates zero bytes per listener. When dynamic code is unavailable (such as NativeAOT) or an open invoker cannot be created for the target method, `WeakEvent<T>.Trigger(T)` falls back to binding `MethodInfo.CreateDelegate<Action<T>>(target)` directly without dynamic generic instantiation.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WeakEvent(EventStatistics statistics)` | A standalone synchronous event retaining instance targets weakly. |
| Property | `Statistics` | Optional local statistics, keyed by the notification type name. |
| Method | `CapturePooledSnapshotsLocked(int, ref InvocationSnapshot[])` | Rents a pooled snapshot buffer and captures all live registrations while compacting collected entries. Must be called while holding `WeakEvent<T>._gate`. |
| Method | `Cleanup()` | Remove registrations whose instance targets have been collected. |
| Method | `ctor(Action<object, T> openInvoker, object target)` | Creates a zero-allocation snapshot pairing a cached open invoker with a live target. |
| Method | `ctor(Action<T> directHandler)` | Creates a snapshot for a static or directly bound delegate. |
| Method | `InvocationSnapshot.Invoke(T value)` | Invokes the captured live listener synchronously. |
| Method | `InvokeSnapshot(InvocationSnapshot, T)` | Executes one captured listener snapshot and updates delivery statistics. |
| Method | `Register(Action<T> handler)` | Register a weak instance target or a strongly held static callback. Returns: An idempotent token which does not root instance targets. |
| Method | `Trigger(T value)` | Publish to a live snapshot on the current thread; observer errors propagate. |
| Method | `UnRegister(Action<T> handler)` | Detach matching callbacks and prune expired instance targets. |
| Method | `UpdateStatistics()` | Update the local count while registry mutations remain serialized. |

### `WeakEvent<T>.Registration` {#type-gframework-core-events-weakevent-1-registration}

Store method identity separately from the weak target so a transient delegate is not the lifetime anchor.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Registration(Action<T> handler)` | Record callback metadata without rooting instance targets. |
| Property | `IsAlive` | Whether the target still exists or the callback is static. |
| Method | `CreateOpenInvokerCore<T>(MethodInfo)` | Creates a strongly typed open delegate wrapper for a reference-type listener target. |
| Method | `Matches(Action<T> handler)` | Compare method and target identity for explicit callback removal. Returns: `true` when both method and target match. |
| Method | `TryBuildOpenInvoker(MethodInfo)` | Builds a cached open instance invoker for a reference-type instance callback when dynamic code is supported. |
| Method | `TryCaptureInvocation(ref InvocationSnapshot snapshot)` | Temporarily root a live instance during the current publication. Returns: `true` when the target is alive or static; otherwise `false`. |

## `GFramework.Core.Events.Filters` {#ns-gframework-core-events-filters}

### `PredicateEventFilter<T>` {#type-gframework-core-events-filters-predicateeventfilter-1}

基于谓词的事件过滤器 允许使用自定义条件函数来过滤事件

> 构造函数

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PredicateEventFilter(Func<T, bool> predicate)` | 基于谓词的事件过滤器 允许使用自定义条件函数来过滤事件 |
| Method | `ShouldFilter(T)` | Inherited documentation. |

### `SamplingEventFilter<T>` {#type-gframework-core-events-filters-samplingeventfilter-1}

采样事件过滤器 按照指定的采样率过滤事件，用于限制高频事件的处理

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SamplingEventFilter(double samplingRate)` | 构造函数 |
| Method | `ShouldFilter(T)` | Inherited documentation. |

## `GFramework.Core.Extensions` {#ns-gframework-core-extensions}

### `ArrayExtensions` {#type-gframework-core-extensions-arrayextensions}

数组扩展方法类，提供二维数组的边界检查等实用功能。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Enumerate<T>(T[,] array)` | 枚举二维数组中的所有元素及其坐标。 Returns: 依次返回每个元素的坐标和值的元组。 |
| Method | `GetNeighbors4<T>(T[,] array, int x, int y)` | 获取二维数组中某个位置的四个方向邻居坐标（上、下、左、右）。 Returns: 按顺序返回所有在边界内的邻居坐标。 |
| Method | `GetNeighbors8<T>(T[,] array, int x, int y)` | 获取二维数组中某个位置的八个方向邻居坐标（包括对角线）。 Returns: 按顺序返回所有在边界内的邻居坐标（不包括中心位置）。 |
| Method | `GetOr<T>(T[,] array, int x, int y, T fallback)` | 获取二维数组指定位置的元素，如果越界则返回指定的回退值。 Returns: 如果在边界内返回该位置的元素；否则返回指定的回退值。 |
| Method | `GetOrDefault<T>(T[,] array, int x, int y)` | 获取二维数组指定位置的元素，如果越界则返回默认值。 Returns: 如果在边界内返回该位置的元素；否则返回类型的默认值。 |
| Method | `Height<T>(T[,] array)` | 获取二维数组的高度（第二维长度）。 Returns: 数组的第二维长度。 |
| Method | `IsInBounds<T>(T[,] array, int x, int y)` | 检查二维数组的给定坐标是否在有效边界内。 Returns: 如果坐标在数组边界内则返回 true；否则返回 false。 |
| Method | `TryGet<T>(T[,] array, int x, int y, ref T value)` | 尝试获取二维数组指定位置的元素。 Returns: 如果成功获取元素则返回 true；否则返回 false。 |
| Method | `Width<T>(T[,] array)` | 获取二维数组的宽度（第一维长度）。 Returns: 数组的第一维长度。 |

### `ArrayPoolExtensions` {#type-gframework-core-extensions-arraypoolextensions}

ArrayPool 扩展方法，提供更便捷的数组池操作

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetScoped<T>(ArrayPool<T> pool, int minimumLength, bool clearOnReturn)` | 获取一个作用域数组，使用完后自动归还 Returns: 可自动释放的数组包装器 |
| Method | `RentArray<T>(ArrayPool<T> pool, int minimumLength)` | 从数组池中租用数组 Returns: 租用的数组 |
| Method | `ReturnArray<T>(ArrayPool<T> pool, T[] array, bool clearArray)` | 将数组归还到数组池 |

### `ArrayPoolExtensions.ScopedArray<T>` {#type-gframework-core-extensions-arraypoolextensions-scopedarray-1}

可自动释放的数组包装器

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Array` | 获取租用的数组 |
| Property | `Length` | 获取数组的长度 |
| Property | `this[int index]` | 获取数组指定索引处的引用 Returns: 指定索引处元素的引用 |
| Method | `AsSpan()` | 获取数组的 Span 视图 Returns: 数组的 Span |
| Method | `AsSpan(int start, int length)` | 获取数组指定范围的 Span 视图 Returns: 数组指定范围的 Span |
| Method | `Dispose()` | 释放数组并归还到池中 |
| Method | `GetArray()` | 获取内部数组实例 Returns: 内部数组实例 |

### `AsyncExtensions` {#type-gframework-core-extensions-asyncextensions}

异步扩展方法

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CreateTimeoutException(TimeSpan timeout, Exception innerException)` | 构造带有超时秒数说明的 `TimeoutException`。 Returns: 包含本地化无关秒数文本的超时异常 |
| Method | `ObserveFaultedTask(Task task)` | 在超时放弃非协作任务后观察其后续可能产生的异常，避免触发未观察任务异常事件。 |
| Method | `WithFallbackAsync<T>(Task<T> task, Func<Exception, T> fallback)` | 为任务添加失败回退机制。 取消异常（`OperationCanceledException`）会直接向上传播，不会交由回退函数吞掉。 Returns: 任务结果或回退值 |
| Method | `WithFallbackAsync<T>(Task<T> task, Func<Exception, T> fallback, CancellationToken cancellationToken)` | 为任务添加带取消感知的失败回退机制。 当任务本身被取消或等待期间 `cancellationToken` 被取消时传播 `OperationCanceledException`； 若传入任务在调用时已处于失败完成状态且 `cancellationToken` 已取消，则跳过回退并保留原任务异常。 Returns: 任务结果或回退值 |
| Method | `WithTimeoutAsync(Func<CancellationToken, Task> taskFactory, TimeSpan timeout, CancellationToken cancellationToken)` | 为任务添加超时限制（无返回值版本） |
| Method | `WithTimeoutAsync<T>(Func<CancellationToken, Task<T>> taskFactory, TimeSpan timeout, CancellationToken cancellationToken)` | 为任务添加超时限制 Returns: 任务结果 |

### `CollectionExtensions` {#type-gframework-core-extensions-collectionextensions}

集合扩展方法

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ForEach<T>(IEnumerable<T> source, Action<T> action)` | 对集合中的每个元素执行指定操作 |
| Method | `IsNullOrEmpty<T>(IEnumerable<T> source)` | 检查集合是否为 null 或空 Returns: 如果集合为 null 或不包含任何元素，则返回 true；否则返回 false |
| Method | `ToDictionarySafe<T, TKey, TValue>(IEnumerable<T> source, Func<T, TKey> keySelector, Func<T, TValue> valueSelector)` | 将集合转换为字典，如果存在重复键则使用最后一个值 Returns: 转换后的字典 |
| Method | `WhereNotNull<T>(IEnumerable<T> source)` | 过滤掉集合中的 null 元素 Returns: 不包含 null 元素的集合 |

### `GuardExtensions` {#type-gframework-core-extensions-guardextensions}

参数验证扩展方法（Guard 模式）

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ThrowIfEmpty<T>(IEnumerable<T> source, string paramName)` | 如果集合为空则抛出 ArgumentException Returns: 非空集合 |
| Method | `ThrowIfNull<T>(T value, string paramName)` | 如果值为 null 则抛出 ArgumentNullException Returns: 非 null 的值 |
| Method | `ThrowIfNullOrEmpty(string value, string paramName)` | 如果字符串为 null 或空则抛出 ArgumentException Returns: 非空字符串 |
| Method | `ThrowIfNullOrWhiteSpace(string value, string paramName)` | 如果字符串为 null、空或仅包含空白字符则抛出 ArgumentException Returns: 非空白字符串 |

### `NumericDisplayExtensions` {#type-gframework-core-extensions-numericdisplayextensions}

数值显示扩展方法。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ToCompactString<T>(TMethod, int, IFormatProvider)` | 使用默认紧凑风格将数值格式化为展示字符串。 |
| Method | `ToDisplayString<T>(TMethod, NumericFormatOptions)` | 按指定选项将数值格式化为展示字符串。 |

### `NumericExtensions` {#type-gframework-core-extensions-numericextensions}

数值扩展方法

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Between<T>(T value, T min, T max, bool inclusive)` | 检查值是否在指定范围内 Returns: 如果值在范围内则返回 true，否则返回 false |
| Method | `InverseLerp(float value, float from, float to)` | 计算值在两个值之间的插值参数 Returns: 插值参数（通常在 0 到 1 之间） |
| Method | `Lerp(float from, float to, float t)` | 在两个值之间进行线性插值 Returns: 插值结果 |

### `ObjectExtensions` {#type-gframework-core-extensions-objectextensions}

提供基于运行时类型判断的对象扩展方法， 用于简化类型分支、链式调用和架构分派逻辑。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `As<T>(object obj)` | 尝试将对象转换为指定的引用类型 `T`。 Returns: 如果类型匹配则返回转换后的对象，否则返回 `null` |
| Method | `IfType<T, TResult>(object obj, Func<T, TResult> func)` | 当对象是指定类型 `T` 时， 使用给定函数计算并返回结果；否则返回默认值。 Returns: 类型匹配时返回函数计算结果，否则返回 `default` |
| Method | `IfType<T>(object obj, Action<T> action)` | 当对象是指定类型 `T` 时，执行给定的操作。 Returns: 如果类型匹配并执行了操作则返回 true，否则返回 false |
| Method | `IfType<T>(object obj, Action<T> whenMatch, Action<object> whenNotMatch)` | 根据对象是否为指定类型 `T`， 分别执行匹配或不匹配的操作。 |
| Method | `IfType<T>(object obj, Func<T, bool> predicate, Action<T> action)` | 当对象是指定类型 `T` 且满足给定条件时， 执行指定操作。 Returns: 如果类型和条件均匹配并执行了操作则返回 true，否则返回 false |
| Method | `SwitchType(object obj, ValueTuple<Type, Action<object>>[] handlers)` | 根据对象的运行时类型，依次匹配并执行对应的处理逻辑， 只会执行第一个匹配成功的处理器。 |

### `OrEventExtensions` {#type-gframework-core-extensions-oreventextensions}

提供Or事件扩展方法的静态类

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Or(IEvent self, IEvent e)` | 创建一个OrEvent实例，将当前事件与指定事件进行逻辑或运算组合 Returns: 返回一个新的OrEvent实例，表示两个事件的或运算结果 |

### `SpanExtensions` {#type-gframework-core-extensions-spanextensions}

Span 和 ReadOnlySpan 扩展方法，提供零分配的高性能操作

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CountOccurrences<T>(ReadOnlySpan<T> span, T value)` | 计算 span 中指定值出现的次数 Returns: 值出现的次数 |
| Method | `TryParseValue<T>(ReadOnlySpan<char> span, ref T result)` | 尝试将字符 span 解析为指定类型 Returns: 如果解析成功返回 true，否则返回 false |

### `StoreEventBusExtensions` {#type-gframework-core-extensions-storeeventbusextensions}

为 Store 提供到 EventBus 的兼容桥接扩展。 该扩展面向旧模块渐进迁移场景，使现有事件消费者可以继续观察 Store 的 action 分发和状态变化。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `BridgeDispatchesToEventBus<TState>(Store<TState> store, IEventBus eventBus)` | 将 Store 的每次已提交 dispatch 结果桥接到 EventBus。 事件严格在 Store 状态与历史提交完成并释放内部锁之后发布， 因此订阅者读取到的始终是已提交状态且可安全触发后续分发；即使某次分发未改变状态也会发布对应事件， 而中间件或 reducer 抛出异常导致未提交的分发不会发布事件。 Returns: 用于移除 dispatch 桥接的句柄。 |
| Method | `BridgeStateChangesToEventBus<TState>(IReadonlyStore<TState> store, IEventBus eventBus)` | 将 Store 的状态变化桥接到 EventBus。 该桥接复用 Store 的订阅通知语义，严格在状态提交并释放内部锁之后发布事件，且只会在状态真正变化时发布。 Returns: 用于移除状态变化桥接的句柄。 |
| Method | `BridgeToEventBus<TState>(Store<TState> store, IEventBus eventBus, bool publishDispatches, bool publishStateChanges)` | 将 Store 的 dispatch 和状态变化同时桥接到 EventBus。 dispatch 事件会逐次发布；状态变化事件会复用 Store 自身的通知折叠语义，因此批处理中只发布最终状态。 Returns: 用于拆除桥接的句柄。 |

### `StoreExtensions` {#type-gframework-core-extensions-storeextensions}

为 Store 提供选择器和 BindableProperty 风格桥接扩展。 这些扩展用于在集中式状态容器和现有 Property/UI 生态之间建立最小侵入的互操作层。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Select<TState, TSelected>(IReadonlyStore<TState> store, Func<TState, TSelected> selector)` | 从 Store 中选择一个局部状态视图。 Returns: 可用于订阅局部状态变化的只读绑定视图。 |
| Method | `Select<TState, TSelected>(IReadonlyStore<TState> store, Func<TState, TSelected> selector, IEqualityComparer<TSelected> comparer)` | 从 Store 中选择一个局部状态视图，并指定局部状态比较器。 Returns: 可用于订阅局部状态变化的只读绑定视图。 |
| Method | `Select<TState, TSelected>(IReadonlyStore<TState> store, IStateSelector<TState, TSelected> selector, IEqualityComparer<TSelected> comparer)` | 使用显式选择器对象从 Store 中选择一个局部状态视图。 Returns: 可用于订阅局部状态变化的只读绑定视图。 |
| Method | `ToBindableProperty<TState, TSelected>(IReadonlyStore<TState> store, Func<TState, TSelected> selector, IEqualityComparer<TSelected> comparer)` | 将 Store 中选中的局部状态桥接为 IReadonlyBindableProperty 风格接口。 Returns: 只读绑定属性视图。 |

### `StringExtensions` {#type-gframework-core-extensions-stringextensions}

字符串扩展方法

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Join(IEnumerable<string> values, string separator)` | 使用指定的分隔符连接字符串集合 Returns: 连接后的字符串 |
| Method | `NullIfEmpty(string str)` | 如果字符串为空，则返回 null；否则返回原字符串 Returns: 如果字符串为空则返回 null，否则返回原字符串 |
| Method | `Truncate(string str, int maxLength, string suffix)` | 截断字符串到指定的最大长度，并可选地添加后缀 Returns: 截断后的字符串 |

## `GFramework.Core.Functional` {#ns-gframework-core-functional}

### `Option<T>` {#type-gframework-core-functional-option-1}

表示可能存在或不存在的值，用于替代 null 引用的函数式编程类型

> `Option<T>` 只表示两种显式状态：通过 `Option<T>.Some(T)` 创建的有值状态，以及 `Option<T>.None` 表示的无值状态；调用方不应把 `Option<T>.None` 当作 `null` 的别名。
> `Option<T>.Some(T)` 会拒绝 `null`，因此引用类型和可空引用类型参数都必须包装真实值；访问方应优先通过 `Option<T>.IsSome`、`Option<T>.IsNone`、模式匹配或 `Match`/`Map` 等函数式 API 消费结果，而不是假设默认值 与无值状态等价。
> 该结构体是不可变值类型；一旦创建，其状态与内部值不会再改变。但在 `Option<T>.IsNone` 为 `true` 时， 调用需要真实值的方法仍应遵守各成员自身的契约与异常说明。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Option(T)` | 私有构造函数，用于创建 Some 状态 |
| Property | `IsNone` | 判断是否无值 |
| Property | `IsSome` | 判断是否有值 |
| Property | `None` | 表示无值的 Option |
| Method | `Bind<TResult>(Func<T, Option<TResult>> binder)` | 单子绑定操作，将 Option 链式转换 Returns: 绑定后的 Option |
| Method | `Equals(object)` | 判断与对象是否相等 |
| Method | `Equals(Option<T>)` | 判断两个 Option 是否相等 |
| Method | `Filter(Func<T, bool> predicate)` | 根据条件过滤值，不满足条件则返回 None Returns: 满足条件的 Option 或 None |
| Method | `GetHashCode()` | 获取哈希码 |
| Method | `GetOrElse(Func<T> factory)` | 获取值，如果无值则通过工厂函数生成默认值 Returns: Option 中的值或工厂函数生成的值 |
| Method | `GetOrElse(T defaultValue)` | 获取值，如果无值则返回默认值 Returns: Option 中的值或默认值 |
| Method | `implicit operator Option<T>(T)` | 从值隐式转换为 Option |
| Method | `Map<TResult>(Func<T, TResult> mapper)` | 映射值到新类型，如果无值则返回 None Returns: 映射后的 Option |
| Method | `Match(Action<T> some, Action none)` | 模式匹配（副作用版本），根据是否有值执行不同的操作 |
| Method | `Match<TResult>(Func<T, TResult> some, Func<TResult> none)` | 模式匹配，根据是否有值执行不同的函数 Returns: 匹配结果 |
| Method | `operator !=(Option<T>, Option<T>)` | 不等运算符 |
| Method | `operator ==(Option<T>, Option<T>)` | 相等运算符 |
| Method | `Some(T value)` | 创建包含值的 Option Returns: 包含值的 Option |
| Method | `ToEnumerable()` | 转换为可枚举集合（有值时包含一个元素，无值时为空集合） Returns: 可枚举集合 |
| Method | `ToResult(string errorMessage)` | 转换为 Result 类型 Returns: Result 类型 |
| Method | `ToString()` | 获取字符串表示 |

### `Result` {#type-gframework-core-functional-result}

Represents success without a value, or a failure carrying an exception.

> The default value is a failure with a shared uninitialized-result error. Mapping and binding propagate delegate exceptions; only explicit Try methods capture ordinary exceptions. Cancellation is never captured.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Result(bool, Exception)` | Creates a result through the explicit success or failure factories. |
| Property | `Error` | Gets the failure cause; access on a successful result throws. |
| Property | `IsFailure` | Gets whether the operation failed, including an uninitialized default value. |
| Property | `IsSuccess` | Gets whether the operation succeeded. |
| Method | `Bind<T>(Func<Result<T>> binder)` | Chains a result-returning operation without capturing delegate exceptions. Returns: The continuation result or the original failure. |
| Method | `Equals(object)` | Inherited documentation. |
| Method | `Equals(Result other)` | Compares successful status, or failure type and ordinal message. Returns: Whether both results have the same value semantics. |
| Method | `Failure(Exception error)` | Constructs a failure without losing its exception identity. Returns: A failed result. |
| Method | `Failure(string message)` | Constructs a failure describing an invalid operation. Returns: A failed result. |
| Method | `GetHashCode()` | Inherited documentation. |
| Method | `Map<T>(Func<T> mapper)` | Maps success to a value; the delegate is not invoked for failure. Returns: The mapped result or the original failure. |
| Method | `Match<TResult>(Func<TResult> onSuccess, Func<Exception, TResult> onFailure)` | Chooses the successful or failed branch; branch exceptions propagate to the caller. Returns: The selected branch result. |
| Method | `operator !=(Result, Result)` | Compares result values for inequality. |
| Method | `operator ==(Result, Result)` | Compares result values for equality. |
| Method | `Success()` | Constructs an explicit successful result. Returns: A successful result. |
| Method | `ToResult<T>(T value)` | Adds a value to a success while preserving an existing failure. Returns: A typed result. |
| Method | `ToString()` | Inherited documentation. |
| Method | `Try(Action action)` | Explicitly captures ordinary action exceptions; cancellation continues as cancellation. Returns: Success or the captured failure. |
| Method | `TryAsync(Func<Task> action)` | Explicitly captures an asynchronous operation's ordinary exceptions while preserving cancellation. Returns: Success or the captured failure. |

### `Result<T>` {#type-gframework-core-functional-result-1}

Represents an explicit successful value or a failure carrying its original exception.

> Default is a failure, never an additional Bottom state. Map and Bind propagate delegate exceptions; explicit Try/TryAsync capture ordinary exceptions while cancellation propagates. Failures compare by exception type and ordinal message, without imposing an arbitrary order on results.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Result(bool, T, Exception)` | Creates a value through unambiguous explicit factories, including when T is Exception. |
| Property | `Error` | Gets the failure cause; successful results reject error access. |
| Property | `IsFailure` | Gets whether the result is failed, including an uninitialized default value. |
| Property | `IsSuccess` | Gets whether a successful value is present. |
| Method | `Bind<TResult>(Func<T, Result<TResult>> binder)` | Chains a result-returning continuation without capturing its exceptions. Returns: The continuation result or original failure. |
| Method | `BindAsync<TResult>(Func<T, Task<Result<TResult>>> binder)` | Chains asynchronously with the same exception propagation as synchronous Bind. Returns: The continuation result or original failure. |
| Method | `Equals(object)` | Inherited documentation. |
| Method | `Equals(Result<T> other)` | Compares successful values, or failure type and ordinal message. Returns: Whether both results have the same value semantics. |
| Method | `Failure(Exception error)` | Constructs a failure while preserving exception identity. Returns: A failed result. |
| Method | `Failure(string message)` | Constructs a failure describing an invalid operation. Returns: A failed result. |
| Method | `GetHashCode()` | Inherited documentation. |
| Method | `IfFail(Action<Exception> action)` | Observes any failure, including a default result. |
| Method | `IfFail(Func<Exception, T> fallback)` | Returns the successful value or derives a fallback from its failure. Returns: The successful value or fallback. |
| Method | `IfFail(T defaultValue)` | Returns the successful value or an explicit fallback. Returns: The successful value or fallback. |
| Method | `IfSucc(Action<T> action)` | Observes a successful value. |
| Method | `implicit operator Result<T>(T)` | Converts a value to a success, including a value whose type is Exception. |
| Method | `Map<TResult>(Func<T, TResult> mapper)` | Maps the successful value without capturing mapper exceptions. Returns: The mapped success or original failure. |
| Method | `MapAsync<TResult>(Func<T, Task<TResult>> mapper)` | Maps asynchronously with the same exception propagation as synchronous Map. Returns: The mapped success or original failure. |
| Method | `Match(Action<T> succ, Action<Exception> fail)` | Executes one branch; delegate exceptions propagate. |
| Method | `Match<TResult>(Func<T, TResult> succ, Func<Exception, TResult> fail)` | Chooses one branch, with default results always selecting failure. Returns: The selected branch result. |
| Method | `operator !=(Result<T>, Result<T>)` | Compares result values for inequality. |
| Method | `operator ==(Result<T>, Result<T>)` | Compares result values for equality. |
| Method | `Success(T value)` | Constructs a success; the value may be null when T permits it. Returns: A successful result. |
| Method | `ToString()` | Inherited documentation. |
| Method | `Try(Func<T> function)` | Explicitly captures ordinary function exceptions; cancellation propagates. Returns: Its successful value or captured failure. |
| Method | `TryAsync(Func<Task<T>> function)` | Explicitly captures ordinary asynchronous function exceptions; cancellation propagates. Returns: Its successful value or captured failure. |

### `ResultError` {#type-gframework-core-functional-resulterror}

Shares default-result failure identity and consistent failure value semantics across both result types.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Uninitialized` | Gets the shared marker; reading a default result does not allocate an exception. |
| Method | `Equals(Exception, Exception)` | Compares failure classifications and their ordinal descriptions. |
| Method | `GetHashCode(Exception)` | Hashes precisely the failure values used by equality. |

### `ResultExtensions` {#type-gframework-core-functional-resultextensions}

Aggregates, validates and observes result values without hiding exceptions from application delegates.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Combine<T>(IEnumerable<Result<T>> results)` | Combines successful values in enumeration order and returns the first failure, including defaults. Returns: The accumulated values, or the first failure. |
| Method | `Ensure<T>(Result<T> result, Func<T, bool> predicate, Func<T, Exception> exceptionFactory)` | Checks a successful value; predicate and error-factory exceptions propagate. Returns: The original value or a failed validation. |
| Method | `Ensure<T>(Result<T> result, Func<T, bool> predicate, string errorMessage)` | Checks a successful value without changing an existing failure. Returns: The original value or a failed validation. |
| Method | `OnFailure<T>(Result<T> result, Action<Exception> action)` | Observes a failure, including a default result, and returns the same result. Returns: The original result. |
| Method | `OnSuccess<T>(Result<T> result, Action<T> action)` | Observes a success and returns the same result for composition. Returns: The original result. |
| Method | `ToNullable<T>(Result<T> result)` | Converts a successful value type to a nullable value and a failure to null. Returns: The successful value, or null. |
| Method | `ToResult<T>(T value, string errorMessage)` | Converts a nonnull reference to success and null to an explicit failure. Returns: A successful reference or failure. |
| Method | `ToResult<T>(T? value, string errorMessage)` | Converts a present nullable value to success and null to an explicit failure. Returns: A successful value or failure. |

## `GFramework.Core.Functional.Async` {#ns-gframework-core-functional-async}

### `AsyncFunctionalExtensions` {#type-gframework-core-functional-async-asyncfunctionalextensions}

异步函数式编程扩展方法

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `TryAsync<T>(Func<Task<T>> func)` | 安全执行异步操作，将异常包装为 Result 类型 Returns: 包含结果或异常的 Result 对象 |
| Method | `WithRetryAsync<T>(Func<Task<T>> taskFactory, int maxRetries, TimeSpan delay, Func<Exception, bool> shouldRetry, bool throwOriginal)` | 为任务工厂添加重试机制 Returns: 任务结果 |

## `GFramework.Core.Functional.Control` {#ns-gframework-core-functional-control}

### `ControlExtensions` {#type-gframework-core-functional-control-controlextensions}

控制流扩展方法类，提供函数式编程风格的控制结构

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `RepeatUntil<TSource>(TSource value, Func<TSource, TSource> func, Func<TSource, bool> predicate, int maxIterations)` | RepeatUntil：重复执行函数直到条件满足 Returns: 满足条件时的值 |
| Method | `Retry<TResult>(Func<TResult> func, int maxRetries, int delayMilliseconds)` | Retry：同步重试机制，失败时重试指定次数 Returns: 函数执行结果 |
| Method | `TakeIf<TSource>(TSource value, Func<TSource, bool> predicate)` | TakeIf：条件返回值或null Returns: 条件为真时返回原值，否则返回null |
| Method | `TakeIfValue<TSource>(TSource value, Func<TSource, bool> predicate)` | TakeIfValue：值类型版本的 TakeIf，返回 Nullable Returns: 条件为真时返回原值，否则返回 null |
| Method | `TakeUnless<TSource>(TSource value, Func<TSource, bool> predicate)` | TakeUnless：条件相反的TakeIf Returns: 条件为假时返回原值，否则返回null |
| Method | `TakeUnlessValue<TSource>(TSource value, Func<TSource, bool> predicate)` | TakeUnlessValue：值类型版本的 TakeUnless，返回 Nullable Returns: 条件为假时返回原值，否则返回 null |
| Method | `When<TSource>(TSource value, Func<TSource, bool> predicate, Action<TSource> action)` | When：条件执行，满足条件时执行操作并返回原值 Returns: 原始值 |

## `GFramework.Core.Functional.Functions` {#ns-gframework-core-functional-functions}

### `FunctionExtensions` {#type-gframework-core-functional-functions-functionextensions}

函数式编程扩展方法集合，提供柯里化、偏函数应用、重复执行、安全执行和缓存等功能

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AndThen<T, TIntermediate, TResult>(Func<T, TIntermediate> f, Func<TIntermediate, TResult> g)` | AndThen：函数链式调用，返回 g(f(x)) 数学表示：(f &gt;&gt; g)(x) = g(f(x)) Returns: 链式调用后的函数 |
| Method | `Compose<T, TIntermediate, TResult>(Func<TIntermediate, TResult> f, Func<T, TIntermediate> g)` | Compose：函数组合，返回 f(g(x)) 数学表示：(f ∘ g)(x) = f(g(x)) Returns: 组合后的函数 |
| Method | `Curry<T1, T2, T3, TResult>(Func<T1, T2, T3, TResult> func)` | Curry：将三参数函数柯里化为嵌套的单参数函数 Returns: 柯里化后的函数 |
| Method | `Curry<T1, T2, TResult>(Func<T1, T2, TResult> func)` | Curry：将二参数函数柯里化为嵌套的单参数函数 Returns: 柯里化后的函数 |
| Method | `Defer<TResult>(Func<TResult> func)` | Defer：延迟执行函数，返回 Lazy&lt;T&gt; Returns: 包装了延迟执行的 Lazy 对象 |
| Method | `MemoizeUnbounded<T1, T2>(Func<TMethod, TMethod2>)` | MemoizeUnbounded： 对函数结果进行无界缓存（线程安全） ⚠ 注意： - 缓存永不释放 - TSource 必须具有稳定的 Equals / GetHashCode - 仅适用于纯函数 |
| Method | `Once<TResult>(Func<TResult> func)` | Once：确保函数只执行一次，后续调用返回缓存的结果（线程安全） Returns: 包装后的函数，确保只执行一次 |
| Method | `Partial<T1, T2, T3>(Func<TMethod, TMethod2, TMethod3>, TMethod)` | Partial：部分应用（二参数函数固定第一个参数） ⚠ 偏函数应用属于高级用法，不建议在业务代码滥用 |
| Method | `Repeat<T>(TMethod, int, Func<TMethod, TMethod>)` | Repeat：对值重复应用函数 n 次 |
| Method | `Try<T1, T2>(TMethod, Func<TMethod, TMethod2>)` | Executes a value transformation and captures ordinary exceptions in a Result; cancellation propagates. |
| Method | `Uncurry<T1, T2, TResult>(Func<T1, Func<T2, TResult>> func)` | Uncurry：将柯里化的函数还原为多参数函数 Returns: 还原后的多参数函数 |

## `GFramework.Core.Functional.Pipe` {#ns-gframework-core-functional-pipe}

### `PipeExtensions` {#type-gframework-core-functional-pipe-pipeextensions}

提供函数式编程中的管道和组合操作扩展方法

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Also<T>(TMethod, Action<TMethod>)` | Also： 对值执行副作用操作并返回原值 适用于日志、调试、状态同步等场景 |
| Method | `Let<TSource, TResult>(TSource value, Func<TSource, TResult> transform)` | Let： 作用域函数，将值传递给函数并返回结果 与 Pipe 功能相同，但提供不同的语义（Kotlin 风格） Returns: 转换后的值 |
| Method | `Pipe<TSource, TResult>(TSource value, Func<TSource, TResult> func)` | Pipe： 管道操作符，将值传递给函数并返回结果 用于构建流式的函数调用链 Returns: 转换后的值 |
| Method | `PipeIf<TSource, TResult>(TSource value, Func<TSource, bool> predicate, Func<TSource, TResult> ifTrue, Func<TSource, TResult> ifFalse)` | PipeIf： 条件管道，根据条件选择不同的转换函数 Returns: 转换后的值 |
| Method | `Tap<T>(T value, Action<T> action)` | Tap： Also 的别名，对值执行副作用操作并返回原值 提供更符合某些编程风格的命名 Returns: 原始值 |

## `GFramework.Core.Localization` {#ns-gframework-core-localization}

### `Bcp47LocaleFallbackChain` {#type-gframework-core-localization-bcp47localefallbackchain}

BCP-47 语言标签回退链构造工具，用于将具体区域标签逐级截断为父级语言标签并衔接默认回退语言。

> 例如输入 `zh-Hans-CN` 且默认回退为 `en` 时，生成的回退链为 `["zh-Hans-CN", "zh-Hans", "zh", "en"]`。 下划线分隔符（例如 `zh_Hans_CN`）会先保留原始输入，再展开标准连字符形式的 BCP-47 父级链， 以兼容历史目录命名与标准 BCP-47 标签。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Build(string locale, string fallbackLocale)` | 构造指定 locale 的有序回退链（从最具体到最通用，按不区分大小写去重）。 Returns: 从最具体到最通用的不可变回退链列表。 |

### `CldrPluralRuleResolver` {#type-gframework-core-localization-cldrpluralruleresolver}

基于 Unicode CLDR 基数复数规则的默认 `IPluralRuleResolver` 实现。

> 无状态、线程安全且不依赖反射，可直接用于 NativeAOT 与高并发本地化读取路径。 覆盖东亚无复数变化语系（中/日/韩/越/泰等）、日耳曼/罗曼语系（英/德/西/意/法等）、 斯拉夫语系（俄/乌/波/捷/斯洛伐克等）、阿拉伯语及威尔士语的常用 CLDR 基数分类规则。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Default` | 获取全局共享的默认无状态 CLDR 复数规则解析器实例。 |
| Method | `Resolve(CultureInfo, decimal)` | Inherited documentation. |
| Method | `Resolve(CultureInfo, long)` | Inherited documentation. |

### `FileLocalizationTableSource` {#type-gframework-core-localization-filelocalizationtablesource}

基于文件系统目录的本地化表数据源，按 `<root>/<locale>/*.json` 布局加载扁平 JSON 文本表。

> 使用源生成的 `LocalizationJsonContext` 反序列化 JSON，兼容 IL 裁剪与 NativeAOT； 并对 locale 标识执行路径穿越校验，禁止访问根目录之外的文件路径。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FileLocalizationTableSource(string rootPath)` | 使用指定本地化根目录初始化文件系统数据源。 |
| Property | `RootPath` | 获取此数据源绑定的本地化根路径。 |
| Method | `GetAvailableLocales()` | Inherited documentation. |
| Method | `LoadLocaleTables(string)` | Inherited documentation. |
| Method | `ValidateLocaleCode(string locale, string paramName)` | 校验 locale 代码不包含路径分隔符、绝对路径或路径穿越片段。 |

### `InMemoryLocalizationTableSource` {#type-gframework-core-localization-inmemorylocalizationtablesource}

线程安全的内存本地化表数据源，适用于单元测试、内嵌默认文本或运行期动态覆写场景。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AddTable(string locale, string tableName, IReadOnlyDictionary<string, string> entries)` | 为指定 locale 注册或替换整张本地化表。 Returns: 当前数据源实例，便于链式配置。 |
| Method | `GetAvailableLocales()` | Inherited documentation. |
| Method | `LoadLocaleTables(string)` | Inherited documentation. |
| Method | `RemoveLocale(string locale)` | 移除指定 locale 下的所有内存表。 Returns: 如果该 locale 原本存在并被移除则返回 `true`；否则返回 `false`。 |
| Method | `SetEntry(string locale, string tableName, string key, string value)` | 为指定 locale 与表设置单个本地化键值条目。 Returns: 当前数据源实例，便于链式配置。 |

### `JsonLocalizationTableSource` {#type-gframework-core-localization-jsonlocalizationtablesource}

基于原始 JSON 字符串内容的本地化表数据源，适用于嵌入资源、远端下发文本或自定义虚拟文件系统。

> 所有 JSON 负载均通过源生成上下文 `LocalizationJsonContext` 解析，确保完全兼容 IL 裁剪与 NativeAOT。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AddTableJson(string locale, string tableName, string json)` | 解析并注册指定 locale 与表名对应的扁平 JSON 键值对文档。 Returns: 当前数据源实例，便于链式调用。 |
| Method | `GetAvailableLocales()` | Inherited documentation. |
| Method | `LoadLocaleTables(string)` | Inherited documentation. |

### `LocalizationJsonContext` {#type-gframework-core-localization-localizationjsoncontext}

为 `LocalizationManager` 的 JSON 词典加载提供 AOT 安全的 `Text.Json` 源生成上下文。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationJsonContext()` | Inherited documentation. |
| Constructor | `LocalizationJsonContext(JsonSerializerOptions)` | Inherited documentation. |
| Property | `Default` | The default `JsonSerializerContext` associated with a default `JsonSerializerOptions` instance. |
| Property | `DictionaryStringString` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `GeneratedSerializerOptions` | The source-generated options associated with this context. |
| Property | `String` | Defines the source generated JSON serialization contract metadata for a given type. |
| Method | `GetTypeInfo(Type)` | Inherited documentation. |

### `LocalizationManager` {#type-gframework-core-localization-localizationmanager}

本地化服务核心实现，同时提供统一的 `ILocalizationService` 与按表分区的 `ITableLocalizationService` 能力。

> 支持可插拔的 `ILocalizationTableSource` 数据源（文件系统、内存、JSON 或自定义实现）、 BCP-47 语言标签回退链（如 `zh-Hans-CN → zh-Hans → zh → FallbackLanguage`）、 Unicode CLDR 基数复数规则解析，以及基于不可变快照原子替换的无锁并发读取： 读取方通过 `Volatile.Read` 读取完整快照，语言切换与热重载绝不会暴露半加载状态。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationManager(LocalizationConfig config)` | 使用基于文件系统目录的默认表数据源初始化本地化管理器。 |
| Constructor | `LocalizationManager(LocalizationConfig config, ILocalizationTableSource tableSource, IPluralRuleResolver pluralRuleResolver)` | 使用指定配置、表数据源与 CLDR 复数解析器初始化本地化管理器。 |
| Property | `AvailableLocales` | Inherited documentation. |
| Property | `CurrentCulture` | Inherited documentation. |
| Property | `CurrentLocale` | Inherited documentation. |
| Property | `PluralRuleResolver` | 获取当前生效的 CLDR 复数规则解析器。 |
| Method | `Destroy()` | Inherited documentation. |
| Method | `FromSource(ILocalizationTableSource tableSource, LocalizationConfig config, IPluralRuleResolver pluralRuleResolver)` | 使用自定义 `ILocalizationTableSource` 创建本地化管理器实例。 Returns: 新的 `LocalizationManager` 实例。 |
| Method | `Get(LocalizedMessage)` | Inherited documentation. |
| Method | `Get(string, object[])` | Inherited documentation. |
| Method | `GetFormatter(string)` | Inherited documentation. |
| Method | `GetPlural(IReadOnlyDictionary<LocalizationPluralCategory, string> categoryKeys, long count, object[] arguments)` | 按显式 CLDR 复数分类映射表选择本地化键并格式化文本；未命中精确分类时自动回退至 `LocalizationPluralCategory.Other`。 Returns: 翻译并格式化后的展示文本；映射为空且无法回退时返回空字符串。 |
| Method | `GetPlural(string keyBase, long count, object[] arguments)` | 按当前区域文化的 CLDR 复数规则解析分类，并依次查找 `{keyBase}.{category}`、 `{keyBase}.other` 与 `{keyBase}`。 Returns: 翻译并格式化后的展示文本。 |
| Method | `GetPlural(string, string, long, object[])` | Inherited documentation. |
| Method | `GetString(string, string)` | Inherited documentation. |
| Method | `GetTable(string)` | Inherited documentation. |
| Method | `GetText(string, string)` | Inherited documentation. |
| Method | `Initialize()` | Inherited documentation. |
| Method | `LoadLocaleChainIntoCache(string, Dictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>>, Dictionary<string, IReadOnlyDictionary<string, ILocalizationTable>>)` | 按 BCP-47 回退链从最宽泛的默认回退语言向上加载到目标语言，并逐级链接 `LocalizationTable.Fallback`。 |
| Method | `NormalizeLocale(string)` | Inherited documentation. |
| Method | `RegisterFormatter(string, ILocalizationFormatter)` | Inherited documentation. |
| Method | `Reload()` | 从底层 `ILocalizationTableSource` 重新扫描可用语言并重载当前 locale 的完整回退链， 通过原子不可变快照替换发布更新，保证并发读取方不会观测到中间状态。 |
| Method | `ResolvePluralCategory(decimal count)` | 依据当前生效的区域文化解析指定十进制数量的 CLDR 基数复数分类。 Returns: 解析得到的 `LocalizationPluralCategory`。 |
| Method | `ResolvePluralCategory(long count)` | 依据当前生效的区域文化解析指定整数数量的 CLDR 基数复数分类。 Returns: 解析得到的 `LocalizationPluralCategory`。 |
| Method | `SelectPluralKey(string singularKey, string pluralKey, long count, CultureInfo culture)` | 依据文化与数量选择单数或复数本地化键。 Returns: 应查询的目标键。 |
| Method | `SetLocale(string)` | Inherited documentation. |
| Method | `TryGet(string, ref string)` | Inherited documentation. |
| Method | `TryGetText(string, string, ref string)` | Inherited documentation. |
| Event | `LocaleChanged` | Inherited documentation. |

### `LocalizationManager.LocalizationSnapshot` {#type-gframework-core-localization-localizationmanager-localizationsnapshot}

本地化管理器的不可变运行时快照，确保并发读取方与重载/切换操作完全隔离。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationSnapshot(string, CultureInfo, IReadOnlyList<string>, IReadOnlyDictionary<string, ILocalizationTable>, IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>>, IReadOnl...` | 本地化管理器的不可变运行时快照，确保并发读取方与重载/切换操作完全隔离。 |
| Property | `ActiveTables` | 获取当前 locale 对应的只读表映射。 |
| Property | `AvailableLocales` | 获取已扫描的可用 locale 只读列表。 |
| Property | `CurrentCulture` | 获取当前生效的区域文化对象。 |
| Property | `CurrentLocale` | 获取当前生效的规范化 locale 代码。 |
| Property | `LoadedLocales` | 获取已缓存的各请求 locale 完整回退链表集合映射。 |
| Property | `RawLocales` | 获取已按 locale 缓存的原始表数据映射。 |
| Method | `CreateEmpty(string locale, CultureInfo culture)` | 构造不包含任何已加载表的空快照。 Returns: 空的不可变快照实例。 |

### `LocalizationString` {#type-gframework-core-localization-localizationstring}

本地化字符串实现

> 初始化本地化字符串

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationString(ITableLocalizationService manager, string table, string key)` | 本地化字符串实现 |
| Property | `Key` | Inherited documentation. |
| Property | `Table` | Inherited documentation. |
| Method | `Exists()` | 检查当前本地化键是否存在于本地化管理器中 Returns: 如果存在返回 true；否则返回 false |
| Method | `Format()` | 格式化本地化字符串，将模板中的变量占位符替换为实际值 Returns: 格式化后的完整字符串。如果本地化文本不存在，则返回 "[Table.Key]" 格式的占位符 |
| Method | `FormatMatch(Match match, Dictionary<string, object> variables, ITableLocalizationService manager)` | 处理单个正则表达式匹配项，根据是否有格式化器决定如何处理变量值 Returns: 替换后的字符串。如果变量不存在则返回原始匹配值；如果有格式化器则尝试格式化，失败则使用默认格式化 |
| Method | `FormatString(string template, Dictionary<string, object> variables, ITableLocalizationService manager)` | 格式化字符串（支持变量替换和格式化器） Returns: 格式化后的字符串。如果模板为空或 null，则直接返回原模板 |
| Method | `FormatValue(object value, ITableLocalizationService manager)` | 对变量值进行默认格式化，不使用自定义格式化器 Returns: 格式化后的字符串。如果值实现 IFormattable 接口则使用其 ToString 方法，否则调用默认的 ToString 方法 |
| Method | `FormatVariableRegex_()` | — |
| Method | `GetFormatter(ITableLocalizationService manager, string name)` | 从本地化管理器获取指定名称的格式化器 Returns: 如果找到对应的格式化器则返回；否则返回 null |
| Method | `GetOptionalGroupValue(Match match, string groupName)` | 获取正则表达式匹配组中的可选值 Returns: 如果该组匹配成功则返回其值；否则返回 null |
| Method | `GetRaw()` | 获取原始的本地化文本，不进行任何变量替换 Returns: 本地化文本。如果在本地化管理器中未找到对应的文本，则返回 "[Table.Key]" 格式的占位符 |
| Method | `TryFormatValue(Match match, object value, string formatterName, ITableLocalizationService manager, ref string result)` | 尝试使用指定的格式化器格式化变量值 Returns: 如果格式化成功返回 true；否则返回 false，此时 result 为空字符串 |
| Method | `WithVariable(string name, object value)` | 添加单个变量到本地化字符串中 Returns: 返回当前的 LocalizationString 实例，支持链式调用 |
| Method | `WithVariables(ValueTuple<string, object>[] variables)` | 批量添加多个变量到本地化字符串中 Returns: 返回当前的 LocalizationString 实例，支持链式调用 |
| Field | `FormatterArgsGroupName` | 正则分组名：格式化器参数。 |
| Field | `FormatterGroupName` | 正则分组名：格式化器名。 |
| Field | `FormatVariablePattern` | 匹配 &#123;variableName&#125; 或 &#123;variableName:formatter:args&#125; 的正则表达式模式 |
| Field | `FormatVariableRegex` | 预编译的静态正则表达式，用于格式化字符串中的变量替换 |
| Field | `VariableGroupName` | 正则分组名：变量名。 |

### `LocalizationTable` {#type-gframework-core-localization-localizationtable}

本地化表实现

> 初始化本地化表

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationTable(string name, string language, IReadOnlyDictionary<string, string> data, ILocalizationTable fallback)` | 本地化表实现 |
| Property | `Fallback` | 获取回退表，当当前表找不到键时用于查找 |
| Property | `Language` | 获取语言代码 |
| Property | `Name` | 获取本地化表的名称 |
| Method | `ContainsKey(string key)` | 检查是否包含指定的键 Returns: 如果存在则返回 true，否则返回 false |
| Method | `GetKeys()` | 获取所有可用的本地化键集合 Returns: 包含所有键的可枚举集合 |
| Method | `GetRawText(string key)` | 获取指定键的原始文本内容 Returns: 找到的本地化文本值 |
| Method | `Merge(IReadOnlyDictionary<string, string> overrides)` | 合并覆盖数据到当前表 |
| Field | `_data` | 存储原始本地化数据的字典 |
| Field | `_overrides` | 存储覆盖数据的字典，优先级高于原始数据 |

## `GFramework.Core.Localization.Formatters` {#ns-gframework-core-localization-formatters}

### `CompactNumberLocalizationFormatter` {#type-gframework-core-localization-formatters-compactnumberlocalizationformatter}

紧凑数值格式化器。 格式: &#123;value:compact&#125; 或 &#123;value:compact:maxDecimals=2,trimZeros=false&#125;

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Name` | 获取格式化器的名称 |
| Method | `TryApplyOption(string key, string value, ref int maxDecimalPlaces, ref int minDecimalPlaces, ref bool trimTrailingZeros, ref bool useGroupingBelowThreshold)` | 尝试将解析得到的键值对应用到相应的选项变量中。 Returns: 如果值成功解析或键名未知则返回true；如果键名已知但值解析失败则返回false |
| Method | `TryFormat(string format, object value, IFormatProvider provider, ref string result)` | 尝试将指定值按照紧凑数值格式进行格式化 Returns: 如果格式化成功则返回true；如果格式字符串无效或格式化失败则返回false |
| Method | `TryParseOptions(string format, IFormatProvider provider, ref NumericFormatOptions options)` | 尝试解析格式字符串中的选项参数 Returns: 如果所有选项都正确解析则返回true；如果有任何语法错误或无效值则返回false |
| Method | `TryParseSegment(string segment, ref string key, ref string value)` | 尝试解析格式字符串中的单个键值对片段。 Returns: 如果片段格式有效且成功解析则返回true；如果格式无效（如缺少分隔符、空键等）则返回false |

### `ConditionalFormatter` {#type-gframework-core-localization-formatters-conditionalformatter}

条件格式化器 格式: &#123;condition:if:trueText|falseText&#125; 示例: &#123;upgraded:if:Upgraded|Normal&#125;

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Name` | Inherited documentation. |
| Method | `TryFormat(string, object, IFormatProvider, ref string)` | Inherited documentation. |

### `PluralFormatter` {#type-gframework-core-localization-formatters-pluralformatter}

复数格式化器，兼容双段式语法与 Unicode CLDR 分类语法。

> 支持两种模板格式： 双段式：`{count:plural:singular|plural}`（例如 `{count:plural:item|items}`）。; CLDR 分类式：`{count:plural:zero=none|one=1 item|few=a few|many=many|other=items}`。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PluralFormatter(IPluralRuleResolver pluralRuleResolver)` | 复数格式化器，兼容双段式语法与 Unicode CLDR 分类语法。 |
| Property | `Name` | Inherited documentation. |
| Method | `TryFormat(string, object, IFormatProvider, ref string)` | Inherited documentation. |

## `GFramework.Core.Logging` {#ns-gframework-core-logging}

### `AppenderConfiguration` {#type-gframework-core-logging-appenderconfiguration}

Appender 配置。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `BufferSize` | 缓冲区大小（仅用于 Async）。 |
| Property | `FilePath` | 文件路径（仅用于 File 和 RollingFile）。 |
| Property | `Filter` | 过滤器配置。 |
| Property | `Formatter` | 格式化器类型（Default, Json）。 |
| Property | `InnerAppender` | 内部 Appender 配置（仅用于 Async）。 |
| Property | `MaxFileCount` | 最大文件数量（仅用于 RollingFile）。 |
| Property | `MaxFileSize` | 最大文件大小（仅用于 RollingFile，字节）。 |
| Property | `Type` | Appender 类型（Console, File, RollingFile, Async）。 |
| Property | `UseColors` | 是否使用颜色（仅用于 Console）。 |

### `AppenderLoggerProvider` {#type-gframework-core-logging-appenderloggerprovider}

标准 `ILoggerProvider` 到自有输出引擎（appender/formatter/filter 管线）的适配器。 标准日志调用被转换为 `LogEntry` 后交给注册的 appender 集合， 使 Console/File/RollingFile/Async/Statistics 等既有输出能力继续可用， 而消费者只需面向 Microsoft.Extensions.Logging 契约。

> 生命周期：provider 由标准 `ILoggerFactory` 持有，工厂释放时调用 `AppenderLoggerProvider.Dispose()`，转发给实现 `IDisposable` 的 appender。 级别过滤：结构性级别过滤由工厂的 filter 规则完成；appender 自身的 `ILogFilter` 在输出管线内继续生效。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AppenderLoggerProvider(IEnumerable<ILogAppender> appenders)` | 创建适配器 provider。 |
| Property | `IsDisposed` | 获取 provider 是否已释放。 |
| Method | `Append(LogEntry)` | 向全部 appender 追加一个条目；已释放时静默返回，单个 appender 异常不阻断其余输出。 |
| Method | `CreateLogger(string)` | Inherited documentation. |
| Method | `Dispose()` | 幂等释放 provider 并转发给所有实现 `IDisposable` 的 appender。 单个 appender 释放失败不阻止其余 appender 释放；释放后已有记录器静默忽略新日志。 |
| Field | `_appenders` | 接收所有条目的 appender 集合，顺序即输出顺序。 |
| Field | `_disposed` | 释放状态原子标记（0 未释放，1 已释放）。 |
| Field | `_loggers` | 按类别缓存的适配记录器；标准工厂同样按类别缓存，这里避免重复分配。 |

### `AppenderLoggerProvider.AppenderLogger` {#type-gframework-core-logging-appenderloggerprovider-appenderlogger}

把标准 `ILogger` 调用转换为 `LogEntry` 的适配记录器。

> 创建绑定到指定类别与 provider 的适配记录器。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AppenderLogger(string, AppenderLoggerProvider)` | 把标准 `ILogger` 调用转换为 `LogEntry` 的适配记录器。 |
| Method | `BeginScope<T>(TMethod)` | Inherited documentation. |
| Method | `ExtractProperties<T>(TMethod)` | 识别标准结构化状态（键值对列表）并按需提取为属性字典； 仅包含 `{OriginalFormat}` 或非键值对状态时直接返回 `null`，避免分配空字典。 |
| Method | `IsEnabled(LogLevel)` | Inherited documentation. |
| Method | `Log<T>(LogLevel, EventId, TMethod, Exception, Func<TMethod, Exception, string>)` | 把一次标准日志调用转换为 `LogEntry` 并推入 appender 管线。 仅当结构化状态包含业务属性时按需分配属性字典。 |

### `FilterConfiguration` {#type-gframework-core-logging-filterconfiguration}

过滤器配置。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Filters` | 子过滤器列表（用于 Composite 过滤器）。 |
| Property | `MinLevel` | 最小日志级别（用于 LogLevel 过滤器）。 |
| Property | `Namespaces` | 命名空间前缀列表（用于 Namespace 过滤器）。 |
| Property | `Type` | 过滤器类型（LogLevel, Namespace, Composite）。 |

### `LoggingConfiguration` {#type-gframework-core-logging-loggingconfiguration}

日志配置类

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Appenders` | Appender 配置列表 |
| Property | `LoggerLevels` | 特定 Logger 的日志级别配置 |
| Property | `MinLevel` | 全局最小日志级别 |

### `LoggingConfigurationJsonContext` {#type-gframework-core-logging-loggingconfigurationjsoncontext}

为 `LoggingConfigurationLoader` 提供 NativeAOT 与裁剪安全的 `Text.Json` 源生成序列化上下文。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LoggingConfigurationJsonContext()` | Inherited documentation. |
| Constructor | `LoggingConfigurationJsonContext(JsonSerializerOptions)` | Inherited documentation. |
| Property | `AppenderConfiguration` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `Boolean` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `Default` | The default `JsonSerializerContext` associated with a default `JsonSerializerOptions` instance. |
| Property | `DictionaryStringLogLevel` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `FilterConfiguration` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `GeneratedSerializerOptions` | The source-generated options associated with this context. |
| Property | `Int32` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `Int64` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `ListAppenderConfiguration` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `ListFilterConfiguration` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `ListString` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `LoggingConfiguration` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `LogLevel` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `NullableLogLevel` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `String` | Defines the source generated JSON serialization contract metadata for a given type. |
| Method | `GetTypeInfo(Type)` | Inherited documentation. |

### `LoggingConfigurationLoader` {#type-gframework-core-logging-loggingconfigurationloader}

日志配置加载器，使用源生成 `LoggingConfigurationJsonContext` 实现零反射 JSON 配置解析。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CreateAppender(AppenderConfiguration)` | 根据配置创建 Appender |
| Method | `CreateAsyncAppender(AppenderConfiguration config)` | 根据配置创建异步 Appender，并在外层初始化失败时及时释放已创建的内部 Appender。 Returns: 创建的 `AsyncLogAppender` 实例。 |
| Method | `CreateFactory(LoggingConfiguration config)` | 根据配置创建标准 `ILoggerFactory`。 工厂内置一个把输出转发到配置 appender 的 `AppenderLoggerProvider`， 配置的全局最小级别与分类级别映射为标准 filter 规则。 Returns: 标准 Logger 工厂；调用方拥有释放责任。 |
| Method | `CreateFilter(FilterConfiguration)` | 根据配置创建过滤器 |
| Method | `CreateFormatter(string)` | 根据配置创建格式化器 |
| Method | `LoadFromJson(string filePath)` | 从 JSON 文件加载配置 Returns: 日志配置对象 |
| Method | `LoadFromJsonString(string json)` | 从 JSON 字符串加载配置 Returns: 日志配置对象 |

## `GFramework.Core.Logging.Appenders` {#ns-gframework-core-logging-appenders}

### `AsyncLogAppender` {#type-gframework-core-logging-appenders-asynclogappender}

异步日志输出器，使用 `Channel` 将调用线程与慢速日志目标解耦。

> 该输出器在后台线程中顺序消费日志条目，因此调用方不会因为文件 IO 或其他慢速输出目标而阻塞。
> 内部输出器抛出的异常不会重新抛回调用线程；如需观察后台处理失败，请在构造函数中提供 `processingErrorHandler` 回调。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AsyncLogAppender(ILogAppender innerAppender, int bufferSize, Action<Exception> processingErrorHandler)` | 创建异步日志输出器 |
| Property | `DroppedCount` | 获取因缓冲区已满或通道已关闭而被丢弃的日志条目总数。 |
| Property | `IsCompleted` | 获取是否已完成处理 |
| Property | `PendingCount` | 获取当前缓冲区中待处理的日志数量。 |
| Method | `Append(LogEntry entry)` | 追加日志条目（非阻塞） |
| Method | `Dispose()` | 释放资源 |
| Method | `DisposeAsync()` | 异步释放资源：关闭日志通道并异步等待后台消费者排空与刷新队列，避免阻塞调用线程。 与 `AsyncLogAppender.Dispose()` 共享幂等关闭门控；若内部输出器实现 `IAsyncDisposable` 将优先异步释放。 Returns: 表示异步排空与释放完成的任务。 |
| Method | `DrainRemainingItems()` | 排空尚未消费的队列元素，避免并发等待 Flush 的调用方悬空至超时。 |
| Method | `Flush()` | 刷新缓冲区（ILogAppender 接口实现） 注意：此方法会阻塞直到所有待处理日志写入完成，或超时（默认30秒） 超时结果可通过 OnFlushCompleted 事件观察 |
| Method | `Flush(TimeSpan? timeout)` | 刷新缓冲区，通过向通道投递顺序屏障等待此前所有日志写入并刷新内部输出器。 Returns: 是否成功刷新所有日志（true=成功，false=超时或已释放） |
| Method | `ProcessLogsAsync(CancellationToken)` | 后台处理日志的异步方法。 该循环必须始终保持存活，因此所有内部异常都通过回调上报并被吞掉。 |
| Method | `ProcessQueueItem(QueueItem item)` | 顺序处理单条日志条目或执行刷新屏障。 |
| Method | `ReportProcessingError(Exception exception)` | 上报后台处理异常，同时隔离观察者自身抛出的错误，避免终止处理循环。 取消相关异常表示关闭流程中的预期控制流，不应被视为后台处理失败。 |
| Method | `TryEnqueueFlushBarrier(QueueItem barrier, TimeSpan timeout)` | 尝试在限定超时时间内将刷新屏障写入通道。 Returns: 成功入队返回 `true`；超时、取消或通道关闭返回 `false`。 |
| Event | `OnFlushCompleted` | Flush 操作完成事件；观察者与诊断回调失败不会改变刷新结果。 事件数据通过 `AsyncLogFlushCompletedEventArgs` 提供。 |

### `AsyncLogAppender.QueueItem` {#type-gframework-core-logging-appenders-asynclogappender-queueitem}

通道元素，表示一条待写入日志或一个顺序刷新屏障。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `QueueItem(LogEntry entry)` | 初始化表示普通日志条目的通道元素。 |
| Constructor | `QueueItem(TaskCompletionSource<bool> flushCompletion)` | 初始化表示顺序刷新屏障的通道元素。 |
| Property | `Entry` | 获取待写入日志条目；当该项表示刷新屏障时为 `null`。 |
| Property | `FlushCompletion` | 获取刷新屏障完成信号源；当该项表示普通日志条目时为 `null`。 |

### `ConsoleAppender` {#type-gframework-core-logging-appenders-consoleappender}

控制台日志输出器

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ConsoleAppender(ILogFormatter formatter, TextWriter writer, bool useColors, ILogFilter filter)` | 创建控制台日志输出器 |
| Method | `Append(LogEntry entry)` | 追加日志条目到控制台 |
| Method | `Dispose()` | 释放资源 |
| Method | `Flush()` | 刷新控制台输出 |

### `FileAppender` {#type-gframework-core-logging-appenders-fileappender}

文件日志输出器（线程安全）

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FileAppender(string filePath, ILogFormatter formatter, ILogFilter filter)` | 创建文件日志输出器 |
| Method | `Append(LogEntry entry)` | 追加日志条目到文件 |
| Method | `Dispose()` | 释放资源 |
| Method | `Flush()` | 刷新文件缓冲区 |

### `RollingFileAppender` {#type-gframework-core-logging-appenders-rollingfileappender}

滚动文件日志输出器，支持按大小自动轮转日志文件

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RollingFileAppender(string baseFilePath, long maxFileSize, int maxFileCount, ILogFormatter formatter, ILogFilter filter)` | 创建滚动文件日志输出器 |
| Constructor | `RollingFileAppender(string baseFilePath, long maxFileSize, int maxFileCount, ILogFormatter formatter, ILogFilter filter, RollRetryOptions retryOptions)` | 使用自定义退避时钟与文件操作钩子创建滚动文件日志输出器（内部测试构造入口）。 |
| Property | `ConsecutiveRollFailures` | 获取当前连续轮转失败次数，供诊断与测试观察退避状态。 |
| Method | `Append(LogEntry entry)` | 追加日志条目到文件 |
| Method | `Dispose()` | 释放资源 |
| Method | `EnsureDirectoryExists()` | 确保目录存在 |
| Method | `Flush()` | 刷新文件缓冲区 |
| Method | `GetRolledFileName(int index)` | 获取轮转后的文件名 Returns: 轮转后的文件路径 |
| Method | `InitializeWriter()` | 初始化写入器 |
| Method | `RollFiles()` | 轮转日志文件；任一删除、移动或重开写入器步骤失败时记录有界指数退避，成功时重置退避状态。 |

### `RollingFileAppender.RollRetryOptions` {#type-gframework-core-logging-appenders-rollingfileappender-rollretryoptions}

滚动轮转失败时的指数退避参数与文件操作钩子配置。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RollRetryOptions(TimeProvider TimeProvider, TimeSpan InitialBackoff, TimeSpan MaxBackoff, Action<string> DeleteFile, Action<string, string> MoveFile)` | 滚动轮转失败时的指数退避参数与文件操作钩子配置。 |
| Property | `DeleteFile` | 可选文件删除操作覆写；为 `null` 时使用 `File.Delete(string)`。 |
| Property | `InitialBackoff` | 首次轮转失败后的初始退避时长。 |
| Property | `MaxBackoff` | 指数退避允许达到的最大时长上限。 |
| Property | `MoveFile` | 可选文件移动操作覆写；为 `null` 时使用 `File.Move(string, string)`。 |
| Property | `TimeProvider` | 用于测量退避窗口的时钟源。 |

### `StatisticsAppender` {#type-gframework-core-logging-appenders-statisticsappender}

日志统计 Appender，用于收集日志指标 线程安全：所有方法都是线程安全的

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatisticsAppender(ITimeProvider timeProvider)` | 创建日志统计 Appender |
| Property | `ErrorCount` | 获取错误日志数量（Error + Fatal） |
| Property | `ErrorRate` | 获取错误率（错误数 / 总数） |
| Property | `StartTime` | 获取统计开始时间 |
| Property | `TotalCount` | 获取总日志数量 |
| Property | `Uptime` | 获取运行时长 |
| Method | `Append(LogEntry)` | 追加日志条目 |
| Method | `Dispose()` | 释放资源 |
| Method | `Flush()` | 刷新缓冲区（此 Appender 无需刷新） |
| Method | `GenerateReport()` | 生成统计报告 |
| Method | `GetCountByLevel(LogLevel)` | 获取指定级别的日志数量 |
| Method | `GetCountByLogger(string)` | 获取指定日志记录器的日志数量 |
| Method | `GetLevelCounts()` | 获取所有级别的日志数量 |
| Method | `GetLoggerCounts()` | 获取所有日志记录器的日志数量 |
| Method | `Reset()` | 重置所有统计数据 |

## `GFramework.Core.Logging.Filters` {#ns-gframework-core-logging-filters}

### `CompositeFilter` {#type-gframework-core-logging-filters-compositefilter}

组合多个过滤器的过滤器（AND 逻辑）

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CompositeFilter(ILogFilter[] filters)` | 创建组合过滤器 |
| Method | `ShouldLog(LogEntry entry)` | 判断日志是否通过所有过滤器（AND 逻辑） Returns: 如果所有过滤器都返回 true 则返回 true |

### `LogLevelFilter` {#type-gframework-core-logging-filters-loglevelfilter}

按日志级别过滤的过滤器

> 创建日志级别过滤器

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LogLevelFilter(LogLevel minLevel)` | 按日志级别过滤的过滤器 |
| Method | `ShouldLog(LogEntry entry)` | 判断日志级别是否满足最小级别要求 Returns: 如果日志级别大于等于最小级别返回 true |

### `NamespaceFilter` {#type-gframework-core-logging-filters-namespacefilter}

按命名空间前缀过滤的过滤器

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NamespaceFilter(string[] allowedPrefixes)` | 创建命名空间过滤器 |
| Method | `ShouldLog(LogEntry entry)` | 判断日志记录器名称是否匹配允许的命名空间前缀 Returns: 如果匹配任一前缀返回 true |

### `SamplingFilter` {#type-gframework-core-logging-filters-samplingfilter}

日志采样过滤器，用于限制高频日志的输出 线程安全：所有方法都是线程安全的

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SamplingFilter(int sampleRate, TimeSpan timeWindow, int maxLoggers, ITimeProvider timeProvider)` | 创建日志采样过滤器 |
| Method | `CleanupStaleStates(TimeSpan)` | 清理过期的采样状态 |
| Method | `ShouldLog(LogEntry)` | 判断是否应该记录该日志条目 |

### `SamplingFilter.SamplingState` {#type-gframework-core-logging-filters-samplingfilter-samplingstate}

采样状态

## `GFramework.Core.Logging.Formatters` {#ns-gframework-core-logging-formatters}

### `DefaultLogFormatter` {#type-gframework-core-logging-formatters-defaultlogformatter}

默认日志格式化器，保持与现有格式兼容

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Format(LogEntry entry)` | 将日志条目格式化为默认格式 Returns: 格式化后的日志字符串 |

### `JsonLogFormatter` {#type-gframework-core-logging-formatters-jsonlogformatter}

JSON 格式化器，使用 `Utf8JsonWriter` 将日志条目前向写入为紧凑 JSON， 全程不依赖反射序列化以兼容 NativeAOT 与 IL 裁剪。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Format(LogEntry entry)` | 将日志条目格式化为紧凑 JSON 字符串。 Returns: JSON 格式的日志字符串。 |

## `GFramework.Core.Pause` {#ns-gframework-core-pause}

### `PauseEntry` {#type-gframework-core-pause-pauseentry}

暂停条目（内部数据结构）

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Group` | 暂停组 |
| Property | `Reason` | 暂停原因 |
| Property | `Timestamp` | 创建时间戳 |
| Property | `TokenId` | 令牌 ID |

### `PauseScope` {#type-gframework-core-pause-pausescope}

暂停作用域，支持 using 语法自动管理暂停生命周期

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PauseScope(IPauseStackManager manager, string reason, PauseGroup group)` | 创建暂停作用域 |
| Method | `Dispose()` | 释放作用域，自动恢复暂停 |
| Method | `Dispose(bool disposing)` | 释放资源；在管理器已销毁的情况下静默跳过弹出，避免退出 `using` 块时从 `PauseScope.Dispose()` 抛出异常。 |

### `PauseStackManager` {#type-gframework-core-pause-pausestackmanager}

暂停栈管理器实现，用于管理游戏中的暂停状态。 支持多组暂停、嵌套暂停、以及暂停状态的通知机制。

> 创建暂停栈管理器；未注入日志时使用空输出。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PauseStackManager(ILogger)` | 暂停栈管理器实现，用于管理游戏中的暂停状态。 支持多组暂停、嵌套暂停、以及暂停状态的通知机制。 |
| Method | `BuildSortedHandlerSnapshotLocked()` | 按优先级重建不可变处理器快照，在注册/注销时预先排序以消除状态切换热路径分配。 Returns: 已按优先级排序的处理器快照。 |
| Method | `ClearAll()` | 清空所有暂停组的所有暂停请求。 |
| Method | `ClearGroup(PauseGroup group)` | 清空指定暂停组的所有暂停请求。 |
| Method | `CollectGroupsNeedingDestroyResumeLocked()` | 收集销毁时仍处于暂停状态或最近一次已对外广播为暂停状态的分组列表。 Returns: 需要在销毁时补发恢复通知的分组数组。 |
| Method | `DestroyAsync()` | Stops this manager and releases its synchronization resources once. Returns: The completed shutdown operation. |
| Method | `DisposeAsync()` | 异步销毁方法，在组件销毁时调用。 Returns: 表示异步操作完成的任务。 |
| Method | `GetPauseDepth(PauseGroup group)` | 获取指定暂停组的暂停深度（即嵌套暂停的层数）。 Returns: 暂停深度，0表示未暂停。 |
| Method | `GetPauseReasons(PauseGroup group)` | 获取指定暂停组的所有暂停原因。 Returns: 包含所有暂停原因的只读列表。 |
| Method | `IsPaused(PauseGroup group)` | 查询指定暂停组当前是否处于暂停状态。 Returns: 如果该组处于暂停状态则返回true，否则返回false。 |
| Method | `IsPausedInternal(PauseGroup group)` | 内部查询暂停状态的方法，不加锁。 Returns: 如果该组处于暂停状态则返回true，否则返回false。 |
| Method | `NotifyDestroyedGroups(DestroySnapshot destroySnapshot)` | 在销毁后向所有先前处于暂停状态的分组补发恢复通知。 若当前已有其他通知正在锁外派发，则将销毁快照挂入同一单派发者队列，由活动派发者顺序补发，避免持锁回调或乱序。 |
| Method | `NotifyHandlers(PauseGroup group)` | 以无锁回调的单派发者队列串行通知所有已注册的处理器和事件订阅者暂停状态的变化， 直到已通知状态与分组当前真实暂停状态一致。 |
| Method | `NotifyHandlersSnapshot(PauseGroup group, bool isPaused, IReadOnlyList<IPauseHandler> handlersSnapshot, bool isDestroying)` | 统一使用给定的处理器快照派发暂停状态变化通知。 |
| Method | `PauseScope(string reason, PauseGroup group)` | 创建一个暂停作用域，支持 using 语法自动管理暂停生命周期。 Returns: 表示暂停作用域的 IDisposable 对象。 |
| Method | `Pop(PauseToken token)` | 弹出指定的暂停请求。 Returns: 如果成功弹出则返回true，否则返回false。 |
| Method | `Push(string reason, PauseGroup group)` | 推入一个新的暂停请求到指定的暂停组中。 Returns: 表示此次暂停请求的令牌。 |
| Method | `RaiseDestroyStateChanged(PauseGroup group)` | 在销毁路径中独立保护事件通知，避免订阅方异常中断其他分组的恢复信号。 |
| Method | `RaisePauseStateChanged(PauseGroup group, bool isPaused)` | 以标准事件模式发布暂停状态变化事件。 所有状态变更路径都通过该方法创建统一的事件参数，避免不同调用点出现不一致的载荷。 |
| Method | `RegisterHandler(IPauseHandler handler)` | 注册一个暂停处理器，用于监听暂停状态的变化。 处理器优先级在注册时采集并排序；若后续变更优先级，需先注销再重新注册。 |
| Method | `RemoveEntryFromStack(List<PauseEntry> stack, Guid tokenId)` | 从指定暂停栈中原地移除目标令牌，并保持其他暂停请求的原始顺序。 Returns: 如果找到了目标令牌则返回 `true`。 |
| Method | `ThrowIfDisposed()` | 检查是否已销毁，如果已销毁则抛出异常 |
| Method | `TryBeginDestroy()` | 采集销毁所需的快照并清空内部状态。 Returns: 成功进入销毁阶段时返回销毁快照；如果其他线程已先完成销毁，则返回 `null`。 |
| Method | `TryPopEntry(PauseToken token, bool throwIfDisposed)` | 在锁内执行令牌移除，并返回锁外通知所需的信息。 Returns: 包含本次弹出结果和后续通知决策的快照。 |
| Method | `TryPopIfNotDisposed(PauseToken token)` | 在管理器尚未销毁时安全弹出指定令牌；若管理器已销毁则静默返回 `false`。 供 `PauseStackManager.PauseScope(string, PauseGroup)` 在释放路径中调用，避免销毁后退出 `using` 块时抛出 `ObjectDisposedException`。 Returns: 成功弹出返回 `true`；令牌无效、不存在或管理器已销毁时返回 `false`。 |
| Method | `UnregisterHandler(IPauseHandler handler)` | 注销一个已注册的暂停处理器。 |
| Event | `OnPauseStateChanged` | 暂停状态变化事件；订阅者异常仅记录诊断，不影响令牌归还或阻断其他订阅者。 |

### `PauseStackManager.DestroySnapshot` {#type-gframework-core-pause-pausestackmanager-destroysnapshot}

锁内采集的销毁快照，供锁外补发恢复通知使用。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DestroySnapshot(PauseGroup[] PausedGroups, IPauseHandler[] HandlersSnapshot)` | 锁内采集的销毁快照，供锁外补发恢复通知使用。 |
| Property | `HandlersSnapshot` | 按优先级排序后的处理器快照。 |
| Property | `PausedGroups` | 销毁前仍处于暂停状态的分组。 |

### `PauseStackManager.PopResult` {#type-gframework-core-pause-pausestackmanager-popresult}

Pop 操作的锁内结果快照。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PopResult(bool Found, bool ShouldNotify, PauseGroup NotifyGroup)` | Pop 操作的锁内结果快照。 |
| Property | `Found` | 是否成功移除了目标令牌。 |
| Property | `NotFound` | 表示未找到目标令牌时的默认结果。 |
| Property | `NotifyGroup` | 需要通知的暂停组。 |
| Property | `ShouldNotify` | 是否需要在锁外发出恢复通知。 |

## `GFramework.Core.Pool` {#ns-gframework-core-pool}

### `AbstractObjectPoolSystem<T1, T2>.PoolInfo` {#type-gframework-core-pool-abstractobjectpoolsystem-2-poolinfo}

池信息类，用于管理对象池的核心数据结构和统计信息。 包含对象栈、容量限制以及各类操作的统计计数。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ActiveCount` | 当前活跃（正在使用）的对象数量统计。 |
| Property | `MaxCapacity` | 池中保留的最大对象数量。当释放对象时，如果池中对象数已达到此限制， 对象将被销毁而不是放回池中。设置为 0 表示无限制。 |
| Property | `Stack` | 对象栈，用于存储可复用的对象实例。 |
| Property | `TotalAcquired` | 总共从池中获取的对象数量统计。 |
| Property | `TotalCreated` | 总共创建的对象数量统计。 |
| Property | `TotalDestroyed` | 总共销毁的对象数量统计。 |
| Property | `TotalReleased` | 总共归还到池中的对象数量统计。 |

### `AbstractObjectPoolSystem<TKey, TObject>` {#type-gframework-core-pool-abstractobjectpoolsystem-2}

按键复用引用对象，记录借出身份，防止错误归还污染空闲对象栈。

> 所有操作集中在拥有者线程。Clear/Destroy 只清理空闲对象，活动对象仍由借用者归还。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Acquire(TKey key)` | 获取对象池中的对象，如果池中没有可用对象则创建新的对象 Returns: 获取到的对象实例 |
| Method | `Clear()` | 清空所有对象池中的空闲对象并重置计数统计；已配置的 `PoolInfo.MaxCapacity` 限制会被保留， 以确保此前借出对象稍后归还时仍遵守容量上限。 单个空闲对象在 `IPoolableObject.OnPoolDestroy()` 抛出异常时不会中断其余对象和池的清理， 所有异常将在全部清理完成后重新抛出（单异常保留原类型与堆栈，多异常聚合为 `AggregateException`）。 |
| Method | `Create(TKey key)` | 创建一个新的对象实例（由子类决定怎么创建） Returns: 新创建且未被此池或其他调用方使用的独立对象实例。 |
| Method | `Destroy()` | 系统销毁时的清理操作，清空所有对象池 |
| Method | `GetActiveCount(TKey key)` | 获取指定池的活跃对象数量 Returns: 已被获取但未释放的对象数量 |
| Method | `GetPoolSize(TKey key)` | 获取指定池的当前大小 Returns: 池中可用对象的数量 |
| Method | `GetStatistics(TKey key)` | 获取指定池的统计信息 Returns: 池的统计信息 |
| Method | `Initialize()` | Starts the optional object-pool participant. |
| Method | `OnInit()` | Allows a pool to prepare game-specific state without requiring a framework role. |
| Method | `Prewarm(TKey key, int count)` | 预热对象池，提前创建并初始化空闲对象。 当该键已配置大于 `0` 的 `PoolInfo.MaxCapacity` 时，实际预热数量会自动钳制在剩余空闲容量内， 确保空闲对象数不超过容量上限。 |
| Method | `Release(TKey key, TObject obj)` | 将对象释放回对象池中 |
| Method | `SetMaxCapacity(TKey key, int maxCapacity)` | 设置指定池的最大容量，并立即裁剪超出新上限的空闲缓存对象。 |
| Field | `Pools` | 存储对象池的字典，键为池标识，值为池信息 |

### `ObjectPool<T>` {#type-gframework-core-pool-objectpool-1}

通用泛型对象池，支持容量上限、可选的获取/归还/销毁回调、预热、统计信息、 零分配 `PooledObject<T>` 借用作用域，以及线程安全与单线程两种运行模式。

> 当 `threadSafe` 为 `true` 时，所有公共成员均线程安全，且用户回调 （`createFunc`、`onGet`、`onRelease`、`onDestroy`）均在锁外执行以避免重入死锁。 当 `threadSafe` 为 `false` 时，池跳过同步开销，调用方须将所有访问限制在单一拥有者线程。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ObjectPool(Func<T> createFunc, Action<T> onGet, Action<T> onRelease, Action<T> onDestroy, int maxCapacity, bool threadSafe)` | 初始化一个新的通用泛型对象池。 |
| Property | `CountActive` | 获取当前已借出尚未归还的活跃对象数量。 |
| Property | `CountAll` | 获取当前存活对象总数（`ObjectPool<T>.CountActive` 与 `ObjectPool<T>.CountInactive` 之和）。 |
| Property | `CountInactive` | 获取当前保留在池中可供复用的空闲对象数量。 |
| Property | `IsThreadSafe` | 获取一个值，指示该对象池是否启用了内部线程安全同步。 |
| Property | `MaxCapacity` | 获取空闲对象保留上限；`0` 表示不限制。 |
| Method | `Clear()` | 清空池中全部空闲对象并对每个空闲对象执行销毁回调；单个对象销毁失败不会中断其余对象的清理。 |
| Method | `Dispose()` | 释放对象池并销毁所有空闲对象；此操作幂等。释放后再次调用 `ObjectPool<T>.Get()` 将抛出 `ObjectDisposedException`，迟到归还的对象将被直接销毁。 |
| Method | `Get()` | 从对象池租借一个实例；若空闲栈为空则调用工厂委托创建新实例。 Returns: 已准备就绪的对象实例。 |
| Method | `Get(ref T value)` | 租借一个实例并返回一个 `PooledObject<T>` 作用域，在作用域释放时自动归还该实例。 Returns: 管理此次借用生命周期的 `PooledObject<T>` 值类型作用域。 |
| Method | `GetScoped()` | 租借一个实例并返回携带该实例的 `PooledObject<T>` 作用域。 Returns: 管理此次借用生命周期的 `PooledObject<T>` 值类型作用域。 |
| Method | `GetStatistics()` | 获取当前对象池的统计信息快照。 Returns: 包含空闲数、活跃数、容量上限与累计计数的 `PoolStatistics` 实例。 |
| Method | `Prewarm(int count)` | 预先创建并重置指定数量的空闲对象放入池中；若设置了 `ObjectPool<T>.MaxCapacity`，预热数量会自动受剩余空闲容量钳制。 |
| Method | `Release(T item)` | 将对象归还到对象池；若池已满或已释放，则调用销毁回调淘汰该对象。 |

### `PooledObject<T>` {#type-gframework-core-pool-pooledobject-1}

零托管堆分配的泛型对象池借用作用域；退出 `using` 语句块时自动将实例归还至来源 `ObjectPool<T>`。

> 本类型为只读值类型并实现 `IDisposable`，可用于同步与异步 `using` 作用域； 请勿复制本结构体并对多个副本重复调用 `PooledObject<T>.Dispose()`，否则重复归还将触发 `InvalidOperationException`。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PooledObject(ObjectPool<T> pool, T value)` | 使用来源对象池与已租借实例初始化借用作用域。 |
| Property | `Value` | 获取当前作用域持有的池化对象实例。 |
| Method | `Dispose()` | 将持有的实例归还到来源对象池；对默认空结构体调用为安全空操作。 |

### `StringBuilderPool` {#type-gframework-core-pool-stringbuilderpool}

StringBuilder 对象池，提供高性能的字符串构建器复用

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `RetainedCount` | 获取当前池中近似保留的空闲实例数量（用于诊断与测试）。 |
| Method | `GetScoped(int capacity)` | 获取一个 StringBuilder，使用完后自动归还 Returns: 可自动释放的 StringBuilder 包装器 |
| Method | `Rent(int capacity)` | 从池中租用一个 StringBuilder Returns: StringBuilder 实例 |
| Method | `RentScoped(int capacity)` | 以零托管堆分配的值类型作用域租用一个 `StringBuilder`，在 `using` 块结束时自动归还至池。 Returns: 零分配的 `RentScope` 值类型作用域。 |
| Method | `Return(StringBuilder builder)` | 将 StringBuilder 归还到池中 |
| Field | `MaxRetainedCount` | 对象池允许保留的最大 `StringBuilder` 实例数量，防止突发多线程借还造成无界内存滞留。 |

### `StringBuilderPool.RentScope` {#type-gframework-core-pool-stringbuilderpool-rentscope}

零托管堆分配的 `StringBuilder` 借用作用域；在退出局部 `using` 块时自动将实例归还至池。

> 本类型为值类型，专为单作用域热路径 `using var scope = StringBuilderPool.RentScoped();` 设计； 请勿复制本结构体并多次释放。若需要跨作用域共享释放句柄或防止别名重复归还，请使用 `StringBuilderPool.GetScoped(int)`。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RentScope(StringBuilder value)` | 使用已租借的 `StringBuilder` 初始化值类型作用域。 |
| Property | `Value` | 获取当前作用域持有的 `StringBuilder` 实例。 |
| Method | `Dispose()` | 将持有的 `StringBuilder` 归还到对象池；对默认空作用域调用为安全空操作。 |

### `StringBuilderPool.ScopedStringBuilder` {#type-gframework-core-pool-stringbuilderpool-scopedstringbuilder}

拥有一次 StringBuilder 借用的引用令牌，重复或并发释放只归还一次。

> 引用别名共享同一次释放。StringBuilder 本身不支持并发使用，访问者不得与释放并发。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ScopedStringBuilder(StringBuilder value)` | Transfers one rented builder into this scope's ownership. |
| Property | `Value` | 获取仍由此令牌拥有的 StringBuilder 实例。 |
| Method | `Dispose()` | 释放 StringBuilder 并归还到池中 |

## `GFramework.Core.Property` {#ns-gframework-core-property}

### `BindableProperty<T>` {#type-gframework-core-property-bindableproperty-1}

可绑定属性类，用于实现数据绑定功能 线程安全：所有公共方法都是线程安全的

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `BindableProperty(T defaultValue, ILogger observerLogger)` | 可绑定属性类，用于实现数据绑定功能 线程安全：所有公共方法都是线程安全的 |
| Property | `Comparer` | 获取或设置属性值比较器，默认使用 `EqualityComparer<T>.Default` 进行相等性比较。 修改该静态属性会影响同一封闭类型 `T` 下所有未配置实例比较器的属性，请改用 `BindableProperty<T>.WithComparer(Func<T, T, bool>)`。 |
| Property | `Value` | 获取或设置属性值，当值发生变化时会触发注册的回调事件 |
| Method | `GetValue()` | 获取属性值的虚方法，可在子类中重写 Returns: 当前属性值 |
| Method | `Register(Action onEvent)` | 实现IEasyEvent接口的注册方法，将无参事件转换为有参事件处理 Returns: 可用于取消注册的接口 |
| Method | `Register(Action<T> onValueChanged)` | 注册属性值变化事件回调 Returns: 可用于取消注册的接口 |
| Method | `RegisterWithInitValue(Action<T> action)` | 注册属性值变化事件回调，并立即调用回调函数传递当前值。 若初始回调执行期间发生并发写入，会在正式注册后补发最新值以防止更新丢失。 Returns: 可用于取消注册的接口 |
| Method | `SetValue(T newValue)` | 设置属性值的虚方法，可在子类中重写 |
| Method | `SetValueWithoutEvent(T newValue)` | 直接设置属性值而不触发事件 |
| Method | `ToString()` | 返回属性值的字符串表示形式 Returns: 属性值的字符串表示 |
| Method | `UnRegister(Action<T> onValueChanged)` | 取消注册属性值变化事件回调 |
| Method | `WithComparer(Func<T, T, bool> comparer)` | 为当前属性实例设置自定义比较器，不影响其他 `BindableProperty<T>` 实例。 Returns: 当前可绑定属性实例 |
| Field | `_instanceComparer` | 实例级自定义比较器；未通过 `BindableProperty<T>.WithComparer(Func<T, T, bool>)` 配置时为 `null`。 |
| Field | `_lock` | 用于保护委托链和值访问的同步原语 |
| Field | `_mOnValueChanged` | 属性值变化事件回调委托，当属性值发生变化时被调用 |
| Field | `_pendingRegistrations` | 在 `BindableProperty<T>.RegisterWithInitValue(Action<T>)` 初始回调执行期间用于追踪并发写入的临时列表；稳态下保持为 `null` 以免额外分配。 |
| Field | `DefaultComparer` | 默认比较委托实例，统一基于 `EqualityComparer<T>.Default`，使直接调用公开比较器与属性写入快路径保持完全一致的相等语义。 |
| Field | `MValue` | 存储属性实际值的受保护字段 |

### `BindableProperty<T>.PendingRegistration` {#type-gframework-core-property-bindableproperty-1-pendingregistration}

追踪 `BindableProperty<T>.RegisterWithInitValue(Action<T>)` 初始回调执行期间并发写入的最新已提交值。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `HasLatest` | 指示自上次读取以来是否捕获到新的已提交写入。 |
| Field | `LatestValue` | 最近一次并发写入提交的值，仅在 `PendingRegistration.HasLatest` 为 `true` 时有效。 |

### `BindablePropertyUnRegister<T>` {#type-gframework-core-property-bindablepropertyunregister-1}

可绑定属性注销器类，用于取消注册可绑定属性的值变化监听

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `BindablePropertyUnRegister(BindableProperty<T> bindableProperty, Action<T> onValueChanged)` | 可绑定属性注销器类，用于取消注册可绑定属性的值变化监听 |
| Property | `BindableProperty` | 获取或设置可绑定属性实例 |
| Property | `OnValueChanged` | 获取或设置值变化时的回调函数 |
| Method | `Dispose()` | 执行注销操作，取消注册值变化监听并清理引用 |

## `GFramework.Core.Resource` {#ns-gframework-core-resource}

### `AutoReleaseStrategy` {#type-gframework-core-resource-autoreleasestrategy}

自动释放策略 当资源引用计数降为 0 时自动卸载资源

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ShouldRelease(string, int)` | 判断是否应该释放资源 当引用计数降为 0 时返回 true |

### `ManualReleaseStrategy` {#type-gframework-core-resource-manualreleasestrategy}

手动释放策略 引用计数降为 0 时不自动卸载资源，需要手动调用 Unload

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ShouldRelease(string, int)` | 判断是否应该释放资源（始终返回 false） |

### `ResourceCacheEntry` {#type-gframework-core-resource-resourcecacheentry}

One loaded ownership; mutable state is protected by the manager's operation lock.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ResourceCacheEntry(object, Action)` | One loaded ownership; mutable state is protected by the manager's operation lock. |
| Property | `LeaseCount` | Gets or sets the number of independent active leases. |
| Property | `Release` | Gets the original loader's matching release operation. |
| Property | `Resource` | Gets the resource returned by the original loader. |

### `ResourceHandle<T>` {#type-gframework-core-resource-resourcehandle-1}

Owns one cache reference and creates independent references through Retain.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ResourceHandle(T, string, Func<IResourceHandle<T>>, Action)` | Owns one cache reference and creates independent references through Retain. |
| Property | `IsValid` | Inherited documentation. |
| Property | `Path` | Inherited documentation. |
| Property | `Resource` | Inherited documentation. |
| Method | `Dispose()` | Inherited documentation. |
| Method | `Retain()` | Inherited documentation. |

### `ResourceManager` {#type-gframework-core-resource-resourcemanager}

Owns one cache entry per resource type/path and issues independent leases on that ownership. Loading and releasing resources is delegated to externally owned loaders.

> The operation lock protects cache identities, pending acquisitions and lease counts. Loader callbacks run outside that lock. One shared load is retained even when individual waiters cancel. Closing waits for loads and releases already in progress, but does not wait for consumer-held leases: those remain valid and release their resource when disposed. Keep loader release capabilities alive until every lease is returned, including after shutdown completes. Prefer asynchronous acquisition and disposal whenever a loader can suspend.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `LoadedResourceCount` | Inherited documentation. |
| Method | `Acquire<T>(string)` | Inherited documentation. |
| Method | `AcquireAsync<T>(string, CancellationToken)` | Inherited documentation. |
| Method | `CompleteShutdownAsync(TaskCompletionSource, Task[], List<ResourceCacheEntry>)` | Completes only after loads and their closing releases settle; load failures remain acquisition failures. |
| Method | `CreateKey<T>(string)` | Validates the path before constructing the typed ordinal cache identity. |
| Method | `CreateLease<T>(ValueTuple<Type, string>, LoadOperation, ResourceCacheEntry)` | Converts an acquisition reservation into an independently owned lease under the same lock. |
| Method | `DetachUnleasedEntries()` | Collects releasable ownership before invoking loaders, so one failure cannot skip other resources. |
| Method | `Dispose()` | Closes the manager synchronously when no load or release is pending. Use DisposeAsync otherwise, so a loader awaiting a host synchronization context is never blocked by synchronous shutdown. |
| Method | `DisposeAsync()` | Rejects new acquisitions, waits for shared loads and in-flight releases, and releases entries without leases. Repeated calls observe the same shutdown task; active leases remain valid until individually disposed. Returns: The shared shutdown operation. |
| Method | `FailLoad(ValueTuple<Type, string>, LoadOperation, Exception)` | Removes a failed flight so a later acquisition can retry, while all current waiters see the failure. |
| Method | `FinishReservation(ValueTuple<Type, string>, LoadOperation)` | Ends an acquisition even after cancellation; orphaned auto-release loads can then be released. |
| Method | `IsLoaded<T>(string)` | Inherited documentation. |
| Method | `LoadShared<T>(ValueTuple<Type, string>, LoadOperation, IResourceLoader<TMethod>)` | Loads outside the operation lock and publishes all failures through the shared completion. |
| Method | `LoadSharedAsync<T>(ValueTuple<Type, string>, LoadOperation, IResourceLoader<TMethod>)` | Shares one load independently of caller cancellation; no thread-pool scheduling is introduced. |
| Method | `PreloadAsync<T>(string, CancellationToken)` | Inherited documentation. |
| Method | `PublishLoad(ValueTuple<Type, string>, LoadOperation, ResourceCacheEntry)` | Publishes ownership before waking waiters; a manager closed during loading releases it immediately. |
| Method | `RegisterLoader<T>(IResourceLoader<TMethod>)` | Inherited documentation. |
| Method | `ReleaseAfterClose(ResourceCacheEntry)` | Delivers ordinary failures to acquisitions, or records closing failures for the shared shutdown. |
| Method | `ReleaseAll(IEnumerable<ResourceCacheEntry>)` | Attempts every release and reports failures together. |
| Method | `ReleaseLease(ValueTuple<Type, string>, LoadOperation, ResourceCacheEntry)` | Releases exactly one lease and, when eligible, detaches before calling external code. |
| Method | `ReleaseTracked(ResourceCacheEntry, bool)` | Runs external cleanup without the cache lock. Failure routing and the release drain are published under one lock, so a concurrent close cannot hide an error between the caller and the shutdown result. |
| Method | `Reserve<T>(ValueTuple<Type, string>, bool, ref IResourceLoader<TMethod>)` | Reserves one acquisition before starting a load. Reservations prevent last-lease release from evicting an entry before an awaiting caller can convert its reservation into a lease. |
| Method | `SetReleaseStrategy(IResourceReleaseStrategy)` | Inherited documentation. |
| Method | `StartShutdown(bool)` | Publishes the closing boundary atomically with the synchronous pending-load check. |
| Method | `ThrowIfClosed()` | Rejects new work after the closing boundary is published. |
| Method | `TrackRelease()` | Reserves a release under the cache lock before its detached entry becomes invisible to shutdown. |
| Method | `TryDetachIfEligible(ValueTuple<Type, string>, LoadOperation)` | Detaches only the current identity while evaluating user `IResourceReleaseStrategy` callbacks strictly outside `ResourceManager._gate` to prevent AB-BA deadlocks with external locks. |
| Method | `Unload<T>(string)` | Inherited documentation. |
| Method | `UnloadAll()` | Inherited documentation. |
| Method | `UnregisterLoader<T>()` | Inherited documentation. |

### `ResourceManager.LoadOperation` {#type-gframework-core-resource-resourcemanager-loadoperation}

Shares a load and reserves entry ownership until each pending consumer obtains or abandons its lease.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Completion` | Gets the single load completion observed by all waiters. |
| Property | `Entry` | Gets or sets the loaded ownership, if loading succeeded. |
| Property | `Pinned` | Gets or sets whether a successful explicit preload pins the entry. |
| Property | `Reservations` | Gets or sets pending callers that have not yet converted or abandoned their lease reservation. |

## `GFramework.Core.State` {#ns-gframework-core-state}

### `AsyncStateBase` {#type-gframework-core-state-asyncstatebase}

Optional asynchronous state convenience without context lookup or resource ownership.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CanTransitionTo(IState)` | Inherited documentation. |
| Method | `CanTransitionToAsync(IState, CancellationToken)` | Inherited documentation. |
| Method | `OnEnter(IState)` | Inherited documentation. |
| Method | `OnEnterAsync(IState, CancellationToken)` | Inherited documentation. |
| Method | `OnExit(IState)` | Inherited documentation. |
| Method | `OnExitAsync(IState, CancellationToken)` | Inherited documentation. |

### `StateBase` {#type-gframework-core-state-statebase}

Optional synchronous state convenience; dependencies belong in the subclass constructor.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CanTransitionTo(IState)` | Inherited documentation. |
| Method | `OnEnter(IState)` | Inherited documentation. |
| Method | `OnExit(IState)` | Inherited documentation. |

### `StateChangedEvent` {#type-gframework-core-state-statechangedevent}

表示状态变更事件的数据类

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `NewState` | 获取变更后的新状态 |
| Property | `OldState` | 获取变更前的旧状态 |

### `StateMachine` {#type-gframework-core-state-statemachine}

A standalone state machine with serialized transitions, hierarchical states, typed payloads, queued transitions, explicit failures and bounded successful history.

> Construct states with their dependencies before registration. Callbacks run outside metadata locks and retain the calling synchronization context. Hosts own thread dispatch and states' IDisposable resources. A callback may not await another operation on this machine: reentry fails instead of deadlocking. Use `StateMachine.QueueTransition<T>(bool)` to schedule follow-up transitions safely from within callbacks.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StateMachine(int maxHistorySize, ILogger observerLogger, int maxQueuedTransitionDepth)` | Create a machine retaining at most the requested number of successful previous states. |
| Property | `ActiveStateHierarchy` | Inherited documentation. |
| Property | `Current` | Inherited documentation. |
| Property | `Fault` | Inherited documentation. |
| Property | `QueuedTransitionCount` | Inherited documentation. |
| Method | `CanChangeToAsync<T>(bool, CancellationToken)` | Inherited documentation. |
| Method | `CanChangeToAsync<T>(CancellationToken)` | Inherited documentation. |
| Method | `ChangeToAsync<T1, T2>(TMethod2, bool, CancellationToken)` | Inherited documentation. |
| Method | `ChangeToAsync<T>(bool, CancellationToken)` | Inherited documentation. |
| Method | `ChangeToAsync<T>(CancellationToken)` | Inherited documentation. |
| Method | `ClearHistory()` | Inherited documentation. |
| Method | `CompleteStopAsync(TaskCompletionSource)` | Wait for the active operation, then exit active states leaf-to-root and destroy started states in reverse. |
| Method | `DestroyAsync()` | Inherited documentation. |
| Method | `DisposeAsync()` | Inherited documentation. |
| Method | `EnsureConfigurable()` | Reject registration changes once an operation has fixed the machine's topology. |
| Method | `EnsureRunning()` | Reject operations after stop starts or a callback has failed. |
| Method | `ExitAsync(IState, IState, CancellationToken)` | Select the asynchronous exit callback, including terminal exit. |
| Method | `GetPreviousState()` | Inherited documentation. |
| Method | `GetRegisteredStateTypes()` | Inherited documentation. |
| Method | `GetState<T>()` | Inherited documentation. |
| Method | `GetStateHistory()` | Inherited documentation. |
| Method | `GoBackAsync(CancellationToken)` | Inherited documentation. |
| Method | `GuardHierarchyAsync(List<IState>, int, IState, CancellationToken)` | Invoke outgoing hierarchy guards with reentry protection and expose callback failures. |
| Method | `IsInState(Type)` | Inherited documentation. |
| Method | `IsInState<T>()` | Inherited documentation. |
| Method | `IsRegistered<T>()` | Inherited documentation. |
| Method | `ProcessQueuedTransitionsAsync(CancellationToken)` | Inherited documentation. |
| Method | `QueueTransition(Type, bool)` | Inherited documentation. |
| Method | `QueueTransition<T1, T2>(TMethod2, bool)` | Inherited documentation. |
| Method | `QueueTransition<T>(bool)` | Inherited documentation. |
| Method | `Register(IState)` | Inherited documentation. |
| Method | `RejectReentry()` | Waiting for this machine from its own callback would deadlock. |
| Method | `StopAsync(CancellationToken)` | Inherited documentation. |
| Method | `TransitionAsync(IState, IReadOnlyList<IState>, bool, bool, IPayloadEntryInvoker, CancellationToken)` | Perform guard, LCA exit and entry, then commit history and notify observers. |
| Method | `Unregister<T>()` | Inherited documentation. |
| Event | `StateChanged` | Raised after a successful transition; observer failures never fault the machine. |
| Field | `DefaultMaxQueuedTransitionDepth` | Gets the default maximum number of queued transitions drained during a single transition or drain operation. |

### `StateMachine.CallbackScope` {#type-gframework-core-state-statemachine-callbackscope}

Inherited execution contexts share this lifetime marker rather than copying a permanent boolean.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `IsActive` | Whether the originating callback still owns the operation boundary. |
| Method | `Deactivate()` | Allow captured child contexts to issue later operations after the callback returns. |

### `StateMachine.IPayloadEntryInvoker` {#type-gframework-core-state-statemachine-ipayloadentryinvoker}

Encapsulates strongly typed payload delivery without runtime reflection for NativeAOT compatibility.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `PayloadTypeName` | Gets the display name of the payload type for diagnostics. |
| Method | `CanEnter(IState target)` | Determines whether the target state accepts this invoker's payload type. Returns: `true` when the target implements an applicable payload interface; otherwise, `false`. |
| Method | `EnterAsync(IState target, IState from, CancellationToken token)` | Invokes the target state's asynchronous or synchronous payload entry hook. Returns: A task representing entry completion. |

### `StateMachine.PayloadEntryInvoker<TPayload>` {#type-gframework-core-state-statemachine-payloadentryinvoker-1}

Delivers a compile-time-typed payload to a state implementing `IAsyncPayloadState<T>` or `IPayloadState<T>`.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PayloadEntryInvoker(TPayload payload)` | Delivers a compile-time-typed payload to a state implementing `IAsyncPayloadState<T>` or `IPayloadState<T>`. |
| Property | `PayloadTypeName` | Inherited documentation. |
| Method | `CanEnter(IState)` | Inherited documentation. |
| Method | `EnterAsync(IState, IState, CancellationToken)` | Inherited documentation. |

### `StateMachine.QueuedTransition` {#type-gframework-core-state-statemachine-queuedtransition}

Represents a deferred transition request waiting in the FIFO queue.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `QueuedTransition(Type targetType, bool allowSelfTransition, IPayloadEntryInvoker payloadInvoker)` | Represents a deferred transition request waiting in the FIFO queue. |
| Property | `AllowSelfTransition` | Gets a value indicating whether transitioning to the currently active state is permitted. |
| Property | `PayloadInvoker` | Gets the optional typed payload invoker for target entry. |
| Property | `TargetType` | Gets the registered concrete target state type. |

## `GFramework.Core.StateManagement` {#ns-gframework-core-statemanagement}

### `Store<T>.DelegateReducer<TAction>` {#type-gframework-core-statemanagement-store-1-delegatereducer-1}

基于委托的 reducer 适配器实现，便于快速在测试和应用代码中声明 reducer。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DelegateReducer(Func<TAction, T2, TAction>)` | 基于委托的 reducer 适配器实现，便于快速在测试和应用代码中声明 reducer。 |
| Method | `Reduce(TAction currentState, T2 action)` | 执行一次委托归约。 Returns: 归约后的下一状态。 |
| Field | `_reducer` | 真正执行归约的委托。 |

### `Store<T>.DispatchObserverRegistration` {#type-gframework-core-statemanagement-store-1-dispatchobserverregistration}

表示一条提交后分发观察者注册记录，确保重复注册同一委托时仍可按句柄精确注销。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DispatchObserverRegistration(Action<StoreDispatchRecord<T>>)` | 表示一条提交后分发观察者注册记录，确保重复注册同一委托时仍可按句柄精确注销。 |
| Property | `Observer` | 获取提交后调用的分发观察者回调。 |

### `Store<T>.IStoreReducerAdapter` {#type-gframework-core-statemanagement-store-1-istorereduceradapter}

适配不同 action 类型 reducer 的内部统一接口。 Store 通过该接口在运行时按 action 具体类型执行 reducer，而不暴露内部装配细节。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Reduce(T currentState, object action)` | 使用当前 action 对状态进行一次归约。 Returns: 归约后的下一状态。 |

### `Store<T>.ListenerSubscription` {#type-gframework-core-statemanagement-store-1-listenersubscription}

表示一个 Store 状态监听订阅。 该对象用于支持初始化回放与正式订阅之间的原子衔接，避免 SubscribeWithInitValue 漏掉状态变化。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ListenerSubscription(Action<T>)` | 表示一个 Store 状态监听订阅。 该对象用于支持初始化回放与正式订阅之间的原子衔接，避免 SubscribeWithInitValue 漏掉状态变化。 |
| Property | `HasPendingState` | 获取或设置是否存在待补发的最新状态。 |
| Property | `IsActive` | 获取或设置订阅是否已激活。 非激活状态表示正在执行初始化回放，此时新的状态变化会被暂存为待补发值。 |
| Property | `IsSubscribed` | 获取或设置订阅是否仍然有效。 |
| Property | `Listener` | 获取订阅回调。 |
| Property | `PendingState` | 获取或设置初始化阶段积累的最新状态。 |

### `Store<T>.MiddlewareRegistration` {#type-gframework-core-statemanagement-store-1-middlewareregistration}

表示一条中间件注册记录。 通过显式注册对象而不是直接存储中间件实例，可在重复注册同一实例时保持精确注销。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MiddlewareRegistration(IStoreMiddleware<T>)` | 表示一条中间件注册记录。 通过显式注册对象而不是直接存储中间件实例，可在重复注册同一实例时保持精确注销。 |
| Property | `Middleware` | 获取注册的中间件实例。 |

### `Store<T>.PendingNotification` {#type-gframework-core-statemanagement-store-1-pendingnotification}

表示一条待在锁外按提交顺序派发的通知项（状态变化监听器或提交后分发观察者）。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `DispatchObservers` | 获取分发观察者快照；状态变化通知项为 `null`。 |
| Property | `DispatchRecord` | 获取分发通知对应的已提交分发记录。 |
| Property | `State` | 获取状态变化通知对应的已提交状态快照。 |
| Property | `StateListeners` | 获取状态变化监听器快照；分发通知项为 `null`。 |

### `Store<T>.ReducerAdapter<TAction>` {#type-gframework-core-statemanagement-store-1-reduceradapter-1}

基于强类型 reducer 的适配器实现。 该适配器仅负责安全地完成 object 到 action 类型的转换，然后委托给真实 reducer。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ReducerAdapter(IReducer<TAction, T2>)` | 基于强类型 reducer 的适配器实现。 该适配器仅负责安全地完成 object 到 action 类型的转换，然后委托给真实 reducer。 |
| Method | `Reduce(TAction currentState, object action)` | 将运行时 action 转换为强类型 action 后执行归约。 Returns: 归约后的下一状态。 |
| Field | `_reducer` | 包装后的强类型 reducer 实例。 |

### `Store<T>.ReducerMatch` {#type-gframework-core-statemanagement-store-1-reducermatch}

表示一次多态 reducer 匹配结果。 该结构在创建快照时缓存排序所需元数据，避免排序阶段重复计算类型关系。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ReducerMatch(IStoreReducerAdapter, long, int, int)` | 表示一次多态 reducer 匹配结果。 该结构在创建快照时缓存排序所需元数据，避免排序阶段重复计算类型关系。 |
| Property | `Adapter` | 获取匹配到的 reducer 适配器。 |
| Property | `InheritanceDistance` | 获取继承距离。 该值越小表示注册类型越接近当前 action 类型。 |
| Property | `MatchCategory` | 获取匹配分类：0 为精确类型，1 为基类，2 为接口。 |
| Property | `Sequence` | 获取 reducer 的全局注册序号。 |

### `Store<T>.ReducerRegistration` {#type-gframework-core-statemanagement-store-1-reducerregistration}

表示一条 reducer 注册记录。 该包装对象为运行时注销提供稳定身份，并携带全局序号以支撑多态匹配时的稳定排序。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ReducerRegistration(IStoreReducerAdapter, long)` | 表示一条 reducer 注册记录。 该包装对象为运行时注销提供稳定身份，并携带全局序号以支撑多态匹配时的稳定排序。 |
| Property | `Adapter` | 获取真正执行归约的内部适配器。 |
| Property | `Sequence` | 获取该 reducer 的全局注册序号。 |

### `Store<TState>` {#type-gframework-core-statemanagement-store-1}

集中式状态容器的默认实现，用于统一管理复杂状态树的读取、归约和订阅通知。 该类型定位于现有 BindableProperty 之上的可选能力，适合跨模块共享、需要统一变更入口、 支持调试历史或需要中间件/诊断能力的状态场景，而不是替代所有简单字段级响应式属性。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Store(TState initialState, IEqualityComparer<TState> comparer, int historyCapacity, StoreActionMatchingMode actionMatchingMode, ILogger observerLogger)` | 初始化一个新的 Store。 |
| Property | `ActionMatchingMode` | 获取当前 Store 使用的 action 匹配策略。 |
| Property | `CanRedo` | 获取当前是否可以重做到更晚的历史状态。 |
| Property | `CanUndo` | 获取当前是否可以撤销到更早的历史状态。 |
| Property | `HistoryCapacity` | 获取历史缓冲区容量。 |
| Property | `HistoryCount` | 获取当前可见历史记录数量。 |
| Property | `HistoryIndex` | 获取当前状态在历史缓冲区中的索引。 |
| Property | `IsBatching` | 获取当前是否处于批处理阶段。 |
| Property | `LastActionType` | 获取最近一次分发的 action 类型。 |
| Property | `LastDispatchRecord` | 获取最近一次分发记录。 |
| Property | `LastStateChangedAt` | 获取最近一次真正改变状态的时间戳。 |
| Property | `State` | 获取当前状态快照。 |
| Property | `SubscriberCount` | 获取当前订阅者数量。 |
| Method | `ApplyCommittedStateChange(TState nextState, DateTimeOffset changedAt, object action)` | 将新的已提交状态应用到 Store。 该方法负责统一更新当前状态、最后变更时间和历史缓冲区，避免 dispatch 与 time-travel 路径产生分叉语义。 |
| Method | `ApplyReducers(StoreDispatchContext<TState> context, IReadOnlyList<IStoreReducerAdapter> reducers, IEqualityComparer<TState> stateComparer)` | 对当前 action 应用所有匹配的 reducer。 reducer 会按照预先计算好的稳定顺序执行，从而在多态匹配模式下仍保持确定性的状态演进。 |
| Method | `CaptureListenersOrDeferNotification(TState nextState, ref TState notificationState)` | 根据当前批处理状态决定是立即提取监听器快照，还是把通知折叠到批处理尾部。 Returns: 需要立即通知的监听器快照；若处于批处理阶段则返回空数组。 |
| Method | `ClearHistory()` | 清空当前撤销/重做历史，并以当前状态作为新的历史锚点。 |
| Method | `CollectReducerMatches(Type actionType)` | 收集当前 action 类型可命中的 reducer 注册，并附带稳定排序所需的匹配元数据。 Returns: 匹配结果列表；若没有任何匹配则返回 `null`。 |
| Method | `CommitDispatchAndEnqueueNotifications(StoreDispatchContext<TState> context)` | 在 dispatch 管线执行完成后提交诊断信息和状态变更，并将提交后分发观察者与状态监听器按提交顺序入队。 所有通知均在退出 dispatch 作用域并释放锁后由 `Store<T>.DrainPendingNotifications()` 派发。 Returns: 若当前未处于批处理中（应立即在释放 `Store<T>._dispatchGate` 后排空通知）则返回 `true`。 |
| Method | `CompareReducerMatch(ReducerMatch left, ReducerMatch right)` | 比较两个 reducer 匹配结果的优先级，保证多态匹配下的执行顺序稳定可预测。 Returns: 排序比较结果。 |
| Method | `CreateAssignableReducerSnapshot(Type actionType)` | 为多态匹配模式创建 reducer 快照。 该路径会收集所有可赋值的注册桶，并按“精确类型 -&gt; 基类距离 -&gt; 接口 -&gt; 注册顺序”的稳定规则排序。 Returns: 多态模式下的 reducer 快照；若未注册则返回空数组。 |
| Method | `CreateBuilder()` | 创建一个用于当前状态类型的 Store 构建器。 Returns: 新的 Store 构建器实例。 |
| Method | `CreateExactReducerSnapshot(Type actionType)` | 为精确类型匹配模式创建 reducer 快照。 Returns: 精确匹配到的 reducer 快照；若未注册则返回空数组。 |
| Method | `CreateMiddlewareSnapshotCore()` | 为当前中间件链创建快照。 调用该方法时必须已经持有状态锁，从而避免额外的锁重入和快照时序歧义。 Returns: 当前中间件链的快照；若未注册则返回空数组。 |
| Method | `CreateReducerSnapshotCore(Type actionType)` | 为当前 action 类型创建 reducer 快照。 在精确匹配模式下只读取一个注册桶；在多态模式下会按稳定排序规则合并可赋值的基类和接口注册。 Returns: 对应 action 类型的 reducer 快照；若未注册则返回空数组。 |
| Method | `Dispatch<TAction>(TAction action)` | 分发一个 action 并按顺序执行匹配的 reducer。 |
| Method | `EnsureHistoryEnabled()` | 确保当前 Store 已启用历史缓冲区。 |
| Method | `EnsureNotDispatching()` | 确保当前 Store 没有发生重入分发或在 dispatch 中执行历史控制。 |
| Method | `EnterDispatchScope<TAction>(TAction action, ref IStoreMiddleware<TState>[] middlewaresSnapshot, ref IStoreReducerAdapter[] reducersSnapshot, ref IEqualityComparer<TState> stateComparerSnapshot)` | 进入一次新的 dispatch 作用域，并在状态锁内抓取本次执行所需的上下文快照。 该方法只做最短路径的共享状态访问，把 middleware/reducer 的实际执行留到锁外完成。 Returns: 已初始化的 dispatch 上下文。 |
| Method | `ExecuteDispatchPipeline(StoreDispatchContext<TState> context, IStoreMiddleware<TState>[] middlewares, IReadOnlyList<IStoreReducerAdapter> reducers, IEqualityComparer<TState> stateComparer)` | 执行一次完整分发管线。 |
| Method | `ExitDispatchScope()` | 退出当前 dispatch 作用域，允许后续 dispatch 或历史控制继续进入。 |
| Method | `GetHistoryEntriesSnapshot()` | 获取当前历史快照列表的只读快照。 该方法以方法语义显式表达会分配并返回集合副本，避免把快照克隆隐藏在属性访问中。 Returns: 当前历史快照列表；若未启用历史记录或当前没有历史，则返回空数组。 |
| Method | `GetInheritanceDistance(Type actionType, Type registeredActionType)` | 计算当前 action 类型到目标基类的继承距离。 距离越小表示基类越接近当前 action 类型，在多态匹配排序中优先级越高。 Returns: 从当前 action 到目标基类的继承层级数。 |
| Method | `GetOrCreateBindableProperty<TSelected>(string key, Func<TState, TSelected> selector, IEqualityComparer<TSelected> comparer)` | 获取或创建一个带缓存的只读 BindableProperty 风格视图。 Returns: 稳定复用的只读绑定视图。 |
| Method | `GetOrCreateSelection<TSelected>(string key, Func<TState, TSelected> selector, IEqualityComparer<TSelected> comparer)` | 获取或创建一个带缓存的局部状态选择视图。 对于会被频繁读取的 Model 只读属性，推荐使用该方法复用同一个选择实例。 Returns: 稳定复用的选择视图实例。 |
| Method | `MoveToHistoryIndex(int historyIndexOrOffset, bool isRelative, string argumentName, string emptyHistoryMessage)` | 将当前状态移动到指定历史索引。 该方法统一承载 Undo、Redo 和显式时间旅行路径，确保通知与批处理语义保持一致。 |
| Method | `NotifyDispatchObservers(Action<StoreDispatchRecord<TState>>[] observersSnapshot, StoreDispatchRecord<TState> dispatchRecord)` | Notifies post-commit dispatch observers outside locks after the state and history commit has completed. |
| Method | `NotifyListeners(Action<TState>[] listenersSnapshot, TState state)` | Notifies direct subscribers outside locks without reversing committed state/history. |
| Method | `RecordHistoryEntry(TState state, DateTimeOffset recordedAt, object action)` | 记录一条新的历史快照。 当当前游标不在时间线末尾时，会先裁掉 redo 分支，再追加新的状态快照。 |
| Method | `Redo()` | 将当前状态前进到下一个历史点。 |
| Method | `RegisterMiddleware(IStoreMiddleware<TState> middleware)` | 注册一个 Store 中间件，并返回可用于注销该中间件的句柄。 中间件按注册顺序包裹 reducer 执行；注销只会移除当前这次注册。 若在 dispatch 进行中调用注销，当前这次 dispatch 仍会使用开始时抓取的中间件快照， 注销仅影响之后的新 dispatch。 Returns: 用于注销当前中间件注册的句柄。 |
| Method | `RegisterPostCommitDispatchObserver(Action<StoreDispatchRecord<TState>> observer)` | 注册一个在状态提交并释放 Store 锁之后执行的分发观察者。 观察者只在 dispatch 管线成功提交后按提交顺序触发，不会在 reducer 或中间件执行中途运行。 Returns: 用于注销当前分发观察者的句柄。 |
| Method | `RegisterReducer<TAction>(Func<TState, TAction, TState> reducer)` | 使用委托快速注册一个 reducer。 该重载保留现有链式配置体验；若需要在运行时注销，请改用 `Store<T>.RegisterReducerHandle<T>(Func<T, TMethod, T>)`。 Returns: 当前 Store 实例，便于链式配置。 |
| Method | `RegisterReducer<TAction>(IReducer<TState, TAction> reducer)` | 注册一个强类型 reducer。 同一 action 类型可注册多个 reducer，它们会按照注册顺序依次归约状态。 该重载保留现有链式配置体验；若需要在运行时注销，请改用 `Store<T>.RegisterReducerHandle<T>(IReducer<T, TMethod>)`。 Returns: 当前 Store 实例，便于链式配置。 |
| Method | `RegisterReducerHandle<TAction>(Func<TState, TAction, TState> reducer)` | 使用委托快速注册一个 reducer，并返回可用于注销该 reducer 的句柄。 适合测试代码或按场景临时挂载的状态逻辑。 Returns: 用于注销当前 reducer 注册的句柄。 |
| Method | `RegisterReducerHandle<TAction>(IReducer<TState, TAction> reducer)` | 注册一个强类型 reducer，并返回可用于注销该 reducer 的句柄。 该句柄只会移除当前这次注册，不会影响同一 action 类型下的其他 reducer。 若在 dispatch 进行中调用注销，当前这次 dispatch 仍会使用开始时抓取的 reducer 快照， 注销仅影响之后的新 dispatch。 Returns: 用于注销当前 reducer 注册的句柄。 |
| Method | `ResetHistoryToCurrentState(DateTimeOffset recordedAt)` | 将当前状态重置为新的历史锚点。 该操作用于 Store 初始化和显式清空历史后重新建立时间线起点。 |
| Method | `RunInBatch(Action batchAction)` | 将多个状态操作合并到一个批处理中执行。 批处理会独占分发门闩 `Store<T>._dispatchGate`，避免并发线程的分发被劫持到当前批次； 批处理内的状态变化会立即提交，通知会在最外层批处理结束后折叠为一次最终回放（若净状态未变化则跳过通知）。 |
| Method | `SnapshotListenersForNotification(TState nextState)` | 从当前订阅集合中提取需要立即通知的监听器快照，并为尚未激活的初始化订阅保存待补发状态。 Returns: 需要在锁外立即调用的监听器快照。 |
| Method | `Subscribe(Action<TState> listener)` | 订阅状态变化通知。 Returns: 用于取消订阅的句柄。 |
| Method | `SubscribeWithInitValue(Action<TState> listener)` | 订阅状态变化通知，并立即回放当前状态。 若初始回放期间发生并发状态提交，会保持挂起并按序排空后再原子切换为正式订阅，防止旧补发状态晚于新实时通知到达。 Returns: 用于取消订阅的句柄。 |
| Method | `TimeTravelTo(int historyIndex)` | 跳转到指定索引的历史点。 |
| Method | `TryCreateReducerMatch(Type actionType, Type registeredActionType, ref int matchCategory, ref int inheritanceDistance)` | 判断指定 reducer 注册类型是否能匹配当前 action 类型，并给出用于稳定排序的分类信息。 Returns: 若可以匹配则返回 `true`。 |
| Method | `Undo()` | 将当前状态回退到上一个历史点。 |
| Method | `UnRegisterDispatchObserver(DispatchObserverRegistration registration)` | 注销一个提交后分发观察者注册条目。 |
| Method | `UnRegisterMiddleware(MiddlewareRegistration registration)` | 注销一个中间件注册条目。 仅精确移除与当前句柄关联的条目，避免误删同一实例的其他重复注册。 |
| Method | `UnRegisterReducer(Type actionType, ReducerRegistration registration)` | 注销一个 reducer 注册条目。 若该 action 类型下已无其他 reducer，则同时清理空注册桶，保持注册表紧凑。 |
| Method | `UnSubscribe(Action<TState> listener)` | 取消订阅指定监听器。 |
| Method | `UnSubscribe(ListenerSubscription subscription)` | 解绑一个精确的订阅对象。 |
| Method | `UseMiddleware(IStoreMiddleware<TState> middleware)` | 添加一个 Store 中间件。 中间件按添加顺序包裹 reducer 执行，可用于日志、审计或调试。 该重载保留现有链式配置体验；若需要在运行时注销，请改用 `Store<T>.RegisterMiddleware(IStoreMiddleware<T>)`. Returns: 当前 Store 实例，便于链式配置。 |
| Field | `_actionMatchingMode` | 当前 Store 使用的 action 匹配策略。 |
| Field | `_batchDepth` | 当前批处理嵌套深度。 大于 0 时会推迟状态通知，直到最外层批处理结束。 |
| Field | `_batchInitialState` | 当前最外层批处理进入前的初始状态快照，用于在批处理结束时判断净状态是否发生变化。 |
| Field | `_dispatchGate` | Dispatch 串行化门闩。 该锁保证任意时刻只有一个 action 管线或历史跳转在提交状态，从而保持状态演进顺序确定， 同时避免让耗时 middleware / reducer 长时间占用状态锁。 |
| Field | `_dispatchObservers` | 已注册的提交后分发观察者列表，用于在状态提交并释放分发锁之后发布桥接事件。 |
| Field | `_hasPendingBatchNotification` | 当前批处理中是否有待发送的最终状态通知。 |
| Field | `_history` | 历史快照缓冲区。 当容量为 0 时该集合始终为空；启用后会保留当前时间线上的最近若干个状态快照。 |
| Field | `_historyCapacity` | 历史缓冲区容量。 该容量包含当前状态锚点，因此容量越小，可撤销的步数也越少。 |
| Field | `_historyIndex` | 当前历史游标位置。 当未启用历史记录时，该值保持为 -1。 |
| Field | `_isDispatching` | 标记当前 Store 是否正在执行分发。 该标记用于阻止同一 Store 的重入分发或在 dispatch 中执行历史跳转，避免产生难以推导的执行顺序。 |
| Field | `_lastActionType` | 最近一次分发的 action 类型。 |
| Field | `_lastDispatchRecord` | 最近一次分发记录。 |
| Field | `_lastStateChangedAt` | 最近一次真正改变状态的时间戳。 |
| Field | `_listeners` | 当前状态变化订阅者列表。 使用显式订阅对象而不是委托链，便于处理原子初始化订阅、挂起补发和精确解绑。 |
| Field | `_lock` | Store 内部所有可变状态的同步锁。 该锁仅保护状态快照、订阅集合、缓存选择视图、历史记录和注册表本身的短临界区访问。 |
| Field | `_middlewares` | 已注册的中间件链，按添加顺序执行。 每个条目都持有稳定身份，便于通过注销句柄精确移除而不影响其他同类中间件。 Dispatch 开始时会抓取快照，因此运行中的分发不会受到后续注册变化影响。 |
| Field | `_nextReducerSequence` | reducer 注册序号。 该序号用于在多态匹配时为不同注册桶提供跨类型的稳定排序键。 |
| Field | `_pendingBatchState` | 当前批处理中最后一个应通知给订阅者的状态快照。 |
| Field | `_reducers` | 按 action 注册类型组织的 reducer 注册表。 默认使用精确类型匹配；启用多态匹配时，会在分发时按确定性的优先级扫描可赋值类型。 |
| Field | `_selectionCache` | 已缓存的局部状态选择视图。 该缓存用于避免高频访问的 Model 属性在每次 getter 调用时都创建新的选择对象。 |
| Field | `_state` | 当前 Store 持有的状态快照。 |
| Field | `_stateComparer` | 用于判断状态是否发生有效变化的比较器。 |

### `StoreBuilder<TState>` {#type-gframework-core-statemanagement-storebuilder-1}

Store 构建器的默认实现。 该类型用于在 Store 创建之前集中配置比较器、reducer 和中间件，适合模块安装和测试工厂场景。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AddReducer<TAction>(Func<TState, TAction, TState> reducer)` | 使用委托快速添加一个 reducer。 Returns: 当前构建器实例。 |
| Method | `AddReducer<TAction>(IReducer<TState, TAction> reducer)` | 添加一个强类型 reducer。 Returns: 当前构建器实例。 |
| Method | `Build(TState initialState)` | 基于给定初始状态创建一个新的 Store。 Returns: 已应用当前构建器配置的 Store 实例。 |
| Method | `UseMiddleware(IStoreMiddleware<TState> middleware)` | 添加一个 Store 中间件。 Returns: 当前构建器实例。 |
| Method | `WithActionMatching(StoreActionMatchingMode actionMatchingMode)` | 配置 action 匹配策略。 Returns: 当前构建器实例。 |
| Method | `WithComparer(IEqualityComparer<TState> comparer)` | 配置状态比较器。 Returns: 当前构建器实例。 |
| Method | `WithHistoryCapacity(int historyCapacity)` | 配置历史缓冲区容量。 Returns: 当前构建器实例。 |
| Field | `_actionMatchingMode` | action 匹配策略。 默认使用精确类型匹配，只有在明确需要复用基类/接口 action 层次时才切换为多态匹配。 |
| Field | `_comparer` | 状态比较器。 |
| Field | `_configurators` | 延迟应用到 Store 的配置操作列表。 采用延迟配置而不是直接缓存 reducer 适配器，可复用 Store 自身的注册和验证逻辑。 |
| Field | `_historyCapacity` | 历史缓冲区容量。 默认值为 0，表示不记录撤销/重做历史，以维持最轻量的运行时开销。 |

### `StoreDispatchedEvent<TState>` {#type-gframework-core-statemanagement-storedispatchedevent-1}

表示一条由 Store 分发桥接到 EventBus 的事件。 该事件用于让旧模块在不直接依赖 Store API 的情况下观察 action 分发结果。

> 初始化一个新的 Store 分发桥接事件。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StoreDispatchedEvent(StoreDispatchRecord<TState> dispatchRecord)` | 表示一条由 Store 分发桥接到 EventBus 的事件。 该事件用于让旧模块在不直接依赖 Store API 的情况下观察 action 分发结果。 |
| Property | `DispatchRecord` | 获取本次桥接对应的 Store 分发记录。 |

### `StoreSelection<T1, T2>.SelectionListenerSubscription` {#type-gframework-core-statemanagement-storeselection-2-selectionlistenersubscription}

表示一个选择结果监听订阅。 该对象用于保证 RegisterWithInitValue 在初始化回放与后续状态变化之间不会漏掉最近一次更新。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SelectionListenerSubscription(Action<T2>)` | 表示一个选择结果监听订阅。 该对象用于保证 RegisterWithInitValue 在初始化回放与后续状态变化之间不会漏掉最近一次更新。 |
| Property | `HasPendingValue` | 获取或设置是否存在待补发的局部状态值。 |
| Property | `IsActive` | 获取或设置订阅是否已激活。 |
| Property | `IsSubscribed` | 获取或设置订阅是否仍然有效。 |
| Property | `Listener` | 获取订阅回调。 |
| Property | `PendingValue` | 获取或设置初始化阶段积累的最新局部状态值。 |

### `StoreSelection<TState, TSelected>` {#type-gframework-core-statemanagement-storeselection-2}

Store 选择结果的只读绑定视图。 该类型将整棵状态树上的订阅转换为局部状态片段的订阅， 使现有依赖 IReadonlyBindableProperty 的 UI 代码能够平滑复用到 Store 场景中。

> 初始化一个新的 Store 选择视图。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StoreSelection(IReadonlyStore<TState> store, Func<TState, TSelected> selector, IEqualityComparer<TSelected> comparer, ILogger observerLogger)` | Store 选择结果的只读绑定视图。 该类型将整棵状态树上的订阅转换为局部状态片段的订阅， 使现有依赖 IReadonlyBindableProperty 的 UI 代码能够平滑复用到 Store 场景中。 |
| Property | `Value` | 获取当前选择结果。 |
| Method | `AttachToStore()` | 将当前选择视图连接到底层 Store。 |
| Method | `EnsureAttached()` | 确保当前选择视图已连接到底层 Store。 |
| Method | `OnStoreChanged(TState state)` | 响应底层 Store 的状态变化，并在选中片段真正变化时通知监听器。 |
| Method | `Register(Action onEvent)` | 将无参事件监听适配为带选择结果参数的监听。 Returns: 用于取消订阅的句柄。 |
| Method | `Register(Action<TSelected> onValueChanged)` | 注册选择结果变化监听器。 Returns: 用于取消订阅的句柄。 |
| Method | `RegisterWithInitValue(Action<TSelected> action)` | 注册选择结果变化监听器，并立即回放当前值。 在同步锁内原子读取当前值并登记挂起订阅，随后按序排空并发更新再切换为正式订阅，防止漏报或乱序回放。 Returns: 用于取消订阅的句柄。 |
| Method | `UnRegister(Action<TSelected> onValueChanged)` | 取消注册选择结果变化监听器。 |
| Method | `UnRegister(SelectionListenerSubscription subscriptionToRemove)` | 取消注册一个精确的选择结果监听器。 |
| Field | `_comparer` | 用于判断选择结果是否真正变化的比较器。 |
| Field | `_currentValue` | 当前已缓存的选择结果。 该缓存仅在存在监听器时用于变化比较和事件通知，直接读取 Value 时始终以 Store 当前状态为准。 |
| Field | `_listeners` | 当前监听器列表。 |
| Field | `_selector` | 负责从完整状态中投影出局部状态的选择器。 |
| Field | `_store` | 源 Store。 |
| Field | `_storeSubscription` | 连接到底层 Store 的订阅句柄。 仅当当前存在至少一个监听器时才会建立该订阅，以减少长期闲置对象造成的引用链。 |

### `StoreStateChangedEvent<TState>` {#type-gframework-core-statemanagement-storestatechangedevent-1}

表示一条由 Store 状态变更桥接到 EventBus 的事件。 该事件会复用 Store 对订阅通知的折叠语义，因此在批处理中只会发布最终状态。

> 初始化一个新的 Store 状态变更桥接事件。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StoreStateChangedEvent(TState state, DateTimeOffset changedAt)` | 表示一条由 Store 状态变更桥接到 EventBus 的事件。 该事件会复用 Store 对订阅通知的折叠语义，因此在批处理中只会发布最终状态。 |
| Property | `ChangedAt` | 获取该状态对外广播的时间。 |
| Property | `State` | 获取最新状态快照。 |

## `GFramework.Core.Time` {#ns-gframework-core-time}

### `SystemTimeProvider` {#type-gframework-core-time-systemtimeprovider}

系统时间提供者，返回真实的系统时间

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `UtcNow` | 获取当前 UTC 时间 |

### `TimeProviderTimeSource` {#type-gframework-core-time-timeprovidertimesource}

基于 `TimeProvider` 单调时间戳的 `ITimeSource` 实现，无需外部引擎依赖。

> 首次调用 `TimeProviderTimeSource.Update()` 仅建立时间戳基准并将 `TimeProviderTimeSource.DeltaTime` 置为 `0`； 后续调用按单调经过时间推进，若底层时钟发生回拨则将增量钳制为 `0`。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TimeProviderTimeSource(TimeProvider timeProvider)` | 基于 `TimeProvider` 单调时间戳的 `ITimeSource` 实现，无需外部引擎依赖。 |
| Property | `CurrentTime` | Inherited documentation. |
| Property | `DeltaTime` | Inherited documentation. |
| Method | `Update()` | Inherited documentation. |

## `GFramework.Core.Utility.Numeric` {#ns-gframework-core-utility-numeric}

### `NumericDisplay` {#type-gframework-core-utility-numeric-numericdisplay}

数值显示静态入口。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Format(object, NumericFormatOptions)` | 将运行时数值对象格式化为展示字符串。 |
| Method | `Format<T>(TMethod, NumericFormatOptions)` | 将数值格式化为展示字符串。 |
| Method | `FormatCompact(object, int, IFormatProvider)` | 使用默认紧凑风格格式化运行时数值对象。 |
| Method | `FormatCompact<T>(TMethod, int, IFormatProvider)` | 使用默认紧凑风格格式化数值。 |

### `NumericDisplayFormatter` {#type-gframework-core-utility-numeric-numericdisplayformatter}

默认数值显示格式化器。

> 初始化数值显示格式化器。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NumericDisplayFormatter()` | 初始化默认数值显示格式化器。 |
| Constructor | `NumericDisplayFormatter(INumericFormatRule defaultRule)` | 默认数值显示格式化器。 |
| Method | `Format(object value, NumericFormatOptions options)` | 将运行时数值对象格式化为展示字符串。 Returns: 格式化后的字符串。 |
| Method | `Format<T>(TMethod, NumericFormatOptions)` | Inherited documentation. |
| Field | `DefaultOptions` | 不可变的默认数值格式化选项实例，避免调用方传入 `null` 时在热路径重复分配。 |

### `NumericSuffixFormatRule` {#type-gframework-core-utility-numeric-numericsuffixformatrule}

基于后缀阈值表的数值缩写规则。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NumericSuffixFormatRule(string name, IEnumerable<NumericSuffixThreshold> thresholds)` | 初始化后缀缩写规则。 |
| Property | `InternationalCompact` | 默认国际缩写规则，使用标准的K、M、B、T后缀表示千、百万、十亿、万亿。 |
| Property | `Name` | 获取此格式化规则的名称。 |
| Method | `TryFormat<T>(T value, NumericFormatOptions options, ref string result)` | 尝试将指定的数值按照当前规则进行格式化。 Returns: 如果格式化成功则返回true；如果输入无效或格式化失败则返回false |

## `System.Text.RegularExpressions.Generated` {#ns-system-text-regularexpressions-generated}

### `FormatVariableRegex__3` {#type-system-text-regularexpressions-generated-formatvariableregex-3}

Custom `Regex`-derived type for the FormatVariableRegex_ method.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FormatVariableRegex__3()` | Initializes the instance. |
| Field | `Instance` | Cached, thread-safe singleton instance. |

### `FormatVariableRegex__3.RunnerFactory` {#type-system-text-regularexpressions-generated-formatvariableregex-3-runnerfactory}

Provides a factory for creating `RegexRunner` instances to be used by methods on `Regex`.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CreateInstance()` | Creates an instance of a `RegexRunner` used by methods on `Regex`. |

### `FormatVariableRegex__3.RunnerFactory.Runner` {#type-system-text-regularexpressions-generated-formatvariableregex-3-runnerfactory-runner}

Provides the runner that contains the custom logic implementing the specified regular expression.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Scan(ReadOnlySpan<char> inputSpan)` | Scan the `inputSpan` starting from base.runtextstart for the next match. |
| Method | `TryFindNextPossibleStartingPosition(ReadOnlySpan<char> inputSpan)` | Search `inputSpan` starting from base.runtextpos for the next location a match could possibly start. Returns: true if a possible match was found; false if no more matches are possible. |
| Method | `TryMatchAtCurrentPosition(ReadOnlySpan<char> inputSpan)` | Determine whether `inputSpan` at base.runtextpos is a match for the regular expression. Returns: true if the regular expression matches at the current position; otherwise, false. |

### `LinuxUserHomeRegex_1` {#type-system-text-regularexpressions-generated-linuxuserhomeregex-1}

Custom `Regex`-derived type for the LinuxUserHomeRegex method.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LinuxUserHomeRegex_1()` | Initializes the instance. |
| Field | `Instance` | Cached, thread-safe singleton instance. |

### `LinuxUserHomeRegex_1.RunnerFactory` {#type-system-text-regularexpressions-generated-linuxuserhomeregex-1-runnerfactory}

Provides a factory for creating `RegexRunner` instances to be used by methods on `Regex`.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CreateInstance()` | Creates an instance of a `RegexRunner` used by methods on `Regex`. |

### `LinuxUserHomeRegex_1.RunnerFactory.Runner` {#type-system-text-regularexpressions-generated-linuxuserhomeregex-1-runnerfactory-runner}

Provides the runner that contains the custom logic implementing the specified regular expression.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Scan(ReadOnlySpan<char> inputSpan)` | Scan the `inputSpan` starting from base.runtextstart for the next match. |
| Method | `TryFindNextPossibleStartingPosition(ReadOnlySpan<char> inputSpan)` | Search `inputSpan` starting from base.runtextpos for the next location a match could possibly start. Returns: true if a possible match was found; false if no more matches are possible. |
| Method | `TryMatchAtCurrentPosition(ReadOnlySpan<char> inputSpan)` | Determine whether `inputSpan` at base.runtextpos is a match for the regular expression. Returns: true if the regular expression matches at the current position; otherwise, false. |

### `MacOsUserHomeRegex_2` {#type-system-text-regularexpressions-generated-macosuserhomeregex-2}

Custom `Regex`-derived type for the MacOsUserHomeRegex method.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MacOsUserHomeRegex_2()` | Initializes the instance. |
| Field | `Instance` | Cached, thread-safe singleton instance. |

### `MacOsUserHomeRegex_2.RunnerFactory` {#type-system-text-regularexpressions-generated-macosuserhomeregex-2-runnerfactory}

Provides a factory for creating `RegexRunner` instances to be used by methods on `Regex`.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CreateInstance()` | Creates an instance of a `RegexRunner` used by methods on `Regex`. |

### `MacOsUserHomeRegex_2.RunnerFactory.Runner` {#type-system-text-regularexpressions-generated-macosuserhomeregex-2-runnerfactory-runner}

Provides the runner that contains the custom logic implementing the specified regular expression.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Scan(ReadOnlySpan<char> inputSpan)` | Scan the `inputSpan` starting from base.runtextstart for the next match. |
| Method | `TryFindNextPossibleStartingPosition(ReadOnlySpan<char> inputSpan)` | Search `inputSpan` starting from base.runtextpos for the next location a match could possibly start. Returns: true if a possible match was found; false if no more matches are possible. |
| Method | `TryMatchAtCurrentPosition(ReadOnlySpan<char> inputSpan)` | Determine whether `inputSpan` at base.runtextpos is a match for the regular expression. Returns: true if the regular expression matches at the current position; otherwise, false. |

### `Utilities` {#type-system-text-regularexpressions-generated-utilities}

Helper methods used by generated `Regex`-derived implementations.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `StackPop(int[], ref int, ref int, ref int)` | Pops 2 values from the backtracking stack. |
| Method | `StackPush(ref int[], ref int, int)` | Pushes 1 value onto the backtracking stack. |
| Method | `StackPush(ref int[], ref int, int, int)` | Pushes 2 values onto the backtracking stack. |
| Method | `StackPush(ref int[], ref int, int, int, int)` | Pushes 3 values onto the backtracking stack. |
| Field | `s_asciiLettersAndKelvinSign` | Supports searching for characters in or not in "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzK". |
| Field | `s_asciiWordChars` | Supports searching for characters in or not in "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ_abcdefghijklmnopqrstuvwxyz". |
| Field | `s_indexOfString_1815458DE8C1CFC0512868DD804816448C9018233273131EF73B7344D8442A32` | Supports searching for the string "/home/". |
| Field | `s_indexOfString_5272FDD4540F192407E32D1E40BCC551268F4D73FD8C8AA243FBE23C351677FC` | Supports searching for the string "/Users/". |

### `WindowsUserHomeRegex_0` {#type-system-text-regularexpressions-generated-windowsuserhomeregex-0}

Custom `Regex`-derived type for the WindowsUserHomeRegex method.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WindowsUserHomeRegex_0()` | Initializes the instance. |
| Field | `Instance` | Cached, thread-safe singleton instance. |

### `WindowsUserHomeRegex_0.RunnerFactory` {#type-system-text-regularexpressions-generated-windowsuserhomeregex-0-runnerfactory}

Provides a factory for creating `RegexRunner` instances to be used by methods on `Regex`.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CreateInstance()` | Creates an instance of a `RegexRunner` used by methods on `Regex`. |

### `WindowsUserHomeRegex_0.RunnerFactory.Runner` {#type-system-text-regularexpressions-generated-windowsuserhomeregex-0-runnerfactory-runner}

Provides the runner that contains the custom logic implementing the specified regular expression.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Scan(ReadOnlySpan<char> inputSpan)` | Scan the `inputSpan` starting from base.runtextstart for the next match. |
| Method | `TryFindNextPossibleStartingPosition(ReadOnlySpan<char> inputSpan)` | Search `inputSpan` starting from base.runtextpos for the next location a match could possibly start. Returns: true if a possible match was found; false if no more matches are possible. |
| Method | `TryMatchAtCurrentPosition(ReadOnlySpan<char> inputSpan)` | Determine whether `inputSpan` at base.runtextpos is a match for the regular expression. Returns: true if the regular expression matches at the current position; otherwise, false. |
