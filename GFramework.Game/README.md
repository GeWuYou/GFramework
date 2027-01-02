# GeWuYou.GFramework.Game

[简体中文](#简体中文) · [English](#english)

## 简体中文

提供引擎无关的游戏基础设施，解决版本化防损坏存档、游戏设置持久化与重置、按键重绑、场景与 UI 路由及纯数据内容包发现问题，核心路径全面兼容 NativeAOT（`IsAotCompatible`）。

- **原子存档与全异步快照存储**：`VersionedDocumentStore<T>`（UTF-8 `ReadOnlyMemory<byte>`、一等 `IStorage` 原始快照、`VersionedDocumentStoreOptions<T>` 兼容读取版本反序列化后增量迁移快路径、可选 `SaveMigrationGraph`（`TryPlan` + 同步原地迁移步骤）与 `SaveGuardedAsync` / `DeleteGuardedAsync` 指纹守卫）、`AotJsonDocumentCodec`（零反射 UTF-8 根版本预检编解码与宽松中文转义）、`CoalescedCheckpointSlot<T>`（开箱即用防抖合并检查点门面与 `.bak`/`.corrupt` 侧车保护）、`IGuardedDocumentSlot<T>` / `GuardedDocumentSlot<T>`、`SaveCatalogStore<TEntry, TPayload>`、通用多槽位 `GuardedSaveWorkflow` 与双槽 `GuardedSaveWorkflow<TProfile, TCheckpoint>`、零反射 `JsonSerializer` / `JsonSaveDocumentCodec`、`FileStorage` 与前缀隔离包装器 `ScopedStorage`。
- **设置系统与按键重绑**：基于 UTF-8 `VersionedDocumentStore` + `SaveMigrationGraph` 的单层 JSON `UnifiedSettingsDataRepository`（支持 `LatchReadOnlyOnCorruptLoad` 与异步 `ClearReadOnlyLatchAsync`）、`SettingsSystem`（`ApplyAllAsync` / `ResetAsync<T>` / `StopAsync` / `DiscardPending`）、合并写盘与关闭生命周期一体化的 `SettingsModel<TRepository>`（`IAsyncDisposable`、`RequestSaveAsync` / `FlushAsync` / `StopAsync` / `DiscardPending`）、`SettingsDraftController<TDraft>`、`AccessibilitySettings`、`InputBindingStore` 与零反射跨设备提示符展开器 `InputPromptTokenExpander` / `InputPromptTokenOptions`。
- **场景与 UI 路由与无头布局**：`SceneTransitionCoordinator`、`UiRegistry`（支持延迟容器解析 `AddGameUi`）、`IUiService` / `UiService`（`MountExternalViewAsync`、`IsOpen`、`CloseByRouteKeyAsync`、`SnapshotChanged`），以及引擎无关的 `UiListDiffPlanner<TKey>`、`CollectionFilterPaginator` / `CollectionFilterPaginator<T>` 与 `DockedCardLayoutSolver`。
- **内容包**：源生成 JSON 解析的 `ContentPackDiscovery`、`ContentPackResolver` 与兼容性账本（桌面代码 Mod 宿主 `GameModHost` 已拆分至独立包 `GeWuYou.GFramework.Game.Modding`）。

本包自动引入 `GeWuYou.GFramework.Core` 与 `GeWuYou.GFramework.Game.Abstractions`。需要代码 Mod 托管时另装 `GeWuYou.GFramework.Game.Modding`，需要 YAML 配置时另装 `GeWuYou.GFramework.Game.Yaml`，需要 Schema 代码生成时另装 `GeWuYou.GFramework.Game.SourceGenerators`，需要 Godot 适配时使用 `GeWuYou.GFramework.Godot`。

[Game 使用手册](https://gewuyou.github.io/GFramework/zh-CN/game/) · [存储与作用域](https://gewuyou.github.io/GFramework/zh-CN/game/storage.html) · [存档与迁移](https://gewuyou.github.io/GFramework/zh-CN/game/data.html) · [设置系统](https://gewuyou.github.io/GFramework/zh-CN/game/setting.html)

## English

Engine-independent, NativeAOT-compatible (`IsAotCompatible`) game infrastructure for corruption-resistant saves, settings persistence and reset, input rebinding, scene/UI routing, and pure-data content packs.

- **Versioned saves & async-only snapshot storage**: `VersionedDocumentStore<T>` (UTF-8 `ReadOnlyMemory<byte>`, first-class `IStorage` snapshots, `VersionedDocumentStoreOptions<T>` additive fast-path via `IsCompatibleReadVersion` / `PostDeserializeMigrate`, optional `SaveMigrationGraph` with non-throwing `TryPlan` and synchronous in-place steps, `SaveGuardedAsync` / `DeleteGuardedAsync`), `AotJsonDocumentCodec` (source-generated UTF-8 root-version pre-check codec and relaxed UTF-8 escaping), `CoalescedCheckpointSlot<T>` (turnkey debounced coalescing checkpoint facade with `.bak`/`.corrupt` sidecars), `IGuardedDocumentSlot<T>` / `GuardedDocumentSlot<T>`, `SaveCatalogStore<TEntry, TPayload>`, multi-slot `GuardedSaveWorkflow` & dual-slot `GuardedSaveWorkflow<TProfile, TCheckpoint>`, reflection-free `JsonSerializer` / `JsonSaveDocumentCodec`, `FileStorage`, and prefix-isolated `ScopedStorage`.
- **Settings & input bindings**: single-layer UTF-8 JSON `UnifiedSettingsDataRepository` backed by `VersionedDocumentStore` + `SaveMigrationGraph` (with `LatchReadOnlyOnCorruptLoad` & async `ClearReadOnlyLatchAsync`), `SettingsSystem` (`ApplyAllAsync` / `ResetAsync<T>` / `StopAsync` / `DiscardPending`), coalescing `SettingsModel<TRepository>` (`IAsyncDisposable`, `RequestSaveAsync` / `FlushAsync` / `StopAsync` / `DiscardPending`), `SettingsDraftController<TDraft>`, `AccessibilitySettings`, `InputBindingStore`, and reflection-free `InputPromptTokenExpander` / `InputPromptTokenOptions`.
- **Scene, UI routing & headless layout**: `SceneTransitionCoordinator`, deferred DI `UiRegistry` (`AddGameUi`), `IUiService` / `UiService` (`MountExternalViewAsync`, `IsOpen`, `CloseByRouteKeyAsync`, `SnapshotChanged`), plus engine-free `UiListDiffPlanner<TKey>`, `CollectionFilterPaginator` / `CollectionFilterPaginator<T>`, and `DockedCardLayoutSolver`.
- **Content packs**: source-generated JSON `ContentPackDiscovery`, `ContentPackResolver`, and compatibility ledgers (desktop code-mod hosting via `GameModHost` lives in `GeWuYou.GFramework.Game.Modding`).

Transitively includes `GeWuYou.GFramework.Core` and `GeWuYou.GFramework.Game.Abstractions`. Add `GeWuYou.GFramework.Game.Modding` for isolated code mods, `GeWuYou.GFramework.Game.Yaml` for YAML configs, `GeWuYou.GFramework.Game.SourceGenerators` for schema codegen, or `GeWuYou.GFramework.Godot` for Godot 4 adapters.

[Game Manual](https://gewuyou.github.io/GFramework/game/) · [Storage & Scoping](https://gewuyou.github.io/GFramework/game/storage.html) · [Saves & Migration](https://gewuyou.github.io/GFramework/game/data.html) · [Settings](https://gewuyou.github.io/GFramework/game/setting.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Game
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

var root = new FileStorage(saveDir, new JsonSerializer(MyAppJsonContext.Default));
var slot = new ScopedStorage(root, "slot-1");
// First-class IStorage snapshot methods work across all storage implementations.
```
