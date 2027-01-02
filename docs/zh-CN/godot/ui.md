---
title: "挂载 Godot UI"
description: "用普通 Control PackedScene 搭建类型化页面与对话框路由，通过 GodotUiRoot、GodotUiView、IGodotUiLifecycle、IGodotUiActivation 与 IGodotUiInitialFocus 管好层级、模态遮罩、焦点与订阅生命周期。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotUiRoot", "GodotUiRootOptions", "GodotUiView", "GodotUiRegistrationExtensions", "IGodotUiLifecycle", "IGodotUiActivation", "IGodotUiInitialFocus"]
difficulty: "intermediate"
---

# 挂载 Godot UI {#overview}

几乎每个 Godot 团队在做到第五个界面时都会遇到同一团乱麻：暂停菜单盖住了 HUD，但玩家用鼠标依然点穿到底层按钮；确认框关闭后，手柄焦点不知去向；玩家打开一次背包又关掉，结果下次加分时报错 `ObjectDisposedException`——因为上一次打开页面时注册的事件监听忘了退订。

`GeWuYou.GFramework.Godot` 的 UI 适配层让你**继续用普通的 Godot `Control` 场景（`PackedScene`）排版与写交互**，无需继承任何框架基类或手写样板提供者，而把层级栈、模态遮罩、输入屏蔽、初始焦点与回退恢复、暂停联动以及打开期订阅清理交给 `UiService` + `GodotUiRoot` + `GodotUiView` 统一托管。

## 何时使用与何时不要使用 {#when-to-use}

- **适合使用**：拥有多层级页面/弹窗（主菜单、HUD、背包、设置、暂停、确认框）、需要手柄/键盘焦点栈恢复、或者需要和 `PauseStackManager` 联动暂停玩法的正式游戏。
- **不要过度使用**：依附在世界坐标上的敌人头顶血条、伤害飘字或纯粹由场景内部局部控制的提示标签——这类随世界节点生灭的微元素直接挂在对应 2D/3D 节点下（或使用 [视觉特效与世界飘字](./vfx.md)），不必进全局 `UiService` 路由表。

::: info UI 体系专题拆分导航
本页聚焦**UI 架构、路由注册、生命周期与订阅边界**；其余原生交互组件与扩展子系统已拆分为独立手册，方便按需直达：
- 输入桥接、焦点恢复、手柄图标、安全区、多语言绑定、确认框、轻提示、浮层与轻量动效 → [UI 输入与组件](./ui-components.md)
- 着色器预热、MSAA 探测、子视口烘焙与分辨率同步 → [Godot 渲染与视口](./rendering.md)
- 俯视 2D 相机运镜与镜头创伤震动 → [Godot 相机与镜头震动](./camera.md)
:::

```mermaid
flowchart LR
    Reg["RegisterGodotScene / RegisterGodotDialogScene"] --> Inst["实例化 PackedScene 并校验根节点类型"]
    Inst --> Bind["在游离节点上执行绑定 (失败则立即 Free)"]
    Bind --> Mount["GodotUiRoot.Attach (CanvasLayer + 可选 ModalShield)"]
    Mount --> Open["IGodotUiLifecycle.OpenAsync (已挂载且隐藏)"]
    Open --> Show["SetVisible(true) -> SetActive(true) -> 聚焦 IGodotUiInitialFocus"]
    Show --> Close["CloseAsync() 或节点 _ExitTree()"]
    Close --> Dispose["GodotUiRoot.Detach -> GodotUiView.DisposeAsync (QueueFree)"]
```

## 创建宿主与注册路由 {#host}

在 Godot 主线程上先把 `GodotUiRoot` 挂入场景树，再用同一个 `IGameDispatcher` 构造 `UiService`，最后把路由和原生视图工厂登记到 `UiRegistry`。如果某些页面打开时需要自动暂停游戏，把同一个 `PauseStackManager` 传给 `UiService` 即可。

<<< ../../../Samples/GodotIntegration/GettingStarted/QuickStartArchitecture.cs{csharp}

如果你想允许玩家点击模态框背后的半透明遮罩直接关闭当前窗口，可以在组合根里配置 `GodotUiRoot.Options` 并关联 `UiService`：

```csharp
using GFramework.Game.Abstractions.UI;
using GFramework.Godot.UI;
using Godot;

public static class UiRootSetup
{
    public static void ConfigureModalShield(GodotUiRoot uiRoot, IUiService uiService)
    {
        uiRoot.UiService = uiService;
        uiRoot.Options = new GodotUiRootOptions
        {
            ModalShieldColor = new Color(0f, 0f, 0f, 0.6f),
            ClickShieldToDismissModal = true,
        };
    }
}
```

### 选择合适的路由注册方法 {#registration-helpers}

