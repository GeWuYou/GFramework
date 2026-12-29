---
title: "Game"
description: "接入静态游戏配置、内容包、代码模组、版本化存档、玩家设置、场景路由、UI、输入与独立玩法规则包。"
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions", "GeWuYou.GFramework.Game.Modding", "GeWuYou.GFramework.Game.SourceGenerators", "GeWuYou.GFramework.Game.Harmony", "GeWuYou.GFramework.Gameplay.Stats", "GeWuYou.GFramework.Gameplay.Timing", "GeWuYou.GFramework.Gameplay.Grid", "GeWuYou.GFramework.Gameplay.Common"]
host: ".NET 10"
key_apis: ["ConfigRegistry", "VersionedDocumentStore<T>", "GuardedSaveWorkflow", "SaveCatalogStore<TEntry, TPayload>", "SettingsModel<TRepository>", "SceneRouter", "UiService", "InputBindingStore", "GameModHost"]
difficulty: "beginner"
---

# Game {#overview}

Game 层提供引擎无关的数据驱动游戏运行时能力：类型化 YAML 配置表、DLC 与模组加载、版本化持久化、玩家设置、场景栈路由、分层 UI 导航、可重绑输入以及独立玩法规则库。

安装 `GeWuYou.GFramework.Game`（目标框架 `net10.0`），并在组合根中接入宿主适配（例如文件系统路径、场景挂载根、UI 宿主或主线程调度器）。Godot 4.8 .NET 项目可配合[Godot 集成](../godot/index.md)使用。

## 包架构

GFramework 将 Game 层拆分为核心运行时包、可选扩展包以及零依赖玩法规则包，确保无头模拟与共享契约程序集只引入真正需要的依赖。

```mermaid
flowchart TD
    CoreAbs["GeWuYou.GFramework.Core.Abstractions (net10.0)"]
    GameAbs["GeWuYou.GFramework.Game.Abstractions (net10.0)"]
    Core["GeWuYou.GFramework.Core (net10.0)"]
    Game["GeWuYou.GFramework.Game (net10.0)"]
    Modding["GeWuYou.GFramework.Game.Modding (net10.0)"]
    Gen["GeWuYou.GFramework.Game.SourceGenerators (Analyzer)"]
    Harmony["GeWuYou.GFramework.Game.Harmony (net10.0)"]
    Godot["GeWuYou.GFramework.Godot (net10.0)"]
    GP["GeWuYou.GFramework.Gameplay.* (Stats / Timing / Grid / Common)"]

    CoreAbs --> GameAbs
    CoreAbs --> Core
    GameAbs --> Game
    Core --> Game
    Game --> Modding
    Modding --> Harmony
    Game --> Godot
    Gen -. "编译期代码生成" .-> Game
```

| NuGet 包 | 目标框架 | 依赖项 | 职责 |
| --- | --- | --- | --- |
| `GeWuYou.GFramework.Game.Abstractions` | `net10.0` | `Core.Abstractions` | 领域库与模组契约共享的接口、DTO、路由定义与事件类型 |
| `GeWuYou.GFramework.Game` | `net10.0` | `Core`、`Game.Abstractions`（内置 `System.Text.Json`，零第三方 JSON/YAML 依赖） | 内容包、全异步存储、存档、设置、场景、UI 与输入 |
| `GeWuYou.GFramework.Game.Modding` | `net10.0` | `Game`、`Game.Abstractions` | 隔离桌面代码模组宿主（`GameModHost`、`CodeModAdmission`、`GameModLoadContext`） |
| `GeWuYou.GFramework.Game.Yaml` | `net10.0` | `Game`、`YamlDotNet` | 按需安装的 Schema 校验 YAML 配置加载器与内容包目录加载器 |
| `GeWuYou.GFramework.Game.SourceGenerators` | Roslyn 分析器（`netstandard2.0`） | 仅编译期 | 根据 `schemas/*.schema.json` 生成强类型配置记录、配置表与 `[GenerateSettingsData]` |
| `GeWuYou.GFramework.Game.Harmony` | `net10.0` | `Game.Modding`、`Lib.Harmony` | 桌面代码模组可选的 Harmony 补丁扩展（`HarmonyModExtension`） |
| `GeWuYou.GFramework.Gameplay.Stats` | `net10.0` | 无 | 零堆分配的有序属性修饰求值与 `StatContainer` |
| `GeWuYou.GFramework.Gameplay.Timing` | `net10.0` | 无 | 确定性 `FixedTimestepClock`、`InputBuffer<T>` 与 `CoyoteTime` |
| `GeWuYou.GFramework.Gameplay.Grid` | `net10.0` | 无 | 整数坐标 `GridPoint`、距离度量与四邻域遍历 |
| `GeWuYou.GFramework.Gameplay.Common` | `net10.0` | 无 | `GameplayTag`、`EmbeddedRules`、`EventBuffer`、`DeterministicSeed`、`DeterministicRandom` 与 `ShuffleBag<T>` |

