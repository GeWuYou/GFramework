---
title: "GFramework.Core.Abstractions API 参考"
description: "GeWuYou.GFramework.Core.Abstractions 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Core.Abstractions"
doc_type: "reference"
generated: true
---

# GFramework.Core.Abstractions API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Core.Abstractions` |
| 程序集 | `GFramework.Core.Abstractions` |
| 目标框架 | `netstandard2.1` |
| 命名空间数 | 25 |
| 已记录类型数 | 116 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Core.Abstractions.Architectures`](#ns-gframework-core-abstractions-architectures) | 5 |
| [`GFramework.Core.Abstractions.Bases`](#ns-gframework-core-abstractions-bases) | 4 |
| [`GFramework.Core.Abstractions.Concurrency`](#ns-gframework-core-abstractions-concurrency) | 4 |
| [`GFramework.Core.Abstractions.Coroutine`](#ns-gframework-core-abstractions-coroutine) | 9 |
| [`GFramework.Core.Abstractions.Data`](#ns-gframework-core-abstractions-data) | 1 |
| [`GFramework.Core.Abstractions.Diagnostics`](#ns-gframework-core-abstractions-diagnostics) | 15 |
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
| [`GFramework.Core.Abstractions.Storage`](#ns-gframework-core-abstractions-storage) | 1 |
| [`GFramework.Core.Abstractions.Time`](#ns-gframework-core-abstractions-time) | 1 |
| [`GFramework.Core.Abstractions.Utility.Numeric`](#ns-gframework-core-abstractions-utility-numeric) | 5 |
| [`GFramework.Core.Abstractions.Versioning`](#ns-gframework-core-abstractions-versioning) | 1 |
| [`System.Runtime.CompilerServices`](#ns-system-runtime-compilerservices) | 1 |

## `GFramework.Core.Abstractions.Architectures` {#ns-gframework-core-abstractions-architectures}

### `ArchitecturePhaseChangedEventArgs` {#type-gframework-core-abstractions-architectures-architecturephasechangedeventargs}

An observation of one architecture's operation state.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ArchitecturePhaseChangedEventArgs(ArchitecturePhase phase)` | An observation of one architecture's operation state. |
| 属性 | `Phase` | The newly entered state. |

### `IArchitecture` {#type-gframework-core-abstractions-architectures-iarchitecture}

Optional owner of one service provider and an explicitly ordered startup/stop operation.

> Business objects receive their dependencies directly; only composition roots should resolve through Services.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Services` | Root service access, including standard keyed resolution; rejected before build and during external stop. |
| 方法 | `WaitUntilReadyAsync()` | Waits for startup, including failure cleanup; cancellation and failure remain observable. 返回：The unique readiness result. |

### `IArchitectureConfiguration` {#type-gframework-core-abstractions-architectures-iarchitectureconfiguration}

Optional instance configuration; container and lifecycle safety cannot be disabled.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `LoggerProperties` | The externally owned logger factory, or null for a framework-owned instance factory. |

### `IArchitectureModule` {#type-gframework-core-abstractions-architectures-iarchitecturemodule}

Groups service descriptions without performing activation, IO, or process-wide registration.

> Runtime work belongs to explicitly registered components, not to a second module lifecycle.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ConfigureServices(IServiceCollection services)` | Adds this module's descriptions to the current composition root. |

### `IAsyncArchitectureHost` {#type-gframework-core-abstractions-architectures-iasyncarchitecturehost}

Declares that a composition root requires asynchronous host attachment.

> Implement explicitly on asynchronous hosts. Architecture invokes this capability once, after components start; callers must use InitializeAsync. Thread-affine hosts dispatch their own native operations. Ordinary business services do not implement this interface.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `StartHostAsync(CancellationToken cancellationToken)` | Attaches the host after component startup and before readiness is published. 返回：Completion of required host setup; failures trigger normal startup rollback. |

## `GFramework.Core.Abstractions.Bases` {#ns-gframework-core-abstractions-bases}

### `IHasKey<TKey>` {#type-gframework-core-abstractions-bases-ihaskey-1}

定义具有键值访问能力的接口契约

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Key` | 获取对象的键值 |

### `IKeyValue<TKey, TValue>` {#type-gframework-core-abstractions-bases-ikeyvalue-2}

表示键值对的接口，定义了通用的键值对数据结构契约

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Key` | 获取键值对中的键 |
| 属性 | `Value` | 获取键值对中的值 |

### `IPrioritized` {#type-gframework-core-abstractions-bases-iprioritized}

定义具有优先级的对象接口。 数值越小优先级越高，越先执行。 用于控制服务、系统等组件的执行顺序。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Priority` | 获取优先级值。 数值越小优先级越高。 默认优先级为 0。 建议范围：-1000 到 1000。 |

### `PriorityGroup` {#type-gframework-core-abstractions-bases-prioritygroup}

预定义的优先级分组常量

> 提供标准化的优先级值，用于统一管理系统、服务等组件的执行顺序。 优先级值越小，优先级越高（负数表示高优先级）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Critical` | 关键优先级 - 最高优先级，用于核心系统和基础设施 |
| 字段 | `Deferred` | 延迟优先级 - 最低优先级，用于可延迟执行的系统 |
| 字段 | `High` | 高优先级 - 用于重要但非核心的系统 |
| 字段 | `Low` | 低优先级 - 用于非关键系统 |
| 字段 | `Normal` | 普通优先级 - 默认优先级 |

## `GFramework.Core.Abstractions.Concurrency` {#ns-gframework-core-abstractions-concurrency}

### `IAsyncKeyLockManager` {#type-gframework-core-abstractions-concurrency-iasynckeylockmanager}

异步键锁管理器接口，提供基于键的细粒度锁机制

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `AcquireLock(string key)` | 同步获取指定键的锁（兼容性方法） 返回：锁句柄，使用 using 自动释放 |
| 方法 | `AcquireLockAsync(string key, CancellationToken cancellationToken)` | 异步获取指定键的锁（推荐使用） 返回：锁句柄，使用 await using 自动释放 |
| 方法 | `GetActiveLocks()` | 获取当前活跃的锁信息（用于调试） 返回：键到锁信息的只读字典 |
| 方法 | `GetStatistics()` | 获取锁管理器的统计信息 返回：统计信息快照 |

### `IAsyncLockHandle` {#type-gframework-core-abstractions-concurrency-iasynclockhandle}

异步锁句柄接口，支持 await using 语法

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `AcquiredTicks` | 锁获取时的时间戳（Environment.TickCount64） |
| 属性 | `Key` | 锁的键 |

### `LockInfo` {#type-gframework-core-abstractions-concurrency-lockinfo}

锁信息（用于调试）

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Key` | 锁的键。 |
| 属性 | `LastAccessTicks` | 最后访问时间戳（Environment.TickCount64）。 |
| 属性 | `ReferenceCount` | 当前引用计数。 |
| 属性 | `WaitingCount` | 等待队列长度（近似值）。 注意：这是一个基于 SemaphoreSlim.CurrentCount 的近似指示器， 当 CurrentCount == 0 时表示锁被持有且可能有等待者，返回 1； 否则返回 0。这不是精确的等待者数量，仅用于调试参考。 |

### `LockStatistics` {#type-gframework-core-abstractions-concurrency-lockstatistics}

锁统计信息

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ActiveLockCount` | 当前活跃的锁数量 |
| 属性 | `TotalAcquired` | 累计获取锁的次数 |
| 属性 | `TotalCleaned` | 累计清理的锁数量 |
| 属性 | `TotalReleased` | 累计释放锁的次数 |

## `GFramework.Core.Abstractions.Coroutine` {#ns-gframework-core-abstractions-coroutine}

### `CoroutineCompletionStatus` {#type-gframework-core-abstractions-coroutine-coroutinecompletionstatus}

表示协程的最终完成结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Cancelled` | 协程被外部终止、清空或取消令牌中断。 |
| 字段 | `Completed` | 协程自然执行结束。 |
| 字段 | `Faulted` | 协程在推进过程中抛出了异常。 |
| 字段 | `Unknown` | 调度器无法确认该句柄的最终结果。 这通常意味着句柄无效，或者句柄对应的历史结果已经不可用。 |

### `CoroutineExecutionStage` {#type-gframework-core-abstractions-coroutine-coroutineexecutionstage}

表示协程调度器当前所处的执行阶段。

> SwitchTo 指令显式切换阶段；切换后留在目标阶段，直至再次切换。 宿主须声明支持的阶段，并在对应的主线程回调中推进。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Deferred` | 宿主延迟调用阶段，不承诺渲染已经完成。 |
| 字段 | `FixedUpdate` | 固定更新阶段。 仅与固定步相关的等待指令会在该阶段完成。 |
| 字段 | `Update` | 默认更新阶段。 普通时间等待、下一帧等待以及大多数条件等待都会在该阶段推进。 |

### `CoroutineFailurePolicy` {#type-gframework-core-abstractions-coroutine-coroutinefailurepolicy}

Failure propagation between tasks with a common owner; cancellation always flows downwards.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `FailFast` | A failing child fails its flow and cancels its siblings. |
| 字段 | `Supervisor` | Independent tasks retain their results; one failure does not cancel siblings. |

### `CoroutinePriority` {#type-gframework-core-abstractions-coroutine-coroutinepriority}

协程优先级枚举 定义协程的执行优先级，高优先级的协程会优先执行

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `High` | 高优先级 |
| 字段 | `Highest` | 最高优先级 |
| 字段 | `Low` | 低优先级 |
| 字段 | `Lowest` | 最低优先级 |
| 字段 | `Normal` | 普通优先级（默认） |

### `CoroutineState` {#type-gframework-core-abstractions-coroutine-coroutinestate}

表示协程的执行状态枚举

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Cancelled` | 协程已被取消 |
| 字段 | `Completed` | 协程已完成执行 |
| 字段 | `Paused` | 协程已暂停 |
| 字段 | `Running` | 协程正在运行中 |

### `ICoroutineCancellationSource` {#type-gframework-core-abstractions-coroutine-icoroutinecancellationsource}

为协程枚举器提供额外的生命周期取消来源，供任意宿主通过统一调度入口绑定。

> 调度器在接收枚举器或工厂结果后、执行第一步前读取令牌并拥有其取消注册。 取消来源仍由实现方管理；取消回调只排队终止请求，不在来源线程操作宿主对象。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `CancellationToken` | 获取该枚举器额外绑定的生命周期令牌。返回值应稳定，读取不得启动业务操作。 |

### `ICoroutineStatistics` {#type-gframework-core-abstractions-coroutine-icoroutinestatistics}

协程统计信息接口 提供协程执行的性能统计数据

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ActiveCount` | 获取当前活跃协程数量 |
| 属性 | `AverageExecutionTimeMs` | 获取协程平均执行时间（毫秒） |
| 属性 | `AverageLifetimeMs` | 完成协程的平均存活时间，包含等待和暂停，单位毫秒。 |
| 属性 | `LastUpdateElapsedMs` | 最近一次阶段推进的实际调度耗时，单位毫秒。 |
| 属性 | `MaxExecutionTimeMs` | 获取协程最大执行时间（毫秒） |
| 属性 | `MaxLifetimeMs` | 完成协程的最大存活时间，单位毫秒。 |
| 属性 | `PausedCount` | 获取当前暂停协程数量 |
| 属性 | `TotalCancelled` | 取消结束的协程总数。 |
| 属性 | `TotalCompleted` | 获取总协程完成数量 |
| 属性 | `TotalFailed` | 获取总协程失败数量 |
| 属性 | `TotalStarted` | 获取总协程启动数量 |
| 方法 | `GenerateReport()` | 生成统计报告 返回：格式化的统计报告字符串 |
| 方法 | `GetCountByPriority(CoroutinePriority priority)` | 获取按优先级分组的协程数量 返回：指定优先级的协程数量 |
| 方法 | `GetCountByTag(string tag)` | 获取按标签分组的协程数量 返回：指定标签的协程数量 |
| 方法 | `Reset()` | 重置统计数据 |