使用 `RegisterGodotScene<TControl, TArgs>` 可以把强类型参数与回调绑定到指定根类型的 `PackedScene`。例如快速入门中 `root.PageScene` 绑定 `QuickStartPage`：

```csharp
routes.RegisterGodotScene<QuickStartPage, int>(QuickStartRoot.PageRoute, root.PageScene, (page, _, _) =>
    page.Configure(resources.Get("welcome"), root.RequestConfirmation));
```

按路由签名选择对应的扩展方法（均支持额外传入 `IServiceProvider` 的 DI 重载）：

| 路由类型 | `PackedScene` 场景注册 | 纯代码工厂注册 |
| --- | --- | --- |
| 无参页面 `UiRoute` | `RegisterGodotScene(route, scene, bind)` / `RegisterGodotScene<TControl>(route, scene, bind)` | `RegisterGodot(route, create)` |
| 带参页面 `UiRoute<TArgs>` | `RegisterGodotScene<TArgs>(route, scene, bind)` / `RegisterGodotScene<TControl, TArgs>(route, scene, bind)` | `RegisterGodot<TArgs>(route, create)` |
| 无参对话框 `UiDialogRoute<TResult>` | `RegisterGodotDialogScene<TResult>(route, scene, bind)` / `RegisterGodotDialogScene<TControl, TResult>(route, scene, bind)` | `RegisterGodotDialog<TResult>(route, create)` |
| 带参对话框 `UiDialogRoute<TArgs, TResult>` | `RegisterGodotDialogScene<TArgs, TResult>(route, scene, bind)` / `RegisterGodotDialogScene<TControl, TArgs, TResult>(route, scene, bind)` | `RegisterGodotDialog<TArgs, TResult>(route, create)` |
| 内置确认框 `UiDialogRoute<ConfirmDialogArgs, bool>` / `<ConfirmDialogArgs, ConfirmDialogChoice>` | — | `RegisterGodotConfirmDialog(route, options)` |
| 保留实例路由 `UiRoute` / `UiRoute<TArgs>` | — | `RegisterGodotRetained(routeKey, instance, options, ownsControl)` / `RegisterGodotRetained(route, instance, onBind, ownsControl)` / `RegisterGodotRetained(route, create, onRebind, ownsControl)` |

你也可以在 lambda 参数里显式标出类型，让编译器自动推断泛型，例如 `(QuickStartPage page, int args, UiViewContext context) => ...`。

::: warning 挂载前绑定回调约束
工厂每次打开路由时都会校验实例化出的根节点类型，并在节点**进入场景树之前**调用绑定回调。如果根节点类型不匹配或回调抛错，工厂会立刻释放新建节点，不会留下孤儿对象。
- 切勿在绑定回调中创建 `Tween` 或调用 `GodotUiMotion`；依赖节点入树的工作应放到 `_Ready()` 或 `IGodotUiLifecycle.OpenAsync`。
- 绑定回调中不要手动 `AddChild`，保持游离态把所有权交给 `GodotUiRoot` 与 `GodotUiView`。
:::

### 保留实例视图（Retained Views）与所有权边界 {#retained-views}

对于需要反复开关且希望保留滚动位置或局部子控件状态的重型面板（例如背包、设置页），请通过 `UiRegistry.RegisterRetained(...)`（工厂创建的保留视图）或 `RegisterGodotRetained(...)`（调用方持有的既有 `Control`）注册保留实例路由；普通 `UiRegistry.Register(...)` 会拒绝启用 `RetainInstance = true` 的路由，以确保保留视图始终具备有效的关闭上下文与重开重绑入口：

- **弹出 / 关闭语义**：调用 `BackAsync()`、`CloseAsync()` 或 `ClearAsync()` 时，视图仅执行 `SetActive(false)`、`SetVisible(false)` 与 `CloseAsync()` 并释放暂停令牌，**不会**被 `Detach` 或 `QueueFree()`；再次打开时直接复用同一实例，首次创建时捕获的 `UiViewContext.CloseAsync` 也会自动指向当次活跃句柄，并通过 `onBind` / `RegisterRetained` 的重绑回调刷新最新参数与 `UiViewContext`。
- **所有权与停机清理**：通过 `RegisterGodotRetained(..., instance, ..., ownsControl: false)`（默认）传入的既有 `Control` 仍由调用方拥有——`UiService.StopAsync()` 时宿主仅卸载、恢复原始 `MouseFilter` / `FocusMode` 并隐藏，不会调用 `QueueFree()`。显式传入 `ownsControl: true`（或使用按需工厂重载 `RegisterGodotRetained(route, create, onRebind, ownsControl: true)`）可将释放权移交框架，使 `UiService.StopAsync()` 安全调用 `QueueFree()` 释放控件（含从未打开过的框架托管预创建控件，并自动跳过已释放或已入删除队列的节点）。运行期可通过 `GodotUiView.OwnsControl` 查询当前所有权。
- **约束**：保留实例路由会自动禁用 `AllowMultiple`，且不支持单次完成语义的 `UiDialogRoute`。

