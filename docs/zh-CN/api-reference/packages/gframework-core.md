---
title: "GFramework.Core API 参考"
description: "GeWuYou.GFramework.Core 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Core"
doc_type: "reference"
generated: true
---

# GFramework.Core API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Core` |
| 程序集 | `GFramework.Core` |
| 目标框架 | `net10.0` |
| 命名空间数 | 29 |
| 已记录类型数 | 157 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-core)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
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

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `Architecture(IArchitectureConfiguration? configuration)` | — |
| 属性 | `ArchitecturePhase CurrentPhase { get; }` | — |
| 属性 | `bool IsReady { get; }` | — |
| 属性 | `bool PreserveSynchronizationContext { get; set; }` | 获取或设置异步生命周期阶段是否保留调用方 `SynchronizationContext`（默认 `false`）。 |
| 属性 | `IServiceProvider Services { get; }` | — |
| 方法 | `IDisposable BeginPreserveSynchronizationContextScope(bool preserve)` | 在当前异步执行流中临时设置默认 `Architecture.PreserveSynchronizationContext` 策略，供单线程引擎宿主在启动架构期间自动启用主线程亲和性。 返回：释放时恢复先前作用域状态的句柄。 |
| 方法 | `Task InitializeAsync(CancellationToken cancellationToken)` | — |
| 方法 | `Task WaitUntilReadyAsync()` | — |
| 方法 | `ValueTask DestroyAsync()` | — |
| 方法 | `ValueTask DisposeAsync()` | — |
| 方法 | `ValueTask OnStoppedAsync()` | — |
| 方法 | `ValueTask OnStoppingAsync()` | — |
| 方法 | `void ConfigureServices(IServiceCollection services)` | — |
| 方法 | `void Initialize()` | — |
| 方法 | `void OnStarted()` | — |
| 事件 | `event EventHandler<ArchitecturePhaseChangedEventArgs>? PhaseChanged` | — |

### `ArchitectureConfiguration` {#type-gframework-core-architectures-architectureconfiguration}

`public sealed class ArchitectureConfiguration`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ArchitectureConfiguration()` | — |
| 属性 | `LoggerProperties LoggerProperties { get; set; }` | 继承自基类或接口文档。 |

### `ArchitectureServiceCollectionExtensions` {#type-gframework-core-architectures-architectureservicecollectionextensions}

`public static class ArchitectureServiceCollectionExtensions`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IServiceCollection AddComponent<T>(IServiceCollection services, int order)` | — |
| 方法 | `IServiceCollection AddComponent<TService, TImplementation>(IServiceCollection services, int order)` | — |
| 方法 | `IServiceCollection AddComponent<TService>(IServiceCollection services, Func<IServiceProvider, TService> factory, int order)` | — |
| 方法 | `IServiceCollection AddComponent<TService>(IServiceCollection services, TService instance, int order)` | — |
| 方法 | `IServiceCollection AddModule(IServiceCollection services, IArchitectureModule module)` | — |

## `GFramework.Core.Concurrency` {#ns-gframework-core-concurrency}

### `AsyncKeyLockManager` {#type-gframework-core-concurrency-asynckeylockmanager}

`public sealed class AsyncKeyLockManager`

工业级异步键锁管理器，支持自动清理、统计和调试

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AsyncKeyLockManager(TimeSpan? cleanupInterval, TimeSpan? lockTimeout)` | 初始化锁管理器 |
| 方法 | `IAsyncLockHandle AcquireLock(string key)` | 同步获取指定键的锁（同步阻塞调用，优先使用 AcquireLockAsync） |
| 方法 | `IReadOnlyDictionary<string, LockInfo> GetActiveLocks()` | 获取活跃锁信息 |
| 方法 | `LockStatistics GetStatistics()` | 获取统计信息 |
| 方法 | `ValueTask<IAsyncLockHandle> AcquireLockAsync(string key, CancellationToken cancellationToken)` | 异步获取指定键的锁 返回：锁句柄，释放后归还对应键的互斥锁。 |
| 方法 | `void Dispose()` | 释放资源 |

## `GFramework.Core.Constants` {#ns-gframework-core-constants}

### `GFrameworkConstants` {#type-gframework-core-constants-gframeworkconstants}

`public static class GFrameworkConstants`

GFramework框架常量定义类

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `const string FrameworkName` | 框架名称常量 |

## `GFramework.Core.Coroutine` {#ns-gframework-core-coroutine}

### `CoroutineContext` {#type-gframework-core-coroutine-coroutinecontext}

`public sealed class CoroutineContext`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `CancellationToken CancellationToken { get; }` | — |
| 属性 | `CoroutineHandle Handle { get; }` | — |
| 属性 | `CoroutineScheduler Scheduler { get; }` | — |
| 属性 | `CoroutineScope Scope { get; }` | — |
| 方法 | `CoroutineHandle RunChild(Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, string? tag, CoroutinePriority priority, string? group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool? ignorePause, CoroutineFailurePolicy childFailurePolicy)` | — |
| 方法 | `CoroutineHandle RunChild(IEnumerator<IYieldInstruction>? coroutine, string? tag, CoroutinePriority priority, string? group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool? ignorePause, CoroutineFailurePolicy childFailurePolicy)` | — |
| 方法 | `IEnumerator<IYieldInstruction> TryWithTimeout(IEnumerator<IYieldInstruction> coroutine, double timeoutSeconds, Action? onTimeout, bool realtime)` | 在指定超时窗口内尝试运行子协程；超时后取消目标并调用可选回调，不会使父流程因超时而故障。 返回：受超时边界约束的枚举器。 |
| 方法 | `IEnumerator<IYieldInstruction> WhenAll(IEnumerable<IEnumerator<IYieldInstruction>> coroutines)` | — |
| 方法 | `IEnumerator<IYieldInstruction> WhenAny(IEnumerable<IEnumerator<IYieldInstruction>> coroutines)` | 并发竞速多个子协程；首个完成后立即取消其余败者，并传播胜者故障/取消及败者清理异常。 返回：可在父流程中让出或组合的竞速枚举器。 |
| 方法 | `IEnumerator<IYieldInstruction> WhenAny(params IEnumerator<IYieldInstruction>[] coroutines)` | 并发竞速多个子协程；首个完成后立即取消其余败者，并传播胜者故障/取消及败者清理异常。 返回：可在父流程中让出或组合的竞速枚举器。 |
| 方法 | `IEnumerator<IYieldInstruction> WithTimeout(IEnumerator<IYieldInstruction> coroutine, double timeoutSeconds, bool realtime)` | 在指定超时窗口内运行子协程；若目标在启动阶段同步完成则优先判定成功，超时后取消目标并抛出 `TimeoutException`。 返回：受超时边界约束的枚举器。 |
| 方法 | `void CancelWhen(CancellationToken cancellationToken)` | — |

### `CoroutineExceptionEventArgs` {#type-gframework-core-coroutine-coroutineexceptioneventargs}

`public sealed class CoroutineExceptionEventArgs`

表示协程异常事件的数据。 该类型用于把失败协程的句柄与实际异常一起传递给订阅者。

> 初始化 `CoroutineExceptionEventArgs` 的新实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CoroutineExceptionEventArgs(CoroutineHandle handle, Exception exception)` | 表示协程异常事件的数据。 该类型用于把失败协程的句柄与实际异常一起传递给订阅者。 |
| 属性 | `CoroutineHandle Handle { get; }` | 获取发生异常的协程句柄。 |
| 属性 | `Exception Exception { get; }` | 获取协程执行过程中抛出的异常。 |

### `CoroutineFinishedEventArgs` {#type-gframework-core-coroutine-coroutinefinishedeventargs}

`public sealed class CoroutineFinishedEventArgs`

表示协程结束事件的数据。 该类型统一描述协程完成、取消或失败后的最终结果。

> 初始化 `CoroutineFinishedEventArgs` 的新实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CoroutineFinishedEventArgs(CoroutineHandle handle, CoroutineCompletionStatus completionStatus, Exception? exception)` | 表示协程结束事件的数据。 该类型统一描述协程完成、取消或失败后的最终结果。 |
| 属性 | `CoroutineCompletionStatus CompletionStatus { get; }` | 获取协程最终结果。 |
| 属性 | `CoroutineHandle Handle { get; }` | 获取已结束的协程句柄。 |
| 属性 | `Exception? Exception { get; }` | 获取协程失败时对应的异常对象。 对于完成或取消结果，该值为 `null`。 |

### `CoroutineHandle` {#type-gframework-core-coroutine-coroutinehandle}

`public readonly struct CoroutineHandle`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsValid { get; }` | — |
| 属性 | `long SchedulerId { get; }` | — |
| 方法 | `string ToString()` | — |

### `CoroutineHelper` {#type-gframework-core-coroutine-coroutinehelper}

`public static class CoroutineHelper`

协程辅助方法

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Delay WaitForSeconds(double seconds)` | 等待指定秒数 返回：延迟等待指令 |
| 方法 | `IEnumerator<IYieldInstruction> DelayedCall(double delay, Action? action)` | 延迟调用指定的委托 返回：返回一个枚举器，用于协程执行 |
| 方法 | `IEnumerator<IYieldInstruction> RepeatCall(double interval, int count, Action? action)` | 重复调用指定的委托指定次数 返回：返回一个枚举器，用于协程执行 |
| 方法 | `IEnumerator<IYieldInstruction> RepeatCallForever(double interval, Action? action, CancellationToken token)` | 无限重复调用指定的委托，直到取消令牌被触发 返回：返回一个枚举器，用于协程执行 |
| 方法 | `IEnumerator<IYieldInstruction> RepeatCallForever(double interval, Action? action, Func<bool>? shouldContinue)` | 无限重复调用指定的委托，直到条件不满足 返回：返回一个枚举器，用于协程执行 |
| 方法 | `WaitForFrames WaitForFrames(int frames)` | 等待指定帧数 返回：等待帧数指令 |
| 方法 | `WaitForProgress WaitForProgress(double duration, Action<float> onProgress)` | 等待指定时间并提供进度回调 返回：等待进度指令 |
| 方法 | `WaitOneFrame WaitForOneFrame()` | 等待一帧 返回：等待一帧的指令 |
| 方法 | `WaitUntil WaitUntil(Func<bool> predicate)` | 等待直到条件满足 返回：等待条件指令 |
| 方法 | `WaitWhile WaitWhile(Func<bool> predicate)` | 等待当条件为真时持续等待 返回：等待条件指令 |

### `CoroutineResult` {#type-gframework-core-coroutine-coroutineresult}

`public readonly struct CoroutineResult`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CoroutineResult(CoroutineCompletionStatus Status, Exception? Exception)` | — |
| 属性 | `CoroutineCompletionStatus Status { get; init; }` | — |
| 属性 | `Exception? Exception { get; init; }` | — |
| 方法 | `void ThrowIfFailed()` | — |

### `CoroutineScheduler` {#type-gframework-core-coroutine-coroutinescheduler}

`public sealed class CoroutineScheduler`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CoroutineScheduler(ITimeSource timeSource, int initialCapacity, bool enableStatistics, ITimeSource? realtimeTimeSource, CoroutineExecutionStage executionStage, ILogger? logger, IReadOnlyCollection<CoroutineExecutionStage>? supportedStages)` | — |
| 属性 | `bool IsDisposed { get; }` | — |
| 属性 | `CoroutineExecutionStage ExecutionStage { get; }` | — |
| 属性 | `CoroutineScope RootScope { get; }` | — |
| 属性 | `double DeltaTime { get; }` | — |
| 属性 | `double RealtimeDeltaTime { get; }` | — |
| 属性 | `ICoroutineStatistics? Statistics { get; }` | — |
| 属性 | `int ActiveCoroutineCount { get; }` | — |
| 属性 | `int AllocatedSlotCount { get; }` | — |
| 属性 | `int SlotCapacity { get; }` | — |
| 属性 | `long SchedulerId { get; }` | — |
| 方法 | `AwaitCoroutine Await(CoroutineHandle handle)` | — |
| 方法 | `bool HasStageWork(CoroutineExecutionStage stage)` | 以零分配方式判断指定宿主阶段当前是否存在待推进的活跃协程、定时等待或异步帧等待。 返回：若该阶段至少存在一项活跃、定时或异步等待工作则返回 `true`。 |
| 方法 | `bool IsCoroutineAlive(CoroutineHandle handle)` | — |
| 方法 | `bool Kill(CoroutineHandle handle)` | — |
| 方法 | `bool Pause(CoroutineHandle handle)` | — |
| 方法 | `bool Resume(CoroutineHandle handle)` | — |
| 方法 | `bool TryGetCompletionStatus(CoroutineHandle handle, out CoroutineCompletionStatus status)` | — |
| 方法 | `bool TryGetResult(CoroutineHandle handle, out CoroutineResult result)` | — |
| 方法 | `bool TryGetSnapshot(CoroutineHandle handle, out CoroutineSnapshot snapshot)` | — |
| 方法 | `CoroutineHandle Run(Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, string? tag, CoroutinePriority priority, string? group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool ignorePause, CoroutineFailurePolicy childFailurePolicy)` | — |
| 方法 | `CoroutineHandle Run(IEnumerator<IYieldInstruction>? coroutine, string? tag, CoroutinePriority priority, string? group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool ignorePause, CoroutineFailurePolicy childFailurePolicy)` | — |
| 方法 | `CoroutineScope CreateScope(CoroutineFailurePolicy policy)` | — |
| 方法 | `double GetGroupTimeScale(string group)` | 获取指定分组当前配置的时间缩放倍率；未单独配置时返回 `1.0`。 返回：分组时间缩放倍率。 |
| 方法 | `int Clear()` | — |
| 方法 | `int CountCoroutines(CoroutineExecutionStage stage, bool? ignorePause)` | 以零分配 O(1) 方式统计指定宿主阶段中的活跃协程数量。 返回：匹配的活跃协程数量。 |
| 方法 | `int GetGroupCount(string group)` | — |
| 方法 | `int KillByTag(string tag)` | — |
| 方法 | `int KillGroup(string group)` | — |
| 方法 | `int PauseGroup(string group)` | — |
| 方法 | `int ResumeGroup(string group)` | — |
| 方法 | `IReadOnlyList<CoroutineSnapshot> GetActiveSnapshots()` | — |
| 方法 | `JoinCoroutine Join(CoroutineHandle handle)` | — |
| 方法 | `Task<CoroutineCompletionStatus> WaitForCompletionAsync(CoroutineHandle handle)` | — |
| 方法 | `Task<CoroutineResult> WaitForResultAsync(CoroutineHandle handle)` | — |
| 方法 | `ValueTask DelayAsync(double seconds, CoroutineExecutionStage? stage, bool ignorePause, bool realtime, CancellationToken cancellationToken)` | 异步等待指定的缩放时间或真实时间秒数，由调度器四时钟最小堆驱动。 返回：在对应单调时钟到达目标时刻后完成的 `ValueTask`。 |
| 方法 | `ValueTask WaitFramesAsync(int frames, CoroutineExecutionStage? stage, bool ignorePause, CancellationToken cancellationToken)` | 异步等待指定数量的宿主阶段帧。 返回：在指定帧数推进完成后完成的 `ValueTask`。 |
| 方法 | `ValueTask WaitNextFrameAsync(CoroutineExecutionStage? stage, bool ignorePause, CancellationToken cancellationToken)` | 异步等待当前或指定宿主阶段的下一帧，稳态复用池化 `IValueTaskSource`。 返回：在目标阶段下一帧完成的 `ValueTask`。 |
| 方法 | `ValueTask WaitUntilAsync(Func<bool> predicate, CoroutineExecutionStage? stage, bool ignorePause, CancellationToken cancellationToken)` | 异步等待给定谓词在驱动线程上返回 `true`。 返回：在条件成立时完成的 `ValueTask`。 |
| 方法 | `void Dispose()` | — |
| 方法 | `void ResetGroupTimeScale(string group)` | 将指定分组的时间缩放倍率重置为默认 `1.0`，并将该分组下受缩放影响的活动定时等待重新停泊回最小堆。 |
| 方法 | `void SetGroupTimeScale(string group, double timeScale)` | 设置指定分组的时间缩放倍率；倍率为 `1.0` 时恢复默认最小堆定时停泊，非 `1.0` 时将缩放定时等待迁出最小堆按组倍率推进。 |
| 方法 | `void Update()` | — |
| 方法 | `void Update(CoroutineExecutionStage stage, double deltaTime, double realtimeDeltaTime, bool isPaused)` | — |
| 方法 | `void WaitForCoroutine(CoroutineHandle current, CoroutineHandle target)` | — |
| 事件 | `event EventHandler<CoroutineExceptionEventArgs>? OnCoroutineException` | — |
| 事件 | `event EventHandler<CoroutineFinishedEventArgs>? OnCoroutineFinished` | — |

### `CoroutineScope` {#type-gframework-core-coroutine-coroutinescope}

`public sealed class CoroutineScope`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsDisposed { get; }` | — |
| 属性 | `CoroutineFailurePolicy FailurePolicy { get; }` | — |
| 属性 | `CoroutineScheduler Scheduler { get; }` | — |
| 属性 | `int ActiveCount { get; }` | — |
| 方法 | `CoroutineHandle Run(Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, string? tag, CoroutinePriority priority, string? group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool ignorePause, CoroutineFailurePolicy childFailurePolicy)` | — |
| 方法 | `CoroutineHandle Run(IEnumerator<IYieldInstruction>? coroutine, string? tag, CoroutinePriority priority, string? group, CancellationToken cancellationToken, CoroutineExecutionStage? stage, bool ignorePause, CoroutineFailurePolicy childFailurePolicy)` | — |
| 方法 | `int Cancel()` | — |
| 方法 | `void Dispose()` | — |

### `CoroutineSnapshot` {#type-gframework-core-coroutine-coroutinesnapshot}

`public readonly struct CoroutineSnapshot`

表示某个活跃协程在调度器中的只读运行快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CoroutineSnapshot(CoroutineHandle Handle, CoroutineState State, CoroutinePriority Priority, string? Tag, string? Group, double StartTimeMs, bool IsWaiting, Type? WaitingInstructionType, CoroutineExecutionStage ExecutionStage, bool IgnorePause, CoroutineHandle Parent, double LifetimeMs, double ExecutionTimeMs)` | 表示某个活跃协程在调度器中的只读运行快照。 |
| 属性 | `bool IgnorePause { get; init; }` | 是否忽略宿主暂停。 |
| 属性 | `bool IsWaiting { get; init; }` | 当前是否正被等待指令阻塞。 |
| 属性 | `CoroutineExecutionStage ExecutionStage { get; init; }` | 当前执行阶段。 |
| 属性 | `CoroutineHandle Handle { get; init; }` | 协程句柄。 |
| 属性 | `CoroutineHandle Parent { get; init; }` | 拥有此任务的父流程；独立任务为空句柄。 |
| 属性 | `CoroutinePriority Priority { get; init; }` | 当前协程优先级。 |
| 属性 | `CoroutineState State { get; init; }` | 当前协程状态。 |
| 属性 | `double ExecutionTimeMs { get; init; }` | 实际执行等待指令和枚举器代码的累计耗时。 |
| 属性 | `double LifetimeMs { get; init; }` | 单调时钟测量的存活时间，包含等待和暂停。 |
| 属性 | `double StartTimeMs { get; init; }` | 协程启动时间，单位为毫秒。 |
| 属性 | `string? Group { get; init; }` | 可选分组。 |
| 属性 | `string? Tag { get; init; }` | 可选标签。 |
| 属性 | `Type? WaitingInstructionType { get; init; }` | 当前等待指令的具体类型。 若协程当前未处于等待状态，则该值为 `null`。 |

## `GFramework.Core.Coroutine.Extensions` {#ns-gframework-core-coroutine-extensions}

### `CoroutineComposeExtensions` {#type-gframework-core-coroutine-extensions-coroutinecomposeextensions}

`public static class CoroutineComposeExtensions`

组合协程，并将内部枚举器的释放责任转交给组合结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IEnumerator<IYieldInstruction> Then(IEnumerator<IYieldInstruction> first, Action next)` | 等待首个协程自然结束后执行动作；取消或失败时不执行动作。 返回：拥有内部枚举器的组合结果。 |
| 方法 | `IEnumerator<IYieldInstruction> Then(IEnumerator<IYieldInstruction> first, IEnumerator<IYieldInstruction> second)` | 顺序执行两个协程；提前停止时也释放尚未开始的后续枚举器。 返回：拥有两个内部枚举器的组合结果。 |

### `CoroutineExtensions` {#type-gframework-core-coroutine-extensions-coroutineextensions}

`public static class CoroutineExtensions`

