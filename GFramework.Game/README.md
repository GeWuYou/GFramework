# GeWuYou.GFramework.Game

[简体中文](#简体中文) · [English](#english)

## 简体中文

提供引擎无关的游戏基础设施，解决版本化防损坏存档、游戏设置持久化与重置、按键重绑、场景与 UI 路由及纯数据内容包发现问题，核心路径全面兼容 NativeAOT（`IsAotCompatible`）。

- **原子存档与全异步快照存储**：`VersionedDocumentStore<T>`（UTF-8 `ReadOnlyMemory<byte>`、一等 `IStorage` 原始快照、可选 `SaveMigrationGraph` 自动迁移与 `SaveGuardedAsync` / `DeleteGuardedAsync` 指纹守卫）、`IGuardedDocumentSlot<T>` / `GuardedDocumentSlot<T>`、`SaveCatalogStore<TEntry, TPayload>`（支持 UTF-8 字节管线与 `OffloadSerialization`）、通用多槽位 `GuardedSaveWorkflow` 与双槽 `GuardedSaveWorkflow<TProfile, TCheckpoint>`（`AutoSaveDebounceOptions` 防抖重试与高优先级刷盘）、零反射 `JsonSerializer` / `JsonSaveDocumentCodec`、`FileStorage`，以及前缀隔离包装器 `ScopedStorage`。
- **设置系统与按键重绑**：基于 UTF-8 `VersionedDocumentStore` + `SaveMigrationGraph` 的单层 JSON `UnifiedSettingsDataRepository`（支持 `LatchReadOnlyOnCorruptLoad` 与异步 `ClearReadOnlyLatchAsync`）、`SettingsSystem`（`ApplyAllAsync` / `ResetAsync<T>` / `StopAsync` / `DiscardPending`）、合并写盘与关闭生命周期一体化的 `SettingsModel<TRepository>`（`IAsyncDisposable`、`RequestSaveAsync` / `FlushAsync` / `StopAsync` / `DiscardPending`）、`SettingsDraftController<TDraft>`、`AccessibilitySettings` 与 `InputBindingStore`。
- **场景与 UI 路由**：`SceneTransitionCoordinator`、`UiRegistry`（支持延迟容器解析 `AddGameUi`）与 `IUiService` / `UiService`（`MountExternalViewAsync`、`IsOpen`、`CloseByRouteKeyAsync`、`SnapshotChanged`）。
- **内容包**：源生成 JSON 解析的 `ContentPackDiscovery`、`ContentPackResolver` 与兼容性账本（桌面代码 Mod 宿主 `GameModHost` 已拆分至独立包 `GeWuYou.GFramework.Game.Modding`）。

本包自动引入 `GeWuYou.GFramework.Core` 与 `GeWuYou.GFramework.Game.Abstractions`。需要代码 Mod 托管时另装 `GeWuYou.GFramework.Game.Modding`，需要 YAML 配置时另装 `GeWuYou.GFramework.Game.Yaml`，需要 Schema 代码生成时另装 `GeWuYou.GFramework.Game.SourceGenerators`，需要 Godot 适配时使用 `GeWuYou.GFramework.Godot`。

[Game 使用手册](https://gewuyou.github.io/GFramework/zh-CN/game/) · [存储与作用域](https://gewuyou.github.io/GFramework/zh-CN/game/storage.html) · [存档与迁移](https://gewuyou.github.io/GFramework/zh-CN/game/data.html) · [设置系统](https://gewuyou.github.io/GFramework/zh-CN/game/setting.html)

## English

Engine-independent, NativeAOT-compatible (`IsAotCompatible`) game infrastructure for corruption-resistant saves, settings persistence and reset, input rebinding, scene/UI routing, and pure-data content packs.

- **Versioned saves & async-only snapshot storage**: `VersionedDocumentStore<T>` (UTF-8 `ReadOnlyMemory<byte>`, first-class `IStorage` snapshots, optional `SaveMigrationGraph` migration, `SaveGuardedAsync` / `DeleteGuardedAsync`), `IGuardedDocumentSlot<T>` / `GuardedDocumentSlot<T>`, `SaveCatalogStore<TEntry, TPayload>` (UTF-8 pipeline & `OffloadSerialization`), multi-slot `GuardedSaveWorkflow` & dual-slot `GuardedSaveWorkflow<TProfile, TCheckpoint>` (`AutoSaveDebounceOptions` debounce/retry & immediate flush), reflection-free `JsonSerializer` / `JsonSaveDocumentCodec`, `FileStorage`, and prefix-isolated `ScopedStorage`.
- **Settings & input bindings**: single-layer UTF-8 JSON `UnifiedSettingsDataRepository` backed by `VersionedDocumentStore` + `SaveMigrationGraph` (with `LatchReadOnlyOnCorruptLoad` & async `ClearReadOnlyLatchAsync`), `SettingsSystem` (`ApplyAllAsync` / `ResetAsync<T>` / `StopAsync` / `DiscardPending`), coalescing `SettingsModel<TRepository>` (`IAsyncDisposable`, `RequestSaveAsync` / `FlushAsync` / `StopAsync` / `DiscardPending`), `SettingsDraftController<TDraft>`, `AccessibilitySettings`, and `InputBindingStore`.
- **Scene & UI routing**: `SceneTransitionCoordinator`, deferred DI `UiRegistry` (`AddGameUi`), and `IUiService` / `UiService` (`MountExternalViewAsync`, `IsOpen`, `CloseByRouteKeyAsync`, `SnapshotChanged`).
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
