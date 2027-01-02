---
title: "Godot UI 输入与组件"
description: "用 GodotUiInputBridge 解决手柄焦点恢复、控制器家族识别与动态按键字形，用 GodotSafeAreaContainer 适配异形屏，并组合多语言绑定、确认框、轻提示、浮层与无障碍动效。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game.Abstractions", "GeWuYou.GFramework.Core.Abstractions"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotUiInputBridge", "GodotUiInputBridgeOptions", "GodotUiInputBridgeController", "UiFocusPolicy", "GodotInputDeviceHysteresisTracker", "ControllerGlyphFamily", "GodotInputGlyphResolver", "GamepadStickMath", "GodotSafeAreaContainer", "GodotSafeAreaCalculator", "SafeAreaInsets", "GodotLocalizedControlBinder", "GodotConfirmDialog", "GodotToastStack", "GodotAnchoredPopover", "GodotDockedInspectorCard", "DockedCardLayoutSolver", "UiModalStackCoordinator", "UiListDiffPlanner", "CollectionFilterPaginator", "UiPooledList", "GodotUiMotion", "GodotButtonFeedback"]
difficulty: "intermediate"
---

# Godot UI 输入与组件 {#overview}

把页面栈跑通只是 Godot UI 的第一步。真正让玩家感到“粗糙”还是“精致”的，往往是发布前两周才会集中爆发的一堆交互细节：

- 玩家用鼠标点了空白区域，再切回手柄按方向键，结果界面毫无反应（`GuiGetFocusOwner()` 变成了 `null`）；
- 插着 DualSense 或 Steam Deck 手柄，屏幕提示却硬编码写着“按 A 确认”；
- 上了手机或掌机，HUD 按钮直接被刘海或底部手势条吃掉一半；
- 玩家在设置页切换语言后，已经打开的界面还有一半标签留在旧语言；
- 每个项目都在重复造主题化确认框、防越界气泡浮层、轻提示栈与尊重“减少动态”的入场补间。

本页介绍 `GFramework.Godot.UI` 与 `GFramework.Godot.Localization` 为这些高频交互准备的即插即用组件。关于页面/弹窗路由、层级与生命周期订阅，请参阅 [挂载 Godot UI](./ui.md)。

## 何时使用与何时不要使用 {#when-to-use}

- **适合使用**：需要兼顾键鼠与手柄无缝切换的 PC/主机/掌机游戏、需要适配刘海/圆角安全区的移动端或掌机 HUD、支持运行期实时切换语言的界面，以及需要一致外观和无障碍动效的确认框、浮层与轻提示。
- **不要过度使用**：
  - 只有单一平台（例如纯桌面窗口小工具）且无手柄支持时，不必强行配置 `GodotInputGlyphResolver` 与 `GodotSafeAreaContainer`。
  - 如果你的项目已经有一套深度定制的 `ConfirmationDialog` 美术场景，直接通过 `RegisterGodotDialogScene` 注册你自己的 `PackedScene` 即可，不必替换成内置 `GodotConfirmDialog`。

## 输入桥接、焦点恢复与控制器字形（`GodotUiInputBridge`） {#input-bridge}

`GodotUiInputBridge` 挂在宿主节点下并自动将自身设为 `ProcessMode = ProcessModeEnum.Always`（暂停期间同样工作）。它把原生输入流同时串成五条能力线，底层策略则收敛在可纯 C# 单元测试的 **`GodotUiInputBridgeController`** 中：

```mermaid
flowchart LR
    Input["Godot _Input / _UnhandledInput"] --> Bridge["GodotUiInputBridge (ProcessMode.Always)"]
    Bridge --> Family["GodotInputDeviceHysteresisTracker -> DeviceChanged / ActiveControllerFamilyChanged"]
    Family --> Glyph["GodotInputGlyphResolver.ResolveGlyphKey(...)"]
    Bridge --> Focus["UiFocusPolicy (Always / GamepadOnly) 与自动焦点恢复"]
    Bridge --> Stick["GamepadStickMath (ShapeAxis / ShapeStick)"]
    Bridge --> Hooks["RecordBufferedInput / ShouldAllowCoyoteAction"]
    Bridge --> Cancel["ui_cancel -> IUiService.DispatchActionAsync(Cancel) / UnhandledCancelAsync"]
```