协程相关的扩展方法

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IEnumerator<IYieldInstruction> ExecuteAfter(double delay, Action? action)` | 在指定延迟后执行动作的协程 返回：协程枚举器 |
| 方法 | `IEnumerator<IYieldInstruction> ParallelCoroutines(CoroutineContext context, params IEnumerator<IYieldInstruction>[] coroutines)` | 并行运行当前流程的子任务，并保留结构化父子取消与失败策略。 返回：等待全部子任务收尾的枚举器。 |
| 方法 | `IEnumerator<IYieldInstruction> RepeatEvery(double interval, Action? action, int? count)` | 在指定时间间隔内重复执行动作的协程 返回：协程枚举器 |
| 方法 | `IEnumerator<IYieldInstruction> Sequence(params IEnumerator<IYieldInstruction>[] coroutines)` | 顺序执行多个协程，并拥有所有传入枚举器的释放责任。 返回：协程枚举器 |
| 方法 | `IEnumerator<IYieldInstruction> WaitForSecondsWithProgress(double totalTime, Action<float>? onProgress)` | 带进度回调的等待协程 返回：协程枚举器 |

### `TaskCoroutineExtensions` {#type-gframework-core-coroutine-extensions-taskcoroutineextensions}

`public static class TaskCoroutineExtensions`

Task与协程之间的扩展方法

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `CoroutineHandle StartTaskAsCoroutine(CoroutineScheduler scheduler, Func<CancellationToken, Task> taskFactory, CancellationToken cancellationToken)` | 在流程内创建 Task，并把流程生命周期令牌传给底层操作。 返回：观察任务结果的协程句柄。 |
| 方法 | `CoroutineHandle StartTaskAsCoroutine(CoroutineScheduler scheduler, Task task)` | 在调度器中观察已有 Task，并等待其真实终结结果。 返回：协程句柄 |
| 方法 | `CoroutineHandle StartTaskAsCoroutine(CoroutineScope scope, Func<CancellationToken, Task> taskFactory, CancellationToken cancellationToken)` | 在指定作用域中创建响应生命周期取消的 Task。 返回：观察任务结果的协程句柄。 |
| 方法 | `CoroutineHandle StartTaskAsCoroutine<T>(CoroutineScheduler scheduler, Task<T> task)` | 在调度器中观察已有泛型 Task，并等待其真实终结结果。 返回：协程句柄 |
| 方法 | `IEnumerator<IYieldInstruction> ToCoroutineEnumerator(Task task)` | 将Task转换为协程枚举器 返回：协程枚举器 |
| 方法 | `IEnumerator<IYieldInstruction> ToCoroutineEnumerator<T>(Task<T> task)` | 将泛型Task转换为协程枚举器 返回：协程枚举器 |
| 方法 | `WaitForTask AsCoroutineInstruction(Task task)` | 将Task转换为协程等待指令 返回：等待Task的协程指令 |
| 方法 | `WaitForTask<T> AsCoroutineInstruction<T>(Task<T> task)` | 将泛型Task转换为协程等待指令 返回：等待Task的协程指令 |

## `GFramework.Core.Coroutine.Instructions` {#ns-gframework-core-coroutine-instructions}

### `AsyncOperation` {#type-gframework-core-coroutine-instructions-asyncoperation}

`public sealed class AsyncOperation`

把外部完成通知同时暴露为协程等待与标准 Task awaiter。

> 完成可以由任意线程竞争，首次终结获胜。Task 管理延续注册及异常传播； 异步延续不会在设置结果的线程内联执行。引擎对象仍须由宿主线程访问。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AsyncOperation()` | — |
| 属性 | `bool IsCompleted { get; }` | 获取外部操作是否已成功、失败或取消。 |
| 属性 | `bool IsDone { get; }` | 继承自基类或接口文档。 |
| 属性 | `Task<object?> Task { get; }` | 获取可重复等待且保留终结结果的任务。 |
| 方法 | `TaskAwaiter<object?> GetAwaiter()` | 返回标准 Task awaiter，避免复制延续竞争和结果传播逻辑。 返回：由 Task 实现的 awaiter。 |
| 方法 | `void SetCanceled(CancellationToken cancellationToken)` | 尝试以取消状态终结操作。 |
| 方法 | `void SetCompleted()` | 尝试完成操作；重复或竞争的终结请求不会覆盖已有结果。 |
| 方法 | `void SetException(Exception exception)` | 尝试以异常终结操作。 |
| 方法 | `void Update(double deltaTime)` | 继承自基类或接口文档。 |

### `AwaitCoroutine` {#type-gframework-core-coroutine-instructions-awaitcoroutine}

`public sealed class AwaitCoroutine`

等待已有协程，并将目标的失败或取消传播给等待者。

> 与 Join 相同，该指令不拥有或取消目标任务。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AwaitCoroutine(CoroutineScheduler scheduler, CoroutineHandle handle)` | 等待已有协程，并将目标的失败或取消传播给等待者。 |

### `CoroutineYield` {#type-gframework-core-coroutine-instructions-coroutineyield}

`public static class CoroutineYield`

提供可跨协程安全复用的无状态等待指令实例，避免热路径重复堆分配。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IYieldInstruction NextFrame { get; }` | 获取无状态的下一帧等待指令单例。 |
| 属性 | `IYieldInstruction SwitchToDeferred { get; }` | 获取切换到 `CoroutineExecutionStage.Deferred` 阶段的无状态等待指令单例。 |
| 属性 | `IYieldInstruction SwitchToFixedUpdate { get; }` | 获取切换到 `CoroutineExecutionStage.FixedUpdate` 阶段的无状态等待指令单例。 |
| 属性 | `IYieldInstruction SwitchToUpdate { get; }` | 获取切换到 `CoroutineExecutionStage.Update` 阶段的无状态等待指令单例。 |
| 方法 | `IYieldInstruction SwitchTo(CoroutineExecutionStage stage)` | 根据目标执行阶段返回可复用的 `CoroutineYield.SwitchTo(CoroutineExecutionStage)` 单例实例。 返回：对应的无状态阶段切换指令。 |

### `Delay` {#type-gframework-core-coroutine-instructions-delay}

`public sealed class Delay`

延迟等待指令，实现IYieldInstruction接口，用于协程中的时间延迟

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `Delay(double seconds)` | 延迟等待指令，实现IYieldInstruction接口，用于协程中的时间延迟 |
| 属性 | `bool IsDone { get; }` | 获取延迟是否完成 |
| 方法 | `void Update(double deltaTime)` | 更新延迟计时器 |

### `JoinCoroutine` {#type-gframework-core-coroutine-instructions-joincoroutine}

`public class JoinCoroutine`

等待已启动的协程并保存其结果，不取得目标任务的生命周期所有权。

> 取消等待者不会取消目标。结果由调度器主动交付，因此完成历史淘汰不会使等待挂起。 若需要失败或取消向等待者传播，请使用 `AwaitCoroutine`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `JoinCoroutine(CoroutineScheduler scheduler, CoroutineHandle handle, bool propagateFailure)` | 等待已启动的协程并保存其结果，不取得目标任务的生命周期所有权。 |
| 属性 | `bool IsDone { get; }` | 继承自基类或接口文档。 |
| 属性 | `CoroutineResult Result { get; }` | 获取最终结果；完成前返回 Unknown。 |
| 方法 | `void Update(double deltaTime)` | 继承自基类或接口文档。 |

### `SwitchTo` {#type-gframework-core-coroutine-instructions-switchto}

`public sealed class SwitchTo`

将协程移动到指定宿主阶段，并保持该阶段直到再次显式切换。

> 调度器验证宿主支持该阶段；恢复发生在目标阶段的下一次推进中。 Deferred 表示延迟调用阶段，不表示渲染完成。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SwitchTo(CoroutineExecutionStage stage)` | 将协程移动到指定宿主阶段，并保持该阶段直到再次显式切换。 |
| 属性 | `bool IsDone { get; }` | 继承自基类或接口文档。 |
| 属性 | `CoroutineExecutionStage Stage { get; }` | 获取切换目标；调度器负责解释该值并移动协程。 |
| 方法 | `void Update(double deltaTime)` | 继承自基类或接口文档。 |

### `WaitForAllCoroutines` {#type-gframework-core-coroutine-instructions-waitforallcoroutines}

`public sealed class WaitForAllCoroutines`

等待所有协程完成的等待指令

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitForAllCoroutines(CoroutineScheduler scheduler, IReadOnlyList<CoroutineHandle> handles)` | 等待所有协程完成的等待指令 |
| 属性 | `bool IsDone { get; }` | 获取一个值，指示所有协程是否已完成执行 返回：当所有协程都已完成时返回true，否则返回false |
| 方法 | `void Update(double deltaTime)` | 更新方法，在每一帧调用 |

### `WaitForAnyCoroutine` {#type-gframework-core-coroutine-instructions-waitforanycoroutine}

`public sealed class WaitForAnyCoroutine`

等待一组协程中的任意一个完成（不再存活），并记录首个观察到的完成索引与句柄。

> 完成检查使用零分配索引循环，仅在调度器驱动线程使用。该指令本身不拥有或取消其余未完成的协程； 需要结构化取消败者子协程时，请使用 `CoroutineContext.WhenAny(IEnumerable<IEnumerator<IYieldInstruction>>)`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitForAnyCoroutine(CoroutineScheduler scheduler, IReadOnlyList<CoroutineHandle> handles)` | 创建等待任意协程完成的指令。 |
| 属性 | `bool IsDone { get; }` | 获取一个值，指示列表中是否至少有一个协程已不再存活。 |
| 属性 | `CoroutineHandle CompletedHandle { get; }` | 获取首个观察到完成的协程句柄；尚未完成时为 `default`。 |
| 属性 | `int CompletedIndex { get; }` | 获取首个观察到完成的协程在 `handles` 中的索引；尚未完成时为 `-1`。 |
| 方法 | `void Update(double deltaTime)` | 更新方法；该指令在读取 `WaitForAnyCoroutine.IsDone` 时直接完成检查。 |

### `WaitForConditionChange` {#type-gframework-core-coroutine-instructions-waitforconditionchange}

`public sealed class WaitForConditionChange`

等待条件状态发生变化的指令 当条件从一种状态切换到另一种状态时完成

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitForConditionChange(Func<bool> conditionGetter, bool waitForTransitionTo)` | 等待条件状态发生变化的指令 当条件从一种状态切换到另一种状态时完成 |
| 属性 | `bool IsDone { get; }` | 获取等待是否已完成（条件发生了期望的状态转换） |
| 方法 | `void Update(double deltaTime)` | 更新方法，检测条件变化 |

### `WaitForCoroutine` {#type-gframework-core-coroutine-instructions-waitforcoroutine}

`public sealed class WaitForCoroutine`

启动并等待一个归属于当前流程的子协程。

> 该指令只能使用一次。父取消会取消子任务，子失败通过当前流程的失败路径传播。 等待已经启动且不属于本流程的句柄时使用 JoinCoroutine 或 AwaitCoroutine。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitForCoroutine(IEnumerator<IYieldInstruction> coroutine)` | 启动并等待一个归属于当前流程的子协程。 |
| 属性 | `bool IsDone { get; }` | 获取当前等待的协程是否已完成 |
| 属性 | `CoroutineResult Result { get; }` | 获取子协程的终结结果；结束前为 Unknown。 |
| 方法 | `void Update(double delta)` | 更新方法，用于处理协程等待逻辑 |

### `WaitForEvent<TEvent>` {#type-gframework-core-coroutine-instructions-waitforevent-1}

`public sealed class WaitForEvent<TEvent>`

等待首次事件，并在调度线程推进或释放时注销监听器。

> 事件回调允许来自其他线程，仅发布数据；它不操作调度器或注销事件总线。 Dispose 与事件竞争时，由先取得锁的一方决定是否接收数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitForEvent(IEventBus eventBus)` | 订阅事件。指令从创建起拥有订阅，调用方须交给调度器或主动释放。 |
| 属性 | `bool IsDone { get; }` | 继承自基类或接口文档。 |
| 属性 | `TEvent? EventData { get; }` | 获取首次收到的事件数据；未收到事件时为默认值。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void Update(double deltaTime)` | 继承自基类或接口文档。 |

### `WaitForEventWithTimeout<TEvent>` {#type-gframework-core-coroutine-instructions-waitforeventwithtimeout-1}

`public sealed class WaitForEventWithTimeout<TEvent>`

等待事件或超时，并拥有所包装事件订阅的释放责任。

> Update 和 Dispose 应由同一调度线程调用；事件回调可以来自其他线程。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitForEventWithTimeout(WaitForEvent<TEvent> waitForEvent, float timeout)` | 等待事件或超时，并拥有所包装事件订阅的释放责任。 |
| 属性 | `bool IsDone { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsTimeout { get; }` | 获取事件尚未到达时是否达到超时。 |
| 属性 | `TEvent? EventData { get; }` | 获取接收到的事件数据。 |
| 方法 | `void Dispose()` | 在完成、超时、取消或外部释放时解除内部事件订阅。 |
| 方法 | `void Update(double deltaTime)` | 继承自基类或接口文档。 |

### `WaitForFrames` {#type-gframework-core-coroutine-instructions-waitforframes}

`public sealed class WaitForFrames`

等待指定帧数的等待指令类

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitForFrames(int frames)` | 等待指定帧数的等待指令类 |
| 属性 | `bool IsDone { get; }` | 获取等待是否完成的状态 |
| 方法 | `void Update(double deltaTime)` | 更新方法，在每一帧调用时减少剩余帧数 |

### `WaitForMultipleEvents<TEvent1, TEvent2>` {#type-gframework-core-coroutine-instructions-waitformultipleevents-2}

`public sealed class WaitForMultipleEvents<TEvent1, TEvent2>`

等待两个事件中的首个事件，原子地保留胜出的数据与事件编号。

> 回调只捕获数据；注册和注销由创建或驱动线程完成，不从事件回调进入调度器。 调用方须将该指令交给调度器或主动 Dispose。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitForMultipleEvents(IEventBus eventBus)` | 订阅两种事件；第二个注册失败时也释放第一个注册。 |
| 属性 | `bool IsDone { get; }` | 继承自基类或接口文档。 |
| 属性 | `int TriggeredBy { get; }` | 获取首次事件编号：0 为尚未触发，1 或 2 为胜出的事件。 |
| 属性 | `TEvent1? FirstEventData { get; }` | 获取第一种事件的数据；仅第一种事件胜出时有值。 |
| 属性 | `TEvent2? SecondEventData { get; }` | 获取第二种事件的数据；仅第二种事件胜出时有值。 |
| 方法 | `void Dispose()` | 原子地停止接收事件，并尝试释放两项订阅；重复释放不重复注销。 |
| 方法 | `void Update(double deltaTime)` | 继承自基类或接口文档。 |

### `WaitForNextFrame` {#type-gframework-core-coroutine-instructions-waitfornextframe}

`public sealed class WaitForNextFrame`

等待下一帧的指令（与WaitOneFrame功能相同，提供另一种命名选择） 用于需要明确表达"等待到下一帧开始"的场景

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitForNextFrame()` | — |
| 属性 | `bool IsDone { get; }` | 获取当前等待指令是否已完成 |
| 方法 | `void Update(double deltaTime)` | 更新方法，在下一帧被调用时将完成状态设置为true |

### `WaitForPredicate` {#type-gframework-core-coroutine-instructions-waitforpredicate}

`public sealed class WaitForPredicate`

通用谓词等待指令 支持自定义比较逻辑，可以替代 WaitUntil 和 WaitWhile

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitForPredicate(Func<bool> predicate, bool waitForTrue)` | 通用谓词等待指令 支持自定义比较逻辑，可以替代 WaitUntil 和 WaitWhile |
| 属性 | `bool IsDone { get; }` | 获取协程指令是否已完成 |
| 方法 | `void Update(double deltaTime)` | 更新协程状态 |

### `WaitForProgress` {#type-gframework-core-coroutine-instructions-waitforprogress}

`public class WaitForProgress`

带进度回调的等待指令

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitForProgress(double duration, Action<float> onProgress)` | 初始化等待进度指令 |
| 属性 | `bool IsDone { get; }` | 获取等待是否已完成 |
| 方法 | `void Update(double deltaTime)` | 更新方法 |

### `WaitForSecondsRealtime` {#type-gframework-core-coroutine-instructions-waitforsecondsrealtime}

`public sealed class WaitForSecondsRealtime`

基于真实时间的等待指令（不受时间缩放影响） 适用于需要精确计时的场景，如UI动画、计时器等

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitForSecondsRealtime(double seconds)` | 基于真实时间的等待指令（不受时间缩放影响） 适用于需要精确计时的场景，如UI动画、计时器等 |
| 属性 | `bool IsDone { get; }` | 获取延迟是否完成 |
| 方法 | `void Update(double deltaTime)` | 更新延迟计时器（使用真实时间） |

### `WaitForSecondsScaled` {#type-gframework-core-coroutine-instructions-waitforsecondsscaled}

`public sealed class WaitForSecondsScaled`

受时间缩放影响的等待指令 明确表示会受到游戏时间缩放的影响

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitForSecondsScaled(double seconds)` | 受时间缩放影响的等待指令 明确表示会受到游戏时间缩放的影响 |
| 属性 | `bool IsDone { get; }` | 获取延迟是否完成 |
| 方法 | `void Update(double deltaTime)` | 更新延迟计时器（受时间缩放影响） |

### `WaitForTask` {#type-gframework-core-coroutine-instructions-waitfortask}

`public sealed class WaitForTask`

在调度线程上等待 Task，并传播其失败或取消。

> 仅观察传入任务，不拥有或取消它；停止协程不会取消外部 Task。 直接读取完成状态无需分配延续，也不会从后台线程调用调度器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitForTask(Task task)` | 在调度线程上等待 Task，并传播其失败或取消。 |
| 属性 | `bool IsDone { get; }` | 继承自基类或接口文档。 |
| 属性 | `Exception? Exception { get; }` | 获取任务持有的异常；该属性不重新抛出异常。 |
| 方法 | `void Update(double deltaTime)` | 继承自基类或接口文档。 |

### `WaitForTask<T>` {#type-gframework-core-coroutine-instructions-waitfortask-1}

`public sealed class WaitForTask<T>`

等待带返回值的 Task，并在调度线程上传播任务失败或取消。

> 该等待不拥有外部任务的取消权。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitForTask(Task<T> task)` | 等待带返回值的 Task，并在调度线程上传播任务失败或取消。 |
| 属性 | `bool IsDone { get; }` | 继承自基类或接口文档。 |
| 属性 | `Exception? Exception { get; }` | 获取任务持有的异常；该属性不重新抛出异常。 |
| 属性 | `T Result { get; }` | 获取已完成任务的结果。未完成时明确失败，避免阻塞游戏线程。 |
| 方法 | `void Update(double deltaTime)` | 继承自基类或接口文档。 |

### `WaitOneFrame` {#type-gframework-core-coroutine-instructions-waitoneframe}

`public sealed class WaitOneFrame`

表示等待一帧的等待指令实现 实现IYieldInstruction接口，用于协程中等待一个游戏帧的执行

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitOneFrame()` | — |
| 属性 | `bool IsDone { get; }` | 获取当前等待指令是否已完成 |
| 方法 | `void Update(double deltaTime)` | 更新方法，在每一帧被调用时将完成状态设置为true |

### `WaitUntil` {#type-gframework-core-coroutine-instructions-waituntil}

`public sealed class WaitUntil`

表示一个等待直到指定条件满足的协程指令

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitUntil(Func<bool> predicate)` | 表示一个等待直到指定条件满足的协程指令 |
| 属性 | `bool IsDone { get; }` | 获取协程指令是否已完成 |
| 方法 | `void Update(double deltaTime)` | 更新协程状态（此实现中不需要处理时间） |

### `WaitUntilOrTimeout` {#type-gframework-core-coroutine-instructions-waituntilortimeout}

`public sealed class WaitUntilOrTimeout`

带超时的条件等待指令 当条件满足或超时时间到达时完成

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitUntilOrTimeout(Func<bool> predicate, double timeoutSeconds)` | 带超时的条件等待指令 当条件满足或超时时间到达时完成 |
| 属性 | `bool ConditionMet { get; }` | 获取是否因条件满足而完成 |
| 属性 | `bool IsDone { get; }` | 获取等待是否已完成（条件满足或超时） |
| 属性 | `bool IsTimedOut { get; }` | 获取是否因超时而完成 |
| 方法 | `void Update(double deltaTime)` | 更新方法，累计时间和检查条件 |

### `WaitWhile` {#type-gframework-core-coroutine-instructions-waitwhile}

`public sealed class WaitWhile`

表示一个等待条件为假时才完成的协程指令

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WaitWhile(Func<bool> predicate)` | 表示一个等待条件为假时才完成的协程指令 |
| 属性 | `bool IsDone { get; }` | 获取协程指令是否已完成 当谓词函数返回false时，表示条件不再满足，指令完成 |
| 方法 | `void Update(double deltaTime)` | 更新协程状态（此实现中为空方法） |

## `GFramework.Core.Diagnostics` {#ns-gframework-core-diagnostics}

### `DiagnosticCrashReport` {#type-gframework-core-diagnostics-diagnosticcrashreport}

`public sealed class DiagnosticCrashReport`

脱敏后的异常与崩溃留痕报告（序列化至 `crash_report.json`）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DiagnosticCrashReport(DateTime OccurredUtc, string SessionId, string ExceptionType, string Message, string StackTrace, string? ContextSummary)` | 脱敏后的异常与崩溃留痕报告（序列化至 `crash_report.json`）。 |
| 属性 | `DateTime OccurredUtc { get; init; }` | 异常捕获 UTC 时间。 |
| 属性 | `string ExceptionType { get; init; }` | 脱敏后的异常类型全名。 |
| 属性 | `string Message { get; init; }` | 脱敏后的异常消息。 |
| 属性 | `string SessionId { get; init; }` | 所属会话标识符。 |
| 属性 | `string StackTrace { get; init; }` | 脱敏后的异常调用栈与详情。 |
| 属性 | `string? ContextSummary { get; init; }` | 可选的脱敏业务上下文摘要。 |

### `DiagnosticEventRingBuffer` {#type-gframework-core-diagnostics-diagnosticeventringbuffer}

`public sealed class DiagnosticEventRingBuffer`

线程安全的有界结构化诊断事件环形缓冲区（通过 `DiagnosticTextSanitizer.SanitizePathAndSecrets(string)` 自动执行 UTF-8 BOM 清理与用户主目录路径脱敏，并分配单调递增序列号）。

> 线程安全契约：所有公开方法通过内部互斥锁保护，可在任意业务、存储或宿主线程安全记录事件并供诊断包导出线程读取快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DiagnosticEventRingBuffer(int capacity)` | 使用指定容量初始化结构化诊断事件环形缓冲区。 |
| 属性 | `int Capacity { get; }` | 获取缓冲区最大保留条数。 |
| 属性 | `long LatestSequence { get; }` | 获取最近一次记录事件的单调序列号；尚未记录时为 `0`。 |
| 方法 | `DiagnosticEventEntry? Record(string category, string severity, string message, DateTime? timestampUtc)` | 记录一条脱敏后的结构化诊断事件；空或纯空白消息将被忽略。 返回：成功入队时返回对应条目；空白消息返回 `null`。 |
| 方法 | `DiagnosticEventEntry[] GetSince(long sinceSequence)` | 获取序列号严格大于 `sinceSequence` 的新增诊断事件副本。 返回：新增事件条目数组。 |
| 方法 | `DiagnosticEventEntry[] Snapshot()` | 获取当前缓冲区内保留的全部诊断事件副本（按序列号升序排列）。 返回：事件条目数组。 |
| 方法 | `void Clear(bool resetSequence)` | 清空当前缓冲中的所有事件条目。 |

### `DiagnosticExportWatermark` {#type-gframework-core-diagnostics-diagnosticexportwatermark}

`public sealed class DiagnosticExportWatermark`

线程安全的单调诊断包导出水位游标管理器： 在并发或连续导出场景下分配严格递增的导出序号，并在导出成功后单调推进告警、卡顿、事件与引擎日志字节偏移水位。

> 线程安全契约：所有公开方法均受内部互斥锁保护；`DiagnosticExportWatermark.Commit(int, DateTime, long, long, long, long)` 忽略过期序号（`exportIndex < _lastCommittedExportIndex`）， 确保乱序完成的后台导出任务不会倒退已提交的水位游标。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DiagnosticExportWatermark()` | — |
| 方法 | `bool Commit(int exportIndex, DateTime exportedUtc, long lastAlertSequence, long lastHitchSequence, long lastEventSequence, long engineLogByteOffset)` | 在导出写盘成功后提交本次已覆盖的水位边界；若已有更新序号的导出先一步提交，则忽略该过期提交以防止水位倒退。 返回：水位已更新返回 `true`；过期序号被忽略返回 `false`。 |
| 方法 | `DiagnosticExportWatermarkSnapshot Capture()` | 捕获当前已提交的水位游标只读快照。 返回：当前水位游标快照。 |
| 方法 | `ValueTuple<int, DiagnosticExportWatermarkSnapshot> ReserveNextExport()` | 为即将执行的新一次诊断导出预分配下一个单调递增导出序号，并返回导出前的已提交水位快照。 返回：包含新分配导出序号与上次已提交水位快照的元组。 |
| 方法 | `void Reset()` | 将导出序号与全部增量水位重置为初始状态。 |