::: tip 渐进式按需接入
无需一次性接入全部子系统。所有 Game 运行时服务（`ConfigRegistry`、`VersionedDocumentStore<T>`、`GuardedSaveWorkflow`、`SaveCatalogStore<TEntry, TPayload>`、`SettingsSystem`、`SceneRouter`、`UiService`、`InputBindingStore`）均通过构造函数显式接收依赖，既可直接实例化，也可接入标准 DI 或 `Architecture`。
:::

## 子系统指南

| 任务 | 指南 | 核心公开 API |
| --- | --- | --- |
| 定义并加载类型化 YAML 配置表 | [类型化配置](./config-system.md) · [VS Code 配置工具](./config-tool.md) | `YamlConfigLoader`、`ConfigRegistry`、`GameConfigBootstrap` |
| 通过 DLC 与资料型模组扩展内容 | [DLC 与资料型模组](./content-packs.md) | `ContentPackDiscovery`、`ContentPackResolver`、`ContentCatalogLoader` |
| 加载可信桌面 DLL 代码模组 | [代码模组与 Harmony](./code-mods.md) | `IGameMod`、`GameModHost`、`HarmonyModExtension` |
| 持久化版本化文档与多槽位存档 | [数据与版本化存档](./data.md) | `VersionedDocumentStore<T>`、`GuardedDocumentSlot<T>`、`GuardedSaveWorkflow`、`SaveCatalogStore<TEntry, TPayload>` |
| 管理本地文件与逐字节备份 | [文件存储](./storage.md) · [JSON 序列化](./serialization.md) | `FileStorage`、`ScopedStorage`、`InMemoryStorage`、`StorageSnapshot`、`JsonSerializer` |
| 加载、应用与合并写入玩家偏好 | [玩家设置](./setting.md) | `SettingsModel<TRepository>`、`SettingsSystem`、`UnifiedSettingsDataRepository` |
| 管理场景栈与跨层转场帷幕 | [场景路由](./scene.md) | `SceneRouter`、`SceneTransitionCoordinator`、`ISceneTransitionCurtain` |
| 管理页面、模态窗口与强类型对话框 | [UI 路由与对话框](./ui.md) | `UiService`、`UiRegistry`、`UiRoute<TArgs>`、`UiDialogRoute<TArgs, TResult>` |
| 重绑动作并派发语义 UI 输入 | [输入绑定与 UI 动作](./input.md) | `InputBindingStore`、`IInputBindingStore`、`IUiInputDispatcher` |
| 引入零引擎玩法规则包 | [独立玩法规则包总览](./gameplay-packages.md) · [游戏属性求值](./gameplay-stats.md) | `StatEvaluator`、`FixedTimestepClock`、`GridPoint`、`DeterministicRandom` |

## 组合根接线示例

`GFramework.Game.Runtime.GameServiceCollectionExtensions` 提供标准 `Microsoft.Extensions.DependencyInjection` 扩展方法，用于集中装配暂停栈、UI、场景路由与转场协调器：

```csharp
using GFramework.Game.Data;
using GFramework.Game.Runtime;
using GFramework.Game.Serializer;
using GFramework.Game.Storage;
using Microsoft.Extensions.DependencyInjection;

var storage = new FileStorage("GameData", new JsonSerializer(AppJsonContext.Default), ".json");
var dispatcher = new InlineGameDispatcher(); // Godot 宿主中请替换为 GodotGameDispatcher

var services = new ServiceCollection();
services
    .AddDocumentStorage(storage)
    .AddGamePause()
    .AddGameScenes(sceneFactory, sceneRoot, dispatcher)
    .AddGameUi((routes, provider) => RegisterRoutes(routes, provider), uiHost, dispatcher)
    .AddSceneTransitionCoordinator(curtain, defaultSkipAnimation: false, dispatcher: dispatcher);
```

::: warning 资源所有权
宿主传入的适配器实例（`IStorage`、`ISceneFactory`、`ISceneRoot`、`IUiHost`、`IGameDispatcher`、`ISceneTransitionCurtain`）由调用方保留所有权。关闭应用时，应先停止 `IUiService`、`ISceneRouter` 与 `ISceneTransitionCoordinator`，再释放原生节点根、调度器与底层存储。
:::

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "类型化游戏配置", "description": "通过 JSON Schema 与源生成器构建强类型 YAML 配置表并启用热重载。", "href": "/game/config-system", "badge": "数据"},
  {"title": "数据与版本化存档", "description": "使用 SHA-256 指纹守卫文档或支持版本迁移与备份的槽位存档仓库。", "href": "/game/data", "badge": "持久化"},
  {"title": "独立玩法规则包总览", "description": "在纯 C# 领域层或无头模拟中独立接入 Stats、Timing、Grid 与 Common。", "href": "/game/gameplay-packages", "badge": "零引擎"},
  {"title": "Godot 集成", "description": "将 Game 层服务接入 Godot 4.8 的场景树、Control UI、存储与 InputMap。", "href": "/godot/index", "badge": "引擎"}
]' />
