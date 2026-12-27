---
title: "GFramework.Testing API 参考"
description: "GeWuYou.GFramework.Testing 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Testing"
doc_type: "reference"
generated: true
---

# GFramework.Testing API 参考 {#overview}

Test-framework-agnostic, AOT-compatible test doubles and harnesses for GFramework: TestArchitectureHarness, ManualTimeSource, fault-injectable InMemoryStorage, EventRecorder, and InMemorySettingsRepository.

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Testing` |
| 程序集 | `GFramework.Testing` |
| 目标框架 | `net8.0;net9.0;net10.0` |
| 命名空间数 | 5 |
| 已记录类型数 | 11 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Testing.Architectures`](#ns-gframework-testing-architectures) | 2 |
| [`GFramework.Testing.Events`](#ns-gframework-testing-events) | 1 |
| [`GFramework.Testing.Settings`](#ns-gframework-testing-settings) | 1 |
| [`GFramework.Testing.Storage`](#ns-gframework-testing-storage) | 5 |
| [`GFramework.Testing.Time`](#ns-gframework-testing-time) | 2 |

## `GFramework.Testing.Architectures` {#ns-gframework-testing-architectures}

### `TestArchitectureHarness` {#type-gframework-testing-architectures-testarchitectureharness}

Manages creation, service registration, startup, lookup, and deterministic teardown of a test `IArchitecture` instance without requiring a specific test runner.

> When no explicit `IArchitectureConfiguration` is supplied, the harness configures `NullLoggerFactory.Instance` so tests do not spin up console logging noise. Both `TestArchitectureHarness.DisposeAsync()` and `TestArchitectureHarness.Dispose()` are idempotent and delegate to `DestroyAsync` on the underlying architecture.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TestArchitectureHarness(Action<IServiceCollection> configureServices, IArchitectureConfiguration configuration)` | Creates a harness that owns a fresh test `Architecture`. |
| 构造函数 | `TestArchitectureHarness(IArchitecture architecture)` | Creates a harness that manages the lifecycle of an externally constructed `IArchitecture`. |
| 属性 | `Architecture` | Gets the underlying `IArchitecture` managed by this harness. |
| 属性 | `EventBus` | Gets the default `IEventBus` registered in the architecture container. |
| 属性 | `IsDisposed` | Gets a value indicating whether this harness has been disposed. |
| 属性 | `IsInitialized` | Gets a value indicating whether initialization has been started through this harness. |
| 属性 | `Services` | Gets the root `IServiceProvider` exposed by `TestArchitectureHarness.Architecture`. |
| 方法 | `AddComponent<TComponent>(int order)` | Registers a container-owned lifecycle component under its concrete type before startup. 返回：This harness for fluent chaining. |
| 方法 | `AddComponent<TService, TImplementation>(int order)` | Registers a container-owned lifecycle component under its service contract before startup. 返回：This harness for fluent chaining. |
| 方法 | `AddComponent<TService>(TService instance, int order)` | Registers a caller-owned lifecycle component instance before startup. 返回：This harness for fluent chaining. |
| 方法 | `AddModule(IArchitectureModule module)` | Registers an `IArchitectureModule` before startup. 返回：This harness for fluent chaining. |
| 方法 | `AddSingleton<TService, TImplementation>()` | Registers a container-owned singleton implementation before startup. 返回：This harness for fluent chaining. |
| 方法 | `AddSingleton<TService>(TService instance)` | Registers a caller-owned singleton instance before startup. 返回：This harness for fluent chaining. |
| 方法 | `ConfigureServices(Action<IServiceCollection> configure)` | Appends a service registration callback executed when the owned test architecture builds its container. 返回：This harness for fluent chaining. |
| 方法 | `CreateStarted(Action<IServiceCollection> configureServices, IArchitectureConfiguration configuration)` | Creates and synchronously initializes a test architecture harness. 返回：An initialized `TestArchitectureHarness` ready for service resolution. |
| 方法 | `CreateStartedAsync(Action<IServiceCollection> configureServices, IArchitectureConfiguration configuration, CancellationToken cancellationToken)` | Creates and asynchronously initializes a test architecture harness. 返回：An initialized `TestArchitectureHarness` ready for service resolution. |
| 方法 | `DestroyAsync()` | Destroys the underlying architecture idempotently and marks the harness as disposed. 返回：A `ValueTask` representing shutdown completion. |
| 方法 | `Dispose()` | Synchronously destroys the managed architecture and releases its DI container. |
| 方法 | `DisposeAsync()` | 继承自基类或接口文档。 |
| 方法 | `GetRequiredService<TService>()` | Resolves a required service from `TestArchitectureHarness.Services`. 返回：The resolved service instance. |
| 方法 | `GetService<TService>()` | Resolves an optional service from `TestArchitectureHarness.Services`. 返回：The resolved service instance, or `null` when not registered. |
| 方法 | `GetServices<TService>()` | Resolves all registered instances of `TService` in registration order. 返回：A read-only snapshot of all matching services. |
| 方法 | `Initialize()` | Synchronously initializes the managed architecture. |
| 方法 | `InitializeAsync(CancellationToken cancellationToken)` | Asynchronously initializes the managed architecture. 返回：A task representing initialization completion. |
| 方法 | `RecordEvents<TEvent>(int priority)` | Creates an `EventRecorder<T>` subscribed to the architecture's `TestArchitectureHarness.EventBus`. 返回：A disposable recorder capturing events published on `TestArchitectureHarness.EventBus`. |

### `TestArchitectureHarness.HarnessArchitecture` {#type-gframework-testing-architectures-testarchitectureharness-harnessarchitecture}

Concrete test architecture owned by `TestArchitectureHarness`.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HarnessArchitecture(IReadOnlyList<Action<IServiceCollection>>, IArchitectureConfiguration)` | Concrete test architecture owned by `TestArchitectureHarness`. |
| 方法 | `ConfigureServices(IServiceCollection)` | 继承自基类或接口文档。 |

## `GFramework.Testing.Events` {#ns-gframework-testing-events}

### `EventRecorder<TEvent>` {#type-gframework-testing-events-eventrecorder-1}

Records published events of type `TEvent` in publication order for deterministic assertions without coupling tests to a specific test framework.

> All read and mutation operations are thread-safe. Disposing the recorder unsubscribes from the underlying event source idempotently so subsequent publications are ignored.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `EventRecorder(Event<TEvent> source)` | Subscribes to a standalone `Event<T>` source. |
| 构造函数 | `EventRecorder(FilterableEvent<TEvent> source)` | Subscribes to a standalone `FilterableEvent<T>` source. |
| 构造函数 | `EventRecorder(Func<Action<TEvent>, IDisposable> subscribe)` | Subscribes using a custom registration delegate for any event source that exposes an `IDisposable` subscription handle. |
| 构造函数 | `EventRecorder(IEventBus eventBus, int priority)` | Subscribes to an `IEventBus` channel for `TEvent`. |
| 构造函数 | `EventRecorder(PriorityEvent<TEvent> source, int priority)` | Subscribes to a standalone `PriorityEvent<T>` source. |
| 属性 | `Count` | Gets the number of currently recorded events. |
| 属性 | `Events` | Gets an immutable point-in-time snapshot of all recorded events in arrival order. |
| 属性 | `HasEvents` | Gets a value indicating whether at least one event has been recorded. |
| 属性 | `IsDisposed` | Gets a value indicating whether this recorder has been disposed and detached from its source. |
| 属性 | `Last` | Gets the most recently recorded event. |
| 方法 | `Clear()` | Clears all recorded events while keeping the underlying subscription active. |
| 方法 | `Dispose()` | Unsubscribes from the event source idempotently. Previously recorded events remain readable. |
| 方法 | `Single()` | Returns the sole recorded event, throwing if zero or more than one event was captured. 返回：The single recorded event. |
| 方法 | `TryGetLast(ref TEvent value)` | Attempts to retrieve the most recently recorded event without throwing when empty. 返回：`true` when at least one event has been recorded; otherwise `false`. |

## `GFramework.Testing.Settings` {#ns-gframework-testing-settings}

### `InMemorySettingsRepository` {#type-gframework-testing-settings-inmemorysettingsrepository}

Fast, thread-safe in-memory implementation of `ISettingsDataRepository` for settings unit tests.

> Stores typed `IData` instances in memory without serialization overhead or reflection, keeping settings tests deterministic and NativeAOT-compatible. Optional fault-injection hooks allow simulating load, save, or delete failures cleanly.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Count` | Gets the number of stored settings entries. |
| 属性 | `DeleteCount` | Gets the total number of `InMemorySettingsRepository.DeleteAsync(IDataLocation, CancellationToken)` invocations. |
| 属性 | `FaultOnDelete` | Gets or sets an optional fault-injection callback evaluated on `InMemorySettingsRepository.DeleteAsync(IDataLocation, CancellationToken)`. |
| 属性 | `FaultOnLoad` | Gets or sets an optional fault-injection callback evaluated on `InMemorySettingsRepository.LoadAsync<T>(IDataLocation, CancellationToken)` and `InMemorySettingsRepository.LoadAllAsync(CancellationToken)` (with an empty key for `InMemorySettingsRepository.LoadAllAsync(CancellationToken)`). |
| 属性 | `FaultOnSave` | Gets or sets an optional fault-injection callback evaluated on `InMemorySettingsRepository.SaveAsync<T>(IDataLocation, TMethod, CancellationToken)` and `InMemorySettingsRepository.SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>>, CancellationToken)`. |
| 属性 | `LoadCount` | Gets the total number of `InMemorySettingsRepository.LoadAsync<T>(IDataLocation, CancellationToken)` and `InMemorySettingsRepository.LoadAllAsync(CancellationToken)` invocations. |
| 属性 | `RegisteredTypes` | Gets an immutable snapshot of all key-to-type mappings registered via `InMemorySettingsRepository.RegisterDataType(IDataLocation, Type)`. |
| 属性 | `RequireRegisteredTypesOnLoadAll` | Gets or sets a value indicating whether `InMemorySettingsRepository.LoadAllAsync(CancellationToken)` returns only keys that were registered via `InMemorySettingsRepository.RegisterDataType(IDataLocation, Type)`. Defaults to `false` so standalone tests can save and load entries without extra registration boilerplate. |
| 属性 | `SaveCount` | Gets the total number of `InMemorySettingsRepository.SaveAsync<T>(IDataLocation, TMethod, CancellationToken)` and `InMemorySettingsRepository.SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>>, CancellationToken)` invocations. |
| 方法 | `Clear()` | Clears all stored settings entries without modifying registered types, counters, or fault hooks. |
| 方法 | `DeleteAsync(IDataLocation, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `ExistsAsync(IDataLocation, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `LoadAllAsync(CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `LoadAsync<T>(IDataLocation, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `RegisterDataType(IDataLocation, Type)` | 继承自基类或接口文档。 |
| 方法 | `Reset()` | Clears all stored entries, registered types, counters, and fault hooks. |
| 方法 | `SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>>, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `SaveAsync<T>(IDataLocation, TMethod, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Seed(IDataLocation location, IData data)` | Seeds an entry directly into memory without incrementing `InMemorySettingsRepository.SaveCount` or triggering `InMemorySettingsRepository.FaultOnSave`. |
| 方法 | `TryGet<T>(IDataLocation location, ref T data)` | Attempts to inspect a stored entry without incrementing `InMemorySettingsRepository.LoadCount` or creating a default instance. 返回：`true` when a matching entry exists; otherwise `false`. |

## `GFramework.Testing.Storage` {#ns-gframework-testing-storage}

### `InMemoryStorage` {#type-gframework-testing-storage-inmemorystorage}

Deterministic, thread-safe in-memory test double implementing `IStorage`, `IStorageBackup`, and `IExclusiveSnapshotStorage` with fault-injection hooks, operation recording, and raw byte seeding for save/load failure tests.

> Storage semantics (key normalization, `user://` scheme preservation, path-traversal rejection, and virtual directories) delegate directly to `InMemoryStorage` so test behavior stays aligned with runtime storage contracts.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InMemoryStorage(ISerializer serializer)` | Deterministic, thread-safe in-memory test double implementing `IStorage`, `IStorageBackup`, and `IExclusiveSnapshotStorage` with fault-injection hooks, operation recording, and raw byte seeding for save/load failure tests. |
| 属性 | `Count` | Gets the number of stored entries currently present in memory. |
| 属性 | `FaultInjector` | Gets or sets an optional custom fault-injection callback evaluated before every storage operation. Returning a non-`null` `Exception` aborts the operation by throwing it. |
| 属性 | `Operations` | Gets an immutable point-in-time snapshot of all recorded storage operations. |
| 方法 | `Clear()` | Clears all stored entries and virtual directories while preserving fault rules and operation logs. |
| 方法 | `ClearFaults()` | Removes all queued fault rules and clears `InMemoryStorage.FaultInjector`. |
| 方法 | `ClearOperations()` | Clears the recorded operation log without modifying stored data or active fault rules. |
| 方法 | `CreateDirectoryAsync(string)` | 继承自基类或接口文档。 |
| 方法 | `Delete(string)` | 继承自基类或接口文档。 |
| 方法 | `DeleteAsync(string)` | 继承自基类或接口文档。 |
| 方法 | `DeserializeSnapshot<T>(StorageSnapshot)` | 继承自基类或接口文档。 |
| 方法 | `DirectoryExistsAsync(string)` | 继承自基类或接口文档。 |
| 方法 | `Exists(string)` | 继承自基类或接口文档。 |
| 方法 | `ExistsAsync(string)` | 继承自基类或接口文档。 |
| 方法 | `FailAll(StorageOperation operation, Exception exception, string keyFilter)` | Schedules a persistent fault rule that throws `exception` on every matching operation until `InMemoryStorage.ClearFaults()` or `InMemoryStorage.Reset()` is called. |
| 方法 | `FailAll(StorageOperation operation, Func<StorageFaultContext, Exception> exceptionFactory, string keyFilter)` | Schedules a persistent fault rule that invokes `exceptionFactory` on every matching operation until `InMemoryStorage.ClearFaults()` or `InMemoryStorage.Reset()` is called. |
| 方法 | `FailNext(StorageOperation operation, Exception exception, string keyFilter)` | Schedules a one-shot fault that throws `exception` on the next matching operation. |
| 方法 | `GetOperationCount(StorageOperation operation)` | Returns the number of recorded invocations of `operation`. 返回：The number of recorded invocations matching `operation`. |
| 方法 | `ListDirectoriesAsync(string)` | 继承自基类或接口文档。 |
| 方法 | `ListFilesAsync(string)` | 继承自基类或接口文档。 |
| 方法 | `Read<T>(string)` | 继承自基类或接口文档。 |
| 方法 | `Read<T>(string, TMethod)` | 继承自基类或接口文档。 |
| 方法 | `ReadAsync<T>(string)` | 继承自基类或接口文档。 |
| 方法 | `ReadSnapshotAsync(string, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Reset()` | Clears all stored entries, virtual directories, recorded operations, and fault rules. |
| 方法 | `SeedRawBytes(string key, byte[] bytes)` | Seeds raw bytes directly into memory without triggering fault injection or recording an operation. |
| 方法 | `SeedText(string key, string text)` | Seeds UTF-8 text directly into memory without triggering fault injection or recording an operation. |
| 方法 | `TryCreateSnapshotAsync(string, StorageSnapshot, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `TryGetRawBytes(string key)` | Inspects raw stored bytes for `key` without triggering fault injection or recording an operation. 返回：A copy of the stored bytes, or `null` when the key does not exist. |
| 方法 | `TryGetText(string key)` | Inspects UTF-8 decoded text for `key` without triggering fault injection or recording an operation. 返回：The decoded text, or `null` when the key does not exist. |
| 方法 | `Write<T>(string, TMethod)` | 继承自基类或接口文档。 |
| 方法 | `WriteAsync<T>(string, TMethod)` | 继承自基类或接口文档。 |
| 方法 | `WriteSnapshotAsync(string, StorageSnapshot, CancellationToken)` | 继承自基类或接口文档。 |

### `InMemoryStorage.FaultRule` {#type-gframework-testing-storage-inmemorystorage-faultrule}

Represents one registered fault-injection rule.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FaultRule(StorageOperation, string, Func<StorageFaultContext, Exception>, bool)` | Represents one registered fault-injection rule. |
| 方法 | `Matches(StorageFaultContext context)` | Returns `true` when this rule matches `context`. 返回：`true` if the operation and optional key filter match; otherwise `false`. |

### `StorageFaultContext` {#type-gframework-testing-storage-storagefaultcontext}

Describes a pending operation on `InMemoryStorage` passed to fault-injection hooks.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StorageFaultContext(StorageOperation Operation, string Key, bool IsAsync)` | Describes a pending operation on `InMemoryStorage` passed to fault-injection hooks. |
| 属性 | `IsAsync` | `true` for asynchronous API calls; `false` for synchronous API calls. |
| 属性 | `Key` | The storage key or directory path associated with the operation, or an empty string when not applicable. |
| 属性 | `Operation` | The storage operation being invoked. |

### `StorageOperation` {#type-gframework-testing-storage-storageoperation}

Identifies the storage operation being executed on `InMemoryStorage` for fault injection and operation recording.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `CreateDirectory` | Directory creation (`CreateDirectoryAsync`). |
| 字段 | `Delete` | Key deletion (`Delete` / `DeleteAsync`). |
| 字段 | `DeserializeSnapshot` | Snapshot deserialization (`DeserializeSnapshot`). |
| 字段 | `DirectoryExists` | Directory existence check (`DirectoryExistsAsync`). |
| 字段 | `Exists` | Key existence check (`Exists` / `ExistsAsync`). |
| 字段 | `ListDirectories` | Child directory enumeration (`ListDirectoriesAsync`). |
| 字段 | `ListFiles` | Child file enumeration (`ListFilesAsync`). |
| 字段 | `Read` | Typed value read (`Read` / `ReadAsync`). |
| 字段 | `ReadSnapshot` | Raw lossless snapshot read (`ReadSnapshotAsync`). |
| 字段 | `TryCreateSnapshot` | Atomic exclusive snapshot creation (`TryCreateSnapshotAsync`). |
| 字段 | `Write` | Typed value write (`Write` / `WriteAsync`). |
| 字段 | `WriteSnapshot` | Raw lossless snapshot write (`WriteSnapshotAsync`). |

### `StorageOperationRecord` {#type-gframework-testing-storage-storageoperationrecord}

Records one observed operation on `InMemoryStorage`.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StorageOperationRecord(StorageOperation Operation, string Key, bool IsAsync, bool Faulted)` | Records one observed operation on `InMemoryStorage`. |
| 属性 | `Faulted` | `true` if an injected fault aborted the operation; otherwise `false`. |
| 属性 | `IsAsync` | `true` for asynchronous API calls; `false` for synchronous API calls. |
| 属性 | `Key` | The storage key or directory path associated with the operation, or an empty string when not applicable. |
| 属性 | `Operation` | The storage operation that was invoked. |

## `GFramework.Testing.Time` {#ns-gframework-testing-time}

### `ManualTimeSource` {#type-gframework-testing-time-manualtimesource}

Deterministic, manually controlled clock that acts simultaneously as a BCL `TimeProvider`, a coroutine `ITimeSource`, and a framework `ITimeProvider`.

> Time never advances on its own unless `ManualTimeSource.AutoStepDelta` is configured and `ManualTimeSource.Update()` is called. Timers created through `ManualTimeSource.CreateTimer(TimerCallback, object, TimeSpan, TimeSpan)` (including `Task.Delay(TimeSpan, TimeProvider)`) fire deterministically in chronological order when `ManualTimeSource.Advance(double)`, `ManualTimeSource.Advance(TimeSpan)`, or `ManualTimeSource.StepFrames(int, double)` moves the clock past their due time.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ManualTimeSource(DateTimeOffset? startUtc, TimeZoneInfo localTimeZone, double? autoStepDelta)` | Initializes a deterministic manual time source. |
| 属性 | `AutoStepDelta` | Gets or sets an optional fixed delta in seconds applied when `ManualTimeSource.Update()` is invoked. |
| 属性 | `CurrentTime` | 继承自基类或接口文档。 |
| 属性 | `DeltaTime` | 继承自基类或接口文档。 |
| 属性 | `FrameCount` | Gets the total number of manual steps applied since construction or the last `ManualTimeSource.Reset(DateTimeOffset?)`. |
| 属性 | `LocalTimeZone` | 继承自基类或接口文档。 |
| 属性 | `TimestampFrequency` | 继承自基类或接口文档。 |
| 属性 | `UtcNow` | 继承自基类或接口文档。 |
| 方法 | `Advance(double seconds)` | Advances the clock by `seconds`, updating `ManualTimeSource.DeltaTime`, `ManualTimeSource.CurrentTime`, `ManualTimeSource.FrameCount`, and firing any due timers. |
| 方法 | `Advance(TimeSpan duration)` | Advances the clock by `duration`, updating `ManualTimeSource.DeltaTime`, `ManualTimeSource.CurrentTime`, `ManualTimeSource.FrameCount`, and firing any due timers. |
| 方法 | `CreateTimer(TimerCallback, object, TimeSpan, TimeSpan)` | 继承自基类或接口文档。 |
| 方法 | `GetTimestamp()` | 继承自基类或接口文档。 |
| 方法 | `GetUtcNow()` | 继承自基类或接口文档。 |
| 方法 | `Reset(DateTimeOffset? startUtc)` | Resets elapsed time, frame count, and active timers back to zero, disposing all previously created timer handles. |
| 方法 | `StepFrames(int count, double dt)` | Advances the clock by `count` consecutive frames of duration `dt` seconds. |
| 方法 | `StepFrames(int count, double dt, Action<int> onFrame)` | Advances the clock by `count` frames of duration `dt` seconds, invoking `onFrame` after each frame advance with the zero-based frame index. |
| 方法 | `Update()` | 继承自基类或接口文档。 |
| 字段 | `DefaultStartUtc` | Default deterministic UTC starting timestamp (`2026-01-01T00:00:00Z`). |

### `ManualTimeSource.ManualTimer` {#type-gframework-testing-time-manualtimesource-manualtimer}

Deterministic timer backed by `ManualTimeSource`.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ManualTimer(ManualTimeSource, TimerCallback, object)` | Deterministic timer backed by `ManualTimeSource`. |
| 属性 | `IsDisposed` | Gets a value indicating whether the timer has been disposed. |
| 属性 | `NextDueTicks` | Gets the next scheduled due timestamp in ticks, or `long.MaxValue` when disabled. |
| 方法 | `Change(TimeSpan, TimeSpan)` | 继承自基类或接口文档。 |
| 方法 | `ConsumeDueTickLocked()` | Advances or disables the next due tick before invoking the callback outside the lock. |
| 方法 | `Dispose()` | 继承自基类或接口文档。 |
| 方法 | `DisposeAsync()` | 继承自基类或接口文档。 |
| 方法 | `InvokeCallback()` | Invokes the registered timer callback outside the owner's lock. |
| 方法 | `IsDue(long currentTicks)` | Determines whether this timer is active and due at or before `currentTicks`. 返回：`true` when the timer should fire; otherwise `false`. |
| 方法 | `MarkDisposedLocked()` | Marks the timer as disposed while holding the owner's synchronization lock. |
| 方法 | `ScheduleLocked(long nowTicks, TimeSpan dueTime, TimeSpan period)` | Updates the timer schedule while holding the owner's synchronization lock. 返回：`true` if the callback should be invoked immediately outside the lock. |
