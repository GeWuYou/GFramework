---
title: "挂载 Godot UI"
description: "在原生 Control 场景中打开页面、传参和确认结果。"
---

# 挂载 Godot UI {#overview}

## 创建宿主 {#host}

在引擎线程上将 `GodotUiRoot` 添加到场景树。通过同一个 `IGameDispatcher` 创建 `UiService`，将路由和原生视图工厂登记到 `UiRegistry`。需要暂停菜单时传入同一个暂停管理器。

<<< ../../../Samples/GodotIntegration/GettingStarted/QuickStartArchitecture.cs{csharp}

用 `RegisterGodotScene<TControl, TArgs>` 指定 `PackedScene` 的根节点类型并绑定数据。快速入门示例中的 `root.PageScene` 是导出的场景引用，回调接收 `QuickStartPage` 并配置页面。

```csharp
routes.RegisterGodotScene<QuickStartPage, int>(QuickStartRoot.PageRoute, root.PageScene, (page, _, _) =>
    page.Configure(resources.Get("welcome"), root.RequestConfirmation));
```

也可在回调中显式标注参数类型，由编译器推断泛型，例如 `(QuickStartPage page, int args, UiViewContext context) => …`。对于无参路由（`UiRoute`），可直接使用 `RegisterGodot`、`RegisterGodotScene(route, scene, bind)` 或 `RegisterGodotScene<TControl>(route, scene, bind)`，不再需要占位参数类型。基于 `PackedScene` 的对话框（`UiDialogRoute<TResult>` 或 `UiDialogRoute<TArgs, TResult>`）可使用 `RegisterGodotDialogScene`。

需要遵循无障碍“减少动态”偏好的入场、弹出、交错揭示或高亮闪烁动效时，请在控件进入场景树后（例如 `_Ready` 或 `IGodotUiLifecycle.OpenAsync`，切勿在挂载前的场景绑定回调中）调用 `GodotUiMotion`（`AnimateEntrance`、`AnimatePopup`、`StaggerReveal`、`PulseHighlight`）。可直接传入 `reducedMotion` 布尔参数或共享的 `GodotUiMotionOptions`（`new GodotUiMotionOptions { ReducedMotion = reducedMotion }`）；当 `ReducedMotion` 启用时会自动跳过补间并立即落位至清晰终态。

工厂每次实例化场景时都会检查根节点的类型，并在节点进入场景树前执行绑定。类型不匹配或绑定抛出异常时，工厂会释放新实例。需要访问已挂载节点时，用 `_Ready` 或 `IGodotUiLifecycle.OpenAsync`。绑定成功后保持节点未挂载，由 UI 服务挂载和销毁。

## 打开页面与对话框 {#navigation}

使用普通 `Control` 场景制作视图。页面接收参数和动作，通过 `UiViewContext` 关闭自己。对话框用其上下文完成带类型的结果。

<<< ../../../Samples/GodotIntegration/GettingStarted/QuickStartConfirm.cs{csharp}

## 视图生命周期 {#view-lifecycle}

<span id="可选生命周期"></span>

需要业务订阅时，实现 `IGodotUiLifecycle`，在 `OpenAsync` 准备状态，在 `CloseAsync` 解除订阅。打开时视图处于已挂载、隐藏状态。节点由视图租约释放。

<a id="page-subscriptions" name="page-subscriptions"></a>

## 管理强类型页面打开期间的订阅

在 Godot .NET 工程中安装 `GeWuYou.GFramework.Godot`。沿用上面的宿主，使用一个[以 `ScorePage` 为根节点的 `PackedScene`](../../../Samples/GodotIntegration/GettingStarted/ScorePage.tscn)。让页面的事件生产者在 Godot 线程上工作，或先把更新分发到该线程再操作 `Control`。

参考 [`ScorePage` 脚本](../../../Samples/GodotIntegration/GettingStarted/ScorePage.cs)。

<<< ../../../Samples/GodotIntegration/GettingStarted/ScorePage.cs{csharp}

在装配入口将这个场景作为 `scoreScene` 登记。使用该 registry、已挂载的根节点和 dispatcher 创建宿主的 `UiService`。绑定回调只保存强类型数据。页面挂载后在 `OpenAsync` 中订阅并持有返回的 `IDisposable`。服务调用 `CloseAsync`、节点触发 `_ExitTree` 时都释放订阅，先后执行也安全。

```csharp
var scoreChanged = new Event<int>();
var scoreRoute = new UiRoute<int>("score");
var routes = new UiRegistry();
routes.RegisterGodotScene<ScorePage, int>(scoreRoute, scoreScene,
    (page, score, _) => page.Configure(scoreChanged, score));
```

使用同一个路由和事件实例连续打开、更新、关闭至少两轮。打开后检查初始参数和每次更新后的页面内容，等待 `ui.CloseAsync(handle)` 后检查监听数为零，并再次触发事件确认页面不再收到更新。可在[原生冒烟示例](../../../Samples/GodotIntegration/GettingStarted/QuickStartSmoke.cs)中运行这些场景。

- 从该页面返回和关闭句柄都会执行同样的清理。推入另一个页面可能仅隐藏旧页面并保留历史，原页面在真正关闭前仍持有打开期间的订阅。
- 页面打开时，让宿主先等待 `ui.StopAsync()`，再移除挂载根节点或退出，监听者数量恢复为零。另启一次临时运行，直接移除挂载子树，也应通过 `_ExitTree` 释放监听。日常导航和关闭宿主通过服务完成，确保服务状态与场景树一致。

将 Godot 动作交给 `GodotUiInputBridge` 做语义分发。在宿主退出时先等待 UI 停止，再移除挂载根。完整操作见[Godot 接入教程](../tutorials/godot-integration.md)。

## 按钮与材质反馈

对按钮调用 `GodotButtonFeedback.Attach(button)`。重复绑定复用原实例，修改配置前先 Dispose。提供 render 回调可接收悬停、焦点和按压状态，保留原始命中区。减少动态选项变化时调用 Reset。入场动画使用 `GodotUiMotion.CancelAndRestore` 取消并归位。

`GodotSurfaceMotion` 绑定控件当前在树生命周期，可用 StartSweep 和 TweenHover 独立控制材质扫光和悬停插值。使用独立材质，重新进树时重建绑定。

## 过渡幕布、帧率角标与自动化 UI 可读性探针 {#ui-utilities}

- `GodotSceneTransitionCurtain` 支持通过重写 `ShaderProgressParameter` 自动驱动全屏着色器进度参数，并通过 `ShowPreview(showTip)` 在静态截图验收场景中直接定格呈现。
- `GodotFpsOverlay` 为零空闲开销的顶层帧率角标 `CanvasLayer`，通过 `IsOverlayVisible` 与设置开关联动。
- `GodotUiReadabilityProbe` 与 `UiReadabilityOptions` 在 Godot 场景树与视口帧缓冲上执行空屏、非祖先重叠、视口裁切、文本截断、未本地化键/禁用词、过小按钮目标、HUD 占屏比与 WCAG 2.1 对比度采样，并通过 `WriteManifest` 写出标准化的 `audit_manifest.json`（与 `gframework_game_tools.audit` 配套）。