### `ITimeSource` {#type-gframework-core-abstractions-coroutine-itimesource}

时间源接口，提供当前时间、时间增量以及更新功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `CurrentTime` | 获取当前时间 |
| 属性 | `DeltaTime` | 获取时间增量（上一帧到当前帧的时间差） |
| 方法 | `Update()` | 更新时间源的状态 |

### `IYieldInstruction` {#type-gframework-core-abstractions-coroutine-iyieldinstruction}

定义一个可等待指令的接口，用于协程系统中的异步操作控制

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IsDone` | 获取当前等待指令是否已完成执行 |
| 方法 | `Update(double deltaTime)` | 每帧由调度器调用，用于更新当前等待指令的状态 |

## `GFramework.Core.Abstractions.Data` {#ns-gframework-core-abstractions-data}

### `ILoadableFrom<T>` {#type-gframework-core-abstractions-data-iloadablefrom-1}

定义从指定类型数据源加载数据的接口

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `LoadFrom(T source)` | 从指定的数据源加载数据到当前对象 |

## `GFramework.Core.Abstractions.Diagnostics` {#ns-gframework-core-abstractions-diagnostics}

### `DiagnosticBundleBudgetOptions` {#type-gframework-core-abstractions-diagnostics-diagnosticbundlebudgetoptions}

自包含诊断压缩包的体积硬预算与分层裁剪策略配置。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `DroppablePrefixes` | 获取或设置超出预算时按先后顺序优先整体移除的压缩包内路径前缀（默认优先移除 `recent_sessions/`）。 |
| 属性 | `FallbackTailMaxChars` | 获取或设置对可截断大日志条目保留的尾部最大字符数（默认 48 KiB 字符）。 |
| 属性 | `MaxBundleBytes` | 获取或设置诊断压缩包的目标最大字节数（默认 512 KiB）。 |
| 属性 | `TrimmableEntryPaths` | 获取或设置移除前缀后仍超出预算时按尾部截断的条目相对路径列表（默认截断 `godot_engine.log`）。 |

### `DiagnosticBundleEntry` {#type-gframework-core-abstractions-diagnostics-diagnosticbundleentry}

诊断包中的单个 UTF-8 文本条目。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DiagnosticBundleEntry(string EntryPath, string Content)` | 诊断包中的单个 UTF-8 文本条目。 |
| 属性 | `Content` | 条目 UTF-8 文本内容。 |
| 属性 | `EntryPath` | 压缩包内的相对路径（如 `summary.txt` 或 `logs/warnings.log`）。 |

### `DiagnosticEventEntry` {#type-gframework-core-abstractions-diagnostics-diagnosticevententry}

单条带单调序列号的结构化诊断事件条目（用于记录脱敏后的领域、存档、设置或崩溃事件）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DiagnosticEventEntry(long Sequence, DateTime TimestampUtc, string Category, string Severity, string Message)` | 单条带单调序列号的结构化诊断事件条目（用于记录脱敏后的领域、存档、设置或崩溃事件）。 |
| 属性 | `Category` | 事件分类名称（如 Storage、Settings、Crash）。 |
| 属性 | `Message` | 已脱敏的事件说明文本。 |
| 属性 | `Sequence` | 单调递增事件序列号。 |
| 属性 | `Severity` | 事件严重级别（如 Info、Warning、Error、Fatal）。 |
| 属性 | `TimestampUtc` | 记录时刻的 UTC 时间戳。 |

### `DiagnosticExportWatermarkSnapshot` {#type-gframework-core-abstractions-diagnostics-diagnosticexportwatermarksnapshot}

单调递增的诊断包导出水位游标快照，用于标记相邻两次导出之间的增量边界。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DiagnosticExportWatermarkSnapshot(int ExportIndex, DateTime? LastExportedUtc, long LastExportedAlertSequence, long LastExportedHitchSequence, long LastExportedEventSequence, long LastEngineLogByteOffset)` | 单调递增的诊断包导出水位游标快照，用于标记相邻两次导出之间的增量边界。 |
| 属性 | `ExportIndex` | 当前导出序号（尚未导出时为 `0`）。 |
| 属性 | `LastEngineLogByteOffset` | 最近一次导出时引擎活动日志已读取到的字节偏移量。 |
| 属性 | `LastExportedAlertSequence` | 最近一次导出已覆盖的告警计数/序列号。 |
| 属性 | `LastExportedEventSequence` | 最近一次导出已覆盖的结构化诊断事件序列号。 |
| 属性 | `LastExportedHitchSequence` | 最近一次导出已覆盖的卡顿样本序列号。 |
| 属性 | `LastExportedUtc` | 最近一次成功导出的 UTC 时间；尚未导出时为 `null`。 |

### `FrameHistogramSnapshot` {#type-gframework-core-abstractions-diagnostics-framehistogramsnapshot}

8 桶帧耗时直方图与分位统计不可变快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FrameHistogramSnapshot(long TotalFrames, IReadOnlyList<string> BucketLabels, IReadOnlyList<long> BucketCounts, double P50Ms, double P95Ms, double P99Ms, double MaxMs)` | 8 桶帧耗时直方图与分位统计不可变快照。 |
| 属性 | `BucketCounts` | 与 `BucketLabels` 对应的各桶累计帧数。 |
| 属性 | `BucketLabels` | 各耗时桶的人类可读区间标签。 |
| 属性 | `MaxMs` | 观测到的历史最大帧耗时（毫秒）。 |
| 属性 | `P50Ms` | 滚动窗口 P50 帧耗时（毫秒）。 |
| 属性 | `P95Ms` | 滚动窗口 P95 帧耗时（毫秒）。 |
| 属性 | `P99Ms` | 滚动窗口 P99 帧耗时（毫秒）。 |
| 属性 | `TotalFrames` | 自启动或重置以来累计记录的帧数。 |

### `IDiagnosticBundleWriter` {#type-gframework-core-abstractions-diagnostics-idiagnosticbundlewriter}

自包含诊断压缩包写入器契约。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `WriteZip(string outputPath, IEnumerable<DiagnosticBundleEntry> entries)` | 将给定诊断条目集合安全打包写入目标 ZIP 文件。 返回：生成的压缩文件字节大小。 |

### `IRuntimePerformanceMonitor` {#type-gframework-core-abstractions-diagnostics-iruntimeperformancemonitor}

通用的运行时帧性能监控与看门狗告警契约。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IsDetailedScopeSamplingActive` | 获取当前是否应执行细分阶段计时采样。 |
| 属性 | `IsEnabled` | 获取当前监控是否处于启用状态（无分配热路径只读访问）。 |
| 属性 | `IsSuppressed` | 获取当前是否处于任意抑制源生效状态（如场景切换或窗口失焦）。 |
| 属性 | `Options` | 获取当前生效的配置快照。 |
| 方法 | `BeginScope(string scopeName)` | 开启一个零稳态分配的阶段计时作用域。 返回：作用域结束时自动提交耗时的令牌。 |
| 方法 | `CaptureSnapshot()` | 采集当前滚动统计、细分阶段、指标与近期告警的不可变快照。 返回：不可变性能快照。 |
| 方法 | `Configure(Action<RuntimePerformanceOptions> configure)` | 热更新运行时监控开关与阈值。 |
| 方法 | `EndScope(string scopeName, long startTimestamp)` | 结束由 `IRuntimePerformanceMonitor.BeginScope(string)` 开启的阶段计时作用域并提交耗时。 |
| 方法 | `RecordFrame(double frameDeltaSeconds)` | 提交一帧的持续时长（秒），更新滚动统计、提交当帧阶段数据并评估告警规则。 |
| 方法 | `RecordScope(string scopeName, long elapsedTimestampTicks)` | 直接提交某阶段在高精度计时器下的耗时刻度差。 |
| 方法 | `Reset()` | 清空滚动窗口、阶段累计数据与告警历史。 |
| 方法 | `Resume(string reason)` | 移除指定抑制原因；全部抑制解除后附加宽限帧以过滤恢复首帧跳变。 |
| 方法 | `SetGauge(string key, double value)` | 更新或注册一个数值型运行时诊断指标（键首次注册后稳态零分配）。 |
| 方法 | `Suppress(string reason)` | 压入一个告警抑制原因，期间跳过告警评估。 |
| 事件 | `AlertRaised` | 当性能看门狗触发告警时触发。 |

### `LatencyCounterSnapshot` {#type-gframework-core-abstractions-diagnostics-latencycountersnapshot}

单类低频关键操作（如存档导出、序列化写盘、关卡生成、字形预热）的耗时统计不可变快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LatencyCounterSnapshot(string Name, long Count, double AverageMs, double P95Ms, double MaxMs)` | 单类低频关键操作（如存档导出、序列化写盘、关卡生成、字形预热）的耗时统计不可变快照。 |
| 属性 | `AverageMs` | 累计平均耗时（毫秒）。 |
| 属性 | `Count` | 累计采样次数。 |
| 属性 | `MaxMs` | 历史观测峰值耗时（毫秒）。 |
| 属性 | `Name` | 操作名称标识。 |
| 属性 | `P95Ms` | 近期滚动窗口 P95 耗时（毫秒）。 |

### `PerformanceAlert` {#type-gframework-core-abstractions-diagnostics-performancealert}

单条运行时性能异常告警记录。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PerformanceAlert(DateTime TimestampUtc, PerformanceAlertKind Kind, double FrameMs, double AverageFrameMs, double P95FrameMs, double Fps, string TopScopeName, double TopScopeMs, string Message)` | 单条运行时性能异常告警记录。 |
| 属性 | `AverageFrameMs` | 当前滚动窗口平均帧耗时（毫秒）。 |
| 属性 | `Fps` | 基于窗口平均帧耗时估算的帧率。 |
| 属性 | `FrameMs` | 触发帧耗时（毫秒）。 |
| 属性 | `Kind` | 告警类别。 |
| 属性 | `Message` | 格式化后的单行告警日志。 |
| 属性 | `P95FrameMs` | 当前滚动窗口 P95 帧耗时（毫秒）。 |
| 属性 | `TimestampUtc` | 触发告警的 UTC 时间戳。 |
| 属性 | `TopScopeMs` | 当帧最耗时阶段耗时（毫秒）。 |
| 属性 | `TopScopeName` | 当帧最耗时阶段名称（无细分采样时为空字符串）。 |

### `PerformanceAlertEventArgs` {#type-gframework-core-abstractions-diagnostics-performancealerteventargs}

