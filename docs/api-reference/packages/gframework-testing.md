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
| Documented Types | 8 |

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Testing.Architectures`](#ns-gframework-testing-architectures) | 1 |
| [`GFramework.Testing.Events`](#ns-gframework-testing-events) | 1 |
| [`GFramework.Testing.Settings`](#ns-gframework-testing-settings) | 1 |
| [`GFramework.Testing.Storage`](#ns-gframework-testing-storage) | 4 |
| [`GFramework.Testing.Time`](#ns-gframework-testing-time) | 1 |

## `GFramework.Testing.Architectures` {#ns-gframework-testing-architectures}

### `TestArchitectureHarness` {#type-gframework-testing-architectures-testarchitectureharness}

`public sealed class TestArchitectureHarness`

Manages creation, service registration, startup, lookup, and deterministic teardown of a test `IArchitecture` instance without requiring a specific test runner.

> When no explicit `IArchitectureConfiguration` is supplied, the harness configures `NullLoggerFactory.Instance` so tests do not spin up console logging noise. Both `TestArchitectureHarness.DisposeAsync()` and `TestArchitectureHarness.Dispose()` are idempotent and delegate to `DestroyAsync` on the underlying architecture.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TestArchitectureHarness(Action<IServiceCollection>? configureServices, IArchitectureConfiguration? configuration)` | Creates a harness that owns a fresh test `Architecture`. |
| Constructor | `TestArchitectureHarness(IArchitecture architecture)` | Creates a harness that manages the lifecycle of an externally constructed `IArchitecture`. |
| Property | `bool IsDisposed { get; }` | Gets a value indicating whether this harness has been disposed. |
| Property | `bool IsInitialized { get; }` | Gets a value indicating whether initialization has been started through this harness. |
| Property | `IArchitecture Architecture { get; }` | Gets the underlying `IArchitecture` managed by this harness. |
| Property | `IEventBus EventBus { get; }` | Gets the default `IEventBus` registered in the architecture container. |
| Property | `IServiceProvider Services { get; }` | Gets the root `IServiceProvider` exposed by `TestArchitectureHarness.Architecture`. |
| Method | `EventRecorder<TEvent> RecordEvents<TEvent>(int priority)` | Creates an `EventRecorder<T>` subscribed to the architecture's `TestArchitectureHarness.EventBus`. Returns: A disposable recorder capturing events published on `TestArchitectureHarness.EventBus`. |
| Method | `IReadOnlyList<TService> GetServices<TService>()` | Resolves all registered instances of `TService` in registration order. Returns: A read-only snapshot of all matching services. |
| Method | `Task InitializeAsync(CancellationToken cancellationToken)` | Asynchronously initializes the managed architecture. Returns: A task representing initialization completion. |
| Method | `Task<TestArchitectureHarness> CreateStartedAsync(Action<IServiceCollection>? configureServices, IArchitectureConfiguration? configuration, CancellationToken cancellationToken)` | Creates and asynchronously initializes a test architecture harness. Returns: An initialized `TestArchitectureHarness` ready for service resolution. |
| Method | `TestArchitectureHarness AddComponent<TComponent>(int order)` | Registers a container-owned lifecycle component under its concrete type before startup. Returns: This harness for fluent chaining. |
| Method | `TestArchitectureHarness AddComponent<TService, TImplementation>(int order)` | Registers a container-owned lifecycle component under its service contract before startup. Returns: This harness for fluent chaining. |
| Method | `TestArchitectureHarness AddComponent<TService>(TService instance, int order)` | Registers a caller-owned lifecycle component instance before startup. Returns: This harness for fluent chaining. |
| Method | `TestArchitectureHarness AddModule(IArchitectureModule module)` | Registers an `IArchitectureModule` before startup. Returns: This harness for fluent chaining. |
| Method | `TestArchitectureHarness AddSingleton<TService, TImplementation>()` | Registers a container-owned singleton implementation before startup. Returns: This harness for fluent chaining. |
| Method | `TestArchitectureHarness AddSingleton<TService>(TService instance)` | Registers a caller-owned singleton instance before startup. Returns: This harness for fluent chaining. |
| Method | `TestArchitectureHarness ConfigureServices(Action<IServiceCollection> configure)` | Appends a service registration callback executed when the owned test architecture builds its container. Returns: This harness for fluent chaining. |
| Method | `TestArchitectureHarness CreateStarted(Action<IServiceCollection>? configureServices, IArchitectureConfiguration? configuration)` | Creates and synchronously initializes a test architecture harness. Returns: An initialized `TestArchitectureHarness` ready for service resolution. |
| Method | `TService GetRequiredService<TService>()` | Resolves a required service from `TestArchitectureHarness.Services`. Returns: The resolved service instance. |
| Method | `TService? GetService<TService>()` | Resolves an optional service from `TestArchitectureHarness.Services`. Returns: The resolved service instance, or `null` when not registered. |
| Method | `ValueTask DestroyAsync()` | Destroys the underlying architecture idempotently and marks the harness as disposed. Returns: A `ValueTask` representing shutdown completion. |
| Method | `ValueTask DisposeAsync()` | Inherited documentation. |
| Method | `void Dispose()` | Synchronously destroys the managed architecture and releases its DI container. |
| Method | `void Initialize()` | Synchronously initializes the managed architecture. |

