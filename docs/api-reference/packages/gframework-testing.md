---
title: "GFramework.Testing API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Testing."
packages:
  - "GeWuYou.GFramework.Testing"
doc_type: "reference"
generated: true
---

# GFramework.Testing {#overview}

Test-framework-agnostic, AOT-compatible test doubles and harnesses for GFramework: TestArchitectureHarness, ManualTimeSource, fault-injectable InMemoryStorage, EventRecorder, and InMemorySettingsRepository.

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Testing` |
| Assembly | `GFramework.Testing` |
| Target Frameworks | `net8.0;net9.0;net10.0` |
| Namespaces | 5 |
| Documented Types | 11 |

## Namespaces {#namespaces}

| Namespace | Types |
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

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TestArchitectureHarness(Action<IServiceCollection> configureServices, IArchitectureConfiguration configuration)` | Creates a harness that owns a fresh test `Architecture`. |
| Constructor | `TestArchitectureHarness(IArchitecture architecture)` | Creates a harness that manages the lifecycle of an externally constructed `IArchitecture`. |
| Property | `Architecture` | Gets the underlying `IArchitecture` managed by this harness. |
| Property | `EventBus` | Gets the default `IEventBus` registered in the architecture container. |
| Property | `IsDisposed` | Gets a value indicating whether this harness has been disposed. |
| Property | `IsInitialized` | Gets a value indicating whether initialization has been started through this harness. |
| Property | `Services` | Gets the root `IServiceProvider` exposed by `TestArchitectureHarness.Architecture`. |
| Method | `AddComponent<TComponent>(int order)` | Registers a container-owned lifecycle component under its concrete type before startup. Returns: This harness for fluent chaining. |
| Method | `AddComponent<TService, TImplementation>(int order)` | Registers a container-owned lifecycle component under its service contract before startup. Returns: This harness for fluent chaining. |
| Method | `AddComponent<TService>(TService instance, int order)` | Registers a caller-owned lifecycle component instance before startup. Returns: This harness for fluent chaining. |
| Method | `AddModule(IArchitectureModule module)` | Registers an `IArchitectureModule` before startup. Returns: This harness for fluent chaining. |
| Method | `AddSingleton<TService, TImplementation>()` | Registers a container-owned singleton implementation before startup. Returns: This harness for fluent chaining. |
| Method | `AddSingleton<TService>(TService instance)` | Registers a caller-owned singleton instance before startup. Returns: This harness for fluent chaining. |
| Method | `ConfigureServices(Action<IServiceCollection> configure)` | Appends a service registration callback executed when the owned test architecture builds its container. Returns: This harness for fluent chaining. |
| Method | `CreateStarted(Action<IServiceCollection> configureServices, IArchitectureConfiguration configuration)` | Creates and synchronously initializes a test architecture harness. Returns: An initialized `TestArchitectureHarness` ready for service resolution. |
| Method | `CreateStartedAsync(Action<IServiceCollection> configureServices, IArchitectureConfiguration configuration, CancellationToken cancellationToken)` | Creates and asynchronously initializes a test architecture harness. Returns: An initialized `TestArchitectureHarness` ready for service resolution. |
| Method | `DestroyAsync()` | Destroys the underlying architecture idempotently and marks the harness as disposed. Returns: A `ValueTask` representing shutdown completion. |
| Method | `Dispose()` | Synchronously destroys the managed architecture and releases its DI container. |
| Method | `DisposeAsync()` | Inherited documentation. |
| Method | `GetRequiredService<TService>()` | Resolves a required service from `TestArchitectureHarness.Services`. Returns: The resolved service instance. |
| Method | `GetService<TService>()` | Resolves an optional service from `TestArchitectureHarness.Services`. Returns: The resolved service instance, or `null` when not registered. |
| Method | `GetServices<TService>()` | Resolves all registered instances of `TService` in registration order. Returns: A read-only snapshot of all matching services. |
| Method | `Initialize()` | Synchronously initializes the managed architecture. |
| Method | `InitializeAsync(CancellationToken cancellationToken)` | Asynchronously initializes the managed architecture. Returns: A task representing initialization completion. |
| Method | `RecordEvents<TEvent>(int priority)` | Creates an `EventRecorder<T>` subscribed to the architecture's `TestArchitectureHarness.EventBus`. Returns: A disposable recorder capturing events published on `TestArchitectureHarness.EventBus`. |

### `TestArchitectureHarness.HarnessArchitecture` {#type-gframework-testing-architectures-testarchitectureharness-harnessarchitecture}

