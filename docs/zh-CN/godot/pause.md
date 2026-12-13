---
title: "暂停 Godot 场景树"
description: "通过 GodotPauseHandler 将 PauseStackManager 的引用计数嵌套暂停请求同步到 Godot SceneTree.Paused。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Core", "GeWuYou.GFramework.Game"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotPauseHandler", "PauseStackManager", "PauseGroup", "UiRouteOptions.PauseWhileVisible", "UiRouteOptions.ContinueProcessingWhenPaused"]
difficulty: "beginner"
---

# 暂停 Godot 场景树 {#overview}

直接手写 `GetTree().Paused = true` 在多个菜单叠加时极易出错（例如在**暂停页**之上打开**设置窗口**，关闭设置时若直接设为 `false`，就会在暂停页还开着时误恢复游戏）。`GFramework.Godot.Pause.GodotPauseHandler` 将引用计数的 `PauseStackManager` 接到 `SceneTree.Paused`，确保只有当**所有**全局暂停请求都释放后，玩法才恢复运行。

```mermaid
sequenceDiagram
    participant Game as "玩法场景 (Pausable)"
    participant UI as "UiService (暂停页 + 设置窗)"
    participant Stack as "PauseStackManager (Global)"
    participant Handler as "GodotPauseHandler (SceneTree)"
    UI->>Stack: "打开暂停页 (PauseWhileVisible = true, 计数 0 -> 1)"
    Stack->>Handler: "OnPauseStateChanged(Global, true) -> SceneTree.Paused = true"
    UI->>Stack: "叠加打开设置窗 (PauseWhileVisible = true, 计数 1 -> 2)"
    Note over Handler: "保持暂停状态 (计数 = 2)"
    UI->>Stack: "关闭设置窗 (计数 2 -> 1)"
    Note over Game: "暂停页仍打开，玩法保持冻结"
    UI->>Stack: "关闭暂停页 (计数 1 -> 0)"
    Stack->>Handler: "OnPauseStateChanged(Global, false) -> SceneTree.Paused = false"
```

## 接线 `GodotPauseHandler`

在 Godot 主线程为宿主共享的 `PauseStackManager` 注册一个 `GodotPauseHandler`，并将同一个 `PauseStackManager` 传入 `UiService`：

```csharp
using GFramework.Core.Pause;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.UI;
using GFramework.Godot.Pause;

var pauses = new PauseStackManager();
pauses.RegisterHandler(new GodotPauseHandler(GetTree(), logger));

var ui = new UiService(registry, uiRoot, dispatcher, pauses);
```

- `GodotPauseHandler` 的 `Priority` 为 `0`，且**仅响应 `PauseGroup.Global`** 来切换 `SceneTree.Paused`。其余分组（如自定义玩法或音频暂停组）不会冻结整棵 `SceneTree`，方便组合细粒度暂停处理器。
- 对打开期间需要暂停玩法的 UI 路由，在 `UiRouteOptions` 上同时设置 `PauseWhileVisible = true` 与 `ContinueProcessingWhenPaused = true`。`GodotUiView` 会在 `ContinueProcessingWhenPaused` 为 `true` 时自动将视图根节点的 `ProcessMode` 设为 `ProcessModeEnum.Always`，否则将 `Inherit` 视图设为 `ProcessModeEnum.Pausable`。
- 继承 `GodotGameHost` 时，宿主自身为 `ProcessModeEnum.Always`，而承载玩法场景的 `SceneMountRoot` 默认为 `ProcessModeEnum.Pausable`，玩法节点无需额外配置即可响应全局暂停。
- 需要由玩法逻辑直接触发暂停（过场动画、窗口失焦、引导弹窗）时，通过 `PauseStackManager` 获取暂停令牌或作用域，并在 `using` 块或 `finally` 中释放。

::: warning 停机顺序要求
宿主退出时，请务必先等待 `UiService` 与 `SceneRouter` 停止，**再**释放 `PauseStackManager`，确保持有暂停令牌的 UI 路由能在 `SceneTree` 仍有效时有序归还暂停计数。
:::

## 核心 API 与契约

| 类型 / 成员 | 命名空间 | 线程要求 | 行为说明 |
| --- | --- | --- | --- |
| `GodotPauseHandler(SceneTree, ILogger<GodotPauseHandler>?)` | `GFramework.Godot.Pause` | Godot 主线程 | 实现 `IPauseHandler`（`Priority = 0`），将 `PauseGroup.Global` 映射到 `SceneTree.Paused`。 |
| `PauseStackManager` | `GFramework.Core.Pause` | 宿主主线程 | 引用计数的嵌套暂停栈，供 `UiService` 与玩法逻辑共享。 |
| `UiRouteOptions.PauseWhileVisible` | `GFramework.Game.Abstractions.UI` | 路由配置 | 路由可见期间自动持有一次 `PauseGroup.Global` 暂停请求。 |
| `UiRouteOptions.ContinueProcessingWhenPaused` | `GFramework.Game.Abstractions.UI` | 路由配置 | 指示 `GodotUiView` 将节点 `ProcessMode` 设为 `Always`，暂停期间仍可响应输入。 |

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "实现嵌套暂停菜单教程", "description": "在 Dodge the Creeps 中完整演练 暂停页 -> 设置窗 -> 返回玩法。", "href": "/tutorials/pause-system", "badge": "教程" },
  { "title": "Core 暂停系统", "description": "了解 PauseGroup、手动暂停令牌、作用域与自定义 IPauseHandler 优先级。", "href": "/core/pause", "badge": "Core" },
  { "title": "挂载 Godot UI", "description": "配置模态遮罩、ProcessMode 解析与 GodotUiInputBridge。", "href": "/godot/ui", "badge": "UI" },
  { "title": "Godot 宿主装配", "description": "查看 GodotGameHost 如何隔离 Always 宿主与 Pausable 场景容器。", "href": "/godot/architecture", "badge": "宿主" }
]' />
