---
title: "GFramework.Testing API 参考"
description: "GeWuYou.GFramework.Testing 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Testing"
doc_type: "reference"
generated: true
---

# GFramework.Testing API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Testing` |
| 程序集 | `GFramework.Testing` |
| 目标框架 | `net8.0;net9.0;net10.0` |
| 命名空间数 | 5 |
| 已记录类型数 | 8 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-testing)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Testing.Architectures`](#ns-gframework-testing-architectures) | 1 |
| [`GFramework.Testing.Events`](#ns-gframework-testing-events) | 1 |
| [`GFramework.Testing.Settings`](#ns-gframework-testing-settings) | 1 |
| [`GFramework.Testing.Storage`](#ns-gframework-testing-storage) | 4 |
| [`GFramework.Testing.Time`](#ns-gframework-testing-time) | 1 |

## `GFramework.Testing.Architectures` {#ns-gframework-testing-architectures}

### `TestArchitectureHarness` {#type-gframework-testing-architectures-testarchitectureharness}

`public sealed class TestArchitectureHarness`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TestArchitectureHarness(Action<IServiceCollection>? configureServices, IArchitectureConfiguration? configuration)` | — |
| 构造函数 | `TestArchitectureHarness(IArchitecture architecture)` | — |
| 属性 | `bool IsDisposed { get; }` | — |
| 属性 | `bool IsInitialized { get; }` | — |
| 属性 | `IArchitecture Architecture { get; }` | — |
| 属性 | `IEventBus EventBus { get; }` | — |
| 属性 | `IServiceProvider Services { get; }` | — |
| 方法 | `EventRecorder<TEvent> RecordEvents<TEvent>(int priority)` | — |
| 方法 | `IReadOnlyList<TService> GetServices<TService>()` | — |
| 方法 | `Task InitializeAsync(CancellationToken cancellationToken)` | — |
| 方法 | `Task<TestArchitectureHarness> CreateStartedAsync(Action<IServiceCollection>? configureServices, IArchitectureConfiguration? configuration, CancellationToken cancellationToken)` | — |
| 方法 | `TestArchitectureHarness AddComponent<TComponent>(int order)` | — |
| 方法 | `TestArchitectureHarness AddComponent<TService, TImplementation>(int order)` | — |
| 方法 | `TestArchitectureHarness AddComponent<TService>(TService instance, int order)` | — |
| 方法 | `TestArchitectureHarness AddModule(IArchitectureModule module)` | — |
| 方法 | `TestArchitectureHarness AddSingleton<TService, TImplementation>()` | — |
| 方法 | `TestArchitectureHarness AddSingleton<TService>(TService instance)` | — |
| 方法 | `TestArchitectureHarness ConfigureServices(Action<IServiceCollection> configure)` | — |
| 方法 | `TestArchitectureHarness CreateStarted(Action<IServiceCollection>? configureServices, IArchitectureConfiguration? configuration)` | — |
| 方法 | `TService GetRequiredService<TService>()` | — |
| 方法 | `TService? GetService<TService>()` | — |
| 方法 | `ValueTask DestroyAsync()` | — |
| 方法 | `ValueTask DisposeAsync()` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | — |
| 方法 | `void Initialize()` | — |

## `GFramework.Testing.Events` {#ns-gframework-testing-events}

### `EventRecorder<TEvent>` {#type-gframework-testing-events-eventrecorder-1}