```csharp
using GFramework.Game.Abstractions.UI;
using GFramework.Gameplay.Common.Input;
using GFramework.Godot.UI;
using Godot;

public static class UiInputBridgeSetup
{
    public static GodotUiInputBridge Attach(
        Node host,
        IUiService uiService,
        Action<Func<Task>> runAction,
        Func<Task> openPauseMenuAsync,
        Func<Control?> resolveFallbackFocus)
    {
        var bridge = new GodotUiInputBridge
        {
            Service = uiService,
            CancelAction = "ui_cancel",
            RunAction = runAction,
            UnhandledCancelAsync = openPauseMenuAsync,
            EnableFocusRecovery = true,
            FocusPolicy = UiFocusPolicy.GamepadOnly,
            FocusRecoveryFallback = resolveFallbackFocus,
            StickInnerDeadzone = 0.22f,
            StickOuterThreshold = 0.95f,
            StickResponseExponent = 1.4f,
            BufferedActions = ["jump", "dodge"],
        };

        // 为不同手柄布局家族覆写专属图标键；未注册的家族会自动回退为 "{prefix}.{actionName}"
        bridge.GlyphResolver
            .RegisterGlyph("ui_accept", ControllerGlyphFamily.Xbox, "xbox.a")
            .RegisterGlyph("ui_accept", ControllerGlyphFamily.PlayStation, "ps.cross")
            .RegisterGlyph("ui_accept", ControllerGlyphFamily.Nintendo, "nintendo.b")
            .RegisterDefaultGlyph("ui_accept", "kbm.enter");

        // 监听设备切换与热插拔布局变化，动态刷新底部按键提示栏
        bridge.DeviceChanged += (_, e) =>
        {
            var acceptGlyph = bridge.ResolveGlyphKey("ui_accept");
            GD.Print($"Device switched to {e.Device.DeviceKind} ({bridge.ActiveControllerFamily}), glyph={acceptGlyph}");
        };
        bridge.ActiveControllerFamilyChanged += (_, e) =>
        {
            var acceptGlyph = bridge.ResolveGlyphKey("ui_accept");
            GD.Print($"Controller family {e.PreviousFamily} -> {e.CurrentFamily}, glyph={acceptGlyph}");
        };

        host.AddChild(bridge);
        return bridge;
    }
}
```

### 核心输入子组件说明 {#input-subcomponents}

- **事件驱动焦点策略（`UiFocusPolicy.GamepadOnly`）与自动焦点恢复（`EnableFocusRecovery` / `NavigationActions`）**：设为 `UiFocusPolicy.GamepadOnly` 后，手柄模式仅对最顶层激活模态/视图内的交互控件启用焦点并自动挂载 `ScrollContainer` 滚动跟随，切回键鼠模式立即释放非文本焦点并将受管控件设为 `FocusMode.None`（零 `_Process` 轮询）。当玩家按下任意导航动作（默认 `ui_up` / `ui_down` / `ui_left` / `ui_right` / `ui_focus_next` / `ui_focus_prev` / `ui_accept`，可通过 `NavigationActions` 或 `GodotUiInputBridgeOptions.NavigationActions` 自定义）而 `GuiGetFocusOwner()` 为空时，自动恢复焦点到最近有效控件或 `FocusRecoveryFallback`。使用 `AddGodotGameRuntime` 装配时，可通过 `GodotRuntimeOptions.UiInputBridge` 声明式配置全部属性（含 `Configure` 回调），并通过 `GodotGameHost.UiInputBridge`、`GodotUiRoot.InputBridge` 或 `IGodotUiInputBridgeAccessor` 类型化访问实例。
- **统一迟滞设备与手柄布局识别（`GodotInputDeviceHysteresisTracker` 与 `ControllerGlyphFamily`）**：内置 `144px²` 鼠标位移与 `0.35f` 摇杆轴迟滞滤波以及 `Input.JoyConnectionChanged` 热插拔跟踪，对外暴露 `DeviceTracker`、`CurrentDevice`（`IInputDeviceTracker`）、`ActiveControllerFamily`、`DeviceChanged` 与 `ActiveControllerFamilyChanged`。（旧 `GodotControllerFamily` 与 `GodotControllerFamilyDetector` 作为 `[Obsolete]` 兼容层保留至 v6.0.0 移除。）
- **径向/单轴摇杆死区整形（`GamepadStickMath`）**：提供 `ShapeAxis(rawValue, innerDeadzone, outerThreshold, responseExponent)` 与保持方向角精度的二维径向死区 `ShapeStick(rawInput, ...)`，也可直接调用 `bridge.ShapeStick(raw)` 复用桥接器配置。（旧 `GodotStickDeadzoneShaper` 已标记 `[Obsolete]`，推荐迁移至 `GamepadStickMath`。）
- **解耦的输入缓冲与土狼时间钩子**：不引入任何额外包依赖，通过 `BufferedActions`、`RecordBufferedInput`（`Action<string, double>`）与 `ShouldAllowCoyoteAction`（`Func<string, bool>`）即可对接你的输入缓冲或动作窗口判定系统，且内置去重协调器确保同一次物理按键在 `_Input` 与 `_UnhandledInput` 间只通知一次。