性能看门狗告警事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PerformanceAlertEventArgs(PerformanceAlert alert)` | 性能看门狗告警事件参数。 |
| 属性 | `Alert` | 获取触发的性能告警记录。 |

### `PerformanceAlertKind` {#type-gframework-core-abstractions-diagnostics-performancealertkind}

运行时性能看门狗告警类型。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `FrameSpike` | 单帧耗时超过常规尖峰阈值。 |
| 字段 | `GcSpike` | 单帧垃圾回收或托管内存分配突发超标。 |
| 字段 | `ScopeBudgetExceeded` | 单个细分阶段耗时超出预算阈值。 |
| 字段 | `SevereFrameSpike` | 单帧耗时超过严重卡顿阈值。 |
| 字段 | `SustainedDegradation` | 滚动窗口平均帧耗时持续超标。 |

### `PerformanceScopeStats` {#type-gframework-core-abstractions-diagnostics-performancescopestats}

单个性能阶段的滚动耗时统计（包含含子作用域的包容耗时与扣除嵌套子作用域后的独占耗时）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PerformanceScopeStats(string Name, double LastMs, double AverageMs, double MaxMs, long SampleCount)` | 单个性能阶段的滚动耗时统计（包含含子作用域的包容耗时与扣除嵌套子作用域后的独占耗时）。 |
| 属性 | `AverageMs` | 累计平均包容耗时（毫秒）。 |
| 属性 | `ExclusiveAverageMs` | 获取累计平均扣除嵌套子作用域后的独占耗时（毫秒）。 |
| 属性 | `ExclusiveLastMs` | 获取最近一次记录扣除嵌套子作用域后的独占耗时（毫秒）。 |
| 属性 | `ExclusiveMaxMs` | 获取观测到的峰值独占耗时（毫秒）。 |
| 属性 | `LastMs` | 最近一次记录的包容耗时（毫秒）。 |
| 属性 | `MaxMs` | 观测到的峰值包容耗时（毫秒）。 |
| 属性 | `Name` | 阶段标识名。 |
| 属性 | `SampleCount` | 累计采样次数。 |

### `PerformanceScopeToken` {#type-gframework-core-abstractions-diagnostics-performancescopetoken}

基于值类型的零稳态分配阶段计时句柄，配合 `using` 块在结束时通知监控器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PerformanceScopeToken(IRuntimePerformanceMonitor monitor, string scopeName, long startTimestamp)` | 基于值类型的零稳态分配阶段计时句柄，配合 `using` 块在结束时通知监控器。 |
| 方法 | `Dispose()` | 结束作用域并将起始刻度回传至监控器。 |

### `RuntimePerformanceOptions` {#type-gframework-core-abstractions-diagnostics-runtimeperformanceoptions}

运行时性能监控器与看门狗告警配置。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `AlwaysTrackGcDeltas` | 获取或设置是否在每帧始终以零分配开销采集 Gen0/Gen1/Gen2 GC 次数增量（默认开启）； 仅当 `RuntimePerformanceOptions.GcTrackingEnabled` 为 `true` 时才会触发 `GcSpike` 告警与分配字节追踪。 |
| 属性 | `AutoLogWarnings` | 获取或设置触发告警时是否自动输出警告日志（默认开启）。 |
| 属性 | `DetailedScopesEnabled` | 获取或设置是否启用细分阶段耗时采样（默认关闭，可按需开启）。 |
| 属性 | `Enabled` | 获取或设置是否启用低消耗帧监控（默认开启）。 |
| 属性 | `GcAllocAlertBytesPerFrame` | 获取或设置单帧托管堆分配告警阈值（字节，默认 512 KiB）。 |
| 属性 | `GcTrackingEnabled` | 获取或设置是否启用 GC 回收计数与托管内存分配告警采样（默认关闭，开启后参与 `GcSpike` 告警与每帧分配字节统计）。 |
| 属性 | `MaxAlertHistory` | 获取或设置告警历史环形缓冲区保留上限（默认 200 条）。 |
| 属性 | `RollingWindowFrames` | 获取或设置滚动统计窗口帧数（默认 120 帧，范围 16..1200）。 |
| 属性 | `ScopeBudgetMs` | 获取或设置单个细分阶段的预算告警阈值（毫秒，默认 12.0ms）。 |
| 属性 | `SevereSpikeFrameMs` | 获取或设置单帧严重卡顿告警阈值（毫秒，默认 50.0ms）。 |
| 属性 | `SpikeAlertCooldownSeconds` | 获取或设置尖峰、阶段预算与 GC 告警的冷却间隔（秒，默认 3.0 秒）。 |
| 属性 | `SpikeFrameMs` | 获取或设置单帧常规尖峰告警阈值（毫秒，默认 33.3ms）。 |
| 属性 | `StartupWarmupFrames` | 获取或设置启动预热帧数（默认 0，范围 0..600）；预热期间忽略帧样本与告警，避免冷启动阶段触发误报。 |
| 属性 | `SustainedAlertCooldownSeconds` | 获取或设置持续劣化告警的冷却间隔（秒，默认 8.0 秒）。 |
| 属性 | `SustainedAvgFrameMs` | 获取或设置持续劣化判定的平均帧耗时阈值（毫秒，默认 22.0ms）。 |
| 属性 | `SustainedDurationSeconds` | 获取或设置触发持续劣化告警所需的连续超标时长（秒，默认 3.0 秒）。 |

### `RuntimePerformanceSnapshot` {#type-gframework-core-abstractions-diagnostics-runtimeperformancesnapshot}

运行时性能指标的不可变快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RuntimePerformanceSnapshot(DateTime CapturedAtUtc, int SampledFrames, long TotalFrames, double LastFrameMs, double AverageFrameMs, double P95FrameMs, double MaxFrameMs, double EstimatedFps, int GcGen0Delta, int GcGen1...` | 运行时性能指标的不可变快照。 |
| 属性 | `AllocatedBytesLastFrame` | 最近一帧托管堆分配估算字节数。 |
| 属性 | `AverageFrameMs` | 窗口平均帧耗时（毫秒）。 |
| 属性 | `CapturedAtUtc` | 快照采样 UTC 时间。 |
| 属性 | `EstimatedFps` | 根据平均帧耗时估算的帧率。 |
| 属性 | `Gauges` | 当前外部上报的指标键值对。 |
| 属性 | `GcGen0Delta` | 最近一帧 Gen0 GC 增量。 |
| 属性 | `GcGen1Delta` | 最近一帧 Gen1 GC 增量。 |
| 属性 | `GcGen2Delta` | 最近一帧 Gen2 GC 增量。 |
| 属性 | `LastFrameMs` | 最近一帧耗时（毫秒）。 |
| 属性 | `MaxFrameMs` | 窗口最大帧耗时（毫秒）。 |
| 属性 | `P95FrameMs` | 窗口 P95 帧耗时（毫秒）。 |
| 属性 | `RecentAlerts` | 最近保留的告警历史记录。 |
| 属性 | `SampledFrames` | 当前滚动窗口内已采集帧数。 |
| 属性 | `Scopes` | 按平均耗时降序排列的细分阶段统计。 |
| 属性 | `TotalAlertCount` | 累计触发告警次数。 |
| 属性 | `TotalFrames` | 监控器自启动或重置以来累计帧数。 |

## `GFramework.Core.Abstractions.Enums` {#ns-gframework-core-abstractions-enums}

### `ArchitecturePhase` {#type-gframework-core-abstractions-enums-architecturephase}

Observable architecture operation state; component order is independent of business naming.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Configuring` | Only service descriptions may be added. |
| 字段 | `Created` | No initialization has been attempted. |
| 字段 | `Faulted` | Startup or shutdown failed; this architecture cannot restart. |
| 字段 | `Initializing` | The unique provider exists and explicit participants are starting. |
| 字段 | `Ready` | Components and host are ready to accept work. |
| 字段 | `Stopped` | All cleanup attempts have completed successfully. |
| 字段 | `Stopping` | New external resolutions are rejected and cleanup is in progress. |

## `GFramework.Core.Abstractions.Events` {#ns-gframework-core-abstractions-events}

### `EventContext<T>` {#type-gframework-core-abstractions-events-eventcontext-1}

事件上下文，包装事件数据并提供控制方法

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `EventContext(T)` | 事件上下文，包装事件数据并提供控制方法 |
| 属性 | `Data` | 事件数据 |
| 属性 | `IsHandled` | 事件是否已被处理 |
| 方法 | `MarkAsHandled()` | 标记事件为已处理，停止后续传播（仅对 UntilHandled 模式有效） |

### `EventPropagation` {#type-gframework-core-abstractions-events-eventpropagation}

事件传播模式

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `All` | 传播到所有处理器 |
| 字段 | `Highest` | 仅传播到最高优先级的处理器 |
| 字段 | `UntilHandled` | 传播直到某个处理器标记为已处理 |

### `IEvent` {#type-gframework-core-abstractions-events-ievent}

事件接口，定义了事件注册的基本功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Register(Action onEvent)` | 注册事件处理函数 返回：用于取消注册的句柄对象 |

### `IEventBus` {#type-gframework-core-abstractions-events-ieventbus}

Instance-local synchronous notifications delivered on the publishing thread.

> Each publication snapshots registrations. Callback exceptions stop delivery and propagate.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Publish<T>(T value, EventPropagation propagation)` | Publish to ordinary and priority subscribers in one channel. |
| 方法 | `Subscribe<T>(Action<T> handler, int priority)` | Subscribe until the token is disposed; higher priorities run first, ties retain insertion order. 返回：An independently owned idempotent token. |
| 方法 | `SubscribeWithContext<T>(Action<EventContext<T>> handler, int priority)` | Subscribe with access to this publication's handled flag. 返回：An independently owned idempotent token. |

### `IEventFilter<T>` {#type-gframework-core-abstractions-events-ieventfilter-1}

事件过滤器接口 用于在事件触发前进行条件判断，决定是否允许事件传递给监听器

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ShouldFilter(T eventData)` | 判断事件是否应该被过滤（阻止传递） 返回：如果返回 true，则事件被过滤（不传递给监听器）；如果返回 false，则允许传递 |

### `IEventStatistics` {#type-gframework-core-abstractions-events-ieventstatistics}

事件统计信息接口 提供事件系统的性能统计数据

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ActiveEventTypes` | 获取当前活跃的事件类型数量 |
| 属性 | `ActiveListeners` | 获取当前活跃的监听器总数 |
| 属性 | `TotalFailed` | 获取总事件处理失败数量 |
| 属性 | `TotalHandled` | 获取总事件处理数量（监听器调用次数） |
| 属性 | `TotalPublished` | 获取总事件发布数量 |
| 方法 | `GenerateReport()` | 生成统计报告 返回：格式化的统计报告字符串 |
| 方法 | `GetListenerCount(string eventType)` | 获取指定事件类型的监听器数量 返回：监听器数量 |
| 方法 | `GetPublishCount(string eventType)` | 获取指定事件类型的发布次数 返回：发布次数 |
| 方法 | `Reset()` | 重置统计数据 |

## `GFramework.Core.Abstractions.Lifecycle` {#ns-gframework-core-abstractions-lifecycle}

### `IAsyncDestroyable` {#type-gframework-core-abstractions-lifecycle-iasyncdestroyable}

定义异步销毁接口，用于需要异步清理资源的组件

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `DestroyAsync()` | 异步销毁方法，在组件关闭时调用 返回：表示异步销毁操作的任务 |

### `IAsyncInitializable` {#type-gframework-core-abstractions-lifecycle-iasyncinitializable}

定义异步初始化接口，用于需要异步初始化的组件或服务

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `InitializeAsync(CancellationToken cancellationToken)` | 异步初始化方法，用于执行组件或服务的异步初始化逻辑 返回：表示异步初始化操作的Task |

### `IAsyncLifecycle` {#type-gframework-core-abstractions-lifecycle-iasynclifecycle}

定义异步生命周期接口，组合了异步初始化和异步销毁

### `IDestroyable` {#type-gframework-core-abstractions-lifecycle-idestroyable}

可销毁接口，为需要资源清理的组件提供标准销毁能力

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Destroy()` | 销毁组件并释放资源 |

