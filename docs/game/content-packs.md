---
title: "DLC and data mods"
description: "Discover, dependency-sort, patch-merge, and validate game content packs with save-snapshot reconciliation."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Yaml", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["ContentPackDiscovery", "ContentPackResolver", "ContentCatalogLoader", "ContentCatalog", "ContentPackProfile", "ContentHostCompatibility", "ContentLoadPlan", "ContentPackManifest", "PeerContentPackLedger", "PeerContentPackEntry", "PeerContentCompatibilityReport"]
difficulty: "intermediate"
---

# DLC and data mods {#overview}

Content packs allow official DLC and community data mods to add, replace, patch, or remove game data records without recompiling the host or loading arbitrary DLLs. Discovery never auto-enables optional packs: the player profile explicitly selects enabled packs and tie-breaking load order, while the resolver enforces version ranges, dependency ordering, and incompatibilities before a catalog is published.

```mermaid
flowchart LR
    Discover["ContentPackDiscovery (Scan Roots & Fingerprints)"] --> Resolve["ContentPackResolver.Resolve (Profile + Compatibility + Topo Sort)"]
    Resolve --> Plan["ContentLoadPlan (Deterministic Order)"]
    Plan --> Loader["ContentCatalogLoader.LoadAsync (Apply add/replace/patch/remove)"]
    Loader --> Validate["Schema, Reference & Fingerprint Recheck"]
    Validate --> Catalog["ContentCatalog (Tables + Provenance + Snapshot)"]
    Catalog --> Save["JsonSaveDocumentCodec / SaveDocument (Records ContentSnapshot)"]
```

## Choosing between data packs and code mods

| Need | Recommended mechanism | Trust & isolation |
| --- | --- | --- |
| New enemies, items, waves, stats, localization, or balance overrides | Data content pack (`content-pack.json` + YAML/JSON patch files) | Safe declarative data validated against game-owned DTOs and schemas; no code execution |
| New gameplay mechanics, custom systems, or C# hooks | [Code mods and Harmony](./code-mods.md) (`code` block + `IGameMod`) | Executes trusted .NET DLLs with full process permissions after explicit player approval |

## Prepare a pack {#packages}

Each pack lives in its own directory containing a `content-pack.json` manifest. The manifest declares:

- Canonical package ID (used as the namespace prefix for stable IDs) and `major.minor.patch` version.
- Target `GameId`, supported game version range (`GameVersions`), and content API version range (`ContentApiVersions`).
- Required or optional `Dependencies` (with version ranges) and explicit `IncompatiblePackages`.
- Ordered `ContentFiles` containing record operations.

Version ranges follow half-open semantics: **lower endpoints are inclusive and upper endpoints are exclusive** (for example, `>=1.0.0 <2.0.0`). The mandatory base package (`Host.BasePackId`) is always enabled first and cannot depend on optional packages.

## Modify content {#patches}

Assign and reference stable string IDs prefixed by pack ID—for example `base:walker`—rather than positional indices. Each operation file contains a list of operations using `add`, `replace`, `patch`, or `remove`:

```yaml
- op: patch
  table: enemies
  id: base:walker
  value:
    speed: 180
```

| Operation | Effect |
| --- | --- |
| `add` | Introduces a new record under a previously unused ID |
| `replace` | Replaces an existing record in full |
| `patch` | Preserves the record ID, recursively merges nested objects, and replaces arrays and scalars as whole values |
| `remove` | Deletes an existing record |

::: warning Null handling in `patch` operations
Setting a field to `null` inside a `patch` removes that property from the merged object. When you need to store an explicit `null` value, use `replace` with the full record instead.
:::

After all packs in the plan are applied in order, `ContentCatalogLoader` validates every registered table against its game-owned DTO type, optional JSON Schema, and cross-table reference rules. Content files can never specify arbitrary CLR type names.

## Load a game session {#session}

1. Discover installed packs from game-approved directories using `ContentPackDiscovery`.
2. Resolve a deterministic `ContentLoadPlan` by passing discovered packs, the player's `ContentPackProfile` (`EnabledPackages` and `LoadOrder`), and the host's `ContentHostCompatibility` to `ContentPackResolver.Resolve`.
3. Register each extensible table's CLR DTO type, optional schema path, and persistent string ID selector on `ContentCatalogLoader`, then call `LoadAsync(plan)`.
4. Only after `ContentCatalogLoader.LoadAsync` succeeds (including a post-load fingerprint verification ensuring no files were altered between discovery and load), prepare native assets and open gameplay.

```csharp
using GFramework.Game.Abstractions.Content;
using GFramework.Game.Content;

var discovered = await ContentPackDiscovery.DiscoverAsync([baseRoot, dlcRoot, modsRoot])
    .ConfigureAwait(false);

var compatibility = new ContentHostCompatibility
{
    GameId = "my-game",
    GameVersion = "1.2.0",
    ContentApiVersion = "1.0.0",
    BasePackId = "base"
};

var plan = ContentPackResolver.Resolve(discovered, playerProfile, compatibility);

var loader = new ContentCatalogLoader()
    .RegisterTable<EnemyConfig>("enemies", "schemas/enemies.schema.json", static e => e.Id);

var catalog = await loader.LoadAsync(plan).ConfigureAwait(false);
```