## `GFramework.Testing.Events` {#ns-gframework-testing-events}

### `EventRecorder<TEvent>` {#type-gframework-testing-events-eventrecorder-1}

`public sealed class EventRecorder<TEvent>`

Records published events of type `TEvent` in publication order for deterministic assertions without coupling tests to a specific test framework.

> All read and mutation operations are thread-safe. Disposing the recorder unsubscribes from the underlying event source idempotently so subsequent publications are ignored.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `EventRecorder(Event<TEvent> source)` | Subscribes to a standalone `Event<T>` source. |
| Constructor | `EventRecorder(FilterableEvent<TEvent> source)` | Subscribes to a standalone `FilterableEvent<T>` source. |
| Constructor | `EventRecorder(Func<Action<TEvent>, IDisposable> subscribe)` | Subscribes using a custom registration delegate for any event source that exposes an `IDisposable` subscription handle. |
| Constructor | `EventRecorder(IEventBus eventBus, int priority)` | Subscribes to an `IEventBus` channel for `TEvent`. |
| Constructor | `EventRecorder(PriorityEvent<TEvent> source, int priority)` | Subscribes to a standalone `PriorityEvent<T>` source. |
| Property | `bool HasEvents { get; }` | Gets a value indicating whether at least one event has been recorded. |
| Property | `bool IsDisposed { get; }` | Gets a value indicating whether this recorder has been disposed and detached from its source. |
| Property | `int Count { get; }` | Gets the number of currently recorded events. |
| Property | `IReadOnlyList<TEvent> Events { get; }` | Gets an immutable point-in-time snapshot of all recorded events in arrival order. |
| Property | `TEvent Last { get; }` | Gets the most recently recorded event. |
| Method | `bool TryGetLast(out TEvent value)` | Attempts to retrieve the most recently recorded event without throwing when empty. Returns: `true` when at least one event has been recorded; otherwise `false`. |
| Method | `TEvent Single()` | Returns the sole recorded event, throwing if zero or more than one event was captured. Returns: The single recorded event. |
| Method | `void Clear()` | Clears all recorded events while keeping the underlying subscription active. |
| Method | `void Dispose()` | Unsubscribes from the event source idempotently. Previously recorded events remain readable. |

## `GFramework.Testing.Settings` {#ns-gframework-testing-settings}

### `InMemorySettingsRepository` {#type-gframework-testing-settings-inmemorysettingsrepository}

`public sealed class InMemorySettingsRepository`

Fast, thread-safe in-memory implementation of `ISettingsDataRepository` for settings unit tests.