`public sealed class EventRecorder<TEvent>`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `EventRecorder(Event<TEvent> source)` | — |
| 构造函数 | `EventRecorder(FilterableEvent<TEvent> source)` | — |
| 构造函数 | `EventRecorder(Func<Action<TEvent>, IDisposable> subscribe)` | — |
| 构造函数 | `EventRecorder(IEventBus eventBus, int priority)` | — |
| 构造函数 | `EventRecorder(PriorityEvent<TEvent> source, int priority)` | — |
| 属性 | `bool HasEvents { get; }` | — |
| 属性 | `bool IsDisposed { get; }` | — |
| 属性 | `int Count { get; }` | — |
| 属性 | `IReadOnlyList<TEvent> Events { get; }` | — |
| 属性 | `TEvent Last { get; }` | — |
| 方法 | `bool TryGetLast(out TEvent value)` | — |
| 方法 | `TEvent Single()` | — |
| 方法 | `void Clear()` | — |
| 方法 | `void Dispose()` | — |

## `GFramework.Testing.Settings` {#ns-gframework-testing-settings}

### `InMemorySettingsRepository` {#type-gframework-testing-settings-inmemorysettingsrepository}

`public sealed class InMemorySettingsRepository`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InMemorySettingsRepository()` | — |
| 属性 | `bool RequireRegisteredTypesOnLoadAll { get; set; }` | — |
| 属性 | `Func<string, Exception?>? FaultOnDelete { get; set; }` | — |
| 属性 | `Func<string, Exception?>? FaultOnLoad { get; set; }` | — |
| 属性 | `Func<string, Exception?>? FaultOnSave { get; set; }` | — |
| 属性 | `int Count { get; }` | — |
| 属性 | `int DeleteCount { get; }` | — |
| 属性 | `int LoadCount { get; }` | — |
| 属性 | `int SaveCount { get; }` | — |
| 属性 | `IReadOnlyDictionary<string, Type> RegisteredTypes { get; }` | — |
| 方法 | `bool TryGet<T>(IDataLocation location, out T data)` | — |
| 方法 | `Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>> dataList, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `void Clear()` | — |
| 方法 | `void RegisterDataType(IDataLocation location, Type type)` | 继承自基类或接口文档。 |
| 方法 | `void Reset()` | — |
| 方法 | `void Seed(IDataLocation location, IData data)` | — |

## `GFramework.Testing.Storage` {#ns-gframework-testing-storage}

### `InMemoryStorage` {#type-gframework-testing-storage-inmemorystorage}

`public sealed class InMemoryStorage`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InMemoryStorage(ISerializer? serializer)` | — |
| 属性 | `Func<StorageFaultContext, Exception?>? FaultInjector { get; set; }` | — |
| 属性 | `int Count { get; }` | — |
| 属性 | `IReadOnlyList<StorageOperationRecord> Operations { get; }` | — |
| 方法 | `bool Exists(string key)` | 继承自基类或接口文档。 |
| 方法 | `byte[]? TryGetRawBytes(string key)` | — |
| 方法 | `int GetOperationCount(StorageOperation operation)` | — |
| 方法 | `string? TryGetText(string key)` | — |
| 方法 | `T DeserializeSnapshot<T>(StorageSnapshot snapshot)` | 继承自基类或接口文档。 |
| 方法 | `T Read<T>(string key)` | 继承自基类或接口文档。 |
| 方法 | `T Read<T>(string key, T defaultValue)` | 继承自基类或接口文档。 |
| 方法 | `Task CreateDirectoryAsync(string path)` | 继承自基类或接口文档。 |
| 方法 | `Task DeleteAsync(string key)` | 继承自基类或接口文档。 |
| 方法 | `Task WriteAsync<T>(string key, T value)` | 继承自基类或接口文档。 |
| 方法 | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> DirectoryExistsAsync(string path)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> ExistsAsync(string key)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path)` | 继承自基类或接口文档。 |
| 方法 | `Task<IReadOnlyList<string>> ListFilesAsync(string path)` | 继承自基类或接口文档。 |
| 方法 | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<T> ReadAsync<T>(string key)` | 继承自基类或接口文档。 |
| 方法 | `void Clear()` | — |
| 方法 | `void ClearFaults()` | — |
| 方法 | `void ClearOperations()` | — |
| 方法 | `void Delete(string key)` | 继承自基类或接口文档。 |
| 方法 | `void FailAll(StorageOperation operation, Exception exception, string? keyFilter)` | — |
| 方法 | `void FailAll(StorageOperation operation, Func<StorageFaultContext, Exception> exceptionFactory, string? keyFilter)` | — |
| 方法 | `void FailNext(StorageOperation operation, Exception exception, string? keyFilter)` | — |
| 方法 | `void Reset()` | — |
| 方法 | `void SeedRawBytes(string key, byte[] bytes)` | — |
| 方法 | `void SeedText(string key, string text)` | — |
| 方法 | `void Write<T>(string key, T value)` | 继承自基类或接口文档。 |

### `StorageFaultContext` {#type-gframework-testing-storage-storagefaultcontext}

`public readonly struct StorageFaultContext`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StorageFaultContext(StorageOperation Operation, string Key, bool IsAsync)` | — |
| 属性 | `bool IsAsync { get; init; }` | — |
| 属性 | `StorageOperation Operation { get; init; }` | — |
| 属性 | `string Key { get; init; }` | — |