### `IInitializable` {#type-gframework-core-abstractions-lifecycle-iinitializable}

可初始化接口，为需要初始化的组件提供标准初始化能力

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Initialize()` | 初始化组件 |

### `ILifecycle` {#type-gframework-core-abstractions-lifecycle-ilifecycle}

完整生命周期接口，组合了初始化和销毁能力

## `GFramework.Core.Abstractions.Localization` {#ns-gframework-core-abstractions-localization}

### `ILocalizationFormatter` {#type-gframework-core-abstractions-localization-ilocalizationformatter}

本地化格式化器接口

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Name` | 格式化器名称 |
| 方法 | `TryFormat(string format, object value, IFormatProvider provider, ref string result)` | 尝试格式化值 返回：是否成功格式化 |

### `ILocalizationService` {#type-gframework-core-abstractions-localization-ilocalizationservice}

引擎无关的统一本地化服务契约：负责 locale 状态管理、语言切换通知、 键查询与复合格式化、结构化 `LocalizedMessage` 递归解析、单复数查询与自定义格式化器注册。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `AvailableLocales` | 获取当前服务声明或扫描到的可用 locale 列表。 |
| 属性 | `CurrentCulture` | 获取与 `ILocalizationService.CurrentLocale` 对应的 .NET 区域文化。 |
| 属性 | `CurrentLocale` | 获取当前生效的规范化 locale 标识。 |
| 方法 | `Get(LocalizedMessage message)` | 递归翻译并格式化领域层结构化 `LocalizedMessage`。 返回：翻译并格式化后的展示文本；空消息返回空字符串。 |
| 方法 | `Get(string key, object[] arguments)` | 查询并按当前区域文化格式化指定本地化键的文本；参数中的嵌套 `LocalizedMessage` 会递归翻译。 返回：翻译并格式化后的最终展示文本。 |
| 方法 | `GetFormatter(string name)` | 获取已注册的命名自定义格式化器。 返回：已注册的格式化器实例；不存在时返回 `null`。 |
| 方法 | `GetPlural(string singularKey, string pluralKey, long count, object[] arguments)` | 按数量解析单复数本地化文本并按当前区域文化格式化。 返回：翻译并格式化后的展示文本。 |
| 方法 | `NormalizeLocale(string locale)` | 将输入语言显示名或 locale 别名规范化为当前后端使用的标准 locale 标识。 返回：规范化后的非空 locale 标识。 |
| 方法 | `RegisterFormatter(string name, ILocalizationFormatter formatter)` | 注册命名自定义格式化器。 |
| 方法 | `SetLocale(string locale)` | 切换当前运行期语言并在实际变更时触发 `ILocalizationService.LocaleChanged`。 返回：本次调用导致 `ILocalizationService.CurrentLocale` 发生变化时返回 `true`。 |
| 方法 | `TryGet(string key, ref string text)` | 尝试获取指定本地化键对应的原始翻译文本模板，不抛出异常。 返回：存在有效翻译条目时返回 `true`。 |
| 事件 | `LocaleChanged` | 当 `ILocalizationService.CurrentLocale` 发生实际变化时触发。 |

### `ILocalizationString` {#type-gframework-core-abstractions-localization-ilocalizationstring}

本地化字符串接口（支持变量和格式化）

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Key` | 键名 |
| 属性 | `Table` | 表名 |
| 方法 | `Exists()` | 检查键是否存在 返回：是否存在 |
| 方法 | `Format()` | 格式化并返回最终文本 返回：格式化后的文本 |
| 方法 | `GetRaw()` | 获取原始文本（不进行格式化） 返回：原始文本 |
| 方法 | `WithVariable(string name, object value)` | 添加变量 返回：当前实例（支持链式调用） |
| 方法 | `WithVariables(ValueTuple<string, object>[] variables)` | 批量添加变量 返回：当前实例（支持链式调用） |

### `ILocalizationTable` {#type-gframework-core-abstractions-localization-ilocalizationtable}

本地化表接口

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Fallback` | 回退表（当前表中找不到键时使用） |
| 属性 | `Language` | 语言代码 |
| 属性 | `Name` | 表名 |
| 方法 | `ContainsKey(string key)` | 检查是否包含指定键 返回：是否包含 |
| 方法 | `GetKeys()` | 获取所有键 返回：键集合 |
| 方法 | `GetRawText(string key)` | 获取原始文本（不进行格式化） 返回：原始文本 |
| 方法 | `Merge(IReadOnlyDictionary<string, string> overrides)` | 合并覆盖数据 |

### `ILocalizationTableSource` {#type-gframework-core-abstractions-localization-ilocalizationtablesource}

本地化文本表数据源契约，用于将表加载机制与文件目录、JSON 文本、内存集合或自定义存储解耦。

> 实现应保证 `ILocalizationTableSource.GetAvailableLocales()` 与 `ILocalizationTableSource.LoadLocaleTables(string)` 返回独立且可安全遍历的快照， 使 `LocalizationManager` 能够在热重载或切换语言时原子构建并替换不可变快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `GetAvailableLocales()` | 枚举数据源中当前可用的 locale 标识列表。 返回：可用 locale 代码只读列表；当数据源不支持预先枚举时可返回空列表。 |
| 方法 | `LoadLocaleTables(string locale)` | 加载指定 locale 下的全部本地化表数据。 返回：按表名索引的键值映射字典；当该 locale 在当前数据源中不存在任何表时返回空字典，而不返回 `null`。 |

### `IPluralRuleResolver` {#type-gframework-core-abstractions-localization-ipluralruleresolver}

基于区域文化与数值解析 Unicode CLDR 复数分类的策略契约。

> 实现应保持无状态与线程安全，以便在并发本地化查询中直接共享同一解析器实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Resolve(CultureInfo culture, decimal count)` | 为给定区域文化与十进制数量解析 CLDR 基数复数分类。 返回：对应的 `LocalizationPluralCategory` 分类。 |
| 方法 | `Resolve(CultureInfo culture, long count)` | 为给定区域文化与整数数量解析 CLDR 基数复数分类。 返回：对应的 `LocalizationPluralCategory` 分类。 |

### `ITableLocalizationService` {#type-gframework-core-abstractions-localization-itablelocalizationservice}

支持按表分区的本地化服务扩展契约，在统一的 `ILocalizationService` 之上提供表级查询与延迟变量字符串构造。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `GetString(string table, string key)` | 获取支持命名变量与格式化器的本地化字符串对象。 返回：本地化字符串对象。 |
| 方法 | `GetTable(string tableName)` | 获取指定名称的本地化表。 返回：对应的本地化表实例。 |
| 方法 | `GetText(string table, string key)` | 从指定表中获取本地化原始文本。 返回：对应的本地化文本。 |
| 方法 | `TryGetText(string table, string key, ref string text)` | 尝试从指定表中获取本地化原始文本。 返回：存在该键时返回 `true`。 |

### `LocaleChangedEventArgs` {#type-gframework-core-abstractions-localization-localechangedeventargs}

表示运行期本地化语言切换事件的上下文参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LocaleChangedEventArgs(string previousLocale, string currentLocale, CultureInfo currentCulture)` | 表示运行期本地化语言切换事件的上下文参数。 |
| 属性 | `CurrentCulture` | 获取切换后的 .NET 区域文化。 |
| 属性 | `CurrentLocale` | 获取切换后的 locale 标识。 |
| 属性 | `PreviousLocale` | 获取切换前的 locale 标识。 |

### `LocalizationConfig` {#type-gframework-core-abstractions-localization-localizationconfig}

本地化配置

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `DefaultLanguage` | 默认语言代码 |
| 属性 | `EnableHotReload` | 是否启用热重载（监视覆盖文件变化） |
| 属性 | `FallbackLanguage` | 回退语言代码（当目标语言缺少键时使用） |
| 属性 | `LocalizationPath` | 本地化文件路径（Godot 资源路径） |
| 属性 | `OverridePath` | 用户覆盖文件路径（用于热更新和自定义翻译） |
| 属性 | `ValidateOnLoad` | 是否在加载时验证本地化文件 |

### `LocalizationException` {#type-gframework-core-abstractions-localization-localizationexception}

本地化异常基类

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LocalizationException()` | 初始化本地化异常 |
| 构造函数 | `LocalizationException(string message)` | 初始化本地化异常 |
| 构造函数 | `LocalizationException(string message, Exception innerException)` | 初始化本地化异常 |

### `LocalizationKeyNotFoundException` {#type-gframework-core-abstractions-localization-localizationkeynotfoundexception}

本地化键未找到异常

> 初始化键未找到异常

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LocalizationKeyNotFoundException(string tableName, string key)` | 本地化键未找到异常 |
| 属性 | `Key` | 键名 |
| 属性 | `TableName` | 表名 |

### `LocalizationPluralCategory` {#type-gframework-core-abstractions-localization-localizationpluralcategory}

Unicode CLDR 基数复数分类枚举，用于按语言文化与数量选择本地化复数形态。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Few` | 少数形态（例如俄语、波兰语、阿拉伯语中的特定小数值区间）。 |
| 字段 | `Many` | 多数形态（例如俄语、波兰语、阿拉伯语中的特定大数值区间或捷克语小数）。 |
| 字段 | `One` | 单数形态（例如英语中的 1、俄语中以 1 结尾但非 11 的整数）。 |
| 字段 | `Other` | 通用复数或回退形态（所有语言均需提供该形态作为默认回退）。 |
| 字段 | `Two` | 双数形态（例如阿拉伯语、威尔士语中的 2）。 |
| 字段 | `Zero` | 零数形态（例如阿拉伯语、威尔士语中的 0）。 |

### `LocalizationTableNotFoundException` {#type-gframework-core-abstractions-localization-localizationtablenotfoundexception}

本地化表未找到异常

> 初始化表未找到异常

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LocalizationTableNotFoundException(string tableName)` | 本地化表未找到异常 |
| 属性 | `TableName` | 表名 |

### `LocalizedMessage` {#type-gframework-core-abstractions-localization-localizedmessage}

表示引擎无关、可延迟解析的结构化本地化消息，由消息键与有序格式化参数组成。

> 该值对象不依赖任何宿主或特定序列化库，可在纯 C# 领域层或跨语言联机协议中直接传递， 并由最终展示边界按客户端当前语言环境进行翻译与格式化。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LocalizedMessage(string key, IReadOnlyList<LocalizedMessageArg> arguments)` | 使用消息键与可选参数列表初始化一条不可变本地化消息。 |
| 属性 | `Arguments` | 获取有序的只读格式化参数集合。 |
| 属性 | `Empty` | 获取空本地化消息单例。 |
| 属性 | `IsEmpty` | 获取一个值，指示该消息是否为空键且不包含任何参数。 |
| 属性 | `Key` | 获取本地化消息键。 |
| 方法 | `Equals(LocalizedMessage)` | 继承自基类或接口文档。 |
| 方法 | `From(LocalizedMessage message)` | 规范化可空本地化消息引用；为 `null` 时返回 `LocalizedMessage.Empty`。 返回：非空本地化消息。 |
| 方法 | `From(string key)` | 从可空消息键创建本地化消息；键为空时返回 `LocalizedMessage.Empty`。 返回：对应的本地化消息。 |
| 方法 | `GetHashCode()` | 继承自基类或接口文档。 |
| 方法 | `implicit operator LocalizedMessage(string key)` | 将字符串键隐式提升为无参本地化消息。 返回：对应的本地化消息。 |
| 方法 | `Join(string separatorKey, IEnumerable<LocalizedMessage> parts)` | 使用二元分隔模板键将多条本地化消息按顺序左折叠拼接为嵌套消息。 返回：拼接后的本地化消息；序列为空时返回 `LocalizedMessage.Empty`。 |
| 方法 | `Of(string key, LocalizedMessageArg[] arguments)` | 使用消息键与参数数组创建一条本地化消息。 返回：新的本地化消息实例。 |