> Stores typed `IData` instances in memory without serialization overhead or reflection, keeping settings tests deterministic and NativeAOT-compatible. Optional fault-injection hooks allow simulating load, save, or delete failures cleanly.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InMemorySettingsRepository()` | — |
| Property | `bool RequireRegisteredTypesOnLoadAll { get; set; }` | Gets or sets a value indicating whether `InMemorySettingsRepository.LoadAllAsync(CancellationToken)` returns only keys that were registered via `InMemorySettingsRepository.RegisterDataType(IDataLocation, Type)`. Defaults to `false` so standalone tests can save and load entries without extra registration boilerplate. |
| Property | `Func<string, Exception?>? FaultOnDelete { get; set; }` | Gets or sets an optional fault-injection callback evaluated on `InMemorySettingsRepository.DeleteAsync(IDataLocation, CancellationToken)`. |
| Property | `Func<string, Exception?>? FaultOnLoad { get; set; }` | Gets or sets an optional fault-injection callback evaluated on `InMemorySettingsRepository.LoadAsync<T>(IDataLocation, CancellationToken)` and `InMemorySettingsRepository.LoadAllAsync(CancellationToken)` (with an empty key for `InMemorySettingsRepository.LoadAllAsync(CancellationToken)`). |
| Property | `Func<string, Exception?>? FaultOnSave { get; set; }` | Gets or sets an optional fault-injection callback evaluated on `InMemorySettingsRepository.SaveAsync<T>(IDataLocation, TMethod, CancellationToken)` and `InMemorySettingsRepository.SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>>, CancellationToken)`. |
| Property | `int Count { get; }` | Gets the number of stored settings entries. |
| Property | `int DeleteCount { get; }` | Gets the total number of `InMemorySettingsRepository.DeleteAsync(IDataLocation, CancellationToken)` invocations. |
| Property | `int LoadCount { get; }` | Gets the total number of `InMemorySettingsRepository.LoadAsync<T>(IDataLocation, CancellationToken)` and `InMemorySettingsRepository.LoadAllAsync(CancellationToken)` invocations. |
| Property | `int SaveCount { get; }` | Gets the total number of `InMemorySettingsRepository.SaveAsync<T>(IDataLocation, TMethod, CancellationToken)` and `InMemorySettingsRepository.SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>>, CancellationToken)` invocations. |
| Property | `IReadOnlyDictionary<string, Type> RegisteredTypes { get; }` | Gets an immutable snapshot of all key-to-type mappings registered via `InMemorySettingsRepository.RegisterDataType(IDataLocation, Type)`. |
| Method | `bool TryGet<T>(IDataLocation location, out T data)` | Attempts to inspect a stored entry without incrementing `InMemorySettingsRepository.LoadCount` or creating a default instance. Returns: `true` when a matching entry exists; otherwise `false`. |
| Method | `Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>> dataList, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `void Clear()` | Clears all stored settings entries without modifying registered types, counters, or fault hooks. |
| Method | `void RegisterDataType(IDataLocation location, Type type)` | Inherited documentation. |
| Method | `void Reset()` | Clears all stored entries, registered types, counters, and fault hooks. |
| Method | `void Seed(IDataLocation location, IData data)` | Seeds an entry directly into memory without incrementing `InMemorySettingsRepository.SaveCount` or triggering `InMemorySettingsRepository.FaultOnSave`. |

## `GFramework.Testing.Storage` {#ns-gframework-testing-storage}

### `InMemoryStorage` {#type-gframework-testing-storage-inmemorystorage}

`public sealed class InMemoryStorage`

Deterministic, thread-safe in-memory test double implementing `IStorage`, `IStorageBackup`, and `IExclusiveSnapshotStorage` with fault-injection hooks, operation recording, and raw byte seeding for save/load failure tests.