## 异形屏安全区容器（`GodotSafeAreaContainer`） {#safe-area}

`GodotSafeAreaContainer` 继承自 `MarginContainer`。进入场景树时它会自动读取 `DisplayServer.GetDisplaySafeArea()`，按需将物理像素安全区等比缩放到当前逻辑视口（`ScaleToViewport = true`），叠加可选的 `ExtraPadding`，并监听视口 `SizeChanged` 在旋屏或改窗口尺寸时实时刷新边距（离开场景树自动解绑）。

```csharp
using GFramework.Godot.UI;
using Godot;

public static class SafeHudBuilder
{
    public static GodotSafeAreaContainer CreateSafeHudRoot()
    {
        var safeArea = new GodotSafeAreaContainer
        {
            Name = "HudSafeArea",
            ExtraPadding = SafeAreaInsets.Uniform(12),
            ApplyLeft = true,
            ApplyTop = true,
            ApplyRight = true,
            ApplyBottom = true,
            ScaleToViewport = true,
        };
        safeArea.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        safeArea.MouseFilter = Control.MouseFilterEnum.Ignore;
        return safeArea;
    }
}
```

如果需要在无 Godot 运行时的单元测试中验证各分辨率的刘海/圆角计算，直接调用纯托管的 `GodotSafeAreaCalculator.CalculateInsets` 与 `GodotSafeAreaCalculator.CalculateScaledInsets`（返回不可变值类型 `SafeAreaInsets(Left, Top, Right, Bottom)`）。

## 控件实时本地化绑定（`GodotLocalizedControlBinder`） {#localized-binder}

把页面里的 `Label`、`Button`、`RichTextLabel`、`LinkButton` 或任意自定义目标注册到 `GFramework.Godot.Localization.GodotLocalizedControlBinder` 后，它会立刻填充当前语言文本，并在 `ILocalizationService.LocaleChanged` 触发时自动刷新整页。绑定原生控件时会自动挂接 `TreeExited` 信号，控件离树或失效时自动清理，不会残留悬空委托。

```csharp
using GFramework.Core.Abstractions.Localization;
using GFramework.Godot.Localization;
using Godot;

public partial class SettingsHeaderView : Control
{
    private readonly object _tooltipBindingKey = new();
    private GodotLocalizedControlBinder? _binder;

    public void BindLocalization(
        ILocalizationService localization,
        Label titleLabel,
        Button resetButton,
        Func<int> getSlotIndex)
    {
        _binder?.Dispose();
        _binder = new GodotLocalizedControlBinder(localization);

        _binder.BindLabel(titleLabel, "settings.title");
        _binder.BindButton(resetButton, "settings.reset_all");

        // 使用独立键对象绑定同一控件的 TooltipText，避免覆盖上面的 BindLabel
        _binder.BindCustom(
            target: _tooltipBindingKey,
            key: "settings.slot_header",
            applyText: text => titleLabel.TooltipText = text,
            argumentsProvider: () => [getSlotIndex()],
            isAlive: () => IsInstanceValid(titleLabel));
    }

    public override void _ExitTree()
    {
        _binder?.Dispose();
        _binder = null;
    }
}
```

## 常用原生组件：确认框、轻提示与锚定浮层 {#dialogs-toasts-popovers}

### 二态 / 三态主题化确认框（`GodotConfirmDialog`） {#confirm-dialog}

原生 `ConfirmationDialog` 会弹出独立系统子窗口，容易打断全屏样式和手柄焦点。`GodotConfirmDialog` 是纯 `Control` 树实现，同时实现了 `IUiActionTarget` 与 `IGodotUiInitialFocus`：

- **危险保护与单按钮通知模式**：当 `ConfirmDialogArgs.IsDestructive == true` 时，`GetInitialFocusControl()` 默认聚焦到**取消按钮**，且 `UiInputAction.Confirm` 严格尊重当前聚焦按钮而非盲目确认。单按钮通知/提示弹窗可直接调用 `GodotConfirmDialog.ShowNoticeAsync(...)`（或 `ConfirmDialogArgs.Notice(...)`），并通过 `GodotConfirmDialog.DefaultOptions` 复用全局样式与音效预设。
- **同时支持二态与三态**：通过 `routes.RegisterGodotConfirmDialog(route, options)` 快速注册 `UiDialogRoute<ConfirmDialogArgs, bool>`；或用 `RegisterGodotDialog<ConfirmDialogArgs, ConfirmDialogChoice>` 配合 `ConfirmDialogArgs.SecondaryText` 实现“保存 / 不保存 / 取消”三态对话框（返回 `ConfirmDialogChoice.Confirmed`、`Secondary` 或 `Cancelled`）。