### `LocalizedMessageArg` {#type-gframework-core-abstractions-localization-localizedmessagearg}

表示可安全序列化并传递给本地化消息的格式化参数联合值。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LocalizedMessageArg(string Text, long? Integer, double? Number, bool? Boolean, LocalizedMessage Message)` | 表示可安全序列化并传递给本地化消息的格式化参数联合值。 |
| 属性 | `Boolean` | 布尔参数。 |
| 属性 | `Integer` | 精确整数参数。 |
| 属性 | `Message` | 在展示边界递归翻译的嵌套本地化消息。 |
| 属性 | `Number` | 双精度浮点参数，用于在展示边界按区域文化格式化。 |
| 属性 | `Text` | 不经二次翻译的纯文本参数。 |
| 方法 | `FromBoolean(bool value)` | 创建布尔参数。 返回：布尔参数实例。 |
| 方法 | `FromInteger(long value)` | 创建整数参数。 返回：整数参数实例。 |
| 方法 | `FromMessage(LocalizedMessage value)` | 创建嵌套本地化消息参数。 返回：嵌套消息参数实例。 |
| 方法 | `FromNumber(double value)` | 创建浮点数值参数。 返回：浮点参数实例。 |
| 方法 | `FromText(string value)` | 创建纯文本参数。 返回：文本参数实例。 |
| 方法 | `implicit operator LocalizedMessageArg(bool value)` | 将布尔值隐式转换为本地化消息参数。 返回：布尔参数实例。 |
| 方法 | `implicit operator LocalizedMessageArg(double value)` | 将浮点数隐式转换为本地化消息参数。 返回：浮点参数实例。 |
| 方法 | `implicit operator LocalizedMessageArg(LocalizedMessage value)` | 将嵌套本地化消息隐式转换为本地化消息参数。 返回：嵌套消息参数实例。 |
| 方法 | `implicit operator LocalizedMessageArg(long value)` | 将整数隐式转换为本地化消息参数。 返回：整数参数实例。 |
| 方法 | `implicit operator LocalizedMessageArg(string value)` | 将纯文本隐式转换为本地化消息参数。 返回：文本参数实例。 |
| 方法 | `ToFormatValue(Func<LocalizedMessage, string> translate)` | 将当前参数投影为可用于 .NET 复合格式化的展示层对象值。 返回：可供 `string.Format(IFormatProvider, string, object[])` 使用的参数值。 |

## `GFramework.Core.Abstractions.Logging` {#ns-gframework-core-abstractions-logging}

### `AsyncLogFlushCompletedEventArgs` {#type-gframework-core-abstractions-logging-asynclogflushcompletedeventargs}

表示异步日志刷新完成事件的数据。 该类型用于告知订阅者本次刷新是否在超时时间内成功完成。

> 初始化 `AsyncLogFlushCompletedEventArgs` 的新实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AsyncLogFlushCompletedEventArgs(bool success)` | 表示异步日志刷新完成事件的数据。 该类型用于告知订阅者本次刷新是否在超时时间内成功完成。 |
| 属性 | `Success` | 获取刷新是否成功完成。 |

### `ILogAppender` {#type-gframework-core-abstractions-logging-ilogappender}

日志输出器接口，负责将日志条目写入特定目标

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Append(LogEntry entry)` | 追加日志条目 |
| 方法 | `Flush()` | 刷新缓冲区，确保所有日志已写入 |

### `ILogFilter` {#type-gframework-core-abstractions-logging-ilogfilter}

日志过滤器接口，用于决定是否应该记录某条日志

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ShouldLog(LogEntry entry)` | 判断是否应该记录该日志条目 返回：如果应该记录返回 true，否则返回 false |

### `ILogFormatter` {#type-gframework-core-abstractions-logging-ilogformatter}

日志格式化器接口，用于将日志条目格式化为字符串

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Format(LogEntry entry)` | 将日志条目格式化为字符串 返回：格式化后的日志字符串 |

### `LogEntry` {#type-gframework-core-abstractions-logging-logentry}

日志条目，包含完整的日志信息。 作为输出引擎（appender/formatter/filter 管线）的统一事件记录； 级别枚举直接采用 `LogLevel`， 与标准日志契约保持同一语义，不再维护自有级别映射。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LogEntry(DateTime Timestamp, LogLevel Level, string LoggerName, string Message, Exception Exception, IReadOnlyDictionary<string, object> Properties)` | 日志条目，包含完整的日志信息。 作为输出引擎（appender/formatter/filter 管线）的统一事件记录； 级别枚举直接采用 `LogLevel`， 与标准日志契约保持同一语义，不再维护自有级别映射。 |
| 属性 | `Exception` | 关联异常；无异常时为 null。 |
| 属性 | `Level` | 标准日志级别。 |
| 属性 | `LoggerName` | 产生条目的记录器类别名。 |
| 属性 | `Message` | 已格式化的消息文本。 |
| 属性 | `Properties` | 调用方提供的结构化属性；可为 null。 |
| 属性 | `Timestamp` | 条目产生时间（本地时间）。 |
| 方法 | `GetAllProperties()` | 获取用于格式化输出的属性集合，无属性时返回空字典。 返回：调用方提供的属性集合；不会为 null。 |
| 字段 | `EmptyProperties` | 共享的空属性字典，避免每次格式化分配。 |

## `GFramework.Core.Abstractions.Pause` {#ns-gframework-core-abstractions-pause}

### `IPauseHandler` {#type-gframework-core-abstractions-pause-ipausehandler}

暂停处理器接口，由引擎层实现具体的暂停/恢复逻辑

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Priority` | 处理器优先级（数值越小优先级越高）。 处理器注册后，框架使用注册时读取的值排序；修改后需先注销再重新注册。 |
| 方法 | `OnPauseStateChanged(PauseGroup group, bool isPaused)` | 当某个组的暂停状态变化时调用 |

### `IPauseStackManager` {#type-gframework-core-abstractions-pause-ipausestackmanager}

暂停栈管理器接口，管理嵌套暂停状态

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ClearAll()` | 清空所有暂停请求 |
| 方法 | `ClearGroup(PauseGroup group)` | 清空指定组的所有暂停请求 |
| 方法 | `GetPauseDepth(PauseGroup group)` | 获取指定组的暂停深度（栈中元素数量） 返回：暂停深度 |
| 方法 | `GetPauseReasons(PauseGroup group)` | 获取指定组的所有暂停原因 返回：暂停原因列表 |
| 方法 | `IsPaused(PauseGroup group)` | 查询指定组是否暂停 返回：是否暂停 |
| 方法 | `PauseScope(string reason, PauseGroup group)` | 创建暂停作用域（支持 using 语法） 返回：可释放的作用域对象 |
| 方法 | `Pop(PauseToken token)` | 弹出暂停请求 返回：是否成功弹出 |
| 方法 | `Push(string reason, PauseGroup group)` | 推入暂停请求 返回：暂停令牌（用于后续恢复） |
| 方法 | `RegisterHandler(IPauseHandler handler)` | 注册暂停处理器 |
| 方法 | `UnregisterHandler(IPauseHandler handler)` | 注销暂停处理器 |
| 事件 | `OnPauseStateChanged` | 暂停状态变化事件。 事件遵循标准 .NET 事件模式，事件源为触发通知的暂停管理器实例， 事件数据由 `PauseStateChangedEventArgs` 提供。 |

### `PauseGroup` {#type-gframework-core-abstractions-pause-pausegroup}

暂停组枚举，定义不同的暂停作用域

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Animation` | 动画暂停 |
| 字段 | `Audio` | 音频暂停 |
| 字段 | `Custom1` | 自定义组 1 |
| 字段 | `Custom2` | 自定义组 2 |
| 字段 | `Custom3` | 自定义组 3 |
| 字段 | `Gameplay` | 游戏逻辑暂停（不影响 UI） |
| 字段 | `Global` | 全局暂停（影响所有系统） |

### `PauseStateChangedEventArgs` {#type-gframework-core-abstractions-pause-pausestatechangedeventargs}

表示暂停状态变化事件的数据。 该类型用于向事件订阅者传递暂停组以及该组变化后的暂停状态。

> 初始化 `PauseStateChangedEventArgs` 的新实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PauseStateChangedEventArgs(PauseGroup group, bool isPaused)` | 表示暂停状态变化事件的数据。 该类型用于向事件订阅者传递暂停组以及该组变化后的暂停状态。 |
| 属性 | `Group` | 获取发生状态变化的暂停组。 |
| 属性 | `IsPaused` | 获取暂停组变化后的新状态。 为 `true` 表示进入暂停，为 `false` 表示恢复运行。 |

### `PauseToken` {#type-gframework-core-abstractions-pause-pausetoken}

暂停令牌，唯一标识一个暂停请求

> 创建暂停令牌

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PauseToken(Guid id)` | 暂停令牌，唯一标识一个暂停请求 |
| 属性 | `Id` | 令牌 ID |
| 属性 | `Invalid` | 创建无效令牌 返回：返回一个 ID 为 Guid.Empty 的无效暂停令牌 |
| 属性 | `IsValid` | 是否为有效令牌 |
| 方法 | `Equals(object obj)` | 判断当前对象是否为暂停令牌类型并与其相等 返回：如果对象是 PauseToken 类型且 ID 相同则返回 true，否则返回 false |
| 方法 | `Equals(PauseToken other)` | 判断当前令牌是否与另一个令牌相等 返回：如果两个令牌的 ID 相同则返回 true，否则返回 false |
| 方法 | `GetHashCode()` | 获取令牌的哈希码 返回：基于令牌 ID 计算的哈希值 |
| 方法 | `operator !=(PauseToken left, PauseToken right)` | 重载不等于运算符，判断两个暂停令牌是否不相等 返回：如果两个令牌不相等则返回 true，否则返回 false |
| 方法 | `operator ==(PauseToken left, PauseToken right)` | 重载等于运算符，判断两个暂停令牌是否相等 返回：如果两个令牌相等则返回 true，否则返回 false |
| 方法 | `ToString()` | 将暂停令牌转换为字符串表示形式 返回：包含令牌 ID 信息的字符串 |

## `GFramework.Core.Abstractions.Pool` {#ns-gframework-core-abstractions-pool}

### `IObjectPoolSystem<TKey, TObject>` {#type-gframework-core-abstractions-pool-iobjectpoolsystem-2}

对象池系统接口，定义了对象池的基本操作

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Acquire(TKey key)` | 从对象池中获取一个对象实例 返回：池中的对象实例，如果池中没有可用对象则创建新实例 |
| 方法 | `Clear()` | 清空所有对象池 |
| 方法 | `GetActiveCount(TKey key)` | 获取指定池的活跃对象数量 返回：已被获取但未释放的对象数量 |
| 方法 | `GetPoolSize(TKey key)` | 获取指定池的当前大小 返回：池中可用对象的数量 |
| 方法 | `GetStatistics(TKey key)` | 获取指定池的统计信息 返回：池的统计信息 |
| 方法 | `Prewarm(TKey key, int count)` | 预热对象池，提前创建指定数量的对象 |
| 方法 | `Release(TKey key, TObject obj)` | 将对象释放回对象池 |
| 方法 | `SetMaxCapacity(TKey key, int maxCapacity)` | 设置指定池的最大容量 |

