---
title: "UI 路由与对话框"
description: "以强类型路由参数管理分层页面、模态窗口与对话框，并协同暂停栈与语义 UI 输入分发。"
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["UiService", "IUiService", "UiRegistry", "UiRoute", "UiRoute<TArgs>", "UiDialogRoute<TResult>", "UiDialogRoute<TArgs, TResult>", "UiRouteOptions", "UiViewContext", "UiSnapshot"]
difficulty: "intermediate"
---

# UI 路由与对话框 {#overview}

`UiService` 以 UI 框架无关的方式统一管理分层页面、浮动/模态窗口与强类型对话框。所有打开、关闭与回退变更都在宿主 `IGameDispatcher` 上通过串行任务链顺序执行，而等待玩家关闭对话框不会占用变更链——因此可以在模态窗口之上自然弹出嵌套确认框。

```mermaid
flowchart LR
    Caller["调用方 / UiViewContext"] --> Queue["UiService 串行任务链"]
    Queue --> Guards["IUiGuard 准入与关闭守卫"]
    Guards --> Host["IUiHost (在调度器上挂载 / 分层 / 焦点管理)"]
    Queue --> Pause["IPauseStackManager (可选 PauseWhileVisible)"]
    Queue --> Snap["UiSnapshot (无锁读取，用于拦截世界输入)"]
    Input["IUiInputDispatcher / DispatchActionAsync"] --> Queue
```

## 定义路由与注册视图 {#routes}

在共享静态类中集中定义路由令牌，让视图注册与业务调用共享编译期参数与返回值类型：

| 路由令牌 | 用途 | 对应服务调用 |
| --- | --- | --- |
| `UiRoute` | 无参页面或窗口 | `PushAsync`、`ReplaceAsync`、`ShowAsync` |
| `UiRoute<TArgs>` | 带强类型参数的页面或窗口 | `PushAsync`、`ReplaceAsync`、`ShowAsync` |
| `UiDialogRoute<TResult>` | 无参对话框，返回 `DialogResult<TResult>` | `ShowDialogAsync` |
| `UiDialogRoute<TArgs, TResult>` | 带参对话框，返回 `DialogResult<TResult>` | `ShowDialogAsync` |

通过 `UiRouteOptions` 声明渲染层级、模态、返回键允许性、世界动作/指针输入拦截及暂停行为：

<<< ../../../Samples/DodgeTheCreeps/DodgeRoutes.cs{csharp}

将路由与视图工厂登记到 `UiRegistry`；若视图工厂需要从 DI 容器解析依赖，请使用延迟配置重载 `services.AddGameUi((routes, provider) => ..., uiHost, dispatcher)`。

::: tip 避免 `AddGameUi` 中的循环依赖
如果某个视图工厂需要解析本身又依赖 `IUiService` 的服务（例如顶层流程协调器），请在**每个路由的视图工厂 lambda 内部**按需从 `provider` 解析，而不是在 `configureRoutes` 执行期间立即解析。
:::

## 打开、关闭与输入 {#navigation}

构造 `UiService` 时传入 `UiRegistry`、`IUiHost`、`IGameDispatcher` 以及可选的 `IPauseStackManager`（当任一路由声明 `UiRouteOptions.PauseWhileVisible = true` 时必填）。

```csharp
using GFramework.Game.Abstractions.UI;

// 使用强类型参数打开页面或窗口
var hudResult = await uiService.ShowAsync(DodgeRoutes.Hud, 0).ConfigureAwait(false);

// 异步等待强类型模态对话框结果（不阻塞嵌套 UI 操作）
DialogResult<bool> confirmed = await uiService.ShowDialogAsync(
    DodgeRoutes.Confirm,
    () => "放弃未保存的修改？").ConfigureAwait(false);

if (confirmed.Accepted && confirmed.Value)
{
    await uiService.ReplaceAsync(DodgeRoutes.Menu, false).ConfigureAwait(false);
}
```

- **视图内部自控**：视图通过 `UiViewContext` 获取本次实例句柄、关闭自身或提交对话框结果。
- **世界输入拦截**：在玩法输入循环中直接读取无锁快照 `uiService.Snapshot`（`BlocksWorldActionInput`、`BlocksWorldPointerInput` 等），在模态界面可见时阻断世界操作与点击。
- **语义 UI 动作**：通过 `uiService.DispatchActionAsync(UiInputAction)`（或借助[输入动作分发器](./input.md)）将确认、取消/返回与焦点导航交给 UI 栈处理。

## 释放 {#shutdown}

- 让每个视图工厂返回拥有清理职责的视图租约，在关闭或停机时释放原生 UI 节点与视图资源。
- 在生命周期回调之外发起后续导航，避免重入。
- 应用退出时先等待 `uiService.StopAsync()`（或 `DisposeAsync()`）完成，再释放 `IUiHost` 挂载根、`IGameDispatcher` 与 `IPauseStackManager`。

Godot `Control` 挂载示例见[Godot UI](../godot/ui.md)。

## 核心 API 与契约

| 类型 | 命名空间 | 职责 | 线程与所有权 |
| --- | --- | --- | --- |
| `UiService` | `GFramework.Game.UI` | 串行页面/窗口/对话框生命周期、守卫、暂停栈协同与 `Snapshot` 发布 | 所有工厂与宿主回调派发至 `IGameDispatcher`；在关闭/停机前持有视图租约 |
| `UiRegistry` | `GFramework.Game.UI` | 在构建服务前收集路由与视图/对话框工厂注册 | 构造 `UiService` 时复制为内部只读映射 |
| `UiRouteOptions` | `GFramework.Game.Abstractions.UI` | 声明 `Kind`、`Layer`、`Modal`、`AllowBack`、`BlocksWorldActionInput`、`BlocksWorldPointerInput`、`PauseWhileVisible` | 每条路由的不可变策略 |
| `UiSnapshot` | `GFramework.Game.Abstractions.UI` | 当前可见条目与世界输入拦截标志的不可变快照 | 支持玩法循环无锁易失读取（`Volatile.Read`） |
| `IUiHost` | `GFramework.Game.Abstractions.UI` | 引擎特定的节点挂载、层级排序与焦点管理适配 | 由调用方持有，需保持存活直至 `UiService.StopAsync` 完成 |

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "Godot UI", "description": "将 UiService 接入 Godot Control 层级、焦点管理与 PauseStackManager。", "href": "/godot/ui", "badge": "Godot"},
  {"title": "输入绑定与 UI 动作", "description": "将键盘/手柄动作映射为 UiInputAction 并派发至 UiService。", "href": "/game/input", "badge": "输入"},
  {"title": "场景路由", "description": "通过 SceneTransitionCoordinator 在转场帷幕内原子协调 UI 与场景切换。", "href": "/game/scene#transition-coordinator", "badge": "转场"}
]' />