```csharp
using GFramework.Game.Abstractions.UI;
using GFramework.Game.UI;
using GFramework.Godot.UI;

public static class ConfirmRoutes
{
    public static readonly UiDialogRoute<ConfirmDialogArgs, bool> DeleteSave = new("dialog.delete_save");
    public static readonly UiDialogRoute<ConfirmDialogArgs, ConfirmDialogChoice> UnsavedChanges = new("dialog.unsaved");

    public static void Register(UiRegistry routes)
    {
        var options = new GodotConfirmDialogOptions
        {
            MinWidth = 420f,
            MaxWidth = 560f,
            DestructiveButtonThemeTypeVariation = "DangerButton",
            SecondaryButtonThemeTypeVariation = "SecondaryButton",
        };

        routes.RegisterGodotConfirmDialog(DeleteSave, options);
        routes.RegisterGodotDialog(UnsavedChanges, (args, ctx) => new GodotConfirmDialog(args, ctx, options));
    }
}
```

### 非阻塞轻提示栈（`GodotToastStack`） {#toast-stack}

`GodotToastStack` 是一个默认 `Layer = 90`、`ProcessMode = ProcessModeEnum.Always` 的 `CanvasLayer`，底层由纯托管 `ToastQueueController` 驱动（对外暴露实时只读集合视图），支持六种停靠对齐预设（`ToastAlignment`：`TopRight` / `TopCenter` / `BottomRight` / `BottomCenter` / `TopLeft` / `BottomLeft`）、溢出等待队列（`MaxQueuedItems`）、走廊像素高度预算（`MaxCorridorHeightPx`）、退出动画占位槽（`ExitHoldDurationSeconds`）、按 `deduplicationKey` 自动合并计数（如 `已保存 (x3)`）及按 `DismissByDedupeKey(deduplicationKey)` 主动撤销活跃或排队中的同键提示：

```csharp
using GFramework.Godot.UI;

public static class ToastUsage
{
    public static void NotifySaved(GodotToastStack toasts)
    {
        toasts.Alignment = ToastAlignment.TopRight;
        toasts.MaxQueuedItems = 8;
        toasts.MaxCorridorHeightPx = 280f;
        toasts.ExitHoldDurationSeconds = 0.25;
        toasts.Show(
            text: "进度已保存",
            severity: ToastSeverity.Success,
            durationSeconds: 2.5,
            deduplicationKey: "save.success");
    }
}
```

### 自动防越界锚定浮层（`GodotAnchoredPopover`） {#anchored-popover}

用于技能详情卡、右键菜单、侧栏浮窗或道具对比框：`GodotAnchoredPopover` 继承自 `PanelContainer`。可通过 `Placement` 指定 `PopoverPlacement.BelowOrAbove`（默认）、`AboveOrBelow`、`LeftOrRight`（适合右侧栏向左弹出）或 `RightOrLeft`，可选配置四边独立安全区 `ViewportInsets`（`SafeAreaInsets`），并可选绑定 `AvoidRegistry`（`HudAvoidRectRegistry`，默认 `null`）自动避让已注册常驻 HUD 区域。调用 `ShowAnchoredTo(anchorControl)` 或 `ShowAtAnchorRect(rect)` 时会正确区分 `SubViewport` 与 `Window.ContentScaleFactor` 解析逻辑视口，沿指定轴自动翻转并钳制在安全区内。默认情况下外部滚轮滚动不会误关浮层（`DismissOnOutsideScroll = false`），且 `ui_cancel` / `Escape` / 手柄 B 关闭（`DismissOnCancel = true`）独立于 `DismissOnOutsideClick`。

## 自动悬停提示、常驻玩法覆盖层与样式盒规格 {#tooltips-overlays-styleboxes}

