---
title: "GFramework.Game API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Game."
packages:
  - "GeWuYou.GFramework.Game"
doc_type: "reference"
generated: true
---

# GFramework.Game {#overview}

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Game` |
| Assembly | `GFramework.Game` |
| Target Frameworks | `net10.0` |
| Namespaces | 13 |
| Documented Types | 107 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-game) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Game.Config`](#ns-gframework-game-config) | 2 |
| [`GFramework.Game.Content`](#ns-gframework-game-content) | 11 |
| [`GFramework.Game.Data`](#ns-gframework-game-data) | 38 |
| [`GFramework.Game.Extensions`](#ns-gframework-game-extensions) | 1 |
| [`GFramework.Game.Input`](#ns-gframework-game-input) | 7 |
| [`GFramework.Game.Runtime`](#ns-gframework-game-runtime) | 4 |
| [`GFramework.Game.Scene`](#ns-gframework-game-scene) | 4 |
| [`GFramework.Game.Scene.Handler`](#ns-gframework-game-scene-handler) | 2 |
| [`GFramework.Game.Serializer`](#ns-gframework-game-serializer) | 1 |
| [`GFramework.Game.Setting`](#ns-gframework-game-setting) | 9 |
| [`GFramework.Game.Setting.Events`](#ns-gframework-game-setting-events) | 7 |
| [`GFramework.Game.Storage`](#ns-gframework-game-storage) | 3 |
| [`GFramework.Game.UI`](#ns-gframework-game-ui) | 18 |

## `GFramework.Game.Config` {#ns-gframework-game-config}

### `ConfigRegistry` {#type-gframework-game-config-configregistry}

`public sealed class ConfigRegistry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ConfigRegistry()` | — |
| Property | `int Count { get; }` | — |
| Method | `bool HasTable(string name)` | — |
| Method | `bool RemoveTable(string name)` | — |
| Method | `bool TryGetTable(string name, out IConfigTable? table)` | — |
| Method | `bool TryGetTable<TKey, TValue>(string name, out IConfigTable<TKey, TValue>? table)` | — |
| Method | `IConfigTable<TKey, TValue> GetTable<TKey, TValue>(string name)` | — |
| Method | `IReadOnlyCollection<string> GetTableNames()` | — |
| Method | `void Clear()` | — |
| Method | `void RegisterTable<TKey, TValue>(string name, IConfigTable<TKey, TValue> table)` | — |

### `InMemoryConfigTable<TKey, TValue>` {#type-gframework-game-config-inmemoryconfigtable-2}

`public sealed class InMemoryConfigTable<TKey, TValue>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InMemoryConfigTable(IEnumerable<TValue> values, Func<TValue, TKey> keySelector, IEqualityComparer<TKey>? comparer)` | — |
| Property | `int Count { get; }` | — |
| Property | `Type KeyType { get; }` | — |
| Property | `Type ValueType { get; }` | — |
| Method | `bool ContainsKey(TKey key)` | — |
| Method | `bool TryGet(TKey key, out TValue? value)` | — |
| Method | `IReadOnlyCollection<TValue> All()` | — |
| Method | `TValue Get(TKey key)` | — |

## `GFramework.Game.Content` {#ns-gframework-game-content}

### `ContentCatalog` {#type-gframework-game-content-contentcatalog}

`public sealed class ContentCatalog`

A fully validated, structurally immutable session catalog. Create another session after restart to change content. DTOs are game-owned and must be treated as read-only by consumers.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ContentSnapshot Snapshot { get; }` | Gets the exact content set and effective load sequence. |
| Property | `IReadOnlyCollection<string> TableNames { get; }` | Gets registered table names in stable order. |
| Property | `IReadOnlyList<ContentPack> Packages { get; }` | Gets package declarations for diagnostics and explicit save compatibility decisions. |
| Method | `bool Contains(ContentReference reference)` | Checks whether a game or save reference resolves in this session. Returns: Whether the referenced row exists. |
| Method | `ContentSource? GetFieldSource(ContentReference reference, string fieldPath)` | Finds the last operation supplying a field; array elements inherit the array's source. Returns: The effective source, or null if no field is known. |
| Method | `IConfigTable<ContentId, T> GetTable<T>(string tableName)` | Gets a typed read-only table; content does not select CLR types. Returns: The complete table for this session. |
| Method | `IReadOnlyList<ContentSource> GetSources(ContentReference reference)` | Gets every add, replacement, patch or removal contribution to a record. Returns: Contributions in effective application order. |

### `ContentLoadPlan` {#type-gframework-game-content-contentloadplan}

`public sealed class ContentLoadPlan`

A complete dependency-resolved session plan; native mounting remains the host's responsibility.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ContentSnapshot Snapshot { get; }` | Gets the exact set and order for save compatibility checks. |
| Property | `IReadOnlyList<ContentPack> Packages { get; }` | Gets the actual immutable package sequence. |

### `ContentPack` {#type-gframework-game-content-contentpack}

`public sealed class ContentPack`

A discovered package with scoped file access; paths never grant script execution or host trust.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentPack(string rootPath, ContentPackManifest manifest, string fingerprint)` | Creates a package descriptor, normally through discovery. |
| Property | `bool IsFingerprintComputed { get; }` | Gets whether a file fingerprint was computed during discovery (always `false` for skipped disabled packs). |
| Property | `ContentPackManifest Manifest { get; }` | Gets package declarations; these are data, not a trust decision. |
| Property | `string Fingerprint { get; }` | Gets the exact discovered file fingerprint, or `ContentPack.DeferredFingerprint` when hashing was skipped. |
| Property | `string RootPath { get; }` | Gets the physical package root, for host-specific loading only. |
| Method | `string GetFilePath(string relativePath)` | Resolves a package-relative file after rejecting rooted paths, traversal and symbolic links. Returns: Validated physical file path. |
| Method | `Task<string> ReadTextAsync(string relativePath, CancellationToken cancellationToken)` | Reads a bounded data document from this package without interpreting runtime types. Returns: Document text. |
| Method | `void ValidateRelativePath(string relativePath)` | Checks a path's portable syntax before any filesystem access. |
| Field | `const string DeferredFingerprint` | — |

### `ContentPackDiscovery` {#type-gframework-game-content-contentpackdiscovery}

`public sealed class ContentPackDiscovery`

Discovers local directory packages and fingerprints enabled packages before resolution.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentPackDiscovery()` | — |
| Constructor | `ContentPackDiscovery(ContentPackDiscoveryOptions? options)` | — |
| Method | `ContentPackDiscovery WithEntitlementFilter(Func<string, bool>? entitlementPredicate)` | — |
| Method | `Task<IReadOnlyList<ContentPack>> DiscoverAsync(IEnumerable<string> roots, CancellationToken cancellationToken)` | Inherited documentation. |

### `ContentPackDiscoveryOptions` {#type-gframework-game-content-contentpackdiscoveryoptions}

`public sealed class ContentPackDiscoveryOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentPackDiscoveryOptions()` | — |
| Property | `Func<string, bool>? EntitlementPredicate { get; init; }` | — |
| Property | `IReadOnlyCollection<string>? EnabledPackIds { get; init; }` | — |
| Property | `long MaxFullHashResourcePackBytes { get; init; }` | — |
| Field | `const long DefaultMaxFullHashResourcePackBytes` | — |

### `ContentPackResolver` {#type-gframework-game-content-contentpackresolver}

`public static class ContentPackResolver`

Resolves one deterministic startup content set. Dependencies always precede their users; player preferences determine the remaining order, and discovery never enables optional content.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ContentLoadPlan Resolve(IEnumerable<ContentPack> packages, ContentPackProfile profile, ContentHostCompatibility host)` | Validates activation and compatibility before constructing an effective load plan. Returns: A complete ordered plan; no package is silently omitted to make it succeed. |
| Method | `ContentLoadPlan Resolve(IEnumerable<ContentPack> packages, ContentPackProfile profile, ContentHostCompatibility host, Func<string, bool>? entitlementPredicate)` | Validates activation, optional entitlement grants, and compatibility before constructing an effective load plan. Returns: A complete ordered plan; no package is silently omitted to make it succeed. |

### `ContentVersionRules` {#type-gframework-game-content-contentversionrules}

`public static class ContentVersionRules`

Validates the deliberately small three-component content version contract.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool Contains(string version, ContentVersionRange range)` | Tests a version against inclusive minimum and exclusive maximum bounds. Returns: Whether the version falls within the range. |
| Method | `Version Parse(string value)` | Parses a canonical release version; prerelease and abbreviated versions are not accepted. Returns: Comparable release version. |
| Method | `void Validate(ContentVersionRange range)` | Rejects malformed or empty compatibility ranges before loading any package content. |

### `IContentPackSource` {#type-gframework-game-content-icontentpacksource}

`public interface IContentPackSource`

Discovers package descriptors without enabling them or loading native resources.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task<IReadOnlyList<ContentPack>> DiscoverAsync(IEnumerable<string> roots, CancellationToken cancellationToken)` | Discovers packages from configured roots; malformed packages remain explicit failures. Returns: Discovered packages; newly discovered optional packages are not implicitly enabled. |

### `PeerContentCompatibilityReport` {#type-gframework-game-content-peercontentcompatibilityreport}

`public sealed class PeerContentCompatibilityReport`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerContentCompatibilityReport(string PeerId, bool IsCompatible, IReadOnlyList<string> MissingPackIds, IReadOnlyList<string> UnexpectedPackIds, IReadOnlyList<string> VersionMismatches, IReadOnlyList<string> FingerprintMismatches, IReadOnlyList<string> OrderMismatches)` | — |
| Property | `bool IsCompatible { get; init; }` | — |
| Property | `IReadOnlyList<string> FingerprintMismatches { get; init; }` | — |
| Property | `IReadOnlyList<string> MissingPackIds { get; init; }` | — |
| Property | `IReadOnlyList<string> OrderMismatches { get; init; }` | — |
| Property | `IReadOnlyList<string> UnexpectedPackIds { get; init; }` | — |
| Property | `IReadOnlyList<string> VersionMismatches { get; init; }` | — |
| Property | `string PeerId { get; init; }` | — |

### `PeerContentPackEntry` {#type-gframework-game-content-peercontentpackentry}

`public sealed class PeerContentPackEntry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerContentPackEntry(string PackId, string Version, string Fingerprint)` | — |
| Property | `string Fingerprint { get; init; }` | — |
| Property | `string PackId { get; init; }` | — |
| Property | `string Version { get; init; }` | — |

### `PeerContentPackLedger` {#type-gframework-game-content-peercontentpackledger}

`public sealed class PeerContentPackLedger`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerContentPackLedger()` | — |
| Property | `int PeerCount { get; }` | — |
| Method | `bool RemovePeer(string peerId)` | — |
| Method | `bool TryGetPeerPacks(string peerId, out IReadOnlyList<PeerContentPackEntry> entries)` | — |
| Method | `IReadOnlyList<PeerContentCompatibilityReport> EvaluateAllPeers(ContentLoadPlan hostPlan, bool requireExactFingerprint)` | — |
| Method | `IReadOnlyList<PeerContentPackEntry> FromLoadPlan(ContentLoadPlan plan)` | — |
| Method | `IReadOnlyList<string> ComputeSharedPackIds()` | — |
| Method | `PeerContentCompatibilityReport EvaluatePeerCompatibility(string peerId, ContentLoadPlan hostPlan, bool requireExactFingerprint)` | — |
| Method | `void Clear()` | — |
| Method | `void RecordPeer(string peerId, IEnumerable<PeerContentPackEntry> entries)` | — |

## `GFramework.Game.Data` {#ns-gframework-game-data}

### `AotJsonDocumentCodec` {#type-gframework-game-data-aotjsondocumentcodec}

`public static class AotJsonDocumentCodec`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `JsonSerializerOptions WithRelaxedUtf8Escaping(JsonSerializerOptions source)` | — |
| Method | `ValueTuple<Func<T, ReadOnlyMemory<byte>>, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>>> CreateVersionedUtf8<T>(JsonTypeInfo<T> typeInfo, Func<T, int> getVersion, int currentVersion, Func<int, bool>? isCompatibleVersion, Action<T>? validate, string versionProperty)` | — |

### `AutoSaveDebounceOptions` {#type-gframework-game-data-autosavedebounceoptions}

`public sealed class AutoSaveDebounceOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AutoSaveDebounceOptions(double IdleSeconds, double MinIntervalSeconds, double MaxDirtyAgeSeconds)` | — |
| Property | `double IdleSeconds { get; init; }` | — |
| Property | `double MaxDirtyAgeSeconds { get; init; }` | — |
| Property | `double MinIntervalSeconds { get; init; }` | — |
| Method | `void Validate(string paramName)` | — |

### `CoalescedCheckpointSlot<T>` {#type-gframework-game-data-coalescedcheckpointslot-1}

`public sealed class CoalescedCheckpointSlot<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoalescedCheckpointSlot(GuardedDocumentSlot<T> slot, bool ownsSlot, CoalescedCheckpointSlotOptions<T>? options)` | — |
| Constructor | `CoalescedCheckpointSlot(IStorage storage, string key, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, CoalescedCheckpointSlotOptions<T>? options)` | — |
| Constructor | `CoalescedCheckpointSlot(IStorage storage, string key, Func<T, string> serialize, Func<string, DocumentParseResult<T>> parse, CoalescedCheckpointSlotOptions<T>? options)` | — |
| Constructor | `CoalescedCheckpointSlot(IStorage storage, string key, ValueTuple<Func<T, ReadOnlyMemory<byte>>, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>>> codec, CoalescedCheckpointSlotOptions<T>? options)` | — |
| Property | `bool HasPendingWrites { get; }` | — |
| Property | `bool IsDirty { get; }` | — |
| Property | `DocumentLoadResult<T>? Observed { get; }` | — |
| Property | `DocumentLoadStatus Status { get; }` | — |
| Property | `GuardedDocumentSlot<T> Slot { get; }` | — |
| Property | `long LastFlushedRevision { get; }` | — |
| Property | `string BackupSidecarKey { get; }` | — |
| Property | `string CorruptSidecarKey { get; }` | — |
| Property | `T? Value { get; }` | — |
| Method | `bool TryEnqueueSave(T snapshot, bool confirmRecovery)` | — |
| Method | `bool TryStepAutosave(double deltaSeconds, Func<T> snapshotFactory, bool confirmRecovery)` | — |
| Method | `long MarkDirty(bool highPriority)` | — |
| Method | `Task FlushAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<bool> FlushAsync(Func<T> snapshotFactory, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<bool> StepAutosaveAsync(double deltaSeconds, Func<T> snapshotFactory, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentDeleteResult> ClearAsync(bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentLoadResult<T>> LoadBackupAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentLoadResult<T>> LoadWithRecoveryAsync(Func<DocumentLoadResult<T>, CancellationToken, Task<GuardedDocumentRecoveryDecision<T>>>? recoveryResolver, int maxRecoveryAttempts, CancellationToken cancellationToken)` | — |
| Method | `ValueTask DisposeAsync()` | Inherited documentation. |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void MarkDirty(long revision, bool highPriority)` | — |

### `CoalescedCheckpointSlotOptions<T>` {#type-gframework-game-data-coalescedcheckpointslotoptions-1}

`public sealed class CoalescedCheckpointSlotOptions<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoalescedCheckpointSlotOptions()` | — |
| Property | `Action<DocumentSaveResult>? OnSaveCompleted { get; set; }` | — |
| Property | `Action<Exception>? OnSaveError { get; set; }` | — |
| Property | `AutoSaveDebounceOptions? DebounceOptions { get; set; }` | — |
| Property | `bool ConfirmRecoveryOnWrite { get; set; }` | — |
| Property | `bool PreserveBackupSnapshot { get; set; }` | — |
| Property | `bool PreserveCorruptSnapshot { get; set; }` | — |
| Property | `Func<DocumentLoadResult<T>, CancellationToken, Task<GuardedDocumentRecoveryDecision<T>>>? RecoveryResolver { get; set; }` | — |
| Property | `Func<string, CancellationToken, Task>? DeleteOverride { get; set; }` | — |
| Property | `Func<T, bool>? CanWritePredicate { get; set; }` | — |
| Property | `ILogger? Logger { get; set; }` | — |
| Property | `VersionedDocumentStoreOptions<T>? StoreOptions { get; set; }` | — |

### `CoalescingDocumentWriter` {#type-gframework-game-data-coalescingdocumentwriter}

`public static class CoalescingDocumentWriter`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CoalescingDocumentWriter<T> ForSlot<T>(IGuardedDocumentSlot<T> slot, bool confirmRecovery, Action<DocumentSaveResult>? onSaved, Action<Exception>? onWriteError, ILogger? logger)` | — |
| Method | `CoalescingDocumentWriter<T> ForStore<T>(VersionedDocumentStore<T> store, Action<DocumentSaveResult>? onSaved, Action<Exception>? onWriteError, ILogger? logger)` | — |

### `CoalescingDocumentWriter<T>` {#type-gframework-game-data-coalescingdocumentwriter-1}

`public sealed class CoalescingDocumentWriter<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoalescingDocumentWriter(Func<T, CancellationToken, Task> writeAsync, Action<Exception>? onWriteError, ILogger? logger)` | — |
| Property | `bool HasPendingWrites { get; }` | — |
| Property | `Exception? LastError { get; }` | — |
| Property | `long CompletedCount { get; }` | — |
| Property | `long EnqueuedCount { get; }` | — |
| Method | `Task FlushPendingWritesAsync(CancellationToken cancellationToken)` | — |
| Method | `ValueTask DisposeAsync()` | — |
| Method | `void Dispose()` | — |
| Method | `void Enqueue(T document)` | — |
| Method | `void EnqueueWrite(T document)` | — |

### `DataLocation` {#type-gframework-game-data-datalocation}

`public sealed class DataLocation`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DataLocation(string key, StorageKinds kinds, string? namespace, IReadOnlyDictionary<string, string>? metadata)` | — |
| Property | `IReadOnlyDictionary<string, string>? Metadata { get; }` | Inherited documentation. |
| Property | `StorageKinds Kinds { get; }` | Inherited documentation. |
| Property | `string Key { get; }` | Inherited documentation. |
| Property | `string? Namespace { get; }` | Inherited documentation. |

### `DefaultSettingsLocationProvider` {#type-gframework-game-data-defaultsettingslocationprovider}

`public sealed class DefaultSettingsLocationProvider`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DefaultSettingsLocationProvider(IReadOnlyDictionary<Type, string>? overrides, StorageKinds kinds, string? namespaceName)` | — |
| Method | `DefaultSettingsLocationProvider Register(Type type, string key)` | — |
| Method | `DefaultSettingsLocationProvider Register<T>(string key)` | — |
| Method | `IDataLocation GetLocation(Type type)` | Inherited documentation. |

### `DocumentStorageExtensions` {#type-gframework-game-data-documentstorageextensions}

`public static class DocumentStorageExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IServiceCollection AddDocumentStorage(IServiceCollection services, IStorage storage)` | — |

### `GuardedDocumentRecoveryAction` {#type-gframework-game-data-guardeddocumentrecoveryaction}

`public enum GuardedDocumentRecoveryAction`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `DeleteCorrupt` | — |
| Field | `OverwriteWithReplacement` | — |
| Field | `Preserve` | — |
| Field | `Retry` | — |

### `GuardedDocumentRecoveryDecision` {#type-gframework-game-data-guardeddocumentrecoverydecision}

`public static class GuardedDocumentRecoveryDecision`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GuardedDocumentRecoveryDecision<T> DeleteCorrupt<T>()` | — |
| Method | `GuardedDocumentRecoveryDecision<T> Overwrite<T>(T replacement)` | — |
| Method | `GuardedDocumentRecoveryDecision<T> Preserve<T>()` | — |
| Method | `GuardedDocumentRecoveryDecision<T> Retry<T>()` | — |

### `GuardedDocumentRecoveryDecision<T>` {#type-gframework-game-data-guardeddocumentrecoverydecision-1}

`public readonly struct GuardedDocumentRecoveryDecision<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GuardedDocumentRecoveryDecision(GuardedDocumentRecoveryAction Action, T? Replacement)` | — |
| Property | `GuardedDocumentRecoveryAction Action { get; init; }` | — |
| Property | `T? Replacement { get; init; }` | — |

### `GuardedDocumentSlot<T>` {#type-gframework-game-data-guardeddocumentslot-1}

`public sealed class GuardedDocumentSlot<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GuardedDocumentSlot(IStorage storage, string key, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride, SaveMigrationGraph? migrationGraph)` | — |
| Constructor | `GuardedDocumentSlot(IStorage storage, string key, Func<T, string> serialize, Func<string, DocumentParseResult<T>> parse, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride)` | — |
| Constructor | `GuardedDocumentSlot(VersionedDocumentStore<T> store)` | — |
| Property | `AutoSaveDebounceOptions? CoalesceDebounceOptions { get; set; }` | — |
| Property | `bool AllowLossyAutoMigration { get; set; }` | — |
| Property | `bool HasPendingCoalescedWrites { get; }` | — |
| Property | `bool IsCoalescedDirty { get; }` | — |
| Property | `bool OffloadSerialization { get; set; }` | — |
| Property | `bool PreserveBackupSnapshot { get; set; }` | — |
| Property | `bool PreserveCorruptSnapshot { get; set; }` | — |
| Property | `DocumentLoadResult<T>? Observed { get; }` | Inherited documentation. |
| Property | `DocumentLoadStatus Status { get; }` | Inherited documentation. |
| Property | `Func<DocumentLoadResult<T>, CancellationToken, Task<GuardedDocumentRecoveryDecision<T>>>? RecoveryResolver { get; set; }` | — |
| Property | `Func<int, bool>? IsCompatibleReadVersion { get; set; }` | — |
| Property | `Func<T, bool>? CanWritePredicate { get; set; }` | — |
| Property | `Func<T, int, T>? PostDeserializeMigrate { get; set; }` | — |
| Property | `int? TargetVersion { get; set; }` | — |
| Property | `long LastFlushedRevision { get; }` | — |
| Property | `SaveMigrationGraph? MigrationGraph { get; set; }` | — |
| Property | `string BackupSidecarKey { get; }` | — |
| Property | `string BackupSidecarSuffix { get; set; }` | — |
| Property | `string CorruptSidecarKey { get; }` | — |
| Property | `string CorruptSidecarSuffix { get; set; }` | — |
| Property | `string VersionPropertyName { get; set; }` | — |
| Property | `T? Value { get; }` | Inherited documentation. |
| Method | `bool ShouldFlushDirty(double deltaSeconds)` | — |
| Method | `bool TryEnqueueCoalescedSave(T data, bool confirmRecovery, Action<DocumentSaveResult>? onCompleted, Action<Exception>? onError)` | — |
| Method | `bool TryStepCoalescedSave(double deltaSeconds, Func<T> snapshotFactory, bool confirmRecovery, Action<DocumentSaveResult>? onCompleted, Action<Exception>? onError)` | — |
| Method | `long MarkDirty(bool highPriority)` | — |
| Method | `Task FlushCoalescedWritesAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentDeleteResult> DeleteObservedAsync(bool confirmRecovery, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<DocumentLoadResult<T>> LoadBackupAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentLoadResult<T>> LoadWithRecoveryAsync(Func<DocumentLoadResult<T>, CancellationToken, Task<GuardedDocumentRecoveryDecision<T>>>? recoveryResolver, int maxRecoveryAttempts, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentSaveResult> SaveAsync(T data, bool confirmRecovery, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `ValueTask DisposeAsync()` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void EnqueueCoalescedSave(T data, bool confirmRecovery, Action<DocumentSaveResult>? onCompleted, Action<Exception>? onError)` | — |
| Method | `void MarkDirty(long revision, bool highPriority)` | — |
| Method | `void ResetDebounceState()` | — |

### `GuardedSaveLoadSnapshot<TProfile, TCheckpoint>` {#type-gframework-game-data-guardedsaveloadsnapshot-2}

`public readonly struct GuardedSaveLoadSnapshot<TProfile, TCheckpoint>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GuardedSaveLoadSnapshot(DocumentLoadResult<TProfile> Profile, DocumentLoadResult<TCheckpoint> Checkpoint)` | — |
| Property | `DocumentLoadResult<TCheckpoint> Checkpoint { get; init; }` | — |
| Property | `DocumentLoadResult<TProfile> Profile { get; init; }` | — |

### `GuardedSaveWorkflow` {#type-gframework-game-data-guardedsaveworkflow}

`public sealed class GuardedSaveWorkflow`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GuardedSaveWorkflow()` | — |
| Property | `bool AnyRequiresRecovery { get; }` | — |
| Property | `bool HasPendingCleanups { get; }` | — |
| Property | `Func<string, bool>? CanSaveSlotPredicate { get; set; }` | — |
| Property | `Func<string, DocumentLoadStatus, CancellationToken, Task<GuardedDocumentRecoveryAction>>? RecoveryResolver { get; set; }` | — |
| Property | `IReadOnlyList<string> PendingCleanupSlotIds { get; }` | — |
| Property | `IReadOnlyList<string> SlotIds { get; }` | — |
| Property | `IReadOnlyList<string> SlotsRequiringRecovery { get; }` | — |
| Method | `bool ContainsSlot(string slotId)` | — |
| Method | `bool IsSlotDirty(string slotId)` | — |
| Method | `bool ShouldFlushSlot(string slotId, double deltaSeconds)` | — |
| Method | `bool SlotRequiresRecovery(string slotId)` | — |
| Method | `bool TryEnqueueCoalescedSave<T>(string slotId, T data, bool confirmRecovery, Action<DocumentSaveResult>? onCompleted, Action<Exception>? onError)` | — |
| Method | `bool TryGetSlot<T>(string slotId, out IGuardedDocumentSlot<T>? slot)` | — |
| Method | `bool TryStepCoalescedSave<T>(string slotId, double deltaSeconds, Func<T> snapshotFactory, bool confirmRecovery, Action<DocumentSaveResult>? onCompleted, Action<Exception>? onError)` | — |
| Method | `bool UnregisterSlot(string slotId, bool disposeIfOwned)` | — |
| Method | `DocumentLoadStatus GetSlotStatus(string slotId)` | — |
| Method | `GuardedSaveWorkflow ConfigureSlotDebounce(string slotId, AutoSaveDebounceOptions? options)` | — |
| Method | `GuardedSaveWorkflow RegisterSlot<T>(string slotId, IGuardedDocumentSlot<T> slot, bool ownsSlot)` | — |
| Method | `IGuardedDocumentSlot<T> GetSlot<T>(string slotId)` | — |
| Method | `long MarkSlotDirty(string slotId, bool highPriority)` | — |
| Method | `T? GetValue<T>(string slotId)` | — |
| Method | `Task FlushAllCoalescedWritesAsync(CancellationToken cancellationToken)` | — |
| Method | `Task FlushSlotCoalescedWritesAsync(string slotId, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentDeleteResult> DeleteSlotAsync(string slotId, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentLoadResult<T>> LoadSlotAsync<T>(string slotId, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentSaveResult> SaveSlotAsync<T>(string slotId, T data, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<GuardedSlotSettlementResult> SettleAsync<TPrimary>(string primarySlotId, TPrimary primaryData, IReadOnlyList<string>? clearSlotIds, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<IReadOnlyDictionary<string, DocumentDeleteResult>> RetryPendingCleanupsAsync(bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<IReadOnlyDictionary<string, DocumentLoadStatus>> LoadAllAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<IReadOnlyDictionary<string, DocumentLoadStatus>> LoadAllWithRecoveryAsync(Func<string, DocumentLoadStatus, CancellationToken, Task<GuardedDocumentRecoveryAction>>? recoveryResolver, int maxRecoveryAttempts, CancellationToken cancellationToken)` | — |
| Method | `ValueTask DisposeAsync()` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void EnqueueCoalescedSave<T>(string slotId, T data, bool confirmRecovery, Action<DocumentSaveResult>? onCompleted, Action<Exception>? onError)` | — |
| Method | `void MarkSlotDirty(string slotId, long revision, bool highPriority)` | — |

### `GuardedSaveWorkflow<TProfile, TCheckpoint>` {#type-gframework-game-data-guardedsaveworkflow-2}

`public sealed class GuardedSaveWorkflow<TProfile, TCheckpoint>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GuardedSaveWorkflow(IGuardedDocumentSlot<TProfile> profileSlot, IGuardedDocumentSlot<TCheckpoint> checkpointSlot, AutoSaveDebounceOptions? debounceOptions, Func<bool>? canSavePredicate, bool ownsSlots)` | — |
| Constructor | `GuardedSaveWorkflow(IGuardedDocumentSlot<TProfile> profileSlot, IGuardedDocumentSlot<TCheckpoint> checkpointSlot, bool ownsSlots)` | — |
| Property | `AutoSaveDebounceOptions? AutoSaveDebounce { get; set; }` | — |
| Property | `bool AnyRequiresRecovery { get; }` | — |
| Property | `bool CheckpointRequiresRecovery { get; }` | — |
| Property | `bool HasPendingCheckpointCleanup { get; }` | — |
| Property | `bool HasValidCheckpoint { get; }` | — |
| Property | `bool IsAutoSaveDirty { get; }` | — |
| Property | `bool ProfileRequiresRecovery { get; }` | — |
| Property | `Func<bool>? CanSavePredicate { get; set; }` | — |
| Property | `IGuardedDocumentSlot<TCheckpoint> CheckpointSlot { get; }` | — |
| Property | `IGuardedDocumentSlot<TProfile> ProfileSlot { get; }` | — |
| Property | `IReadOnlyList<string> AuxiliarySlotIds { get; }` | — |
| Property | `long CheckpointGeneration { get; }` | — |
| Property | `long LastFlushedAutoSaveRevision { get; }` | — |
| Property | `Task PendingAutoSaveTask { get; }` | — |
| Property | `TCheckpoint? Checkpoint { get; }` | — |
| Property | `TProfile? Profile { get; }` | — |
| Method | `bool ShouldFlushAutoSave(double deltaSeconds)` | — |
| Method | `bool TryEnqueueAutoSave(TCheckpoint checkpoint, long revision, out Task autoSaveTask, bool highPriority, Action<DocumentSaveResult>? onCompleted)` | — |
| Method | `bool TryFlushAutoSaveImmediate(Func<TCheckpoint> snapshotFactory, out Task autoSaveTask, long? revision, Action<DocumentSaveResult>? onCompleted)` | — |
| Method | `bool TryStepAutoSave(double deltaSeconds, Func<TCheckpoint> snapshotFactory, out Task autoSaveTask, Action<DocumentSaveResult>? onCompleted)` | — |
| Method | `GuardedSaveWorkflow<TProfile, TCheckpoint> RegisterSlot<TSlot>(string slotId, IGuardedDocumentSlot<TSlot> slot, bool ownsSlot)` | — |
| Method | `IGuardedDocumentSlot<TSlot> GetSlot<TSlot>(string slotId)` | — |
| Method | `Task EnqueueAutoSave(TCheckpoint checkpoint, Action<DocumentSaveResult>? onCompleted)` | — |
| Method | `Task<DocumentDeleteResult> ClearCheckpointAsync(bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentDeleteResult> DeleteSlotAsync(string slotId, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentDeleteResult> RetryPendingCheckpointCleanupAsync(bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentSaveResult> SaveCheckpointAsync(TCheckpoint checkpoint, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentSaveResult> SaveProfileAsync(TProfile profile, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentSaveResult> SaveSlotAsync<TSlot>(string slotId, TSlot data, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<GuardedSaveLoadSnapshot<TProfile, TCheckpoint>> LoadAllAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<GuardedSettlementResult> SettleAsync(TProfile profile, bool clearCheckpoint, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<long> BeginSessionAsync(CancellationToken cancellationToken)` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void MarkAutoSaveDirty(bool highPriority)` | — |
| Method | `void MarkAutoSaveDirty(long revision, bool highPriority)` | — |

### `GuardedSettlementResult` {#type-gframework-game-data-guardedsettlementresult}

`public sealed class GuardedSettlementResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GuardedSettlementResult(DocumentSaveResult ProfileSaveResult, DocumentDeleteResult? CheckpointDeleteResult)` | — |
| Property | `bool FullySettled { get; }` | — |
| Property | `bool ProfileSaved { get; }` | — |
| Property | `DocumentDeleteResult? CheckpointDeleteResult { get; init; }` | — |
| Property | `DocumentSaveResult ProfileSaveResult { get; init; }` | — |

### `GuardedSlotSettlementResult` {#type-gframework-game-data-guardedslotsettlementresult}

`public sealed class GuardedSlotSettlementResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GuardedSlotSettlementResult(DocumentSaveResult PrimarySaveResult, IReadOnlyDictionary<string, DocumentDeleteResult> CleanupResults)` | — |
| Property | `bool FullySettled { get; }` | — |
| Property | `bool PrimarySaved { get; }` | — |
| Property | `DocumentSaveResult PrimarySaveResult { get; init; }` | — |
| Property | `IReadOnlyDictionary<string, DocumentDeleteResult> CleanupResults { get; init; }` | — |

### `IGuardedDocumentSlot<T>` {#type-gframework-game-data-iguardeddocumentslot-1}

`public interface IGuardedDocumentSlot<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `DocumentLoadResult<T>? Observed { get; }` | — |
| Property | `DocumentLoadStatus Status { get; }` | — |
| Property | `T? Value { get; }` | — |
| Method | `Task<DocumentDeleteResult> DeleteObservedAsync(bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentSaveResult> SaveAsync(T data, bool confirmRecovery, CancellationToken cancellationToken)` | — |

### `ISaveDocumentCodec` {#type-gframework-game-data-isavedocumentcodec}

`public interface ISaveDocumentCodec`

Separates document storage encoding and plain DTO conversion from repository orchestration.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `JsonObject SerializeData<T>(T data)` | Converts a game DTO into plain data without CLR type metadata. Returns: A newly owned JSON object. |
| Method | `SaveDocument Decode(StorageSnapshot snapshot)` | Decodes and validates an envelope without deserializing its game payload. Returns: A privately owned mutable document. |
| Method | `StorageSnapshot Encode(SaveDocument document)` | Encodes a complete document for one atomic storage replacement. Returns: Immutable encoded bytes. |
| Method | `T DeserializeData<T>(JsonObject data)` | Constructs the current DTO only after document transformations have succeeded. Returns: A newly constructed DTO. |

### `JsonSaveDocumentCodec` {#type-gframework-game-data-jsonsavedocumentcodec}

`public sealed class JsonSaveDocumentCodec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `JsonSaveDocumentCodec(IJsonTypeInfoResolver typeInfoResolver)` | — |
| Constructor | `JsonSaveDocumentCodec(JsonSerializerOptions options)` | — |
| Property | `JsonSerializerOptions PayloadOptions { get; }` | — |
| Method | `JsonObject SerializeData<T>(T data)` | Inherited documentation. |
| Method | `JsonObject SerializeData<T>(T data, JsonTypeInfo<T> jsonTypeInfo)` | — |
| Method | `JsonSaveDocumentCodec Create(IJsonTypeInfoResolver typeInfoResolver)` | — |
| Method | `JsonSaveDocumentCodec Create(JsonSerializerOptions options)` | — |
| Method | `SaveDocument Decode(StorageSnapshot snapshot)` | Inherited documentation. |
| Method | `StorageSnapshot Encode(SaveDocument document)` | Inherited documentation. |
| Method | `T DeserializeData<T>(JsonObject data)` | Inherited documentation. |
| Method | `T DeserializeData<T>(JsonObject data, JsonTypeInfo<T> jsonTypeInfo)` | — |

### `SaveCatalogDocument` {#type-gframework-game-data-savecatalogdocument}

`public static class SaveCatalogDocument`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `DocumentParseResult<SaveCatalogDocument<TEntry>> ParseJsonEnvelope<TEntry>(string rawJson, Func<string, DocumentParseResult<List<TEntry>>> parseEntriesJson)` | — |
| Method | `DocumentParseResult<SaveCatalogDocument<TEntry>> ParseJsonEnvelopeUtf8<TEntry>(ReadOnlyMemory<byte> rawJsonUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<List<TEntry>>> parseEntriesJsonUtf8)` | — |
| Method | `ReadOnlyMemory<byte> SerializeJsonEnvelopeUtf8<TEntry>(SaveCatalogDocument<TEntry> document, Func<IReadOnlyList<TEntry>, ReadOnlyMemory<byte>> serializeEntriesJsonUtf8)` | — |
| Method | `string SerializeJsonEnvelope<TEntry>(SaveCatalogDocument<TEntry> document, Func<IReadOnlyList<TEntry>, string> serializeEntriesJson)` | — |

### `SaveCatalogDocument<TEntry>` {#type-gframework-game-data-savecatalogdocument-1}

`public sealed class SaveCatalogDocument<TEntry>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveCatalogDocument()` | — |
| Property | `IReadOnlyList<TEntry> Entries { get; set; }` | — |
| Property | `SaveCatalogHeader Header { get; set; }` | — |

### `SaveCatalogHeader` {#type-gframework-game-data-savecatalogheader}

`public sealed class SaveCatalogHeader`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveCatalogHeader()` | — |
| Property | `DateTimeOffset? UpdatedAtUtc { get; set; }` | — |
| Property | `IDictionary<string, string> Metadata { get; set; }` | — |
| Property | `int FormatVersion { get; set; }` | — |
| Property | `string? ActiveSlotId { get; set; }` | — |
| Method | `SaveCatalogHeader Clone()` | — |

### `SaveCatalogSlotLoadResult<TEntry, TPayload>` {#type-gframework-game-data-savecatalogslotloadresult-2}

`public sealed class SaveCatalogSlotLoadResult<TEntry, TPayload>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveCatalogSlotLoadResult(SaveCatalogSlotStatus Status, TEntry? Entry, TPayload? Payload)` | — |
| Property | `SaveCatalogSlotStatus Status { get; init; }` | — |
| Property | `TEntry? Entry { get; init; }` | — |
| Property | `TPayload? Payload { get; init; }` | — |

### `SaveCatalogSlotStatus` {#type-gframework-game-data-savecatalogslotstatus}

`public enum SaveCatalogSlotStatus`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Corrupt` | — |
| Field | `IncompatibleVersion` | — |
| Field | `Missing` | — |
| Field | `Valid` | — |

### `SaveCatalogStore<TEntry, TPayload>` {#type-gframework-game-data-savecatalogstore-2}

`public sealed class SaveCatalogStore<TEntry, TPayload>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveCatalogStore(IStorage storage, string catalogKey, Func<IReadOnlyList<TEntry>, ReadOnlyMemory<byte>> serializeCatalogUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<List<TEntry>>> parseCatalogUtf8, Func<TEntry, string> getSlotId, Func<TEntry, string> getPayloadKey, Func<TPayload, ReadOnlyMemory<byte>> serializePayloadUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<TPayload>> parsePayloadUtf8, ILogger? logger)` | — |
| Constructor | `SaveCatalogStore(IStorage storage, string catalogKey, Func<IReadOnlyList<TEntry>, string> serializeCatalog, Func<string, DocumentParseResult<List<TEntry>>> parseCatalog, Func<TEntry, string> getSlotId, Func<TEntry, string> getPayloadKey, Func<TPayload, string> serializePayload, Func<string, DocumentParseResult<TPayload>> parsePayload, ILogger? logger)` | — |
| Constructor | `SaveCatalogStore(IStorage storage, string catalogKey, SaveCatalogStoreCodec<TEntry, TPayload> codec, ILogger? logger)` | — |
| Property | `bool AllowLossyPayloadAutoMigration { get; set; }` | — |
| Property | `bool OffloadSerialization { get; set; }` | — |
| Property | `bool SupportsHeaderPersistence { get; }` | — |
| Property | `DocumentLoadStatus CatalogStatus { get; }` | — |
| Property | `Func<TEntry, bool>? IsPinnedPredicate { get; set; }` | — |
| Property | `IComparer<TEntry>? EvictionOrderComparer { get; set; }` | — |
| Property | `int? MaxEntries { get; set; }` | — |
| Property | `int? PayloadTargetVersion { get; set; }` | — |
| Property | `IReadOnlyList<TEntry> Entries { get; }` | — |
| Property | `SaveCatalogHeader Header { get; }` | — |
| Property | `SaveMigrationGraph? PayloadMigrationGraph { get; set; }` | — |
| Property | `string PayloadVersionPropertyName { get; set; }` | — |
| Method | `Task<bool> DeleteSlotAsync(string slotId, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<bool> SaveSlotAsync(TEntry entry, TPayload payload, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<bool> UpdateCatalogHeaderAsync(Action<SaveCatalogHeader> updateHeader, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<bool> UpdateEntryMetadataAsync(string slotId, Func<TEntry, TEntry> updateEntry, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentLoadStatus> LoadCatalogAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentSaveResult> SaveSlotWithResultAsync(TEntry entry, TPayload payload, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<IReadOnlyDictionary<string, SaveCatalogSlotStatus>> InspectAllSlotsAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<IReadOnlyList<string>> ApplyRetentionAsync(bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<SaveCatalogSlotLoadResult<TEntry, TPayload>> LoadSlotAsync(string slotId, CancellationToken cancellationToken)` | — |
| Method | `Task<SaveCatalogSweepResult> SweepOrphanPayloadsAsync(string payloadDirectory, Func<string, bool>? predicate, CancellationToken cancellationToken)` | — |
| Method | `TEntry? FindEntry(string slotId)` | — |
| Method | `void Dispose()` | Inherited documentation. |

### `SaveCatalogStoreCodec` {#type-gframework-game-data-savecatalogstorecodec}

`public static class SaveCatalogStoreCodec`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `SaveCatalogStoreCodec<TEntry, TPayload> CreateDocumentText<TEntry, TPayload>(Func<SaveCatalogDocument<TEntry>, string> serializeCatalog, Func<string, DocumentParseResult<SaveCatalogDocument<TEntry>>> parseCatalog, Func<TEntry, string> getSlotId, Func<TEntry, string> getPayloadKey, Func<TPayload, string> serializePayload, Func<string, DocumentParseResult<TPayload>> parsePayload)` | — |
| Method | `SaveCatalogStoreCodec<TEntry, TPayload> CreateDocumentUtf8<TEntry, TPayload>(Func<SaveCatalogDocument<TEntry>, ReadOnlyMemory<byte>> serializeCatalogUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<SaveCatalogDocument<TEntry>>> parseCatalogUtf8, Func<TEntry, string> getSlotId, Func<TEntry, string> getPayloadKey, Func<TPayload, ReadOnlyMemory<byte>> serializePayloadUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<TPayload>> parsePayloadUtf8)` | — |
| Method | `SaveCatalogStoreCodec<TEntry, TPayload> CreateJsonEnvelopeText<TEntry, TPayload>(Func<IReadOnlyList<TEntry>, string> serializeEntriesJson, Func<string, DocumentParseResult<List<TEntry>>> parseEntriesJson, Func<TEntry, string> getSlotId, Func<TEntry, string> getPayloadKey, Func<TPayload, string> serializePayload, Func<string, DocumentParseResult<TPayload>> parsePayload)` | — |
| Method | `SaveCatalogStoreCodec<TEntry, TPayload> CreateJsonEnvelopeUtf8<TEntry, TPayload>(Func<IReadOnlyList<TEntry>, ReadOnlyMemory<byte>> serializeEntriesJsonUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<List<TEntry>>> parseEntriesJsonUtf8, Func<TEntry, string> getSlotId, Func<TEntry, string> getPayloadKey, Func<TPayload, ReadOnlyMemory<byte>> serializePayloadUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<TPayload>> parsePayloadUtf8)` | — |

### `SaveCatalogStoreCodec<TEntry, TPayload>` {#type-gframework-game-data-savecatalogstorecodec-2}

`public sealed class SaveCatalogStoreCodec<TEntry, TPayload>`

### `SaveCatalogSweepResult` {#type-gframework-game-data-savecatalogsweepresult}

`public sealed class SaveCatalogSweepResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveCatalogSweepResult(int ScannedCount, IReadOnlyList<string> SweptKeys, IReadOnlyList<string> FailedKeys)` | — |
| Property | `int ScannedCount { get; init; }` | — |
| Property | `int SweptCount { get; }` | — |
| Property | `IReadOnlyList<string> FailedKeys { get; init; }` | — |
| Property | `IReadOnlyList<string> SweptKeys { get; init; }` | — |

### `SaveDataBlock` {#type-gframework-game-data-savedatablock}

`public sealed class SaveDataBlock`

A versioned plain-data payload. Conversion works on this block before a current CLR DTO exists.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveDataBlock()` | — |
| Property | `int Version { get; set; }` | Gets or sets the game- or mod-owned schema version. |
| Property | `JsonObject Data { get; set; }` | Gets or sets the complete JSON object, including fields unknown to the current DTO. |
| Method | `SaveDataBlock Clone()` | Creates an independent block for pure preparation or caller-owned inspection. Returns: A deep copy. |

### `SaveDocument` {#type-gframework-game-data-savedocument}

`public sealed class SaveDocument`

Stable outer save envelope. Metadata can be inspected without constructing game DTOs or loading missing mods. Payload versions belong to their game/mod owners; FormatVersion belongs to this envelope codec.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveDocument()` | — |
| Property | `ContentSnapshot? Content { get; set; }` | Gets or sets the effective content set, independently of game data. |
| Property | `IDictionary<string, SaveDataBlock> Mods { get; set; }` | Gets or sets namespaced mod payloads. Unavailable mods remain represented as plain data. |
| Property | `int FormatVersion { get; set; }` | Gets or sets the envelope format; this implementation understands format 1 only. |
| Property | `SaveDataBlock Game { get; set; }` | Gets or sets the versioned game payload. |
| Property | `string GameId { get; set; }` | Gets or sets the owning game's stable identity. |
| Method | `SaveDocument Clone()` | Creates a completely independent document for transformation. Returns: A deep copy without sharing mutable payloads. |

### `SaveMigrationGraph` {#type-gframework-game-data-savemigrationgraph}

`public sealed class SaveMigrationGraph`

Immutable directed schema graph shared by game and mod payloads. Only monotonic routes toward the target are legal. A unique shortest route is selected; equal shortest routes require an explicit version path.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveMigrationGraph(IEnumerable<SaveMigrationStep>? steps)` | Captures all declared edges; later caller collection changes cannot alter this policy. |
| Method | `bool TryPlan(int fromVersion, int toVersion, out IReadOnlyList<SaveMigrationStep> plan, IReadOnlyList<int>? versionPath)` | Attempts to plan a deterministic monotonic conversion without throwing on missing, invalid, or ambiguous paths. Returns: `true` when a unique valid monotonic route was resolved; otherwise `false`. |
| Method | `IReadOnlyList<SaveMigrationStep> Plan(int fromVersion, int toVersion, IReadOnlyList<int>? versionPath)` | Plans a deterministic monotonic conversion without running any callbacks. Returns: Immutable selected conversion edges. |
| Method | `SaveDataBlock ConvertInPlace(SaveDataBlock workingBlock, IReadOnlyList<SaveMigrationStep> path)` | Executes synchronous in-place migration steps directly on `workingBlock` without cloning or allocating `Task` instances. Returns: The mutated `workingBlock` updated to the destination version. |
| Method | `SaveMigrationGraph WithInPlaceStep(int fromVersion, int toVersion, string description, Func<JsonObject, JsonObject> convertInPlace, bool isLossy)` | Returns a new immutable `SaveMigrationGraph` containing all existing edges plus the specified synchronous in-place conversion step. Returns: A new `SaveMigrationGraph` including the registered in-place step. |
| Method | `Task<SaveDataBlock> ConvertAsync(SaveDataBlock source, IReadOnlyList<SaveMigrationStep> path, CancellationToken cancellationToken)` | Executes only the planned edges on private block copies and verifies every declared output version. Returns: A newly converted independent `SaveDataBlock`. |

### `SaveMigrationStep` {#type-gframework-game-data-savemigrationstep}

`public sealed class SaveMigrationStep`

One explicitly implemented schema edge. The callback is a pure document transformation: it must not persist data, mutate a live game, or depend on unavailable mod code. Opposite edges are registered separately.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveMigrationStep(int fromVersion, int toVersion, string description, Func<JsonObject, JsonObject> convertInPlace, bool isLossy)` | Creates a synchronous in-place forward or backward conversion edge operating directly on the working `JsonObject` payload, avoiding per-step `Task` allocation and redundant deep clones. |
| Constructor | `SaveMigrationStep(int fromVersion, int toVersion, string description, Func<SaveDataBlock, CancellationToken, Task<SaveDataBlock>> convertAsync, bool isLossy)` | Creates an asynchronous forward or backward conversion edge. |
| Property | `bool IsLossy { get; }` | Gets whether this conversion can discard information. |
| Property | `bool IsSynchronousInPlace { get; }` | Gets whether this step executes synchronously in place on the working `JsonObject`. |
| Property | `int FromVersion { get; }` | Gets the source schema version. |
| Property | `int ToVersion { get; }` | Gets the destination schema version. |
| Property | `string Description { get; }` | Gets the explanation displayed in preparation results. |
| Method | `SaveMigrationStep InPlace(int fromVersion, int toVersion, string description, Func<JsonObject, JsonObject> convertInPlace, bool isLossy)` | Creates a synchronous in-place schema migration step. Returns: A new synchronous in-place `SaveMigrationStep`. |

### `UnifiedSettingsDataRepository` {#type-gframework-game-data-unifiedsettingsdatarepository}

`public class UnifiedSettingsDataRepository`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UnifiedSettingsDataRepository(IStorage storage, IJsonTypeInfoResolver typeInfoResolver, DataRepositoryOptions? options, string fileName, SaveMigrationGraph? migrationGraph, int targetVersion, Action<object>? publishEvent, ILogger? observerLogger)` | — |
| Constructor | `UnifiedSettingsDataRepository(IStorage storage, IRuntimeTypeSerializer serializer, DataRepositoryOptions? options, string fileName, SaveMigrationGraph? migrationGraph, int targetVersion, Action<object>? publishEvent, ILogger? observerLogger)` | — |
| Property | `bool IsReadOnlyLatched { get; }` | — |
| Property | `Exception? LastLoadFailure { get; }` | — |
| Method | `string GetUnifiedKey()` | — |
| Method | `Task ClearReadOnlyLatchAsync(bool reloadFromStorage, CancellationToken cancellationToken)` | — |
| Method | `Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>> dataList, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void Dispose(bool disposing)` | — |
| Method | `void RegisterDataType(IDataLocation location, Type type)` | Inherited documentation. |

### `VersionedDocumentStore` {#type-gframework-game-data-versioneddocumentstore}

`public static class VersionedDocumentStore`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `VersionedDocumentStore<T> CreateUtf8<T>(IStorage storage, string key, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride, SaveMigrationGraph? migrationGraph)` | — |
| Method | `VersionedDocumentStore<T> CreateUtf8<T>(IStorage storage, string key, VersionedDocumentStoreOptions<T> options, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride)` | — |

### `VersionedDocumentStore<T>` {#type-gframework-game-data-versioneddocumentstore-1}

`public sealed class VersionedDocumentStore<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `VersionedDocumentStore(IStorage storage, string key, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride, SaveMigrationGraph? migrationGraph)` | — |
| Constructor | `VersionedDocumentStore(IStorage storage, string key, Func<T, string> serialize, Func<string, DocumentParseResult<T>> parse, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride)` | — |
| Constructor | `VersionedDocumentStore(IStorage storage, string key, VersionedDocumentStoreOptions<T> options, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride)` | — |
| Constructor | `VersionedDocumentStore(IStorage storage, string key, VersionedDocumentStoreOptions<T> options, Func<T, string> serialize, Func<string, DocumentParseResult<T>> parse, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride)` | — |
| Property | `bool AllowLossyAutoMigration { get; set; }` | — |
| Property | `bool OffloadSerialization { get; set; }` | — |
| Property | `bool PreserveBackupSnapshot { get; set; }` | — |
| Property | `bool PreserveCorruptSnapshot { get; set; }` | — |
| Property | `Func<int, bool>? IsCompatibleReadVersion { get; set; }` | — |
| Property | `Func<T, int, T>? PostDeserializeMigrate { get; set; }` | — |
| Property | `int? TargetVersion { get; set; }` | — |
| Property | `SaveMigrationGraph? MigrationGraph { get; set; }` | — |
| Property | `string BackupSidecarKey { get; }` | — |
| Property | `string BackupSidecarSuffix { get; set; }` | — |
| Property | `string CorruptSidecarKey { get; }` | — |
| Property | `string CorruptSidecarSuffix { get; set; }` | — |
| Property | `string VersionPropertyName { get; set; }` | — |
| Method | `Task<DocumentDeleteResult> DeleteAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentDeleteResult> DeleteGuardedAsync(DocumentLoadResult<T> original, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentLoadResult<T>> LoadBackupAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentSaveResult> SaveAsync(T value, string? expectedFingerprint, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentSaveResult> SaveGuardedAsync(T value, DocumentLoadResult<T> original, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `void ApplyOptions(VersionedDocumentStoreOptions<T> options)` | — |
| Method | `void Dispose()` | Inherited documentation. |

### `VersionedDocumentStoreOptions<T>` {#type-gframework-game-data-versioneddocumentstoreoptions-1}

`public sealed class VersionedDocumentStoreOptions<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `VersionedDocumentStoreOptions()` | — |
| Property | `bool AllowLossyAutoMigration { get; set; }` | — |
| Property | `bool OffloadSerialization { get; set; }` | — |
| Property | `bool PreserveBackupSnapshot { get; set; }` | — |
| Property | `bool PreserveCorruptSnapshot { get; set; }` | — |
| Property | `Func<int, bool>? IsCompatibleReadVersion { get; set; }` | — |
| Property | `Func<T, int, T>? PostDeserializeMigrate { get; set; }` | — |
| Property | `int? TargetVersion { get; set; }` | — |
| Property | `SaveMigrationGraph? MigrationGraph { get; set; }` | — |
| Property | `string BackupSidecarSuffix { get; set; }` | — |
| Property | `string CorruptSidecarSuffix { get; set; }` | — |
| Property | `string VersionPropertyName { get; set; }` | — |

## `GFramework.Game.Extensions` {#ns-gframework-game-extensions}

### `DataLocationExtensions` {#type-gframework-game-extensions-datalocationextensions}

`public static class DataLocationExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string ToStorageKey(IDataLocation location)` | — |

## `GFramework.Game.Input` {#ns-gframework-game-input}

### `InputBindingDraft` {#type-gframework-game-input-inputbindingdraft}

`public sealed class InputBindingDraft`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputBindingDraft(InputBindingSnapshot defaultSnapshot, InputBindingSnapshot baselineSnapshot, InputRebindOptions? options, Action<InputBindingSnapshot>? commitAction)` | — |
| Property | `bool HasPendingChanges { get; }` | — |
| Method | `bool Commit()` | — |
| Method | `InputActionBinding GetBindings(string actionName)` | — |
| Method | `InputBindingSnapshot ExportSnapshot()` | — |
| Method | `InputRebindResult RebindWithConflictSwap(string actionName, InputBindingDescriptor binding, int slotIndex, bool swapIfTaken)` | — |
| Method | `InputRebindResult TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | — |
| Method | `IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()` | — |
| Method | `IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> ExportAllSlotOverrides()` | — |
| Method | `void ResetAction(string actionName)` | — |
| Method | `void ResetAll()` | — |
| Method | `void Rollback()` | — |

### `InputBindingStore` {#type-gframework-game-input-inputbindingstore}

`public sealed class InputBindingStore`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputBindingStore(InputBindingSnapshot defaultSnapshot)` | — |
| Constructor | `InputBindingStore(InputBindingSnapshot defaultSnapshot, InputRebindOptions? options)` | — |
| Property | `InputRebindOptions? RebindOptions { get; }` | — |
| Method | `InputActionBinding GetBindings(string actionName)` | Inherited documentation. |
| Method | `InputBindingDraft CreateDraft()` | — |
| Method | `InputBindingSnapshot ExportSnapshot()` | Inherited documentation. |
| Method | `InputRebindResult RebindWithConflictSwap(string actionName, InputBindingDescriptor binding, int slotIndex, bool swapIfTaken)` | — |
| Method | `InputRebindResult TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | Inherited documentation. |
| Method | `IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()` | — |
| Method | `IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> ExportAllSlotOverrides()` | — |
| Method | `void ApplyAllSlotOverrides(IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> slotOverrides)` | — |
| Method | `void ApplyDraft(InputBindingDraft draft)` | — |
| Method | `void ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides)` | Inherited documentation. |
| Method | `void ImportSnapshot(InputBindingSnapshot snapshot)` | Inherited documentation. |
| Method | `void MergeDefaultSnapshot(InputBindingSnapshot snapshot)` | — |
| Method | `void MergeSnapshot(InputBindingSnapshot snapshot)` | Inherited documentation. |
| Method | `void ResetAction(string actionName)` | Inherited documentation. |
| Method | `void ResetAll()` | Inherited documentation. |
| Method | `void SetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | Inherited documentation. |
| Event | `event EventHandler? BindingsChanged` | Inherited documentation. |

### `InputDeviceTracker` {#type-gframework-game-input-inputdevicetracker}

`public sealed class InputDeviceTracker`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputDeviceTracker()` | — |
| Property | `InputDeviceContext CurrentDevice { get; }` | Inherited documentation. |
| Method | `void Update(InputDeviceContext context)` | — |

### `InputPromptTokenExpander` {#type-gframework-game-input-inputprompttokenexpander}

`public sealed class InputPromptTokenExpander`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputPromptTokenExpander(InputPromptTokenOptions? options)` | — |
| Property | `InputPromptTokenExpander Default { get; }` | — |
| Property | `string CloseDelimiter { get; }` | — |
| Property | `string OpenDelimiter { get; }` | — |
| Property | `string TokenPrefix { get; }` | — |
| Method | `string Expand(string? template, Func<string, string?> actionResolver)` | — |
| Method | `string Expand(string? template, IInputBindingStore bindingStore, IInputDeviceTracker deviceTracker, Func<InputBindingDescriptor, InputDeviceContext, string?>? bindingFormatter)` | — |
| Method | `string Expand(string? template, IInputBindingStore bindingStore, InputDeviceContext? deviceContext, Func<InputBindingDescriptor, InputDeviceContext, string?>? bindingFormatter)` | — |
| Method | `string Expand(string? template, InputDeviceContext? deviceContext, Func<string, InputDeviceContext, string?> actionResolver)` | — |
| Method | `string Expand(string? template, InputDeviceKind deviceKind, Func<string, InputDeviceKind, string?> actionResolver)` | — |

### `InputPromptTokenOptions` {#type-gframework-game-input-inputprompttokenoptions}

`public sealed class InputPromptTokenOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputPromptTokenOptions()` | — |
| Property | `bool PrefixCaseSensitive { get; set; }` | — |
| Property | `Func<string, string, InputDeviceContext, string>? PromptDecorator { get; set; }` | — |
| Property | `Func<string, string>? UnknownActionFallbackFactory { get; set; }` | — |
| Property | `string CloseDelimiter { get; set; }` | — |
| Property | `string OpenDelimiter { get; set; }` | — |
| Property | `string TokenPrefix { get; set; }` | — |
| Property | `string? UnknownActionFallback { get; set; }` | — |

### `UiInputActionMap` {#type-gframework-game-input-uiinputactionmap}

`public sealed class UiInputActionMap`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiInputActionMap()` | — |
| Method | `bool TryMap(string actionName, out UiInputAction action)` | Inherited documentation. |

### `UiInputDispatcher` {#type-gframework-game-input-uiinputdispatcher}

`public sealed class UiInputDispatcher`

Bridges logical input mappings to the standalone UI service's ordered asynchronous dispatch.

> Creates an explicit input bridge; neither dependency requires an Architecture.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiInputDispatcher(IUiInputActionMap actionMap, IUiService service)` | Bridges logical input mappings to the standalone UI service's ordered asynchronous dispatch. |
| Method | `Task<bool> DispatchAsync(string actionName, CancellationToken cancellationToken)` | Inherited documentation. |

## `GFramework.Game.Runtime` {#ns-gframework-game-runtime}

### `GameRuntimeModule` {#type-gframework-game-runtime-gameruntimemodule}

`public sealed class GameRuntimeModule`

Configuration-only adapter for ordinary game services and their ordered business shutdown.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameRuntimeModule(IGameDispatcher dispatcher, Action<IServiceCollection> configure)` | Configuration-only adapter for ordinary game services and their ordered business shutdown. |
| Method | `void ConfigureServices(IServiceCollection services)` | Inherited documentation. |

### `GameServiceCollectionExtensions` {#type-gframework-game-runtime-gameservicecollectionextensions}

`public static class GameServiceCollectionExtensions`

Composes game services through standard DI without requiring framework component roles.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IServiceCollection AddGamePause(IServiceCollection services)` | Registers one provider-owned pause manager, respecting an explicitly registered implementation. Returns: The same collection. |
| Method | `IServiceCollection AddGameScenes(IServiceCollection services, ISceneFactory factory, ISceneRoot root, IGameDispatcher dispatcher)` | Registers one scene navigator whose host and factory remain caller-owned. Returns: The same collection. |
| Method | `IServiceCollection AddGameUi(IServiceCollection services, Action<UiRegistry, IServiceProvider> configureRoutes, IUiHost host, IGameDispatcher dispatcher)` | Registers one UI service with a deferred route configuration callback that receives the built `IServiceProvider`. Returns: The same collection. |
| Method | `IServiceCollection AddGameUi(IServiceCollection services, UiRegistry routes, IUiHost host, IGameDispatcher dispatcher)` | Registers one UI service; its native host and dispatcher remain owned by the caller. Returns: The same collection. |
| Method | `IServiceCollection AddSceneTransitionCoordinator(IServiceCollection services, ISceneTransitionCurtain? curtain, bool defaultSkipAnimation, IGameDispatcher? dispatcher)` | Registers one cross-layer scene transition coordinator, respecting an explicitly registered implementation. Returns: The same collection. |
| Method | `IServiceCollection AddSceneTransitionCoordinator(IServiceCollection services, ISceneTransitionCurtain? curtain, bool defaultSkipAnimation, IGameDispatcher? dispatcher, bool pauseDuringTransition, PauseGroup pauseGroup)` | Registers one cross-layer scene transition coordinator with optional pause-stack integration during transitions, respecting an explicitly registered implementation. Returns: The same collection. |

### `InlineGameDispatcher` {#type-gframework-game-runtime-inlinegamedispatcher}

`public sealed class InlineGameDispatcher`

Executes operations directly for hosts without thread-affine engine objects.

> Do not use this dispatcher to access an engine scene tree from arbitrary threads.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InlineGameDispatcher()` | — |
| Method | `Task InvokeAsync(Func<Task> callback, CancellationToken cancellationToken)` | Inherited documentation. |

### `SynchronizationContextGameDispatcher` {#type-gframework-game-runtime-synchronizationcontextgamedispatcher}

`public sealed class SynchronizationContextGameDispatcher`

Dispatches game operations to an explicitly supplied host synchronization context.

> Create this dispatcher on the host thread. Pending callbacks are cancellable; started callbacks always complete before ownership can be released.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SynchronizationContextGameDispatcher(SynchronizationContext context)` | Dispatches game operations to an explicitly supplied host synchronization context. |
| Method | `Task InvokeAsync(Func<Task> callback, CancellationToken cancellationToken)` | Inherited documentation. |

## `GFramework.Game.Scene` {#ns-gframework-game-scene}

### `SceneRouter` {#type-gframework-game-scene-scenerouter}

`public sealed class SceneRouter`

Default constructor-injected scene navigator. Register optional guards and transitions at composition time, navigate after the host is ready, and await disposal before releasing the root or dispatcher.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SceneRouter(ISceneFactory factory, ISceneRoot root, IGameDispatcher dispatcher)` | Creates the navigator with optional transition extensions. |
| Constructor | `SceneRouter(ISceneFactory factory, ISceneRoot root, IGameDispatcher dispatcher, ILogger<SceneRouter>? logger)` | Creates the navigator with standard DI-compatible transition diagnostics. |

### `SceneRouterBase` {#type-gframework-game-scene-scenerouterbase}

`public abstract class SceneRouterBase`

Owns a scene stack with explicit factory, root and dispatcher dependencies. Preparation preserves old scenes; destructive cleanup completes even after caller cancellation. Use SceneRouter directly unless a project needs to register custom handlers in a derived type.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SceneRouterBase(ISceneFactory factory, ISceneRoot root, IGameDispatcher dispatcher)` | Creates an idle router; construction does not attach or load scenes. |
| Constructor | `SceneRouterBase(ISceneFactory factory, ISceneRoot root, IGameDispatcher dispatcher, ILogger? logger)` | Creates a navigator whose transition diagnostics use the host-configured logger. |
| Property | `bool IsTransitioning { get; }` | Gets whether a transition is currently executing. |
| Property | `IEnumerable<ISceneBehavior> Stack { get; }` | Gets a bottom-to-top snapshot. |
| Property | `int Count { get; }` | Gets the number of retained scenes. |
| Property | `ISceneBehavior? Current { get; }` | Gets the current scene or null when empty. |
| Property | `string? CurrentKey { get; }` | Gets the current scene identifier. |
| Method | `bool Contains(string sceneKey)` | Inherited documentation. |
| Method | `Task StopAsync()` | Inherited documentation. |
| Method | `Task<SceneOperationResult> ClearAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SceneOperationResult> PopAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SceneOperationResult> PushAsync(string sceneKey, ISceneEnterParam? param, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SceneOperationResult> ReplaceAsync(string sceneKey, ISceneEnterParam? param, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `ValueTask DisposeAsync()` | Inherited documentation. |
| Method | `void AddGuard(IRouteGuard<ISceneBehavior> guard)` | Adds a guard before navigation starts. Lower priority numbers run first. |
| Method | `void RegisterAroundHandler(ISceneAroundTransitionHandler handler, SceneTransitionHandlerOptions? options)` | Registers middleware around navigation. |
| Method | `void RegisterHandler(ISceneTransitionHandler handler, SceneTransitionHandlerOptions? options)` | Registers a transition notification/effect before navigation starts. |
| Method | `void RemoveGuard(IRouteGuard<ISceneBehavior> guard)` | Removes a registered guard. |
| Method | `void UnregisterAroundHandler(ISceneAroundTransitionHandler handler)` | Removes navigation middleware. |
| Method | `void UnregisterHandler(ISceneTransitionHandler handler)` | Removes a transition stage handler. |

### `SceneTransitionCoordinator` {#type-gframework-game-scene-scenetransitioncoordinator}

`public sealed class SceneTransitionCoordinator`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SceneTransitionCoordinator(ISceneTransitionCurtain? curtain, bool defaultSkipAnimation, ILogger? logger, IGameDispatcher? dispatcher)` | — |
| Constructor | `SceneTransitionCoordinator(ISceneTransitionCurtain? curtain, bool defaultSkipAnimation, ILogger? logger, IGameDispatcher? dispatcher, IPauseStackManager? pauseManager, PauseGroup pauseGroup)` | — |
| Property | `bool IsTransitioning { get; }` | Inherited documentation. |
| Method | `Task RunAsync(Func<CancellationToken, Task> transitionAction, bool skipAnimation, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task StopAsync()` | Inherited documentation. |
| Method | `Task<TResult> RunAsync<TResult>(Func<CancellationToken, Task<TResult>> transitionAction, bool skipAnimation, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `ValueTask DisposeAsync()` | Inherited documentation. |
| Event | `event Action<bool>? TransitioningChanged` | Inherited documentation. |

### `SceneTransitionPipeline` {#type-gframework-game-scene-scenetransitionpipeline}

`public class SceneTransitionPipeline`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SceneTransitionPipeline(ILogger? logger)` | — |
| Method | `Task ExecuteAroundAsync(SceneTransitionEvent event, Func<Task> coreAction, CancellationToken cancellationToken)` | — |
| Method | `Task ExecuteAsync(SceneTransitionEvent event, SceneTransitionPhases phases, CancellationToken cancellationToken)` | — |
| Method | `void RegisterAroundHandler(ISceneAroundTransitionHandler handler, SceneTransitionHandlerOptions? options)` | — |
| Method | `void RegisterHandler(ISceneTransitionHandler handler, SceneTransitionHandlerOptions? options)` | — |
| Method | `void UnregisterAroundHandler(ISceneAroundTransitionHandler handler)` | — |
| Method | `void UnregisterHandler(ISceneTransitionHandler handler)` | — |

## `GFramework.Game.Scene.Handler` {#ns-gframework-game-scene-handler}

### `LoggingTransitionHandler` {#type-gframework-game-scene-handler-loggingtransitionhandler}

`public sealed class LoggingTransitionHandler`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LoggingTransitionHandler(ILogger? logger)` | — |
| Property | `int Priority { get; }` | — |
| Property | `SceneTransitionPhases Phases { get; }` | — |
| Method | `Task HandleAsync(SceneTransitionEvent event, CancellationToken cancellationToken)` | — |

### `SceneTransitionHandlerBase` {#type-gframework-game-scene-handler-scenetransitionhandlerbase}

`public abstract class SceneTransitionHandlerBase`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SceneTransitionHandlerBase()` | — |
| Property | `int Priority { get; }` | — |
| Property | `SceneTransitionPhases Phases { get; }` | — |
| Method | `bool ShouldHandle(SceneTransitionEvent event, SceneTransitionPhases phases)` | — |
| Method | `Task HandleAsync(SceneTransitionEvent event, CancellationToken cancellationToken)` | — |

## `GFramework.Game.Serializer` {#ns-gframework-game-serializer}

### `JsonSerializer` {#type-gframework-game-serializer-jsonserializer}

`public sealed class JsonSerializer`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `JsonSerializer(IJsonTypeInfoResolver typeInfoResolver)` | — |
| Constructor | `JsonSerializer(JsonSerializerOptions options)` | — |
| Property | `IList<JsonConverter> Converters { get; }` | — |
| Property | `JsonSerializerOptions Options { get; }` | — |
| Method | `object Deserialize(string data, Type type)` | Inherited documentation. |
| Method | `string Serialize(object obj, Type type)` | Inherited documentation. |
| Method | `string Serialize<T>(T value)` | Inherited documentation. |
| Method | `string Serialize<T>(T value, JsonTypeInfo<T> jsonTypeInfo)` | — |
| Method | `T Deserialize<T>(string data)` | Inherited documentation. |
| Method | `T Deserialize<T>(string data, JsonTypeInfo<T> jsonTypeInfo)` | — |

## `GFramework.Game.Setting` {#ns-gframework-game-setting}

### `AccessibilitySettingsSectionController` {#type-gframework-game-setting-accessibilitysettingssectioncontroller}

`public sealed class AccessibilitySettingsSectionController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AccessibilitySettingsSectionController(Func<AccessibilitySettings> readSource, Func<AccessibilitySettings, CancellationToken, Task> commitAsync, Func<AccessibilitySettings, CancellationToken, Task>? previewAsync, Func<AccessibilitySettings>? createDefaults)` | — |
| Constructor | `AccessibilitySettingsSectionController(ISettingsModel model, Func<AccessibilitySettings, CancellationToken, Task>? applyRuntimeAsync, bool saveOnCommit, Func<AccessibilitySettings>? createDefaults)` | — |
| Property | `AccessibilitySettings Current { get; }` | — |
| Property | `AccessibilitySettings Original { get; }` | — |
| Property | `bool IsDirty { get; }` | — |
| Method | `AccessibilitySettings ResetToDefaults()` | — |
| Method | `AccessibilitySettings SetEnableTypewriterText(bool enabled)` | — |
| Method | `AccessibilitySettings SetHighContrast(bool enabled)` | — |
| Method | `AccessibilitySettings SetReducedFlash(bool enabled)` | — |
| Method | `AccessibilitySettings SetReducedMotion(bool enabled)` | — |
| Method | `AccessibilitySettings SetScreenShakeScale(float scale)` | — |
| Method | `AccessibilitySettings SetShowDamageNumbers(bool enabled)` | — |
| Method | `AccessibilitySettings SetTextScaleIndex(int index)` | — |
| Method | `AccessibilitySettings SetUiScale(float scale)` | — |
| Method | `IReadOnlyList<string> Validate()` | — |
| Method | `Task PreviewAsync(Action<AccessibilitySettings> mutator, CancellationToken cancellationToken)` | — |
| Method | `Task RevertAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<bool> CommitAsync(CancellationToken cancellationToken)` | — |
| Method | `void BeginEdit()` | — |
| Event | `event EventHandler? StateChanged` | — |

### `AudioSettingsSectionController` {#type-gframework-game-setting-audiosettingssectioncontroller}

`public sealed class AudioSettingsSectionController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioSettingsSectionController(Func<AudioSettings> readSource, Func<AudioSettings, CancellationToken, Task> commitAsync, Func<AudioSettings, CancellationToken, Task>? previewAsync, Func<AudioSettings>? createDefaults)` | — |
| Constructor | `AudioSettingsSectionController(ISettingsModel model, Func<AudioSettings, CancellationToken, Task>? applyRuntimeAsync, bool saveOnCommit, Func<AudioSettings>? createDefaults)` | — |
| Property | `AudioSettings Current { get; }` | — |
| Property | `AudioSettings Original { get; }` | — |
| Property | `bool IsDirty { get; }` | — |
| Method | `AudioSettings ResetToDefaults()` | — |
| Method | `AudioSettings SetAmbientVolume(float volume)` | — |
| Method | `AudioSettings SetBgmVolume(float volume)` | — |
| Method | `AudioSettings SetMasterMuted(bool muted)` | — |
| Method | `AudioSettings SetMasterVolume(float volume)` | — |
| Method | `AudioSettings SetMuteWhenUnfocused(bool muteWhenUnfocused)` | — |
| Method | `AudioSettings SetSfxVolume(float volume)` | — |
| Method | `AudioSettings SetUiVolume(float volume)` | — |
| Method | `IReadOnlyList<string> Validate()` | — |
| Method | `Task PreviewAsync(Action<AudioSettings> mutator, CancellationToken cancellationToken)` | — |
| Method | `Task RevertAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<bool> CommitAsync(CancellationToken cancellationToken)` | — |
| Method | `void BeginEdit()` | — |
| Event | `event EventHandler? StateChanged` | — |

### `ControlsSettingsSectionController` {#type-gframework-game-setting-controlssettingssectioncontroller}

`public sealed class ControlsSettingsSectionController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ControlsSettingsSectionController(Func<InputBindingDraft> createDraft, Func<InputBindingSnapshot, CancellationToken, Task>? onCommittedAsync)` | — |
| Constructor | `ControlsSettingsSectionController(InputBindingStore store, Func<InputBindingSnapshot, CancellationToken, Task>? onCommittedAsync)` | — |
| Property | `bool IsDirty { get; }` | — |
| Property | `InputBindingDraft Draft { get; }` | — |
| Method | `InputActionBinding GetBindings(string actionName)` | — |
| Method | `InputBindingSnapshot ExportSnapshot()` | — |
| Method | `InputRebindResult RebindWithConflictSwap(string actionName, InputBindingDescriptor binding, int slotIndex, bool swapIfTaken)` | — |
| Method | `InputRebindResult TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | — |
| Method | `IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()` | — |
| Method | `IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> ExportAllSlotOverrides()` | — |
| Method | `IReadOnlyList<string> Validate()` | — |
| Method | `Task RevertAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<bool> CommitAsync(CancellationToken cancellationToken)` | — |
| Method | `void BeginEdit()` | — |
| Method | `void ResetAction(string actionName)` | — |
| Method | `void ResetToDefaults()` | — |
| Event | `event EventHandler? StateChanged` | — |

### `DisplaySettingsSectionController` {#type-gframework-game-setting-displaysettingssectioncontroller}

`public sealed class DisplaySettingsSectionController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DisplaySettingsSectionController(Func<GraphicsSettings> readSource, Func<GraphicsSettings, CancellationToken, Task> commitAsync, Func<GraphicsSettings>? createDefaults)` | — |
| Constructor | `DisplaySettingsSectionController(ISettingsModel model, Func<GraphicsSettings, CancellationToken, Task>? applyRuntimeAsync, bool saveOnCommit, Func<GraphicsSettings>? createDefaults)` | — |
| Property | `bool HasGeometryChanges { get; }` | — |
| Property | `bool IsDirty { get; }` | — |
| Property | `GraphicsSettings Current { get; }` | — |
| Property | `GraphicsSettings Original { get; }` | — |
| Method | `GraphicsSettings ResetToDefaults()` | — |
| Method | `GraphicsSettings SetFullscreen(bool fullscreen)` | — |
| Method | `GraphicsSettings SetMaxFps(int? maxFps)` | — |
| Method | `GraphicsSettings SetResolution(int width, int height)` | — |
| Method | `GraphicsSettings SetVSync(bool? vsync)` | — |
| Method | `GraphicsSettings SetWindowMode(WindowDisplayMode mode)` | — |
| Method | `IReadOnlyList<string> Validate()` | — |
| Method | `Task RevertAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<bool> CommitAsync(CancellationToken cancellationToken)` | — |
| Method | `void BeginEdit()` | — |
| Event | `event EventHandler? StateChanged` | — |

### `LocalizationSettingsSectionController` {#type-gframework-game-setting-localizationsettingssectioncontroller}

`public sealed class LocalizationSettingsSectionController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationSettingsSectionController(Func<LocalizationSettings> readSource, Func<LocalizationSettings, CancellationToken, Task> commitAsync, LocalizationSettingsOptions? options)` | — |
| Constructor | `LocalizationSettingsSectionController(ISettingsModel model, LocalizationSettingsOptions? options, Func<LocalizationSettings, CancellationToken, Task>? applyRuntimeAsync, bool saveOnCommit)` | — |
| Property | `bool IsDirty { get; }` | — |
| Property | `LocalizationSettings Current { get; }` | — |
| Property | `LocalizationSettings Original { get; }` | — |
| Property | `LocalizationSettingsOptions Options { get; }` | — |
| Method | `bool TrySetLanguage(string? language)` | — |
| Method | `IReadOnlyList<string> Validate()` | — |
| Method | `LocalizationSettings ResetToDefaults()` | — |
| Method | `Task RevertAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<bool> CommitAsync(CancellationToken cancellationToken)` | — |
| Method | `void BeginEdit()` | — |
| Event | `event EventHandler? StateChanged` | — |

### `SettingsDiagnosticSnapshot` {#type-gframework-game-setting-settingsdiagnosticsnapshot}

`public sealed class SettingsDiagnosticSnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsDiagnosticSnapshot(bool isInitialized, bool isAcceptingChanges, bool isWriteProtected, bool hasSessionOnlyChanges, bool hasPendingSave, string? lastLoadFailureType, string? lastLoadFailureMessage, IReadOnlyDictionary<string, ISettingsData> sections)` | — |
| Property | `bool HasPendingSave { get; }` | — |
| Property | `bool HasSessionOnlyChanges { get; }` | — |
| Property | `bool IsAcceptingChanges { get; }` | — |
| Property | `bool IsInitialized { get; }` | — |
| Property | `bool IsWriteProtected { get; }` | — |
| Property | `IReadOnlyDictionary<string, ISettingsData> Sections { get; }` | — |
| Property | `string? LastLoadFailureMessage { get; }` | — |
| Property | `string? LastLoadFailureType { get; }` | — |
| Method | `string ToSanitizedJson(Action<string, ISettingsData, Utf8JsonWriter>? customSectionWriter, IReadOnlySet<string>? redactedSectionKeys, bool indented, bool includeFailureMessage)` | — |

### `SettingsDraftController<TDraft>` {#type-gframework-game-setting-settingsdraftcontroller-1}

`public sealed class SettingsDraftController<TDraft>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsDraftController(IEqualityComparer<TDraft>? comparer, Func<TDraft, TDraft>? cloner)` | — |
| Property | `bool HasActiveDraft { get; }` | — |
| Property | `bool HasLivePreview { get; }` | — |
| Property | `bool IsDirty { get; }` | — |
| Property | `TDraft Current { get; }` | — |
| Property | `TDraft Original { get; }` | — |
| Method | `Task CancelAsync(Func<TDraft, CancellationToken, Task>? revertPreviewAsync, CancellationToken cancellationToken)` | — |
| Method | `Task PreviewAsync(Func<TDraft, TDraft> mutator, Func<TDraft, CancellationToken, Task> applyPreviewAsync, CancellationToken cancellationToken)` | — |
| Method | `Task<bool> CommitAsync(Func<TDraft, CancellationToken, Task> commitAsync, CancellationToken cancellationToken)` | — |
| Method | `TDraft ResetDraft(TDraft defaultSnapshot)` | — |
| Method | `TDraft Update(Func<TDraft, TDraft> mutator)` | — |
| Method | `void BeginEdit(TDraft committedSnapshot)` | — |
| Event | `event EventHandler? StateChanged` | — |

### `SettingsModel<TRepository>` {#type-gframework-game-setting-settingsmodel-1}

`public class SettingsModel<TRepository>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsModel(IDataLocationProvider locationProvider, TRepository repository, ILogger? logger, Action<object>? publishEvent, IGameDispatcher? dispatcher, IDisposable? ownedResource)` | — |
| Property | `bool HasPendingSave { get; }` | — |
| Property | `bool HasSessionOnlyChanges { get; }` | — |
| Property | `bool IsAcceptingChanges { get; }` | Inherited documentation. |
| Property | `bool IsInitialized { get; }` | Inherited documentation. |
| Property | `bool IsWriteProtected { get; }` | — |
| Property | `bool ProtectExistingFileOnLoadFailure { get; set; }` | — |
| Property | `Exception? LastLoadFailure { get; }` | — |
| Property | `TimeSpan DebounceInterval { get; set; }` | — |
| Method | `IEnumerable<IResetApplyAbleSettings> AllApplicators()` | Inherited documentation. |
| Method | `IEnumerable<ISettingsData> AllData()` | Inherited documentation. |
| Method | `ISettingsModel RegisterApplicator<T>(T applicator)` | Inherited documentation. |
| Method | `SettingsDiagnosticSnapshot CaptureDiagnosticSnapshot()` | — |
| Method | `string FormatSanitizedDiagnosticJson(Action<string, ISettingsData, Utf8JsonWriter>? customSectionWriter, IReadOnlySet<string>? redactedSectionKeys, bool indented, bool includeFailureMessage)` | — |
| Method | `T GetData<T>()` | Inherited documentation. |
| Method | `T? GetApplicator<T>()` | Inherited documentation. |
| Method | `Task ClearWriteProtectionAsync(bool reloadFromStorage, CancellationToken cancellationToken)` | — |
| Method | `Task FlushAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task InitializeAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task RequestSaveAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task RequestSaveDebouncedAsync(CancellationToken cancellationToken)` | — |
| Method | `Task RequestSaveDebouncedAsync(TimeSpan delay, CancellationToken cancellationToken)` | — |
| Method | `Task SaveAllAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task StopAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SettingsShutdownFlushResult> FlushOnShutdownAsync(int maxAttempts, TimeSpan? retryDelay, bool discardPendingOnFailure, CancellationToken cancellationToken)` | — |
| Method | `ValueTask DisposeAsync()` | Inherited documentation. |
| Method | `void DiscardPending()` | Inherited documentation. |
| Method | `void Reset<T>()` | Inherited documentation. |
| Method | `void ResetAll()` | Inherited documentation. |

### `SettingsSystem` {#type-gframework-game-setting-settingssystem}

`public sealed class SettingsSystem`

Applies and persists settings through an explicitly supplied model. Notifications are optional constructor dependencies; no architecture or global context is consulted.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsSystem(ISettingsModel model, Action<object>? publishEvent, IGameDispatcher? dispatcher, ILogger? observerLogger)` | Creates the coordinator without starting I/O or applying settings. |
| Method | `Task ApplyAllAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task ApplyAsync<T>(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task FlushAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task RequestSaveAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task ResetAllAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task ResetAsync<T>(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task SaveAllAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task StopAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SettingsShutdownFlushResult> FlushOnShutdownAsync(int maxAttempts, TimeSpan? retryDelay, bool discardPendingOnFailure, CancellationToken cancellationToken)` | — |
| Method | `void DiscardPending()` | Inherited documentation. |

## `GFramework.Game.Setting.Events` {#ns-gframework-game-setting-events}

### `SettingsAppliedAllEvent` {#type-gframework-game-setting-events-settingsappliedallevent}

`public sealed class SettingsAppliedAllEvent`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsAppliedAllEvent()` | — |

### `SettingsAppliedEvent<T>` {#type-gframework-game-setting-events-settingsappliedevent-1}

`public class SettingsAppliedEvent<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsAppliedEvent(T settings, bool success, Exception? error)` | — |
| Property | `bool Success { get; }` | — |
| Property | `DateTime ChangedAt { get; }` | — |
| Property | `Exception? Error { get; }` | — |
| Property | `object? Settings { get; }` | — |
| Property | `T TypedSettings { get; }` | — |
| Property | `Type SettingsType { get; }` | — |

### `SettingsApplyingEvent<T>` {#type-gframework-game-setting-events-settingsapplyingevent-1}

`public class SettingsApplyingEvent<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsApplyingEvent(T settings)` | — |
| Property | `DateTime ChangedAt { get; }` | — |
| Property | `object? Settings { get; }` | — |
| Property | `T TypedSettings { get; }` | — |
| Property | `Type SettingsType { get; }` | — |

### `SettingsInitializedEvent` {#type-gframework-game-setting-events-settingsinitializedevent}

`public sealed class SettingsInitializedEvent`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsInitializedEvent()` | — |

### `SettingsResetAllEvent` {#type-gframework-game-setting-events-settingsresetallevent}

`public class SettingsResetAllEvent`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsResetAllEvent(IEnumerable<ISettingsData> newSettings)` | — |
| Property | `DateTime ChangedAt { get; }` | — |
| Property | `IReadOnlyCollection<ISettingsData> NewSettings { get; }` | — |
| Property | `object? Settings { get; }` | — |
| Property | `Type SettingsType { get; }` | — |

### `SettingsResetEvent<T>` {#type-gframework-game-setting-events-settingsresetevent-1}

`public class SettingsResetEvent<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsResetEvent(T newSettings)` | — |
| Property | `DateTime ChangedAt { get; }` | — |
| Property | `object? Settings { get; }` | — |
| Property | `T NewSettings { get; }` | — |
| Property | `T TypedSettings { get; }` | — |
| Property | `Type SettingsType { get; }` | — |

### `SettingsSavedAllEvent` {#type-gframework-game-setting-events-settingssavedallevent}

`public sealed class SettingsSavedAllEvent`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsSavedAllEvent()` | — |

## `GFramework.Game.Storage` {#ns-gframework-game-storage}

### `FileStorage` {#type-gframework-game-storage-filestorage}

`public sealed class FileStorage`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FileStorage(string rootPath, ISerializer? serializer, string extension, int bufferSize, IAsyncKeyLockManager? lockManager)` | — |
| Method | `Task CreateDirectoryAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task DeleteAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IReadOnlyList<string>> ListFilesAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `void Dispose()` | — |

### `InMemoryStorage` {#type-gframework-game-storage-inmemorystorage}

`public sealed class InMemoryStorage`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InMemoryStorage(ISerializer? serializer)` | — |
| Property | `int Count { get; }` | — |
| Method | `bool TryGetSnapshot(string key, out StorageSnapshot? snapshot)` | — |
| Method | `Task CreateDirectoryAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task DeleteAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IReadOnlyList<string>> ListFilesAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `void Clear()` | — |
| Method | `void SetSnapshot(string key, StorageSnapshot snapshot)` | — |

### `ScopedStorage` {#type-gframework-game-storage-scopedstorage}

`public sealed class ScopedStorage`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ScopedStorage(IStorage inner, string prefix)` | — |
| Method | `ScopedStorage Scope(string scope)` | — |
| Method | `Task CreateDirectoryAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task DeleteAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IReadOnlyList<string>> ListFilesAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken)` | Inherited documentation. |

## `GFramework.Game.UI` {#ns-gframework-game-ui}

### `CollectionFilterPaginator` {#type-gframework-game-ui-collectionfilterpaginator}

`public static class CollectionFilterPaginator`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `int CalculateTotalPages(int itemCount, int pageSize)` | — |
| Method | `int ClampPageIndex(int pageIndex, int totalPages)` | — |

### `CollectionFilterPaginator<T>` {#type-gframework-game-ui-collectionfilterpaginator-1}

`public sealed class CollectionFilterPaginator<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CollectionFilterPaginator(int pageSize)` | — |
| Property | `bool HasNextPage { get; }` | — |
| Property | `bool HasPreviousPage { get; }` | — |
| Property | `bool IsEmpty { get; }` | — |
| Property | `int CurrentPage { get; }` | — |
| Property | `int CurrentPageNumber { get; }` | — |
| Property | `int FilteredCount { get; }` | — |
| Property | `int PageSize { get; }` | — |
| Property | `int TotalItems { get; }` | — |
| Property | `int TotalPages { get; }` | — |
| Property | `IReadOnlyList<T> CurrentPageItems { get; }` | — |
| Property | `IReadOnlyList<T> FilteredItems { get; }` | — |
| Method | `bool FirstPage()` | — |
| Method | `bool GoToPage(int pageIndex)` | — |
| Method | `bool LastPage()` | — |
| Method | `bool NextPage()` | — |
| Method | `bool PreviousPage()` | — |
| Method | `IReadOnlyList<T> GetCurrentPageSlice()` | — |
| Method | `void ClearFilter(bool resetToFirstPage)` | — |
| Method | `void CopyCurrentPageTo(IList<T> destination)` | — |
| Method | `void Refresh()` | — |
| Method | `void SetFilter(Func<T, bool>? predicate, bool resetToFirstPage)` | — |
| Method | `void SetPageSize(int pageSize)` | — |
| Method | `void SetSource(IEnumerable<T> items)` | — |
| Event | `event EventHandler? Changed` | — |

### `DockedCardAnchor` {#type-gframework-game-ui-dockedcardanchor}

`public enum DockedCardAnchor`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `AnchorTarget` | — |
| Field | `BottomCenter` | — |
| Field | `BottomLeft` | — |
| Field | `BottomRight` | — |
| Field | `MiddleLeft` | — |
| Field | `MiddleRight` | — |
| Field | `TopCenter` | — |
| Field | `TopLeft` | — |
| Field | `TopRight` | — |

### `DockedCardLayoutRequest` {#type-gframework-game-ui-dockedcardlayoutrequest}

`public sealed class DockedCardLayoutRequest`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DockedCardLayoutRequest(UiLayoutSize CardSize, UiLayoutRect ViewportRect)` | — |
| Property | `bool ClampSizeToViewport { get; init; }` | — |
| Property | `DockedCardAnchor Anchor { get; init; }` | — |
| Property | `float ObstacleGap { get; init; }` | — |
| Property | `IReadOnlyList<UiLayoutRect>? AvoidRects { get; init; }` | — |
| Property | `UiLayoutInsets SafeInsets { get; init; }` | — |
| Property | `UiLayoutRect ViewportRect { get; init; }` | — |
| Property | `UiLayoutRect? TargetRect { get; init; }` | — |
| Property | `UiLayoutSize CardSize { get; init; }` | — |

### `DockedCardLayoutResult` {#type-gframework-game-ui-dockedcardlayoutresult}

`public readonly struct DockedCardLayoutResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DockedCardLayoutResult(UiLayoutRect Rect, float OverlapArea, bool WasShifted)` | — |
| Property | `bool WasShifted { get; init; }` | — |
| Property | `float OverlapArea { get; init; }` | — |
| Property | `UiLayoutRect Rect { get; init; }` | — |

### `DockedCardLayoutSolver` {#type-gframework-game-ui-dockedcardlayoutsolver}

`public static class DockedCardLayoutSolver`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `DockedCardLayoutResult Solve(DockedCardLayoutRequest request)` | — |

### `UiLayoutInsets` {#type-gframework-game-ui-uilayoutinsets}

`public readonly struct UiLayoutInsets`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiLayoutInsets(float Left, float Top, float Right, float Bottom)` | — |
| Property | `float Bottom { get; init; }` | — |
| Property | `float Left { get; init; }` | — |
| Property | `float Right { get; init; }` | — |
| Property | `float Top { get; init; }` | — |
| Method | `UiLayoutInsets Uniform(float margin)` | — |

### `UiLayoutRect` {#type-gframework-game-ui-uilayoutrect}

`public readonly struct UiLayoutRect`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiLayoutRect(float X, float Y, float Width, float Height)` | — |
| Property | `bool IsEmpty { get; }` | — |
| Property | `float Bottom { get; }` | — |
| Property | `float Height { get; init; }` | — |
| Property | `float Right { get; }` | — |
| Property | `float Width { get; init; }` | — |
| Property | `float X { get; init; }` | — |
| Property | `float Y { get; init; }` | — |
| Method | `bool Intersects(UiLayoutRect other)` | — |
| Method | `float IntersectionArea(UiLayoutRect other)` | — |

### `UiLayoutSize` {#type-gframework-game-ui-uilayoutsize}

`public readonly struct UiLayoutSize`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiLayoutSize(float Width, float Height)` | — |
| Property | `float Height { get; init; }` | — |
| Property | `float Width { get; init; }` | — |

### `UiListAddEntry<TKey>` {#type-gframework-game-ui-uilistaddentry-1}

`public readonly struct UiListAddEntry<TKey>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiListAddEntry(TKey Key, int NewIndex)` | — |
| Property | `int NewIndex { get; init; }` | — |
| Property | `TKey Key { get; init; }` | — |

### `UiListDiffPlan<TKey>` {#type-gframework-game-ui-uilistdiffplan-1}

`public sealed class UiListDiffPlan<TKey>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool HasChanges { get; }` | — |
| Property | `bool OrderChanged { get; }` | — |
| Property | `IReadOnlyList<TKey> TargetOrder { get; }` | — |
| Property | `IReadOnlyList<UiListAddEntry<TKey>> Added { get; }` | — |
| Property | `IReadOnlyList<UiListMoveEntry<TKey>> Reordered { get; }` | — |
| Property | `IReadOnlyList<UiListRemoveEntry<TKey>> Removed { get; }` | — |
| Property | `IReadOnlyList<UiListReuseEntry<TKey>> Reused { get; }` | — |

### `UiListDiffPlanner` {#type-gframework-game-ui-uilistdiffplanner}

`public static class UiListDiffPlanner`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `UiListDiffPlan<TKey> Plan<TKey>(IReadOnlyList<TKey> previousKeys, IReadOnlyList<TKey> nextKeys, IEqualityComparer<TKey>? comparer)` | — |

### `UiListDiffPlanner<TKey>` {#type-gframework-game-ui-uilistdiffplanner-1}

`public sealed class UiListDiffPlanner<TKey>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiListDiffPlanner(IEqualityComparer<TKey>? comparer)` | — |
| Property | `IEqualityComparer<TKey> Comparer { get; }` | — |
| Method | `UiListDiffPlan<TKey> Plan(IReadOnlyList<TKey> previousKeys, IReadOnlyList<TKey> nextKeys)` | — |

### `UiListMoveEntry<TKey>` {#type-gframework-game-ui-uilistmoveentry-1}

`public readonly struct UiListMoveEntry<TKey>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiListMoveEntry(TKey Key, int FromIndex, int ToIndex)` | — |
| Property | `int FromIndex { get; init; }` | — |
| Property | `int ToIndex { get; init; }` | — |
| Property | `TKey Key { get; init; }` | — |

### `UiListRemoveEntry<TKey>` {#type-gframework-game-ui-uilistremoveentry-1}

`public readonly struct UiListRemoveEntry<TKey>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiListRemoveEntry(TKey Key, int PreviousIndex)` | — |
| Property | `int PreviousIndex { get; init; }` | — |
| Property | `TKey Key { get; init; }` | — |

### `UiListReuseEntry<TKey>` {#type-gframework-game-ui-uilistreuseentry-1}

`public readonly struct UiListReuseEntry<TKey>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiListReuseEntry(TKey Key, int PreviousIndex, int NewIndex)` | — |
| Property | `int NewIndex { get; init; }` | — |
| Property | `int PreviousIndex { get; init; }` | — |
| Property | `TKey Key { get; init; }` | — |

### `UiRegistry` {#type-gframework-game-ui-uiregistry}

`public sealed class UiRegistry`

Registers typed view factories at the composition root. A service takes a stable copy, so later registrations cannot change an existing host. Factories must reclaim native objects if they fail before returning a view lease.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiRegistry()` | — |
| Method | `UiRegistry Register(UiRoute route, Func<UiViewContext, CancellationToken, Task<IUiView>> factory)` | Registers a page or window that opens without caller arguments. Returns: This registry for composition. |
| Method | `UiRegistry Register<TArgs, TResult>(UiDialogRoute<TArgs, TResult> route, Func<TArgs, UiDialogContext<TResult>, CancellationToken, Task<IUiView>> factory)` | Registers a dialog whose view submits a typed result through its explicit context. Returns: This registry for composition. |
| Method | `UiRegistry Register<TArgs>(UiRoute<TArgs> route, Func<TArgs, UiViewContext, CancellationToken, Task<IUiView>> factory)` | Registers a page or window with typed arguments and an instance-specific close context. Returns: This registry for composition. |
| Method | `UiRegistry Register<TResult>(UiDialogRoute<TResult> route, Func<UiDialogContext<TResult>, CancellationToken, Task<IUiView>> factory)` | Registers a parameterless dialog whose view submits a typed result through its explicit context. Returns: This registry for composition. |
| Method | `UiRegistry RegisterRetained(UiRoute route, Func<UiViewContext, CancellationToken, Task<IUiView>> factory, Func<IUiView, UiViewContext, CancellationToken, Task>? onRebind, Func<CancellationToken, ValueTask>? onDisposeUnused, Func<CancellationToken, ValueTask>? onDisposeOnStop)` | Registers a parameterless retained page or window whose single view instance is hidden on close and reused on subsequent opens. Returns: This registry for composition. |
| Method | `UiRegistry RegisterRetained<TArgs>(UiRoute<TArgs> route, Func<TArgs, UiViewContext, CancellationToken, Task<IUiView>> factory, Func<IUiView, TArgs, UiViewContext, CancellationToken, Task>? onRebind, Func<CancellationToken, ValueTask>? onDisposeUnused, Func<CancellationToken, ValueTask>? onDisposeOnStop)` | Registers a retained page or window whose single view instance is hidden on close and reused on subsequent opens, forcing `UiRouteOptions.RetainInstance` to `true` and `UiRouteOptions.AllowMultiple` to `false` in the stored route policy. Returns: This registry for composition. |

### `UiService` {#type-gframework-game-ui-uiservice}

`public sealed class UiService`

Standalone UI runtime with explicit factories, host, dispatcher and optional pause manager. The runtime owns view leases until close/stop; the host owns native mounting and focus. A task chain orders all mutations, including dialog completion, while waiting for a user's dialog result never holds that chain.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiService(UiRegistry routes, IUiHost host, IGameDispatcher dispatcher, IPauseStackManager? pause, ILogger<UiService>? logger, IEnumerable<IUiGuard>? guards)` | Creates an independent UI host. Dependencies are externally owned; view leases are service-owned. |
| Property | `UiSnapshot Snapshot { get; }` | Inherited documentation. |
| Method | `bool IsOpen(string routeKey)` | Inherited documentation. |
| Method | `Task StopAsync()` | Inherited documentation. |
| Method | `Task<bool> DispatchActionAsync(UiInputAction action, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<DialogResult<TResult>> ShowDialogAsync<TArgs, TResult>(UiDialogRoute<TArgs, TResult> route, TArgs args, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IAsyncDisposable> MountExternalViewAsync(IUiView view, string routeKey, UiRouteOptions? options, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IAsyncDisposable> MountExternalViewAsync(IUiView view, UiRouteOptions? options, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<UiOperationResult> BackAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<UiOperationResult> ClearAsync(bool includePersistentOverlays, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<UiOperationResult> ClearAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<UiOperationResult> CloseAsync(UiInstanceHandle handle, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<UiOperationResult> CloseByRouteKeyAsync(string routeKey, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<UiOperationResult> PushAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<UiOperationResult> ReplaceAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<UiOperationResult> ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<UiOperationResult> ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args, UiOpenOptions? openOptions, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `ValueTask DisposeAsync()` | Inherited documentation. |
| Event | `event Action<UiStackSnapshot>? SnapshotChanged` | Inherited documentation. |