### `DiagnosticSessionJournal` {#type-gframework-core-diagnostics-diagnosticsessionjournal}

`public sealed class DiagnosticSessionJournal`

跨会话持久化诊断日志器： 在 `<rootDir>/sessions/<SessionId>/` 目录结构下原子管理会话元数据、 崩溃报告、滚动保留策略与上次异常退出检测，所有文件统一以无 BOM 的 UTF-8 编码落盘。

> 线程安全与多实例契约：所有公开方法均可跨线程安全调用（内部通过互斥锁保护元数据更新与原子替换写入）； 每个活动会话在调用 `DiagnosticSessionJournal.StartSession(string)` 时持有专属锁文件（`.active.lock`）， 因此共享同一诊断根目录的多个并发实例不会将彼此的活动会话误判为异常退出或提前清理。 正常退出前应调用 `DiagnosticSessionJournal.MarkCleanShutdown()`，并在实例生命周期结束时调用 `DiagnosticSessionJournal.Dispose()` 释放活动锁； `DiagnosticSessionJournal.WriteCrashReport(Exception, string)` 捕获格式化、脱敏、序列化与文件系统等非致命异常，保证永不向外抛出，适合在未处理异常处理器或退出钩子中直接调用。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DiagnosticSessionJournal(string rootDirectory, int maxRetainedSessions, string? sessionId, DateTime? startedUtc)` | 初始化跨会话诊断日志器。 |
| 属性 | `DateTime StartedUtc { get; }` | 获取当前会话启动 UTC 时间。 |
| 属性 | `DiagnosticSessionMetadata? CurrentMetadata { get; }` | 获取当前会话最新落盘的元数据快照；在调用 `DiagnosticSessionJournal.StartSession(string)` 之前可能为 `null`。 |
| 属性 | `DiagnosticSessionMetadata? PreviousUncleanSession { get; }` | 获取启动当前会话时检测到的最近一次异常退出会话元数据；若所有历史会话均正常退出则为 `null`。 |
| 属性 | `int MaxRetainedSessions { get; }` | 获取最多保留的会话目录数量上限。 |
| 属性 | `string RootDirectory { get; }` | 获取诊断根目录的完整规范路径。 |
| 属性 | `string SessionDirectory { get; }` | 获取当前会话目录的完整路径。 |
| 属性 | `string SessionId { get; }` | 获取当前会话标识符。 |
| 属性 | `string SessionsRootDirectory { get; }` | 获取所有会话目录所在的 `sessions` 目录完整路径。 |
| 方法 | `bool WriteCrashReport(Exception? exception, string? contextSummary)` | 线程安全地将异常详情脱敏后原子写入 `crash_report.json`，并同步更新 `meta.json` 的崩溃标记； 该方法捕获格式化、脱敏、序列化与 I/O 等所有非致命异常，永不向外抛出。 返回：成功落盘返回 `true`；发生错误或参数为空时返回 `false`。 |
| 方法 | `DiagnosticSessionMetadata? StartSession(string appVersion)` | 启动当前诊断会话：创建会话目录并持有活动锁、按保留上限裁剪最旧非活动会话、原子写入初始 `meta.json`， 并返回最近一次未正常退出的历史非活动会话元数据。 返回：最近一次 `DiagnosticSessionMetadata.CleanShutdown` 为 `false` 且当前未处于活动状态的历史会话元数据；若无则返回 `null`。 |
| 方法 | `IReadOnlyList<DiagnosticSessionSnapshot> EnumerateRecentSessions(int maxCount, bool excludeCurrent)` | 按时间从新到旧枚举最近的诊断会话快照，并自动剥离产物文本中的 UTF-8 BOM。 返回：按启动时间降序排列的只读会话快照列表。 |
| 方法 | `string GenerateSessionId(DateTime? utcNow)` | 按 `yyyyMMdd_HHmmss_<4hex>` 约定生成新的会话标识符。 返回：格式规范且文件系统安全的会话标识符。 |
| 方法 | `string WriteArtifact(string relativeFileName, string content)` | 校验相对路径安全性后，将文本产物以无 BOM UTF-8 编码原子写入当前会话目录。 返回：实际写入的目标文件完整路径。 |
| 方法 | `void Dispose()` | 释放当前会话持有的活动锁文件句柄（幂等）。不会主动将未调用 `DiagnosticSessionJournal.MarkCleanShutdown()` 的会话标记为正常退出。 |
| 方法 | `void MarkCleanShutdown()` | 线程安全地将当前会话标记为正常退出，原子更新 `meta.json` 的退出时间与状态，并释放当前会话活动锁。 |
| 字段 | `const int DefaultMaxRetainedSessions` | 默认保留的最近会话目录数量上限。 |
| 字段 | `const string CrashReportFileName` | 崩溃留痕报告文件名。 |
| 字段 | `const string MetadataFileName` | 会话元数据文件名。 |

### `DiagnosticSessionMetadata` {#type-gframework-core-diagnostics-diagnosticsessionmetadata}

`public sealed class DiagnosticSessionMetadata`

单次运行会话的持久化元数据记录（序列化至 `meta.json`）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DiagnosticSessionMetadata(string SessionId, string AppVersion, DateTime StartedUtc, DateTime? EndedUtc, bool CleanShutdown, bool CrashDetected, string? CrashSummary)` | 单次运行会话的持久化元数据记录（序列化至 `meta.json`）。 |
| 属性 | `bool CleanShutdown { get; init; }` | 标记该会话是否完成了预期正常退出流程。 |
| 属性 | `bool CrashDetected { get; init; }` | 标记该会话是否记录过未处理异常或崩溃报告。 |
| 属性 | `DateTime StartedUtc { get; init; }` | 会话启动 UTC 时间。 |
| 属性 | `DateTime? EndedUtc { get; init; }` | 会话正常结束 UTC 时间；异常退出或运行中时为 `null`。 |
| 属性 | `string AppVersion { get; init; }` | 脱敏后的应用版本号。 |
| 属性 | `string SessionId { get; init; }` | 全局唯一会话标识符。 |
| 属性 | `string? CrashSummary { get; init; }` | 脱敏后的单行崩溃摘要；未发生崩溃时为 `null`。 |

### `DiagnosticSessionSnapshot` {#type-gframework-core-diagnostics-diagnosticsessionsnapshot}

`public sealed class DiagnosticSessionSnapshot`

历史诊断会话的只读快照视图，包含元数据、物理目录路径及已去 BOM 的文本产物集合。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DiagnosticSessionSnapshot(DiagnosticSessionMetadata Metadata, string SessionDirectory, IReadOnlyDictionary<string, string> Artifacts)` | 历史诊断会话的只读快照视图，包含元数据、物理目录路径及已去 BOM 的文本产物集合。 |
| 属性 | `DiagnosticSessionMetadata Metadata { get; init; }` | 该会话的持久化元数据。 |
| 属性 | `IReadOnlyDictionary<string, string> Artifacts { get; init; }` | 以正斜杠相对路径为键、去除 UTF-8 BOM 后的文本内容为值的只读产物映射。 |
| 属性 | `string SessionDirectory { get; init; }` | 该会话对应的本地目录路径。 |
| 方法 | `string? TryReadArtifact(string relativeFileName, int maxBytes, bool sanitize)` | 安全读取指定相对路径的会话产物文本并剥离 UTF-8 BOM；路径非法、越界或文件不存在时返回 `null`。 返回：读取并去除 BOM 后的文本内容；不可读或不存在时返回 `null`。 |

### `DiagnosticTextSanitizer` {#type-gframework-core-diagnostics-diagnostictextsanitizer}

`public static class DiagnosticTextSanitizer`

诊断文本与日志读取清洗工具： 使用编译期生成正则对 Windows、Linux 与 macOS 用户目录前缀执行零反射脱敏， 并提供带 UTF-8 BOM 剥离与并发共享读取支持的尾部日志读取能力。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `string ReadUtf8Tail(string filePath, int maxBytes, bool sanitize)` | 以 `FileShare.ReadWrite` 并发共享模式读取 UTF-8 文本文件的尾部内容， 在超出字节上限时自动对齐到首个换行符之后并前置截断提示，同时剥离 UTF-8 BOM 并按需执行路径脱敏。 返回：读取并清洗后的 UTF-8 文本内容。 |
| 方法 | `string SanitizePathAndSecrets(string? text)` | 移除前导 UTF-8 BOM 并将本机用户主目录前缀脱敏为 `<USER_DIR>`，同时保留相对子路径以便问题定位。 返回：完成 BOM 清理与用户目录脱敏后的文本。 |
| 方法 | `string StripUtf8Bom(string? text)` | 移除字符串开头的 UTF-8 字节顺序标记（`\uFEFF`）。 返回：移除前导 BOM 后的文本。 |

### `EmaHitchDetector` {#type-gframework-core-diagnostics-emahitchdetector}

`public sealed class EmaHitchDetector`

纯托管零稳态分配指数移动平均（EMA）自适应帧卡顿检测器： 结合相对基线倍数、绝对上下限阈值、启动预热帧与多原因抑制/恢复后 2 帧宽限窗口， 既能识别 60 FPS 环境下的突发卡顿，又能避免在低帧率设备或切窗恢复首帧产生误报。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `EmaHitchDetector(EmaHitchDetectorOptions? options)` | 使用可选配置初始化 EMA 自适应卡顿检测器。 |
| 属性 | `bool IsSuppressed { get; }` | 获取当前是否已进入至少一个激活的外部抑制原因（如失焦、暂停或切场）。 |
| 属性 | `double EmaFrameMs { get; }` | 获取当前帧耗时指数移动平均基线（毫秒）。 |
| 属性 | `int GraceFramesRemaining { get; }` | 获取当前剩余的恢复宽限抑制帧数。 |
| 属性 | `int ObservedFrames { get; }` | 获取累计观测到的有效样本帧数。 |
| 属性 | `long SevereHitchCount { get; }` | 获取累计检测到的严重卡顿次数。 |
| 属性 | `long TotalHitchCount { get; }` | 获取累计检测到的卡顿总次数。 |
| 方法 | `bool EvaluateFrame(double frameMs, out EmaHitchEvaluation evaluation)` | 评估单帧耗时是否构成自适应卡顿尖刺并更新 EMA 基线（稳态零托管堆分配）。 返回：判定为卡顿时返回 `true`。 |
| 方法 | `void Reset()` | 重置 EMA 基线、观测计数、宽限帧与累计卡顿计数（保留当前激活的外部抑制原因）。 |
| 方法 | `void Resume(string reason)` | 移除指定抑制原因；当所有抑制原因全部解除时自动挂载恢复宽限抑制帧（默认 2 帧）以屏蔽首帧时钟跳变。 |
| 方法 | `void Suppress(string reason)` | 压入一个卡顿检测抑制原因（如 `"focus_loss"` 或 `"pause"`）。 |
| 方法 | `void TriggerGraceFrames(int frames)` | 手动触发一段连续恢复宽限抑制帧（与现有剩余帧数取较大值）。 |

### `EmaHitchDetectorOptions` {#type-gframework-core-diagnostics-emahitchdetectoroptions}

`public sealed class EmaHitchDetectorOptions`

配置指数移动平均（EMA）自适应帧卡顿检测器的平滑因子、绝对/相对阈值、预热帧数与恢复宽限帧数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `EmaHitchDetectorOptions()` | — |
| 属性 | `double AbsoluteThresholdMs { get; set; }` | 获取或设置判定常规卡顿所需的最低绝对帧耗时阈值（毫秒，默认 `33.3` ms）。 |
| 属性 | `double EmaAlpha { get; set; }` | 获取或设置帧耗时 EMA 平滑系数 `alpha`（范围 `(0, 1]`，默认 `0.10`）。 |
| 属性 | `double EmaUpdateClampMs { get; set; }` | 获取或设置馈入 EMA 更新前的单帧最大夹取上限（毫秒，默认 `50.0` ms），防止极端长顿帧污染基线。 |
| 属性 | `double RelativeMultiplier { get; set; }` | 获取或设置相对 EMA 基线的倍数阈值（默认 `2.0`，即超过 `max(AbsoluteThresholdMs, Ema * RelativeMultiplier)` 触发卡顿）。 |
| 属性 | `double SevereThresholdMs { get; set; }` | 获取或设置严重卡顿绝对阈值（毫秒，默认 `50.0` ms；达到该值时无论当前 EMA 基线高低均触发卡顿）。 |
| 属性 | `int PostResumeSuppressionFrames { get; set; }` | 获取或设置焦点/暂停恢复后自动抑制卡顿判定的宽限帧数（默认 `2` 帧）。 |
| 属性 | `int WarmupFrames { get; set; }` | 获取或设置基线稳定所需的启动预热帧数（默认 `15` 帧，期间仅训练 EMA 不触发卡顿）。 |

### `EmaHitchEvaluation` {#type-gframework-core-diagnostics-emahitchevaluation}

`public readonly struct EmaHitchEvaluation`

`EmaHitchDetector.EvaluateFrame(double, ref EmaHitchEvaluation)` 输出的单帧卡顿判定结果（零托管堆分配）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `EmaHitchEvaluation(bool IsHitch, bool IsSevere, bool WasSuppressed, double FrameMs, double EmaBaselineMs, double EffectiveThresholdMs, double RatioToEma)` | `EmaHitchDetector.EvaluateFrame(double, ref EmaHitchEvaluation)` 输出的单帧卡顿判定结果（零托管堆分配）。 |
| 属性 | `bool IsHitch { get; init; }` | 本帧是否被判定为卡顿尖刺。 |
| 属性 | `bool IsSevere { get; init; }` | 本帧是否达到严重卡顿绝对阈值。 |
| 属性 | `bool WasSuppressed { get; init; }` | 本帧是否因激活抑制原因、恢复宽限期或预热期被抑制。 |
| 属性 | `double EffectiveThresholdMs { get; init; }` | 本次评估实际生效的卡顿阈值（毫秒）。 |
| 属性 | `double EmaBaselineMs { get; init; }` | 评估本帧前的 EMA 帧耗时基线（毫秒）。 |
| 属性 | `double FrameMs { get; init; }` | 本帧耗时（毫秒）。 |
| 属性 | `double RatioToEma { get; init; }` | 本帧耗时相对 EMA 基线的倍率。 |

### `ExclusiveScopeFrameSample` {#type-gframework-core-diagnostics-exclusivescopeframesample}

`public readonly struct ExclusiveScopeFrameSample`

单帧内某个细分性能作用域的零分配统计采样（同时包含包容耗时与扣除嵌套子作用域后的独占耗时）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ExclusiveScopeFrameSample(string Name, double InclusiveMs, double ExclusiveMs, int HitCount)` | 单帧内某个细分性能作用域的零分配统计采样（同时包含包容耗时与扣除嵌套子作用域后的独占耗时）。 |
| 属性 | `double ExclusiveMs { get; init; }` | 本帧扣除嵌套子作用域后的独占耗时（毫秒）。 |
| 属性 | `double InclusiveMs { get; init; }` | 本帧累计包容耗时（毫秒）。 |
| 属性 | `int HitCount { get; init; }` | 本帧内该作用域被进入的次数。 |
| 属性 | `string Name { get; init; }` | 作用域标识名称。 |

### `ExclusiveScopeToken` {#type-gframework-core-diagnostics-exclusivescopetoken}

`public readonly struct ExclusiveScopeToken`

零托管堆分配的独占耗时作用域值类型令牌，与 `ExclusiveScopeTracker` 配合在 `using` 块退出时自动扣除子作用域耗时并提交统计。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsActive { get; }` | 获取该令牌是否关联了有效活跃作用域。 |
| 属性 | `ExclusiveScopeToken Empty { get; }` | 获取无操作空令牌。 |
| 方法 | `void Dispose()` | 结束作用域并将包容与独占耗时刻度提交至所属 `ExclusiveScopeTracker`。 |

### `ExclusiveScopeTracker` {#type-gframework-core-diagnostics-exclusivescopetracker}

`public sealed class ExclusiveScopeTracker`

单线程热路径零稳态分配独占耗时作用域追踪器： 预分配固定槽位与嵌套栈，使用值类型 `ExclusiveScopeToken` 精确扣除嵌套子作用域耗时， 支持在卡顿帧即时提取前 K 个独占耗时最高的阶段（零托管堆分配）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ExclusiveScopeTracker(int initialSlotCapacity, int maxNestingDepth, Func<long>? timestampProvider)` | 初始化零分配独占耗时作用域追踪器。 |
| 属性 | `bool IsEnabled { get; set; }` | 获取或设置是否启用作用域计时（默认开启；关闭时 `ExclusiveScopeTracker.BeginScope(string)` 返回空令牌）。 |
| 属性 | `int CurrentDepth { get; }` | 获取当前活跃嵌套深度。 |
| 属性 | `int RegisteredScopeCount { get; }` | 获取当前已注册的唯一作用域槽位数。 |
| 方法 | `bool TryGetFrameSample(string scopeName, out ExclusiveScopeFrameSample sample)` | 尝试读取指定作用域在当前帧内的包容与独占耗时统计。 返回：命中且本帧存在采样返回 `true`。 |
| 方法 | `ExclusiveScopeToken BeginScope(string scopeName)` | 开启一个零稳态分配的独占耗时作用域（名称首次注册后稳态调用 0 字节堆分配）。 返回：配合 `using` 使用的值类型作用域令牌。 |
| 方法 | `int CopyTopExclusiveScopes(Span<ExclusiveScopeFrameSample> destination)` | 按独占耗时从高到低将本帧前 `destination.Length` 个活跃作用域无分配写入目标切片。 返回：实际写入的活跃作用域数量。 |
| 方法 | `void BeginFrame()` | 清空本帧全部作用域的当帧累计耗时与未释放残留栈帧，开启新一帧的零分配采样。 |

### `FrameTimeHistogram` {#type-gframework-core-diagnostics-frametimehistogram}

`public sealed class FrameTimeHistogram`

零稳态分配的 8 桶帧耗时直方图与滚动分位统计器（P50 / P95 / P99 / Max）。

> 线程安全契约：所有公开方法通过内部互斥锁保护，可在主帧循环记录并从诊断导出或 UI 线程安全抓取只读快照； `FrameTimeHistogram.Record(double)` 仅写入预分配数组，不产生托管堆分配。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FrameTimeHistogram(int percentileWindowSize)` | 使用指定分位统计滚动窗口容量初始化帧耗时直方图。 |
| 属性 | `long TotalFrames { get; }` | 获取已累计记录的总帧数。 |
| 方法 | `FrameHistogramSnapshot CaptureSnapshot()` | 捕获当前直方图与滚动分位统计的不可变快照。 返回：包含 8 桶计数与 P50/P95/P99/Max 的快照对象。 |
| 方法 | `void Record(double frameMs)` | 记录单帧耗时（毫秒），更新对应耗时桶计数、滚动分位窗口与历史峰值。 |
| 方法 | `void Reset()` | 清空全部统计桶、滚动窗口与峰值记录。 |
| 字段 | `static readonly IReadOnlyList<string> DefaultBucketLabels` | 8 个默认帧耗时统计桶的可读标签（单位：毫秒）。 |

### `HitchRingBuffer<TSample>` {#type-gframework-core-diagnostics-hitchringbuffer-1}

`public sealed class HitchRingBuffer<TSample>`

带单调递增序列号的有界环形卡顿样本缓冲区，支持增量水位切片查询与线程安全快照读取。

> 线程安全契约：所有公开方法通过内部互斥锁保护，可在主循环写入并在诊断导出线程并发抓取不可变副本； 达到容量上限后按 FIFO 覆盖最旧条目，同时保持 `HitchRingBuffer<T>.TotalRecordedCount` 与序列号单调递增。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HitchRingBuffer(int capacity)` | 使用指定容量初始化有界卡顿样本环形缓冲区。 |
| 属性 | `int Capacity { get; }` | 获取缓冲区可保留的最大样本条数。 |
| 属性 | `int Count { get; }` | 获取当前缓冲区内保留的样本条数（不超过 `HitchRingBuffer<T>.Capacity`）。 |
| 属性 | `long LatestSequence { get; }` | 获取最近一次写入样本分配的单调序列号；尚未记录时为 `0`。 |
| 属性 | `long TotalRecordedCount { get; }` | 获取自创建或清空以来累计写入的总样本数（等价于最新序列号）。 |
| 方法 | `long Record(TSample sample)` | 分配下一个单调序列号并写入给定卡顿样本。 返回：本次写入分配的单调递增序列号。 |
| 方法 | `TSample Record(Func<long, TSample> sampleFactory)` | 先分配单调递增序列号，再通过工厂委托构造携带该序列号的样本并写入缓冲区。 返回：写入后的样本实例。 |
| 方法 | `TSample[] GetSince(long sinceSequence)` | 按时间从旧到新返回序列号严格大于 `sinceSequence` 的新增样本副本。 返回：新增样本数组。 |
| 方法 | `TSample[] Snapshot()` | 按时间从旧到新返回当前缓冲区中保留的全部样本副本。 返回：按序列号升序排列的样本数组。 |
| 方法 | `void Clear(bool resetSequence)` | 清空当前缓冲内容（保留已分配的单调序列号语义以防与外部导出水位倒退）。 |

