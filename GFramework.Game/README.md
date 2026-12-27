# Game

[简体中文](#简体中文) · [English](#english)

## 简体中文

为游戏项目添加类型化配置、内容包、模组、存档、设置、输入、场景与 UI。安装 Game 后从项目需要的服务和宿主适配开始。

`GFramework.Game` 会安装 `GFramework.Core` 和 `GFramework.Game.Abstractions`，并提供 `VersionedDocumentStore<T>`（支持指纹守卫写入 `SaveGuardedAsync`、独占新建 `IExclusiveSnapshotStorage`、可选后台 `OffloadSerialization` 与指纹守卫删除 `DeleteGuardedAsync`）、`GuardedDocumentSlot<T>`、`SaveCatalogStore<TEntry, TPayload>`、`GuardedSaveWorkflow<TProfile, TCheckpoint>`、`InMemoryStorage`、严格区分能力边界的 `ScopedStorage` / `BackupScopedStorage` / `ExclusiveBackupScopedStorage`（推荐通过 `ScopedStorage.Create` 按底层能力构造）、`DefaultSettingsLocationProvider`、支持损坏文件只读锁存（`DataRepositoryOptions.LatchReadOnlyOnCorruptLoad`）的 `UnifiedSettingsDataRepository`、`AccessibilitySettings`、`SettingsDraftController<TDraft>`、`SettingsSystem`（`ResetAsync<T>` 仅约束 `ISettingsData` 并自动应用匹配的已注册应用器）、`SettingsModel<TRepository>` 合并保存（`RequestSaveAsync` / `FlushAsync`）、`InputBindingStore`、`SceneTransitionCoordinator`（`AddSceneTransitionCoordinator`）以及支持延迟容器解析的 `AddGameUi(Action<UiRegistry, IServiceProvider>, ...)`。共享接口的项目可直接引用契约包。需要从 JSON Schema 生成配置类型时加入 `GFramework.Game.SourceGenerators`，需要将场景、UI 或存储接到 Godot 时选择 `GFramework.Godot`，需要为代码模组提供 Harmony 补丁时加入 `GFramework.Game.Harmony`。

`GFramework.Game` 已启用 `IsAotCompatible`（并向 `GFramework.Game.Abstractions` 声明裁剪与 AOT 元数据）：`JsonSaveDocumentCodec` 支持注入 `IJsonTypeInfoResolver` / `JsonSerializerContext` 与自定义 `JsonSerializerOptions`，`GFramework.Game.Serializer.JsonSerializer` 优先使用 `JsonTypeInfo` 零反射路径，`ContentPackDiscovery` 使用源生成上下文解析清单，设置快照克隆不再依赖 `Expression.Compile()`；运行时代码模组加载入口 `GameModHost.PrepareAsync` 已显式标注 `[RequiresUnreferencedCode]` 与 `[RequiresDynamicCode]`。

[查看使用说明](https://gewuyou.github.io/GFramework/zh-CN/game/)

## English

Add typed configuration, content packs, mods, saves, settings, input, scenes, and UI to a game. Install Game and compose the services and host adapters your project requires.

`GFramework.Game` brings in `GFramework.Core` and `GFramework.Game.Abstractions`, and provides `VersionedDocumentStore<T>` (with guarded save `SaveGuardedAsync`, atomic exclusive creation via `IExclusiveSnapshotStorage`, optional background `OffloadSerialization`, and fingerprint-guarded delete `DeleteGuardedAsync`), `GuardedDocumentSlot<T>`, `SaveCatalogStore<TEntry, TPayload>`, `GuardedSaveWorkflow<TProfile, TCheckpoint>`, `InMemoryStorage`, strict-LSP scoped wrappers `ScopedStorage` / `BackupScopedStorage` / `ExclusiveBackupScopedStorage` (constructed via `ScopedStorage.Create`), `DefaultSettingsLocationProvider`, `UnifiedSettingsDataRepository` with corrupt-load read-only latching (`DataRepositoryOptions.LatchReadOnlyOnCorruptLoad`), `AccessibilitySettings`, `SettingsDraftController<TDraft>`, `SettingsSystem` (`ResetAsync<T>` accepts any `ISettingsData` type and reapplies matching applicators), coalesced settings saving on `SettingsModel<TRepository>` (`RequestSaveAsync` / `FlushAsync`), `InputBindingStore`, `SceneTransitionCoordinator` (`AddSceneTransitionCoordinator`), and deferred route registration via `AddGameUi(Action<UiRegistry, IServiceProvider>, ...)`. Reference the contract package directly from a project that shares interfaces. Add `GFramework.Game.SourceGenerators` for typed configuration from JSON Schema, use `GFramework.Godot` for Godot scene, UI, or storage adapters, and add `GFramework.Game.Harmony` for code mod patches.

`GFramework.Game` ships with `IsAotCompatible` enabled (with trim/AOT assembly metadata on `GFramework.Game.Abstractions`): `JsonSaveDocumentCodec` accepts an `IJsonTypeInfoResolver` / `JsonSerializerContext` or `JsonSerializerOptions`, `GFramework.Game.Serializer.JsonSerializer` prefers `JsonTypeInfo` without reflection, `ContentPackDiscovery` parses manifests via a source-generated context, and settings snapshot cloning no longer relies on `Expression.Compile()`. Dynamic code mod loading via `GameModHost.PrepareAsync` is explicitly annotated with `[RequiresUnreferencedCode]` and `[RequiresDynamicCode]`.

[Read the guide](https://gewuyou.github.io/GFramework/game/)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Game
```

Use `SaveGuardedAsync` with a previous load result to guard creation and replacement. [Document storage](https://github.com/GeWuYou/GFramework/blob/main/docs/zh-CN/game/storage.md).