- **内置自动悬停提示（`GodotTooltipOverlay`）**：挂载 `GodotTooltipOverlay`（默认 `Layer = 100`）并通过 `AttachAutoHover(control, bodyProvider, titleProvider, useRichText)` 注册目标控件即可自动沿 `Viewport.GuiGetHoveredControl()` 祖先链触发提示，支持从锚点自动继承 `Theme`（或指定 `OverlayTheme`）、BBCode 富文本正文（`UseRichTextBody`）、可配置最小宽度（默认 `MinWidth = 0f` 不再强加 240px 下限）、可选通过 `AvoidRegistry`（`HudAvoidRectRegistry`，默认 `null`）避让常驻 HUD 区域，并在控件 `TreeExiting` 或释放句柄时自动解绑。
- **常驻玩法覆盖层（`PersistentOverlay` 与 `GodotUiRoot`）**：为常驻 HUD 窗口路由声明 `UiRouteOptions { Kind = UiRouteKind.Window, PersistentOverlay = true }`（`UiRouteKind.Page` 路由禁用此项并会在注册或打开时抛出 `ArgumentException`），即可在玩法页面切换与默认 `IUiService.ClearAsync()` 期间保持存活，直到显式调用 `ClearAsync(includePersistentOverlays: true)` 或 `CloseAsync`。对于不走路由的轻量玩法 HUD，也可直接挂载到 `GodotUiRoot.AttachPersistentOverlay(control)` 并通过 `ClearPersistentOverlays()` 统一清理（树内控件会先隐藏并保留父级直接 `QueueFree()`，杜绝退场游离 `ObjectDB` 泄漏；已离树控件立即 `Free()`）。
- **扩展样式盒规格与量化缓存（`GodotStyleBoxSpec` / `GodotStyleBoxCache`）**：`GodotStyleBoxSpec` 补齐 `CornerDetail`、`DrawCenter` 与 `ExpandMargin*`，新增九宫格 `GodotStyleBoxTextureSpec`（切片边距、`RegionRect`、轴向拉伸）与 `GodotStyleBoxEmptySpec`，均可通过 `GodotStyleBoxCache.GetOrCreate(...)` 走有界 FIFO 量化缓存复用。
- **方向焦点图连线（`GodotFocusHelper`）**：使用 `EnableVerticalFocusChain`、`EnableHorizontalFocusChain`、`WireHorizontalTabsAndFooter` 与 `WireVerticalActionsAndFooter` 为已入树或离线子树确定性连线邻居路径，并搭配事件驱动的 `AttachFocusScrollTracking(scrollContainer)`（监听 `Viewport.GuiFocusChanged`，零逐帧全树 DFS）。

## CJK 字体图集预热与排版协调 {#cjk-typography}

将 `GodotLocaleFontStack` 与 `GodotTextScaleCoordinator` 双向绑定（`coordinator.BindFontStack(fontStack)`）即可统一多语言回退链与无障碍字号缩放：支持任意正整数基准像素字号（`ResolveSize(int)` / `Apply(control, baseFontSize)` / 实例方法 `coordinator.ApplyBaseSize(control, baseFontSize)` 随 `coordinator.SetPreset(...)` 刷新，以及独立静态入口 `GodotTextScaleCoordinator.ApplyBaseSize(control, baseFontSize)` 随 `GodotTextScaleCoordinator.SetGlobalScaleFactor(...)` 同步且不泄漏已释放控件——注意 `SetGlobalScaleFactor(...)` 仅更新静态注册控件，而 `coordinator.SetPreset(...)` 会刷新自身实例追踪控件并将 `CurrentScaleFactor` 同步到全局缩放）、`LabelSettings` 克隆一次隔离、`ConfirmDialogTitle` 与 `Window.title_font` 同步，以及可卸载的 `TreeExiting` 信号追踪。

对于包含大量中文/日文/韩文字形的界面与世界空间文字，可使用 `GodotCjkFontAtlasManager` 消除首次光栅化卡顿并隔离 UI 与世界空间超采样：

```csharp
using GFramework.Godot.Typography;
using Godot;

public static class TypographyAtlasSetup
{
    public static GodotCjkFontAtlasManager SetupCjkPrewarm(FontFile sharedFont, string poContent)
    {
        var (uiFont, worldFont) = GodotCjkFontAtlasManager.CreateIsolatedUiAndWorldFonts(
            sharedFont,
            uiOversampling: 1.5f,
            worldOversampling: 2.0f);

        // 在不污染底层 FontFile 的前提下创建字重与等宽数字变体
        var hudCounterFont = GodotCjkFontAtlasManager.CreateOpenTypeVariation(
            uiFont,
            weight: 600f,
            tabularNumerals: true);

        var atlasManager = new GodotCjkFontAtlasManager(defaultGlyphsPerSlice: 16);
        atlasManager.EnqueuePoContent(poContent, fontSize: 16, font: uiFont);
        atlasManager.EnqueueGlyphs("0123456789%+-", fontSize: 18, font: hudCounterFont, includeAscii: true);
        _ = worldFont;
        return atlasManager;
    }
}
```

在 `_Process` 中调用 `atlasManager.StepPrewarmOnIdle(lastFrameDeltaSeconds)` 即可仅在帧预算充裕时分片预热字形；切语言或取消待预热批次时调用 `ClearPending()` 会撤销未预热字形的去重记录，同时保留已完成预热的历史。

## 尊重无障碍的轻量动效与交互反馈 {#motion-and-feedback}

