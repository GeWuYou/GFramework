---
title: "v3.0.0 Migration Guide"
description: "Breaking changes, package splits, unified localization contracts, System.Text.Json migration, and new capabilities in GFramework v3.0.0."
packages:
  - "GeWuYou.GFramework.Core"
  - "GeWuYou.GFramework.Game"
  - "GeWuYou.GFramework.Game.Yaml"
  - "GeWuYou.GFramework.Godot"
  - "GeWuYou.GFramework.Godot.Yaml"
  - "GeWuYou.GFramework.Gameplay.Grid"
  - "GeWuYou.GFramework.Gameplay.Common"
  - "GeWuYou.GFramework.Networking"
host: ".NET 8/9/10 & Godot 4.8 .NET"
key_apis:
  - "ILocalizationService"
  - "ITableLocalizationService"
  - "LocaleChangedEventArgs"
  - "GuardedSaveWorkflow"
  - "IPeerTransport.TrySend"
  - "GodotConfirmDialog"
difficulty: "intermediate"
---

# GFramework v3.0.0 Migration Guide {#overview}

GFramework `v3.0.0` consolidates core abstractions, removes legacy third-party serialization overhead from runtime packages, fixes confirmed Godot runtime defects, and expands engine-agnostic simulation, networking, Godot UI/camera/typography, and Python tooling capabilities.

## Breaking Changes {#breaking-changes}

### 1. Unified Localization Abstraction (`ILocalizationService`) {#localization}

- **Removed**: `ILocalizationManager` (`GFramework.Core.Abstractions.Localization`) and `GodotLocaleChangedEventArgs` (`GFramework.Godot.Localization`).
- **Added**: Single root contract `ILocalizationService` and `LocaleChangedEventArgs` in `GFramework.Core.Abstractions.Localization`, plus `ITableLocalizationService : ILocalizationService` for table-backed localization (`LocalizationManager`).
- **Godot runtime**: `GodotLocalizationService` now implements `ILocalizationService` directly, pre-registers `if` / `plural` / `compact` formatters, exposes `AvailableLocales`, `TryGet`, and `GetPlural` (`TranslatePlural` on `IGodotTranslationBackend`), and binds `GodotLocalizationSettings` / `GodotSettings` to `ILocalizationService`.
- **Source generator**: `PoLocalizationGenerator` now binds `TypedLocalizationAccessor` / `Typed()` to `ILocalizationService` and emits `LocalizationKeys.AllPrefixes`, `LocalizationKeys.AllKeys`, and `LocalizationKeys.RawKeyPattern`.

```csharp
// Before (v2.x)
ILocalizationManager manager = ...;
manager.SubscribeToLanguageChange(lang => ...);
var service = new GodotLocalizationService(options);

// After (v3.0.0)
ILocalizationService localization = ...; // LocalizationManager or GodotLocalizationService
localization.LocaleChanged += (_, e) => UpdateLocale(e.CurrentLocale);
var title = localization.Get("ui.title");
var count = localization.GetPlural("item.one", "item.many", quantity);
```

### 2. Removal of `Newtonsoft.Json` (Standardized on `System.Text.Json`) {#system-text-json}

- `Newtonsoft.Json` has been completely removed from `GeWuYou.GFramework.Game` and the repository dependency graph.
- `GFramework.Game.Serializer.JsonSerializer` is now backed by `System.Text.Json` (`JsonSerializerOptions`, with `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` default and runtime-type serialization via `value.GetType()`).
- `SaveDataBlock`, `ISaveDocumentCodec`, `JsonSaveDocumentCodec`, `VersionedDocumentStore`, and `UnifiedSettingsFile` now use `System.Text.Json.Nodes.JsonObject` instead of `Newtonsoft.Json.Linq.JObject`.

### 3. Opt-In YAML Packages (`GFramework.Game.Yaml` & `GFramework.Godot.Yaml`) {#yaml-split}

- `YamlDotNet` is no longer a transitive dependency of `GeWuYou.GFramework.Game` or `GeWuYou.GFramework.Godot`.
- YAML configuration loaders (`YamlConfigLoader`, `GameConfigBootstrap`, `GameConfigModule`) and content-pack loaders (`ContentCatalogLoader`, `ContentDocumentParser`) moved to **`GeWuYou.GFramework.Game.Yaml`** (preserving the `GFramework.Game.Config` and `GFramework.Game.Content` namespaces).
- Godot `res://` / `user://` YAML config adapters (`GodotYamlConfig*`) moved to **`GeWuYou.GFramework.Godot.Yaml`** (preserving the `GFramework.Godot.Config` namespace).
- Projects that only use JSON saves/settings no longer pull `YamlDotNet`; projects using YAML config or content packs simply add a `PackageReference` to `GeWuYou.GFramework.Game.Yaml` (and `GeWuYou.GFramework.Godot.Yaml` in Godot hosts).

