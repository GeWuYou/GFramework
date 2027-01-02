---
title: "GFramework.Game.Abstractions API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Game.Abstractions."
packages:
  - "GeWuYou.GFramework.Game.Abstractions"
doc_type: "reference"
generated: true
---

# GFramework.Game.Abstractions {#overview}

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Game.Abstractions` |
| Assembly | `GFramework.Game.Abstractions` |
| Target Frameworks | `net10.0` |
| Namespaces | 16 |
| Documented Types | 124 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-game-abstractions) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Game.Abstractions.Asset`](#ns-gframework-game-abstractions-asset) | 1 |
| [`GFramework.Game.Abstractions.Audio`](#ns-gframework-game-abstractions-audio) | 2 |
| [`GFramework.Game.Abstractions.Config`](#ns-gframework-game-abstractions-config) | 7 |
| [`GFramework.Game.Abstractions.Content`](#ns-gframework-game-abstractions-content) | 13 |
| [`GFramework.Game.Abstractions.Data`](#ns-gframework-game-abstractions-data) | 14 |
| [`GFramework.Game.Abstractions.Data.Events`](#ns-gframework-game-abstractions-data-events) | 4 |
| [`GFramework.Game.Abstractions.Enums`](#ns-gframework-game-abstractions-enums) | 3 |
| [`GFramework.Game.Abstractions.Input`](#ns-gframework-game-abstractions-input) | 12 |
| [`GFramework.Game.Abstractions.Modding`](#ns-gframework-game-abstractions-modding) | 4 |
| [`GFramework.Game.Abstractions.Routing`](#ns-gframework-game-abstractions-routing) | 3 |
| [`GFramework.Game.Abstractions.Runtime`](#ns-gframework-game-abstractions-runtime) | 1 |
| [`GFramework.Game.Abstractions.Scene`](#ns-gframework-game-abstractions-scene) | 17 |
| [`GFramework.Game.Abstractions.Setting`](#ns-gframework-game-abstractions-setting) | 8 |
| [`GFramework.Game.Abstractions.Setting.Data`](#ns-gframework-game-abstractions-setting-data) | 7 |
| [`GFramework.Game.Abstractions.Storage`](#ns-gframework-game-abstractions-storage) | 2 |
| [`GFramework.Game.Abstractions.UI`](#ns-gframework-game-abstractions-ui) | 26 |

## `GFramework.Game.Abstractions.Asset` {#ns-gframework-game-abstractions-asset}

### `IAssetRegistry<T>` {#type-gframework-game-abstractions-asset-iassetregistry-1}

`public interface IAssetRegistry<T>`

## `GFramework.Game.Abstractions.Audio` {#ns-gframework-game-abstractions-audio}

### `AudioCueOptions` {#type-gframework-game-abstractions-audio-audiocueoptions}

`public sealed class AudioCueOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioCueOptions()` | — |
| Property | `float GainDb { get; set; }` | — |
| Property | `float Pan { get; set; }` | — |
| Property | `float PitchScaleBias { get; set; }` | — |
| Property | `float? PitchJitter { get; set; }` | — |
| Property | `float? VolumeJitterDb { get; set; }` | — |
| Property | `int? MaxConcurrentSameCue { get; set; }` | — |
| Property | `int? Priority { get; set; }` | — |
| Property | `string? BusOverride { get; set; }` | — |
| Property | `string? VoiceGroup { get; set; }` | — |
| Property | `ulong? MinIntervalMsec { get; set; }` | — |

### `IAudioCuePlayer` {#type-gframework-game-abstractions-audio-iaudiocueplayer}

`public interface IAudioCuePlayer`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsMuted { get; }` | — |
| Method | `bool HasSfx(string cueId)` | — |
| Method | `bool PlaySfx(string cueId, AudioCueOptions? options)` | — |
| Method | `void SetAmbient(string? trackId, float targetGainDb)` | — |
| Method | `void SetBgm(string? trackId, float targetGainDb, float? fadeSeconds)` | — |
| Method | `void SetMuted(bool muted)` | — |

## `GFramework.Game.Abstractions.Config` {#ns-gframework-game-abstractions-config}

### `ConfigLoadDiagnostic` {#type-gframework-game-abstractions-config-configloaddiagnostic}

`public sealed class ConfigLoadDiagnostic`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ConfigLoadDiagnostic(ConfigLoadFailureKind failureKind, string tableName, string? configDirectoryPath, string? yamlPath, string? schemaPath, string? displayPath, string? referencedTableName, string? rawValue, string? detail)` | — |
| Property | `ConfigLoadFailureKind FailureKind { get; }` | — |
| Property | `string TableName { get; }` | — |
| Property | `string? ConfigDirectoryPath { get; }` | — |
| Property | `string? Detail { get; }` | — |
| Property | `string? DisplayPath { get; }` | — |
| Property | `string? RawValue { get; }` | — |
| Property | `string? ReferencedTableName { get; }` | — |
| Property | `string? SchemaPath { get; }` | — |
| Property | `string? YamlPath { get; }` | — |

### `ConfigLoadException` {#type-gframework-game-abstractions-config-configloadexception}

`public sealed class ConfigLoadException`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ConfigLoadException(ConfigLoadDiagnostic diagnostic, string message, Exception? innerException)` | — |
| Property | `ConfigLoadDiagnostic Diagnostic { get; }` | — |

### `ConfigLoadFailureKind` {#type-gframework-game-abstractions-config-configloadfailurekind}

`public enum ConfigLoadFailureKind`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `ConfigDirectoryNotFound` | — |
| Field | `ConfigFileReadFailed` | — |
| Field | `ConstraintViolation` | — |
| Field | `DeserializationFailed` | — |
| Field | `DuplicateProperty` | — |
| Field | `EnumValueNotAllowed` | — |
| Field | `InvalidYamlDocument` | — |
| Field | `MissingRequiredProperty` | — |
| Field | `NullScalarValue` | — |
| Field | `PropertyTypeMismatch` | — |
| Field | `ReferencedKeyNotFound` | — |
| Field | `ReferencedTableNotFound` | — |
| Field | `ReferenceKeyTypeMismatch` | — |
| Field | `SchemaFileNotFound` | — |
| Field | `SchemaInvalidJson` | — |
| Field | `SchemaReadFailed` | — |
| Field | `SchemaUnsupported` | — |
| Field | `TableBuildFailed` | — |
| Field | `UnexpectedFailure` | — |
| Field | `UnknownProperty` | — |
| Field | `YamlParseFailed` | — |

### `IConfigLoader` {#type-gframework-game-abstractions-config-iconfigloader}

`public interface IConfigLoader`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task LoadAsync(IConfigRegistry registry, CancellationToken cancellationToken)` | — |

### `IConfigRegistry` {#type-gframework-game-abstractions-config-iconfigregistry}

`public interface IConfigRegistry`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `int Count { get; }` | — |
| Method | `bool HasTable(string name)` | — |
| Method | `bool RemoveTable(string name)` | — |
| Method | `bool TryGetTable(string name, out IConfigTable? table)` | — |
| Method | `bool TryGetTable<TKey, TValue>(string name, out IConfigTable<TKey, TValue>? table)` | — |
| Method | `IConfigTable<TKey, TValue> GetTable<TKey, TValue>(string name)` | — |
| Method | `IReadOnlyCollection<string> GetTableNames()` | — |
| Method | `void Clear()` | — |
| Method | `void RegisterTable<TKey, TValue>(string name, IConfigTable<TKey, TValue> table)` | — |

### `IConfigTable` {#type-gframework-game-abstractions-config-iconfigtable}

`public interface IConfigTable`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `int Count { get; }` | — |
| Property | `Type KeyType { get; }` | — |
| Property | `Type ValueType { get; }` | — |
| Method | `bool ContainsKey(object? key)` | Checks a heterogeneous key without reflection or numeric/string coercion. Returns: False for null, incompatible types or missing keys; otherwise uses the table's comparer. |

### `IConfigTable<TKey, TValue>` {#type-gframework-game-abstractions-config-iconfigtable-2}

`public interface IConfigTable<TKey, TValue>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool ContainsKey(TKey key)` | — |
| Method | `bool TryGet(TKey key, out TValue? value)` | — |
| Method | `IReadOnlyCollection<TValue> All()` | — |
| Method | `TValue Get(TKey key)` | — |

## `GFramework.Game.Abstractions.Content` {#ns-gframework-game-abstractions-content}

### `ContentCodeEntrypoint` {#type-gframework-game-abstractions-content-contentcodeentrypoint}

`public sealed class ContentCodeEntrypoint`

Declares one managed mod entrypoint; it does not grant permission to execute it.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentCodeEntrypoint()` | — |
| Property | `ContentVersionRange ApiVersions { get; init; }` | Gets the game-owned code API versions accepted by this mod. |
| Property | `IReadOnlyList<string> RequiredCapabilities { get; init; }` | Gets explicitly required host extension capability names, such as harmony. |
| Property | `string AssemblyPath { get; init; }` | Gets the package-relative managed DLL path. |
| Property | `string EntryType { get; init; }` | Gets the exact full name of the public, parameterless IGameMod implementation. |

### `ContentHostCompatibility` {#type-gframework-game-abstractions-content-contenthostcompatibility}

`public sealed class ContentHostCompatibility`

Host-owned compatibility identity; package authors cannot redefine these requirements.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentHostCompatibility()` | — |
| Property | `string BasePackId { get; init; }` | Gets the package that is mandatory and always loads first. |
| Property | `string ContentApiVersion { get; init; }` | Gets the game-owned data interpretation API version. |
| Property | `string GameId { get; init; }` | Gets the target game's stable identity. |
| Property | `string GameVersion { get; init; }` | Gets the running game's numeric content compatibility version. |
| Property | `string? CodeApiVersion { get; init; }` | Gets the game-owned code API version, or null when this host does not support code mods. |

### `ContentId` {#type-gframework-game-abstractions-content-contentid}

`public readonly struct ContentId`

A persistent, case-sensitive identity independent of paths, display names and load order.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentId(string value)` | Creates an identity using canonical lowercase `pack:local` syntax. |
| Property | `string LocalId { get; }` | Gets the stable identifier inside the owning package. |
| Property | `string PackId { get; }` | Gets the package that originally owns this identifier. |
| Method | `bool IsCanonicalSegment(string? value)` | Checks package and local names without treating them as filesystem paths. Returns: Whether all characters satisfy the canonical identifier contract. |
| Method | `string ToString()` | Inherited documentation. |

### `ContentLoadDiagnostic` {#type-gframework-game-abstractions-content-contentloaddiagnostic}

`public sealed class ContentLoadDiagnostic`

Stable, package-local error data for logs and mod-management interfaces.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentLoadDiagnostic()` | — |
| Property | `string Code { get; init; }` | Gets a stable error category. |
| Property | `string Detail { get; init; }` | Gets details suitable for presenting alongside the structured fields. |
| Property | `string? ContentId { get; init; }` | Gets the stable record identity, if applicable. |
| Property | `string? FieldPath { get; init; }` | Gets the field path, if applicable. |
| Property | `string? FilePath { get; init; }` | Gets the source file, if applicable. |
| Property | `string? PackId { get; init; }` | Gets the package responsible for the failure, if known. |
| Property | `string? PackVersion { get; init; }` | Gets its declared version, if available. |
| Property | `string? RelatedPackId { get; init; }` | Gets another package participating in a dependency or conflict. |
| Property | `string? TableName { get; init; }` | Gets the extensible table name, if applicable. |

### `ContentLoadException` {#type-gframework-game-abstractions-content-contentloadexception}

`public sealed class ContentLoadException`

Rejects a content session without silently skipping the failing package.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentLoadException(ContentLoadDiagnostic diagnostic, Exception? innerException)` | Creates a structured content failure. |
| Property | `ContentLoadDiagnostic Diagnostic { get; }` | Gets the structured failure details. |

### `ContentPackDependency` {#type-gframework-game-abstractions-content-contentpackdependency}

`public sealed class ContentPackDependency`

Declares a package dependency and the versions its content author accepts.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentPackDependency()` | — |
| Property | `bool Optional { get; init; }` | Gets whether absence is allowed; an enabled optional dependency still constrains order and version. |
| Property | `ContentVersionRange Versions { get; init; }` | Gets the accepted version range. |
| Property | `string Id { get; init; }` | Gets the canonical dependency ID. |

### `ContentPackManifest` {#type-gframework-game-abstractions-content-contentpackmanifest}

`public sealed class ContentPackManifest`

Declares data, resource and optional code entrypoints; declarations never establish execution trust.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentPackManifest()` | — |
| Property | `ContentCodeEntrypoint? Code { get; init; }` | Gets an optional trusted-code entrypoint, approved separately by the host. |
| Property | `ContentVersionRange ContentApiVersions { get; init; }` | Gets the accepted game-owned content API version range. |
| Property | `ContentVersionRange GameVersions { get; init; }` | Gets the accepted game version range. |
| Property | `ContentVersionRange? SaveCompatibleVersions { get; init; }` | Gets old package versions explicitly accepted for saves; absent means exact version and fingerprint. |
| Property | `int FormatVersion { get; init; }` | Gets the manifest format understood by this framework. |
| Property | `IReadOnlyList<ContentPackDependency> Dependencies { get; init; }` | Gets explicitly declared dependencies. |
| Property | `IReadOnlyList<string> ContentFiles { get; init; }` | Gets package-relative YAML operation files, applied in declared order. |
| Property | `IReadOnlyList<string> IncompatiblePackages { get; init; }` | Gets package IDs that must not be enabled alongside this package. |
| Property | `IReadOnlyList<string> ResourcePacks { get; init; }` | Gets package-relative PCK paths for an explicitly trusted host adapter; declaration is not trust. |
| Property | `string GameId { get; init; }` | Gets the target game's identity. |
| Property | `string Id { get; init; }` | Gets the stable canonical package identity. |
| Property | `string Name { get; init; }` | Gets the player-facing display name. |
| Property | `string Version { get; init; }` | Gets the package's three-component numeric version. |

### `ContentPackProfile` {#type-gframework-game-abstractions-content-contentpackprofile}

`public sealed class ContentPackProfile`

Player-owned activation choices, applied only when starting a new content session.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentPackProfile()` | — |
| Property | `IReadOnlyList<string> EnabledPackages { get; init; }` | Gets enabled optional package IDs; the host's base package remains enabled independently. |
| Property | `IReadOnlyList<string> LoadOrder { get; init; }` | Gets preferred order; dependencies constrain this preference, and later packages win field conflicts. |

### `ContentPackStamp` {#type-gframework-game-abstractions-content-contentpackstamp}

`public sealed class ContentPackStamp`

Records one exact loaded package without embedding installation paths in saves.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentPackStamp(string Id, string Version, string Fingerprint)` | Records one exact loaded package without embedding installation paths in saves. |
| Property | `string Fingerprint { get; init; }` | SHA-256 fingerprint of package files. |
| Property | `string Id { get; init; }` | Canonical package identity. |
| Property | `string Version { get; init; }` | Declared content version. |

### `ContentReference` {#type-gframework-game-abstractions-content-contentreference}

`public sealed class ContentReference`

Identifies a row in a game-owned extensible table.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentReference(string TableName, ContentId Id)` | Identifies a row in a game-owned extensible table. |
| Property | `ContentId Id { get; init; }` | Stable content identity. |
| Property | `string TableName { get; init; }` | Registered table name. |

### `ContentSnapshot` {#type-gframework-game-abstractions-content-contentsnapshot}

`public sealed class ContentSnapshot`

Records the exact effective content set; package sequence is significant.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentSnapshot(IReadOnlyList<ContentPackStamp> packs)` | Copies an effective package sequence so later profile changes cannot change the snapshot. |
| Property | `IReadOnlyList<ContentPackStamp> Packs { get; }` | Gets packages in effective load order. |

### `ContentSource` {#type-gframework-game-abstractions-content-contentsource}

`public sealed class ContentSource`

Identifies one operation or field contribution without relying on exception message parsing.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentSource(string PackId, string PackVersion, string FilePath, int OperationIndex)` | Identifies one operation or field contribution without relying on exception message parsing. |
| Property | `int OperationIndex { get; init; }` | Zero-based index within the file. |
| Property | `string FilePath { get; init; }` | Operation source file. |
| Property | `string PackId { get; init; }` | Contributing package. |
| Property | `string PackVersion { get; init; }` | Its declared version. |

### `ContentVersionRange` {#type-gframework-game-abstractions-content-contentversionrange}

`public sealed class ContentVersionRange`

A declared content compatibility range; omitted endpoints are unbounded.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentVersionRange()` | — |
| Property | `string? MaximumExclusive { get; init; }` | Gets the exclusive upper bound in three-component numeric version syntax. |
| Property | `string? MinimumInclusive { get; init; }` | Gets the inclusive lower bound in three-component numeric version syntax. |

## `GFramework.Game.Abstractions.Data` {#ns-gframework-game-abstractions-data}

### `DataRepositoryOptions` {#type-gframework-game-abstractions-data-datarepositoryoptions}

`public class DataRepositoryOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DataRepositoryOptions()` | — |
| Property | `bool AutoBackup { get; set; }` | — |
| Property | `bool EnableEvents { get; set; }` | — |
| Property | `bool LatchReadOnlyOnCorruptLoad { get; set; }` | — |
| Property | `string BasePath { get; set; }` | — |

### `DocumentDeleteResult` {#type-gframework-game-abstractions-data-documentdeleteresult}

`public sealed class DocumentDeleteResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DocumentDeleteResult(bool Succeeded, Exception? Error)` | — |
| Property | `bool Conflict { get; init; }` | — |
| Property | `bool Succeeded { get; init; }` | — |
| Property | `Exception? Error { get; init; }` | — |

### `DocumentLoadResult<T>` {#type-gframework-game-abstractions-data-documentloadresult-1}

`public sealed class DocumentLoadResult<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DocumentLoadResult(DocumentLoadStatus Status, T? Value, string? Fingerprint, string? Message, Exception? Error)` | — |
| Property | `bool CanWriteWithoutConfirmation { get; }` | — |
| Property | `bool IsValid { get; }` | — |
| Property | `bool RequiresRecoveryConfirmation { get; }` | — |
| Property | `DocumentLoadStatus Status { get; init; }` | — |
| Property | `Exception? Error { get; init; }` | — |
| Property | `string? Fingerprint { get; init; }` | — |
| Property | `string? Message { get; init; }` | — |
| Property | `T? Value { get; init; }` | — |

### `DocumentLoadStatus` {#type-gframework-game-abstractions-data-documentloadstatus}

`public enum DocumentLoadStatus`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Corrupt` | — |
| Field | `IncompatibleVersion` | — |
| Field | `Missing` | — |
| Field | `ReadFailed` | — |
| Field | `Valid` | — |

### `DocumentParseResult` {#type-gframework-game-abstractions-data-documentparseresult}

`public static class DocumentParseResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `DocumentParseResult<T> Corrupt<T>(string? message, Exception? error)` | — |
| Method | `DocumentParseResult<T> IncompatibleVersion<T>(string? message, Exception? error)` | — |
| Method | `DocumentParseResult<T> Valid<T>(T value)` | — |

### `DocumentParseResult<T>` {#type-gframework-game-abstractions-data-documentparseresult-1}

`public sealed class DocumentParseResult<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DocumentParseResult(DocumentLoadStatus Status, T? Value, string? Message, Exception? Error)` | — |
| Property | `DocumentLoadStatus Status { get; init; }` | — |
| Property | `Exception? Error { get; init; }` | — |
| Property | `string? Message { get; init; }` | — |
| Property | `T? Value { get; init; }` | — |

### `DocumentSaveResult` {#type-gframework-game-abstractions-data-documentsaveresult}

`public sealed class DocumentSaveResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DocumentSaveResult(DocumentSaveStatus Status, string? Fingerprint, Exception? Error)` | — |
| Property | `bool Succeeded { get; }` | — |
| Property | `DocumentSaveStatus Status { get; init; }` | — |
| Property | `Exception? Error { get; init; }` | — |
| Property | `string? Fingerprint { get; init; }` | — |

### `DocumentSaveStatus` {#type-gframework-game-abstractions-data-documentsavestatus}

`public enum DocumentSaveStatus`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Conflict` | — |
| Field | `Saved` | — |
| Field | `WriteFailed` | — |

### `IData` {#type-gframework-game-abstractions-data-idata}

`public interface IData`

### `IDataLocation` {#type-gframework-game-abstractions-data-idatalocation}

`public interface IDataLocation`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `IReadOnlyDictionary<string, string>? Metadata { get; }` | — |
| Property | `StorageKinds Kinds { get; }` | — |
| Property | `string Key { get; }` | — |
| Property | `string? Namespace { get; }` | — |

### `IDataLocationProvider` {#type-gframework-game-abstractions-data-idatalocationprovider}

`public interface IDataLocationProvider`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IDataLocation GetLocation(Type type)` | — |

### `IRepository<TKey, TValue>` {#type-gframework-game-abstractions-data-irepository-2}

`public interface IRepository<TKey, TValue>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool Contains(TKey key)` | — |
| Method | `bool TryGet(TKey key, out TValue value)` | — |
| Method | `IReadOnlyCollection<TValue> GetAll()` | — |
| Method | `TValue Get(TKey key)` | — |
| Method | `void Add(TKey key, TValue value)` | — |
| Method | `void Clear()` | — |
| Method | `void Remove(TKey key)` | — |

### `ISettingsDataRepository` {#type-gframework-game-abstractions-data-isettingsdatarepository}

`public interface ISettingsDataRepository`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken)` | — |
| Method | `Task SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>> dataList, CancellationToken cancellationToken)` | — |
| Method | `Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken)` | — |
| Method | `Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken)` | — |
| Method | `Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken)` | — |
| Method | `void RegisterDataType(IDataLocation location, Type type)` | — |

### `IVersionedData` {#type-gframework-game-abstractions-data-iversioneddata}

`public interface IVersionedData`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `DateTime LastModified { get; }` | — |
| Property | `int Version { get; }` | — |

## `GFramework.Game.Abstractions.Data.Events` {#ns-gframework-game-abstractions-data-events}

### `DataBatchSavedEvent` {#type-gframework-game-abstractions-data-events-databatchsavedevent}

`public sealed class DataBatchSavedEvent`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DataBatchSavedEvent(ICollection<ValueTuple<IDataLocation, IData>> DataList)` | — |
| Property | `ICollection<ValueTuple<IDataLocation, IData>> DataList { get; init; }` | — |

### `DataDeletedEvent` {#type-gframework-game-abstractions-data-events-datadeletedevent}

`public sealed class DataDeletedEvent`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DataDeletedEvent(IDataLocation Location)` | — |
| Property | `IDataLocation Location { get; init; }` | — |

### `DataLoadedEvent<T>` {#type-gframework-game-abstractions-data-events-dataloadedevent-1}

`public sealed class DataLoadedEvent<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DataLoadedEvent(T Data)` | — |
| Property | `T Data { get; init; }` | — |

### `DataSavedEvent<T>` {#type-gframework-game-abstractions-data-events-datasavedevent-1}

`public sealed class DataSavedEvent<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DataSavedEvent(T Data)` | — |
| Property | `T Data { get; init; }` | — |

## `GFramework.Game.Abstractions.Enums` {#ns-gframework-game-abstractions-enums}

### `SceneTransitionPhases` {#type-gframework-game-abstractions-enums-scenetransitionphases}

`public enum SceneTransitionPhases`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `AfterChange` | — |
| Field | `All` | — |
| Field | `Around` | — |
| Field | `BeforeChange` | — |

### `SceneTransitionType` {#type-gframework-game-abstractions-enums-scenetransitiontype}

`public enum SceneTransitionType`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Clear` | — |
| Field | `Pop` | — |
| Field | `Push` | — |
| Field | `Replace` | — |

### `StorageKinds` {#type-gframework-game-abstractions-enums-storagekinds}

`public enum StorageKinds`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Database` | — |
| Field | `Local` | — |
| Field | `Memory` | — |
| Field | `None` | — |
| Field | `Remote` | — |

## `GFramework.Game.Abstractions.Input` {#ns-gframework-game-abstractions-input}

### `IInputBindingStore` {#type-gframework-game-abstractions-input-iinputbindingstore}

`public interface IInputBindingStore`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `InputActionBinding GetBindings(string actionName)` | — |
| Method | `InputBindingSnapshot ExportSnapshot()` | — |
| Method | `InputRebindResult TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | — |
| Method | `IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()` | — |
| Method | `void ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides)` | — |
| Method | `void ImportSnapshot(InputBindingSnapshot snapshot)` | — |
| Method | `void MergeSnapshot(InputBindingSnapshot snapshot)` | — |
| Method | `void ResetAction(string actionName)` | — |
| Method | `void ResetAll()` | — |
| Method | `void SetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | — |
| Event | `event EventHandler? BindingsChanged` | — |

### `IInputDeviceTracker` {#type-gframework-game-abstractions-input-iinputdevicetracker}

`public interface IInputDeviceTracker`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `InputDeviceContext CurrentDevice { get; }` | — |

### `InputActionBinding` {#type-gframework-game-abstractions-input-inputactionbinding}

`public sealed class InputActionBinding`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputActionBinding(string actionName, IReadOnlyList<InputBindingDescriptor> bindings)` | — |
| Property | `IReadOnlyList<InputBindingDescriptor> Bindings { get; }` | — |
| Property | `string ActionName { get; }` | — |

### `InputBindingDescriptor` {#type-gframework-game-abstractions-input-inputbindingdescriptor}

`public sealed class InputBindingDescriptor`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputBindingDescriptor(InputDeviceKind deviceKind, InputBindingKind bindingKind, string code, string displayName, float? axisDirection)` | — |
| Property | `float? AxisDirection { get; }` | — |
| Property | `InputBindingKind BindingKind { get; }` | — |
| Property | `InputDeviceKind DeviceKind { get; }` | — |
| Property | `string Code { get; }` | — |
| Property | `string DisplayName { get; }` | — |

### `InputBindingKind` {#type-gframework-game-abstractions-input-inputbindingkind}

`public enum InputBindingKind`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `GamepadAxis` | — |
| Field | `GamepadButton` | — |
| Field | `Key` | — |
| Field | `MouseButton` | — |
| Field | `Unbound` | — |
| Field | `Unknown` | — |

### `InputBindingSnapshot` {#type-gframework-game-abstractions-input-inputbindingsnapshot}

`public sealed class InputBindingSnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputBindingSnapshot(IReadOnlyList<InputActionBinding> actions)` | — |
| Property | `IReadOnlyList<InputActionBinding> Actions { get; }` | — |

### `InputDeviceContext` {#type-gframework-game-abstractions-input-inputdevicecontext}

`public sealed class InputDeviceContext`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputDeviceContext(InputDeviceKind deviceKind, int? deviceIndex, string? deviceName)` | — |
| Property | `InputDeviceKind DeviceKind { get; }` | — |
| Property | `int? DeviceIndex { get; }` | — |
| Property | `string DeviceName { get; }` | — |

### `InputDeviceKind` {#type-gframework-game-abstractions-input-inputdevicekind}

`public enum InputDeviceKind`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Gamepad` | — |
| Field | `KeyboardMouse` | — |
| Field | `Touch` | — |
| Field | `Unknown` | — |

### `InputRebindOptions` {#type-gframework-game-abstractions-input-inputrebindoptions}

`public class InputRebindOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputRebindOptions()` | — |
| Property | `bool SingleBindingPerAction { get; init; }` | — |
| Property | `Func<InputBindingDescriptor, bool>? IsReserved { get; init; }` | — |
| Property | `Func<InputBindingDescriptor, InputBindingDescriptor, bool>? AreBindingsConflicting { get; init; }` | — |
| Property | `Func<string, string, bool>? AreActionsMutuallyExclusive { get; init; }` | — |
| Property | `IReadOnlyCollection<InputBindingDescriptor>? ReservedBindings { get; init; }` | — |
| Property | `IReadOnlyCollection<InputDeviceKind>? AllowedDeviceKinds { get; init; }` | — |
| Property | `IReadOnlyCollection<string>? AllowedActions { get; init; }` | — |

### `InputRebindResult` {#type-gframework-game-abstractions-input-inputrebindresult}

`public sealed class InputRebindResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputRebindResult(bool Changed, string ActionName, string? SwappedActionName, InputBindingDescriptor? PreviousBinding, InputBindingDescriptor NewBinding)` | — |
| Property | `bool Changed { get; init; }` | — |
| Property | `InputBindingDescriptor NewBinding { get; init; }` | — |
| Property | `InputBindingDescriptor? PreviousBinding { get; init; }` | — |
| Property | `string ActionName { get; init; }` | — |
| Property | `string? SwappedActionName { get; init; }` | — |

### `IUiInputActionMap` {#type-gframework-game-abstractions-input-iuiinputactionmap}

`public interface IUiInputActionMap`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool TryMap(string actionName, out UiInputAction action)` | — |

### `IUiInputDispatcher` {#type-gframework-game-abstractions-input-iuiinputdispatcher}

`public interface IUiInputDispatcher`

Maps logical action names to the standalone UI service without native engine event dependencies.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task<bool> DispatchAsync(string actionName, CancellationToken cancellationToken)` | Dispatches a logical action through the same asynchronous queue used for UI navigation. Returns: Whether a visible UI captured the mapped action. |

## `GFramework.Game.Abstractions.Modding` {#ns-gframework-game-abstractions-modding}

### `IGameMod` {#type-gframework-game-abstractions-modding-igamemod}

`public interface IGameMod`

A trusted process-lifetime game extension, initialized and stopped on the host dispatcher.

> Instances are created once after approval. Initialize and Start must await their work; Stop must release business activity even when Initialize failed partway. Changing the mod set requires restart.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task InitializeAsync(IGameModContext context, CancellationToken cancellationToken)` | Registers game extensions without entering gameplay. |
| Method | `Task StartAsync(CancellationToken cancellationToken)` | Starts an initialized mod after native resources and the content catalog are ready. |
| Method | `Task StopAsync(CancellationToken cancellationToken)` | Stops activity before tracked resources are released; called even after partial initialization. |

### `IGameModContext` {#type-gframework-game-abstractions-modding-igamemodcontext}

`public interface IGameModContext`

Per-mod host capabilities and reverse-order resource ownership; this is not a security sandbox.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ContentPackStamp Package { get; }` | Gets the exact approved package snapshot. |
| Property | `IGameDispatcher Dispatcher { get; }` | Gets the dispatcher for operations that touch the native host. |
| Property | `ILogger Logger { get; }` | Gets a logger categorized with the mod identity. |
| Property | `IServiceProvider Services { get; }` | Gets host-selected services, with per-mod services preceding shared services. |
| Property | `string GameId { get; }` | Gets the game identity used to namespace integration state. |
| Method | `void Own(IDisposable resource)` | Transfers a disposable resource to this mod scope for reverse-order cleanup. |
| Method | `void OwnAsync(IAsyncDisposable resource)` | Transfers an asynchronously disposable resource to the mod scope. |
| Method | `void OwnRegistration(IDisposable registration)` | Tracks an existing framework event subscription without creating a second event mechanism. |

### `IGameModExtension` {#type-gframework-game-abstractions-modding-igamemodextension}

`public interface IGameModExtension`

An optional host adapter that contributes shared contract assemblies and per-mod services.

> The host owns this adapter; each created scope is disposed before the native host detaches.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `IReadOnlyList<Assembly> SharedAssemblies { get; }` | Gets assemblies that must share host type identity instead of loading private mod copies. |
| Property | `string Capability { get; }` | Gets the canonical capability name accepted by code manifests. |
| Method | `IGameModServiceScope CreateScope(IGameModContext context)` | Creates one scope; constructors must not patch or otherwise start the mod. Returns: A scope whose services are visible only to this mod. |

### `IGameModServiceScope` {#type-gframework-game-abstractions-modding-igamemodservicescope}

`public interface IGameModServiceScope`

One optional extension's mod-local services, disposed after the mod stops.

## `GFramework.Game.Abstractions.Routing` {#ns-gframework-game-abstractions-routing}

### `IRoute` {#type-gframework-game-abstractions-routing-iroute}

`public interface IRoute`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `string Key { get; }` | — |

### `IRouteContext` {#type-gframework-game-abstractions-routing-iroutecontext}

`public interface IRouteContext`

### `IRouteGuard<TRoute>` {#type-gframework-game-abstractions-routing-irouteguard-1}

`public interface IRouteGuard<TRoute>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool CanInterrupt { get; }` | — |
| Property | `int Priority { get; }` | — |
| Method | `ValueTask<bool> CanEnterAsync(string routeKey, IRouteContext? context, CancellationToken cancellationToken)` | — |
| Method | `ValueTask<bool> CanLeaveAsync(string routeKey, CancellationToken cancellationToken)` | — |

## `GFramework.Game.Abstractions.Runtime` {#ns-gframework-game-abstractions-runtime}

### `IGameDispatcher` {#type-gframework-game-abstractions-runtime-igamedispatcher}

`public interface IGameDispatcher`

Runs a complete asynchronous game operation on its owning host context.

> The caller retains ownership until the returned task completes. Cancellation must not abandon a started callback.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task InvokeAsync(Func<Task> callback, CancellationToken cancellationToken)` | Dispatches an operation and observes its completion, including failures. Returns: The callback's completion. |

## `GFramework.Game.Abstractions.Scene` {#ns-gframework-game-abstractions-scene}

### `IGameSceneRegistry<T>` {#type-gframework-game-abstractions-scene-igamesceneregistry-1}

`public interface IGameSceneRegistry<T>`

### `IScene` {#type-gframework-game-abstractions-scene-iscene}

`public interface IScene`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ValueTask OnEnterAsync(CancellationToken cancellationToken)` | — |
| Method | `ValueTask OnExitAsync(CancellationToken cancellationToken)` | — |
| Method | `ValueTask OnLoadAsync(ISceneEnterParam? param, CancellationToken cancellationToken)` | — |
| Method | `ValueTask OnPauseAsync(CancellationToken cancellationToken)` | — |
| Method | `ValueTask OnResumeAsync(CancellationToken cancellationToken)` | — |
| Method | `ValueTask OnUnloadAsync(CancellationToken cancellationToken)` | — |

### `ISceneAroundTransitionHandler` {#type-gframework-game-abstractions-scene-iscenearoundtransitionhandler}

`public interface ISceneAroundTransitionHandler`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `int Priority { get; }` | — |
| Method | `bool ShouldHandle(SceneTransitionEvent event)` | — |
| Method | `Task HandleAsync(SceneTransitionEvent event, Func<Task> next, CancellationToken cancellationToken)` | — |

### `ISceneBehavior` {#type-gframework-game-abstractions-scene-iscenebehavior}

`public interface ISceneBehavior`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsActive { get; }` | — |
| Property | `bool IsLoaded { get; }` | — |
| Property | `bool IsTransitioning { get; }` | — |
| Property | `object Original { get; }` | — |
| Method | `ValueTask OnEnterAsync(CancellationToken cancellationToken)` | — |
| Method | `ValueTask OnExitAsync(CancellationToken cancellationToken)` | — |
| Method | `ValueTask OnLoadAsync(ISceneEnterParam? param, CancellationToken cancellationToken)` | — |
| Method | `ValueTask OnPauseAsync(CancellationToken cancellationToken)` | — |
| Method | `ValueTask OnResumeAsync(CancellationToken cancellationToken)` | — |
| Method | `ValueTask OnUnloadAsync(CancellationToken cancellationToken)` | — |

### `ISceneBehaviorProvider` {#type-gframework-game-abstractions-scene-iscenebehaviorprovider}

`public interface ISceneBehaviorProvider`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ISceneBehavior GetScene()` | — |

### `ISceneEnterParam` {#type-gframework-game-abstractions-scene-isceneenterparam}

`public interface ISceneEnterParam`

### `ISceneFactory` {#type-gframework-game-abstractions-scene-iscenefactory}

`public interface ISceneFactory`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ISceneBehavior Create(string sceneKey)` | — |

### `ISceneLoadingProgress` {#type-gframework-game-abstractions-scene-isceneloadingprogress}

`public interface ISceneLoadingProgress`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsCompleted { get; }` | — |
| Property | `float Progress { get; }` | — |
| Property | `string SceneKey { get; }` | — |
| Property | `string? Message { get; }` | — |

### `ISceneRoot` {#type-gframework-game-abstractions-scene-isceneroot}

`public interface ISceneRoot`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void AddScene(ISceneBehavior scene)` | — |
| Method | `void RemoveScene(ISceneBehavior scene)` | — |

### `ISceneRouteGuard` {#type-gframework-game-abstractions-scene-iscenerouteguard}

`public interface ISceneRouteGuard`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ValueTask<bool> CanEnterAsync(string sceneKey, ISceneEnterParam? param, CancellationToken cancellationToken)` | — |
| Method | `ValueTask<bool> CanLeaveAsync(string sceneKey, CancellationToken cancellationToken)` | — |

### `ISceneRouter` {#type-gframework-game-abstractions-scene-iscenerouter}

`public interface ISceneRouter`

Owns guarded scene navigation independently of an architecture or engine. The host supplies scene construction, root attachment and dispatch; dispose before releasing the host.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsTransitioning { get; }` | Gets whether a transition is currently executing. |
| Property | `IEnumerable<ISceneBehavior> Stack { get; }` | Gets a bottom-to-top snapshot of the scene stack. |
| Property | `ISceneBehavior? Current { get; }` | Gets the current scene, or null for an empty stack. |
| Property | `string? CurrentKey { get; }` | Gets the current scene identifier. |
| Method | `bool Contains(string sceneKey)` | Checks whether an identifier exists in the current stack. Returns: Whether the scene is present. |
| Method | `Task StopAsync()` | Closes admission, joins navigation and cleans every scene without user guards. Returns: The shared stop task, including any cleanup errors. |
| Method | `Task<SceneOperationResult> ClearAsync(CancellationToken cancellationToken)` | Clears the stack after all leave guards accept. Returns: The completed transition outcome. |
| Method | `Task<SceneOperationResult> PopAsync(CancellationToken cancellationToken)` | Closes the top scene and resumes the previous one. Returns: The completed transition outcome. |
| Method | `Task<SceneOperationResult> PushAsync(string sceneKey, ISceneEnterParam? param, CancellationToken cancellationToken)` | Pushes a scene while retaining the previous stack. Returns: The completed transition outcome. |
| Method | `Task<SceneOperationResult> ReplaceAsync(string sceneKey, ISceneEnterParam? param, CancellationToken cancellationToken)` | Prepares a scene before clearing the previous stack. Returns: The completed transition outcome. |

### `ISceneTransitionCoordinator` {#type-gframework-game-abstractions-scene-iscenetransitioncoordinator}

`public interface ISceneTransitionCoordinator`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsTransitioning { get; }` | — |
| Method | `Task RunAsync(Func<CancellationToken, Task> transitionAction, bool skipAnimation, CancellationToken cancellationToken)` | — |
| Method | `Task StopAsync()` | — |
| Method | `Task<TResult> RunAsync<TResult>(Func<CancellationToken, Task<TResult>> transitionAction, bool skipAnimation, CancellationToken cancellationToken)` | — |
| Event | `event Action<bool>? TransitioningChanged` | — |

### `ISceneTransitionCurtain` {#type-gframework-game-abstractions-scene-iscenetransitioncurtain}

`public interface ISceneTransitionCurtain`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task CloseAsync(CancellationToken cancellationToken)` | — |
| Method | `Task OpenAsync(CancellationToken cancellationToken)` | — |

### `ISceneTransitionHandler` {#type-gframework-game-abstractions-scene-iscenetransitionhandler}

`public interface ISceneTransitionHandler`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `int Priority { get; }` | — |
| Property | `SceneTransitionPhases Phases { get; }` | — |
| Method | `bool ShouldHandle(SceneTransitionEvent event, SceneTransitionPhases phases)` | — |
| Method | `Task HandleAsync(SceneTransitionEvent event, CancellationToken cancellationToken)` | — |

### `SceneOperationResult` {#type-gframework-game-abstractions-scene-sceneoperationresult}

`public enum SceneOperationResult`

Describes the observable outcome of a completed scene operation.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Applied` | The requested transition changed the scene stack. |
| Field | `NoOp` | The requested stack state already existed. |
| Field | `Rejected` | A guard refused the transition; the scene stack was retained. |

### `SceneTransitionEvent` {#type-gframework-game-abstractions-scene-scenetransitionevent}

`public sealed class SceneTransitionEvent`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SceneTransitionEvent()` | — |
| Property | `ISceneEnterParam? EnterParam { get; init; }` | — |
| Property | `SceneTransitionType TransitionType { get; init; }` | — |
| Property | `string? FromSceneKey { get; init; }` | — |
| Property | `string? ToSceneKey { get; init; }` | — |
| Method | `bool Has(string key)` | — |
| Method | `bool Remove(string key)` | — |
| Method | `bool TryGet<T>(string key, out T value)` | — |
| Method | `T Get<T>(string key, T defaultValue)` | — |
| Method | `void Set<T>(string key, T value)` | — |

### `SceneTransitionHandlerOptions` {#type-gframework-game-abstractions-scene-scenetransitionhandleroptions}

`public class SceneTransitionHandlerOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SceneTransitionHandlerOptions(int TimeoutMs, bool ContinueOnError)` | — |
| Property | `bool ContinueOnError { get; init; }` | — |
| Property | `int TimeoutMs { get; init; }` | — |

## `GFramework.Game.Abstractions.Setting` {#ns-gframework-game-abstractions-setting}

### `IApplyAbleSettings` {#type-gframework-game-abstractions-setting-iapplyablesettings}

`public interface IApplyAbleSettings`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task ApplyAsync(CancellationToken cancellationToken)` | — |

### `IResetApplyAbleSettings` {#type-gframework-game-abstractions-setting-iresetapplyablesettings}

`public interface IResetApplyAbleSettings`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ISettingsData Data { get; }` | — |
| Property | `Type DataType { get; }` | — |

### `IResettable` {#type-gframework-game-abstractions-setting-iresettable}

`public interface IResettable`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void Reset()` | — |

### `ISettingsChangedEvent` {#type-gframework-game-abstractions-setting-isettingschangedevent}

`public interface ISettingsChangedEvent`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `DateTime ChangedAt { get; }` | — |
| Property | `object? Settings { get; }` | — |
| Property | `Type SettingsType { get; }` | — |

### `ISettingsData` {#type-gframework-game-abstractions-setting-isettingsdata}

`public interface ISettingsData`

### `ISettingsModel` {#type-gframework-game-abstractions-setting-isettingsmodel}

`public interface ISettingsModel`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsAcceptingChanges { get; }` | — |
| Property | `bool IsInitialized { get; }` | — |
| Method | `IEnumerable<IResetApplyAbleSettings> AllApplicators()` | — |
| Method | `IEnumerable<ISettingsData> AllData()` | — |
| Method | `ISettingsModel RegisterApplicator<T>(T applicator)` | — |
| Method | `T GetData<T>()` | — |
| Method | `T? GetApplicator<T>()` | — |
| Method | `Task FlushAsync(CancellationToken cancellationToken)` | — |
| Method | `Task InitializeAsync(CancellationToken cancellationToken)` | — |
| Method | `Task RequestSaveAsync(CancellationToken cancellationToken)` | — |
| Method | `Task SaveAllAsync(CancellationToken cancellationToken)` | — |
| Method | `Task StopAsync(CancellationToken cancellationToken)` | — |
| Method | `void DiscardPending()` | — |
| Method | `void Reset<T>()` | — |
| Method | `void ResetAll()` | — |

### `ISettingsSystem` {#type-gframework-game-abstractions-setting-isettingssystem}

`public interface ISettingsSystem`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task ApplyAllAsync(CancellationToken cancellationToken)` | — |
| Method | `Task ApplyAsync<T>(CancellationToken cancellationToken)` | — |
| Method | `Task FlushAsync(CancellationToken cancellationToken)` | — |
| Method | `Task RequestSaveAsync(CancellationToken cancellationToken)` | — |
| Method | `Task ResetAllAsync(CancellationToken cancellationToken)` | — |
| Method | `Task ResetAsync<T>(CancellationToken cancellationToken)` | — |
| Method | `Task SaveAllAsync(CancellationToken cancellationToken)` | — |
| Method | `Task StopAsync(CancellationToken cancellationToken)` | — |
| Method | `void DiscardPending()` | — |

### `SettingsShutdownFlushResult` {#type-gframework-game-abstractions-setting-settingsshutdownflushresult}

`public readonly struct SettingsShutdownFlushResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsShutdownFlushResult(bool Succeeded, int Attempts, bool SkippedDueToWriteProtection, Exception? LastError)` | — |
| Property | `bool SkippedDueToWriteProtection { get; init; }` | — |
| Property | `bool Succeeded { get; init; }` | — |
| Property | `Exception? LastError { get; init; }` | — |
| Property | `int Attempts { get; init; }` | — |

## `GFramework.Game.Abstractions.Setting.Data` {#ns-gframework-game-abstractions-setting-data}

### `AccessibilitySettings` {#type-gframework-game-abstractions-setting-data-accessibilitysettings}

`public class AccessibilitySettings`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AccessibilitySettings()` | — |
| Property | `bool EnableTypewriterText { get; set; }` | — |
| Property | `bool HighContrast { get; set; }` | — |
| Property | `bool ReducedFlash { get; set; }` | — |
| Property | `bool ReducedMotion { get; set; }` | — |
| Property | `bool ShowDamageNumbers { get; set; }` | — |
| Property | `DateTime LastModified { get; set; }` | Inherited documentation. |
| Property | `float ScreenShakeScale { get; set; }` | — |
| Property | `float UiScale { get; set; }` | — |
| Property | `int TextScaleIndex { get; set; }` | — |
| Property | `int Version { get; set; }` | Inherited documentation. |
| Method | `object Clone()` | — |
| Method | `void LoadFrom(ISettingsData source)` | Inherited documentation. |
| Method | `void Reset()` | Inherited documentation. |

### `AudioSettings` {#type-gframework-game-abstractions-setting-data-audiosettings}

`public class AudioSettings`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioSettings()` | — |
| Property | `bool MasterMuted { get; set; }` | — |
| Property | `bool MuteWhenUnfocused { get; set; }` | — |
| Property | `DateTime LastModified { get; set; }` | — |
| Property | `float AmbientVolume { get; set; }` | — |
| Property | `float BgmVolume { get; set; }` | — |
| Property | `float MasterVolume { get; set; }` | — |
| Property | `float SfxVolume { get; set; }` | — |
| Property | `float UiVolume { get; set; }` | — |
| Property | `int Version { get; set; }` | — |
| Method | `object Clone()` | — |
| Method | `void LoadFrom(ISettingsData source)` | — |
| Method | `void Reset()` | — |

### `GraphicsSettings` {#type-gframework-game-abstractions-setting-data-graphicssettings}

`public class GraphicsSettings`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GraphicsSettings()` | — |
| Property | `bool Fullscreen { get; set; }` | — |
| Property | `bool? VSync { get; set; }` | — |
| Property | `DateTime LastModified { get; set; }` | — |
| Property | `int ResolutionHeight { get; set; }` | — |
| Property | `int ResolutionWidth { get; set; }` | — |
| Property | `int Version { get; set; }` | — |
| Property | `int? MaxFps { get; set; }` | — |
| Property | `WindowDisplayMode WindowMode { get; set; }` | — |
| Method | `object Clone()` | — |
| Method | `void LoadFrom(ISettingsData source)` | — |
| Method | `void Reset()` | — |

### `InputBindingsSettings` {#type-gframework-game-abstractions-setting-data-inputbindingssettings}

`public sealed class InputBindingsSettings`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputBindingsSettings()` | — |
| Property | `DateTime LastModified { get; set; }` | — |
| Property | `IDictionary<string, InputBindingDescriptor> Overrides { get; set; }` | — |
| Property | `int Version { get; set; }` | — |
| Method | `object Clone()` | — |
| Method | `void LoadFrom(ISettingsData source)` | — |
| Method | `void Reset()` | — |

### `LocalizationSettings` {#type-gframework-game-abstractions-setting-data-localizationsettings}

`public class LocalizationSettings`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationSettings()` | — |
| Constructor | `LocalizationSettings(LocalizationSettingsOptions? options)` | — |
| Property | `DateTime LastModified { get; set; }` | — |
| Property | `int Version { get; set; }` | — |
| Property | `string DefaultLanguage { get; }` | — |
| Property | `string Language { get; set; }` | — |
| Method | `object Clone()` | — |
| Method | `void LoadFrom(ISettingsData source)` | — |
| Method | `void Reset()` | — |

### `LocalizationSettingsOptions` {#type-gframework-game-abstractions-setting-data-localizationsettingsoptions}

`public sealed class LocalizationSettingsOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationSettingsOptions()` | — |
| Property | `IReadOnlyList<string>? SupportedLanguages { get; init; }` | — |
| Property | `string DefaultLanguage { get; init; }` | — |
| Method | `string ResolveDefaultLanguage()` | — |
| Field | `const string LegacyDefaultLanguage` | — |

### `WindowDisplayMode` {#type-gframework-game-abstractions-setting-data-windowdisplaymode}

`public enum WindowDisplayMode`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `BorderlessFullscreen` | — |
| Field | `ExclusiveFullscreen` | — |
| Field | `Windowed` | — |

## `GFramework.Game.Abstractions.Storage` {#ns-gframework-game-abstractions-storage}

### `IFileStorage` {#type-gframework-game-abstractions-storage-ifilestorage}

`public interface IFileStorage`

### `IScopedStorage` {#type-gframework-game-abstractions-storage-iscopedstorage}

`public interface IScopedStorage`

## `GFramework.Game.Abstractions.UI` {#ns-gframework-game-abstractions-ui}

### `DialogResult<TResult>` {#type-gframework-game-abstractions-ui-dialogresult-1}

`public readonly struct DialogResult<TResult>`

Describes the business outcome of a closed dialog.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DialogResult(bool Accepted, TResult? Value)` | Describes the business outcome of a closed dialog. |
| Property | `bool Accepted { get; init; }` | Whether the view submitted a business result. |
| Property | `TResult? Value { get; init; }` | Submitted value; inspect Accepted before using it. |

### `IUiActionTarget` {#type-gframework-game-abstractions-ui-iuiactiontarget}

`public interface IUiActionTarget`

Optional semantic input handler on a view lease.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task<bool> HandleActionAsync(UiInputAction action, CancellationToken cancellationToken)` | Handles an action after the service has selected its eligible owner. Returns: Whether business logic handled the action. Unhandled captured actions remain consumed. |

### `IUiGuard` {#type-gframework-game-abstractions-ui-iuiguard}

`public interface IUiGuard`

Optional admission and leave policy, evaluated before any destructive state change.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task<bool> CanCloseAsync(UiViewSnapshot view, CancellationToken cancellationToken)` | Checks whether closing the current instance is allowed. Returns: Whether to continue closing. |
| Method | `Task<bool> CanOpenAsync(string routeKey, CancellationToken cancellationToken)` | Checks whether opening the route is allowed. Returns: Whether to continue opening. |

### `IUiHost` {#type-gframework-game-abstractions-ui-iuihost}

`public interface IUiHost`

Owns native mounting, ordering, and focus while the service owns view lifetimes.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `object? CaptureFocus()` | Captures an opaque focus bookmark for restoration after a modal closes. Returns: Bookmark owned by the host, or null if no focus exists. |
| Method | `void Attach(IUiView view, int layer, long order)` | Mounts a hidden view, or reorders a view already attached to this host without remounting its lifecycle. Higher layers and then higher order values are in front. Singleton-window reuse calls this method again. |
| Method | `void Detach(IUiView view)` | Detaches a view without disposing its lease. |
| Method | `void Focus(IUiView view)` | Moves focus to a newly active view using the host's native navigation rules. |
| Method | `void RestoreFocus(object? bookmark)` | Restores a previously captured bookmark if its native target remains valid. |

### `IUiOptionsAwareView` {#type-gframework-game-abstractions-ui-iuioptionsawareview}

`public interface IUiOptionsAwareView`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void ApplyEffectiveOptions(UiRouteOptions options)` | — |

### `IUiService` {#type-gframework-game-abstractions-ui-iuiservice}

`public interface IUiService`

Owns UI state, guarded navigation, window order and cleanup independently of an engine or Architecture. Mutations are serialized; lifecycle callbacks must not await another operation on this service.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `UiSnapshot Snapshot { get; }` | Gets an immutable copy of committed state and operation diagnostics. |
| Method | `bool IsOpen(string routeKey)` | Gets whether at least one open instance with the specified `routeKey` exists on the stack. Returns: `true` when an open instance matches `routeKey`; otherwise `false`. |
| Method | `Task StopAsync()` | Closes admission, joins accepted work, then cleans all instances without guards. Repeated calls share one result. Returns: Completion of cleanup. |
| Method | `Task<bool> DispatchActionAsync(UiInputAction action, CancellationToken cancellationToken)` | Dispatches to the highest eligible capturing view, using normal back behavior for unhandled Cancel. Returns: Whether any view captured the action. |
| Method | `Task<DialogResult<TResult>> ShowDialogAsync<TArgs, TResult>(UiDialogRoute<TArgs, TResult> route, TArgs args, CancellationToken cancellationToken)` | Shows a dialog and waits outside the mutation queue until it closes. Returns: Accepted business value or a dismissed result. |
| Method | `Task<IAsyncDisposable> MountExternalViewAsync(IUiView view, string routeKey, UiRouteOptions? options, CancellationToken cancellationToken)` | Mounts an externally created view directly onto the unified UI stack under an explicit `routeKey` so callers can query `IUiService.IsOpen(string)` or close it via `IUiService.CloseByRouteKeyAsync(string, CancellationToken)`. Returns: An async disposable mount handle whose disposal idempotently unmounts the view. |
| Method | `Task<IAsyncDisposable> MountExternalViewAsync(IUiView view, UiRouteOptions? options, CancellationToken cancellationToken)` | Mounts an externally created view (such as a scene-owned gameplay modal) directly onto the unified UI stack without pre-registering a static route, so it shares modality barriers, pause policies, cancel routing, and focus restoration. Returns: An async disposable mount handle whose disposal idempotently unmounts the view. |
| Method | `Task<UiOperationResult> BackAsync(CancellationToken cancellationToken)` | Closes the top back-enabled window, then the top back-enabled page when no window exists. Returns: Back outcome. |
| Method | `Task<UiOperationResult> ClearAsync(bool includePersistentOverlays, CancellationToken cancellationToken)` | Closes open views after leave guards accept, optionally including routes marked with `UiRouteOptions.PersistentOverlay`. Returns: Clear outcome. |
| Method | `Task<UiOperationResult> ClearAsync(CancellationToken cancellationToken)` | Closes every non-persistent view only if all leave guards accept; routes marked `UiRouteOptions.PersistentOverlay` survive unless explicitly cleared. Returns: Clear outcome. |
| Method | `Task<UiOperationResult> CloseAsync(UiInstanceHandle handle, CancellationToken cancellationToken)` | Closes one owned instance after its leave guards accept. Returns: Close outcome after cleanup. |
| Method | `Task<UiOperationResult> CloseByRouteKeyAsync(string routeKey, CancellationToken cancellationToken)` | Closes the frontmost open instance matching `routeKey` after its leave guards accept. Returns: Close outcome, or `UiOperationStatus.NoOp` when no matching instance is open. |
| Method | `Task<UiOperationResult> PushAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | Pushes a page, hiding the previous page while retaining its navigation history. Returns: Operation outcome and page identity. |
| Method | `Task<UiOperationResult> ReplaceAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | Prepares a page, then replaces page history; independent windows remain open. Returns: Operation outcome and page identity. |
| Method | `Task<UiOperationResult> ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | Shows an independent window, reusing the current instance unless multiple instances are enabled. Returns: Operation outcome and window identity. |
| Method | `Task<UiOperationResult> ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args, UiOpenOptions? openOptions, CancellationToken cancellationToken)` | Shows an independent window with optional per-open presentation overrides (layer, modality, pause, back behavior). Returns: Operation outcome and window identity. |
| Event | `event Action<UiStackSnapshot>? SnapshotChanged` | Occurs when the committed UI stack snapshot changes (including view mount/unmount, presentation recomputation, busy transitions, and shutdown). |

### `IUiView` {#type-gframework-game-abstractions-ui-iuiview}

`public interface IUiView`

An owned native view lease. The service calls lifecycle methods on the host dispatcher and disposes the lease once. Implementations release partial native state if their factory throws before returning the lease.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsAlive { get; }` | Gets whether the underlying view remains valid. |
| Method | `Task CloseAsync(CancellationToken cancellationToken)` | Stops business subscriptions before detachment and disposal; must tolerate partial opening. Returns: Business cleanup completion. |
| Method | `Task OpenAsync(CancellationToken cancellationToken)` | Prepares a mounted, hidden view before state is committed. Returns: Preparation completion. |
| Method | `void SetActive(bool active)` | Changes interaction eligibility independently of visibility and gameplay pause. |
| Method | `void SetVisible(bool visible)` | Changes native visibility without implicitly activating the view. |

### `UiDialogContext<TResult>` {#type-gframework-game-abstractions-ui-uidialogcontext-1}

`public sealed class UiDialogContext<TResult>`

Allows a dialog view to submit one typed result through its owning service.

> Creates a typed dialog context.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiDialogContext(UiInstanceHandle handle, Func<CancellationToken, Task<UiOperationResult>> close, Func<TResult, CancellationToken, Task<UiOperationResult>> complete)` | Allows a dialog view to submit one typed result through its owning service. |
| Method | `Task<UiOperationResult> CompleteAsync(TResult result, CancellationToken cancellationToken)` | Closes this dialog with a business result, completing its waiter after cleanup. Returns: Close outcome. |

### `UiDialogRoute<TArgs, TResult>` {#type-gframework-game-abstractions-ui-uidialogroute-2}

`public class UiDialogRoute<TArgs, TResult>`

A window route whose accepted result is delivered after its view has been cleaned up.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiDialogRoute(string key, UiRouteOptions? options)` | Creates a dialog definition. Dialogs must use window presentation. |

### `UiDialogRoute<TResult>` {#type-gframework-game-abstractions-ui-uidialogroute-1}

`public sealed class UiDialogRoute<TResult>`

A dialog route that opens without caller arguments and yields a typed business result.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiDialogRoute(string key, UiRouteOptions? options)` | A dialog route that opens without caller arguments and yields a typed business result. |

### `UiInputAction` {#type-gframework-game-abstractions-ui-uiinputaction}

`public enum UiInputAction`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Cancel` | — |
| Field | `Confirm` | — |
| Field | `None` | — |

### `UiInputActionMask` {#type-gframework-game-abstractions-ui-uiinputactionmask}

`public enum UiInputActionMask`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Cancel` | — |
| Field | `Confirm` | — |
| Field | `None` | — |

### `UiInstanceHandle` {#type-gframework-game-abstractions-ui-uiinstancehandle}

`public readonly struct UiInstanceHandle`

Identifies an instance within the service that owns its entire lifecycle.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiInstanceHandle(Guid ServiceId, long InstanceId)` | Identifies an instance within the service that owns its entire lifecycle. |
| Property | `Guid ServiceId { get; init; }` | Identity of the owning service, preventing cross-host operations. |
| Property | `long InstanceId { get; init; }` | Monotonic identifier within that service. |

### `UiNoArgs` {#type-gframework-game-abstractions-ui-uinoargs}

`public readonly struct UiNoArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `UiNoArgs Value { get; }` | — |

### `UiOpenOptions` {#type-gframework-game-abstractions-ui-uiopenoptions}

`public sealed class UiOpenOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiOpenOptions()` | — |
| Property | `bool? AllowBack { get; init; }` | — |
| Property | `bool? Modal { get; init; }` | — |
| Property | `bool? PauseWhileVisible { get; init; }` | — |
| Property | `bool? PersistentOverlay { get; init; }` | — |
| Property | `int? Layer { get; init; }` | — |

### `UiOperationResult` {#type-gframework-game-abstractions-ui-uioperationresult}

`public readonly struct UiOperationResult`

Reports an operation's outcome and the affected instance when applicable.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiOperationResult(UiOperationStatus Status, UiInstanceHandle? Handle)` | Reports an operation's outcome and the affected instance when applicable. |
| Property | `UiInstanceHandle? Handle { get; init; }` | Affected instance, if one exists. |
| Property | `UiOperationStatus Status { get; init; }` | Committed, refused, or unchanged outcome. |

### `UiOperationStatus` {#type-gframework-game-abstractions-ui-uioperationstatus}

`public enum UiOperationStatus`

Describes a successfully evaluated operation, separate from failures and cancellation.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Applied` | The requested state change was committed. |
| Field | `NoOp` | The requested state already exists or the target is no longer open. |
| Field | `Rejected` | A guard refused the request without changing state. |

### `UiRoute` {#type-gframework-game-abstractions-ui-uiroute}

`public sealed class UiRoute`

Identifies a registered page or window that opens without caller arguments.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiRoute(string key, UiRouteOptions? options)` | Identifies a registered page or window that opens without caller arguments. |

### `UiRoute<TArgs>` {#type-gframework-game-abstractions-ui-uiroute-1}

`public class UiRoute<TArgs>`

Identifies a registered view and its strongly typed opening arguments.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiRoute(string key, UiRouteOptions? options)` | Creates a stable route definition to register and reuse at call sites. |
| Property | `string Key { get; }` | Gets the stable registration identifier. |
| Property | `UiRouteOptions Options { get; }` | Gets immutable presentation and interaction policy. |

### `UiRouteKind` {#type-gframework-game-abstractions-ui-uiroutekind}

`public enum UiRouteKind`

Determines whether a route participates in page navigation or is an independent window.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Page` | A page in navigation history; only the top page is visible. |
| Field | `Window` | An independent view, such as a HUD, popup, or notification. |

### `UiRouteOptions` {#type-gframework-game-abstractions-ui-uirouteoptions}

`public sealed class UiRouteOptions`

Declares a route's presentation and interaction policy once, independently of its native view. Higher layers appear above lower layers; newer instances win within a layer. Visual order does not imply modality.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiRouteOptions()` | — |
| Property | `bool AllowBack { get; init; }` | Gets whether the default back operation may close this view. |
| Property | `bool AllowFlexiblePresentation { get; init; }` | Gets whether this route may be opened either as a `UiRouteKind.Page` (via Push/Replace) or as an independent `UiRouteKind.Window` (via Show) without registering duplicate routes. |
| Property | `bool AllowMultiple { get; init; }` | Gets whether a window route may have multiple instances. Page pushes always create history entries. |
| Property | `bool BlocksWorldActionInput { get; init; }` | Gets whether visible instances prevent gameplay action input. |
| Property | `bool BlocksWorldPointerInput { get; init; }` | Gets whether visible instances prevent gameplay pointer input. |
| Property | `bool ContinueProcessingWhenPaused { get; init; }` | Gets whether the native view should continue processing while gameplay is paused. |
| Property | `bool Modal { get; init; }` | Gets whether lower visible views lose interaction while this view is open. |
| Property | `bool PauseWhileVisible { get; init; }` | Gets whether visibility owns a pause request, released when hidden or closed. |
| Property | `bool PersistentOverlay { get; init; }` | Gets whether this route represents a persistent gameplay overlay (such as a HUD or status layer) that survives page transitions (`PushAsync`/`ReplaceAsync`) and standard `ClearAsync()` calls until explicitly closed via `CloseAsync`, `ClearAsync(includePersistentOverlays: true)`, or `StopAsync`. Requires `UiRouteOptions.Kind` to be `UiRouteKind.Window` (non-page); configuring `UiRouteOptions.PersistentOverlay` on a... |
| Property | `bool RetainInstance { get; init; }` | Gets whether closing or popping this route retains its underlying native view instance hidden in memory instead of disposing/freeing it, allowing subsequent opens to reuse the same instance. |
| Property | `bool? DismissOnScrimClick { get; init; }` | Gets an optional per-route override controlling whether clicking the backdrop scrim dismisses this view. When `null`, the host's default scrim-dismiss setting is used. |
| Property | `bool? ShowScrim { get; init; }` | Gets an optional per-route override controlling whether a backdrop scrim is rendered behind this view. When `null`, the host defaults to showing a scrim whenever `UiRouteOptions.Modal` is `true`. |
| Property | `int Layer { get; init; }` | Gets the visual layer; higher values appear above lower values. |
| Property | `PauseGroup PauseGroup { get; init; }` | Gets the group affected by the optional pause request. |
| Property | `UiInputActionMask CapturedActions { get; init; }` | Gets semantic actions captured by this route. Cancel defaults to normal back behavior. |
| Property | `UiRouteKind Kind { get; init; }` | Gets whether the route is a page or an independent window. |

### `UiServiceExtensions` {#type-gframework-game-abstractions-ui-uiserviceextensions}

`public static class UiServiceExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task<DialogResult<TResult>> ShowDialogAsync<TResult>(IUiService service, UiDialogRoute<TResult> route, CancellationToken cancellationToken)` | — |
| Method | `Task<UiOperationResult> PushAsync(IUiService service, UiRoute route, CancellationToken cancellationToken)` | — |
| Method | `Task<UiOperationResult> ReplaceAsync(IUiService service, UiRoute route, CancellationToken cancellationToken)` | — |
| Method | `Task<UiOperationResult> ShowAsync(IUiService service, UiRoute route, CancellationToken cancellationToken)` | — |
| Method | `Task<UiOperationResult> ShowAsync(IUiService service, UiRoute route, UiOpenOptions? openOptions, CancellationToken cancellationToken)` | — |

### `UiSnapshot` {#type-gframework-game-abstractions-ui-uisnapshot}

`public sealed class UiSnapshot`

A stable copy of committed UI state, safe to inspect without accessing native objects.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiSnapshot(IReadOnlyList<UiViewSnapshot> Views, bool IsBusy, bool IsStopping)` | A stable copy of committed UI state, safe to inspect without accessing native objects. |
| Property | `bool BlocksWorldActionInput { get; }` | Gets whether visible UI blocks gameplay action input. |
| Property | `bool BlocksWorldPointerInput { get; }` | Gets whether visible UI blocks gameplay pointer input. |
| Property | `bool IsBusy { get; init; }` | Whether a queued operation is currently executing. |
| Property | `bool IsStopping { get; init; }` | Whether admission is closed. |
| Property | `IReadOnlyList<UiViewSnapshot> Views { get; init; }` | Views in mounting order, copied when state changes. |

### `UiStackSnapshot` {#type-gframework-game-abstractions-ui-uistacksnapshot}

`public sealed class UiStackSnapshot`

An immutable snapshot of the unified UI stack state published via `IUiService.SnapshotChanged`, safe to inspect from any thread without touching native UI nodes.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiStackSnapshot(IReadOnlyList<UiViewSnapshot> Views, bool IsBusy, bool IsStopping)` | An immutable snapshot of the unified UI stack state published via `IUiService.SnapshotChanged`, safe to inspect from any thread without touching native UI nodes. |
| Property | `bool BlocksWorldActionInput { get; }` | Gets whether any visible view blocks gameplay action input. |
| Property | `bool BlocksWorldPointerInput { get; }` | Gets whether any visible view blocks gameplay pointer input. |
| Property | `bool HasModal { get; }` | Gets whether at least one visible modal view is currently open on the stack. |
| Property | `bool IsBusy { get; init; }` | Whether a queued mutation operation is currently executing. |
| Property | `bool IsStopping { get; init; }` | Whether service shutdown has closed admission. |
| Property | `IReadOnlyList<UiViewSnapshot> Views { get; init; }` | Open views ordered ascending by `(Layer, Order)`. |
| Property | `UiViewSnapshot? TopVisibleView { get; }` | Gets the frontmost visible view on the stack, or `null` when no view is visible. |
| Method | `UiSnapshot ToUiSnapshot()` | Converts this stack snapshot into a `UiSnapshot`. Returns: Equivalent `UiSnapshot`. |
| Method | `UiStackSnapshot FromSnapshot(UiSnapshot snapshot)` | Creates a `UiStackSnapshot` from an existing `UiSnapshot`. Returns: Equivalent immutable stack snapshot. |

### `UiViewContext` {#type-gframework-game-abstractions-ui-uiviewcontext}

`public class UiViewContext`

Gives a view instance explicit access to its own close operation without global service resolution.

> Creates a context connected to the owning service.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiViewContext(UiInstanceHandle handle, Func<CancellationToken, Task<UiOperationResult>> close)` | Gives a view instance explicit access to its own close operation without global service resolution. |
| Property | `UiInstanceHandle Handle { get; }` | Gets the view instance identity. |
| Method | `Task<UiOperationResult> CloseAsync(CancellationToken cancellationToken)` | Requests normal guarded closure from an event callback, outside lifecycle callbacks. Returns: Close outcome after cleanup. |

### `UiViewSnapshot` {#type-gframework-game-abstractions-ui-uiviewsnapshot}

`public sealed class UiViewSnapshot`

An immutable, engine-independent description of one tracked view.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiViewSnapshot(UiInstanceHandle Handle, string RouteKey, UiRouteOptions Options, bool Visible, bool Active)` | An immutable, engine-independent description of one tracked view. |
| Property | `bool Active { get; init; }` | Current committed interaction eligibility. |
| Property | `bool Visible { get; init; }` | Current committed visibility. |
| Property | `string RouteKey { get; init; }` | Registered route key. |
| Property | `UiInstanceHandle Handle { get; init; }` | Owning service and instance identity. |
| Property | `UiRouteOptions Options { get; init; }` | Immutable route policies. |