### 轻量 UI 补间（`GodotUiMotion`） {#ui-motion}

请在控件**已经进入场景树之后**（`_Ready()` 或 `IGodotUiLifecycle.OpenAsync`）调用 `GodotUiMotion`：

- `AnimateEntrance(control, reducedMotion)`：页面淡入与微幅上移（当控件是 `Container` 子节点时会自动改为不破坏容器布局的缩放/淡入）。
- `AnimatePopup(panel, reducedMotion)`：弹窗居中微缩放弹出。
- `StaggerReveal(items, reducedMotion)`：列表或卡组交错揭示。
- `PulseHighlight(control, flashColor, baseColor, reducedMotion)`：数值变动高亮闪烁。
- `CreateUiTween(owner)`：公开底层工厂方法，自动启用 `TweenPauseMode.Process` 与 `SetIgnoreTimeScale(true)`，确保自定义容器在暂停与慢动作期间动效不冻结（该方法**不会**自动检查 `GlobalReducedMotion`，自定义动效调用方需自行判断 `GodotUiMotion.GlobalReducedMotion`）。
- `AnimateCollapsible(owner, clipHost, content, expand, ref activeTween, reducedMotion)`：折叠面板弹性展开/收起；过渡期间临时开启 `ClipContents`，完成或取消后自动恢复原始 `AnchorRight`/偏移并释放静止裁剪。新控件建议优先使用原生容器 **`GodotCollapsibleContainer`**。
- `CancelAndRestore(control)`：随时中止在途补间并干净还原初始位置、缩放、水平布局与透明度。

当 `reducedMotion` 或进程级开关 **`GodotUiMotion.GlobalReducedMotion`**（由 `GodotAccessibilitySettings` 自动同步）为 `true` 时，所有高层动效入口（`AnimateEntrance`、`AnimatePopup`、`StaggerReveal`、`PulseHighlight`、`AnimateCollapsible`）都不创建任何 `Tween`，直接把控件落位到清晰可见的终态——既照顾晕动敏感玩家，也让自动化冒烟测试零抖动。

### 按钮缩放与材质反馈（`GodotButtonFeedback`） {#button-feedback}

`GodotButtonFeedback.Attach(button, hoverScale: 1.025f, pressedScale: 0.97f, reducedMotion: () => GodotUiMotion.GlobalReducedMotion)` 为任意 `BaseButton` 附加悬停、焦点与按压弹性缩放（自动处理居中枢轴补偿并在离树或禁用时复位）。重复调用同一按钮会复用已有实例；需要修改参数前先调用 `Dispose()`。如需自定义表现而不改变缩放，可传入 `render: (hovered, focused, pressed) => ...` 回调。

