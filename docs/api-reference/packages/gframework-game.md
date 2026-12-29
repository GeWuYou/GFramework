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
| Target Frameworks | `net8.0;net9.0;net10.0` |
| Namespaces | 14 |
| Documented Types | 86 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-game) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Game.Config`](#ns-gframework-game-config) | 2 |
| [`GFramework.Game.Content`](#ns-gframework-game-content) | 11 |
| [`GFramework.Game.Data`](#ns-gframework-game-data) | 35 |
| [`GFramework.Game.Extensions`](#ns-gframework-game-extensions) | 1 |
| [`GFramework.Game.Input`](#ns-gframework-game-input) | 5 |
| [`GFramework.Game.Modding`](#ns-gframework-game-modding) | 4 |
| [`GFramework.Game.Runtime`](#ns-gframework-game-runtime) | 4 |
| [`GFramework.Game.Scene`](#ns-gframework-game-scene) | 4 |
| [`GFramework.Game.Scene.Handler`](#ns-gframework-game-scene-handler) | 2 |
| [`GFramework.Game.Serializer`](#ns-gframework-game-serializer) | 1 |
| [`GFramework.Game.Setting`](#ns-gframework-game-setting) | 3 |
| [`GFramework.Game.Setting.Events`](#ns-gframework-game-setting-events) | 7 |
| [`GFramework.Game.Storage`](#ns-gframework-game-storage) | 5 |
| [`GFramework.Game.UI`](#ns-gframework-game-ui) | 2 |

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

### `AutoSaveDebounceOptions` {#type-gframework-game-data-autosavedebounceoptions}

`public sealed class AutoSaveDebounceOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AutoSaveDebounceOptions(double IdleSeconds, double MinIntervalSeconds, double MaxDirtyAgeSeconds)` | — |
| Property | `double IdleSeconds { get; init; }` | — |
| Property | `double MaxDirtyAgeSeconds { get; init; }` | — |
| Property | `double MinIntervalSeconds { get; init; }` | — |
| Method | `void Validate(string paramName)` | — |

### `ContentSaveIssue` {#type-gframework-game-data-contentsaveissue}

`public sealed class ContentSaveIssue`

Provides a structured difference suitable for a game's load/recovery dialog.

> Creates one content difference.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentSaveIssue(ContentSaveIssueKind kind, string detail, bool blocking, string? packId, ContentReference? reference)` | Provides a structured difference suitable for a game's load/recovery dialog. |
| Property | `bool Blocking { get; }` | Gets whether the game must use explicit recovery/import before loading. |
| Property | `ContentReference? Reference { get; }` | Gets the unresolved content reference. |
| Property | `ContentSaveIssueKind Kind { get; }` | Gets the stable difference category. |
| Property | `string Detail { get; }` | Gets the explanation for logs or a load dialog. |
| Property | `string? PackId { get; }` | Gets the affected package identifier. |

### `ContentSaveIssueKind` {#type-gframework-game-data-contentsaveissuekind}

`public enum ContentSaveIssueKind`

Identifies a content difference between a save and the running content session.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `AdditionalPack` | A new package is enabled; this is advisory. |
| Field | `IncompatiblePack` | A package version or fingerprint is not declared compatible. |
| Field | `LoadOrderChanged` | The order of retained packages changed; this is advisory. |
| Field | `MissingContent` | A stored content reference no longer resolves. |
| Field | `MissingMetadata` | The envelope lacks content metadata and requires an explicit game-owned recovery decision. |
| Field | `MissingPack` | A previously used package is no longer enabled. |

### `ContentSaveOptions` {#type-gframework-game-data-contentsaveoptions}

`public sealed class ContentSaveOptions`

Game-owned content policy operating on current-schema documents before CLR DTO conversion. Preparation callbacks must be pure: no world mutation, file writes, or calls to unavailable mod code are permitted.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentSaveOptions()` | — |
| Property | `Func<ContentCatalog> CurrentCatalog { get; init; }` | Gets the game's immutable active content session. |
| Property | `Func<ContentPackStamp, ContentPackStamp, bool>? IsPackCompatible { get; init; }` | Gets a compatibility override; otherwise exact stamps or declared old-version ranges apply. |
| Property | `Func<SaveDocument, ContentSaveReport, CancellationToken, Task<SaveDocument>>? RecoverAsync { get; init; }` | Gets a pure recovery transformation; absent means blocking differences cannot be repaired. |
| Property | `Func<SaveDocument, IEnumerable<ContentReference>> EnumerateReferences { get; init; }` | Gets every content reference across current-schema game and mod blocks. |

### `ContentSaveReport` {#type-gframework-game-data-contentsavereport}

`public sealed class ContentSaveReport`

Read-only source content differences supplied to pure document recovery during preparation. This report does not authorize writes; confirmation applies to the complete immutable prepared candidate.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool HasChanges { get; }` | Gets whether any blocking or advisory differences were found. |
| Property | `bool RequiresRecovery { get; }` | Gets whether ordinary loading is blocked. |
| Property | `ContentSnapshot CurrentContent { get; }` | Gets the active content session used during preparation. |
| Property | `ContentSnapshot? SavedContent { get; }` | Gets the save's previous content metadata. |
| Property | `int Slot { get; }` | Gets the inspected slot. |
| Property | `IReadOnlyList<ContentSaveIssue> Issues { get; }` | Gets all blocking and advisory differences in deterministic order. |
| Property | `string SourceFingerprint { get; }` | Gets the exact original serialized-file hash for source diagnostics. |