> Storage semantics (key normalization, `user://` scheme preservation, path-traversal rejection, and virtual directories) delegate directly to `InMemoryStorage` so test behavior stays aligned with runtime storage contracts.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InMemoryStorage(ISerializer? serializer)` | Deterministic, thread-safe in-memory test double implementing `IStorage`, `IStorageBackup`, and `IExclusiveSnapshotStorage` with fault-injection hooks, operation recording, and raw byte seeding for save/load failure tests. |
| Property | `Func<StorageFaultContext, Exception?>? FaultInjector { get; set; }` | Gets or sets an optional custom fault-injection callback evaluated before every storage operation. Returning a non-`null` `Exception` aborts the operation by throwing it. |
| Property | `int Count { get; }` | Gets the number of stored entries currently present in memory. |
| Property | `IReadOnlyList<StorageOperationRecord> Operations { get; }` | Gets an immutable point-in-time snapshot of all recorded storage operations. |
| Method | `bool Exists(string key)` | Inherited documentation. |
| Method | `byte[]? TryGetRawBytes(string key)` | Inspects raw stored bytes for `key` without triggering fault injection or recording an operation. Returns: A copy of the stored bytes, or `null` when the key does not exist. |
| Method | `int GetOperationCount(StorageOperation operation)` | Returns the number of recorded invocations of `operation`. Returns: The number of recorded invocations matching `operation`. |
| Method | `string? TryGetText(string key)` | Inspects UTF-8 decoded text for `key` without triggering fault injection or recording an operation. Returns: The decoded text, or `null` when the key does not exist. |
| Method | `T DeserializeSnapshot<T>(StorageSnapshot snapshot)` | Inherited documentation. |
| Method | `T Read<T>(string key)` | Inherited documentation. |
| Method | `T Read<T>(string key, T defaultValue)` | Inherited documentation. |
| Method | `Task CreateDirectoryAsync(string path)` | Inherited documentation. |
| Method | `Task DeleteAsync(string key)` | Inherited documentation. |
| Method | `Task WriteAsync<T>(string key, T value)` | Inherited documentation. |
| Method | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> DirectoryExistsAsync(string path)` | Inherited documentation. |
| Method | `Task<bool> ExistsAsync(string key)` | Inherited documentation. |
| Method | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path)` | Inherited documentation. |
| Method | `Task<IReadOnlyList<string>> ListFilesAsync(string path)` | Inherited documentation. |
| Method | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<T> ReadAsync<T>(string key)` | Inherited documentation. |
| Method | `void Clear()` | Clears all stored entries and virtual directories while preserving fault rules and operation logs. |
| Method | `void ClearFaults()` | Removes all queued fault rules and clears `InMemoryStorage.FaultInjector`. |
| Method | `void ClearOperations()` | Clears the recorded operation log without modifying stored data or active fault rules. |
| Method | `void Delete(string key)` | Inherited documentation. |
| Method | `void FailAll(StorageOperation operation, Exception exception, string? keyFilter)` | Schedules a persistent fault rule that throws `exception` on every matching operation until `InMemoryStorage.ClearFaults()` or `InMemoryStorage.Reset()` is called. |
| Method | `void FailAll(StorageOperation operation, Func<StorageFaultContext, Exception> exceptionFactory, string? keyFilter)` | Schedules a persistent fault rule that invokes `exceptionFactory` on every matching operation until `InMemoryStorage.ClearFaults()` or `InMemoryStorage.Reset()` is called. |
| Method | `void FailNext(StorageOperation operation, Exception exception, string? keyFilter)` | Schedules a one-shot fault that throws `exception` on the next matching operation. |
| Method | `void Reset()` | Clears all stored entries, virtual directories, recorded operations, and fault rules. |
| Method | `void SeedRawBytes(string key, byte[] bytes)` | Seeds raw bytes directly into memory without triggering fault injection or recording an operation. |
| Method | `void SeedText(string key, string text)` | Seeds UTF-8 text directly into memory without triggering fault injection or recording an operation. |
| Method | `void Write<T>(string key, T value)` | Inherited documentation. |

### `StorageFaultContext` {#type-gframework-testing-storage-storagefaultcontext}

`public readonly struct StorageFaultContext`

