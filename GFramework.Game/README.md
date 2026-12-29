# GeWuYou.GFramework.Game

[简体中文](#简体中文) · [English](#english)

## 简体中文

提供引擎无关的游戏基础设施，解决版本化防损坏存档、游戏设置持久化与重置、按键重绑、场景与 UI 路由及纯数据内容包发现问题，核心路径全面兼容 NativeAOT（`IsAotCompatible`）。

- **原子存档与严格能力存储**：`VersionedDocumentStore<T>`（UTF-8 `ReadOnlyMemory<byte>`、`IStorageBackup`、可选 `SaveMigrationGraph` 自动迁移与 `SaveGuardedAsync` / `DeleteGuardedAsync` 指纹守卫）、`IGuardedDocumentSlot<T>` / `GuardedDocumentSlot<T>`、`SaveCatalogStore<TEntry, TPayload>`（支持 `OffloadSerialization`）、`GuardedSaveWorkflow<TProfile, TCheckpoint>`（`AutoSaveDebounceOptions` 防抖重试与高优先级刷盘）、`FileStorage`，以及通过 `ScopedStorage.Create(inner, prefix)` 按底层能力精确派生的 `ScopedStorage` / `BackupScopedStorage` / `ExclusiveBackupScopedStorage`。
- **设置系统与按键重绑**：`UnifiedSettingsDataRepository`（支持损坏文件只读锁存 `LatchReadOnlyOnCorruptLoad`）、`SettingsSystem`（v4.0 `ISettingsSystem.ResetAsync<T>` 仅约束 `ISettingsData` 并自动重应用匹配的应用器）、合并防抖保存 `SettingsModel<TRepository>`（`RequestSaveAsync` / `FlushAsync`）、`AccessibilitySettings` 与 `InputBindingStore`。
- **场景与 UI 路由**：`SceneTransitionCoordinator` 与支持延迟容器解析的 `UiRegistry`（`AddGameUi`）。
- **内容包**：源生成 JSON 解析的 `ContentPackDiscovery`、`ContentPackResolver` 与兼容性账本（桌面代码 Mod 宿主 `GameModHost` 已拆分至独立包 `GeWuYou.GFramework.Game.Modding`）。

本包自动引入 `GeWuYou.GFramework.Core` 与 `GeWuYou.GFramework.Game.Abstractions`。需要代码 Mod 托管时另装 `GeWuYou.GFramework.Game.Modding`，需要 YAML 配置时另装 `GeWuYou.GFramework.Game.Yaml`，需要 Schema 代码生成时另装 `GeWuYou.GFramework.Game.SourceGenerators`，需要 Godot 适配时使用 `GeWuYou.GFramework.Godot`。

[Game 使用手册](https://gewuyou.github.io/GFramework/zh-CN/game/) · [存储与作用域](https://gewuyou.github.io/GFramework/zh-CN/game/storage.html) · [存档与迁移](https://gewuyou.github.io/GFramework/zh-CN/game/data.html) · [设置系统](https://gewuyou.github.io/GFramework/zh-CN/game/setting.html)

## English

Engine-independent, NativeAOT-compatible (`IsAotCompatible`) game infrastructure for corruption-resistant saves, settings persistence and reset, input rebinding, scene/UI routing, and pure-data content packs.

- **Versioned saves & strict-LSP storage**: `VersionedDocumentStore<T>` (UTF-8 `ReadOnlyMemory<byte>`, `IStorageBackup`, optional `SaveMigrationGraph` migration, `SaveGuardedAsync` / `DeleteGuardedAsync`), `IGuardedDocumentSlot<T>` / `GuardedDocumentSlot<T>`, `SaveCatalogStore<TEntry, TPayload>` (with `OffloadSerialization`), `GuardedSaveWorkflow<TProfile, TCheckpoint>` (`AutoSaveDebounceOptions` debounce/retry & immediate flush), `FileStorage`, and `ScopedStorage.Create(inner, prefix)` returning `ScopedStorage`, `BackupScopedStorage`, or `ExclusiveBackupScopedStorage` based on inner capabilities.
- **Settings & input bindings**: `UnifiedSettingsDataRepository` (with `LatchReadOnlyOnCorruptLoad`), `SettingsSystem` (v4.0 `ISettingsSystem.ResetAsync<T>` accepts any `ISettingsData` and reapplies matching applicators), coalesced `SettingsModel<TRepository>` saves (`RequestSaveAsync` / `FlushAsync`), `AccessibilitySettings`, and `InputBindingStore`.
- **Scene & UI routing**: `SceneTransitionCoordinator` and deferred DI route registration via `AddGameUi`.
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

var root = new FileStorage(saveDir, new JsonSerializer());
var slot = ScopedStorage.Create(root, "slot-1");
// Automatically preserves IStorageBackup / IExclusiveSnapshotStorage capabilities.
```