Concrete test architecture owned by `TestArchitectureHarness`.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HarnessArchitecture(IReadOnlyList<Action<IServiceCollection>>, IArchitectureConfiguration)` | Concrete test architecture owned by `TestArchitectureHarness`. |
| Method | `ConfigureServices(IServiceCollection)` | Inherited documentation. |

## `GFramework.Testing.Events` {#ns-gframework-testing-events}

### `EventRecorder<TEvent>` {#type-gframework-testing-events-eventrecorder-1}

Records published events of type `TEvent` in publication order for deterministic assertions without coupling tests to a specific test framework.

> All read and mutation operations are thread-safe. Disposing the recorder unsubscribes from the underlying event source idempotently so subsequent publications are ignored.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `EventRecorder(Event<TEvent> source)` | Subscribes to a standalone `Event<T>` source. |
| Constructor | `EventRecorder(FilterableEvent<TEvent> source)` | Subscribes to a standalone `FilterableEvent<T>` source. |
| Constructor | `EventRecorder(Func<Action<TEvent>, IDisposable> subscribe)` | Subscribes using a custom registration delegate for any event source that exposes an `IDisposable` subscription handle. |
| Constructor | `EventRecorder(IEventBus eventBus, int priority)` | Subscribes to an `IEventBus` channel for `TEvent`. |
| Constructor | `EventRecorder(PriorityEvent<TEvent> source, int priority)` | Subscribes to a standalone `PriorityEvent<T>` source. |
| Property | `Count` | Gets the number of currently recorded events. |
| Property | `Events` | Gets an immutable point-in-time snapshot of all recorded events in arrival order. |
| Property | `HasEvents` | Gets a value indicating whether at least one event has been recorded. |
| Property | `IsDisposed` | Gets a value indicating whether this recorder has been disposed and detached from its source. |
| Property | `Last` | Gets the most recently recorded event. |
| Method | `Clear()` | Clears all recorded events while keeping the underlying subscription active. |
| Method | `Dispose()` | Unsubscribes from the event source idempotently. Previously recorded events remain readable. |
| Method | `Single()` | Returns the sole recorded event, throwing if zero or more than one event was captured. Returns: The single recorded event. |
| Method | `TryGetLast(ref TEvent value)` | Attempts to retrieve the most recently recorded event without throwing when empty. Returns: `true` when at least one event has been recorded; otherwise `false`. |

## `GFramework.Testing.Settings` {#ns-gframework-testing-settings}

### `InMemorySettingsRepository` {#type-gframework-testing-settings-inmemorysettingsrepository}

Fast, thread-safe in-memory implementation of `ISettingsDataRepository` for settings unit tests.

> Stores typed `IData` instances in memory without serialization overhead or reflection, keeping settings tests deterministic and NativeAOT-compatible. Optional fault-injection hooks allow simulating load, save, or delete failures cleanly.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Count` | Gets the number of stored settings entries. |
| Property | `DeleteCount` | Gets the total number of `InMemorySettingsRepository.DeleteAsync(IDataLocation, CancellationToken)` invocations. |
| Property | `FaultOnDelete` | Gets or sets an optional fault-injection callback evaluated on `InMemorySettingsRepository.DeleteAsync(IDataLocation, CancellationToken)`. |
| Property | `FaultOnLoad` | Gets or sets an optional fault-injection callback evaluated on `InMemorySettingsRepository.LoadAsync<T>(IDataLocation, CancellationToken)` and `InMemorySettingsRepository.LoadAllAsync(CancellationToken)` (with an empty key for `InMemorySettingsRepository.LoadAllAsync(CancellationToken)`). |
| Property | `FaultOnSave` | Gets or sets an optional fault-injection callback evaluated on `InMemorySettingsRepository.SaveAsync<T>(IDataLocation, TMethod, CancellationToken)` and `InMemorySettingsRepository.SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>>, CancellationToken)`. |
| Property | `LoadCount` | Gets the total number of `InMemorySettingsRepository.LoadAsync<T>(IDataLocation, CancellationToken)` and `InMemorySettingsRepository.LoadAllAsync(CancellationToken)` invocations. |
| Property | `RegisteredTypes` | Gets an immutable snapshot of all key-to-type mappings registered via `InMemorySettingsRepository.RegisterDataType(IDataLocation, Type)`. |
| Property | `RequireRegisteredTypesOnLoadAll` | Gets or sets a value indicating whether `InMemorySettingsRepository.LoadAllAsync(CancellationToken)` returns only keys that were registered via `InMemorySettingsRepository.RegisterDataType(IDataLocation, Type)`. Defaults to `false` so standalone tests can save and load entries without extra registration boilerplate. |
| Property | `SaveCount` | Gets the total number of `InMemorySettingsRepository.SaveAsync<T>(IDataLocation, TMethod, CancellationToken)` and `InMemorySettingsRepository.SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>>, CancellationToken)` invocations. |
| Method | `Clear()` | Clears all stored settings entries without modifying registered types, counters, or fault hooks. |
| Method | `DeleteAsync(IDataLocation, CancellationToken)` | Inherited documentation. |
| Method | `ExistsAsync(IDataLocation, CancellationToken)` | Inherited documentation. |
| Method | `LoadAllAsync(CancellationToken)` | Inherited documentation. |
| Method | `LoadAsync<T>(IDataLocation, CancellationToken)` | Inherited documentation. |
| Method | `RegisterDataType(IDataLocation, Type)` | Inherited documentation. |
| Method | `Reset()` | Clears all stored entries, registered types, counters, and fault hooks. |
| Method | `SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>>, CancellationToken)` | Inherited documentation. |
| Method | `SaveAsync<T>(IDataLocation, TMethod, CancellationToken)` | Inherited documentation. |
| Method | `Seed(IDataLocation location, IData data)` | Seeds an entry directly into memory without incrementing `InMemorySettingsRepository.SaveCount` or triggering `InMemorySettingsRepository.FaultOnSave`. |
| Method | `TryGet<T>(IDataLocation location, ref T data)` | Attempts to inspect a stored entry without incrementing `InMemorySettingsRepository.LoadCount` or creating a default instance. Returns: `true` when a matching entry exists; otherwise `false`. |