### `IPoolableObject` {#type-gframework-core-abstractions-pool-ipoolableobject}

定义可池化对象的接口，提供对象在池中的生命周期管理方法

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `OnAcquire()` | 当对象从池中被获取时调用，用于初始化或重置对象状态 |
| 方法 | `OnPoolDestroy()` | 当对象池被销毁时调用，用于执行最终的清理工作 |
| 方法 | `OnRelease()` | 当对象被释放回池中时调用，用于清理或重置对象状态以便下次使用 |

### `PoolStatistics` {#type-gframework-core-abstractions-pool-poolstatistics}

对象池统计信息

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ActiveCount` | 当前活跃（已获取但未释放）的对象数量 |
| 属性 | `AvailableCount` | 池中当前可用对象数量 |
| 属性 | `MaxCapacity` | 池的最大容量限制，0 表示无限制 |
| 属性 | `TotalAcquired` | 累计获取对象的次数 |
| 属性 | `TotalCreated` | 累计创建的对象总数 |
| 属性 | `TotalDestroyed` | 累计销毁的对象数量（超过容量限制被销毁的对象） |
| 属性 | `TotalReleased` | 累计释放对象的次数 |

## `GFramework.Core.Abstractions.Properties` {#ns-gframework-core-abstractions-properties}

### `LoggerProperties` {#type-gframework-core-abstractions-properties-loggerproperties}

日志配置选项，决定当前架构实例使用哪个标准日志工厂。

> 工厂属于当前架构实例：为空时架构创建独立的默认工厂（控制台输出）， 由架构负责释放；外部传入的工厂所有权仍归调用方，架构不会释放它。 不存在进程级日志覆盖，两个架构实例的日志输出互不影响。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `LoggerFactory` | 获取或设置当前架构实例使用的标准 `ILoggerFactory`。 为 null 时由架构创建独立的默认工厂。 |

## `GFramework.Core.Abstractions.Property` {#ns-gframework-core-abstractions-property}

### `IBindableProperty<T>` {#type-gframework-core-abstractions-property-ibindableproperty-1}

可绑定属性接口，继承自只读可绑定属性接口，提供可读写的属性绑定功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Value` | 获取或设置属性的值 |
| 方法 | `SetValueWithoutEvent(T newValue)` | 设置属性值但不触发事件通知 |

### `IReadonlyBindableProperty<T>` {#type-gframework-core-abstractions-property-ireadonlybindableproperty-1}

只读可绑定属性接口，提供属性值的读取和变更监听功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Value` | 获取属性的当前值 |
| 方法 | `Register(Action<T> onValueChanged)` | 注册属性值变更回调 返回：用于取消注册的句柄对象 |
| 方法 | `RegisterWithInitValue(Action<T> action)` | 注册属性值变更回调，并立即执行一次初始值的回调 返回：用于取消注册的句柄对象 |
| 方法 | `UnRegister(Action<T> onValueChanged)` | 取消注册属性值变更回调 |

## `GFramework.Core.Abstractions.Registries` {#ns-gframework-core-abstractions-registries}

### `IRegistry<T, Tr>` {#type-gframework-core-abstractions-registries-iregistry-2}

表示一个通用的注册表接口，用于根据键类型T获取值类型TR的对象

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Count` | 获取注册表中项的数量 |
| 属性 | `Keys` | 获取注册表中所有的键 |
| 方法 | `Contains(T key)` | 检查注册表是否包含指定的键 返回：如果注册表包含具有指定键的元素，则为true；否则为false |
| 方法 | `Get(T key)` | 根据指定的键获取对应的值 返回：与指定键关联的值 |
| 方法 | `GetAll()` | 获取注册表中所有的键值对 返回：包含所有注册键值对的只读字典 |
| 方法 | `Registry(IKeyValue<T, Tr> mapping)` | 添加一个键值对到注册表中 |
| 方法 | `Registry(T key, Tr value)` | 添加一个键值对到注册表中 |
| 方法 | `Unregister(T key)` | 从注册表中移除指定键的项 返回：如果成功移除则返回true，否则返回false |
| 方法 | `Values()` | 获取注册表中所有的值 返回：包含所有注册值的只读集合 |

### `KeyValueRegistryBase<TKey, TValue>` {#type-gframework-core-abstractions-registries-keyvalueregistrybase-2}

基于Dictionary的通用键值注册表基类 提供基于字典的键值对注册、查询和管理功能

> 初始化KeyValueRegistryBase的新实例

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `KeyValueRegistryBase(IEqualityComparer<TKey> comparer)` | 基于Dictionary的通用键值注册表基类 提供基于字典的键值对注册、查询和管理功能 |
| 属性 | `Count` | 获取注册表中项的数量 |
| 属性 | `Keys` | 获取注册表中所有的键 |
| 方法 | `Contains(TKey key)` | 判断是否包含指定的键 返回：如果包含该键返回true，否则返回false |
| 方法 | `Get(TKey key)` | 根据指定的键获取对应的值 返回：与键关联的值 |
| 方法 | `GetAll()` | 获取注册表中所有的键值对 返回：包含所有注册键值对的只读字典 |
| 方法 | `Registry(IKeyValue<TKey, TValue> mapping)` | 注册键值对映射对象到注册表中 返回：当前注册表实例，支持链式调用 |
| 方法 | `Registry(TKey key, TValue value)` | 注册键值对到注册表中 返回：当前注册表实例，支持链式调用 |
| 方法 | `Unregister(TKey key)` | 从注册表中移除指定键的项 返回：如果成功移除则返回true，否则返回false |
| 方法 | `Values()` | 获取注册表中所有的值 返回：包含所有注册值的只读集合 |
| 字段 | `Map` | 存储键值对映射关系的字典 |

## `GFramework.Core.Abstractions.Resource` {#ns-gframework-core-abstractions-resource}

### `IResourceHandle<T>` {#type-gframework-core-abstractions-resource-iresourcehandle-1}

One independently disposable lease on a resource. Keep it alive for the entire use of the resource.

> Disposal releases exactly one manager reference; the loader releases the underlying resource. Consumers must coordinate concurrent use and disposal of the same lease. Retain creates a separately owned lease.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IsValid` | Gets whether this lease has not been disposed. |
| 属性 | `Path` | Gets the loader-specific path. |
| 属性 | `Resource` | Gets the leased resource; access after this lease is disposed throws. |
| 方法 | `Retain()` | Creates an independent lease on the same resource. 返回：A new lease whose disposal does not invalidate this lease. |

### `IResourceLoader<T>` {#type-gframework-core-abstractions-resource-iresourceloader-1}

Loads resources and owns their matching release, including native or disposable state.

> The manager does not dispose registered loaders. The owner must keep each loader and its release capability alive until the last lease has been returned, even after manager shutdown completes. Callbacks obey their host's thread requirements. A loader sharing instances across different identities must retain/release its ownership for each successful load.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `CanLoad(string path)` | Reports whether the loader accepts a path. 返回：Whether loading is supported. |
| 方法 | `Load(string path)` | Loads one resource ownership and propagates failures. 返回：A nonnull resource. |
| 方法 | `LoadAsync(string path, CancellationToken cancellationToken)` | Loads one resource ownership asynchronously. 返回：A nonnull resource. |
| 方法 | `Unload(T resource)` | Releases ownership returned by a successful load, exactly once per cache entry. |

### `IResourceManager` {#type-gframework-core-abstractions-resource-iresourcemanager}

Coordinates typed resource loading, caching and leases independently of Architecture.

> Cache identity is the requested type and ordinal path. Requests share one in-flight load for each identity. Closing rejects new work, waits for in-flight loads and releases, and releases unleased resources. Existing leases remain usable until disposed. Externally registered loaders and policies remain owned by the caller; their release capabilities must outlive every issued lease. Return leases before disposing a DI provider that owns loaders. Callbacks are not automatically dispatched to an engine thread; loaders must arrange their required thread affinity.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `LoadedResourceCount` | Gets the number of loaded entries, including those held by active leases. |
| 方法 | `Acquire<T>(string path)` | Loads or retrieves a resource and atomically acquires one lease. 返回：An independently disposable lease. |
| 方法 | `AcquireAsync<T>(string path, CancellationToken cancellationToken)` | Shares a load and acquires a lease; cancellation affects only this caller's wait. 返回：An independently disposable lease. |
| 方法 | `IsLoaded<T>(string path)` | Checks whether a typed cache entry has completed loading. 返回：Whether the entry is loaded. |
| 方法 | `PreloadAsync<T>(string path, CancellationToken cancellationToken)` | Pins a loaded entry until explicit unloading or manager closure without issuing a lease. 返回：The preload operation. |
| 方法 | `RegisterLoader<T>(IResourceLoader<T> loader)` | Registers the loader used for future loads of a type. |
| 方法 | `SetReleaseStrategy(IResourceReleaseStrategy strategy)` | Sets the policy for releasing the last lease; explicit preloads remain pinned. |
| 方法 | `Unload<T>(string path)` | Unloads an identity only when no lease or pending acquisition holds it. 返回：Whether a loaded entry was removed. |
| 方法 | `UnloadAll()` | Unloads all entries without leases or pending acquisitions, attempting every eligible release. |
| 方法 | `UnregisterLoader<T>()` | Removes a loader for future requests; existing entries keep their original release operation. |

### `IResourceReleaseStrategy` {#type-gframework-core-abstractions-resource-iresourcereleasestrategy}

资源释放策略接口 定义当资源引用计数变化时的处理行为

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ShouldRelease(string path, int refCount)` | 判断是否应该释放资源。策略应只返回决定，不执行加载、卸载或修改管理器的操作。 返回：如果应该释放返回 true，否则返回 false |

## `GFramework.Core.Abstractions.Serializer` {#ns-gframework-core-abstractions-serializer}

### `IRuntimeTypeSerializer` {#type-gframework-core-abstractions-serializer-iruntimetypeserializer}

运行时类型序列化器接口，继承自ISerializer接口 提供基于运行时类型的对象序列化和反序列化功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Deserialize(string data, Type type)` | 将字符串数据反序列化为指定类型的对象 返回：反序列化后的对象实例 |
| 方法 | `Serialize(object obj, Type type)` | 将指定对象序列化为字符串 返回：序列化后的字符串表示 |

### `ISerializer` {#type-gframework-core-abstractions-serializer-iserializer}

定义序列化器接口，提供对象序列化和反序列化的通用方法

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Deserialize<T>(string data)` | 将字符串数据反序列化为指定类型的对象 返回：反序列化后的对象实例 |
| 方法 | `Serialize<T>(T value)` | 将指定的对象序列化为字符串 返回：序列化后的字符串表示 |

## `GFramework.Core.Abstractions.State` {#ns-gframework-core-abstractions-state}

