---
title: "场景路由"
description: "通过宿主适配器管理场景栈、路由守卫、生命周期切换以及跨 UI/音频/场景的原子转场帷幕。"
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["SceneRouter", "ISceneRouter", "ISceneFactory", "ISceneRoot", "SceneTransitionCoordinator", "ISceneTransitionCoordinator", "ISceneTransitionCurtain", "GameServiceCollectionExtensions"]
difficulty: "intermediate"
---

# 场景路由 {#overview}

`SceneRouter` 以引擎无关的方式管理游戏场景栈（例如标题界面、主关卡与叠加子关卡）：所有导航请求严格串行化，变更前先校验 `ISceneRouteGuard`，依次执行转场处理器，并将全部挂载与生命周期回调派发到宿主 `IGameDispatcher`。

## 装配路由器 {#setup}

可直接构造 `SceneRouter` 或在组合根通过 `services.AddGameScenes(...)` 注册 `ISceneFactory`、`ISceneRoot` 与 `IGameDispatcher`：

```csharp
using GFramework.Game.Runtime;
using GFramework.Game.Scene;
using Microsoft.Extensions.DependencyInjection;

var dispatcher = new InlineGameDispatcher(); // Godot 宿主中请替换为 GodotGameDispatcher

var services = new ServiceCollection();
services
    .AddGameScenes(sceneFactory, sceneRoot, dispatcher)
    .AddSceneTransitionCoordinator(curtain, defaultSkipAnimation: false, dispatcher: dispatcher);
```

- 纯托管宿主与单元测试可使用 `InlineGameDispatcher`。
- Godot 4.8 项目应接入[Godot 场景适配](../godot/scene.md)与同一主线程调度器。
- 可选的 `ISceneRouteGuard` 与 `ISceneTransitionHandler` / `ISceneAroundTransitionHandler` 应在开始导航前于组合根完成注册。

## 导航 {#navigation}

| 操作 | 调用 | 场景栈变化 |
| --- | --- | --- |
| 替换整个场景栈 | `ReplaceAsync` | 卸载当前活动场景，并将目标场景挂载为唯一栈顶 |
| 保留当前场景并叠加新场景 | `PushAsync` | 挂起当前栈顶场景，在其上方压入新场景 |
| 退出栈顶并恢复下层 | `PopAsync` | 退出并卸载栈顶场景，恢复下层场景运行 |

通过返回的 `SceneOperationResult` 判断守卫是否拒绝导航，而无需将合法拒绝当作异常捕获。

::: warning 避免生命周期内重入并遵循关闭顺序
- 将后续导航安排在场景生命周期回调**之外**，不要在 `OnEnter` / `OnExit` 内部直接重入 `ReplaceAsync` / `PushAsync` / `PopAsync`。
- 应用退出时，先等待路由器停止/释放，再释放 `ISceneRoot`、`ISceneFactory` 与 `IGameDispatcher`。
:::

## 跨层转场协调 {#transition-coordinator}

重大状态切换（例如标题界面 → 对局、对局 → 结算）往往需要在同一块黑幕或着色器扫掠帷幕后原子编排 UI 切换、音频淡出与 `ISceneRouter.ReplaceAsync`。

实现 `ISceneTransitionCurtain`（`CloseAsync` / `OpenAsync`）并通过 `AddSceneTransitionCoordinator` 注册 `SceneTransitionCoordinator`：

```mermaid
sequenceDiagram
    participant Caller as "流程协调方"
    participant Coord as "SceneTransitionCoordinator"
    participant Curtain as "ISceneTransitionCurtain"
    participant Action as "核心切换动作 (UI + 音频 + SceneRouter)"

    Caller->>Coord: RunAsync(action, skipAnimation)
    Coord->>Coord: 队列串行化并拒绝同链路重入
    alt skipAnimation == false
        Coord->>Curtain: 在宿主调度器上执行 CloseAsync(ct)
        Curtain-->>Coord: 遮盖画面并阻断输入
    end
    Coord->>Action: 执行 transitionAction(ct)
    Action-->>Coord: 完成（或抛出异常）
    alt 帷幕已闭幕
        Coord->>Curtain: 在 finally 中保证执行 OpenAsync()
        Curtain-->>Coord: 揭幕并恢复输入
    end
    Coord-->>Caller: 返回结果或传播异常
```

```csharp
using GFramework.Game.Abstractions.Scene;

await transitionCoordinator.RunAsync(async ct =>
{
    await uiService.BackAsync(ct).ConfigureAwait(true);
    await sceneRouter.ReplaceAsync("gameplay", enterParam, ct).ConfigureAwait(true);
    await uiService.ShowAsync(AppRoutes.Hud, initialScore, ct).ConfigureAwait(true);
}, skipAnimation: isHeadlessSmoke).ConfigureAwait(false);
```

`SceneTransitionCoordinator` 提供以下契约保障：

- **严格串行化**：并发调用 `RunAsync` 会排队顺序执行，不会发生转场动画与切场状态交错。
- **拒绝回调重入**：在活动转场回调内部再次调用 `RunAsync` 或 `StopAsync` 会立即抛出 `InvalidOperationException`，避免自锁死锁。
- **确保揭幕**：一旦 `CloseAsync` 成功返回，无论核心切换动作是否抛出异常，协调器都会调用 `OpenAsync` 揭幕，防止画面永久黑屏。
- **无头/冒烟直通**：传入 `skipAnimation: true`（或配置 `defaultSkipAnimation: true`）即可在自动化测试中零延时跳过动画。
- **宿主线程亲和**：注入 `IGameDispatcher`（或由 `AddSceneTransitionCoordinator` 从 DI 解析），确保帷幕动画与场景操作留在引擎主线程。

## 核心 API 与契约

| 类型 | 命名空间 | 职责 | 线程与所有权 |
| --- | --- | --- | --- |
| `SceneRouter` | `GFramework.Game.Scene` | 串行化场景栈导航器（`ReplaceAsync`、`PushAsync`、`PopAsync`） | 所有变更派发至 `IGameDispatcher`；调用方持有 `ISceneFactory` 与 `ISceneRoot` |
| `ISceneTransitionCurtain` | `GFramework.Game.Abstractions.Scene` | 表现层帷幕动画契约（`CloseAsync` / `OpenAsync`） | 调用方持有原生遮罩节点 |
| `SceneTransitionCoordinator` | `GFramework.Game.Scene` | 围绕可选帷幕串行化跨层原子切换 | 拒绝重入；释放帷幕前先等待 `StopAsync` / `DisposeAsync` |

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "Godot 场景", "description": "将 SceneRouter 绑定到 Godot PackedScene 与场景挂载根。", "href": "/godot/scene", "badge": "Godot"},
  {"title": "UI 路由与对话框", "description": "在场景切换时协同管理分层页面、模态窗口与强类型对话框。", "href": "/game/ui", "badge": "UI"}
]' />