### `NamedLatencyTracker` {#type-gframework-core-diagnostics-namedlatencytracker}

`public sealed class NamedLatencyTracker`

通用命名低频关键操作耗时统计器（如存档导出、序列化写盘、关卡生成、字形预热）： 按名称维护累计次数、平均耗时、近期滚动窗口 P95 与历史峰值。

> 线程安全契约：所有公开方法均通过内部互斥锁保护，支持多线程并发记录与诊断快照采集； 首次注册某操作名称后，稳态 `NamedLatencyTracker.Record(string, double)` 与 `NamedLatencyTracker.BeginOperation(string)` 均不产生托管堆分配。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `NamedLatencyTracker(int windowSizePerOperation)` | 使用指定单操作 P95 滚动窗口容量初始化命名延迟追踪器。 |
| 方法 | `LatencyCounterSnapshot[] CaptureSnapshots()` | 采集所有已记录操作的不可变统计快照（按操作名称字典序排列）。 返回：按名称有序的统计快照数组。 |
| 方法 | `NamedLatencyTracker.LatencyOperationToken BeginOperation(string operationName)` | 开启一次带 `using` 自动计时的低频关键操作作用域。 返回：释放时自动提交耗时至当前追踪器的值类型令牌。 |
| 方法 | `void Record(string operationName, double elapsedMs)` | 直接记录指定操作的耗时（毫秒）。 |
| 方法 | `void Reset()` | 清空全部操作统计记录。 |

### `NamedLatencyTracker.LatencyOperationToken` {#type-gframework-core-diagnostics-namedlatencytracker-latencyoperationtoken}

`public readonly struct NamedLatencyTracker.LatencyOperationToken`

由 `NamedLatencyTracker.BeginOperation(string)` 返回的零分配计时令牌。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LatencyOperationToken(NamedLatencyTracker? tracker, string? operationName, long startTimestamp)` | 由 `NamedLatencyTracker.BeginOperation(string)` 返回的零分配计时令牌。 |
| 方法 | `void Dispose()` | 结束本次操作计时并将耗时提交至所属 `NamedLatencyTracker`。 |

### `RuntimePerformanceMonitor` {#type-gframework-core-diagnostics-runtimeperformancemonitor}

`public sealed class RuntimePerformanceMonitor`

零稳态分配运行时性能监控器与看门狗实现： 使用固定环形缓冲、预索引阶段槽位与冷却限流，在不触发告警的稳态帧循环中不产生托管堆分配。

> 线程安全契约：所有公开方法均可跨线程安全调用（内部通过互斥锁保护共享状态）； `RuntimePerformanceMonitor.RecordFrame(double)` 假定由主帧循环按帧顺序调用； `RuntimePerformanceMonitor.AlertRaised` 与可选 `ILogger` 日志输出均在释放内部锁后于触发 `RuntimePerformanceMonitor.RecordFrame(double)` 的调用线程上同步派发，避免订阅方回调造成死锁。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RuntimePerformanceMonitor(RuntimePerformanceOptions? options, ILogger? logger)` | 使用指定配置与可选标准日志器初始化运行时性能监控器。 |
| 属性 | `bool IsDetailedScopeSamplingActive { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsEnabled { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsSuppressed { get; }` | 继承自基类或接口文档。 |
| 属性 | `RuntimePerformanceOptions Options { get; }` | 继承自基类或接口文档。 |
| 方法 | `PerformanceScopeToken BeginScope(string scopeName)` | 继承自基类或接口文档。 |
| 方法 | `RuntimePerformanceSnapshot CaptureSnapshot()` | 继承自基类或接口文档。 |
| 方法 | `string FormatAlertLine(PerformanceAlert alert, RuntimePerformanceSnapshot snapshot)` | 将单条告警记录与当前快照指标格式化为单行结构化日志。 返回：单行结构化告警日志文本。 |
| 方法 | `string FormatSummary(RuntimePerformanceSnapshot snapshot)` | 将性能快照格式化为可读的多行文本摘要。 返回：格式化后的多行诊断文本。 |
| 方法 | `void Configure(Action<RuntimePerformanceOptions> configure)` | 继承自基类或接口文档。 |
| 方法 | `void EndScope(string scopeName, long startTimestamp)` | 继承自基类或接口文档。 |
| 方法 | `void RecordFrame(double frameDeltaSeconds)` | 继承自基类或接口文档。 |
| 方法 | `void RecordScope(string scopeName, long elapsedTimestampTicks)` | 继承自基类或接口文档。 |
| 方法 | `void Reset()` | 继承自基类或接口文档。 |
| 方法 | `void Resume(string reason)` | 继承自基类或接口文档。 |
| 方法 | `void SetGauge(string key, double value)` | 继承自基类或接口文档。 |
| 方法 | `void Suppress(string reason)` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<PerformanceAlertEventArgs>? AlertRaised` | 继承自基类或接口文档。 |

### `RuntimePerformanceMonitorTimingSink` {#type-gframework-core-diagnostics-runtimeperformancemonitortimingsink}

`public sealed class RuntimePerformanceMonitorTimingSink`

将纯模拟层的 `ISimulationTimingSink` 零分配桥接到 `IRuntimePerformanceMonitor`， 使纯 C# 领域逻辑的细分阶段耗时直接进入运行时性能快照与看门狗告警。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RuntimePerformanceMonitorTimingSink(IRuntimePerformanceMonitor monitor)` | 将纯模拟层的 `ISimulationTimingSink` 零分配桥接到 `IRuntimePerformanceMonitor`， 使纯 C# 领域逻辑的细分阶段耗时直接进入运行时性能快照与看门狗告警。 |
| 属性 | `bool IsActive { get; }` | 继承自基类或接口文档。 |
| 方法 | `SimulationTimingScope BeginScope(string scopeName)` | 继承自基类或接口文档。 |
| 方法 | `void RecordDuration(string scopeName, double milliseconds)` | 继承自基类或接口文档。 |
| 方法 | `void RecordElapsedTicks(string scopeName, long elapsedTimestampTicks)` | 继承自基类或接口文档。 |

### `RuntimePerformanceServiceCollectionExtensions` {#type-gframework-core-diagnostics-runtimeperformanceservicecollectionextensions}

`public static class RuntimePerformanceServiceCollectionExtensions`

运行时性能监控与诊断包写入器的标准依赖注入注册扩展。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IServiceCollection AddDiagnosticBundleWriter(IServiceCollection services)` | 向依赖注入容器注册单例 `IDiagnosticBundleWriter`。 返回：原始服务集合，便于链式调用。 |
| 方法 | `IServiceCollection AddRuntimePerformanceMonitor(IServiceCollection services, Action<RuntimePerformanceOptions>? configure)` | 向依赖注入容器注册单例 `IRuntimePerformanceMonitor`。 返回：原始服务集合，便于链式调用。 |

### `ZipDiagnosticBundleWriter` {#type-gframework-core-diagnostics-zipdiagnosticbundlewriter}

`public sealed class ZipDiagnosticBundleWriter`

基于标准 `ZipArchive` 的通用诊断包写入器： 校验相对路径防止目录穿越，并通过临时文件原子替换落盘。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ZipDiagnosticBundleWriter()` | — |
| 方法 | `long WriteZip(string outputPath, IEnumerable<DiagnosticBundleEntry> entries)` | 继承自基类或接口文档。 |
| 方法 | `long WriteZipWithBudget(string outputPath, IEnumerable<DiagnosticBundleEntry> entries, DiagnosticBundleBudgetOptions? budgetOptions)` | 按给定体积硬预算写入诊断压缩包：先在内存中压缩评估体积，超出预算时依次按配置移除低优先级前缀条目、 截断可裁剪条目尾部（必要时继续减半或移除可裁剪条目）；仅当最终体积严格不超过 `DiagnosticBundleBudgetOptions.MaxBundleBytes` 时才原子落盘，避免发布超限文件。 返回：最终生成的压缩包字节数。 |
| 方法 | `string NormalizeEntryPath(string entryPath)` | 校验并规范化压缩包内相对路径，拒绝空路径、绝对路径与目录穿越段。 返回：以正斜杠分隔的安全相对路径。 |

## `GFramework.Core.Events` {#ns-gframework-core-events}

### `EasyEvent` {#type-gframework-core-events-easyevent}

`public class EasyEvent`

简单事件类，用于注册、注销和触发无参事件回调

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `EasyEvent()` | — |
| 方法 | `IDisposable Register(Action onEvent)` | 注册事件回调函数 返回：用于注销事件的 unregister 对象 |
| 方法 | `void Trigger()` | 触发所有已注册的事件回调函数 |
| 方法 | `void UnRegister(Action onEvent)` | 注销已注册的事件回调函数 |

### `EasyEvents` {#type-gframework-core-events-easyevents}

`public class EasyEvents`

实例级事件管理器类，用于按事件类型注册、获取和管理强类型事件实例。 提供了类型安全的事件容器，支持泛型事件的按需创建与检索。 线程安全：所有公共方法均为线程安全。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `EasyEvents()` | — |
| 方法 | `T GetEvent<T>()` | 获取指定类型的事件实例 返回：指定类型的事件实例，如果不存在则返回默认值 |
| 方法 | `T GetOrAddEvent<T>()` | 获取指定类型的事件实例，如果不存在则创建并添加到事件字典中 返回：指定类型的事件实例 |
| 方法 | `void AddEvent<T>()` | 添加指定类型的事件到事件字典中 |

### `Event<T, TK>` {#type-gframework-core-events-event-2}

`public class Event<T, TK>`

支持两个泛型参数 `T` 和 `TK` 的事件类。 提供事件注册、注销和触发功能。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `Event()` | — |
| 方法 | `IDisposable Register(Action<T, TK> onEvent)` | 注册一个接受两个参数的事件监听器，并返回可用于取消注册的对象。 返回：`IDisposable` 对象，用于稍后注销该事件监听器。 |
| 方法 | `int GetListenerCount()` | 获取当前已注册的监听器数量。 返回：监听器数量。 |
| 方法 | `void Trigger(T t, TK k)` | 触发所有已注册的事件处理程序，并传递参数 `t` 和 `k`。 |
| 方法 | `void UnRegister(Action<T, TK> onEvent)` | 取消指定的双参数事件监听器。 |

### `Event<T>` {#type-gframework-core-events-event-1}

`public class Event<T>`

泛型事件类，支持一个泛型参数 `T` 的事件注册、注销与触发。 实现了 `IEvent` 接口以提供统一的事件操作接口。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `Event()` | — |
| 方法 | `IDisposable Register(Action<T> onEvent)` | 注册一个事件监听器，并返回可用于取消注册的对象。 返回：`IDisposable` 对象，用于稍后注销该事件监听器。 |
| 方法 | `int GetListenerCount()` | 获取当前已注册的监听器数量。 返回：监听器数量。 |
| 方法 | `void Trigger(T t)` | 触发所有已注册的事件处理程序，并传递参数 `t`。 |
| 方法 | `void UnRegister(Action<T> onEvent)` | 取消指定的事件监听器。 |

### `EventBus` {#type-gframework-core-events-eventbus}

`public sealed class EventBus`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `EventBus(bool enableStatistics)` | — |
| 属性 | `IEventStatistics? Statistics { get; }` | — |
| 方法 | `IDisposable Subscribe<T>(Action<T> handler, int priority)` | 继承自基类或接口文档。 |
| 方法 | `IDisposable SubscribeWithContext<T>(Action<EventContext<T>> handler, int priority)` | 继承自基类或接口文档。 |
| 方法 | `void Publish<T>(T value, EventPropagation propagation)` | 继承自基类或接口文档。 |

### `EventListenerScope<TEvent>` {#type-gframework-core-events-eventlistenerscope-1}

`public sealed class EventListenerScope<TEvent>`

事件监听器作用域，用于监听特定类型的事件并在触发时提供事件数据

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `EventListenerScope(IEventBus eventBus)` | 初始化事件监听器作用域的新实例 |
| 属性 | `bool IsTriggered { get; }` | 获取事件是否已被触发 |
| 属性 | `TEvent? EventData { get; }` | 获取接收到的事件数据 |
| 方法 | `void Dispose()` | 释放资源，取消事件监听器的注册 |

### `EventStatistics` {#type-gframework-core-events-eventstatistics}

`public sealed class EventStatistics`

事件统计信息实现类 线程安全：使用 Interlocked 操作确保计数器的原子性

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `EventStatistics()` | — |
| 属性 | `int ActiveEventTypes { get; }` | 继承自基类或接口文档。 |
| 属性 | `int ActiveListeners { get; }` | 继承自基类或接口文档。 |
| 属性 | `long TotalFailed { get; }` | 继承自基类或接口文档。 |
| 属性 | `long TotalHandled { get; }` | 继承自基类或接口文档。 |
| 属性 | `long TotalPublished { get; }` | 继承自基类或接口文档。 |
| 方法 | `int GetListenerCount(string eventType)` | 继承自基类或接口文档。 |
| 方法 | `long GetPublishCount(string eventType)` | 继承自基类或接口文档。 |
| 方法 | `string GenerateReport()` | 继承自基类或接口文档。 |
| 方法 | `void RecordFailure()` | 记录事件处理失败 |
| 方法 | `void RecordHandle()` | 记录事件处理 |
| 方法 | `void RecordPublish(string eventType)` | 记录事件发布 |
| 方法 | `void Reset()` | 继承自基类或接口文档。 |
| 方法 | `void UpdateListenerCount(string eventType, int count)` | 更新事件类型的监听器数量 |

### `FilterableEvent<T>` {#type-gframework-core-events-filterableevent-1}

`public sealed class FilterableEvent<T>`

支持过滤器和统计的泛型事件类 线程安全：使用锁保护监听器列表和过滤器列表的修改

> 构造函数

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FilterableEvent(EventStatistics? statistics)` | 支持过滤器和统计的泛型事件类 线程安全：使用锁保护监听器列表和过滤器列表的修改 |
| 方法 | `IDisposable Register(Action<T> onEvent)` | 注册事件监听器 返回：反注册接口 |
| 方法 | `int GetListenerCount()` | 获取当前监听器数量 |
| 方法 | `void AddFilter(IEventFilter<T> filter)` | 添加事件过滤器 |
| 方法 | `void ClearFilters()` | 清除所有过滤器 |
| 方法 | `void RemoveFilter(IEventFilter<T> filter)` | 移除事件过滤器 |
| 方法 | `void Trigger(T data)` | 触发事件 |
| 方法 | `void UnRegister(Action<T> onEvent)` | 注销事件监听器 |

### `ObserverNotification` {#type-gframework-core-events-observernotification}

`public static class ObserverNotification`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void Notify<T>(Action<T>? observers, T value, ILogger? logger, Action<Exception>? reportError)` | — |
| 方法 | `void Notify<TEventArgs>(EventHandler<TEventArgs>? observers, object sender, TEventArgs args, ILogger? logger, Action<Exception>? reportError)` | — |

### `OrEvent` {#type-gframework-core-events-orevent}

`public sealed class OrEvent`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `OrEvent()` | — |
| 方法 | `IDisposable Register(Action onEvent)` | 继承自基类或接口文档。 |
| 方法 | `OrEvent Or(IEvent source)` | — |
| 方法 | `void Dispose()` | — |
| 方法 | `void UnRegister(Action onEvent)` | — |

### `PriorityEvent<T>` {#type-gframework-core-events-priorityevent-1}

`public sealed class PriorityEvent<T>`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PriorityEvent()` | — |
| 方法 | `IDisposable Register(Action<T> onEvent, int priority)` | — |
| 方法 | `IDisposable RegisterWithContext(Action<EventContext<T>> onEvent, int priority)` | — |
| 方法 | `int GetListenerCount()` | — |
| 方法 | `void Trigger(T value, EventPropagation propagation)` | — |
| 方法 | `void UnRegister(Action<T> onEvent)` | — |
| 方法 | `void UnRegisterContext(Action<EventContext<T>> onEvent)` | — |

### `Subscription` {#type-gframework-core-events-subscription}

`public sealed class Subscription`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `Subscription(Action unsubscribe)` | — |
| 方法 | `void Dispose()` | — |

### `SubscriptionScope` {#type-gframework-core-events-subscriptionscope}

`public sealed class SubscriptionScope`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SubscriptionScope()` | — |
| 方法 | `void Add(IDisposable subscription)` | — |
| 方法 | `void Dispose()` | — |

### `WeakEvent<T>` {#type-gframework-core-events-weakevent-1}

`public sealed class WeakEvent<T>`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WeakEvent(EventStatistics? statistics)` | — |
| 属性 | `EventStatistics? Statistics { get; }` | — |
| 方法 | `IDisposable Register(Action<T> handler)` | — |
| 方法 | `void Cleanup()` | — |
| 方法 | `void Trigger(T value)` | — |
| 方法 | `void UnRegister(Action<T> handler)` | — |

## `GFramework.Core.Events.Filters` {#ns-gframework-core-events-filters}

### `PredicateEventFilter<T>` {#type-gframework-core-events-filters-predicateeventfilter-1}

`public sealed class PredicateEventFilter<T>`

基于谓词的事件过滤器 允许使用自定义条件函数来过滤事件

> 构造函数

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PredicateEventFilter(Func<T, bool> predicate)` | 基于谓词的事件过滤器 允许使用自定义条件函数来过滤事件 |
| 方法 | `bool ShouldFilter(T eventData)` | 继承自基类或接口文档。 |

### `SamplingEventFilter<T>` {#type-gframework-core-events-filters-samplingeventfilter-1}

`public sealed class SamplingEventFilter<T>`

采样事件过滤器 按照指定的采样率过滤事件，用于限制高频事件的处理

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SamplingEventFilter(double samplingRate)` | 构造函数 |
| 方法 | `bool ShouldFilter(T eventData)` | 继承自基类或接口文档。 |

## `GFramework.Core.Extensions` {#ns-gframework-core-extensions}

### `ArrayExtensions` {#type-gframework-core-extensions-arrayextensions}

`public static class ArrayExtensions`

数组扩展方法类，提供二维数组的边界检查等实用功能。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool IsInBounds<T>(T[,] array, int x, int y)` | 检查二维数组的给定坐标是否在有效边界内。 返回：如果坐标在数组边界内则返回 true；否则返回 false。 |
| 方法 | `bool TryGet<T>(T[,] array, int x, int y, out T value)` | 尝试获取二维数组指定位置的元素。 返回：如果成功获取元素则返回 true；否则返回 false。 |
| 方法 | `IEnumerable<ValueTuple<int, int, T>> Enumerate<T>(T[,] array)` | 枚举二维数组中的所有元素及其坐标。 返回：依次返回每个元素的坐标和值的元组。 |
| 方法 | `IEnumerable<ValueTuple<int, int>> GetNeighbors4<T>(T[,] array, int x, int y)` | 获取二维数组中某个位置的四个方向邻居坐标（上、下、左、右）。 返回：按顺序返回所有在边界内的邻居坐标。 |
| 方法 | `IEnumerable<ValueTuple<int, int>> GetNeighbors8<T>(T[,] array, int x, int y)` | 获取二维数组中某个位置的八个方向邻居坐标（包括对角线）。 返回：按顺序返回所有在边界内的邻居坐标（不包括中心位置）。 |
| 方法 | `int Height<T>(T[,] array)` | 获取二维数组的高度（第二维长度）。 返回：数组的第二维长度。 |
| 方法 | `int Width<T>(T[,] array)` | 获取二维数组的宽度（第一维长度）。 返回：数组的第一维长度。 |
| 方法 | `T GetOr<T>(T[,] array, int x, int y, T fallback)` | 获取二维数组指定位置的元素，如果越界则返回指定的回退值。 返回：如果在边界内返回该位置的元素；否则返回指定的回退值。 |
| 方法 | `T? GetOrDefault<T>(T[,] array, int x, int y)` | 获取二维数组指定位置的元素，如果越界则返回默认值。 返回：如果在边界内返回该位置的元素；否则返回类型的默认值。 |

### `ArrayPoolExtensions` {#type-gframework-core-extensions-arraypoolextensions}

`public static class ArrayPoolExtensions`

ArrayPool 扩展方法，提供更便捷的数组池操作

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ArrayPoolExtensions.ScopedArray<T> GetScoped<T>(ArrayPool<T> pool, int minimumLength, bool clearOnReturn)` | 获取一个作用域数组，使用完后自动归还 返回：可自动释放的数组包装器 |
| 方法 | `T[] RentArray<T>(ArrayPool<T> pool, int minimumLength)` | 从数组池中租用数组 返回：租用的数组 |
| 方法 | `void ReturnArray<T>(ArrayPool<T> pool, T[] array, bool clearArray)` | 将数组归还到数组池 |

### `ArrayPoolExtensions.ScopedArray<T>` {#type-gframework-core-extensions-arraypoolextensions-scopedarray-1}

`public ref struct ArrayPoolExtensions.ScopedArray<T>`

可自动释放的数组包装器

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `int Length { get; }` | 获取数组的长度 |
| 属性 | `ref T this[int index] { get; }` | 获取数组指定索引处的引用 返回：指定索引处元素的引用 |
| 属性 | `T[] Array { get; }` | 获取租用的数组 |
| 方法 | `Span<T> AsSpan()` | 获取数组的 Span 视图 返回：数组的 Span |
| 方法 | `Span<T> AsSpan(int start, int length)` | 获取数组指定范围的 Span 视图 返回：数组指定范围的 Span |
| 方法 | `void Dispose()` | 释放数组并归还到池中 |

### `AsyncExtensions` {#type-gframework-core-extensions-asyncextensions}

`public static class AsyncExtensions`

异步扩展方法

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task WithTimeoutAsync(Func<CancellationToken, Task> taskFactory, TimeSpan timeout, CancellationToken cancellationToken)` | 为任务添加超时限制（无返回值版本） |
| 方法 | `Task<T> WithFallbackAsync<T>(Task<T> task, Func<Exception, T> fallback)` | 为任务添加失败回退机制。 取消异常（`OperationCanceledException`）会直接向上传播，不会交由回退函数吞掉。 返回：任务结果或回退值 |
| 方法 | `Task<T> WithFallbackAsync<T>(Task<T> task, Func<Exception, T> fallback, CancellationToken cancellationToken)` | 为任务添加带取消感知的失败回退机制。 当任务本身被取消或等待期间 `cancellationToken` 被取消时传播 `OperationCanceledException`； 若传入任务在调用时已处于失败完成状态且 `cancellationToken` 已取消，则跳过回退并保留原任务异常。 返回：任务结果或回退值 |
| 方法 | `Task<T> WithTimeoutAsync<T>(Func<CancellationToken, Task<T>> taskFactory, TimeSpan timeout, CancellationToken cancellationToken)` | 为任务添加超时限制 返回：任务结果 |