## `GFramework.Testing.Storage` {#ns-gframework-testing-storage}

### `InMemoryStorage` {#type-gframework-testing-storage-inmemorystorage}

Deterministic, thread-safe in-memory test double implementing `IStorage`, `IStorageBackup`, and `IExclusiveSnapshotStorage` with fault-injection hooks, operation recording, and raw byte seeding for save/load failure tests.

> Storage semantics (key normalization, `user://` scheme preservation, path-traversal rejection, and virtual directories) delegate directly to `InMemoryStorage` so test behavior stays aligned with runtime storage contracts.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InMemoryStorage(ISerializer serializer)` | Deterministic, thread-safe in-memory test double implementing `IStorage`, `IStorageBackup`, and `IExclusiveSnapshotStorage` with fault-injection hooks, operation recording, and raw byte seeding for save/load failure tests. |
| Property | `Count` | Gets the number of stored entries currently present in memory. |
| Property | `FaultInjector` | Gets or sets an optional custom fault-injection callback evaluated before every storage operation. Returning a non-`null` `Exception` aborts the operation by throwing it. |
| Property | `Operations` | Gets an immutable point-in-time snapshot of all recorded storage operations. |
| Method | `Clear()` | Clears all stored entries and virtual directories while preserving fault rules and operation logs. |
| Method | `ClearFaults()` | Removes all queued fault rules and clears `InMemoryStorage.FaultInjector`. |
| Method | `ClearOperations()` | Clears the recorded operation log without modifying stored data or active fault rules. |
| Method | `CreateDirectoryAsync(string)` | Inherited documentation. |
| Method | `Delete(string)` | Inherited documentation. |
| Method | `DeleteAsync(string)` | Inherited documentation. |
| Method | `DeserializeSnapshot<T>(StorageSnapshot)` | Inherited documentation. |
| Method | `DirectoryExistsAsync(string)` | Inherited documentation. |
| Method | `Exists(string)` | Inherited documentation. |
| Method | `ExistsAsync(string)` | Inherited documentation. |
| Method | `FailAll(StorageOperation operation, Exception exception, string keyFilter)` | Schedules a persistent fault rule that throws `exception` on every matching operation until `InMemoryStorage.ClearFaults()` or `InMemoryStorage.Reset()` is called. |
| Method | `FailAll(StorageOperation operation, Func<StorageFaultContext, Exception> exceptionFactory, string keyFilter)` | Schedules a persistent fault rule that invokes `exceptionFactory` on every matching operation until `InMemoryStorage.ClearFaults()` or `InMemoryStorage.Reset()` is called. |
| Method | `FailNext(StorageOperation operation, Exception exception, string keyFilter)` | Schedules a one-shot fault that throws `exception` on the next matching operation. |
| Method | `GetOperationCount(StorageOperation operation)` | Returns the number of recorded invocations of `operation`. Returns: The number of recorded invocations matching `operation`. |
| Method | `ListDirectoriesAsync(string)` | Inherited documentation. |
| Method | `ListFilesAsync(string)` | Inherited documentation. |
| Method | `Read<T>(string)` | Inherited documentation. |
| Method | `Read<T>(string, TMethod)` | Inherited documentation. |
| Method | `ReadAsync<T>(string)` | Inherited documentation. |
| Method | `ReadSnapshotAsync(string, CancellationToken)` | Inherited documentation. |
| Method | `Reset()` | Clears all stored entries, virtual directories, recorded operations, and fault rules. |
| Method | `SeedRawBytes(string key, byte[] bytes)` | Seeds raw bytes directly into memory without triggering fault injection or recording an operation. |
| Method | `SeedText(string key, string text)` | Seeds UTF-8 text directly into memory without triggering fault injection or recording an operation. |
| Method | `TryCreateSnapshotAsync(string, StorageSnapshot, CancellationToken)` | Inherited documentation. |
| Method | `TryGetRawBytes(string key)` | Inspects raw stored bytes for `key` without triggering fault injection or recording an operation. Returns: A copy of the stored bytes, or `null` when the key does not exist. |
| Method | `TryGetText(string key)` | Inspects UTF-8 decoded text for `key` without triggering fault injection or recording an operation. Returns: The decoded text, or `null` when the key does not exist. |
| Method | `Write<T>(string, TMethod)` | Inherited documentation. |
| Method | `WriteAsync<T>(string, TMethod)` | Inherited documentation. |
| Method | `WriteSnapshotAsync(string, StorageSnapshot, CancellationToken)` | Inherited documentation. |

### `InMemoryStorage.FaultRule` {#type-gframework-testing-storage-inmemorystorage-faultrule}

Represents one registered fault-injection rule.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FaultRule(StorageOperation, string, Func<StorageFaultContext, Exception>, bool)` | Represents one registered fault-injection rule. |
| Method | `Matches(StorageFaultContext context)` | Returns `true` when this rule matches `context`. Returns: `true` if the operation and optional key filter match; otherwise `false`. |

