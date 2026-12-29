---
title: "Game 接口契约"
description: "GeWuYou.GFramework.Game.Abstractions 命名空间速查，覆盖存储、存档、配置、内容包、模组、UI、场景、输入与玩家设置。"
packages:
  - "GeWuYou.GFramework.Game.Abstractions"
  - "GeWuYou.GFramework.Core.Abstractions"
host: "any-dotnet-netstandard21"
key_apis:
  - "ISettingsDataRepository"
  - "IFileStorage"
  - "IConfigRegistry"
  - "IGameMod"
  - "ISceneRouter"
  - "IUiService"
  - "IGameDispatcher"
  - "ISettingsSystem"
difficulty: "intermediate"
---

# Game 接口 {#overview}

`GeWuYou.GFramework.Game.Abstractions`（`netstandard2.1`）定义了由 `GeWuYou.GFramework.Game` 实现、并由 `GeWuYou.GFramework.Godot` 等引擎包桥接的游戏业务与宿主适配契约。

在共享玩法库、自定义引擎适配器或对外公开的模组 API 程序集（例如 `Samples/DodgeTheCreeps.ModApi`）中直接引用此包，即可与 `GodotSharp` 及具体存储/配置实现保持解耦。

```bash
dotnet add package GeWuYou.GFramework.Game.Abstractions
```

**包依赖**：`GeWuYou.GFramework.Core.Abstractions`。

## 命名空间与接口地图 {#namespace-map}

| 命名空间（`GFramework.Game.Abstractions.*`） | 核心公开契约 | 用途 |
| --- | --- | --- |
| `.Config` | `IConfigLoader`、`IConfigRegistry`、`IConfigTable`、`IConfigTable<TKey, TValue>`、`ConfigLoadDiagnostic`、`ConfigLoadException` | 类型化配置加载、主键查询表与结构化加载诊断 |
| `.Content` | `ContentId`、`ContentReference`、`ContentPackManifest`、`ContentPackDependency`、`ContentPackProfile`、`ContentSnapshot`、`ContentLoadDiagnostic` | DLC 与资料型模组的内容包标识、依赖解析与分层快照 |
| `.Modding` | `IGameMod`、`IGameModContext`、`IGameModExtension`、`IGameModServiceScope` | 代码模组入口与受控服务/扩展注册边界 |
| `.Data`、`.Data.Events` | `IData`、`ISettingsDataRepository`、`IDataLocation`、`IDataLocationProvider`、`DataRepositoryOptions`、`DocumentLoadResult<T>`、`DocumentSaveResult`、`IGuardedDocumentSlot<T>`、`DataLoadedEvent<T>`、`DataSavedEvent<T>` | 版本化存档文档、守卫槽位、结构化读写结果与持久化事件 |
| `.Storage` | `IFileStorage`、`IScopedStorage` | 文件与前缀作用域存储抽象（全异步 `IStorage` 与 `StorageSnapshot` 位于 `GFramework.Core.Abstractions.Storage`） |
| `.Scene`、`.Routing` | `ISceneRouter`、`IScene`、`ISceneRoot`、`ISceneBehavior`、`ISceneFactory`、`ISceneRouteGuard`、`ISceneTransitionCoordinator`、`ISceneLoadingProgress`、`IRoute`、`IRouteGuard<TRoute>` | 声明式场景导航、路由守卫与加载进度上报 |
| `.UI` | `IUiService`、`IUiHost`、`IUiView`、`IUiGuard`、`IUiActionTarget`、`UiDialogRoute<TResult>`、`UiDialogRoute<TArgs, TResult>`、`DialogResult<TResult>`、`UiInstanceHandle`、`UiInputAction` | 分层 UI 导航、强类型模态对话框与 UI 动作分发 |
| `.Input` | `IInputBindingStore`、`IInputDeviceTracker`、`IUiInputActionMap`、`IUiInputDispatcher`、`InputActionBinding`、`InputBindingSnapshot`、`InputDeviceContext`、`InputRebindResult` | 可重绑输入映射、键鼠/手柄设备切换与 UI 输入动作 |
| `.Setting`、`.Setting.Data` | `ISettingsSystem`、`ISettingsModel`、`ISettingsSection`、`ISettingsData`、`IApplyAbleSettings`、`AudioSettings`、`GraphicsSettings`、`InputBindingsSettings`、`LocalizationSettings`、`AccessibilitySettings` | 版本化玩家设置分区与宿主应用管线 |
| `.Runtime` | `IGameDispatcher` | 异步/后台任务回到游戏主线程执行的调度边界 |
| `.Asset` | `IAssetRegistry<T>` | 键控运行时资产注册表契约 |

## 典型分层隔离模式 {#separation-pattern}

- **玩法/领域工程**引用 `Game.Abstractions`：通过构造函数注入 `ISceneRouter`、`IUiService`、`IGuardedDocumentSlot<T>`、`IConfigRegistry` 与 `IGameDispatcher` 接口。
- **模组 API 工程**引用 `Game.Abstractions`：将游戏自定义扩展钩子与 `IGameMod`、`IGameModContext` 一起开放给第三方模组，不暴露 Godot 节点类型。
- **Godot 宿主工程**引用 `GeWuYou.GFramework.Game` + `GeWuYou.GFramework.Godot`：在组合根中注册 `GodotFileStorage`、`GodotSceneRoot`、`GodotUiHost` 与 `GodotGameDispatcher` 等具体实现。

## 相关文档 {#related}

- [Game 概览](../game/index.md)
- [代码模组与 Harmony](../game/code-mods.md)
- [抽象契约概览](./index.md)