### `StorageOperation` {#type-gframework-testing-storage-storageoperation}

`public enum StorageOperation`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `CreateDirectory` | — |
| 字段 | `Delete` | — |
| 字段 | `DeserializeSnapshot` | — |
| 字段 | `DirectoryExists` | — |
| 字段 | `Exists` | — |
| 字段 | `ListDirectories` | — |
| 字段 | `ListFiles` | — |
| 字段 | `Read` | — |
| 字段 | `ReadSnapshot` | — |
| 字段 | `TryCreateSnapshot` | — |
| 字段 | `Write` | — |
| 字段 | `WriteSnapshot` | — |

### `StorageOperationRecord` {#type-gframework-testing-storage-storageoperationrecord}

`public readonly struct StorageOperationRecord`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StorageOperationRecord(StorageOperation Operation, string Key, bool IsAsync, bool Faulted)` | — |
| 属性 | `bool Faulted { get; init; }` | — |
| 属性 | `bool IsAsync { get; init; }` | — |
| 属性 | `StorageOperation Operation { get; init; }` | — |
| 属性 | `string Key { get; init; }` | — |

## `GFramework.Testing.Time` {#ns-gframework-testing-time}

### `ManualTimeSource` {#type-gframework-testing-time-manualtimesource}

`public sealed class ManualTimeSource`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ManualTimeSource(DateTimeOffset? startUtc, TimeZoneInfo? localTimeZone, double? autoStepDelta)` | — |
| 属性 | `DateTime UtcNow { get; }` | 继承自基类或接口文档。 |
| 属性 | `double CurrentTime { get; }` | 继承自基类或接口文档。 |
| 属性 | `double DeltaTime { get; }` | 继承自基类或接口文档。 |
| 属性 | `double? AutoStepDelta { get; set; }` | — |
| 属性 | `int FrameCount { get; }` | — |
| 属性 | `long TimestampFrequency { get; }` | 继承自基类或接口文档。 |
| 属性 | `TimeZoneInfo LocalTimeZone { get; }` | 继承自基类或接口文档。 |
| 方法 | `DateTimeOffset GetUtcNow()` | 继承自基类或接口文档。 |
| 方法 | `ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)` | 继承自基类或接口文档。 |
| 方法 | `long GetTimestamp()` | 继承自基类或接口文档。 |
| 方法 | `void Advance(double seconds)` | — |
| 方法 | `void Advance(TimeSpan duration)` | — |
| 方法 | `void Reset(DateTimeOffset? startUtc)` | — |
| 方法 | `void StepFrames(int count, double dt)` | — |
| 方法 | `void StepFrames(int count, double dt, Action<int> onFrame)` | — |
| 方法 | `void Update()` | 继承自基类或接口文档。 |
| 字段 | `static readonly DateTimeOffset DefaultStartUtc` | — |