### `StorageFaultContext` {#type-gframework-testing-storage-storagefaultcontext}

Describes a pending operation on `InMemoryStorage` passed to fault-injection hooks.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StorageFaultContext(StorageOperation Operation, string Key, bool IsAsync)` | Describes a pending operation on `InMemoryStorage` passed to fault-injection hooks. |
| Property | `IsAsync` | `true` for asynchronous API calls; `false` for synchronous API calls. |
| Property | `Key` | The storage key or directory path associated with the operation, or an empty string when not applicable. |
| Property | `Operation` | The storage operation being invoked. |

### `StorageOperation` {#type-gframework-testing-storage-storageoperation}

Identifies the storage operation being executed on `InMemoryStorage` for fault injection and operation recording.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `CreateDirectory` | Directory creation (`CreateDirectoryAsync`). |
| Field | `Delete` | Key deletion (`Delete` / `DeleteAsync`). |
| Field | `DeserializeSnapshot` | Snapshot deserialization (`DeserializeSnapshot`). |
| Field | `DirectoryExists` | Directory existence check (`DirectoryExistsAsync`). |
| Field | `Exists` | Key existence check (`Exists` / `ExistsAsync`). |
| Field | `ListDirectories` | Child directory enumeration (`ListDirectoriesAsync`). |
| Field | `ListFiles` | Child file enumeration (`ListFilesAsync`). |
| Field | `Read` | Typed value read (`Read` / `ReadAsync`). |
| Field | `ReadSnapshot` | Raw lossless snapshot read (`ReadSnapshotAsync`). |
| Field | `TryCreateSnapshot` | Atomic exclusive snapshot creation (`TryCreateSnapshotAsync`). |
| Field | `Write` | Typed value write (`Write` / `WriteAsync`). |
| Field | `WriteSnapshot` | Raw lossless snapshot write (`WriteSnapshotAsync`). |

### `StorageOperationRecord` {#type-gframework-testing-storage-storageoperationrecord}

Records one observed operation on `InMemoryStorage`.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StorageOperationRecord(StorageOperation Operation, string Key, bool IsAsync, bool Faulted)` | Records one observed operation on `InMemoryStorage`. |
| Property | `Faulted` | `true` if an injected fault aborted the operation; otherwise `false`. |
| Property | `IsAsync` | `true` for asynchronous API calls; `false` for synchronous API calls. |
| Property | `Key` | The storage key or directory path associated with the operation, or an empty string when not applicable. |
| Property | `Operation` | The storage operation that was invoked. |

