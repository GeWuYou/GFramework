---
title: "运行 Godot 示例"
description: "构建、启动并运行 Samples/GodotIntegration 的无头命令行自检，覆盖 UI、场景、暂停、设置、存档与协程。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotUiRoot", "GodotSceneFactory", "GodotPauseHandler", "GodotFileStorage", "GodotInputBindingStore", "GodotLog", "Timing"]
difficulty: "beginner"
---

# 运行 Godot 示例 {#overview}

`Samples/GodotIntegration` 是仓库内置的 Godot 4.8 .NET（`net10.0`）参考集成示例，在同一工程内提供两套场景：
- **完整运行时场景（`Main.tscn`）**：涵盖宿主架构装配（`DemoArchitecture`）、类型化 UI 路由（`DemoUiRoutes`）、场景工厂（`DemoSceneFactory`）、嵌套暂停（`GodotPauseHandler`）、设置与按键重绑（`DemoPreferences`）、存档（`DemoSave`）、ECS 驱动（`DemoEcsSystem`）、日志（`GodotLoggingIntegration`）与协程。
- **最小快速上手场景（`GettingStarted/QuickStart.tscn`）**：聚焦单页面、确认对话框、资源目录与本地诊断包示例，供快速接入指南引用。

## 构建并在编辑器中运行

使用 Godot 4.8 .NET（`net10.0`）与仓库匹配的 .NET SDK，在仓库根目录执行：

```bash
dotnet build Samples/GodotIntegration/GodotIntegration.csproj -c Debug
godot --headless --editor --path Samples/GodotIntegration --import
godot --editor --path Samples/GodotIntegration
```

在编辑器中运行 `Main.tscn`（或直接执行 `godot --path Samples/GodotIntegration`），按以下流程交互体验：
1. 开始新游戏并使用 **WASD** 移动。
2. 按 **Escape** 打开暂停菜单，确认玩法状态冻结。
3. 打开**设置**修改按键绑定，保存后返回主菜单。
4. 关闭并重启示例，选择**继续游戏**，验证保存进度与修改后的按键绑定均正确恢复。

## 命令行自检 {#smoke}

在仓库根目录执行无头自检，即可在不弹窗的情况下验证启动、玩法、暂停、设置、存档与优雅退出：

```bash
godot --headless --path Samples/GodotIntegration -- --smoke
```

如需验证跨进程重启后的存档读取，复制首轮输出的 N 格式 GUID 并传给 `--smoke-continue`：

```bash
godot --headless --path Samples/GodotIntegration -- --smoke-continue=<run-guid>
```

### `Samples/GodotIntegration` 中的其他自检入口

| 命令 | 验证内容 |
| --- | --- |
| `godot --headless --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn -- --quickstart-smoke` | `QuickStartArchitecture` 启动、类型化 `PackedScene` 绑定、绑定失败清理、确认框、`ScorePage` 订阅与音频总线路由 |
| `godot --headless --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn -- --diagnostics-example` | 基于白名单导出本地诊断 ZIP（`summary-only.zip`、`with-save.zip`、`oversized-save.zip`） |

::: tip 想看完整可玩小游戏？
如需学习带内容包、代码模组、存档迁移与分层架构的完整可玩项目，请前往[制作 Godot 小游戏（Dodge the Creeps）](../tutorials/godot-complete-project.md)或[组织进阶 Godot 项目](../tutorials/godot-advanced-project.md)。
:::

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "最小 Godot 接入教程", "description": "逐行拆解 QuickStart.tscn 的单页面与确认对话框接入。", "href": "/tutorials/godot-integration", "badge": "教程" },
  { "title": "Godot 宿主装配", "description": "了解 GodotGameHost、AddGodotGameRuntime 与 GodotAcceptance。", "href": "/godot/architecture", "badge": "宿主" },
  { "title": "制作 Godot 小游戏", "description": "运行并探索包含玩法、UI、存档与模组的 Dodge the Creeps。", "href": "/tutorials/godot-complete-project", "badge": "完整示例" }
]' />
