---
title: "挂载 Godot UI"
description: "注册原生 Control PackedScene 视图、传递强类型参数、管理视图生命周期订阅，并使用动效与可读性工具。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotUiRoot", "GodotUiView", "GodotUiRegistrationExtensions", "IGodotUiLifecycle", "IGodotUiActivation", "GodotUiInputBridge", "GodotUiInputBridgeController", "GodotControllerFamily", "GodotControllerFamilyDetector", "GodotInputGlyphResolver", "GodotStickDeadzoneShaper", "GodotSafeAreaContainer", "GodotSafeAreaCalculator", "GodotLocalizedControlBinder", "GodotUiMotion", "GodotButtonFeedback", "GodotSurfaceMotion", "GodotFpsOverlay", "GodotUiReadabilityProbe", "GodotThemeTokens", "GodotStyleBoxFactory", "GodotToastStack", "GodotAnchoredPopover", "GodotUiAffordance", "GodotLocaleFontStack", "RichTextMarkup", "GodotTypewriterReveal", "SubViewportBakeGate", "GodotShaderPrewarmer", "GodotTopDownCamera2D"]
difficulty: "intermediate"
---

# 挂载 Godot UI {#overview}

`GeWuYou.GFramework.Godot` 允许你直接用普通 Godot `Control` 场景（`PackedScene`）构建页面、窗口与对话框，同时把路由、层级、模态遮罩、焦点恢复、暂停联动与资源回收交由 `UiService` 统一管理。视图脚本无需继承特定基类，也无需生成额外的页面提供者样板代码。

```mermaid
flowchart LR
    Reg["RegisterGodotScene / RegisterGodotDialogScene"] --> Inst["实例化 PackedScene 并校验根节点类型"]
    Inst --> Bind["在游离节点上执行绑定 (失败则立即 Free)"]
    Bind --> Mount["GodotUiRoot.Attach (CanvasLayer + 可选 ModalShield)"]
    Mount --> Open["IGodotUiLifecycle.OpenAsync (已挂载且隐藏)"]
    Open --> Show["SetVisible(true) 与 SetActive(true)"]
    Show --> Close["CloseAsync() 或节点 _ExitTree()"]
    Close --> Dispose["GodotUiRoot.Detach -> GodotUiView.DisposeAsync (QueueFree)"]
```

## 创建宿主 {#host}

在引擎主线程上先将 `GodotUiRoot` 添加到场景树，再用同一个 `IGameDispatcher` 创建 `UiService`，并将路由与原生视图工厂登记到 `UiRegistry`。如果某些页面打开时需要暂停游戏玩法，请把同一个 `PauseStackManager` 传入 `UiService`。

<<< ../../../Samples/GodotIntegration/GettingStarted/QuickStartArchitecture.cs{csharp}

使用 `RegisterGodotScene<TControl, TArgs>` 指定 `PackedScene` 的根节点类型并绑定数据。快速入门示例中的 `root.PageScene` 是导出的场景引用，回调接收 `QuickStartPage` 并完成配置：

```csharp
routes.RegisterGodotScene<QuickStartPage, int>(QuickStartRoot.PageRoute, root.PageScene, (page, _, _) =>
    page.Configure(resources.Get("welcome"), root.RequestConfirmation));
```

按路由签名选择对应的注册扩展方法：

| 路由类型 | `PackedScene` 场景注册辅助 | 代码工厂注册辅助 |
| --- | --- | --- |
| 无参页面 `UiRoute` | `RegisterGodotScene(route, scene, bind)` 或 `RegisterGodotScene<TControl>(route, scene, bind)` | `RegisterGodot(route, create)` |
| 带参页面 `UiRoute<TArgs>` | `RegisterGodotScene<TArgs>(route, scene, bind)` 或 `RegisterGodotScene<TControl, TArgs>(route, scene, bind)` | `RegisterGodot<TArgs>(route, create)` |
| 无参对话框 `UiDialogRoute<TResult>` | `RegisterGodotDialogScene<TResult>(route, scene, bind)` 或 `RegisterGodotDialogScene<TControl, TResult>(route, scene, bind)` | `RegisterGodotDialog<TResult>(route, create)` |
| 带参对话框 `UiDialogRoute<TArgs, TResult>` | `RegisterGodotDialogScene<TArgs, TResult>(route, scene, bind)` 或 `RegisterGodotDialogScene<TControl, TArgs, TResult>(route, scene, bind)` | `RegisterGodotDialog<TArgs, TResult>(route, create)` |