## `GFramework.Testing.Time` {#ns-gframework-testing-time}

### `ManualTimeSource` {#type-gframework-testing-time-manualtimesource}

Deterministic, manually controlled clock that acts simultaneously as a BCL `TimeProvider`, a coroutine `ITimeSource`, and a framework `ITimeProvider`.

> Time never advances on its own unless `ManualTimeSource.AutoStepDelta` is configured and `ManualTimeSource.Update()` is called. Timers created through `ManualTimeSource.CreateTimer(TimerCallback, object, TimeSpan, TimeSpan)` (including `Task.Delay(TimeSpan, TimeProvider)`) fire deterministically in chronological order when `ManualTimeSource.Advance(double)`, `ManualTimeSource.Advance(TimeSpan)`, or `ManualTimeSource.StepFrames(int, double)` moves the clock past their due time.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ManualTimeSource(DateTimeOffset? startUtc, TimeZoneInfo localTimeZone, double? autoStepDelta)` | Initializes a deterministic manual time source. |
| Property | `AutoStepDelta` | Gets or sets an optional fixed delta in seconds applied when `ManualTimeSource.Update()` is invoked. |
| Property | `CurrentTime` | Inherited documentation. |
| Property | `DeltaTime` | Inherited documentation. |
| Property | `FrameCount` | Gets the total number of manual steps applied since construction or the last `ManualTimeSource.Reset(DateTimeOffset?)`. |
| Property | `LocalTimeZone` | Inherited documentation. |
| Property | `TimestampFrequency` | Inherited documentation. |
| Property | `UtcNow` | Inherited documentation. |
| Method | `Advance(double seconds)` | Advances the clock by `seconds`, updating `ManualTimeSource.DeltaTime`, `ManualTimeSource.CurrentTime`, `ManualTimeSource.FrameCount`, and firing any due timers. |
| Method | `Advance(TimeSpan duration)` | Advances the clock by `duration`, updating `ManualTimeSource.DeltaTime`, `ManualTimeSource.CurrentTime`, `ManualTimeSource.FrameCount`, and firing any due timers. |
| Method | `CreateTimer(TimerCallback, object, TimeSpan, TimeSpan)` | Inherited documentation. |
| Method | `GetTimestamp()` | Inherited documentation. |
| Method | `GetUtcNow()` | Inherited documentation. |
| Method | `Reset(DateTimeOffset? startUtc)` | Resets elapsed time, frame count, and active timers back to zero, disposing all previously created timer handles. |
| Method | `StepFrames(int count, double dt)` | Advances the clock by `count` consecutive frames of duration `dt` seconds. |
| Method | `StepFrames(int count, double dt, Action<int> onFrame)` | Advances the clock by `count` frames of duration `dt` seconds, invoking `onFrame` after each frame advance with the zero-based frame index. |
| Method | `Update()` | Inherited documentation. |
| Field | `DefaultStartUtc` | Default deterministic UTC starting timestamp (`2026-01-01T00:00:00Z`). |

### `ManualTimeSource.ManualTimer` {#type-gframework-testing-time-manualtimesource-manualtimer}

Deterministic timer backed by `ManualTimeSource`.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ManualTimer(ManualTimeSource, TimerCallback, object)` | Deterministic timer backed by `ManualTimeSource`. |
| Property | `IsDisposed` | Gets a value indicating whether the timer has been disposed. |
| Property | `NextDueTicks` | Gets the next scheduled due timestamp in ticks, or `long.MaxValue` when disabled. |
| Method | `Change(TimeSpan, TimeSpan)` | Inherited documentation. |
| Method | `ConsumeDueTickLocked()` | Advances or disables the next due tick before invoking the callback outside the lock. |
| Method | `Dispose()` | Inherited documentation. |
| Method | `DisposeAsync()` | Inherited documentation. |
| Method | `InvokeCallback()` | Invokes the registered timer callback outside the owner's lock. |
| Method | `IsDue(long currentTicks)` | Determines whether this timer is active and due at or before `currentTicks`. Returns: `true` when the timer should fire; otherwise `false`. |
| Method | `MarkDisposedLocked()` | Marks the timer as disposed while holding the owner's synchronization lock. |
| Method | `ScheduleLocked(long nowTicks, TimeSpan dueTime, TimeSpan period)` | Updates the timer schedule while holding the owner's synchronization lock. Returns: `true` if the callback should be invoked immediately outside the lock. |
