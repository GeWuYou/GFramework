---
title: "任务速查与接入指南"
description: "按开发任务定位 Core、CQRS、Game、Gameplay.*、Godot 4.8、联机网络、Arch ECS 与静态分析器的公开入口，并将文档固定到发布标签。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Networking", "GeWuYou.GFramework.Ecs.Arch", "GeWuYou.GFramework.Analyzers"]
host: ".NET 10 & Godot 4.8 .NET"
key_apis: ["Architecture", "AddComponent", "ICqrsRuntime", "StorageSnapshot", "VersionedDocumentStore", "GuardedSaveWorkflow", "GodotGameHost", "IGodotUiLifecycle", "ArchRuntime"]
difficulty: "intermediate"
---

# 任务速查与接入指南 {#overview}

从具体的开发任务出发，快速定位所需安装的 NuGet 包、公开入口以及可运行的仓库示例。

## 按任务查找接入方式 {#tasks}

| 任务 | 包与运行宿主 | 公开入口与示例 |
| --- | --- | --- |
| 在普通 `.NET` 应用中启动、停止服务 | 控制台、Worker 或测试宿主安装 `GeWuYou.GFramework.Core` | `Architecture.InitializeAsync`、`DestroyAsync`、`AddComponent<T>`。[仅使用 Core 的程序](../core/architecture.md#core-only) · [MinimalApp 示例工程](../../../Samples/MinimalApp) |
| 使用带 DI 作用域的强类型命令、查询、通知与流 | `GeWuYou.GFramework.Cqrs` + `GeWuYou.GFramework.Cqrs.SourceGenerators` | `ICqrsRuntime`、`IRequest<TResponse>`、`IPipelineBehavior<TRequest, TResponse>`。[CQRS 管道指南](../core/cqrs.md#pipeline) |
| 加载 Schema 校验的 YAML 配置、DLC 内容包或代码模组 | `GeWuYou.GFramework.Game`（按需叠加 `Game.SourceGenerators` / `Game.Harmony`） | 强类型配置加载器、`ContentPack`、Harmony 补丁桥接。[类型化游戏配置](../game/config-system.md) · [DLC 与资料型模组](../game/content-packs.md) · [代码模组与 Harmony](../game/code-mods.md) |
| 保留存档原始字节、防止写入损坏并在确认后提交迁移 | `GeWuYou.GFramework.Game`（使用 Godot 原生 `user://` 路径时安装 `GeWuYou.GFramework.Godot`） | `IStorage.ReadSnapshotAsync`、`WriteSnapshotAsync`、`VersionedDocumentStore<T>`、`GuardedSaveWorkflow`、`SaveCatalogStore<TEntry, TPayload>`。[快照与安全写入](../game/storage.md#snapshots) · [版本化存档教程](../tutorials/save-system.md) · [Godot 存储路径](../godot/storage.md) · [保存与恢复冒烟源码](../../../Samples/DodgeTheCreeps.Advanced/GameApplication.PersistenceSmoke.cs) |
| 管理游戏场景切换、分层 UI 页面与确认对话框 | `GeWuYou.GFramework.Game`（引擎无关）或 `GeWuYou.GFramework.Godot` | 场景路由、UI 路由与对话框栈。[场景路由](../game/scene.md) · [UI 路由与对话框](../game/ui.md) |
| 计算属性加成、推进固定步长、读取内嵌 JSON 规则或网格距离 | 独立 `.NET 10` 包：`Gameplay.Stats`、`Gameplay.Timing`、`Gameplay.Common`、`Gameplay.Grid` | 零 DI 与引擎依赖。[独立玩法规则包总览](../game/gameplay-packages.md) · [游戏属性求值（Stats）](../game/gameplay-stats.md) · [通用工具与时钟](../core/utility.md) |
| 装配 Godot 4.8 宿主、主线程调度与隔离验收运行 | `GeWuYou.GFramework.Godot`（`net10.0`，Godot 4.8 `.NET`） | `GodotGameHost`、`IGameDispatcher`、`GodotHostLifecycle`。[宿主装配与截图验收](../godot/architecture.md) · [Godot 最小接入教程](../tutorials/godot-integration.md) |
| 注册 Godot 强类型页面并在关闭或退出场景树时释放订阅 | `GeWuYou.GFramework.Godot`（`net10.0`，Godot 4.8 `.NET`） | `RegisterGodotScene<TControl, TArgs>`、`IGodotUiLifecycle`。[页面注册与订阅示例](../godot/ui.md#page-subscriptions) · [Godot 原生示例](../../../Samples/GodotIntegration/GettingStarted) |
| 配置音频总线、玩家设置、按钮反馈与图集资源缓存失效 | `GeWuYou.GFramework.Godot`（`net10.0`，Godot 4.8 `.NET`） | 音频/设置适配、图集与变体缓存失效。[音频与设置](../godot/setting.md) · [按钮反馈](../godot/ui.md) · [资源缓存](../godot/resource.md) |
| 基于 ENet 或 Steamworks 构建带主机席位权威的多人联机 | `GeWuYou.GFramework.Networking` + `GeWuYou.GFramework.Godot.Networking`（`net10.0`）和/或 `GeWuYou.GFramework.Networking.Steam`（`net10.0`） | 席位权威、零反射 JSON 编解码、ENet 对等适配器、Steam 传输与大厅平台。[联机网络与传输适配](../networking/index.md) · [联机同步实践](../best-practices/multiplayer.md) |
| 运行带三阶段更新与宿主线程调度的 Arch ECS 系统 | `GeWuYou.GFramework.Ecs.Arch`（`net10.0`） | `ArchEcsModule`、`ArchRuntime`、`AddArch(..., hostContext)`。[Arch ECS 接入](../ecs/arch.md) |
| 将现有 v4.x 项目升级至 v5.0.0 | 全部 v5.0.0 运行时、生成器、分析器与 `gframework-game-tools v2.0.0`（`net10.0`） | 破坏性变更清单、97 条统一 `GF_*` 诊断 ID 映射表与逐项迁移步骤。[v5.0.0 迁移指南](./migration-v5.md) |
| 在编译期约束文件规模、命名空间分层、组合根边界与句柄释放 | `GeWuYou.GFramework.Analyzers`（仅消费项目，零运行时依赖） | 通过 `.editorconfig` 配置 `GF_Size_*`、`GF_Arch_*`、`GF_Life_*`、`GF_Config_*`。[静态分析器指南](../analyzers/index.md) |

## 将指南固定到依赖版本 {#pinning}

先确认项目实际解析的依赖版本。在 GitHub 打开对应发布标签下的本指南，沿相对链接查看同一版本的文档和示例。此文档站展示已部署的文档版本，可能早于或晚于项目依赖。以 GitHub 标签下的内容核对 API 和包兼容性。

将这一条入口放到项目协作说明。将 `<tag>` 换成经核实、已包含任务索引的发布标签，并以项目实际安装的包版本为准。

```text
涉及 GFramework 的服务启停、存档持久化或清理、Godot 页面注册或订阅生命周期时，从 https://github.com/GeWuYou/GFramework/blob/<tag>/docs/zh-CN/guides/index.md 查找任务。
先核对本项目实际解析的包、运行宿主和已有本地示例。遵循本项目约定，使用已安装版本提供的公开 API。
```

任务索引尚未随包发布时，可固定到包含索引的文档提交。同时记录该提交核对过的包标签，按包标签查看版本相关源码。维护本地副本时，可以将这一条入口指向固定在相同标签或提交的工作副本中的指南。

<a id="legacy-1-1-0" name="legacy-1-1-0"></a>

升级时先查看发布说明，更新固定入口，再检查受该版本影响的调用点。

### 使用 1.1.0 版本

[v1.1.0 指南首页](https://github.com/GeWuYou/GFramework/blob/v1.1.0/docs/zh-CN/guides/index.md)提供模块导航。以下是该标签下三个任务的直达入口。

- **Core**：[应用装配](https://github.com/GeWuYou/GFramework/blob/v1.1.0/docs/zh-CN/core/architecture.md)和 [MinimalApp 示例工程](https://github.com/GeWuYou/GFramework/tree/v1.1.0/Samples/MinimalApp)。
- **Game**：[文件存储](https://github.com/GeWuYou/GFramework/blob/v1.1.0/docs/zh-CN/game/storage.md)、[保存与恢复冒烟示例](https://github.com/GeWuYou/GFramework/blob/v1.1.0/Samples/DodgeTheCreeps.Advanced/GameApplication.PersistenceSmoke.cs)和 [Godot 存储路径](https://github.com/GeWuYou/GFramework/blob/v1.1.0/docs/zh-CN/godot/storage.md)。
- **Godot**：[界面注册与生命周期](https://github.com/GeWuYou/GFramework/blob/v1.1.0/docs/zh-CN/godot/ui.md)、[原生快速开始示例](https://github.com/GeWuYou/GFramework/tree/v1.1.0/Samples/GodotIntegration/GettingStarted)及其[注册冒烟示例](https://github.com/GeWuYou/GFramework/blob/v1.1.0/Samples/GodotIntegration/GettingStarted/QuickStartSmoke.cs)。

## 按模块浏览 {#modules}

| 模块 | 指南 |
| --- | --- |
| 应用装配、DI、事件总线、状态、协程、资源租约 | [Core 基础框架](../core/index.md) |
| 强类型请求、通知、流与 DI 管道行为 | [CQRS](../core/cqrs.md) |
| 配置、内容包、代码模组、存档、场景、UI 与 `Gameplay.*` | [Game 业务与玩法系统](../game/index.md) |
| Godot 4.8 `.NET` 宿主、场景、UI、输入、信号、资源与设置 | [Godot 4.8 集成](../godot/index.md) |
| 主机席位权威、JSON 编解码、ENet 与 Steamworks 传输/大厅 | [联机网络与传输适配](../networking/index.md) |
| 原生 Arch ECS 生命周期与帧性能快照 | [Arch ECS](../ecs/index.md) |
| 编译期枚举、配置、CQRS 与 Godot 代码生成 | [源码生成器](../source-generators/index.md) |
| 编译期规模、分层、组合根与生命周期静态规则 | [静态分析器](../analyzers/index.md) |
| 配套 VS Code 配置工具与 Python Godot 开发工具集 | [开发工具集](../tools/index.md) |

查看[可运行示例](../tutorials/index.md)、阅读[AI 辅助开发与爬取接入](../ai-docs.md)，或在排查异常时查阅[故障排查](../troubleshooting.md)。

## 独立开发工具 {#game-tools}

GFramework 提供两套与 C# 运行时包完全解耦的配套开发工具：

- **Godot 游戏开发工具（`tools/gframework-game-tools`）**：零强制外部依赖的 Python 3.11+ 标准安装 wheel 与声明式 `gft` CLI，覆盖固定版本的 `.NET`/Godot 工具链解析、Linux Xvfb 隔离截图与 UI 可读性审计、导出版本盖章、多域 `.po` 本地化校验、自动打标以及快照发布。
- **VS Code 配置工具（`gframework-config-tool`）**：面向游戏配置表的可视化 JSON Schema + YAML 编辑器。

当前 wheel 安装方式、`game_tools.toml` 配置、`gft` CLI 用法及模块说明请参见[开发工具集](../tools/index.md)，或浏览[工具源码目录](https://github.com/GeWuYou/GFramework/tree/main/tools/gframework-game-tools)。