也可以在回调中显式标注参数类型，由编译器自动推断泛型，例如 `(QuickStartPage page, int args, UiViewContext context) => ...`。

::: warning 挂载前绑定回调约束
工厂每次实例化场景时都会校验根节点类型，并在节点**进入场景树之前**执行绑定回调。类型不匹配或绑定抛错时，工厂会立即释放新创建的节点实例。
- 切勿在挂载前的绑定回调中创建 `Tween` 或调用 `GodotUiMotion`；需要节点已入树的工作应放在 `_Ready` 或 `IGodotUiLifecycle.OpenAsync` 中。
- 绑定成功后保持节点未挂载，将挂载与释放所有权交给 `GodotUiRoot` 与 `GodotUiView`。
:::

## 打开页面与对话框 {#navigation}

使用普通 `Control` 场景制作视图。页面接收参数与动作回调，并通过 `UiViewContext` 关闭自身；对话框接收 `UiDialogContext<TResult>`，通过 `CompleteAsync(result)` 返回强类型结果或通过 `CloseAsync()` 取消关闭。

<<< ../../../Samples/GodotIntegration/GettingStarted/QuickStartConfirm.cs{csharp}

通过 `GodotUiInputBridge` 将未被原生控件消费的取消输入（默认为 `ui_cancel`）分发给 `IUiService.DispatchActionAsync(UiInputAction.Cancel)`，并可配置 `UnhandledCancelAsync` 回退行为（例如在玩法进行中打开暂停菜单）。`GodotUiInputBridge` 会自动设置 `ProcessMode = ProcessModeEnum.Always`，确保暂停期间仍可正常返回，同时提供：
- **焦点丢失自动恢复**：当键盘/手柄导航输入到达且 `GuiGetFocusOwner()` 为空时，自动恢复至最近聚焦的有效控件或 `FocusRecoveryFallback`（通过 `EnableFocusRecovery` 控制）。
- **控制器家族识别与动态按键图标**：通过 `GodotControllerFamilyDetector` 识别 `KeyboardMouse`、`Xbox`、`PlayStation`、`Nintendo`、`SteamDeck` 与 `GenericGamepad`，触发 `ControllerFamilyChanged` 并实现 `IInputDeviceTracker`，配合 `GodotInputGlyphResolver` 动态解析动作图标键（`ResolveGlyphKey`）。
- **摇杆死区整形与时序解耦钩子**：通过 `GodotStickDeadzoneShaper`（`ShapeAxis` / `ShapeStick`）执行单轴与二维径向死区整形，并提供不引入额外包依赖的 `RecordBufferedInput`、`ShouldAllowCoyoteAction` 与 `BufferedActions` 回调钩子以对接输入缓冲与土狼时间系统。

## 视图生命周期 {#view-lifecycle}

<span id="可选生命周期"></span>

当视图需要在打开期间准备异步状态或管理事件订阅时，在 `Control` 脚本上实现 `IGodotUiLifecycle`：
- **`OpenAsync(CancellationToken)`**：在 `Control` 已挂载到 `GodotUiRoot` 且仍处于隐藏状态时调用。`GodotUiView` 会先根据 `UiRouteOptions.ContinueProcessingWhenPaused` 解析根节点 `ProcessMode`（启用时设为 `Always`，否则将 `Inherit` 节点设为 `Pausable`），再调用 `OpenAsync`。
- **`CloseAsync(CancellationToken)`**：在 `GodotUiRoot.Detach` 移除节点前调用，用于解除业务事件订阅。
- **`IGodotUiActivation`（可选）**：实现 `OnActivated()` / `OnDeactivated()` 以响应视图成为顶层或被上层窗口遮挡的状态变化，无需手改控件原有的 `MouseFilter` 与 `FocusMode`（`GodotUiView.SetActive` 会自动保存并在重新激活时恢复）。

<a id="page-subscriptions" name="page-subscriptions"></a>

## 管理强类型页面打开期间的订阅

在安装 `GeWuYou.GFramework.Godot` 的 Godot .NET 工程中，沿用上述宿主，将 [`ScorePage`](../../../Samples/GodotIntegration/GettingStarted/ScorePage.cs) 脚本挂在 [`PackedScene`](../../../Samples/GodotIntegration/GettingStarted/ScorePage.tscn) 根节点上。确保事件生产者在 Godot 主线程触发，或在操作 `Control` 前先把更新分发回主线程。