## 打开页面、对话框与输入导航 {#navigation}

页面与对话框都只是普通 `Control` 场景：页面通过 `UiViewContext` 请求关闭自身；对话框通过 `UiDialogContext<TResult>` 调用 `CompleteAsync(result)` 返回强类型结果，或调用 `CloseAsync()` 取消返回。

<<< ../../../Samples/GodotIntegration/GettingStarted/QuickStartConfirm.cs{csharp}

通过 `AddGodotGameRuntime(..., options)` 组合运行时，默认（`GodotRuntimeOptions.WireUiInputBridge = true`）会在 `GodotUiRoot` 下自动装配 `GodotUiInputBridge`（通过 `GodotRuntimeOptions.UiInputBridge` 配置，且默认将 `RunAction` 接入 `GodotGameHost.RequestAction`），并通过 `GodotUiRoot.InputBridge`、`GodotGameHost.UiInputBridge` 与 `IGodotUiInputBridgeAccessor` 提供强类型访问；如果宿主已自行挂载并定制了 `GodotUiInputBridge`，请传入 `options: new GodotRuntimeOptions { WireUiInputBridge = false }` 以避免重复挂载第二个桥接节点。完整配置与代码示例见 [UI 输入与组件：输入桥接、焦点恢复与控制器字形](./ui-components.md#input-bridge)。

## 视图生命周期、激活与初始焦点 {#view-lifecycle}

普通 `Control` 脚本可以按需实现三个轻量接口，分别控制打开清理、顶层激活与键盘/手柄初始焦点：

1. **`IGodotUiLifecycle`（打开与关闭）**：
   - `OpenAsync(CancellationToken)`：在 `Control` **已挂载到 `GodotUiRoot` 但仍隐藏**时调用。在此之前，`GodotUiView` 会先根据 `UiRouteOptions.ContinueProcessingWhenPaused` 解析根节点 `ProcessMode`（为 `true` 时设为 `Always`，否则将 `Inherit` 节点设为 `Pausable`），确保暂停菜单能动而底下的 HUD 自动静止。
   - `CloseAsync(CancellationToken)`：在 `GodotUiRoot.Detach` 移除节点之前调用，适合统一解除事件订阅与异步任务。
2. **`IGodotUiActivation`（成为顶层 / 被遮挡）**：
   - `OnActivated()` / `OnDeactivated()`：当上层打开新模态窗或回到当前页时触发。
   - `GodotUiView.SetActive(false)` 会自动记录整棵子树的 `MouseFilter` 与 `FocusMode`，临时置为 `Ignore` / `None` 并释放焦点；重新激活时原样恢复，你无需手写恢复代码。
3. **`IGodotUiInitialFocus`（精确指定初始焦点）**：
   - 实现 `GetInitialFocusControl()` 返回该页面或弹窗打开/重新激活时最该获得焦点的控件（例如危险确认框默认把焦点落在“取消”按钮上，而非“删除存档”按钮）。
   - 若返回 `null` 或控件不可聚焦，`GodotUiRoot.Focus` 会自动回退为先序遍历子树中第一个 `FocusMode == All` 且未禁用的可见控件。

```csharp
using GFramework.Godot.UI;
using Godot;

public partial class InventoryPanel : Control, IGodotUiActivation, IGodotUiInitialFocus
{
    private Button _firstSlotButton = null!;

    public Control? GetInitialFocusControl() => _firstSlotButton;

    public void OnActivated()
    {
        // 重新回到顶层时恢复按钮高亮或提示栏
    }

    public void OnDeactivated()
    {
        // 被子弹窗盖住时隐藏局部悬浮提示
    }
}
```

## 管理强类型页面打开期间的订阅 {#page-subscriptions}

在 Godot 工程里，最容易引发线上异常的就是“页面关了，但事件总线还在往已释放的 `Label` 上写文本”。推荐做法是把**参数传递**和**事件订阅**拆开：绑定回调只保存事件引用与初始值，真正的 `Subscribe` 放到 `IGodotUiLifecycle.OpenAsync`，并在 `CloseAsync` 与 `_ExitTree` 中幂等释放。

<<< ../../../Samples/GodotIntegration/GettingStarted/ScorePage.cs{csharp}

在组合根中把 `ScorePage` 注册进 `UiRegistry`（确保事件发布者运行在 Godot 主线程，或在更新控件前切回主线程）：

```csharp
using GFramework.Core.Events;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.UI;
using GFramework.Godot.UI;
using Godot;

public static class ScoreRouteRegistration
{
    public static void Register(UiRegistry routes, PackedScene scoreScene, Event<int> scoreChanged)
    {
        var scoreRoute = new UiRoute<int>("score");
        routes.RegisterGodotScene<ScorePage, int>(
            scoreRoute,
            scoreScene,
            (page, score, _) => page.Configure(scoreChanged, score));
    }
}
```

参考 [原生冒烟示例](../../../Samples/GodotIntegration/GettingStarted/QuickStartSmoke.cs) 验证订阅边界：
- 用同一路由与 `Event<int>` 连续跑两轮「打开 → 发事件更新 → 关闭」；`await ui.CloseAsync(handle)` 后确认订阅计数归零，再发事件确认已关闭页面不再响应。
- 推入新页面时如果旧页面只是被隐藏保留在历史栈中，它仍处于“打开期”；只有真正出栈关闭或宿主 `StopAsync()` 时才会释放订阅。
- 宿主关闭时务必先 `await ui.StopAsync()` 再释放 `GodotUiRoot`；即便外层意外移除子树，`_ExitTree()` 也会兜底释放句柄。

## 核心 API 与契约 {#api-contracts}

| 类型 | 命名空间 | 线程要求 | 所有权与释放 |
| --- | --- | --- | --- |
| `GodotUiRoot` | `GFramework.Godot.UI` | Godot 主线程 | 由宿主挂载；释放节点前须先停止 `UiService`。`ClearPersistentOverlays(queueFree: true)` 对树内常驻覆盖层先隐藏再直接 `QueueFree()`（不提前 `RemoveChild`），对已离树节点立即 `Free()`，避免退场游离 ObjectDB 泄漏。 |
| `GodotUiRootOptions` | `GFramework.Godot.UI` | Godot 主线程 | 配置模态遮罩颜色与点击遮罩关闭策略。 |
| `GodotUiView` | `GFramework.Godot.UI` | Godot 主线程 | 持有单个 `Control` 租约；`DisposeAsync()` 调用 `QueueFree()`。 |
| `GodotUiRegistrationExtensions` | `GFramework.Godot.UI` | 组合根登记（工厂在主线程执行） | 根类型不符或绑定抛错时自动释放游离节点。 |
| `IGodotUiLifecycle` | `GFramework.Godot.UI` | Godot 主线程 | 可选接口，管理打开/关闭异步准备与订阅边界。 |
| `IGodotUiActivation` | `GFramework.Godot.UI` | Godot 主线程 | 可选接口，响应成为顶层或被遮挡状态变化。 |
| `IGodotUiInitialFocus` | `GFramework.Godot.UI` | Godot 主线程 | 可选接口，声明激活时优先获取焦点的控件。 |

## 常见踩坑 {#pitfalls}

1. **在 `RegisterGodotScene` 的 `bind` 回调里启动 `Tween` 或读 `GetViewport()`**：此时节点还没被 `GodotUiRoot.Attach` 挂入场景树，`GetViewport()` 为 `null`，`CreateTween()` 也会失败。把入树后的动效与订阅统一放进 `_Ready()` 或 `OpenAsync()`。
2. **手动在 `_ExitTree` 之外自己 `QueueFree()` 了由 `UiService` 托管的页面**：强行释放外部托管节点会打乱路由栈与焦点恢复。始终通过 `UiViewContext.CloseAsync()`、`UiDialogContext<TResult>.CompleteAsync()` 或 `IUiService.CloseAsync(handle)` 关闭视图。
3. **只实现 `CloseAsync` 没在 `_ExitTree` 兜底释放订阅**：正常关闭没问题，但如果在测试或场景硬切时外层根节点被直接移除，就会漏退订。把释放逻辑抽成幂等的 `ReleaseSubscription()` 并在两处同时调用。
4. **希望暂停时页面可操作，却忘了开 `UiRouteOptions.ContinueProcessingWhenPaused`**：默认路由会把 `Inherit` 节点解析为 `Pausable`，导致场景树一暂停，暂停菜单本身也无法响应补间或 `_Process`。为暂停页、设置页与确认框显式配置 `ContinueProcessingWhenPaused = true`。

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  { "title": "UI 输入与组件", "description": "接入 GodotUiInputBridge 焦点恢复、安全区容器、多语言绑定、确认框、轻提示与轻量动效。", "href": "/godot/ui-components", "badge": "紧接下一篇" },
  { "title": "Godot 渲染与视口", "description": "为嵌入式 SubViewport 同步高分屏分辨率、控制离屏烘焙并预热着色器。", "href": "/godot/rendering", "badge": "渲染" },
  { "title": "暂停 Godot 场景树", "description": "用 GodotPauseHandler 协调暂停页与设置窗口的嵌套暂停栈。", "href": "/godot/pause", "badge": "暂停" },
  { "title": "最小 Godot 接入教程", "description": "跟着 QuickStart.tscn 完整跑通类型化页面、确认框与无头自检。", "href": "/tutorials/godot-integration", "badge": "教程" }
]' />