### `CollectionExtensions` {#type-gframework-core-extensions-collectionextensions}

`public static class CollectionExtensions`

集合扩展方法

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool IsNullOrEmpty<T>(IEnumerable<T>? source)` | 检查集合是否为 null 或空 返回：如果集合为 null 或不包含任何元素，则返回 true；否则返回 false |
| 方法 | `Dictionary<TKey, TValue> ToDictionarySafe<T, TKey, TValue>(IEnumerable<T> source, Func<T, TKey> keySelector, Func<T, TValue> valueSelector)` | 将集合转换为字典，如果存在重复键则使用最后一个值 返回：转换后的字典 |
| 方法 | `IEnumerable<T> WhereNotNull<T>(IEnumerable<T?> source)` | 过滤掉集合中的 null 元素 返回：不包含 null 元素的集合 |
| 方法 | `void ForEach<T>(IEnumerable<T> source, Action<T> action)` | 对集合中的每个元素执行指定操作 |

### `GuardExtensions` {#type-gframework-core-extensions-guardextensions}

`public static class GuardExtensions`

参数验证扩展方法（Guard 模式）

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IEnumerable<T> ThrowIfEmpty<T>(IEnumerable<T>? source, string? paramName)` | 如果集合为空则抛出 ArgumentException 返回：非空集合 |
| 方法 | `string ThrowIfNullOrEmpty(string? value, string? paramName)` | 如果字符串为 null 或空则抛出 ArgumentException 返回：非空字符串 |
| 方法 | `string ThrowIfNullOrWhiteSpace(string? value, string? paramName)` | 如果字符串为 null、空或仅包含空白字符则抛出 ArgumentException 返回：非空白字符串 |
| 方法 | `T ThrowIfNull<T>(T? value, string? paramName)` | 如果值为 null 则抛出 ArgumentNullException 返回：非 null 的值 |

### `NumericDisplayExtensions` {#type-gframework-core-extensions-numericdisplayextensions}

`public static class NumericDisplayExtensions`

数值显示扩展方法。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `string ToCompactString<T>(T value, int maxDecimalPlaces, IFormatProvider? formatProvider)` | 使用默认紧凑风格将数值格式化为展示字符串。 |
| 方法 | `string ToDisplayString<T>(T value, NumericFormatOptions? options)` | 按指定选项将数值格式化为展示字符串。 |

### `NumericExtensions` {#type-gframework-core-extensions-numericextensions}

`public static class NumericExtensions`

数值扩展方法

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool Between<T>(T value, T min, T max, bool inclusive)` | 检查值是否在指定范围内 返回：如果值在范围内则返回 true，否则返回 false |
| 方法 | `float InverseLerp(float value, float from, float to)` | 计算值在两个值之间的插值参数 返回：插值参数（通常在 0 到 1 之间） |
| 方法 | `float Lerp(float from, float to, float t)` | 在两个值之间进行线性插值 返回：插值结果 |

### `ObjectExtensions` {#type-gframework-core-extensions-objectextensions}

`public static class ObjectExtensions`

提供基于运行时类型判断的对象扩展方法， 用于简化类型分支、链式调用和架构分派逻辑。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool IfType<T>(object obj, Action<T> action)` | 当对象是指定类型 `T` 时，执行给定的操作。 返回：如果类型匹配并执行了操作则返回 true，否则返回 false |
| 方法 | `bool IfType<T>(object obj, Func<T, bool> predicate, Action<T> action)` | 当对象是指定类型 `T` 且满足给定条件时， 执行指定操作。 返回：如果类型和条件均匹配并执行了操作则返回 true，否则返回 false |
| 方法 | `T? As<T>(object obj)` | 尝试将对象转换为指定的引用类型 `T`。 返回：如果类型匹配则返回转换后的对象，否则返回 `null` |
| 方法 | `TResult? IfType<T, TResult>(object obj, Func<T, TResult> func)` | 当对象是指定类型 `T` 时， 使用给定函数计算并返回结果；否则返回默认值。 返回：类型匹配时返回函数计算结果，否则返回 `default` |
| 方法 | `void IfType<T>(object obj, Action<T> whenMatch, Action<object>? whenNotMatch)` | 根据对象是否为指定类型 `T`， 分别执行匹配或不匹配的操作。 |
| 方法 | `void SwitchType(object obj, params ValueTuple<Type, Action<object>>[] handlers)` | 根据对象的运行时类型，依次匹配并执行对应的处理逻辑， 只会执行第一个匹配成功的处理器。 |

### `OrEventExtensions` {#type-gframework-core-extensions-oreventextensions}

`public static class OrEventExtensions`

提供Or事件扩展方法的静态类

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `OrEvent Or(IEvent self, IEvent e)` | 创建一个OrEvent实例，将当前事件与指定事件进行逻辑或运算组合 返回：返回一个新的OrEvent实例，表示两个事件的或运算结果 |

### `SpanExtensions` {#type-gframework-core-extensions-spanextensions}

`public static class SpanExtensions`

Span 和 ReadOnlySpan 扩展方法，提供零分配的高性能操作

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool TryParseValue<T>(ReadOnlySpan<char> span, out T? result)` | 尝试将字符 span 解析为指定类型 返回：如果解析成功返回 true，否则返回 false |
| 方法 | `int CountOccurrences<T>(ReadOnlySpan<T> span, T value)` | 计算 span 中指定值出现的次数 返回：值出现的次数 |

### `StoreEventBusExtensions` {#type-gframework-core-extensions-storeeventbusextensions}

`public static class StoreEventBusExtensions`

为 Store 提供到 EventBus 的兼容桥接扩展。 该扩展面向旧模块渐进迁移场景，使现有事件消费者可以继续观察 Store 的 action 分发和状态变化。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IDisposable BridgeDispatchesToEventBus<TState>(Store<TState> store, IEventBus eventBus)` | 将 Store 的每次已提交 dispatch 结果桥接到 EventBus。 事件严格在 Store 状态与历史提交完成并释放内部锁之后发布， 因此订阅者读取到的始终是已提交状态且可安全触发后续分发；即使某次分发未改变状态也会发布对应事件， 而中间件或 reducer 抛出异常导致未提交的分发不会发布事件。 返回：用于移除 dispatch 桥接的句柄。 |
| 方法 | `IDisposable BridgeStateChangesToEventBus<TState>(IReadonlyStore<TState> store, IEventBus eventBus)` | 将 Store 的状态变化桥接到 EventBus。 该桥接复用 Store 的订阅通知语义，严格在状态提交并释放内部锁之后发布事件，且只会在状态真正变化时发布。 返回：用于移除状态变化桥接的句柄。 |
| 方法 | `IDisposable BridgeToEventBus<TState>(Store<TState> store, IEventBus eventBus, bool publishDispatches, bool publishStateChanges)` | 将 Store 的 dispatch 和状态变化同时桥接到 EventBus。 dispatch 事件会逐次发布；状态变化事件会复用 Store 自身的通知折叠语义，因此批处理中只发布最终状态。 返回：用于拆除桥接的句柄。 |

### `StoreExtensions` {#type-gframework-core-extensions-storeextensions}

`public static class StoreExtensions`

为 Store 提供选择器和 BindableProperty 风格桥接扩展。 这些扩展用于在集中式状态容器和现有 Property/UI 生态之间建立最小侵入的互操作层。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IReadonlyBindableProperty<TSelected> ToBindableProperty<TState, TSelected>(IReadonlyStore<TState> store, Func<TState, TSelected> selector, IEqualityComparer<TSelected>? comparer)` | 将 Store 中选中的局部状态桥接为 IReadonlyBindableProperty 风格接口。 返回：只读绑定属性视图。 |
| 方法 | `StoreSelection<TState, TSelected> Select<TState, TSelected>(IReadonlyStore<TState> store, Func<TState, TSelected> selector)` | 从 Store 中选择一个局部状态视图。 返回：可用于订阅局部状态变化的只读绑定视图。 |
| 方法 | `StoreSelection<TState, TSelected> Select<TState, TSelected>(IReadonlyStore<TState> store, Func<TState, TSelected> selector, IEqualityComparer<TSelected>? comparer)` | 从 Store 中选择一个局部状态视图，并指定局部状态比较器。 返回：可用于订阅局部状态变化的只读绑定视图。 |
| 方法 | `StoreSelection<TState, TSelected> Select<TState, TSelected>(IReadonlyStore<TState> store, IStateSelector<TState, TSelected> selector, IEqualityComparer<TSelected>? comparer)` | 使用显式选择器对象从 Store 中选择一个局部状态视图。 返回：可用于订阅局部状态变化的只读绑定视图。 |

### `StringExtensions` {#type-gframework-core-extensions-stringextensions}

`public static class StringExtensions`

字符串扩展方法

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `string Join(IEnumerable<string> values, string separator)` | 使用指定的分隔符连接字符串集合 返回：连接后的字符串 |
| 方法 | `string Truncate(string str, int maxLength, string suffix)` | 截断字符串到指定的最大长度，并可选地添加后缀 返回：截断后的字符串 |
| 方法 | `string? NullIfEmpty(string? str)` | 如果字符串为空，则返回 null；否则返回原字符串 返回：如果字符串为空则返回 null，否则返回原字符串 |

## `GFramework.Core.Functional` {#ns-gframework-core-functional}

### `Option<T>` {#type-gframework-core-functional-option-1}

`public readonly struct Option<T>`

表示可能存在或不存在的值，用于替代 null 引用的函数式编程类型

> `Option<T>` 只表示两种显式状态：通过 `Option<T>.Some(T)` 创建的有值状态，以及 `Option<T>.None` 表示的无值状态；调用方不应把 `Option<T>.None` 当作 `null` 的别名。
> `Option<T>.Some(T)` 会拒绝 `null`，因此引用类型和可空引用类型参数都必须包装真实值；访问方应优先通过 `Option<T>.IsSome`、`Option<T>.IsNone`、模式匹配或 `Match`/`Map` 等函数式 API 消费结果，而不是假设默认值 与无值状态等价。
> 该结构体是不可变值类型；一旦创建，其状态与内部值不会再改变。但在 `Option<T>.IsNone` 为 `true` 时， 调用需要真实值的方法仍应遵守各成员自身的契约与异常说明。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsNone { get; }` | 判断是否无值 |
| 属性 | `bool IsSome { get; }` | 判断是否有值 |
| 属性 | `Option<T> None { get; }` | 表示无值的 Option |
| 方法 | `bool Equals(object? obj)` | 判断与对象是否相等 |
| 方法 | `bool Equals(Option<T> other)` | 判断两个 Option 是否相等 |
| 方法 | `bool operator !=(Option<T> left, Option<T> right)` | 不等运算符 |
| 方法 | `bool operator ==(Option<T> left, Option<T> right)` | 相等运算符 |
| 方法 | `IEnumerable<T> ToEnumerable()` | 转换为可枚举集合（有值时包含一个元素，无值时为空集合） 返回：可枚举集合 |
| 方法 | `implicit operator Option<T>(T value)` | 从值隐式转换为 Option |
| 方法 | `int GetHashCode()` | 获取哈希码 |
| 方法 | `Option<T> Filter(Func<T, bool> predicate)` | 根据条件过滤值，不满足条件则返回 None 返回：满足条件的 Option 或 None |
| 方法 | `Option<T> Some(T value)` | 创建包含值的 Option 返回：包含值的 Option |
| 方法 | `Option<TResult> Bind<TResult>(Func<T, Option<TResult>> binder)` | 单子绑定操作，将 Option 链式转换 返回：绑定后的 Option |
| 方法 | `Option<TResult> Map<TResult>(Func<T, TResult> mapper)` | 映射值到新类型，如果无值则返回 None 返回：映射后的 Option |
| 方法 | `Result<T> ToResult(string errorMessage)` | 转换为 Result 类型 返回：Result 类型 |
| 方法 | `string ToString()` | 获取字符串表示 |
| 方法 | `T GetOrElse(Func<T> factory)` | 获取值，如果无值则通过工厂函数生成默认值 返回：Option 中的值或工厂函数生成的值 |
| 方法 | `T GetOrElse(T defaultValue)` | 获取值，如果无值则返回默认值 返回：Option 中的值或默认值 |
| 方法 | `TResult Match<TResult>(Func<T, TResult> some, Func<TResult> none)` | 模式匹配，根据是否有值执行不同的函数 返回：匹配结果 |
| 方法 | `void Match(Action<T> some, Action none)` | 模式匹配（副作用版本），根据是否有值执行不同的操作 |

### `Result` {#type-gframework-core-functional-result}

`public readonly struct Result`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsFailure { get; }` | — |
| 属性 | `bool IsSuccess { get; }` | — |
| 属性 | `Exception Error { get; }` | — |
| 方法 | `bool Equals(object? obj)` | 继承自基类或接口文档。 |
| 方法 | `bool Equals(Result other)` | — |
| 方法 | `bool operator !=(Result left, Result right)` | — |
| 方法 | `bool operator ==(Result left, Result right)` | — |
| 方法 | `int GetHashCode()` | 继承自基类或接口文档。 |
| 方法 | `Result Failure(Exception error)` | — |
| 方法 | `Result Failure(string message)` | — |
| 方法 | `Result Success()` | — |
| 方法 | `Result Try(Action action)` | — |
| 方法 | `Result<T> Bind<T>(Func<Result<T>> binder)` | — |
| 方法 | `Result<T> Map<T>(Func<T> mapper)` | — |
| 方法 | `Result<T> ToResult<T>(T value)` | — |
| 方法 | `string ToString()` | 继承自基类或接口文档。 |
| 方法 | `Task<Result> TryAsync(Func<Task> action)` | — |
| 方法 | `TResult Match<TResult>(Func<TResult> onSuccess, Func<Exception, TResult> onFailure)` | — |

### `Result<T>` {#type-gframework-core-functional-result-1}

`public readonly struct Result<T>`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsFailure { get; }` | — |
| 属性 | `bool IsSuccess { get; }` | — |
| 属性 | `Exception Error { get; }` | — |
| 方法 | `bool Equals(object? obj)` | 继承自基类或接口文档。 |
| 方法 | `bool Equals(Result<T> other)` | — |
| 方法 | `bool operator !=(Result<T> left, Result<T> right)` | — |
| 方法 | `bool operator ==(Result<T> left, Result<T> right)` | — |
| 方法 | `implicit operator Result<T>(T value)` | — |
| 方法 | `int GetHashCode()` | 继承自基类或接口文档。 |
| 方法 | `Result<T> Failure(Exception error)` | — |
| 方法 | `Result<T> Failure(string message)` | — |
| 方法 | `Result<T> Success(T value)` | — |
| 方法 | `Result<T> Try(Func<T> function)` | — |
| 方法 | `Result<TResult> Bind<TResult>(Func<T, Result<TResult>> binder)` | — |
| 方法 | `Result<TResult> Map<TResult>(Func<T, TResult> mapper)` | — |
| 方法 | `string ToString()` | 继承自基类或接口文档。 |
| 方法 | `T IfFail(Func<Exception, T> fallback)` | — |
| 方法 | `T IfFail(T defaultValue)` | — |
| 方法 | `Task<Result<T>> TryAsync(Func<Task<T>> function)` | — |
| 方法 | `Task<Result<TResult>> BindAsync<TResult>(Func<T, Task<Result<TResult>>> binder)` | — |
| 方法 | `Task<Result<TResult>> MapAsync<TResult>(Func<T, Task<TResult>> mapper)` | — |
| 方法 | `TResult Match<TResult>(Func<T, TResult> succ, Func<Exception, TResult> fail)` | — |
| 方法 | `void IfFail(Action<Exception> action)` | — |
| 方法 | `void IfSucc(Action<T> action)` | — |
| 方法 | `void Match(Action<T> succ, Action<Exception> fail)` | — |

### `ResultExtensions` {#type-gframework-core-functional-resultextensions}

`public static class ResultExtensions`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Result<List<T>> Combine<T>(IEnumerable<Result<T>> results)` | — |
| 方法 | `Result<T> Ensure<T>(Result<T> result, Func<T, bool> predicate, Func<T, Exception> exceptionFactory)` | — |
| 方法 | `Result<T> Ensure<T>(Result<T> result, Func<T, bool> predicate, string errorMessage)` | — |
| 方法 | `Result<T> OnFailure<T>(Result<T> result, Action<Exception> action)` | — |
| 方法 | `Result<T> OnSuccess<T>(Result<T> result, Action<T> action)` | — |
| 方法 | `Result<T> ToResult<T>(T? value, string errorMessage)` | — |
| 方法 | `Result<T> ToResult<T>(T? value, string errorMessage)` | — |
| 方法 | `T? ToNullable<T>(Result<T> result)` | — |

## `GFramework.Core.Functional.Async` {#ns-gframework-core-functional-async}

### `AsyncFunctionalExtensions` {#type-gframework-core-functional-async-asyncfunctionalextensions}

`public static class AsyncFunctionalExtensions`

异步函数式编程扩展方法

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task<Result<T>> TryAsync<T>(Func<Task<T>> func)` | 安全执行异步操作，将异常包装为 Result 类型 返回：包含结果或异常的 Result 对象 |
| 方法 | `Task<T> WithRetryAsync<T>(Func<Task<T>> taskFactory, int maxRetries, TimeSpan delay, Func<Exception, bool>? shouldRetry, bool throwOriginal)` | 为任务工厂添加重试机制 返回：任务结果 |

## `GFramework.Core.Functional.Control` {#ns-gframework-core-functional-control}

### `ControlExtensions` {#type-gframework-core-functional-control-controlextensions}

`public static class ControlExtensions`

控制流扩展方法类，提供函数式编程风格的控制结构

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `TResult Retry<TResult>(Func<TResult> func, int maxRetries, int delayMilliseconds)` | Retry：同步重试机制，失败时重试指定次数 返回：函数执行结果 |
| 方法 | `TSource RepeatUntil<TSource>(TSource value, Func<TSource, TSource> func, Func<TSource, bool> predicate, int maxIterations)` | RepeatUntil：重复执行函数直到条件满足 返回：满足条件时的值 |
| 方法 | `TSource When<TSource>(TSource value, Func<TSource, bool> predicate, Action<TSource> action)` | When：条件执行，满足条件时执行操作并返回原值 返回：原始值 |
| 方法 | `TSource? TakeIf<TSource>(TSource value, Func<TSource, bool> predicate)` | TakeIf：条件返回值或null 返回：条件为真时返回原值，否则返回null |
| 方法 | `TSource? TakeIfValue<TSource>(TSource value, Func<TSource, bool> predicate)` | TakeIfValue：值类型版本的 TakeIf，返回 Nullable 返回：条件为真时返回原值，否则返回 null |
| 方法 | `TSource? TakeUnless<TSource>(TSource value, Func<TSource, bool> predicate)` | TakeUnless：条件相反的TakeIf 返回：条件为假时返回原值，否则返回null |
| 方法 | `TSource? TakeUnlessValue<TSource>(TSource value, Func<TSource, bool> predicate)` | TakeUnlessValue：值类型版本的 TakeUnless，返回 Nullable 返回：条件为假时返回原值，否则返回 null |

## `GFramework.Core.Functional.Functions` {#ns-gframework-core-functional-functions}

### `FunctionExtensions` {#type-gframework-core-functional-functions-functionextensions}

`public static class FunctionExtensions`

函数式编程扩展方法集合，提供柯里化、偏函数应用、重复执行、安全执行和缓存等功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Func<T, TResult> AndThen<T, TIntermediate, TResult>(Func<T, TIntermediate> f, Func<TIntermediate, TResult> g)` | AndThen：函数链式调用，返回 g(f(x)) 数学表示：(f &gt;&gt; g)(x) = g(f(x)) 返回：链式调用后的函数 |
| 方法 | `Func<T, TResult> Compose<T, TIntermediate, TResult>(Func<TIntermediate, TResult> f, Func<T, TIntermediate> g)` | Compose：函数组合，返回 f(g(x)) 数学表示：(f ∘ g)(x) = f(g(x)) 返回：组合后的函数 |
| 方法 | `Func<T1, Func<T2, Func<T3, TResult>>> Curry<T1, T2, T3, TResult>(Func<T1, T2, T3, TResult> func)` | Curry：将三参数函数柯里化为嵌套的单参数函数 返回：柯里化后的函数 |
| 方法 | `Func<T1, Func<T2, TResult>> Curry<T1, T2, TResult>(Func<T1, T2, TResult> func)` | Curry：将二参数函数柯里化为嵌套的单参数函数 返回：柯里化后的函数 |
| 方法 | `Func<T1, T2, TResult> Uncurry<T1, T2, TResult>(Func<T1, Func<T2, TResult>> func)` | Uncurry：将柯里化的函数还原为多参数函数 返回：还原后的多参数函数 |
| 方法 | `Func<T2, TResult> Partial<T1, T2, TResult>(Func<T1, T2, TResult> func, T1 firstArg)` | Partial：部分应用（二参数函数固定第一个参数） ⚠ 偏函数应用属于高级用法，不建议在业务代码滥用 |
| 方法 | `Func<TResult> Once<TResult>(Func<TResult> func)` | Once：确保函数只执行一次，后续调用返回缓存的结果（线程安全） 返回：包装后的函数，确保只执行一次 |
| 方法 | `Func<TSource, TResult> MemoizeUnbounded<TSource, TResult>(Func<TSource, TResult> func)` | MemoizeUnbounded： 对函数结果进行无界缓存（线程安全） ⚠ 注意： - 缓存永不释放 - TSource 必须具有稳定的 Equals / GetHashCode - 仅适用于纯函数 |
| 方法 | `Lazy<TResult> Defer<TResult>(Func<TResult> func)` | Defer：延迟执行函数，返回 Lazy&lt;T&gt; 返回：包装了延迟执行的 Lazy 对象 |
| 方法 | `Result<TResult> Try<TSource, TResult>(TSource value, Func<TSource, TResult> func)` | — |
| 方法 | `T Repeat<T>(T value, int times, Func<T, T> func)` | Repeat：对值重复应用函数 n 次 |

## `GFramework.Core.Functional.Pipe` {#ns-gframework-core-functional-pipe}

### `PipeExtensions` {#type-gframework-core-functional-pipe-pipeextensions}

`public static class PipeExtensions`

提供函数式编程中的管道和组合操作扩展方法

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `T Also<T>(T value, Action<T> action)` | Also： 对值执行副作用操作并返回原值 适用于日志、调试、状态同步等场景 |
| 方法 | `T Tap<T>(T value, Action<T> action)` | Tap： Also 的别名，对值执行副作用操作并返回原值 提供更符合某些编程风格的命名 返回：原始值 |
| 方法 | `TResult Let<TSource, TResult>(TSource value, Func<TSource, TResult> transform)` | Let： 作用域函数，将值传递给函数并返回结果 与 Pipe 功能相同，但提供不同的语义（Kotlin 风格） 返回：转换后的值 |
| 方法 | `TResult Pipe<TSource, TResult>(TSource value, Func<TSource, TResult> func)` | Pipe： 管道操作符，将值传递给函数并返回结果 用于构建流式的函数调用链 返回：转换后的值 |
| 方法 | `TResult PipeIf<TSource, TResult>(TSource value, Func<TSource, bool> predicate, Func<TSource, TResult> ifTrue, Func<TSource, TResult> ifFalse)` | PipeIf： 条件管道，根据条件选择不同的转换函数 返回：转换后的值 |

## `GFramework.Core.Localization` {#ns-gframework-core-localization}

### `Bcp47LocaleFallbackChain` {#type-gframework-core-localization-bcp47localefallbackchain}

`public static class Bcp47LocaleFallbackChain`

BCP-47 语言标签回退链构造工具，用于将具体区域标签逐级截断为父级语言标签并衔接默认回退语言。

> 例如输入 `zh-Hans-CN` 且默认回退为 `en` 时，生成的回退链为 `["zh-Hans-CN", "zh-Hans", "zh", "en"]`。 下划线分隔符（例如 `zh_Hans_CN`）会先保留原始输入，再展开标准连字符形式的 BCP-47 父级链， 以兼容历史目录命名与标准 BCP-47 标签。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IReadOnlyList<string> Build(string locale, string? fallbackLocale)` | 构造指定 locale 的有序回退链（从最具体到最通用，按不区分大小写去重）。 返回：从最具体到最通用的不可变回退链列表。 |