### `IAsyncPayloadState<TPayload>` {#type-gframework-core-abstractions-state-iasyncpayloadstate-1}

Defines an asynchronous state that accepts a strongly typed payload when entered.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `OnEnterAsync(IState from, TPayload payload, CancellationToken cancellationToken)` | Asynchronously called when the state becomes active with a strongly typed transition payload. 返回：A task representing entry completion. |

### `IAsyncState` {#type-gframework-core-abstractions-state-iasyncstate}

Asynchronous state callbacks selected in preference to synchronous callbacks.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `CanTransitionToAsync(IState target, CancellationToken cancellationToken)` | Check whether leaving for the target is allowed. 返回：Whether the transition is allowed. |
| 方法 | `OnEnterAsync(IState from, CancellationToken cancellationToken)` | Enter from the previous state; honor cancellation while acquiring resources. 返回：Entry completion. |
| 方法 | `OnExitAsync(IState to, CancellationToken cancellationToken)` | Exit to the next state; null indicates terminal cleanup. 返回：Exit completion. |

### `IHierarchicalState` {#type-gframework-core-abstractions-state-ihierarchicalstate}

Marks a state that belongs to a parent state inside a hierarchical state machine.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ParentStateType` | Gets the registered concrete parent state type, or `null` if this state is a root state. |

### `IPayloadState<TPayload>` {#type-gframework-core-abstractions-state-ipayloadstate-1}

Defines a synchronous state that accepts a strongly typed payload when entered.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `OnEnter(IState from, TPayload payload)` | Called when the state becomes active with a strongly typed transition payload. |

### `IState` {#type-gframework-core-abstractions-state-istate}

状态机状态接口，定义了状态的基本行为和转换规则

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `CanTransitionTo(IState target)` | 判断当前状态是否可以转换到目标状态 返回：如果可以转换则返回true，否则返回false |
| 方法 | `OnEnter(IState from)` | 当状态被激活进入时调用 |
| 方法 | `OnExit(IState to)` | 当状态退出时调用 |

### `IStateMachine` {#type-gframework-core-abstractions-state-istatemachine}

Serializes state transitions and terminal cleanup. Registration freezes at the first transition.

> Registered states are borrowed: the machine invokes business cleanup but never disposes their resources. Callbacks retain the caller synchronization context; hosts must dispatch operations onto their owning thread.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ActiveStateHierarchy` | Gets a root-to-leaf snapshot of the currently active state hierarchy, or an empty list when no state is active. |
| 属性 | `Current` | The active leaf state, or `null` before entry and after stopping. |
| 属性 | `Fault` | The first callback failure; a faulted machine only permits cleanup. |
| 属性 | `QueuedTransitionCount` | Gets the number of transition requests currently waiting in the FIFO transition queue. |
| 方法 | `CanChangeToAsync<T>(bool allowSelfTransition, CancellationToken cancellationToken)` | Check a transition without entering or exiting states, optionally allowing a self-transition. 返回：`true` when the current state permits the registered target; otherwise, `false`. |
| 方法 | `CanChangeToAsync<T>(CancellationToken cancellationToken)` | Check a transition without entering or exiting states. 返回：`true` when the current state permits the registered target; otherwise, `false`. |
| 方法 | `ChangeToAsync<T>(bool allowSelfTransition, CancellationToken cancellationToken)` | Enter a registered target after its outgoing guard accepts, optionally allowing a self-transition. 返回：`false` for a rejected or disallowed same-state transition; otherwise, `true`. |
| 方法 | `ChangeToAsync<T>(CancellationToken cancellationToken)` | Enter a registered target after its outgoing guard accepts. 返回：`false` for a rejected or same-state transition; otherwise, `true`. |
| 方法 | `ChangeToAsync<TState, TPayload>(TPayload payload, bool allowSelfTransition, CancellationToken cancellationToken)` | Enter a registered target state with a strongly typed payload. 返回：`false` for a rejected or disallowed same-state transition; otherwise, `true`. |
| 方法 | `ClearHistory()` | Clear history without changing registrations or the active state. |
| 方法 | `GetPreviousState()` | Read the latest successful previous state. 返回：Previous state or `null`. |
| 方法 | `GetRegisteredStateTypes()` | Snapshot registered types. 返回：An immutable membership snapshot. |
| 方法 | `GetState<T>()` | Read a borrowed state registration. 返回：The state or `null`. |
| 方法 | `GetStateHistory()` | Snapshot history, most recent first. 返回：Borrowed state references. |
| 方法 | `GoBackAsync(CancellationToken cancellationToken)` | Return to the latest previous state using the same guards and notifications. 返回：`true` if a transition succeeded; otherwise, `false`. |
| 方法 | `IsInState(Type stateType)` | Check whether the specified concrete state type is active as the current state or any active ancestor. 返回：`true` when the state is present in `IStateMachine.ActiveStateHierarchy`; otherwise, `false`. |
| 方法 | `IsInState<TState>()` | Check whether the specified concrete state type is active as the current state or any active ancestor. 返回：`true` when the state is present in `IStateMachine.ActiveStateHierarchy`; otherwise, `false`. |
| 方法 | `IsRegistered<T>()` | Check whether a state type is registered. 返回：`true` if registered; otherwise, `false`. |
| 方法 | `ProcessQueuedTransitionsAsync(CancellationToken cancellationToken)` | Drains any pending transitions from the FIFO transition queue sequentially. 返回：The number of queued transitions that succeeded. |
| 方法 | `QueueTransition(Type targetStateType, bool allowSelfTransition)` | Safely enqueues a transition request by runtime state type into the FIFO transition queue. May be called re-entrantly from inside state callbacks; queued requests drain automatically after the active transition finishes, or on demand via `IStateMachine.ProcessQueuedTransitionsAsync(CancellationToken)` when idle. |
| 方法 | `QueueTransition<TState, TPayload>(TPayload payload, bool allowSelfTransition)` | Safely enqueues a payload transition request into the FIFO transition queue. May be called re-entrantly from inside state callbacks; queued requests drain automatically after the active transition finishes, or on demand via `IStateMachine.ProcessQueuedTransitionsAsync(CancellationToken)` when idle. |
| 方法 | `QueueTransition<TState>(bool allowSelfTransition)` | Safely enqueues a transition request into the FIFO transition queue. May be called re-entrantly from inside state callbacks; queued requests drain automatically after the active transition finishes, or on demand via `IStateMachine.ProcessQueuedTransitionsAsync(CancellationToken)` when idle. |
| 方法 | `Register(IState state)` | Register a unique concrete state type before the first transition. 返回：This machine. |
| 方法 | `StopAsync(CancellationToken cancellationToken)` | Stop once, waiting for the active transition and attempting every started state's cleanup. 返回：The shared terminal cleanup result. |
| 方法 | `Unregister<T>()` | Remove a state during configuration. 返回：`true` if a registration was removed; otherwise, `false`. |

## `GFramework.Core.Abstractions.StateManagement` {#ns-gframework-core-abstractions-statemanagement}

### `IReadonlyStore<TState>` {#type-gframework-core-abstractions-statemanagement-ireadonlystore-1}

只读状态容器接口，用于暴露应用状态快照和订阅能力。 该抽象适用于 Controller、Query、ViewModel 等只需要观察状态的调用方， 使其无需依赖写入能力即可响应复杂状态树的变化。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `State` | 获取当前状态快照。 Store 负责保证返回值与最近一次成功分发后的状态一致。 |
| 方法 | `Subscribe(Action<TState> listener)` | 订阅状态变化通知。 仅当 Store 判断状态发生有效变化时，才会调用该监听器。 返回：用于取消订阅的句柄。 |
| 方法 | `SubscribeWithInitValue(Action<TState> listener)` | 订阅状态变化通知，并立即以当前状态调用一次监听器。 该方法适合在 UI 初始化或 ViewModel 首次绑定时建立同步视图。 返回：用于取消订阅的句柄。 |
| 方法 | `UnSubscribe(Action<TState> listener)` | 取消订阅指定的状态监听器。 |

### `IReducer<TState, TAction>` {#type-gframework-core-abstractions-statemanagement-ireducer-2}

定义状态归约器接口。 Reducer 应保持纯函数风格：根据当前状态和 action 计算下一状态， 不直接产生副作用，也不依赖外部可变环境。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Reduce(TState currentState, TAction action)` | 根据当前状态和 action 计算下一状态。 返回：归约后的下一状态。 |

### `IStateSelector<TState, TSelected>` {#type-gframework-core-abstractions-statemanagement-istateselector-2}

定义状态选择器接口，用于从整棵状态树中投影出局部状态视图。 该抽象适用于复用复杂选择逻辑，避免在 UI 或 Controller 中重复编写投影代码。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Select(TState state)` | 从给定状态中选择目标片段。 返回：投影后的局部状态。 |

### `IStore<TState>` {#type-gframework-core-abstractions-statemanagement-istore-1}

可写状态容器接口，提供统一的状态分发入口。 所有状态变更都应通过分发 action 触发，以保持单向数据流和可测试性。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `CanRedo` | 获取当前是否可以重做到更晚的历史状态。 当未启用历史缓冲区，或当前已经位于最新历史点时，返回 `false`。 |
| 属性 | `CanUndo` | 获取当前是否可以撤销到更早的历史状态。 当未启用历史缓冲区，或当前已经位于最早历史点时，返回 `false`。 |
| 方法 | `ClearHistory()` | 清空当前撤销/重做历史，并以当前状态作为新的历史锚点。 该操作不会修改当前状态，也不会触发额外通知。 |
| 方法 | `Dispatch<TAction>(TAction action)` | 分发一个 action 以触发状态演进。 Store 会按注册顺序执行与该 action 类型匹配的 reducer，并在状态变化后通知订阅者。 |
| 方法 | `Redo()` | 将当前状态前进到下一个历史点。 |
| 方法 | `RunInBatch(Action batchAction)` | 将多个状态操作合并到一个批处理中执行。 批处理内部的每次分发仍会立即更新 Store 状态和历史，但订阅通知会延迟到最外层批处理结束后再统一触发一次。 |
| 方法 | `TimeTravelTo(int historyIndex)` | 跳转到指定索引的历史点。 该能力适合调试面板或开发工具实现时间旅行查看。 |
| 方法 | `Undo()` | 将当前状态回退到上一个历史点。 |

### `IStoreBuilder<TState>` {#type-gframework-core-abstractions-statemanagement-istorebuilder-1}

定义 Store 构建器接口，用于在创建 Store 之前完成 reducer、中间件和比较器配置。 该抽象适用于模块化注册、依赖注入装配和测试工厂，避免调用方必须依赖具体 Store 类型进行配置。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `AddReducer<TAction>(Func<TState, TAction, TState> reducer)` | 使用委托快速添加一个 reducer。 返回：当前构建器实例。 |
| 方法 | `AddReducer<TAction>(IReducer<TState, TAction> reducer)` | 添加一个强类型 reducer。 返回：当前构建器实例。 |
| 方法 | `Build(TState initialState)` | 基于给定初始状态创建一个新的 Store。 返回：已应用当前构建器配置的 Store 实例。 |
| 方法 | `UseMiddleware(IStoreMiddleware<TState> middleware)` | 添加一个 Store 中间件。 返回：当前构建器实例。 |
| 方法 | `WithActionMatching(StoreActionMatchingMode actionMatchingMode)` | 配置 reducer 的 action 匹配策略。 默认使用 `StoreActionMatchingMode.ExactTypeOnly`，仅在需要复用基类或接口 action 层次时再启用多态匹配。 返回：当前构建器实例。 |
| 方法 | `WithComparer(IEqualityComparer<TState> comparer)` | 配置用于判断状态是否真正变化的比较器。 返回：当前构建器实例。 |
| 方法 | `WithHistoryCapacity(int historyCapacity)` | 配置历史缓冲区容量。 传入 0 表示禁用历史记录；大于 0 时会保留最近若干个状态快照，用于撤销、重做和时间旅行调试。 返回：当前构建器实例。 |