<<< ../../../Samples/GodotIntegration/GettingStarted/ScorePage.cs{csharp}

在组合根向 `UiRegistry` 登记 `scoreScene`。绑定回调只负责保存强类型事件与初始参数；页面挂载后在 `OpenAsync` 中订阅并持有返回的 `IDisposable`。服务调用 `CloseAsync` 与节点触发 `_ExitTree` 都会幂等地调用 `ReleaseSubscription()`，即使两者先后触发也安全。

```csharp
using GFramework.Core.Events;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.UI;
using GFramework.Godot.UI;

var scoreChanged = new Event<int>();
var scoreRoute = new UiRoute<int>("score");
var routes = new UiRegistry();
routes.RegisterGodotScene<ScorePage, int>(scoreRoute, scoreScene,
    (page, score, _) => page.Configure(scoreChanged, score));
```

参考[原生冒烟示例](../../../Samples/GodotIntegration/GettingStarted/QuickStartSmoke.cs)验证订阅清理边界：
- 用同一个路由与 `Event<int>` 实例连续执行至少两轮「打开 → 更新 → 关闭」；等待 `await ui.CloseAsync(handle)` 后确认监听数为零，再触发事件确认已关闭页面不会收到更新。
- 从页面返回与关闭句柄具有相同的清理边界；推入另一个页面可能仅隐藏旧页面并保留历史，旧页面在真正关闭前仍保持打开期订阅。
- 宿主退出时务必先等待 `ui.StopAsync()` 再移除 `GodotUiRoot` 或退出场景树，保持服务状态与场景树一致（直接移除挂载子树也会通过 `_ExitTree` 兜底释放监听）。

## 动效、交互反馈、角标与自动化 UI 可读性探针 {#ui-utilities}

### 遵循减少动态偏好的轻量动效（`GodotUiMotion`）

请在控件**进入场景树之后**（如 `_Ready` 或 `IGodotUiLifecycle.OpenAsync`）调用 `GodotUiMotion`（`AnimateEntrance`、`AnimatePopup`、`StaggerReveal`、`PulseHighlight`、`CancelAndRestore`），传入 `reducedMotion` 布尔值或共享的 `GodotUiMotionOptions`（`new GodotUiMotionOptions { ReducedMotion = reducedMotion }`）：
- 当 `ReducedMotion` 为 `true`（或有效时长 `<= 0`）时，不创建任何 `Tween`，控件直接落位至清晰可见的终态，兼顾无障碍体验与冒烟测试确定性。
- 可通过 `GodotUiMotion.CancelAndRestore(control)` 随时取消进行中的入场动画并干净恢复控件的初始位置、缩放与透明度。

### 按钮与材质反馈（`GodotButtonFeedback` 与 `GodotSurfaceMotion`）

- **`GodotButtonFeedback.Attach(button, hoverScale, pressedScale, reducedMotion, render)`**：在主线程绑定 `BaseButton` 的悬停、焦点与按压反馈。重复对同一按钮调用会复用原实例，修改参数配置前须先 `Dispose()`。提供 `render(hovered, focused, pressed)` 回调即可自定义视觉表现并保留按钮原始命中区；切换减少动态选项时调用 `Reset()` 立即复位。
- **`GodotSurfaceMotion`**：绑定到控件当前在树生命周期，提供相互独立的 `StartSweep(...)`（着色器扫光）与 `TweenHover(...)`（悬停插值）轨道。请为控件分配独立 `ShaderMaterial` 实例避免污染共享材质；控件离树会自动释放，重新入树时需重新创建。

### 过渡幕布、帧率角标与自动化可读性探针