### `CldrPluralRuleResolver` {#type-gframework-core-localization-cldrpluralruleresolver}

`public sealed class CldrPluralRuleResolver`

基于 Unicode CLDR 基数复数规则的默认 `IPluralRuleResolver` 实现。

> 无状态、线程安全且不依赖反射，可直接用于 NativeAOT 与高并发本地化读取路径。 覆盖东亚无复数变化语系（中/日/韩/越/泰等）、日耳曼/罗曼语系（英/德/西/意/法等）、 斯拉夫语系（俄/乌/波/捷/斯洛伐克等）、阿拉伯语及威尔士语的常用 CLDR 基数分类规则。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CldrPluralRuleResolver()` | — |
| 属性 | `CldrPluralRuleResolver Default { get; }` | 获取全局共享的默认无状态 CLDR 复数规则解析器实例。 |
| 方法 | `LocalizationPluralCategory Resolve(CultureInfo culture, decimal count)` | 继承自基类或接口文档。 |
| 方法 | `LocalizationPluralCategory Resolve(CultureInfo culture, long count)` | 继承自基类或接口文档。 |

### `FileLocalizationTableSource` {#type-gframework-core-localization-filelocalizationtablesource}

`public sealed class FileLocalizationTableSource`

基于文件系统目录的本地化表数据源，按 `<root>/<locale>/*.json` 布局加载扁平 JSON 文本表。

> 使用源生成的 `LocalizationJsonContext` 反序列化 JSON，兼容 IL 裁剪与 NativeAOT； 并对 locale 标识执行路径穿越校验，禁止访问根目录之外的文件路径。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FileLocalizationTableSource(string rootPath)` | 使用指定本地化根目录初始化文件系统数据源。 |
| 属性 | `string RootPath { get; }` | 获取此数据源绑定的本地化根路径。 |
| 方法 | `IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LoadLocaleTables(string locale)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyList<string> GetAvailableLocales()` | 继承自基类或接口文档。 |

### `InMemoryLocalizationTableSource` {#type-gframework-core-localization-inmemorylocalizationtablesource}

`public sealed class InMemoryLocalizationTableSource`

线程安全的内存本地化表数据源，适用于单元测试、内嵌默认文本或运行期动态覆写场景。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InMemoryLocalizationTableSource()` | — |
| 方法 | `bool RemoveLocale(string locale)` | 移除指定 locale 下的所有内存表。 返回：如果该 locale 原本存在并被移除则返回 `true`；否则返回 `false`。 |
| 方法 | `InMemoryLocalizationTableSource AddTable(string locale, string tableName, IReadOnlyDictionary<string, string> entries)` | 为指定 locale 注册或替换整张本地化表。 返回：当前数据源实例，便于链式配置。 |
| 方法 | `InMemoryLocalizationTableSource SetEntry(string locale, string tableName, string key, string value)` | 为指定 locale 与表设置单个本地化键值条目。 返回：当前数据源实例，便于链式配置。 |
| 方法 | `IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LoadLocaleTables(string locale)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyList<string> GetAvailableLocales()` | 继承自基类或接口文档。 |

### `JsonLocalizationTableSource` {#type-gframework-core-localization-jsonlocalizationtablesource}

`public sealed class JsonLocalizationTableSource`

基于原始 JSON 字符串内容的本地化表数据源，适用于嵌入资源、远端下发文本或自定义虚拟文件系统。

> 所有 JSON 负载均通过源生成上下文 `LocalizationJsonContext` 解析，确保完全兼容 IL 裁剪与 NativeAOT。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `JsonLocalizationTableSource()` | — |
| 方法 | `IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LoadLocaleTables(string locale)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyList<string> GetAvailableLocales()` | 继承自基类或接口文档。 |
| 方法 | `JsonLocalizationTableSource AddTableJson(string locale, string tableName, string json)` | 解析并注册指定 locale 与表名对应的扁平 JSON 键值对文档。 返回：当前数据源实例，便于链式调用。 |

### `LocalizationManager` {#type-gframework-core-localization-localizationmanager}

`public class LocalizationManager`

本地化服务核心实现，同时提供统一的 `ILocalizationService` 与按表分区的 `ITableLocalizationService` 能力。

> 支持可插拔的 `ILocalizationTableSource` 数据源（文件系统、内存、JSON 或自定义实现）、 BCP-47 语言标签回退链（如 `zh-Hans-CN → zh-Hans → zh → FallbackLanguage`）、 Unicode CLDR 基数复数规则解析，以及基于不可变快照原子替换的无锁并发读取： 读取方通过 `Volatile.Read` 读取完整快照，语言切换与热重载绝不会暴露半加载状态。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LocalizationManager(LocalizationConfig? config)` | 使用基于文件系统目录的默认表数据源初始化本地化管理器。 |
| 构造函数 | `LocalizationManager(LocalizationConfig? config, ILocalizationTableSource tableSource, IPluralRuleResolver? pluralRuleResolver)` | 使用指定配置、表数据源与 CLDR 复数解析器初始化本地化管理器。 |
| 属性 | `CultureInfo CurrentCulture { get; }` | 继承自基类或接口文档。 |
| 属性 | `IPluralRuleResolver PluralRuleResolver { get; }` | 获取当前生效的 CLDR 复数规则解析器。 |
| 属性 | `IReadOnlyList<string> AvailableLocales { get; }` | 继承自基类或接口文档。 |
| 属性 | `string CurrentLocale { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool SetLocale(string? locale)` | 继承自基类或接口文档。 |
| 方法 | `bool TryGet(string key, out string text)` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetText(string table, string key, out string text)` | 继承自基类或接口文档。 |
| 方法 | `ILocalizationFormatter? GetFormatter(string name)` | 继承自基类或接口文档。 |
| 方法 | `ILocalizationString GetString(string table, string key)` | 继承自基类或接口文档。 |
| 方法 | `ILocalizationTable GetTable(string tableName)` | 继承自基类或接口文档。 |
| 方法 | `LocalizationManager FromSource(ILocalizationTableSource tableSource, LocalizationConfig? config, IPluralRuleResolver? pluralRuleResolver)` | 使用自定义 `ILocalizationTableSource` 创建本地化管理器实例。 返回：新的 `LocalizationManager` 实例。 |
| 方法 | `LocalizationPluralCategory ResolvePluralCategory(decimal count)` | 依据当前生效的区域文化解析指定十进制数量的 CLDR 基数复数分类。 返回：解析得到的 `LocalizationPluralCategory`。 |
| 方法 | `LocalizationPluralCategory ResolvePluralCategory(long count)` | 依据当前生效的区域文化解析指定整数数量的 CLDR 基数复数分类。 返回：解析得到的 `LocalizationPluralCategory`。 |
| 方法 | `string Get(LocalizedMessage? message)` | 继承自基类或接口文档。 |
| 方法 | `string Get(string? key, params object?[] arguments)` | 继承自基类或接口文档。 |
| 方法 | `string GetPlural(IReadOnlyDictionary<LocalizationPluralCategory, string> categoryKeys, long count, params object?[] arguments)` | 按显式 CLDR 复数分类映射表选择本地化键并格式化文本；未命中精确分类时自动回退至 `LocalizationPluralCategory.Other`。 返回：翻译并格式化后的展示文本；映射为空且无法回退时返回空字符串。 |
| 方法 | `string GetPlural(string keyBase, long count, params object?[] arguments)` | 按当前区域文化的 CLDR 复数规则解析分类，并依次查找 `{keyBase}.{category}`、 `{keyBase}.other` 与 `{keyBase}`。 返回：翻译并格式化后的展示文本。 |
| 方法 | `string GetPlural(string singularKey, string pluralKey, long count, params object?[] arguments)` | 继承自基类或接口文档。 |
| 方法 | `string GetText(string table, string key)` | 继承自基类或接口文档。 |
| 方法 | `string NormalizeLocale(string? locale)` | 继承自基类或接口文档。 |
| 方法 | `string SelectPluralKey(string singularKey, string pluralKey, long count, CultureInfo culture)` | 依据文化与数量选择单数或复数本地化键。 返回：应查询的目标键。 |
| 方法 | `void Destroy()` | 继承自基类或接口文档。 |
| 方法 | `void Initialize()` | 继承自基类或接口文档。 |
| 方法 | `void RegisterFormatter(string name, ILocalizationFormatter formatter)` | 继承自基类或接口文档。 |
| 方法 | `void Reload()` | 从底层 `ILocalizationTableSource` 重新扫描可用语言并重载当前 locale 的完整回退链， 通过原子不可变快照替换发布更新，保证并发读取方不会观测到中间状态。 |
| 事件 | `event EventHandler<LocaleChangedEventArgs>? LocaleChanged` | 继承自基类或接口文档。 |

### `LocalizationString` {#type-gframework-core-localization-localizationstring}

`public class LocalizationString`

本地化字符串实现

> 初始化本地化字符串

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LocalizationString(ITableLocalizationService manager, string table, string key)` | 本地化字符串实现 |
| 属性 | `string Key { get; }` | 继承自基类或接口文档。 |
| 属性 | `string Table { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool Exists()` | 检查当前本地化键是否存在于本地化管理器中 返回：如果存在返回 true；否则返回 false |
| 方法 | `ILocalizationString WithVariable(string name, object value)` | 添加单个变量到本地化字符串中 返回：返回当前的 LocalizationString 实例，支持链式调用 |
| 方法 | `ILocalizationString WithVariables(params ValueTuple<string, object>[] variables)` | 批量添加多个变量到本地化字符串中 返回：返回当前的 LocalizationString 实例，支持链式调用 |
| 方法 | `string Format()` | 格式化本地化字符串，将模板中的变量占位符替换为实际值 返回：格式化后的完整字符串。如果本地化文本不存在，则返回 "[Table.Key]" 格式的占位符 |
| 方法 | `string GetRaw()` | 获取原始的本地化文本，不进行任何变量替换 返回：本地化文本。如果在本地化管理器中未找到对应的文本，则返回 "[Table.Key]" 格式的占位符 |

### `LocalizationTable` {#type-gframework-core-localization-localizationtable}

`public class LocalizationTable`

本地化表实现

> 初始化本地化表

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LocalizationTable(string name, string language, IReadOnlyDictionary<string, string> data, ILocalizationTable? fallback)` | 本地化表实现 |
| 属性 | `ILocalizationTable? Fallback { get; }` | 获取回退表，当当前表找不到键时用于查找 |
| 属性 | `string Language { get; }` | 获取语言代码 |
| 属性 | `string Name { get; }` | 获取本地化表的名称 |
| 方法 | `bool ContainsKey(string key)` | 检查是否包含指定的键 返回：如果存在则返回 true，否则返回 false |
| 方法 | `IEnumerable<string> GetKeys()` | 获取所有可用的本地化键集合 返回：包含所有键的可枚举集合 |
| 方法 | `string GetRawText(string key)` | 获取指定键的原始文本内容 返回：找到的本地化文本值 |
| 方法 | `void Merge(IReadOnlyDictionary<string, string> overrides)` | 合并覆盖数据到当前表 |

## `GFramework.Core.Localization.Formatters` {#ns-gframework-core-localization-formatters}

### `CompactNumberLocalizationFormatter` {#type-gframework-core-localization-formatters-compactnumberlocalizationformatter}

`public sealed class CompactNumberLocalizationFormatter`

紧凑数值格式化器。 格式: &#123;value:compact&#125; 或 &#123;value:compact:maxDecimals=2,trimZeros=false&#125;

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CompactNumberLocalizationFormatter()` | — |
| 属性 | `string Name { get; }` | 获取格式化器的名称 |
| 方法 | `bool TryFormat(string format, object value, IFormatProvider? provider, out string result)` | 尝试将指定值按照紧凑数值格式进行格式化 返回：如果格式化成功则返回true；如果格式字符串无效或格式化失败则返回false |

### `ConditionalFormatter` {#type-gframework-core-localization-formatters-conditionalformatter}

`public class ConditionalFormatter`

条件格式化器 格式: &#123;condition:if:trueText|falseText&#125; 示例: &#123;upgraded:if:Upgraded|Normal&#125;

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ConditionalFormatter()` | — |
| 属性 | `string Name { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool TryFormat(string format, object value, IFormatProvider? provider, out string result)` | 继承自基类或接口文档。 |

### `PluralFormatter` {#type-gframework-core-localization-formatters-pluralformatter}

`public class PluralFormatter`

复数格式化器，兼容双段式语法与 Unicode CLDR 分类语法。

> 支持两种模板格式： 双段式：`{count:plural:singular|plural}`（例如 `{count:plural:item|items}`）。; CLDR 分类式：`{count:plural:zero=none|one=1 item|few=a few|many=many|other=items}`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PluralFormatter(IPluralRuleResolver? pluralRuleResolver)` | 复数格式化器，兼容双段式语法与 Unicode CLDR 分类语法。 |
| 属性 | `string Name { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool TryFormat(string format, object value, IFormatProvider? provider, out string result)` | 继承自基类或接口文档。 |

## `GFramework.Core.Logging` {#ns-gframework-core-logging}

### `AppenderConfiguration` {#type-gframework-core-logging-appenderconfiguration}

`public sealed class AppenderConfiguration`

Appender 配置。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AppenderConfiguration()` | — |
| 属性 | `AppenderConfiguration? InnerAppender { get; set; }` | 内部 Appender 配置（仅用于 Async）。 |
| 属性 | `bool UseColors { get; set; }` | 是否使用颜色（仅用于 Console）。 |
| 属性 | `FilterConfiguration? Filter { get; set; }` | 过滤器配置。 |
| 属性 | `int BufferSize { get; set; }` | 缓冲区大小（仅用于 Async）。 |
| 属性 | `int MaxFileCount { get; set; }` | 最大文件数量（仅用于 RollingFile）。 |
| 属性 | `long MaxFileSize { get; set; }` | 最大文件大小（仅用于 RollingFile，字节）。 |
| 属性 | `string Formatter { get; set; }` | 格式化器类型（Default, Json）。 |
| 属性 | `string Type { get; set; }` | Appender 类型（Console, File, RollingFile, Async）。 |
| 属性 | `string? FilePath { get; set; }` | 文件路径（仅用于 File 和 RollingFile）。 |

### `AppenderLoggerProvider` {#type-gframework-core-logging-appenderloggerprovider}

`public sealed class AppenderLoggerProvider`

标准 `ILoggerProvider` 到自有输出引擎（appender/formatter/filter 管线）的适配器。 标准日志调用被转换为 `LogEntry` 后交给注册的 appender 集合， 使 Console/File/RollingFile/Async/Statistics 等既有输出能力继续可用， 而消费者只需面向 Microsoft.Extensions.Logging 契约。

> 生命周期：provider 由标准 `ILoggerFactory` 持有，工厂释放时调用 `AppenderLoggerProvider.Dispose()`，转发给实现 `IDisposable` 的 appender。 级别过滤：结构性级别过滤由工厂的 filter 规则完成；appender 自身的 `ILogFilter` 在输出管线内继续生效。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AppenderLoggerProvider(IEnumerable<ILogAppender> appenders)` | 创建适配器 provider。 |
| 方法 | `ILogger CreateLogger(string categoryName)` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | 幂等释放 provider 并转发给所有实现 `IDisposable` 的 appender。 单个 appender 释放失败不阻止其余 appender 释放；释放后已有记录器静默忽略新日志。 |

### `FilterConfiguration` {#type-gframework-core-logging-filterconfiguration}

`public sealed class FilterConfiguration`

过滤器配置。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FilterConfiguration()` | — |
| 属性 | `List<FilterConfiguration>? Filters { get; set; }` | 子过滤器列表（用于 Composite 过滤器）。 |
| 属性 | `List<string>? Namespaces { get; set; }` | 命名空间前缀列表（用于 Namespace 过滤器）。 |
| 属性 | `LogLevel? MinLevel { get; set; }` | 最小日志级别（用于 LogLevel 过滤器）。 |
| 属性 | `string Type { get; set; }` | 过滤器类型（LogLevel, Namespace, Composite）。 |

### `LoggingConfiguration` {#type-gframework-core-logging-loggingconfiguration}

`public sealed class LoggingConfiguration`

日志配置类

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LoggingConfiguration()` | — |
| 属性 | `Dictionary<string, LogLevel> LoggerLevels { get; set; }` | 特定 Logger 的日志级别配置 |
| 属性 | `List<AppenderConfiguration> Appenders { get; set; }` | Appender 配置列表 |
| 属性 | `LogLevel MinLevel { get; set; }` | 全局最小日志级别 |

### `LoggingConfigurationLoader` {#type-gframework-core-logging-loggingconfigurationloader}

`public static class LoggingConfigurationLoader`

日志配置加载器，使用源生成 `LoggingConfigurationJsonContext` 实现零反射 JSON 配置解析。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ILoggerFactory CreateFactory(LoggingConfiguration config)` | 根据配置创建标准 `ILoggerFactory`。 工厂内置一个把输出转发到配置 appender 的 `AppenderLoggerProvider`， 配置的全局最小级别与分类级别映射为标准 filter 规则。 返回：标准 Logger 工厂；调用方拥有释放责任。 |
| 方法 | `LoggingConfiguration LoadFromJson(string filePath)` | 从 JSON 文件加载配置 返回：日志配置对象 |
| 方法 | `LoggingConfiguration LoadFromJsonString(string json)` | 从 JSON 字符串加载配置 返回：日志配置对象 |

## `GFramework.Core.Logging.Appenders` {#ns-gframework-core-logging-appenders}

### `AsyncLogAppender` {#type-gframework-core-logging-appenders-asynclogappender}

`public sealed class AsyncLogAppender`

异步日志输出器，使用 `Channel` 将调用线程与慢速日志目标解耦。

> 该输出器在后台线程中顺序消费日志条目，因此调用方不会因为文件 IO 或其他慢速输出目标而阻塞。
> 内部输出器抛出的异常不会重新抛回调用线程；如需观察后台处理失败，请在构造函数中提供 `processingErrorHandler` 回调。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AsyncLogAppender(ILogAppender innerAppender, int bufferSize, Action<Exception>? processingErrorHandler)` | 创建异步日志输出器 |
| 属性 | `bool IsCompleted { get; }` | 获取是否已完成处理 |
| 属性 | `int PendingCount { get; }` | 获取当前缓冲区中待处理的日志数量。 |
| 属性 | `long DroppedCount { get; }` | 获取因缓冲区已满或通道已关闭而被丢弃的日志条目总数。 |
| 方法 | `bool Flush(TimeSpan? timeout)` | 刷新缓冲区，通过向通道投递顺序屏障等待此前所有日志写入并刷新内部输出器。 返回：是否成功刷新所有日志（true=成功，false=超时或已释放） |
| 方法 | `ValueTask DisposeAsync()` | 异步释放资源：关闭日志通道并异步等待后台消费者排空与刷新队列，避免阻塞调用线程。 与 `AsyncLogAppender.Dispose()` 共享幂等关闭门控；若内部输出器实现 `IAsyncDisposable` 将优先异步释放。 返回：表示异步排空与释放完成的任务。 |
| 方法 | `void Append(LogEntry entry)` | 追加日志条目（非阻塞） |
| 方法 | `void Dispose()` | 释放资源 |
| 事件 | `event EventHandler<AsyncLogFlushCompletedEventArgs>? OnFlushCompleted` | Flush 操作完成事件；观察者与诊断回调失败不会改变刷新结果。 事件数据通过 `AsyncLogFlushCompletedEventArgs` 提供。 |

### `ConsoleAppender` {#type-gframework-core-logging-appenders-consoleappender}

`public sealed class ConsoleAppender`

控制台日志输出器

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ConsoleAppender(ILogFormatter formatter, TextWriter? writer, bool useColors, ILogFilter? filter)` | 创建控制台日志输出器 |
| 方法 | `void Append(LogEntry entry)` | 追加日志条目到控制台 |
| 方法 | `void Dispose()` | 释放资源 |
| 方法 | `void Flush()` | 刷新控制台输出 |

### `FileAppender` {#type-gframework-core-logging-appenders-fileappender}

`public sealed class FileAppender`

文件日志输出器（线程安全）

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FileAppender(string filePath, ILogFormatter? formatter, ILogFilter? filter)` | 创建文件日志输出器 |
| 方法 | `void Append(LogEntry entry)` | 追加日志条目到文件 |
| 方法 | `void Dispose()` | 释放资源 |
| 方法 | `void Flush()` | 刷新文件缓冲区 |

### `RollingFileAppender` {#type-gframework-core-logging-appenders-rollingfileappender}

`public sealed class RollingFileAppender`

滚动文件日志输出器，支持按大小自动轮转日志文件

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RollingFileAppender(string baseFilePath, long maxFileSize, int maxFileCount, ILogFormatter? formatter, ILogFilter? filter)` | 创建滚动文件日志输出器 |
| 方法 | `void Append(LogEntry entry)` | 追加日志条目到文件 |
| 方法 | `void Dispose()` | 释放资源 |
| 方法 | `void Flush()` | 刷新文件缓冲区 |

### `StatisticsAppender` {#type-gframework-core-logging-appenders-statisticsappender}

`public sealed class StatisticsAppender`

日志统计 Appender，用于收集日志指标 线程安全：所有方法都是线程安全的

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatisticsAppender(ITimeProvider? timeProvider)` | 创建日志统计 Appender |
| 属性 | `DateTime StartTime { get; }` | 获取统计开始时间 |
| 属性 | `double ErrorRate { get; }` | 获取错误率（错误数 / 总数） |
| 属性 | `long ErrorCount { get; }` | 获取错误日志数量（Error + Fatal） |
| 属性 | `long TotalCount { get; }` | 获取总日志数量 |
| 属性 | `TimeSpan Uptime { get; }` | 获取运行时长 |
| 方法 | `IReadOnlyDictionary<LogLevel, long> GetLevelCounts()` | 获取所有级别的日志数量 |
| 方法 | `IReadOnlyDictionary<string, long> GetLoggerCounts()` | 获取所有日志记录器的日志数量 |
| 方法 | `long GetCountByLevel(LogLevel level)` | 获取指定级别的日志数量 |
| 方法 | `long GetCountByLogger(string loggerName)` | 获取指定日志记录器的日志数量 |
| 方法 | `string GenerateReport()` | 生成统计报告 |
| 方法 | `void Append(LogEntry entry)` | 追加日志条目 |
| 方法 | `void Dispose()` | 释放资源 |
| 方法 | `void Flush()` | 刷新缓冲区（此 Appender 无需刷新） |
| 方法 | `void Reset()` | 重置所有统计数据 |

## `GFramework.Core.Logging.Filters` {#ns-gframework-core-logging-filters}

### `CompositeFilter` {#type-gframework-core-logging-filters-compositefilter}

`public sealed class CompositeFilter`

组合多个过滤器的过滤器（AND 逻辑）

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CompositeFilter(params ILogFilter[] filters)` | 创建组合过滤器 |
| 方法 | `bool ShouldLog(LogEntry entry)` | 判断日志是否通过所有过滤器（AND 逻辑） 返回：如果所有过滤器都返回 true 则返回 true |

### `LogLevelFilter` {#type-gframework-core-logging-filters-loglevelfilter}

`public sealed class LogLevelFilter`

按日志级别过滤的过滤器

> 创建日志级别过滤器

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LogLevelFilter(LogLevel minLevel)` | 按日志级别过滤的过滤器 |
| 方法 | `bool ShouldLog(LogEntry entry)` | 判断日志级别是否满足最小级别要求 返回：如果日志级别大于等于最小级别返回 true |

### `NamespaceFilter` {#type-gframework-core-logging-filters-namespacefilter}

`public sealed class NamespaceFilter`

按命名空间前缀过滤的过滤器

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `NamespaceFilter(params string[] allowedPrefixes)` | 创建命名空间过滤器 |
| 方法 | `bool ShouldLog(LogEntry entry)` | 判断日志记录器名称是否匹配允许的命名空间前缀 返回：如果匹配任一前缀返回 true |

### `SamplingFilter` {#type-gframework-core-logging-filters-samplingfilter}

`public sealed class SamplingFilter`

日志采样过滤器，用于限制高频日志的输出 线程安全：所有方法都是线程安全的

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SamplingFilter(int sampleRate, TimeSpan timeWindow, int maxLoggers, ITimeProvider? timeProvider)` | 创建日志采样过滤器 |
| 方法 | `bool ShouldLog(LogEntry entry)` | 判断是否应该记录该日志条目 |
| 方法 | `void CleanupStaleStates(TimeSpan staleThreshold)` | 清理过期的采样状态 |

## `GFramework.Core.Logging.Formatters` {#ns-gframework-core-logging-formatters}

### `DefaultLogFormatter` {#type-gframework-core-logging-formatters-defaultlogformatter}

`public sealed class DefaultLogFormatter`

默认日志格式化器，保持与现有格式兼容

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DefaultLogFormatter()` | — |
| 方法 | `string Format(LogEntry entry)` | 将日志条目格式化为默认格式 返回：格式化后的日志字符串 |

### `JsonLogFormatter` {#type-gframework-core-logging-formatters-jsonlogformatter}

`public sealed class JsonLogFormatter`

JSON 格式化器，使用 `Utf8JsonWriter` 将日志条目前向写入为紧凑 JSON， 全程不依赖反射序列化以兼容 NativeAOT 与 IL 裁剪。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `JsonLogFormatter()` | — |
| 方法 | `string Format(LogEntry entry)` | 将日志条目格式化为紧凑 JSON 字符串。 返回：JSON 格式的日志字符串。 |

## `GFramework.Core.Pause` {#ns-gframework-core-pause}

### `PauseScope` {#type-gframework-core-pause-pausescope}

`public class PauseScope`

暂停作用域，支持 using 语法自动管理暂停生命周期

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PauseScope(IPauseStackManager manager, string reason, PauseGroup group)` | 创建暂停作用域 |
| 方法 | `void Dispose()` | 释放作用域，自动恢复暂停 |
| 方法 | `void Dispose(bool disposing)` | 释放资源；在管理器已销毁的情况下静默跳过弹出，避免退出 `using` 块时从 `PauseScope.Dispose()` 抛出异常。 |

### `PauseStackManager` {#type-gframework-core-pause-pausestackmanager}

`public class PauseStackManager`

暂停栈管理器实现，用于管理游戏中的暂停状态。 支持多组暂停、嵌套暂停、以及暂停状态的通知机制。

> 创建暂停栈管理器；未注入日志时使用空输出。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PauseStackManager(ILogger? logger)` | 暂停栈管理器实现，用于管理游戏中的暂停状态。 支持多组暂停、嵌套暂停、以及暂停状态的通知机制。 |
| 方法 | `bool Acquire(string key, PauseGroup group)` | 以幂等键方式获取指定暂停组的暂停请求；若同一键已处于活跃状态，则不重复叠加暂停深度并返回 `false`。 返回：新建暂停条目返回 `true`；若该键已处于活跃状态返回 `false`。 |
| 方法 | `bool HasReason(string reason, PauseGroup group)` | 以 O(1) 时间复杂度查询指定暂停组中是否存在给定暂停原因的活跃请求。 返回：存在匹配的活跃暂停原因返回 `true`，否则返回 `false`。 |
| 方法 | `bool HasReasonInAnyGroup(string reason)` | 以 O(1) 时间复杂度查询任意暂停组中是否存在给定暂停原因的活跃请求。 返回：任意暂停组存在匹配原因返回 `true`，否则返回 `false`。 |
| 方法 | `bool IsPaused(PauseGroup group)` | 查询指定暂停组当前是否处于暂停状态。 返回：如果该组处于暂停状态则返回true，否则返回false。 |
| 方法 | `bool Pop(PauseToken token)` | 弹出指定的暂停请求。 返回：如果成功弹出则返回true，否则返回false。 |
| 方法 | `bool PopShared(string reason, PauseGroup group)` | 递减指定暂停组中共享暂停原因的引用计数；仅当引用计数归零时移除暂停条目并在该组无其他暂停时触发恢复通知。 返回：成功递减活跃引用返回 `true`；未找到对应活跃共享原因返回 `false`。 |
| 方法 | `bool Release(string key)` | 按键释放通过 `PauseStackManager.Acquire(string, PauseGroup)` 获取的暂停请求；重复释放或未知键安全返回 `false`。 返回：成功释放返回 `true`；未找到对应活跃键返回 `false`。 |
| 方法 | `IDisposable AcquireSharedScope(string reason, PauseGroup group)` | 创建基于引用计数共享原因的暂停作用域（支持 `using` 语法）。 返回：可幂等释放的作用域对象。 |
| 方法 | `IDisposable PauseScope(string reason, PauseGroup group)` | 创建一个暂停作用域，支持 using 语法自动管理暂停生命周期。 返回：表示暂停作用域的 IDisposable 对象。 |
| 方法 | `int GetPauseDepth(PauseGroup group)` | 获取指定暂停组的暂停深度（即嵌套暂停的层数）。 返回：暂停深度，0表示未暂停。 |
| 方法 | `int GetSharedReasonCount(string reason, PauseGroup group)` | 以 O(1) 时间复杂度获取指定暂停组中给定共享暂停原因当前的活跃引用计数。 返回：当前引用计数；不存在或已归零时返回 `0`。 |
| 方法 | `int PushShared(string reason, PauseGroup group)` | 以引用计数方式推入指定暂停组的共享暂停原因；同一 `(group, reason)` 多次推入仅递增引用计数， 不重复向栈中叠加重复条目，直到对应次数的 `PauseStackManager.PopShared(string, PauseGroup)` 将计数归零后才移除并恢复。 返回：递增后的最新引用计数。 |
| 方法 | `IReadOnlyList<string> GetPauseReasons(PauseGroup group)` | 获取指定暂停组的所有暂停原因。 返回：包含所有暂停原因的只读列表。 |
| 方法 | `PauseToken Push(string reason, PauseGroup group)` | 推入一个新的暂停请求到指定的暂停组中。 返回：表示此次暂停请求的令牌。 |
| 方法 | `ValueTask DestroyAsync()` | — |
| 方法 | `ValueTask DisposeAsync()` | 异步销毁方法，在组件销毁时调用。 返回：表示异步操作完成的任务。 |
| 方法 | `void ClearAll()` | 清空所有暂停组的所有暂停请求。 |
| 方法 | `void ClearGroup(PauseGroup group)` | 清空指定暂停组的所有暂停请求。 |
| 方法 | `void RegisterHandler(IPauseHandler handler)` | 注册一个暂停处理器，用于监听暂停状态的变化。 处理器优先级在注册时采集并排序；若后续变更优先级，需先注销再重新注册。 |
| 方法 | `void UnregisterHandler(IPauseHandler handler)` | 注销一个已注册的暂停处理器。 |
| 事件 | `event EventHandler<PauseStateChangedEventArgs>? OnPauseStateChanged` | 暂停状态变化事件；订阅者异常仅记录诊断，不影响令牌归还或阻断其他订阅者。 |

### `SharedPauseScope` {#type-gframework-core-pause-sharedpausescope}

`public sealed class SharedPauseScope`

基于引用计数共享暂停原因的作用域对象，支持 `using` 语法自动配对推入与释放共享暂停。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SharedPauseScope(IPauseStackManager manager, string reason, PauseGroup group)` | 创建共享暂停作用域并立即调用 `IPauseStackManager.PushShared(string, PauseGroup)` 递增引用计数。 |
| 方法 | `void Dispose()` | 幂等释放作用域并仅在底层共享暂停条目仍属于本次获取时的令牌代次时递减引用计数； 若期间调用过 `IPauseStackManager.ClearGroup(PauseGroup)` 或管理器已销毁，则静默忽略而不误释放后续新建的同名暂停。 |

## `GFramework.Core.Pool` {#ns-gframework-core-pool}

### `AbstractObjectPoolSystem<TKey, TObject>` {#type-gframework-core-pool-abstractobjectpoolsystem-2}

`public abstract class AbstractObjectPoolSystem<TKey, TObject>`

按键复用引用对象，记录借出身份，防止错误归还污染空闲对象栈。

> 所有操作集中在拥有者线程。Clear/Destroy 只清理空闲对象，活动对象仍由借用者归还。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AbstractObjectPoolSystem()` | — |
| 方法 | `int GetActiveCount(TKey key)` | 获取指定池的活跃对象数量 返回：已被获取但未释放的对象数量 |
| 方法 | `int GetPoolSize(TKey key)` | 获取指定池的当前大小 返回：池中可用对象的数量 |
| 方法 | `PoolStatistics GetStatistics(TKey key)` | 获取指定池的统计信息 返回：池的统计信息 |
| 方法 | `TObject Acquire(TKey key)` | 获取对象池中的对象，如果池中没有可用对象则创建新的对象 返回：获取到的对象实例 |
| 方法 | `TObject Create(TKey key)` | 创建一个新的对象实例（由子类决定怎么创建） 返回：新创建且未被此池或其他调用方使用的独立对象实例。 |
| 方法 | `void Clear()` | 清空所有对象池中的空闲对象并重置计数统计；已配置的 `PoolInfo.MaxCapacity` 限制会被保留， 以确保此前借出对象稍后归还时仍遵守容量上限。 单个空闲对象在 `IPoolableObject.OnPoolDestroy()` 抛出异常时不会中断其余对象和池的清理， 所有异常将在全部清理完成后重新抛出（单异常保留原类型与堆栈，多异常聚合为 `AggregateException`）。 |
| 方法 | `void Destroy()` | 系统销毁时的清理操作，清空所有对象池 |
| 方法 | `void Initialize()` | — |
| 方法 | `void OnInit()` | — |
| 方法 | `void Prewarm(TKey key, int count)` | 预热对象池，提前创建并初始化空闲对象。 当该键已配置大于 `0` 的 `PoolInfo.MaxCapacity` 时，实际预热数量会自动钳制在剩余空闲容量内， 确保空闲对象数不超过容量上限。 |
| 方法 | `void Release(TKey key, TObject obj)` | 将对象释放回对象池中 |
| 方法 | `void SetMaxCapacity(TKey key, int maxCapacity)` | 设置指定池的最大容量，并立即裁剪超出新上限的空闲缓存对象。 |
| 字段 | `readonly IDictionary<TKey, AbstractObjectPoolSystem<TKey, TObject>.PoolInfo> Pools` | 存储对象池的字典，键为池标识，值为池信息 |

### `AbstractObjectPoolSystem<TKey, TObject>.PoolInfo` {#type-gframework-core-pool-abstractobjectpoolsystem-2-poolinfo}

`protected class AbstractObjectPoolSystem<TKey, TObject>.PoolInfo`

池信息类，用于管理对象池的核心数据结构和统计信息。 包含对象栈、容量限制以及各类操作的统计计数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PoolInfo()` | — |
| 属性 | `int ActiveCount { get; set; }` | 当前活跃（正在使用）的对象数量统计。 |
| 属性 | `int MaxCapacity { get; set; }` | 池中保留的最大对象数量。当释放对象时，如果池中对象数已达到此限制， 对象将被销毁而不是放回池中。设置为 0 表示无限制。 |
| 属性 | `int TotalAcquired { get; set; }` | 总共从池中获取的对象数量统计。 |
| 属性 | `int TotalCreated { get; set; }` | 总共创建的对象数量统计。 |
| 属性 | `int TotalDestroyed { get; set; }` | 总共销毁的对象数量统计。 |
| 属性 | `int TotalReleased { get; set; }` | 总共归还到池中的对象数量统计。 |
| 属性 | `Stack<TObject> Stack { get; }` | 对象栈，用于存储可复用的对象实例。 |

### `ObjectPool<T>` {#type-gframework-core-pool-objectpool-1}

`public sealed class ObjectPool<T>`

通用泛型对象池，支持容量上限、可选的获取/归还/销毁回调、预热、统计信息、 零分配 `PooledObject<T>` 借用作用域，以及线程安全与单线程两种运行模式。

> 当 `threadSafe` 为 `true` 时，所有公共成员均线程安全，且用户回调 （`createFunc`、`onGet`、`onRelease`、`onDestroy`）均在锁外执行以避免重入死锁。 当 `threadSafe` 为 `false` 时，池跳过同步开销，调用方须将所有访问限制在单一拥有者线程。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ObjectPool(Func<T> createFunc, Action<T>? onGet, Action<T>? onRelease, Action<T>? onDestroy, int maxCapacity, bool threadSafe)` | 初始化一个新的通用泛型对象池。 |
| 属性 | `bool IsThreadSafe { get; }` | 获取一个值，指示该对象池是否启用了内部线程安全同步。 |
| 属性 | `int CountActive { get; }` | 获取当前已借出尚未归还的活跃对象数量。 |
| 属性 | `int CountAll { get; }` | 获取当前存活对象总数（`ObjectPool<T>.CountActive` 与 `ObjectPool<T>.CountInactive` 之和）。 |
| 属性 | `int CountInactive { get; }` | 获取当前保留在池中可供复用的空闲对象数量。 |
| 属性 | `int MaxCapacity { get; }` | 获取空闲对象保留上限；`0` 表示不限制。 |
| 方法 | `PooledObject<T> Get(out T value)` | 租借一个实例并返回一个 `PooledObject<T>` 作用域，在作用域释放时自动归还该实例。 返回：管理此次借用生命周期的 `PooledObject<T>` 值类型作用域。 |
| 方法 | `PooledObject<T> GetScoped()` | 租借一个实例并返回携带该实例的 `PooledObject<T>` 作用域。 返回：管理此次借用生命周期的 `PooledObject<T>` 值类型作用域。 |
| 方法 | `PoolStatistics GetStatistics()` | 获取当前对象池的统计信息快照。 返回：包含空闲数、活跃数、容量上限与累计计数的 `PoolStatistics` 实例。 |
| 方法 | `T Get()` | 从对象池租借一个实例；若空闲栈为空则调用工厂委托创建新实例。 返回：已准备就绪的对象实例。 |
| 方法 | `void Clear()` | 清空池中全部空闲对象并对每个空闲对象执行销毁回调；单个对象销毁失败不会中断其余对象的清理。 |
| 方法 | `void Dispose()` | 释放对象池并销毁所有空闲对象；此操作幂等。释放后再次调用 `ObjectPool<T>.Get()` 将抛出 `ObjectDisposedException`，迟到归还的对象将被直接销毁。 |
| 方法 | `void Prewarm(int count)` | 预先创建并重置指定数量的空闲对象放入池中；若设置了 `ObjectPool<T>.MaxCapacity`，预热数量会自动受剩余空闲容量钳制。 |
| 方法 | `void Release(T item)` | 将对象归还到对象池；若池已满或已释放，则调用销毁回调淘汰该对象。 |

### `PooledObject<T>` {#type-gframework-core-pool-pooledobject-1}

`public readonly struct PooledObject<T>`

零托管堆分配的泛型对象池借用作用域；退出 `using` 语句块时自动将实例归还至来源 `ObjectPool<T>`。

> 本类型为只读值类型并实现 `IDisposable`，可用于同步与异步 `using` 作用域； 请勿复制本结构体并对多个副本重复调用 `PooledObject<T>.Dispose()`，否则重复归还将触发 `InvalidOperationException`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `T Value { get; }` | 获取当前作用域持有的池化对象实例。 |
| 方法 | `void Dispose()` | 将持有的实例归还到来源对象池；对默认空结构体调用为安全空操作。 |

### `StringBuilderPool` {#type-gframework-core-pool-stringbuilderpool}

`public static class StringBuilderPool`

StringBuilder 对象池，提供高性能的字符串构建器复用

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `StringBuilder Rent(int capacity)` | 从池中租用一个 StringBuilder 返回：StringBuilder 实例 |
| 方法 | `StringBuilderPool.RentScope RentScoped(int capacity)` | 以零托管堆分配的值类型作用域租用一个 `StringBuilder`，在 `using` 块结束时自动归还至池。 返回：零分配的 `RentScope` 值类型作用域。 |
| 方法 | `StringBuilderPool.ScopedStringBuilder GetScoped(int capacity)` | 获取一个 StringBuilder，使用完后自动归还 返回：可自动释放的 StringBuilder 包装器 |
| 方法 | `void Return(StringBuilder builder)` | 将 StringBuilder 归还到池中 |

### `StringBuilderPool.RentScope` {#type-gframework-core-pool-stringbuilderpool-rentscope}

`public readonly struct StringBuilderPool.RentScope`

零托管堆分配的 `StringBuilder` 借用作用域；在退出局部 `using` 块时自动将实例归还至池。

> 本类型为值类型，专为单作用域热路径 `using var scope = StringBuilderPool.RentScoped();` 设计； 请勿复制本结构体并多次释放。若需要跨作用域共享释放句柄或防止别名重复归还，请使用 `StringBuilderPool.GetScoped(int)`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `StringBuilder Value { get; }` | 获取当前作用域持有的 `StringBuilder` 实例。 |
| 方法 | `void Dispose()` | 将持有的 `StringBuilder` 归还到对象池；对默认空作用域调用为安全空操作。 |

### `StringBuilderPool.ScopedStringBuilder` {#type-gframework-core-pool-stringbuilderpool-scopedstringbuilder}

`public sealed class StringBuilderPool.ScopedStringBuilder`

拥有一次 StringBuilder 借用的引用令牌，重复或并发释放只归还一次。

> 引用别名共享同一次释放。StringBuilder 本身不支持并发使用，访问者不得与释放并发。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `StringBuilder Value { get; }` | 获取仍由此令牌拥有的 StringBuilder 实例。 |
| 方法 | `void Dispose()` | 释放 StringBuilder 并归还到池中 |

## `GFramework.Core.Property` {#ns-gframework-core-property}

### `BindableProperty<T>` {#type-gframework-core-property-bindableproperty-1}

`public class BindableProperty<T>`

可绑定属性类，用于实现数据绑定功能 线程安全：所有公共方法都是线程安全的

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `BindableProperty(T defaultValue, ILogger? observerLogger)` | 可绑定属性类，用于实现数据绑定功能 线程安全：所有公共方法都是线程安全的 |
| 属性 | `T Value { get; set; }` | 获取或设置属性值，当值发生变化时会触发注册的回调事件 |
| 方法 | `BindableProperty<T> WithComparer(Func<T, T, bool> comparer)` | 为当前属性实例设置自定义比较器，不影响其他 `BindableProperty<T>` 实例。 返回：当前可绑定属性实例 |
| 方法 | `IDisposable Register(Action<T> onValueChanged)` | 注册属性值变化事件回调 返回：可用于取消注册的接口 |
| 方法 | `IDisposable RegisterWithInitValue(Action<T> action)` | 注册属性值变化事件回调，并立即调用回调函数传递当前值。 若初始回调执行期间发生并发写入，会在正式注册后补发最新值以防止更新丢失。 返回：可用于取消注册的接口 |
| 方法 | `string ToString()` | 返回属性值的字符串表示形式 返回：属性值的字符串表示 |
| 方法 | `T GetValue()` | 获取属性值的虚方法，可在子类中重写 返回：当前属性值 |
| 方法 | `void SetValue(T newValue)` | 设置属性值的虚方法，可在子类中重写 |
| 方法 | `void SetValueWithoutEvent(T newValue)` | 直接设置属性值而不触发事件 |
| 方法 | `void UnRegister(Action<T> onValueChanged)` | 取消注册属性值变化事件回调 |
| 字段 | `T MValue` | 存储属性实际值的受保护字段 |

### `BindablePropertyUnRegister<T>` {#type-gframework-core-property-bindablepropertyunregister-1}

`public class BindablePropertyUnRegister<T>`

可绑定属性注销器类，用于取消注册可绑定属性的值变化监听

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `BindablePropertyUnRegister(BindableProperty<T> bindableProperty, Action<T> onValueChanged)` | 可绑定属性注销器类，用于取消注册可绑定属性的值变化监听 |
| 属性 | `Action<T>? OnValueChanged { get; set; }` | 获取或设置值变化时的回调函数 |
| 属性 | `BindableProperty<T>? BindableProperty { get; set; }` | 获取或设置可绑定属性实例 |
| 方法 | `void Dispose()` | 执行注销操作，取消注册值变化监听并清理引用 |

## `GFramework.Core.Resource` {#ns-gframework-core-resource}

### `AutoReleaseStrategy` {#type-gframework-core-resource-autoreleasestrategy}

`public class AutoReleaseStrategy`

自动释放策略 当资源引用计数降为 0 时自动卸载资源

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AutoReleaseStrategy()` | — |
| 方法 | `bool ShouldRelease(string path, int refCount)` | 判断是否应该释放资源 当引用计数降为 0 时返回 true |

### `ManualReleaseStrategy` {#type-gframework-core-resource-manualreleasestrategy}

`public class ManualReleaseStrategy`

手动释放策略 引用计数降为 0 时不自动卸载资源，需要手动调用 Unload

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ManualReleaseStrategy()` | — |
| 方法 | `bool ShouldRelease(string path, int refCount)` | 判断是否应该释放资源（始终返回 false） |

### `ResourceManager` {#type-gframework-core-resource-resourcemanager}

`public sealed class ResourceManager`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ResourceManager()` | — |
| 属性 | `int LoadedResourceCount { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool IsLoaded<T>(string path)` | 继承自基类或接口文档。 |
| 方法 | `bool Unload<T>(string path)` | 继承自基类或接口文档。 |
| 方法 | `IResourceHandle<T> Acquire<T>(string path)` | 继承自基类或接口文档。 |
| 方法 | `Task PreloadAsync<T>(string path, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<IResourceHandle<T>> AcquireAsync<T>(string path, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `ValueTask DisposeAsync()` | — |
| 方法 | `void Dispose()` | — |
| 方法 | `void RegisterLoader<T>(IResourceLoader<T> loader)` | 继承自基类或接口文档。 |
| 方法 | `void SetReleaseStrategy(IResourceReleaseStrategy strategy)` | 继承自基类或接口文档。 |
| 方法 | `void UnloadAll()` | 继承自基类或接口文档。 |
| 方法 | `void UnregisterLoader<T>()` | 继承自基类或接口文档。 |

## `GFramework.Core.State` {#ns-gframework-core-state}

### `AsyncStateBase` {#type-gframework-core-state-asyncstatebase}

`public abstract class AsyncStateBase`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AsyncStateBase()` | — |
| 方法 | `Task OnEnterAsync(IState? from, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task OnExitAsync(IState? to, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> CanTransitionToAsync(IState target, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |

### `StateBase` {#type-gframework-core-state-statebase}

`public abstract class StateBase`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StateBase()` | — |
| 方法 | `bool CanTransitionTo(IState target)` | 继承自基类或接口文档。 |
| 方法 | `void OnEnter(IState? from)` | 继承自基类或接口文档。 |
| 方法 | `void OnExit(IState? to)` | 继承自基类或接口文档。 |

### `StateChangedEvent` {#type-gframework-core-state-statechangedevent}

`public sealed class StateChangedEvent`

表示状态变更事件的数据类

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StateChangedEvent()` | — |
| 属性 | `IState? NewState { get; init; }` | 获取变更后的新状态 |
| 属性 | `IState? OldState { get; init; }` | 获取变更前的旧状态 |

### `StateMachine` {#type-gframework-core-state-statemachine}

`public class StateMachine`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StateMachine(int maxHistorySize, ILogger? observerLogger, int maxQueuedTransitionDepth)` | — |
| 属性 | `Exception? Fault { get; }` | 继承自基类或接口文档。 |
| 属性 | `int QueuedTransitionCount { get; }` | 继承自基类或接口文档。 |
| 属性 | `IReadOnlyList<IState> ActiveStateHierarchy { get; }` | 继承自基类或接口文档。 |
| 属性 | `IState? Current { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool IsInState(Type stateType)` | 继承自基类或接口文档。 |
| 方法 | `bool IsInState<TState>()` | 继承自基类或接口文档。 |
| 方法 | `bool IsRegistered<T>()` | 继承自基类或接口文档。 |
| 方法 | `bool Unregister<T>()` | 继承自基类或接口文档。 |
| 方法 | `IEnumerable<Type> GetRegisteredStateTypes()` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyList<IState> GetStateHistory()` | 继承自基类或接口文档。 |
| 方法 | `IState? GetPreviousState()` | 继承自基类或接口文档。 |
| 方法 | `IStateMachine Register(IState state)` | 继承自基类或接口文档。 |
| 方法 | `T? GetState<T>()` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> CanChangeToAsync<T>(bool allowSelfTransition, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> CanChangeToAsync<T>(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> ChangeToAsync<T>(bool allowSelfTransition, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> ChangeToAsync<T>(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> ChangeToAsync<TState, TPayload>(TPayload payload, bool allowSelfTransition, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> GoBackAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<int> ProcessQueuedTransitionsAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `ValueTask DestroyAsync()` | 继承自基类或接口文档。 |
| 方法 | `ValueTask DisposeAsync()` | 继承自基类或接口文档。 |
| 方法 | `ValueTask StopAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `void ClearHistory()` | 继承自基类或接口文档。 |
| 方法 | `void QueueTransition(Type targetStateType, bool allowSelfTransition)` | 继承自基类或接口文档。 |
| 方法 | `void QueueTransition<TState, TPayload>(TPayload payload, bool allowSelfTransition)` | 继承自基类或接口文档。 |
| 方法 | `void QueueTransition<TState>(bool allowSelfTransition)` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<StateChangedEvent>? StateChanged` | — |
| 字段 | `const int DefaultMaxQueuedTransitionDepth` | — |

## `GFramework.Core.StateManagement` {#ns-gframework-core-statemanagement}

### `Store<TState>` {#type-gframework-core-statemanagement-store-1}

`public sealed class Store<TState>`

集中式状态容器的默认实现，用于统一管理复杂状态树的读取、归约和订阅通知。 该类型定位于现有 BindableProperty 之上的可选能力，适合跨模块共享、需要统一变更入口、 支持调试历史或需要中间件/诊断能力的状态场景，而不是替代所有简单字段级响应式属性。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `Store(TState initialState, IEqualityComparer<TState>? comparer, int historyCapacity, StoreActionMatchingMode actionMatchingMode, ILogger? observerLogger)` | 初始化一个新的 Store。 |
| 属性 | `bool CanRedo { get; }` | 获取当前是否可以重做到更晚的历史状态。 |
| 属性 | `bool CanUndo { get; }` | 获取当前是否可以撤销到更早的历史状态。 |
| 属性 | `bool IsBatching { get; }` | 获取当前是否处于批处理阶段。 |
| 属性 | `DateTimeOffset? LastStateChangedAt { get; }` | 获取最近一次真正改变状态的时间戳。 |
| 属性 | `int HistoryCapacity { get; }` | 获取历史缓冲区容量。 |
| 属性 | `int HistoryCount { get; }` | 获取当前可见历史记录数量。 |
| 属性 | `int HistoryIndex { get; }` | 获取当前状态在历史缓冲区中的索引。 |
| 属性 | `int SubscriberCount { get; }` | 获取当前订阅者数量。 |
| 属性 | `StoreActionMatchingMode ActionMatchingMode { get; }` | 获取当前 Store 使用的 action 匹配策略。 |
| 属性 | `StoreDispatchRecord<TState>? LastDispatchRecord { get; }` | 获取最近一次分发记录。 |
| 属性 | `TState State { get; }` | 获取当前状态快照。 |
| 属性 | `Type? LastActionType { get; }` | 获取最近一次分发的 action 类型。 |
| 方法 | `IDisposable RegisterMiddleware(IStoreMiddleware<TState> middleware)` | 注册一个 Store 中间件，并返回可用于注销该中间件的句柄。 中间件按注册顺序包裹 reducer 执行；注销只会移除当前这次注册。 若在 dispatch 进行中调用注销，当前这次 dispatch 仍会使用开始时抓取的中间件快照， 注销仅影响之后的新 dispatch。 返回：用于注销当前中间件注册的句柄。 |
| 方法 | `IDisposable RegisterReducerHandle<TAction>(Func<TState, TAction, TState> reducer)` | 使用委托快速注册一个 reducer，并返回可用于注销该 reducer 的句柄。 适合测试代码或按场景临时挂载的状态逻辑。 返回：用于注销当前 reducer 注册的句柄。 |
| 方法 | `IDisposable RegisterReducerHandle<TAction>(IReducer<TState, TAction> reducer)` | 注册一个强类型 reducer，并返回可用于注销该 reducer 的句柄。 该句柄只会移除当前这次注册，不会影响同一 action 类型下的其他 reducer。 若在 dispatch 进行中调用注销，当前这次 dispatch 仍会使用开始时抓取的 reducer 快照， 注销仅影响之后的新 dispatch。 返回：用于注销当前 reducer 注册的句柄。 |
| 方法 | `IDisposable Subscribe(Action<TState> listener)` | 订阅状态变化通知。 返回：用于取消订阅的句柄。 |
| 方法 | `IDisposable SubscribeWithInitValue(Action<TState> listener)` | 订阅状态变化通知，并立即回放当前状态。 若初始回放期间发生并发状态提交，会保持挂起并按序排空后再原子切换为正式订阅，防止旧补发状态晚于新实时通知到达。 返回：用于取消订阅的句柄。 |
| 方法 | `IReadOnlyList<StoreHistoryEntry<TState>> GetHistoryEntriesSnapshot()` | 获取当前历史快照列表的只读快照。 该方法以方法语义显式表达会分配并返回集合副本，避免把快照克隆隐藏在属性访问中。 返回：当前历史快照列表；若未启用历史记录或当前没有历史，则返回空数组。 |
| 方法 | `Store<TState> RegisterReducer<TAction>(Func<TState, TAction, TState> reducer)` | 使用委托快速注册一个 reducer。 该重载保留现有链式配置体验；若需要在运行时注销，请改用 `Store<T>.RegisterReducerHandle<T>(Func<T, TMethod, T>)`。 返回：当前 Store 实例，便于链式配置。 |
| 方法 | `Store<TState> RegisterReducer<TAction>(IReducer<TState, TAction> reducer)` | 注册一个强类型 reducer。 同一 action 类型可注册多个 reducer，它们会按照注册顺序依次归约状态。 该重载保留现有链式配置体验；若需要在运行时注销，请改用 `Store<T>.RegisterReducerHandle<T>(IReducer<T, TMethod>)`。 返回：当前 Store 实例，便于链式配置。 |
| 方法 | `Store<TState> UseMiddleware(IStoreMiddleware<TState> middleware)` | 添加一个 Store 中间件。 中间件按添加顺序包裹 reducer 执行，可用于日志、审计或调试。 该重载保留现有链式配置体验；若需要在运行时注销，请改用 `Store<T>.RegisterMiddleware(IStoreMiddleware<T>)`. 返回：当前 Store 实例，便于链式配置。 |
| 方法 | `StoreBuilder<TState> CreateBuilder()` | 创建一个用于当前状态类型的 Store 构建器。 返回：新的 Store 构建器实例。 |
| 方法 | `StoreSelection<TState, TSelected> GetOrCreateBindableProperty<TSelected>(string key, Func<TState, TSelected> selector, IEqualityComparer<TSelected>? comparer)` | 获取或创建一个带缓存的只读 BindableProperty 风格视图。 返回：稳定复用的只读绑定视图。 |
| 方法 | `StoreSelection<TState, TSelected> GetOrCreateSelection<TSelected>(string key, Func<TState, TSelected> selector, IEqualityComparer<TSelected>? comparer)` | 获取或创建一个带缓存的局部状态选择视图。 对于会被频繁读取的 Model 只读属性，推荐使用该方法复用同一个选择实例。 返回：稳定复用的选择视图实例。 |
| 方法 | `void ClearHistory()` | 清空当前撤销/重做历史，并以当前状态作为新的历史锚点。 |
| 方法 | `void Dispatch<TAction>(TAction action)` | 分发一个 action 并按顺序执行匹配的 reducer。 |
| 方法 | `void Redo()` | 将当前状态前进到下一个历史点。 |
| 方法 | `void RunInBatch(Action batchAction)` | 将多个状态操作合并到一个批处理中执行。 批处理会独占分发门闩 `Store<T>._dispatchGate`，避免并发线程的分发被劫持到当前批次； 批处理内的状态变化会立即提交，通知会在最外层批处理结束后折叠为一次最终回放（若净状态未变化则跳过通知）。 |
| 方法 | `void TimeTravelTo(int historyIndex)` | 跳转到指定索引的历史点。 |
| 方法 | `void Undo()` | 将当前状态回退到上一个历史点。 |
| 方法 | `void UnSubscribe(Action<TState> listener)` | 取消订阅指定监听器。 |

### `StoreBuilder<TState>` {#type-gframework-core-statemanagement-storebuilder-1}

`public sealed class StoreBuilder<TState>`

Store 构建器的默认实现。 该类型用于在 Store 创建之前集中配置比较器、reducer 和中间件，适合模块安装和测试工厂场景。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StoreBuilder()` | — |
| 方法 | `IStore<TState> Build(TState initialState)` | 基于给定初始状态创建一个新的 Store。 返回：已应用当前构建器配置的 Store 实例。 |
| 方法 | `IStoreBuilder<TState> AddReducer<TAction>(Func<TState, TAction, TState> reducer)` | 使用委托快速添加一个 reducer。 返回：当前构建器实例。 |
| 方法 | `IStoreBuilder<TState> AddReducer<TAction>(IReducer<TState, TAction> reducer)` | 添加一个强类型 reducer。 返回：当前构建器实例。 |
| 方法 | `IStoreBuilder<TState> UseMiddleware(IStoreMiddleware<TState> middleware)` | 添加一个 Store 中间件。 返回：当前构建器实例。 |
| 方法 | `IStoreBuilder<TState> WithActionMatching(StoreActionMatchingMode actionMatchingMode)` | 配置 action 匹配策略。 返回：当前构建器实例。 |
| 方法 | `IStoreBuilder<TState> WithComparer(IEqualityComparer<TState> comparer)` | 配置状态比较器。 返回：当前构建器实例。 |
| 方法 | `IStoreBuilder<TState> WithHistoryCapacity(int historyCapacity)` | 配置历史缓冲区容量。 返回：当前构建器实例。 |

### `StoreDispatchedEvent<TState>` {#type-gframework-core-statemanagement-storedispatchedevent-1}

`public sealed class StoreDispatchedEvent<TState>`

表示一条由 Store 分发桥接到 EventBus 的事件。 该事件用于让旧模块在不直接依赖 Store API 的情况下观察 action 分发结果。

> 初始化一个新的 Store 分发桥接事件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StoreDispatchedEvent(StoreDispatchRecord<TState> dispatchRecord)` | 表示一条由 Store 分发桥接到 EventBus 的事件。 该事件用于让旧模块在不直接依赖 Store API 的情况下观察 action 分发结果。 |
| 属性 | `StoreDispatchRecord<TState> DispatchRecord { get; }` | 获取本次桥接对应的 Store 分发记录。 |

### `StoreSelection<TState, TSelected>` {#type-gframework-core-statemanagement-storeselection-2}

`public sealed class StoreSelection<TState, TSelected>`

Store 选择结果的只读绑定视图。 该类型将整棵状态树上的订阅转换为局部状态片段的订阅， 使现有依赖 IReadonlyBindableProperty 的 UI 代码能够平滑复用到 Store 场景中。

> 初始化一个新的 Store 选择视图。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StoreSelection(IReadonlyStore<TState> store, Func<TState, TSelected> selector, IEqualityComparer<TSelected>? comparer, ILogger? observerLogger)` | Store 选择结果的只读绑定视图。 该类型将整棵状态树上的订阅转换为局部状态片段的订阅， 使现有依赖 IReadonlyBindableProperty 的 UI 代码能够平滑复用到 Store 场景中。 |
| 属性 | `TSelected Value { get; }` | 获取当前选择结果。 |
| 方法 | `IDisposable Register(Action<TSelected> onValueChanged)` | 注册选择结果变化监听器。 返回：用于取消订阅的句柄。 |
| 方法 | `IDisposable RegisterWithInitValue(Action<TSelected> action)` | 注册选择结果变化监听器，并立即回放当前值。 在同步锁内原子读取当前值并登记挂起订阅，随后按序排空并发更新再切换为正式订阅，防止漏报或乱序回放。 返回：用于取消订阅的句柄。 |
| 方法 | `void UnRegister(Action<TSelected> onValueChanged)` | 取消注册选择结果变化监听器。 |

### `StoreStateChangedEvent<TState>` {#type-gframework-core-statemanagement-storestatechangedevent-1}

`public sealed class StoreStateChangedEvent<TState>`

表示一条由 Store 状态变更桥接到 EventBus 的事件。 该事件会复用 Store 对订阅通知的折叠语义，因此在批处理中只会发布最终状态。

> 初始化一个新的 Store 状态变更桥接事件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StoreStateChangedEvent(TState state, DateTimeOffset changedAt)` | 表示一条由 Store 状态变更桥接到 EventBus 的事件。 该事件会复用 Store 对订阅通知的折叠语义，因此在批处理中只会发布最终状态。 |
| 属性 | `DateTimeOffset ChangedAt { get; }` | 获取该状态对外广播的时间。 |
| 属性 | `TState State { get; }` | 获取最新状态快照。 |

## `GFramework.Core.Time` {#ns-gframework-core-time}

### `SystemTimeProvider` {#type-gframework-core-time-systemtimeprovider}

`public sealed class SystemTimeProvider`

系统时间提供者，返回真实的系统时间

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SystemTimeProvider()` | — |
| 属性 | `DateTime UtcNow { get; }` | 获取当前 UTC 时间 |

### `TimeProviderTimeSource` {#type-gframework-core-time-timeprovidertimesource}

`public sealed class TimeProviderTimeSource`

基于 `TimeProvider` 单调时间戳的 `ITimeSource` 实现，无需外部引擎依赖。

> 首次调用 `TimeProviderTimeSource.Update()` 仅建立时间戳基准并将 `TimeProviderTimeSource.DeltaTime` 置为 `0`； 后续调用按单调经过时间推进，若底层时钟发生回拨则将增量钳制为 `0`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TimeProviderTimeSource(TimeProvider? timeProvider)` | 基于 `TimeProvider` 单调时间戳的 `ITimeSource` 实现，无需外部引擎依赖。 |
| 属性 | `double CurrentTime { get; }` | 继承自基类或接口文档。 |
| 属性 | `double DeltaTime { get; }` | 继承自基类或接口文档。 |
| 方法 | `void Update()` | 继承自基类或接口文档。 |

## `GFramework.Core.Utility.Numeric` {#ns-gframework-core-utility-numeric}

### `NumericDisplay` {#type-gframework-core-utility-numeric-numericdisplay}

`public static class NumericDisplay`

数值显示静态入口。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `string Format(object value, NumericFormatOptions? options)` | 将运行时数值对象格式化为展示字符串。 |
| 方法 | `string Format<T>(T value, NumericFormatOptions? options)` | 将数值格式化为展示字符串。 |
| 方法 | `string FormatCompact(object value, int maxDecimalPlaces, IFormatProvider? formatProvider)` | 使用默认紧凑风格格式化运行时数值对象。 |
| 方法 | `string FormatCompact<T>(T value, int maxDecimalPlaces, IFormatProvider? formatProvider)` | 使用默认紧凑风格格式化数值。 |

### `NumericDisplayFormatter` {#type-gframework-core-utility-numeric-numericdisplayformatter}

`public sealed class NumericDisplayFormatter`

默认数值显示格式化器。

> 初始化数值显示格式化器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `NumericDisplayFormatter()` | 初始化默认数值显示格式化器。 |
| 构造函数 | `NumericDisplayFormatter(INumericFormatRule defaultRule)` | 默认数值显示格式化器。 |
| 方法 | `string Format(object value, NumericFormatOptions? options)` | 将运行时数值对象格式化为展示字符串。 返回：格式化后的字符串。 |
| 方法 | `string Format<T>(T value, NumericFormatOptions? options)` | 继承自基类或接口文档。 |

### `NumericSuffixFormatRule` {#type-gframework-core-utility-numeric-numericsuffixformatrule}

`public sealed class NumericSuffixFormatRule`

基于后缀阈值表的数值缩写规则。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `NumericSuffixFormatRule(string name, IEnumerable<NumericSuffixThreshold> thresholds)` | 初始化后缀缩写规则。 |
| 属性 | `NumericSuffixFormatRule InternationalCompact { get; }` | 默认国际缩写规则，使用标准的K、M、B、T后缀表示千、百万、十亿、万亿。 |
| 属性 | `string Name { get; }` | 获取此格式化规则的名称。 |
| 方法 | `bool TryFormat<T>(T value, NumericFormatOptions options, out string result)` | 尝试将指定的数值按照当前规则进行格式化。 返回：如果格式化成功则返回true；如果输入无效或格式化失败则返回false |