Describes a pending operation on `InMemoryStorage` passed to fault-injection hooks.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StorageFaultContext(StorageOperation Operation, string Key, bool IsAsync)` | Describes a pending operation on `InMemoryStorage` passed to fault-injection hooks. |
| Property | `bool IsAsync { get; init; }` | `true` for asynchronous API calls; `false` for synchronous API calls. |
| Property | `StorageOperation Operation { get; init; }` | The storage operation being invoked. |
| Property | `string Key { get; init; }` | The storage key or directory path associated with the operation, or an empty string when not applicable. |

### `StorageOperation` {#type-gframework-testing-storage-storageoperation}

`public enum StorageOperation`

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

`public readonly struct StorageOperationRecord`

Records one observed operation on `InMemoryStorage`.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StorageOperationRecord(StorageOperation Operation, string Key, bool IsAsync, bool Faulted)` | Records one observed operation on `InMemoryStorage`. |
| Property | `bool Faulted { get; init; }` | `true` if an injected fault aborted the operation; otherwise `false`. |
| Property | `bool IsAsync { get; init; }` | `true` for asynchronous API calls; `false` for synchronous API calls. |
| Property | `StorageOperation Operation { get; init; }` | The storage operation that was invoked. |
| Property | `string Key { get; init; }` | The storage key or directory path associated with the operation, or an empty string when not applicable. |

## `GFramework.Testing.Time` {#ns-gframework-testing-time}

### `ManualTimeSource` {#type-gframework-testing-time-manualtimesource}

`public sealed class ManualTimeSource`

Deterministic, manually controlled clock that acts simultaneously as a BCL `TimeProvider`, a coroutine `ITimeSource`, and a framework `ITimeProvider`.

> Time never advances on its own unless `ManualTimeSource.AutoStepDelta` is configured and `ManualTimeSource.Update()` is called. Timers created through `ManualTimeSource.CreateTimer(TimerCallback, object, TimeSpan, TimeSpan)` (including `Task.Delay(TimeSpan, TimeProvider)`) fire deterministically in chronological order when `ManualTimeSource.Advance(double)`, `ManualTimeSource.Advance(TimeSpan)`, or `ManualTimeSource.StepFrames(int, double)` moves the clock past their due time.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ManualTimeSource(DateTimeOffset? startUtc, TimeZoneInfo? localTimeZone, double? autoStepDelta)` | Initializes a deterministic manual time source. |
| Property | `DateTime UtcNow { get; }` | Inherited documentation. |
| Property | `double CurrentTime { get; }` | Inherited documentation. |
| Property | `double DeltaTime { get; }` | Inherited documentation. |
| Property | `double? AutoStepDelta { get; set; }` | Gets or sets an optional fixed delta in seconds applied when `ManualTimeSource.Update()` is invoked. |
| Property | `int FrameCount { get; }` | Gets the total number of manual steps applied since construction or the last `ManualTimeSource.Reset(DateTimeOffset?)`. |
| Property | `long TimestampFrequency { get; }` | Inherited documentation. |
| Property | `TimeZoneInfo LocalTimeZone { get; }` | Inherited documentation. |
| Method | `DateTimeOffset GetUtcNow()` | Inherited documentation. |
| Method | `ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)` | Inherited documentation. |
| Method | `long GetTimestamp()` | Inherited documentation. |
| Method | `void Advance(double seconds)` | Advances the clock by `seconds`, updating `ManualTimeSource.DeltaTime`, `ManualTimeSource.CurrentTime`, `ManualTimeSource.FrameCount`, and firing any due timers. |
| Method | `void Advance(TimeSpan duration)` | Advances the clock by `duration`, updating `ManualTimeSource.DeltaTime`, `ManualTimeSource.CurrentTime`, `ManualTimeSource.FrameCount`, and firing any due timers. |
| Method | `void Reset(DateTimeOffset? startUtc)` | Resets elapsed time, frame count, and active timers back to zero, disposing all previously created timer handles. |
| Method | `void StepFrames(int count, double dt)` | Advances the clock by `count` consecutive frames of duration `dt` seconds. |
| Method | `void StepFrames(int count, double dt, Action<int> onFrame)` | Advances the clock by `count` frames of duration `dt` seconds, invoking `onFrame` after each frame advance with the zero-based frame index. |
| Method | `void Update()` | Inherited documentation. |
| Field | `static readonly DateTimeOffset DefaultStartUtc` | Default deterministic UTC starting timestamp (`2026-01-01T00:00:00Z`). |