### `DataLocation` {#type-gframework-game-data-datalocation}

`public sealed class DataLocation`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DataLocation(string key, StorageKinds kinds, string? namespace, IReadOnlyDictionary<string, string>? metadata)` | — |
| Property | `IReadOnlyDictionary<string, string>? Metadata { get; }` | Inherited documentation. |
| Property | `StorageKinds Kinds { get; }` | Inherited documentation. |
| Property | `string Key { get; }` | Inherited documentation. |
| Property | `string? Namespace { get; }` | Inherited documentation. |

### `DataRepository` {#type-gframework-game-data-datarepository}

`public class DataRepository`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DataRepository(IStorage storage, DataRepositoryOptions? options, Action<object>? publishEvent, ILogger? observerLogger)` | — |
| Method | `DataRepository RegisterDataType<T>()` | Registers an exact runtime data type for heterogeneous batches using a compiled generic writer. Returns: This repository for composition-time chaining. |
| Method | `Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken)` | — |
| Method | `Task SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>> dataList, CancellationToken cancellationToken)` | — |
| Method | `Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken)` | — |
| Method | `Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken)` | — |
| Method | `Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken)` | — |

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
| Method | `IServiceCollection AddDocumentStorage<TStorage>(IServiceCollection services, TStorage storage)` | — |

### `GuardedDocumentSlot<T>` {#type-gframework-game-data-guardeddocumentslot-1}

