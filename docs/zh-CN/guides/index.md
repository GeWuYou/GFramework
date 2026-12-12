---
title: "接入指南"
description: "按功能找到 Core、Game、Godot、ECS 和源码生成器的采用路径。"
---

# 接入指南 {#overview}

## 按任务查找接入方式 {#tasks}

| 任务 | 包与运行宿主 | 公开入口与示例 |
| --- | --- | --- |
| 在普通 .NET 应用中启动、停止服务 | 控制台应用或 Worker 安装 `GeWuYou.GFramework.Core` | `Architecture.InitializeAsync`、`DestroyAsync` 和 `AddComponent`。[仅使用 Core 的程序](../core/architecture.md#core-only) · [MinimalApp 示例工程](../../../Samples/MinimalApp) |
| 保留存档原始字节并安全替换文件 | .NET 游戏或工具安装 `GeWuYou.GFramework.Game`，使用 Godot 原生路径时安装 `GeWuYou.GFramework.Godot` | `IStorageBackup.ReadSnapshotAsync` 和 `WriteSnapshotAsync`。[快照与安全写入示例](../game/storage.md#snapshots) · [版本化存档教程](../tutorials/save-system.md) · [Godot 存储路径](../godot/storage.md) · [保存与恢复冒烟示例](../../../Samples/DodgeTheCreeps.Advanced/GameApplication.PersistenceSmoke.cs) |
| 注册 Godot 强类型页面，在关闭或退出场景树时释放订阅 | Godot .NET 工程安装 `GeWuYou.GFramework.Godot` | `RegisterGodotScene<TControl, TArgs>` 和 `IGodotUiLifecycle`。[页面注册与订阅示例](../godot/ui.md#page-subscriptions) · [Godot 原生示例](../../../Samples/GodotIntegration/GettingStarted) |
| 推进固定步、加载内嵌规则或计算网格距离 | 独立 .NET 8+ 模块 Gameplay.Timing、Gameplay.Common、Gameplay.Grid | [时钟策略与规则读取](../core/utility.md) |
| 保护进度文件，确认后重建 | Game | [按读取结果保存](../game/storage.md) |
| 装配 Godot 宿主与隔离验收 | Godot | [运行时注册与截图](../godot/architecture.md) |
| 构造音效、配置总线、绑定按钮 | Godot | [音频与设置](../godot/setting.md) · [按钮反馈](../godot/ui.md) |
| 失效图集元数据与变体 | Godot | [资源缓存](../godot/resource.md) |
| 判断握手和重连状态 | Godot.Networking | [联机接入](../networking/index.md) |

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

| 任务 | 指南 |
| --- | --- |
| 组织服务与应用生命周期 | [Core](../core/index.md) |
| 处理请求与通知 | [CQRS](../core/cqrs.md) |
| 管理内容、存档、场景和 UI | [Game](../game/index.md) |
| 把框架服务接入原生节点 | [Godot](../godot/index.md) |
| 运行面向实体的系统 | [Arch ECS](../ecs/index.md) |
| 在构建时生成胶水代码 | [源码生成器](../source-generators/index.md) |

查看[可运行示例](../tutorials/index.md)，或在出现问题时查阅[故障排查](../troubleshooting.md)。

## 独立开发工具 {#game-tools}

[Godot 游戏开发工具](https://github.com/GeWuYou/GFramework/tree/main/tools/gframework-game-tools) 只需 Python 3.11 及以上版本。
在该工具目录执行以下命令，把固定版本的源码和校验清单安装到已有 dev.py 的工程，并检查文件是否一致。

~~~bash
python3 vendor.py /path/to/game/scripts --version 1.0.1
python3 vendor.py /path/to/game/scripts --version 1.0.1 --check
~~~

用户工程自行指定缓存名、导出预设和冒烟标记。升级前检查版本差异和多余模块，保留受版本控制的配置和许可证。
进程清理需要 Windows 进程句柄或支持 pidfd 的 Linux 环境，无法确认身份时停止操作并保留运行记录。
