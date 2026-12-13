---
title: "实现嵌套暂停菜单"
description: "配置 PauseStackManager、GodotPauseHandler 与 UiRouteOptions，使暂停页、设置窗和确认框各自独立持有暂停请求。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["PauseStackManager", "GodotPauseHandler", "UiRouteOptions.PauseWhileVisible", "UiRouteOptions.ContinueProcessingWhenPaused", "UiService"]
difficulty: "beginner"
---

# 实现嵌套暂停菜单 {#overview}

当玩家暂停游戏、在暂停页上打开**设置**、再弹出**未保存确认框**并依次关闭时，玩法必须一直保持暂停，直到最后一个持有暂停请求的页面关闭后才能恢复。本教程基于 `Samples/DodgeTheCreeps` 演练如何用 `PauseStackManager` 与 `UiRouteOptions` 可靠实现嵌套暂停。

## 前置条件与目标

- **前置条件**：Godot 4.8 .NET（`net10.0`）以及已接线 `UiService` 和 `GodotUiRoot` 的宿主（见[暂停 Godot 场景树](../godot/pause.md)）。
- **学习目标**：在宿主共享一个 `PauseStackManager` 并登记 `GodotPauseHandler`，配置 `DodgeRoutes.cs` 模态路由策略，验证「暂停 → 设置 → 关闭设置仍暂停 → 返回玩法恢复」全链路。

```mermaid
flowchart LR
    Play["玩法运行中 (暂停计数 = 0)"] --> OpenPause["打开暂停页 (计数 = 1, SceneTree.Paused = true)"]
    OpenPause --> OpenSettings["叠加打开设置窗 (计数 = 2)"]
    OpenSettings --> OpenDialog["弹出未保存确认窗 (计数 = 3)"]
    OpenDialog --> CloseDialog["关闭确认窗 (计数 = 2, 保持暂停)"]
    CloseDialog --> CloseSettings["关闭设置窗 (计数 = 1, 保持暂停)"]
    CloseSettings --> ClosePause["关闭暂停页 (计数 = 0, SceneTree.Paused = false)"]
```

## 第一步：将同一个 `PauseStackManager` 传给 `UiService`

在 Godot 主线程组合根中：
1. 创建一个共享 `PauseStackManager` 并登记 `new GodotPauseHandler(GetTree())`。
2. 把同一个 `PauseStackManager` 实例传给 `new UiService(registry, uiRoot, dispatcher, pauses)`。
3. 确保玩法场景容器为 `ProcessModeEnum.Pausable`（继承 `GodotGameHost` 时自动满足），而宿主根节点与 `GodotUiInputBridge` 为 `ProcessModeEnum.Always`。

## 第二步：在路由定义上声明独立暂停策略

在 `DodgeRoutes.cs` 中，所有模态浮层（`Pause`、`Settings`、`SettingsUnsaved`、`Confirm`、`Content`）共用 `Modal(int layer)` 辅助方法，同时设置 `PauseWhileVisible = true` 与 `ContinueProcessingWhenPaused = true`；而 `Hud` 不设置 `PauseWhileVisible`，因此不会暂停游戏：

<<< ../../../Samples/DodgeTheCreeps/DodgeRoutes.cs{csharp}

- `PauseWhileVisible = true` 让 `UiService` 在路由打开时申请一条 `PauseGroup.Global` 暂停请求，并在关闭时精准释放。
- `ContinueProcessingWhenPaused = true` 让 `GodotUiView` 自动将该视图根节点的 `ProcessMode` 设为 `ProcessModeEnum.Always`，保证场景树暂停期间按钮、滑条与键盘导航仍可交互。

::: warning 切勿在 `UiService.StopAsync()` 之前释放 `PauseStackManager`
宿主退出时务必先等待 `UiService.StopAsync()` 完成，再释放 `PauseStackManager`，确保打开中的暂停路由能在 `SceneTree` 仍有效时有序归还暂停计数。
:::

## 第三步：验证嵌套暂停行为

1. 运行 `Samples/DodgeTheCreeps`（`godot --path Samples/DodgeTheCreeps`）并开始一局新游戏。
2. 按 **Escape** 打开**暂停页**——确认敌人与计分计时器冻结。
3. 在暂停页上打开**设置**，调整设置后关闭（保存或放弃）——确认退回暂停页时玩法**依然暂停**。
4. 点击**继续游戏**（或按 **Escape** 关闭暂停页）——确认玩法平滑恢复。

也可在仓库根目录直接执行无头自检自动化验证：

```bash
godot --headless --path Samples/DodgeTheCreeps -- --smoke
```

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "暂停 Godot 场景树", "description": "了解 GodotPauseHandler 优先级、PauseGroup.Global 与手动暂停作用域。", "href": "/godot/pause", "badge": "参考指南" },
  { "title": "制作 Godot 小游戏", "description": "查看 DodgeApp 如何组合 PauseStackManager、UiService 与设置页。", "href": "/tutorials/godot-complete-project#pause-settings", "badge": "完整示例" },
  { "title": "Core 暂停系统", "description": "学习手动暂停令牌与自定义 IPauseHandler 实现。", "href": "/core/pause", "badge": "Core" }
]' />