- **`GodotSceneTransitionCurtain`**：支持通过覆写 `ShaderProgressParameter` 自动驱动全屏着色器进度参数，并通过 `ShowPreview(showTip)` 在静态截图验收中直接定格满幕画面。详细用法见[挂载 Godot 场景](./scene.md#transition-curtain)。
- **`GodotFpsOverlay`**：零空闲开销的顶层帧率角标 `CanvasLayer`（默认 `Layer = 120`），隐藏时自动关闭 `_Process` 轮询；开启 `IsOverlayVisible = true` 后按 `UpdateIntervalSeconds`（默认 `0.25s`）刷新显示，可直接与设置项联动。
- **`GodotUiReadabilityProbe` 与 `UiReadabilityOptions`**：在真实 Godot 场景树与视口帧缓冲上执行空屏、非祖先重叠、视口裁切、文本截断、未本地化键名/禁用词、过小按钮命中目标、HUD 占屏比与 WCAG 2.1 像素对比度采样，并支持可选门禁阈值（`MaxHudCoveragePercent`、`MinFontSizePx`、`RequireFocusVisibleOnInteractive`、`MaxTextLineLengthChars`、`DisallowEmptyInteractiveLabels`），通过 `GodotUiReadabilityProbe.WriteManifest(outputDir, resolution, screens)` 输出与 `gframework_game_tools.audit` 配套的标准化 `audit_manifest.json`。

### 主题令牌、轻提示、浮层与排版揭示

- **主题与样式工厂**：使用 `GodotThemeTokens`（`CreateDefaultDark`、`CreateHighContrast`、`WithTextScale`）配合 `GodotStyleBoxFactory`（`CreatePanel`、`CreateCard`、`CreateFocusRing`、`CreateButtonNormal`、`CreateInputField`、`BuildTheme`）在代码中构建一致的暗色/高对比主题与焦点环。
- **三态确认、轻提示与锚定浮层**：`GodotConfirmDialog` 除二态 `UiDialogContext<bool>` 外还支持三态 `UiDialogContext<ConfirmDialogChoice>`（配合 `ConfirmDialogArgs.SecondaryText` 与 `GodotConfirmDialogOptions.SecondaryButtonThemeTypeVariation`）；`ToastQueueController` / `GodotToastStack`（`ToastSeverity`、`ToastMessage`）提供去重与自动消失轻提示栈；`GodotAnchoredPopover` 搭配 `GodotUiLayoutMeasure`（`MeasureRichTextHeightForWidth`、`ComputeClampedPopoverRect`、`ComputeCenteredModalRect`）确保浮层与弹窗不越界；`GodotUiAffordance` 统一设置禁用态提示与指针形状。
- **字号缩放、BBCode 转义与打字机揭示**：`GodotLocaleFontStack` 新增 `CurrentTextScale`、`ComputeScaledFontSize`、`ResolveLocaleFamily`、`RegisterFontScaleTarget` 与 `ApplyTextScale`；`RichTextMarkup.EscapeBbcode` 防止动态文本注入非法 BBCode；`TypewriterRevealState` / `GodotTypewriterReveal`（含 `TypewriterCharactersRevealedEventArgs`）提供尊重 `GodotUiMotion.GlobalReducedMotion` 的逐字揭示。
- **离屏渲染、着色器预热与顶视角相机**：`SubViewportBakeGate` 与 `ThrottledSubViewportController` 控制离屏 `SubViewport` 按需烘焙与节流刷新；`GodotMsaaProbe` 检测当前渲染器 MSAA 支持；`GodotShaderPrewarmer`（含 `ShaderPrewarmProgressEventArgs`）在加载阶段分帧预热着色器材质；`GodotTopDownCamera2D` 与 `GodotTopDownCameraOptions` 支持鼠标锚点缩放（`ZoomTowardCursor` / `ComputeCursorAnchoredZoomPosition`）、`IgnoreWheelOverGui` 与可重绑平移方向动作（`PanUpAction`/`PanDownAction`/`PanLeftAction`/`PanRightAction`）。
- **调试控制台选区防打断**：`GodotDebugConsoleOverlay` 在用户拖拽选中输出文本时自动暂停滚动刷新，避免日志流打断复制。
- **安全区自适应容器（`GodotSafeAreaContainer` 与 `GodotSafeAreaCalculator`）**：派生自 `MarginContainer`，自动读取 `DisplayServer.GetDisplaySafeArea()` 并支持附加内边距 `ExtraPadding`、四边独立开关（`ApplyLeft`/`ApplyTop`/`ApplyRight`/`ApplyBottom`）、按视口缩放（`ScaleToViewport`）以及视口尺寸变化自动刷新。
- **控件本地化绑定器（`GodotLocalizedControlBinder`）**：将 `Label`、`Button`、`RichTextLabel`、`LinkButton` 或自定义目标（`BindCustom` / `BindMessage`）绑定到 `ILocalizationService`，在 `LocaleChanged` 触发时自动刷新文本，并在 `TreeExited` 或对象失效时自动清理。

::: tip 保持可读性审计结果稳定
在调用 `GodotUiReadabilityProbe.InspectScreen` 前，建议启用 `ReducedMotion = true` 并等待 `GodotAcceptance.WaitFramesAsync`（或 `RenderingServer.FramePostDraw`），避免入场淡入尚未完成导致误报空屏或对比度不足。
:::

### 嵌入式视口分辨率 {#subviewport-resolution}

当 `TextureRect` 展示嵌入式 `SubViewport` 的渲染纹理时，可在宿主布局完成后以及宿主或窗口缩放变化时，在主线程同步分辨率：

```csharp
using GFramework.Godot.Rendering;

GodotSubViewportResolution.Sync(hostControl, subViewport, minPixels: 64, maxPixels: 4096);
```

该方法为渲染像素应用宿主视口的拉伸比例和指定上下限，同时以控件的布局尺寸维持逻辑坐标。若 `SubViewportContainer.Stretch` 已启用，由容器管理像素尺寸。应用继续负责节点、布局事件订阅、纹理及抗锯齿。

## 核心 API 与契约

| 类型 | 命名空间 | 线程要求 | 所有权与释放 |
| --- | --- | --- | --- |
| `GodotUiRoot` | `GFramework.Godot.UI` | Godot 主线程 | 由宿主挂载；释放前须先停止 `UiService`。 |
| `GodotUiView` | `GFramework.Godot.UI` | Godot 主线程 | 持有 `Control` 租约；`DisposeAsync()` 调用 `QueueFree()`。 |
| `GodotUiRegistrationExtensions` | `GFramework.Godot.UI` | 组合根登记（工厂在主线程执行） | 类型不符或绑定失败时自动释放游离节点。 |
| `IGodotUiLifecycle` | `GFramework.Godot.UI` | Godot 主线程 | `Control` 脚本可选接口，提供 `OpenAsync` / `CloseAsync`。 |
| `GodotUiInputBridge` | `GFramework.Godot.UI` | Godot 主线程（`ProcessMode.Always`） | 挂载在宿主下；通过 `RunAction` 派发取消动作，支持焦点恢复、控制器家族识别、动态图标键解析、摇杆死区整形与输入缓冲/土狼时间回调钩子。 |
| `GodotSafeAreaContainer` | `GFramework.Godot.UI` | Godot 主线程 | 派生自 `MarginContainer`；自动订阅视口 `SizeChanged` 并在 `_ExitTree` 解绑。 |
| `GodotLocalizedControlBinder` | `GFramework.Godot.Localization` | Godot 主线程 | 实现 `IDisposable`；释放时退订 `LocaleChanged`，控件离树时自动解绑。 |
| `GodotUiMotion` | `GFramework.Godot.UI` | Godot 主线程（已入树控件） | 静态动效辅助，自动遵循 `ReducedMotion`。 |
| `GodotButtonFeedback` | `GFramework.Godot.UI` | Godot 主线程 | 按 `BaseButton` 缓存的可释放绑定；离树自动复位。 |
| `GodotSurfaceMotion` | `GFramework.Godot.UI` | Godot 主线程 | 绑定单次在树生命周期；`TreeExiting` 时自动释放。 |
| `GodotFpsOverlay` | `GFramework.Godot.UI` | Godot 主线程（`ProcessMode.Always`） | 自管理 `CanvasLayer`；隐藏时无 `_Process` 开销。 |
| `GodotUiReadabilityProbe` | `GFramework.Godot.Testing` | Godot 主线程 | 静态分析器；自动释放内部抓取的视口 `Image`。 |

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "最小 Godot 接入教程", "description": "逐步了解 QuickStartArchitecture、QuickStartConfirm 与快速启动自检。", "href": "/tutorials/godot-integration", "badge": "教程" },
  { "title": "挂载 Godot 场景", "description": "接入 PackedScene 玩法场景、全屏转场帷幕与启动开屏序列。", "href": "/godot/scene", "badge": "场景" },
  { "title": "暂停 Godot 场景树", "description": "用 GodotPauseHandler 协调暂停页与设置窗口的嵌套暂停。", "href": "/godot/pause", "badge": "暂停" },
  { "title": "适配 Godot InputMap", "description": "配置动作映射与玩家自定义键位重绑。", "href": "/godot/input", "badge": "输入" }
]' />