### `IStoreDiagnostics<TState>` {#type-gframework-core-abstractions-statemanagement-istorediagnostics-1}

暴露 Store 的诊断信息。 该接口用于调试、监控和后续时间旅行能力的扩展，不参与状态写入流程。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ActionMatchingMode` | 获取当前 Store 使用的 action 匹配策略。 |
| 属性 | `HistoryCapacity` | 获取历史缓冲区容量。 返回 0 表示当前 Store 未启用历史记录能力。 |
| 属性 | `HistoryCount` | 获取当前可见历史记录数量。 当历史记录启用时，该值至少为 1，因为当前状态会作为历史锚点存在。 |
| 属性 | `HistoryIndex` | 获取当前状态在历史缓冲区中的索引。 当未启用历史记录时返回 -1。 |
| 属性 | `IsBatching` | 获取当前是否处于批处理阶段。 该值为 `true` 时，状态变更通知会延迟到最外层批处理结束后再统一发送。 |
| 属性 | `LastActionType` | 获取最近一次分发的 action 类型。 即使该次分发未引起状态变化，该值也会更新。 |
| 属性 | `LastDispatchRecord` | 获取最近一次分发记录。 |
| 属性 | `LastStateChangedAt` | 获取最近一次真正改变状态的时间戳。 若尚未发生状态变化，则返回 `null`。 |
| 属性 | `SubscriberCount` | 获取当前已注册的订阅者数量。 |
| 方法 | `GetHistoryEntriesSnapshot()` | 获取当前历史快照列表的只读快照。 该方法会返回一份独立快照，供调试工具渲染时间旅行面板，而不暴露 Store 的内部可变集合。 返回：当前历史快照列表；若未启用历史记录或当前没有历史，则返回空数组。 |

### `IStoreMiddleware<TState>` {#type-gframework-core-abstractions-statemanagement-istoremiddleware-1}

定义 Store 分发中间件接口。 中间件用于在 action 分发前后插入日志、诊断、审计或拦截逻辑， 同时保持核心 Store 实现专注于状态归约与订阅通知。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Invoke(StoreDispatchContext<TState> context, Action next)` | 执行一次分发管线节点。 实现通常应调用 `next` 继续后续处理；若选择短路， 需要自行保证上下文状态对调用方仍然是可解释的。 |

### `StoreActionMatchingMode` {#type-gframework-core-abstractions-statemanagement-storeactionmatchingmode}

定义 Store 在分发 action 时的 reducer 匹配策略。 默认使用精确类型匹配，以保持执行结果和顺序的确定性；仅在确有需要时再启用多态匹配。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `ExactTypeOnly` | 仅匹配与 action 运行时类型完全相同的 reducer。 该模式不会命中基类或接口注册，适合作为默认的稳定行为。 |
| 字段 | `IncludeAssignableTypes` | 在精确类型匹配之外，额外匹配可赋值的基类和接口 reducer。 Store 会保持确定性的执行顺序：精确类型优先，其次是最近的基类，最后是接口注册。 |

### `StoreDispatchContext<TState>` {#type-gframework-core-abstractions-statemanagement-storedispatchcontext-1}

表示一次 Store 分发流程中的上下文数据。 中间件和 Store 实现通过该对象共享当前 action、分发时间以及归约结果。

> 初始化一个新的分发上下文。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StoreDispatchContext(object action, TState previousState)` | 表示一次 Store 分发流程中的上下文数据。 中间件和 Store 实现通过该对象共享当前 action、分发时间以及归约结果。 |
| 属性 | `Action` | 获取当前分发的 action 实例。 |
| 属性 | `ActionType` | 获取当前分发的 action 运行时类型。 |
| 属性 | `DispatchedAt` | 获取本次分发创建时的时间戳。 |
| 属性 | `HasStateChanged` | 获取或设置本次分发是否导致状态发生变化。 中间件可读取该值进行日志和诊断，但通常应由 Store 负责最终判定。 |
| 属性 | `NextState` | 获取或设置归约后的下一状态。 Store 会在 reducer 执行完成后使用该值更新内部状态。 |
| 属性 | `PreviousState` | 获取分发前的状态快照。 |

### `StoreDispatchRecord<TState>` {#type-gframework-core-abstractions-statemanagement-storedispatchrecord-1}

记录最近一次 Store 分发的结果。 该结构为调试和诊断提供稳定的只读视图，避免调用方直接依赖 Store 的内部状态。

> 初始化一条分发记录。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StoreDispatchRecord(object action, TState previousState, TState nextState, bool hasStateChanged, DateTimeOffset dispatchedAt)` | 记录最近一次 Store 分发的结果。 该结构为调试和诊断提供稳定的只读视图，避免调用方直接依赖 Store 的内部状态。 |
| 属性 | `Action` | 获取本次分发的 action 实例。 |
| 属性 | `ActionType` | 获取本次分发的 action 运行时类型。 |
| 属性 | `DispatchedAt` | 获取分发时间。 |
| 属性 | `HasStateChanged` | 获取本次分发是否产生了有效状态变化。 |
| 属性 | `NextState` | 获取分发后状态。 |
| 属性 | `PreviousState` | 获取分发前状态。 |

### `StoreHistoryEntry<TState>` {#type-gframework-core-abstractions-statemanagement-storehistoryentry-1}

表示一条 Store 历史快照记录。 该记录用于撤销/重做和调试面板查看历史状态，不会暴露 Store 的内部可变结构。

> 初始化一条历史记录。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StoreHistoryEntry(TState state, DateTimeOffset recordedAt, object action)` | 表示一条 Store 历史快照记录。 该记录用于撤销/重做和调试面板查看历史状态，不会暴露 Store 的内部可变结构。 |
| 属性 | `Action` | 获取触发该历史点的 action 实例。 对于初始状态或调用 `ClearHistory()` 后的新锚点，该值为 `null`。 |
| 属性 | `ActionType` | 获取触发该历史点的 action 运行时类型。 若该历史点没有关联 action，则返回 `null`。 |
| 属性 | `RecordedAt` | 获取该历史点被记录的时间。 |
| 属性 | `State` | 获取该历史点对应的状态快照。 |

## `GFramework.Core.Abstractions.Storage` {#ns-gframework-core-abstractions-storage}

### `IStorage` {#type-gframework-core-abstractions-storage-istorage}

存储接口，提供同步和异步的数据存储操作功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `CreateDirectoryAsync(string path)` | 创建目录（递归创建父目录） 返回：表示异步操作的Task |
| 方法 | `Delete(string key)` | 删除指定键的存储项 |
| 方法 | `DeleteAsync(string key)` | 异步删除指定键的存储项 返回：表示异步操作的Task |
| 方法 | `DirectoryExistsAsync(string path)` | 检查指定路径的目录是否存在 返回：如果目录存在则返回true，否则返回false |
| 方法 | `Exists(string key)` | 检查指定键的存储项是否存在 返回：如果键存在则返回true，否则返回false |
| 方法 | `ExistsAsync(string key)` | 异步检查指定键的存储项是否存在 返回：如果键存在则返回true，否则返回false |
| 方法 | `ListDirectoriesAsync(string path)` | 列举指定路径下的所有子目录名称 返回：子目录名称列表 |
| 方法 | `ListFilesAsync(string path)` | 列举指定路径下的所有文件名称 返回：文件名称列表 |
| 方法 | `Read<T>(string key)` | 读取指定键的值 返回：指定键对应的值 |
| 方法 | `Read<T>(string key, T defaultValue)` | 读取指定键的值，如果键不存在则返回默认值 返回：指定键对应的值，如果键不存在则返回默认值 |
| 方法 | `ReadAsync<T>(string key)` | 异步读取指定键的值 返回：指定键对应的值 |
| 方法 | `Write<T>(string key, T value)` | 将值写入指定键 |
| 方法 | `WriteAsync<T>(string key, T value)` | 异步将值写入指定键 返回：异步操作任务 |

## `GFramework.Core.Abstractions.Time` {#ns-gframework-core-abstractions-time}

### `ITimeProvider` {#type-gframework-core-abstractions-time-itimeprovider}

时间提供者接口，用于抽象时间获取以支持测试

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `UtcNow` | 获取当前 UTC 时间 |

## `GFramework.Core.Abstractions.Utility.Numeric` {#ns-gframework-core-abstractions-utility-numeric}

### `INumericDisplayFormatter` {#type-gframework-core-abstractions-utility-numeric-inumericdisplayformatter}

数值显示格式化器接口。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Format<T>(T value, NumericFormatOptions options)` | 将数值格式化为展示字符串。 返回：格式化后的字符串。 |

### `INumericFormatRule` {#type-gframework-core-abstractions-utility-numeric-inumericformatrule}

数值显示规则接口。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Name` | 规则名称。 |
| 方法 | `TryFormat<T>(T value, NumericFormatOptions options, ref string result)` | 尝试按当前规则格式化数值。 返回：格式化是否成功。 |

### `NumericDisplayStyle` {#type-gframework-core-abstractions-utility-numeric-numericdisplaystyle}

数值显示风格。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Compact` | 紧凑缩写风格，例如 1.2K / 3.4M。 |

### `NumericFormatOptions` {#type-gframework-core-abstractions-utility-numeric-numericformatoptions}

数值格式化选项。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `CompactThreshold` | 进入缩写显示的阈值。 |
| 属性 | `FormatProvider` | 格式提供者。 |
| 属性 | `MaxDecimalPlaces` | 最大保留小数位数。 |
| 属性 | `MidpointRounding` | 四舍五入策略。 |
| 属性 | `MinDecimalPlaces` | 最少保留小数位数。 |
| 属性 | `Rule` | 自定义格式规则。 |
| 属性 | `Style` | 显示风格。 |
| 属性 | `TrimTrailingZeros` | 是否裁剪小数末尾的 0。 |
| 属性 | `UseGroupingBelowThreshold` | 小于缩写阈值时是否启用千分位分组。 |

### `NumericSuffixThreshold` {#type-gframework-core-abstractions-utility-numeric-numericsuffixthreshold}

数值缩写阈值定义。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `NumericSuffixThreshold(decimal Divisor, string Suffix)` | 数值缩写阈值定义。 |
| 属性 | `Divisor` | 缩写除数，例如 1000、1000000。 |
| 属性 | `Suffix` | 缩写后缀，例如 K、M。 |

## `GFramework.Core.Abstractions.Versioning` {#ns-gframework-core-abstractions-versioning}

### `IVersioned` {#type-gframework-core-abstractions-versioning-iversioned}

定义具有版本信息的接口

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Version` | 获取对象的版本号 |

## `System.Runtime.CompilerServices` {#ns-system-runtime-compilerservices}

### `IsExternalInit` {#type-system-runtime-compilerservices-isexternalinit}

提供一个占位符类型，用于支持 C# 9.0 的 init 访问器功能。 该类型在 .NET 5.0 及更高版本中已内置，因此仅在较低版本的 .NET 中定义。