### 4. Persistence Contracts Without `IData` Constraint {#persistence}

- Dropped the `where TSaveData : IData` generic constraint from `ISaveRepository<TSaveData>`, `SaveRepository<TSaveData>`, `SaveRepositoryOptions<TSaveData>`, `PreparedSave<TSaveData>`, `SaveCommitResult<TSaveData>`, and `SavePreparationRequiredException<TSaveData>`, allowing plain POCO/record DTOs directly.
- Added `GuardedSaveWorkflow<TSaveData>` and `GuardedSaveLoadSnapshot<TSaveData>` for backup-guarded load/migration confirmation flows.

### 5. Networking Transport `TrySend` Contract {#networking}

- Added `PeerSendResult TrySend(TEnvelope envelope, int targetPeerId = NetworkingConstants.BroadcastPeerId, bool reliable = true)` to `IPeerTransport<TEnvelope>` (implemented by `InMemoryPeerTransport`, `GodotEnetPeerTransport`, and `SteamPeerTransport`), returning exact encoded byte counts and per-peer delivery/failure counts without subscribing to failure events.
- `CompressedPacketCodec` now frames Brotli payloads via `ArrayPool<byte>.Shared` and `BrotliEncoder.TryCompress`.

## New Capabilities in v3.0.0 {#new-capabilities}

- **`GFramework.Gameplay.Grid`**: `GridRect`, `GridFootprint`, `SparseGridIndex`, `CopyOnWriteColumnGrid<T>`, and `FlowFieldWorkspace`.
- **`GFramework.Gameplay.Common` & `GFramework.Core`**: `ISimulationTimingSink` / `SimulationTimingScope` / `RuntimePerformanceMonitorTimingSink`, `FrameBudgetGovernor`, `RunLengthCodec`, and `SlashCommandRegistry`.
- **`GFramework.Networking` & `GFramework.Networking.Steam`**: `IHostSeatAuthority.CompactLobbySeats()` + seat metadata, `AuthoritativePeerReplicationTracker`, `SteamLaunchArguments`, and `CreateAndPublishPublicLobbyAsync`.
- **`GFramework.Godot` Runtime Fixes & Controls**:
  - `GodotPerformanceMonitorNode`: disables `_Process` when monitoring is off, resets timestamp on `NotificationApplicationFocusIn`, writes session logs off-thread via bounded `Channel`, adds `AlertFormatter`, `SetMonitoringEnabled`, `ClearBufferedWarningLines`, and `Reset`.
  - `GodotFpsOverlay`: uses `SetAnchorsAndOffsetsPreset` with auto-expanding width and configurable corner, margin, style, font, and formatter.
  - `GodotGraphicsSettings`: adds `InvalidateGeometryCache()`, `GeometryApplyCount`, `ApplyNonGeometry()`, `ApplyScaleWhenSkippingGeometry`, and `ForAdapter(...)`.
  - UI & Input: `UiRouteOptions.AllowFlexiblePresentation`, `UiOpenOptions`, `GodotUiRootOptions` (configurable shield & click-to-dismiss), DI-backed `RegisterGodot*` overloads, themed `GodotConfirmDialog`, `InputRebindOptions.ReservedBindings`, and transactional `InputBindingDraft`.
  - Audio & Acceptance: `BgmTransitionMode.FadeOutGapFadeIn`, optional 2D spatial `AudioStreamPlayer2D` pool, `AudioStemBlendState` / `GodotSynchronizedMusicController`, `IAcceptanceContext`, `AcceptanceFlagSpec` validation, and `AddGodotAcceptance`.
  - Absorbed Controls: `GodotUiLayoutMeasure`, `GodotUiMotion.AnimateCollapsible`, `GodotTopDownCamera2D`, `GodotLocaleFontStack`, `GodotTextScaleCoordinator<TRole, TPreset>`, and `GodotDebugConsoleOverlay`.
- **`gframework-game-tools 1.3.0`**: Added `font_glyph_check`, `dev_probe`, and config-driven `localization_ref_check`.