### Resolution guarantees

- **No silent omission**: Missing enabled packs, duplicate package IDs, missing required dependencies, version mismatches, or incompatible package pairs throw `ContentLoadException` with a structured `ContentLoadDiagnostic` (`MissingPackage`, `DuplicatePackage`, `HostIncompatible`, `CodeApiIncompatible`, `MissingDependency`, `DependencyVersionMismatch`, `IncompatiblePackages`, `PackageChanged`).
- **Deterministic order**: Dependencies always load before dependents; `ContentPackProfile.LoadOrder` breaks remaining ties deterministically.
- **Provenance tracking**: The resulting `ContentCatalog` retains per-record and per-field source attribution (`ContentSource`), making conflict diagnostics straightforward.

## Save dependencies and recovery {#save-recovery}

<span id="存档依赖与降级恢复"></span>

When persisting a `SaveDocument` via `JsonSaveDocumentCodec` and `VersionedDocumentStore<T>` / `GuardedSaveWorkflow`, every saved slot records a `ContentSnapshot` of enabled pack stamps and versions alongside stable content IDs.

If a player later disables a DLC or removes a mod before resuming that slot:

1. Decode the stored `StorageSnapshot` and compare its `ContentSnapshot` against the active `ContentCatalog` without mutating the save file or live world.
2. Inspect missing/incompatible pack issues and present missing packs or references to the player.
3. Let the game's pure recovery policy decide which missing references to replace or strip.
4. Only after explicit player approval, write a lossless backup of the original `StorageSnapshot` before committing the repaired save.

See [Data and versioned saves](./data.md#load) for the full prepare-and-commit workflow, and the [Godot content extension walkthrough](../tutorials/godot-complete-project.md#content-extension) for a complete integration.

## Entitlement Filtering and Multiplayer Peer Verification {#entitlements-and-peer-ledger}

For games shipping paid DLC or multiplayer mod sessions, filter unauthorized packs during discovery and resolution and verify remote peers against the host's authoritative `ContentLoadPlan` using `PeerContentPackLedger`:

```csharp
using GFramework.Game.Content;

// 1. Filter unauthorized expansions (skipped before hashing in discovery; rejected with MissingEntitlement in resolver)
Func<string, bool> isEntitled = packId => packId == "base" || platform.IsSubscribedApp(MapPackToAppId(packId));
var discovery = ContentPackDiscovery.WithEntitlementFilter(isEntitled);
var discovered = await discovery.DiscoverAsync([baseRoot, dlcRoot]).ConfigureAwait(false);
var plan = ContentPackResolver.Resolve(discovered, playerProfile, compatibility, isEntitled);

// 2. Track advertised peer packs in load order and evaluate strict compatibility on the host
var ledger = new PeerContentPackLedger();
ledger.RecordPeer("peer-2", peerAdvertisedEntries);
var report = ledger.EvaluatePeerCompatibility("peer-2", plan, requireExactFingerprint: true);
if (!report.IsCompatible)
{
    // Inspect MissingPackIds, UnexpectedPackIds, VersionMismatches, FingerprintMismatches, and OrderMismatches
}
```

- **Load-order and deferred-fingerprint safety**: `RecordPeer` preserves the peer's advertised load order so independent packs loaded in opposite order populate `OrderMismatches` and set `IsCompatible = false`. When `requireExactFingerprint: true`, host packs with uncomputed/deferred fingerprints are also rejected rather than treated as verified matches.
- **Compatibility**: `new ContentPackDiscovery(null)` remains unambiguously bound to `ContentPackDiscovery(ContentPackDiscoveryOptions?)` (use `ContentPackDiscoveryOptions.EntitlementPredicate` or `ContentPackDiscovery.WithEntitlementFilter`), and the existing 3-argument `ContentPackResolver.Resolve` overload remains 100% source- and binary-compatible with `v4.0.0`.

## Key APIs and contracts

| Type | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `ContentPackDiscovery` | `GFramework.Game.Content` | Scans approved roots, validates manifests, and computes pack fingerprints | Stateless async helper |
| `ContentPackResolver` | `GFramework.Game.Content` | Validates compatibility/dependencies and topologically sorts enabled packs | Pure static resolver; throws `ContentLoadException` |
| `ContentCatalogLoader` | `GFramework.Game.Content` | Applies patch files, builds typed `IConfigTable`s, and rechecks fingerprints | Single startup owner; registration closes once `LoadAsync` begins |
| `ContentCatalog` | `GFramework.Game.Content` | Immutable session catalog exposing typed tables, `ContentSnapshot`, and provenance | Read-safe after creation |
| `ContentLoadPlan` | `GFramework.Game.Content` | Ordered list of `ContentPack`s for a session | Pass unchanged to `GameModHost.PrepareAsync` and `ContentCatalogLoader.LoadAsync` |

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "Code mods and Harmony", "description": "Add trusted DLL entry points (IGameMod) and optional Harmony patching.", "href": "/game/code-mods", "badge": "Extensibility"},
  {"title": "Data and versioned saves", "description": "Connect ContentCatalog to SaveDocument and GuardedSaveWorkflow for safe downgrade and recovery.", "href": "/game/data#load", "badge": "Persistence"}
]' />
