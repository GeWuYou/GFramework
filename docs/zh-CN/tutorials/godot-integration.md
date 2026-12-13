---
title: "接入 Godot"
description: "构建并运行最小 Godot 4.8 .NET 场景：初始化 GFramework 服务、打开强类型 PackedScene 页面、完成确认对话框并通过无头自检。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["Architecture", "IAsyncArchitectureHost", "GameRuntimeModule", "GodotUiRoot", "UiRegistry", "RegisterGodotScene", "RegisterGodotDialog", "UiDialogContext<TResult>"]
difficulty: "beginner"
---

# 接入 Godot {#overview}

本教程带你运行并逐段理解 `Samples/GodotIntegration/GettingStarted/QuickStart.tscn`——仓库中使用 GFramework 的最小完整 Godot 4.8 .NET 场景。完成后你将掌握宿主如何按序初始化资源组件、挂载 `GodotUiRoot`、打开强类型 `PackedScene` 页面、等待 `bool` 确认对话框结果以及有序关闭服务。

## 前置条件与目标

- **前置条件**：安装 Godot 4.8 .NET（`net10.0`）与仓库匹配的 .NET SDK（参见[安装要求](../getting-started/installation.md#requirements)）。
- **学习目标**：启动可交互的 Godot 场景，理解 `QuickStartArchitecture.cs` 与 `QuickStartConfirm.cs` 的装配边界，并用 `--quickstart-smoke` 完成无头验证。

```mermaid
flowchart LR
    Root["QuickStartRoot (_Ready)"] --> Arch["QuickStartArchitecture.InitializeAsync"]
    Arch --> Res["QuickStartResources (order: -100)"]
    Res --> Start["StartHostAsync -> AttachUiAsync"]
    Start --> Page["打开 PageRoute (QuickStartPage)"]
    Page --> Dialog["打开 ConfirmRoute (UiDialogRoute<string, bool>)"]
    Dialog --> Result["CompleteAsync(true) / CloseAsync()"]
    Result --> Stop["OnStoppingAsync -> UiService.StopAsync -> OnStoppedAsync"]
```

## 构建与运行 {#run}

使用 Godot 4.8 .NET（`net10.0`）和仓库指定的 SDK，从仓库根目录运行：

```bash
dotnet build Samples/GodotIntegration/GodotIntegration.csproj -c Debug
godot --headless --editor --path Samples/GodotIntegration --import
godot --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn
```

窗口打开后按以下流程体验：
1. 页面显示通过业务键 `"welcome"` 从 `QuickStartResources` 读取的资源标题。
2. 点击操作按钮弹出模态确认对话框。
3. 选择 **Accept** 或 **Cancel**，页面状态栏随即更新为 `Confirmed` 或 `Cancelled`。

## 装配服务与视图 {#composition}

`QuickStartRoot` 负责持有导出的 `PackedScene` 与 `GodotUiRoot`，而 `QuickStartArchitecture` 将全部容器访问收敛在组合根中：

- `services.AddComponent<QuickStartResources>(order: -100)` 确保资源在 UI 打开**之前**完成准备。
- `GameRuntimeModule` 登记 `IUiService`，保证停机时先停止 UI 再进入 `OnStoppedAsync` 卸载原生节点。
- `routes.RegisterGodotScene<QuickStartPage, int>` 在页面挂入场景树前绑定依赖；若根节点类型不匹配或绑定抛错，工厂会自动释放新实例。

<<< ../../../Samples/GodotIntegration/GettingStarted/QuickStartArchitecture.cs{csharp}

## 返回结果与关闭 {#dialog}

`RegisterGodotDialog` 将 `UiDialogRoute<string, bool>` 绑定到 `QuickStartConfirm`。对话框无需反向耦合宿主回调，直接通过 `UiDialogContext<bool>` 返回强类型结果（`CompleteAsync(result: true)`）或取消关闭（`CloseAsync()`）。所有按钮事件均通过 `root.RunResponse` 进入宿主错误观测边界。

<<< ../../../Samples/GodotIntegration/GettingStarted/QuickStartConfirm.cs{csharp}

::: tip 严格保持原生停机顺序
注意 `QuickStartArchitecture` 把退出拆为三步：`OnStoppingAsync`（UI 仍存活时停止宿主动作）、`GameRuntimeModule` 停止 `UiService.StopAsync()`、以及 `OnStoppedAsync`（卸载 `GodotUiRoot`）。切勿在 `UiService` 尚未停止时提前释放 `GodotUiRoot`。
:::

## 自检 {#smoke}

在仓库根目录运行自动化无头自检：

```bash
godot --headless --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn -- --quickstart-smoke
```

自检会依次验证页面绑定、场景注册失败后的实例自动释放、确认与取消对话框结果、`ScorePage` 打开期间的订阅清理、音频总线路由以及优雅停机。

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "制作 Godot 小游戏（Dodge the Creeps）", "description": "在完整可玩项目中组合玩法循环、嵌套暂停、设置、存档与模组。", "href": "/tutorials/godot-complete-project", "badge": "下一篇教程" },
  { "title": "Godot 宿主装配", "description": "使用 GodotGameHost 复用启动观测、关闭确认与隔离验收。", "href": "/godot/architecture", "badge": "参考指南" },
  { "title": "挂载 Godot UI", "description": "深入了解 IGodotUiLifecycle、RegisterGodotDialogScene 与 GodotUiMotion。", "href": "/godot/ui", "badge": "UI 指南" }
]' />