- **UI 音效绑定**：要给整棵 UI 树的按钮自动接上悬停、键盘/手柄焦点进入（`FocusEntered`）与点击音效，请搭配 [Godot 音频服务：自动绑定 UI 按钮与焦点音效](./audio.md#ui-audio) 中的 `GodotUiAudioBinder`。
- **主题令牌、排布与自动化可读性探针**：如需代码构建暗色/高对比主题，可使用 `GodotThemeTokens` 与 `GodotStyleBoxFactory`；如需帧率角标、表面扫光或打字机逐字揭示，可使用 `GodotFpsOverlay`、`GodotSurfaceMotion`、`RichTextMarkup.EscapeBbcode` 与 `GodotTypewriterReveal`；在发布前可用 `GodotUiReadabilityProbe`（位于 `GeWuYou.GFramework.Godot.Acceptance` 的 `GFramework.Godot.Acceptance` 命名空间）对真实渲染帧做重叠、裁切、空屏与 WCAG 2.1 对比度自动化审计。

## 构造即安全 UI 原语、脏值槽位与槽位弹窗壳 {#safe-ui-primitives}

对于 90%+ 采用 C# 代码构建的 Godot 界面，直接使用 `Ui.*` 工厂、`UiDirtyGroup` / `UiDirtySlot<T>`、`UiSubscriptionScope` 与 `GodotModalShell` 可返回原生 Godot `Control`，并在构造期固化安全滚动边距（`UiSafeScroll`）、受控表单下拉框（`SafeOptionButton` / `UiFormField`）、单层 `FontFile` 字体变体（`FontRoleFactory`）与九宫格状态一致性（`NineSliceButtonChrome`）：

```csharp
using GFramework.Godot.UI;
using Godot;

public sealed partial class ExampleModal : Control
{
    private readonly UiDirtyGroup _dirty = new();
    private UiDirtySlot<(int Day, int Hour)> _clockSlot;
    private GodotModalShell? _shell;
    private Label _clockLabel = null!;

    public override void _Ready()
    {
        _clockSlot = _dirty.CreateSlot<(int, int)>();
        _shell = GodotModalShell.Build(this, new GodotModalShellSpec(
            CardVariation: new StringName("PanelElevated"),
            PreferredSize: new Vector2(680f, 520f),
            ShowBackdropScrim: true,
            DismissOnCancel: true),
            onDismissRequested: CloseModal);

        var root = Ui.VBox(new StringName("VBoxStandard"), expandFill: true).AddTo(_shell.Card);
        var scroll = Ui.SafeScroll(new StringName("SettingsPageMargin"), out var body).AddTo(root);
        _clockLabel = Ui.TabularLabel(sampleTextForMinWidth: "99:59").AddTo(body);
        _shell.Scope.AddAction(() => _dirty.InvalidateAll());
        _ = scroll;
    }

    public void OpenModal()
    {
        Visible = true;
        _shell?.OnOpen();
    }

    public void CloseModal()
    {
        _shell?.OnClose();
        Visible = false; // 若为路由托管或一次性弹窗，也可改为调用 context.CloseAsync(...) 或 QueueFree()。
    }

    public void RefreshClock(int day, int hour)
    {
        if (_clockSlot.Update((day, hour)))
        {
            _clockLabel.Text = $"{day:D2}:{hour:D2}";
        }
    }

    public override void _ExitTree()
    {
        // 若弹窗为一次性节点则在退树或永久销毁时调用 Dispose()；保留型弹窗在关闭时调用 OnClose() 即可，
        // GodotModalShell.Scope 已通过 BindToTreeLifecycle 自动完成退树解绑与再入树重绑。
        _shell?.OnClose();
        base._ExitTree();
    }
}
```

- **关闭与释放所有权**：`GodotModalShell.OnOpen()` / `OnClose()` 成对维护焦点捕获/恢复与可选 `UiModalStackCoordinator` 栈条目（仅注销本外壳成功压栈的条目）；一次性视图在永久销毁时调用 `_shell.Dispose()`，保留型弹窗（`RegisterGodotRetained`）仅需在关闭时调用 `OnClose()`，其内部 `UiSubscriptionScope` 会在退树时解绑、重新入树时自动恢复可重绑订阅。
- **零分配高频 HUD**：不要把 `BindableProperty<T>` 塞进纯 C# 确定性仿真核；将每帧快照推入 `UiDirtySlot<T>.Update(...)`，切语言或切字号时调用一次 `_dirty.InvalidateAll()` 即可。
- **可组合设置弹窗与慢速状态绑定**：使用 `GodotSettingsModal`（组合 `GodotModalShell`、`SegmentedChoiceBar`、`InlineConfirmButtonController`、`GodotRebindRowGroup` 互斥按键监听协调器、`IGameSettingsSection<TDraft>.ResetTransientState` 页签瞬态复位、`SettingsShellCloseCoordinator` 与 `SettingsShellOperationTracker`）构建多页签设置弹窗而无需重复手写外壳样板。可通过 `GodotSettingsModalSpec` 按需启用 `ShowHeaderCloseButton`、`ShowStatusBanner`（搭配 `SetStatusMessage` / `ClearStatusMessage`）与 `EnableShoulderTabSwitch`（自动守卫展开中的 `OptionButton` 弹窗与改键监听态），并通过 `*VariationName` 属性或 `WithThemeVariations(...)` 将源生成的 `StringName` 主题变体直接传入 `SettingsRowFactoryOptions`、`GodotConfirmDialogOptions` 与 `GodotRebindRowOptions`（配置 `LabelColumnVariation` 或 `LabelColumnVariationName` 时自动跳过内联 `separation=2` 覆写）。对设置/元进度等慢速状态，在 `UiSubscriptionScope` 上链式调用 `Bind`、`BindSelected`、`BindTwoWay`、`BindLocalizedText`，或用 `node.Signal(...).ToDisposable(...)` 托管 Godot 原生信号；`GodotUiView` 与 `RegisterGodotScene` 持有控件时会在树内调 `QueueFree()`、离树时自动改调 `Free()` 避免原生节点泄漏。
- **共用工艺控件与验收审计探针**：使用原生容器 `GodotCollapsibleContainer`（仅补间期临时裁剪、展开静止态由 `_GetMinimumSize()` 原生撑开并自动响应 `GodotTextScaleCoordinator.GlobalScaleFactorChanged` 与可选 `BindLocalization`）或基于其实现的 `CollapsibleSectionDrawer.Create(...)`（提供 `ContentHost`、`RefreshLayout()` 与 `BindLocalization(...)`）、`HoverCardHost` + `HudAvoidRectRegistry`、`GodotUiMotionTokens`、`GodotUiLayoutMeasure.ResolveEffectiveViewportHeightPx` 与 `GodotFocusHelper.WireFocusRow` / `WireFocusColumn` / `WireTabPageBridge` 构建一致交互，并在冒烟中运行 `GFramework.Godot.Acceptance` 内的 `UiBorderAuditProbe`（含 `CreateStrict()` 默认启用的静止 `ClipContents` 越界审计 `CheckStationaryClipOverflow` / `InspectStationaryClipOverflow`）、`ModalTightnessAudit` 与 `FormWidthAudit`。

## 模态栈协调、对象池列表与停靠 HUD 避让 {#modal-stack-lists-docking}

- **优先级、互斥组、防抖与焦点根模态栈（`UiModalStackCoordinator`）**：可在 `UiModalEntry` 上声明 `Priority`（高优先级置顶、同优先级维持 LIFO）、`ExclusivityGroup`（`Push` 自动关闭同组旧模态，或通过 `PushExclusive(entry, group)` 执行分组/全局互斥）、`ConfirmDebounceMs`（`IsInputDebounced(modalId)`）以及 `FocusRootResolver`（可直接将 `coordinator.ResolveActiveFocusRoot` 绑定至 `GodotUiInputBridgeOptions.FocusRootResolver`）。
- **增量对象池列表与过滤分页（`UiListDiffPlanner<TKey>`、`CollectionFilterPaginator<T>`、`UiPooledList<TKey, TItem, TRow>`）**：使用纯 C# `CollectionFilterPaginator<T>` 完成集合过滤、总页数计算与页码越界夹取，再将当前页切片交给基于 `UiListDiffPlanner<TKey>`（LIS 最小重排）的 `UiPooledList<TKey, TItem, TRow>.Sync(items)` 复用与回收行节点，消除整表 `QueueFree()` 重建抖动。
- **停靠检查卡（`DockedCardLayoutSolver` 与 `GodotDockedInspectorCard`）**：通过纯 C# `DockedCardLayoutSolver` 在视口安全区内求解边角或 `TargetAnchorRect` 停靠落点，并在 `GodotDockedInspectorCard` 上接入可选 `HudAvoidRectRegistry` 实现对小地图与常驻 HUD 栏的确定性避让。

## 常见踩坑 {#pitfalls}

1. **只挂了 `GodotUiInputBridge`，却忘了赋值 `Service` 或 `RunAction`**：`GodotUiInputBridge._UnhandledInput` 在 `Service == null` 或 `RunAction == null` 时会直接跳过取消分发，导致按 Esc 没反应。挂载节点时务必同时绑定 `Service` 与捕获异常的宿主 `RunAction`。
2. **给同一个目标对象在 `GodotLocalizedControlBinder` 上先后调用 `BindLabel` 和 `BindCustom(label, ...)`**：`GodotLocalizedControlBinder` 按 `target` 对象引用做键，重复绑定同一对象会覆盖前一条绑定。若同一控件既要绑 `Text` 又要绑 `TooltipText`，用独立键对象（例如 `new object()` 或专用小记录）作为 `BindCustom` 的 `target`，并在 `isAlive` 里检查 `IsInstanceValid(label)`。
3. **在 `GodotUiMotion` 还在跑入场动画时就做截图或可读性对比度采样**：半透明过渡帧会让 `GodotUiReadabilityProbe` 误报对比度不足或空屏。在验收模式里把 `GodotUiMotion.GlobalReducedMotion = true` 并等待 1–2 帧后再采样。
4. **把 `GodotSafeAreaContainer` 放在未占满全屏的子容器里却开启四边安全区**：如果容器本身只贴着屏幕顶边，底部并不靠近手势条，应只保留 `ApplyTop = true`、`ApplyLeft = true`、`ApplyRight = true`，把 `ApplyBottom = false`，避免在面板底部凭空多出一块留白。

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  { "title": "挂载 Godot UI", "description": "回顾 GodotUiRoot、RegisterGodotScene、IGodotUiLifecycle 与页面订阅清理边界。", "href": "/godot/ui", "badge": "UI 架构" },
  { "title": "Godot 音频服务与程序化音效", "description": "使用 GodotUiAudioBinder 自动为按钮绑定悬停、FocusEntered 与点击音效。", "href": "/godot/audio", "badge": "UI 音效" },
  { "title": "适配 Godot InputMap", "description": "接入玩家按键重绑、冲突检测与 InputMap 持久化。", "href": "/godot/input", "badge": "输入映射" },
  { "title": "应用 Godot 设置与本地化", "description": "把 GodotAccessibilitySettings 与本地化语言切换无缝接入游戏设置页。", "href": "/godot/setting", "badge": "设置与本地化" }
]' />