`public sealed class GuardedDocumentSlot<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GuardedDocumentSlot(IStorage storage, string key, Func<T, string> serialize, Func<string, DocumentParseResult<T>> parse, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride)` | — |
| Constructor | `GuardedDocumentSlot(IStorageBackup backup, string key, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride, SaveMigrationGraph? migrationGraph)` | — |
| Constructor | `GuardedDocumentSlot(VersionedDocumentStore<T> store)` | — |
| Property | `bool AllowLossyAutoMigration { get; set; }` | — |
| Property | `bool OffloadSerialization { get; set; }` | — |
| Property | `DocumentLoadResult<T>? Observed { get; }` | Inherited documentation. |
| Property | `DocumentLoadStatus Status { get; }` | Inherited documentation. |
| Property | `int? TargetVersion { get; set; }` | — |
| Property | `SaveMigrationGraph? MigrationGraph { get; set; }` | — |
| Property | `string VersionPropertyName { get; set; }` | — |
| Property | `T? Value { get; }` | Inherited documentation. |
| Method | `Task<DocumentDeleteResult> DeleteObservedAsync(bool confirmRecovery, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<DocumentSaveResult> SaveAsync(T data, bool confirmRecovery, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `void Dispose()` | Inherited documentation. |

### `GuardedSaveLoadSnapshot<TProfile, TCheckpoint>` {#type-gframework-game-data-guardedsaveloadsnapshot-2}

`public readonly struct GuardedSaveLoadSnapshot<TProfile, TCheckpoint>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GuardedSaveLoadSnapshot(DocumentLoadResult<TProfile> Profile, DocumentLoadResult<TCheckpoint> Checkpoint)` | — |
| Property | `DocumentLoadResult<TCheckpoint> Checkpoint { get; init; }` | — |
| Property | `DocumentLoadResult<TProfile> Profile { get; init; }` | — |

### `GuardedSaveWorkflow<TProfile, TCheckpoint>` {#type-gframework-game-data-guardedsaveworkflow-2}

`public sealed class GuardedSaveWorkflow<TProfile, TCheckpoint>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GuardedSaveWorkflow(GuardedDocumentSlot<TProfile> profileSlot, GuardedDocumentSlot<TCheckpoint> checkpointSlot, bool ownsSlots)` | — |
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
| Property | `GuardedDocumentSlot<TCheckpoint> CheckpointSlot { get; }` | — |
| Property | `GuardedDocumentSlot<TProfile> ProfileSlot { get; }` | — |
| Property | `IGuardedDocumentSlot<TCheckpoint> CheckpointDocumentSlot { get; }` | — |
| Property | `IGuardedDocumentSlot<TProfile> ProfileDocumentSlot { get; }` | — |
| Property | `long CheckpointGeneration { get; }` | — |
| Property | `long LastFlushedAutoSaveRevision { get; }` | — |
| Property | `Task PendingAutoSaveTask { get; }` | — |
| Property | `TCheckpoint? Checkpoint { get; }` | — |
| Property | `TProfile? Profile { get; }` | — |
| Method | `bool ShouldFlushAutoSave(double deltaSeconds)` | — |
| Method | `bool TryEnqueueAutoSave(TCheckpoint checkpoint, long revision, out Task autoSaveTask, bool highPriority, Action<DocumentSaveResult>? onCompleted)` | — |
| Method | `bool TryFlushAutoSaveImmediate(Func<TCheckpoint> snapshotFactory, out Task autoSaveTask, long? revision, Action<DocumentSaveResult>? onCompleted)` | — |
| Method | `bool TryStepAutoSave(double deltaSeconds, Func<TCheckpoint> snapshotFactory, out Task autoSaveTask, Action<DocumentSaveResult>? onCompleted)` | — |
| Method | `Task EnqueueAutoSave(TCheckpoint checkpoint, Action<DocumentSaveResult>? onCompleted)` | — |
| Method | `Task<DocumentDeleteResult> ClearCheckpointAsync(bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentDeleteResult> RetryPendingCheckpointCleanupAsync(bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentSaveResult> SaveCheckpointAsync(TCheckpoint checkpoint, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentSaveResult> SaveProfileAsync(TProfile profile, bool confirmRecovery, CancellationToken cancellationToken)` | — |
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

Encodes the stable save envelope as UTF-8 JSON using `Text.Json`. Duplicate property names, trailing tokens, and depths beyond 64 are rejected; no file-controlled CLR type activation is used. Unknown payload fields survive conversion.

> For trimmed and NativeAOT builds, construct this codec with a source-generated `JsonSerializerContext` (via `JsonSaveDocumentCodec(IJsonTypeInfoResolver)` or `JsonSaveDocumentCodec.Create(IJsonTypeInfoResolver)`) or a `JsonSerializerOptions` configured with `JsonSerializerOptions.TypeInfoResolver` so payload DTO serialization never falls back to reflection.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `JsonSaveDocumentCodec()` | Creates a codec using default `Text.Json` payload options. |
| Constructor | `JsonSaveDocumentCodec(IJsonTypeInfoResolver typeInfoResolver)` | Creates a NativeAOT- and trim-safe codec backed by an explicit `IJsonTypeInfoResolver` such as a source-generated `JsonSerializerContext`. |
| Constructor | `JsonSaveDocumentCodec(JsonSerializerOptions options)` | Creates a codec using caller-supplied `JsonSerializerOptions` for payload DTO conversion. |
| Property | `JsonSerializerOptions PayloadOptions { get; }` | Gets the `JsonSerializerOptions` used for payload DTO conversion. |
| Method | `JsonObject SerializeData<T>(T data)` | Inherited documentation. |
| Method | `JsonSaveDocumentCodec Create(IJsonTypeInfoResolver typeInfoResolver)` | Creates a NativeAOT- and trim-safe codec backed by the specified `IJsonTypeInfoResolver` or `JsonSerializerContext`. Returns: A configured `JsonSaveDocumentCodec` instance. |
| Method | `JsonSaveDocumentCodec Create(JsonSerializerOptions options)` | Creates a codec backed by the specified `JsonSerializerOptions`. Returns: A configured `JsonSaveDocumentCodec` instance. |
| Method | `SaveDocument Decode(StorageSnapshot snapshot)` | Inherited documentation. |
| Method | `StorageSnapshot Encode(SaveDocument document)` | Inherited documentation. |
| Method | `T DeserializeData<T>(JsonObject data)` | Inherited documentation. |

### `ModSavePolicy` {#type-gframework-game-data-modsavepolicy}

`public sealed class ModSavePolicy`

Declares one active mod's independent data schema and pure conversion graph.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ModSavePolicy(string modId, int currentVersion, SaveMigrationGraph? migrations)` | Creates an active mod policy. |
| Property | `int CurrentVersion { get; }` | Gets the current schema version. |
| Property | `IReadOnlyList<int>? VersionPath { get; init; }` | Gets an optional complete version path to resolve equal shortest routes. |
| Property | `SaveMigrationGraph Migrations { get; }` | Gets the owner's immutable conversion graph. |
| Property | `string ModId { get; }` | Gets the owning mod ID. |

### `ModSaveScope` {#type-gframework-game-data-modsavescope}

`public sealed class ModSaveScope`

A mod-bound state capability; the game must expose only the matching handle to each mod.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `T? Read<T>()` | Reads an independent current-schema state DTO. Returns: Stored data or null when absent. |
| Method | `void Write<T>(T data)` | Writes a draft without persisting the enclosing save. |

### `ModSaveSession` {#type-gframework-game-data-modsavesession}

`public sealed class ModSaveSession`

Game-owned complete mod snapshot for one run. A loaded session retains that run's unavailable owners; a new session starts empty. A scoped handle can only address its assigned mod namespace. Use on the game's owning thread; persistence takes a deep snapshot and never stores runtime mod objects.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ModSaveScope ForMod(string modId)` | Returns a capability bound to one active mod; callers cannot choose another namespace on that handle. Returns: A scoped data handle. |

### `PreparedSave<TSaveData>` {#type-gframework-game-data-preparedsave-1}

`public sealed class PreparedSave<TSaveData>`

Immutable approval candidate. Public DTO/document/session access returns independent copies; commit uses the private encoded candidate, never a caller-mutated object. Preparing never persists or activates gameplay.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool RequiresCommit { get; }` | Gets whether transformed or updated metadata must be explicitly committed before ordinary loading. |
| Property | `bool RequiresConfirmation { get; }` | Gets whether downgrade, lossy conversion or content repair needs an explicit player decision. |
| Property | `ContentSnapshot? SavedContent { get; }` | Gets the original package stamps for displaying source versions without exposing raw source bytes. |
| Property | `int Slot { get; }` | Gets the inspected slot. |
| Property | `IReadOnlyList<ContentSaveIssue> Issues { get; }` | Gets structured original content differences. |
| Property | `IReadOnlyList<SaveMigrationStep> MigrationPath { get; }` | Gets selected game and mod conversion steps in execution order. |
| Property | `ModSaveSession ModState { get; }` | Gets an independent mod draft, including opaque data from unavailable mods. |
| Property | `SaveDocument Document { get; }` | Gets an independent document for inspection. |
| Property | `string SourceFingerprint { get; }` | Gets the exact source file identity. |
| Property | `TSaveData Data { get; }` | Gets a fresh current DTO; editing it does not change the approved candidate. |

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
| Constructor | `SaveCatalogStore(IStorage storage, string catalogKey, Func<IReadOnlyList<TEntry>, string> serializeCatalog, Func<string, DocumentParseResult<List<TEntry>>> parseCatalog, Func<TEntry, string> getSlotId, Func<TEntry, string> getPayloadKey, Func<TPayload, string> serializePayload, Func<string, DocumentParseResult<TPayload>> parsePayload, ILogger? logger)` | — |
| Property | `bool OffloadSerialization { get; set; }` | — |
| Property | `DocumentLoadStatus CatalogStatus { get; }` | — |
| Property | `IReadOnlyList<TEntry> Entries { get; }` | — |
| Method | `Task<bool> DeleteSlotAsync(string slotId, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<bool> SaveSlotAsync(TEntry entry, TPayload payload, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentLoadStatus> LoadCatalogAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<IReadOnlyDictionary<string, SaveCatalogSlotStatus>> InspectAllSlotsAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<SaveCatalogSlotLoadResult<TEntry, TPayload>> LoadSlotAsync(string slotId, CancellationToken cancellationToken)` | — |
| Method | `TEntry? FindEntry(string slotId)` | — |
| Method | `void Dispose()` | Inherited documentation. |

### `SaveCommitResult<TSaveData>` {#type-gframework-game-data-savecommitresult-1}

`public sealed class SaveCommitResult<TSaveData>`

A committed current save and the lossless original backup location.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `string BackupKey { get; }` | Gets the slot-relative backup key. |
| Property | `TSaveData Data { get; }` | Gets a fresh game DTO decoded from the approved candidate. |

### `SaveConfiguration` {#type-gframework-game-data-saveconfiguration}

`public sealed class SaveConfiguration`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveConfiguration()` | — |
| Property | `string SaveFileName { get; init; }` | — |
| Property | `string SaveRoot { get; init; }` | — |
| Property | `string SaveSlotPrefix { get; init; }` | — |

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
| Method | `IReadOnlyList<SaveMigrationStep> Plan(int fromVersion, int toVersion, IReadOnlyList<int>? versionPath)` | Plans a deterministic monotonic conversion without running any callbacks. Returns: Immutable selected conversion edges. |

### `SaveMigrationStep` {#type-gframework-game-data-savemigrationstep}

`public sealed class SaveMigrationStep`

One explicitly implemented schema edge. The callback is a pure document transformation: it must not persist data, mutate a live game, or depend on unavailable mod code. Opposite edges are registered separately.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveMigrationStep(int fromVersion, int toVersion, string description, Func<SaveDataBlock, CancellationToken, Task<SaveDataBlock>> convertAsync, bool isLossy)` | Creates a forward or backward conversion edge. |
| Property | `bool IsLossy { get; }` | Gets whether this conversion can discard information. |
| Property | `int FromVersion { get; }` | Gets the source schema version. |
| Property | `int ToVersion { get; }` | Gets the destination schema version. |
| Property | `string Description { get; }` | Gets the explanation displayed in preparation results. |

### `SavePreparationRequiredException<TSaveData>` {#type-gframework-game-data-savepreparationrequiredexception-1}

`public sealed class SavePreparationRequiredException<TSaveData>`

Stops ordinary load when explicit preparation/commit is required; the file remains unchanged.

> Creates a load decision carrying the immutable prepared candidate.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SavePreparationRequiredException(PreparedSave<TSaveData> prepared)` | Stops ordinary load when explicit preparation/commit is required; the file remains unchanged. |
| Property | `PreparedSave<TSaveData> Prepared { get; }` | Gets the prepared load decision. |

### `SaveRepository<TSaveData>` {#type-gframework-game-data-saverepository-1}

`public sealed class SaveRepository<TSaveData>`

Envelope-level content checks, independent of current game DTO construction.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveRepository(IStorage storage, SaveConfiguration configuration, SaveRepositoryOptions<TSaveData> options)` | Creates an explicitly configured document repository; storage must support lossless atomic snapshots. |
| Method | `ModSaveSession CreateModState()` | Creates a new run's empty mod snapshot, independent of any existing slot or prior run. Returns: A game-owned draft for a new session. |
| Method | `Task DeleteAsync(int slot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task SaveAsync(int slot, TSaveData data, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task SaveDocumentAsync(int slot, TSaveData data, ModSaveSession modState, CancellationToken cancellationToken)` | Atomically writes game state and an explicitly captured mod draft together. Returns: Completion after the whole document is committed. |
| Method | `Task<bool> ExistsAsync(int slot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IReadOnlyList<int>> ListSlotsAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<PreparedSave<TSaveData>> PrepareLoadAsync(int slot, CancellationToken cancellationToken)` | Prepares a complete private document without writes or live-world mutation. Conversion and recovery hooks must be pure. Only the successfully transformed document is deserialized as the current game DTO. Returns: An immutable candidate; display its losses before explicitly committing it. |
| Method | `Task<PreparedSave<TSaveData>> PrepareLoadAsync(int slot, IReadOnlyList<int> versionPath, CancellationToken cancellationToken)` | Prepares using an explicitly selected complete game-version route. Returns: An immutable candidate. |
| Method | `Task<SaveCommitResult<TSaveData>> CommitPreparedAsync(int slot, PreparedSave<TSaveData> prepared, CancellationToken cancellationToken)` | Commits exactly the candidate shown to and accepted by the caller. The caller must obtain explicit confirmation when RequiresConfirmation is true. No callbacks are rerun and no mutable public DTO is trusted. Returns: The committed DTO and original backup location. |
| Method | `Task<string?> RestoreBackupAsync(int slot, string backupKey, CancellationToken cancellationToken)` | Restores exact bytes while first preserving the currently occupied slot in a separate backup. Returns: The displaced file's backup key, or null for an originally empty slot. |
| Method | `Task<TSaveData> LoadAsync(int slot, CancellationToken cancellationToken)` | Inherited documentation. |

### `SaveRepositoryOptions<TSaveData>` {#type-gframework-game-data-saverepositoryoptions-1}

`public sealed class SaveRepositoryOptions<TSaveData>`

Explicit immutable-at-composition save policy. No version is inferred by constructing a DTO.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveRepositoryOptions()` | — |
| Property | `Action<TSaveData>? Validate { get; init; }` | Gets current-DTO business validation performed before any write or game activation. |
| Property | `ContentSaveOptions? Content { get; init; }` | Gets optional immutable startup content policy. |
| Property | `int CurrentVersion { get; init; }` | Gets the schema accepted by the current game. |
| Property | `IReadOnlyList<ModSavePolicy> ModPolicies { get; init; }` | Gets active mod schema policies; missing owners' blocks are preserved without executing their code. |
| Property | `ISaveDocumentCodec Codec { get; init; }` | Gets the outer document codec and plain DTO converter. |
| Property | `SaveMigrationGraph Migrations { get; init; }` | Gets separately declared upward and downward game transformations. |
| Property | `string GameId { get; init; }` | Gets the owning game's stable identity. |

### `UnifiedSettingsDataRepository` {#type-gframework-game-data-unifiedsettingsdatarepository}

`public class UnifiedSettingsDataRepository`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UnifiedSettingsDataRepository(IStorage storage, IRuntimeTypeSerializer serializer, DataRepositoryOptions? options, string fileName, Action<object>? publishEvent, ILogger? observerLogger)` | — |
| Property | `bool IsReadOnlyLatched { get; }` | — |
| Property | `Exception? LastLoadFailure { get; }` | — |
| Method | `string GetUnifiedKey()` | — |
| Method | `Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken)` | — |
| Method | `Task SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>> dataList, CancellationToken cancellationToken)` | — |
| Method | `Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken)` | — |
| Method | `Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken)` | — |
| Method | `Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken)` | — |
| Method | `void ClearReadOnlyLatch(bool reloadFromStorage)` | — |
| Method | `void Dispose()` | — |
| Method | `void Dispose(bool disposing)` | — |
| Method | `void RegisterDataType(IDataLocation location, Type type)` | — |

### `VersionedDocumentStore` {#type-gframework-game-data-versioneddocumentstore}

`public static class VersionedDocumentStore`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `VersionedDocumentStore<T> CreateFromBackup<T>(IStorageBackup backup, string key, Func<T, string> serialize, Func<string, DocumentParseResult<T>> parse, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride, SaveMigrationGraph? migrationGraph)` | — |
| Method | `VersionedDocumentStore<T> CreateUtf8<T>(IStorage storage, string key, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride, SaveMigrationGraph? migrationGraph)` | — |

### `VersionedDocumentStore<T>` {#type-gframework-game-data-versioneddocumentstore-1}

`public sealed class VersionedDocumentStore<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `VersionedDocumentStore(IStorage storage, string key, Func<T, string> serialize, Func<string, DocumentParseResult<T>> parse, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride)` | — |
| Constructor | `VersionedDocumentStore(IStorageBackup backup, string key, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride, SaveMigrationGraph? migrationGraph)` | — |
| Property | `bool AllowLossyAutoMigration { get; set; }` | — |
| Property | `bool OffloadSerialization { get; set; }` | — |
| Property | `int? TargetVersion { get; set; }` | — |
| Property | `SaveMigrationGraph? MigrationGraph { get; set; }` | — |
| Property | `string VersionPropertyName { get; set; }` | — |
| Method | `Task<DocumentDeleteResult> DeleteAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentDeleteResult> DeleteGuardedAsync(DocumentLoadResult<T> original, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentSaveResult> SaveAsync(T value, string? expectedFingerprint, CancellationToken cancellationToken)` | — |
| Method | `Task<DocumentSaveResult> SaveGuardedAsync(T value, DocumentLoadResult<T> original, bool confirmRecovery, CancellationToken cancellationToken)` | — |
| Method | `void Dispose()` | Inherited documentation. |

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
| Method | `InputRebindResult TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | — |
| Method | `IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()` | — |
| Method | `void ResetAction(string actionName)` | — |
| Method | `void ResetAll()` | — |
| Method | `void Rollback()` | — |

### `InputBindingStore` {#type-gframework-game-input-inputbindingstore}

`public sealed class InputBindingStore`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputBindingStore(InputBindingSnapshot defaultSnapshot)` | — |
| Constructor | `InputBindingStore(InputBindingSnapshot defaultSnapshot, InputRebindOptions? options)` | — |
| Method | `InputActionBinding GetBindings(string actionName)` | Inherited documentation. |
| Method | `InputBindingDraft CreateDraft()` | — |
| Method | `InputBindingSnapshot ExportSnapshot()` | Inherited documentation. |
| Method | `InputRebindResult TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | Inherited documentation. |
| Method | `IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()` | Inherited documentation. |
| Method | `void ApplyDraft(InputBindingDraft draft)` | — |
| Method | `void ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides)` | Inherited documentation. |
| Method | `void ImportSnapshot(InputBindingSnapshot snapshot)` | Inherited documentation. |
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

## `GFramework.Game.Modding` {#ns-gframework-game-modding}

### `CodeModAdmission` {#type-gframework-game-modding-codemodadmission}

`public sealed class CodeModAdmission`

Opaque proof that a particular content plan's code packages were approved and loaded by a live host.

### `GameModException` {#type-gframework-game-modding-gamemodexception}

`public sealed class GameModException`

Identifies the exact mod and lifecycle phase that failed without hiding its original exception.

> Creates a package-local lifecycle failure.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameModException(string packId, string phase, Exception innerException)` | Identifies the exact mod and lifecycle phase that failed without hiding its original exception. |
| Property | `string PackId { get; }` | Gets the responsible package. |
| Property | `string Phase { get; }` | Gets the failed lifecycle phase. |

### `GameModHost` {#type-gframework-game-modding-gamemodhost}

`public sealed class GameModHost`

Prepares trusted DLLs once, then starts and stops game-owned extension contracts on the host thread.

> Prepare before native resource loading; start after the catalog and native resources validate. Stop gameplay before stopping this host. Host service providers and dispatcher remain caller-owned. A changed selection or failed startup requires a new process, not an attempted hot reload.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsStarted { get; }` | Gets whether all selected mods reached startup. |
| Property | `CodeModAdmission Admission { get; }` | Gets the proof required by ContentCatalogLoader when a plan contains code. |
| Property | `IReadOnlyList<ContentPackStamp> Packages { get; }` | Gets approved code packages in dependency-resolved order. |
| Method | `Task StartAsync(CancellationToken cancellationToken)` | Initializes and starts selected mods in effective order; partial failure cleans every entered scope. |
| Method | `Task StopAsync(CancellationToken cancellationToken)` | Stops each entered mod and scope in reverse order, continuing after cleanup failures. |
| Method | `Task<GameModHost> PrepareAsync(ContentLoadPlan plan, GameModHostOptions options, CancellationToken cancellationToken)` | Approves the whole selection before loading any DLL; no mod lifecycle callbacks run here. Returns: A prepared host; call StartAsync only after native resources are prepared. |
| Method | `ValueTask DisposeAsync()` | Inherited documentation. |

### `GameModHostOptions` {#type-gframework-game-modding-gamemodhostoptions}

`public sealed class GameModHostOptions`

Startup-owned mod configuration; configure once before preparing a session.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameModHostOptions()` | — |
| Property | `Func<ContentPackStamp, bool>? TrustPolicy { get; init; }` | Gets the exact-stamp approval policy. A missing policy denies all code. |
| Property | `Func<IGameModContext, IServiceProvider>? CreateServices { get; init; }` | Gets an optional per-mod provider, resolved before shared services; its ownership stays with the game. |
| Property | `IGameDispatcher Dispatcher { get; init; }` | Gets the native host dispatcher; standalone .NET hosts can use InlineGameDispatcher. |
| Property | `ILoggerFactory LoggerFactory { get; init; }` | Gets a caller-owned logger factory. |
| Property | `IReadOnlyList<Assembly> SharedAssemblies { get; init; }` | Gets host-owned API assemblies shared with all mods; private dependencies remain isolated. |
| Property | `IReadOnlyList<IGameModExtension> Extensions { get; init; }` | Gets optional adapters, such as HarmonyModExtension. |
| Property | `IServiceProvider Services { get; init; }` | Gets shared, caller-owned game services. The mod host never disposes this provider. |
| Property | `string CodeApiVersion { get; init; }` | Gets the running game's explicitly published code API version. |
| Property | `string GameId { get; init; }` | Gets the host game identity. |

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
| Constructor | `JsonSerializer(JsonSerializerOptions? options)` | — |
| Property | `IList<JsonConverter> Converters { get; }` | — |
| Property | `JsonSerializerOptions Options { get; }` | — |
| Method | `object Deserialize(string data, Type type)` | Inherited documentation. |
| Method | `string Serialize(object obj, Type type)` | Inherited documentation. |
| Method | `string Serialize<T>(T value)` | Inherited documentation. |
| Method | `T Deserialize<T>(string data)` | Inherited documentation. |

## `GFramework.Game.Setting` {#ns-gframework-game-setting}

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
| Method | `TDraft Update(Func<TDraft, TDraft> mutator)` | — |
| Method | `void BeginEdit(TDraft committedSnapshot)` | — |

### `SettingsModel<TRepository>` {#type-gframework-game-setting-settingsmodel-1}

`public class SettingsModel<TRepository>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsModel(IDataLocationProvider locationProvider, TRepository repository, ILogger? logger, Action<object>? publishEvent, IGameDispatcher? dispatcher)` | — |
| Property | `bool IsInitialized { get; }` | — |
| Method | `IEnumerable<IResetApplyAbleSettings> AllApplicators()` | — |
| Method | `IEnumerable<ISettingsData> AllData()` | — |
| Method | `ISettingsModel RegisterApplicator<T>(T applicator)` | — |
| Method | `ISettingsModel RegisterMigration(ISettingsMigration migration)` | — |
| Method | `T GetData<T>()` | — |
| Method | `T? GetApplicator<T>()` | — |
| Method | `Task ApplyAllAsync(CancellationToken cancellationToken)` | — |
| Method | `Task FlushAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task InitializeAsync(CancellationToken cancellationToken)` | — |
| Method | `Task RequestSaveAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task SaveAllAsync(CancellationToken cancellationToken)` | — |
| Method | `void Reset<T>()` | — |
| Method | `void ResetAll()` | — |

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
| Property | `ISettingsSection Settings { get; }` | — |
| Property | `T TypedSettings { get; }` | — |
| Property | `Type SettingsType { get; }` | — |

### `SettingsApplyingEvent<T>` {#type-gframework-game-setting-events-settingsapplyingevent-1}

`public class SettingsApplyingEvent<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsApplyingEvent(T settings)` | — |
| Property | `DateTime ChangedAt { get; }` | — |
| Property | `ISettingsSection Settings { get; }` | — |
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
| Constructor | `SettingsResetAllEvent(IEnumerable<ISettingsSection> newSettings)` | — |
| Property | `DateTime ChangedAt { get; }` | — |
| Property | `IReadOnlyCollection<ISettingsSection> NewSettings { get; }` | — |
| Property | `ISettingsSection Settings { get; }` | — |
| Property | `Type SettingsType { get; }` | — |

### `SettingsResetEvent<T>` {#type-gframework-game-setting-events-settingsresetevent-1}

`public class SettingsResetEvent<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsResetEvent(T newSettings)` | — |
| Property | `DateTime ChangedAt { get; }` | — |
| Property | `ISettingsSection Settings { get; }` | — |
| Property | `T NewSettings { get; }` | — |
| Property | `T TypedSettings { get; }` | — |
| Property | `Type SettingsType { get; }` | — |

### `SettingsSavedAllEvent` {#type-gframework-game-setting-events-settingssavedallevent}

`public sealed class SettingsSavedAllEvent`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsSavedAllEvent()` | — |

## `GFramework.Game.Storage` {#ns-gframework-game-storage}

### `BackupScopedStorage` {#type-gframework-game-storage-backupscopedstorage}

`public class BackupScopedStorage`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `BackupScopedStorage(IStorage inner, IStorageBackup backup, string prefix)` | — |
| Constructor | `BackupScopedStorage(IStorage inner, string prefix)` | — |
| Property | `IStorageBackup BackupInner { get; }` | — |
| Method | `IStorage Scope(string scope)` | Inherited documentation. |
| Method | `IStorageBackup RequireBackup(IStorage inner)` | — |
| Method | `T DeserializeSnapshot<T>(StorageSnapshot snapshot)` | Inherited documentation. |
| Method | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |

### `ExclusiveBackupScopedStorage` {#type-gframework-game-storage-exclusivebackupscopedstorage}

`public sealed class ExclusiveBackupScopedStorage`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ExclusiveBackupScopedStorage(IStorage inner, IStorageBackup backup, IExclusiveSnapshotStorage exclusive, string prefix)` | — |
| Constructor | `ExclusiveBackupScopedStorage(IStorage inner, string prefix)` | — |
| Method | `IStorage Scope(string scope)` | Inherited documentation. |
| Method | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |

### `FileStorage` {#type-gframework-game-storage-filestorage}

`public sealed class FileStorage`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FileStorage(string rootPath, ISerializer serializer, string extension, int bufferSize, IAsyncKeyLockManager? lockManager)` | — |
| Method | `bool Exists(string key)` | — |
| Method | `T DeserializeSnapshot<T>(StorageSnapshot snapshot)` | Inherited documentation. |
| Method | `T Read<T>(string key)` | — |
| Method | `T Read<T>(string key, T defaultValue)` | — |
| Method | `Task CreateDirectoryAsync(string path)` | — |
| Method | `Task DeleteAsync(string key)` | — |
| Method | `Task WriteAsync<T>(string key, T value)` | — |
| Method | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> DirectoryExistsAsync(string path)` | — |
| Method | `Task<bool> ExistsAsync(string key)` | — |
| Method | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path)` | — |
| Method | `Task<IReadOnlyList<string>> ListFilesAsync(string path)` | — |
| Method | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<T> ReadAsync<T>(string key)` | — |
| Method | `void Delete(string key)` | — |
| Method | `void Dispose()` | — |
| Method | `void Write<T>(string key, T value)` | — |

### `InMemoryStorage` {#type-gframework-game-storage-inmemorystorage}

`public sealed class InMemoryStorage`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InMemoryStorage(ISerializer? serializer)` | — |
| Property | `int Count { get; }` | — |
| Method | `bool Exists(string key)` | Inherited documentation. |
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
| Method | `void Clear()` | — |
| Method | `void Delete(string key)` | Inherited documentation. |
| Method | `void Write<T>(string key, T value)` | Inherited documentation. |

### `ScopedStorage` {#type-gframework-game-storage-scopedstorage}

`public class ScopedStorage`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ScopedStorage(IStorage inner, string prefix)` | — |
| Property | `IStorage Inner { get; }` | — |
| Method | `bool Exists(string key)` | — |
| Method | `IStorage Scope(string scope)` | — |
| Method | `ScopedStorage Create(IStorage inner, string prefix)` | — |
| Method | `string Key(string key)` | — |
| Method | `T Read<T>(string key)` | — |
| Method | `T Read<T>(string key, T defaultValue)` | — |
| Method | `Task CreateDirectoryAsync(string path)` | — |
| Method | `Task DeleteAsync(string key)` | — |
| Method | `Task WriteAsync<T>(string key, T value)` | — |
| Method | `Task<bool> DirectoryExistsAsync(string path)` | — |
| Method | `Task<bool> ExistsAsync(string key)` | — |
| Method | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path)` | — |
| Method | `Task<IReadOnlyList<string>> ListFilesAsync(string path)` | — |
| Method | `Task<T> ReadAsync<T>(string key)` | — |
| Method | `void Delete(string key)` | — |
| Method | `void Write<T>(string key, T value)` | — |

## `GFramework.Game.UI` {#ns-gframework-game-ui}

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
| Method | `UiRegistry RegisterRetained(UiRoute route, Func<UiViewContext, CancellationToken, Task<IUiView>> factory, Func<IUiView, UiViewContext, CancellationToken, Task>? onRebind)` | Registers a parameterless retained page or window whose single view instance is hidden on close and reused on subsequent opens. Returns: This registry for composition. |
| Method | `UiRegistry RegisterRetained<TArgs>(UiRoute<TArgs> route, Func<TArgs, UiViewContext, CancellationToken, Task<IUiView>> factory, Func<IUiView, TArgs, UiViewContext, CancellationToken, Task>? onRebind)` | Registers a retained page or window whose single view instance is hidden on close and reused on subsequent opens, forcing `UiRouteOptions.RetainInstance` to `true` and `UiRouteOptions.AllowMultiple` to `false` in the stored route policy. Returns: This registry for composition. |

### `UiService` {#type-gframework-game-ui-uiservice}

`public sealed class UiService`

Standalone UI runtime with explicit factories, host, dispatcher and optional pause manager. The runtime owns view leases until close/stop; the host owns native mounting and focus. A task chain orders all mutations, including dialog completion, while waiting for a user's dialog result never holds that chain.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiService(UiRegistry routes, IUiHost host, IGameDispatcher dispatcher, IPauseStackManager? pause, ILogger<UiService>? logger, IEnumerable<IUiGuard>? guards)` | Creates an independent UI host. Dependencies are externally owned; view leases are service-owned. |
| Property | `UiSnapshot Snapshot { get; }` | Inherited documentation. |
| Method | `Task StopAsync()` | Inherited documentation. |
| Method | `Task<bool> DispatchActionAsync(UiInputAction action, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<DialogResult<TResult>> ShowDialogAsync<TArgs, TResult>(UiDialogRoute<TArgs, TResult> route, TArgs args, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<UiOperationResult> BackAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<UiOperationResult> ClearAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<UiOperationResult> CloseAsync(UiInstanceHandle handle, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<UiOperationResult> PushAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<UiOperationResult> ReplaceAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<UiOperationResult> ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<UiOperationResult> ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args, UiOpenOptions? openOptions, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `ValueTask DisposeAsync()` | Inherited documentation. |
