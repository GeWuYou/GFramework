// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.UI;
using GFramework.Godot.Host;
using GFramework.Godot.Pause;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;
using GFramework.Godot.Rendering;
using GFramework.Godot.UI;
using Godot;
using Moq;

namespace GFramework.Godot.Tests.UI;

/// <summary>
///     验证宿主焦点校正与动作释放、布局测量防坍缩与逻辑视口解析、环境音频总线保护、焦点陷阱/遮罩策略、
///     暂停组节点映射、对话框防抖、主题令牌读取、有界样式盒缓存、四角锚点、悬停提示与轻提示优先级/暂停过期契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotUiHostPauseThemeTests
{
    /// <summary>验证 GodotGameHost 无头判定、焦点校正计时与失焦释放动作辅助逻辑。</summary>
    [Test]
    public void GodotGameHostHelpers_Should_ReconcileOnlyWhenEnabledAndNotHeadless_AndReleaseValidActions()
    {
        var elapsed = 0d;
        var disabledTick = GodotGameHost.ShouldTickFocusReconcile(0d, isHeadless: false, delta: 1.0d, ref elapsed);
        var headlessTick = GodotGameHost.ShouldTickFocusReconcile(0.5d, isHeadless: true, delta: 1.0d, ref elapsed);
        var beforeInterval = GodotGameHost.ShouldTickFocusReconcile(0.5d, isHeadless: false, delta: 0.3d, ref elapsed);
        var atInterval = GodotGameHost.ShouldTickFocusReconcile(0.5d, isHeadless: false, delta: 0.25d, ref elapsed);

        var released = new List<string>();
        GodotGameHost.ReleaseActionsCore(
            ["move_left", string.Empty, "   ", "jump"],
            static action => !string.IsNullOrWhiteSpace(action),
            released.Add);

        Assert.Multiple(() =>
        {
            Assert.That(GodotGameHost.IsHeadlessDisplayServer("headless"), Is.True);
            Assert.That(GodotGameHost.IsHeadlessDisplayServer("x11"), Is.False);
            Assert.That(disabledTick, Is.False);
            Assert.That(headlessTick, Is.False);
            Assert.That(beforeInterval, Is.False);
            Assert.That(atInterval, Is.True);
            Assert.That(elapsed, Is.EqualTo(0d));
            Assert.That(released, Is.EqualTo((string[])["move_left", "jump"]));
        });
    }

    /// <summary>验证 GodotUiLayoutMeasure 保留有效高度、尊重缩放并正确解析逻辑视口与模态夹取矩形。</summary>
    [Test]
    public void GodotUiLayoutMeasure_Should_PreserveHeightRespectScaleAndClampModal()
    {
        var wrappedDefault = GodotUiLayoutMeasure.ComputeWrappedWidth(320f, customMinWidth: 100f, scaleX: 1f);
        var wrappedScaled = GodotUiLayoutMeasure.ComputeWrappedWidth(300f, customMinWidth: 50f, scaleX: 1.5f);
        var preservedNonZero = GodotUiLayoutMeasure.ComputePreservedHeight(0f, 0f, 0f);
        var preservedCurrent = GodotUiLayoutMeasure.ComputePreservedHeight(48f, 20f, 32f);
        var logicalScaled = GodotUiLayoutMeasure.ComputeLogicalViewportSize(
            new Vector2(2560f, 1440f),
            new Vector2I(2560, 1440),
            contentScaleFactor: 2f);
        var alreadyLogical = GodotUiLayoutMeasure.ComputeLogicalViewportSize(
            new Vector2(1280f, 720f),
            new Vector2I(2560, 1440),
            contentScaleFactor: 2f);
        var clampedModal = GodotUiLayoutMeasure.ComputeClampedModalRect(
            new Vector2(1280f, 720f),
            new Vector2(2000f, 900f),
            new Vector2(-50f, 900f),
            margin: 24f,
            center: false);

        Assert.Multiple(() =>
        {
            Assert.That(wrappedDefault, Is.EqualTo(320f));
            Assert.That(wrappedScaled, Is.EqualTo(200f).Within(0.01f));
            Assert.That(preservedNonZero, Is.GreaterThanOrEqualTo(1f));
            Assert.That(preservedCurrent, Is.EqualTo(48f));
            Assert.That(logicalScaled, Is.EqualTo(new Vector2(1280f, 720f)));
            Assert.That(alreadyLogical, Is.EqualTo(new Vector2(1280f, 720f)));
            Assert.That(clampedModal.Position, Is.EqualTo(new Vector2(24f, 24f)));
            Assert.That(clampedModal.Size, Is.EqualTo(new Vector2(1232f, 672f)));
        });
    }

    /// <summary>验证 AudioBusMap.ManageAmbientBus 为 false 或环境总线缺失/与 Master 同名时静默跳过且不劫持 Master。</summary>
    [Test]
    public async Task GodotAudioSettings_Should_RespectManageAmbientBusAndNeverHijackMaster()
    {
        var data = new AudioSettings
        {
            MasterVolume = 1.0f,
            BgmVolume = 0.8f,
            SfxVolume = 0.7f,
            AmbientVolume = 0.1f,
        };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<AudioSettings>()).Returns(data);

        var warnings = new List<string>();
        var backendUnmanaged = new StubAudioBackend(new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["Master"] = 0,
            ["Music"] = 1,
            ["SFX"] = 2,
            ["Ambient"] = 3,
        });
        var unmanaged = new GodotAudioSettings(
            model.Object,
            new AudioBusMap { ManageAmbientBus = false },
            backendUnmanaged,
            fallbackWarning: warnings.Add);
        await unmanaged.ApplyAsync().ConfigureAwait(false);

        var backendMissing = new StubAudioBackend(new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["Master"] = 0,
            ["Music"] = 1,
            ["SFX"] = 2,
        });
        var missing = new GodotAudioSettings(
            model.Object,
            new AudioBusMap { ManageAmbientBus = true },
            backendMissing,
            fallbackWarning: warnings.Add);
        await missing.ApplyAsync().ConfigureAwait(false);

        var backendAliasMaster = new StubAudioBackend(new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["Master"] = 0,
            ["Music"] = 1,
            ["SFX"] = 2,
        });
        var aliased = new GodotAudioSettings(
            model.Object,
            new AudioBusMap { ManageAmbientBus = true, Ambient = "Master" },
            backendAliasMaster,
            fallbackWarning: warnings.Add);
        await aliased.ApplyAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(backendUnmanaged.Volumes.ContainsKey(3), Is.False);
            Assert.That(warnings, Is.Empty);
            Assert.That(backendMissing.Volumes[0], Is.EqualTo(0f).Within(0.01f));
            Assert.That(backendAliasMaster.Volumes[0], Is.EqualTo(0f).Within(0.01f));
        });
    }

    /// <summary>验证焦点陷阱循环索引、焦点恢复优先级（含 SceneMountRoot HUD）、单路由遮罩解析与输入门控。</summary>
    [Test]
    public void FocusHelperScrimPolicyAndInputBridge_Should_ComputeExpectedBehavior()
    {
        var previous = new FakeControl(focusable: false);
        var fallback = new FakeControl(focusable: false);
        var hudButton = new FakeControl(focusable: true);
        var selected = GodotFocusHelper.SelectRestorableFocusTarget(
            previous,
            [fallback],
            [hudButton],
            static c => c.Focusable);

        var routeOptions = new UiRouteOptions { Modal = true, BlocksWorldActionInput = true, CapturedActions = UiInputActionMask.Cancel | UiInputActionMask.Confirm };
        var rootOptions = new GodotUiRootOptions { ClickShieldToDismissModal = false, ModalShieldColor = new Color(0f, 0f, 0f, 0.5f) };
        var perRouteScrim = new GodotUiRouteScrimOptions(new Color(0.1f, 0.2f, 0.3f, 0.8f), DismissOnClick: true, Enabled: true);
        var (showScrim, scrimColor, dismissOnClick) = GodotUiRoot.ResolveScrimPolicy(routeOptions, rootOptions, perRouteScrim);

        var snapshot = new UiSnapshot(
            [new UiViewSnapshot(new UiInstanceHandle(Guid.NewGuid(), 1), "modal", routeOptions, Visible: true, Active: true)],
            IsBusy: false,
            IsStopping: false);

        Assert.Multiple(() =>
        {
            Assert.That(GodotFocusHelper.ComputeNextFocusIndex(2, 3, backwards: false), Is.EqualTo(0));
            Assert.That(GodotFocusHelper.ComputeNextFocusIndex(0, 3, backwards: true), Is.EqualTo(2));
            Assert.That(GodotFocusHelper.ComputeNextFocusIndex(-1, 3, backwards: true), Is.EqualTo(2));
            Assert.That(GodotFocusHelper.ComputeNextFocusIndex(0, 0, backwards: false), Is.EqualTo(-1));
            Assert.That(selected, Is.SameAs(hudButton));
            Assert.That(showScrim, Is.True);
            Assert.That(scrimColor, Is.EqualTo(new Color(0.1f, 0.2f, 0.3f, 0.8f)));
            Assert.That(dismissOnClick, Is.True);
            Assert.That(GodotUiInputBridge.ShouldBlockWorldPointerInput(snapshot), Is.True);
            Assert.That(GodotUiInputBridge.ShouldBlockWorldActionInput(snapshot), Is.True);
            Assert.That(GodotUiInputBridge.HasCapturingView(snapshot, UiInputAction.Confirm), Is.True);
        });
    }

    /// <summary>验证 GodotPauseHandler.BindGroup 底层分组映射表驱动 ProcessMode、支持解绑句柄并自动清理失效节点。</summary>
    [Test]
    public void PauseGroupBindingTable_Should_DriveProcessModePerGroupAndPruneInvalidTargets()
    {
        var table = new GodotPauseHandler.PauseGroupBindingTable<FakePauseNode>(
            isValid: static n => n.Valid,
            getMode: static n => n.Mode,
            setMode: static (n, m) => n.Mode = m);
        var gameplayNode = new FakePauseNode { Mode = Node.ProcessModeEnum.Pausable };
        var audioNode = new FakePauseNode { Mode = Node.ProcessModeEnum.Always };

        using var handle = table.Bind(PauseGroup.Gameplay, gameplayNode, Node.ProcessModeEnum.Disabled);
        using var animHandle = table.Bind(PauseGroup.Animation, gameplayNode, Node.ProcessModeEnum.Disabled);
        _ = table.Bind(PauseGroup.Audio, audioNode, Node.ProcessModeEnum.Disabled);
        _ = table.Bind(PauseGroup.Gameplay, audioNode, Node.ProcessModeEnum.Disabled, resumedMode: Node.ProcessModeEnum.Always);

        table.Apply(PauseGroup.Gameplay, isPaused: true);
        table.Apply(PauseGroup.Animation, isPaused: true);
        table.Apply(PauseGroup.Gameplay, isPaused: false);
        Assert.Multiple(() =>
        {
            // Animation 仍暂停时，恢复 Gameplay 不得提前恢复同一节点。
            Assert.That(gameplayNode.Mode, Is.EqualTo(Node.ProcessModeEnum.Disabled));
            Assert.That(audioNode.Mode, Is.EqualTo(Node.ProcessModeEnum.Always));
        });

        table.Apply(PauseGroup.Animation, isPaused: false);
        Assert.That(gameplayNode.Mode, Is.EqualTo(Node.ProcessModeEnum.Pausable));

        handle.Dispose();
        animHandle.Dispose();
        table.Apply(PauseGroup.Gameplay, isPaused: true);
        Assert.That(gameplayNode.Mode, Is.EqualTo(Node.ProcessModeEnum.Pausable));

        audioNode.Valid = false;
        table.Apply(PauseGroup.Audio, isPaused: true);
        Assert.Multiple(() =>
        {
            Assert.That(table.GetBindingCount(PauseGroup.Audio), Is.EqualTo(0));
            Assert.That(table.GetBindingCount(PauseGroup.Gameplay), Is.EqualTo(0));
        });
    }

    /// <summary>验证大量节点绑定同一暂停组时，Apply 仅对受影响节点逐一更新一次且不受无关组拖慢。</summary>
    [Test]
    public void PauseGroupBindingTable_Should_UpdateManyNodesLinearlyWithoutRedundantCalls()
    {
        var setCalls = 0;
        var bulkTable = new GodotPauseHandler.PauseGroupBindingTable<FakePauseNode>(
            isValid: static n => n.Valid,
            getMode: static n => n.Mode,
            setMode: (n, m) =>
            {
                setCalls++;
                n.Mode = m;
            });
        var bulkNodes = new List<FakePauseNode>(256);
        for (var i = 0; i < 256; i++)
        {
            var node = new FakePauseNode { Mode = Node.ProcessModeEnum.Pausable };
            bulkNodes.Add(node);
            _ = bulkTable.Bind(PauseGroup.Gameplay, node, Node.ProcessModeEnum.Disabled);
        }

        setCalls = 0;
        bulkTable.Apply(PauseGroup.Gameplay, isPaused: true);
        Assert.Multiple(() =>
        {
            Assert.That(setCalls, Is.EqualTo(256));
            Assert.That(bulkNodes.TrueForAll(static n => n.Mode == Node.ProcessModeEnum.Disabled), Is.True);
        });

        setCalls = 0;
        bulkTable.Apply(PauseGroup.Gameplay, isPaused: false);
        Assert.Multiple(() =>
        {
            Assert.That(setCalls, Is.EqualTo(256));
            Assert.That(bulkNodes.TrueForAll(static n => n.Mode == Node.ProcessModeEnum.Pausable), Is.True);
        });
    }

    /// <summary>验证移除旧绑定后新增未显式指定恢复模式的暂停组时，沿用存活绑定的恢复模式而非已移除绑定的陈旧初始模式。</summary>
    [Test]
    public void PauseGroupBindingTable_Should_InheritSurvivingResumedModeAfterUnbindingEarlierGroup()
    {
        var table = new GodotPauseHandler.PauseGroupBindingTable<FakePauseNode>(
            isValid: static n => n.Valid,
            getMode: static n => n.Mode,
            setMode: static (n, m) => n.Mode = m);
        var node = new FakePauseNode { Mode = Node.ProcessModeEnum.Pausable };

        var gameplayHandle = table.Bind(PauseGroup.Gameplay, node, Node.ProcessModeEnum.Disabled);
        using var audioHandle = table.Bind(
            PauseGroup.Audio,
            node,
            Node.ProcessModeEnum.Disabled,
            resumedMode: Node.ProcessModeEnum.Always);

        gameplayHandle.Dispose();
        Assert.That(node.Mode, Is.EqualTo(Node.ProcessModeEnum.Always));

        using var animHandle = table.Bind(PauseGroup.Animation, node, Node.ProcessModeEnum.Disabled);
        Assert.That(node.Mode, Is.EqualTo(Node.ProcessModeEnum.Always));

        table.Apply(PauseGroup.Animation, isPaused: true);
        Assert.That(node.Mode, Is.EqualTo(Node.ProcessModeEnum.Disabled));

        table.Apply(PauseGroup.Animation, isPaused: false);
        Assert.That(node.Mode, Is.EqualTo(Node.ProcessModeEnum.Always));
    }

    /// <summary>验证确认对话框防抖判定、默认选项以及三态注册重载。</summary>
    [Test]
    public void ConfirmDialog_Should_EnforceDebounceAndSupportTriStateRegistration()
    {
        var options = new GodotConfirmDialogOptions();
        var registry = new UiRegistry();
        var triRoute = new UiDialogRoute<ConfirmDialogArgs, ConfirmDialogChoice>("confirm_tri");
        registry.RegisterGodotConfirmDialog(triRoute, options);

        Assert.Multiple(() =>
        {
            Assert.That(options.ConfirmDebounceMs, Is.EqualTo(300));
            Assert.That(options.AnimatePopup, Is.True);
            Assert.That(GodotConfirmDialog.IsConfirmDebounced(1000, 1299, 300), Is.True);
            Assert.That(GodotConfirmDialog.IsConfirmDebounced(1000, 1300, 300), Is.False);
            Assert.That(GodotConfirmDialog.IsConfirmDebounced(1000, 1050, 0), Is.False);
        });
    }

    /// <summary>验证 GodotThemeTokens.FromReader、GodotStyleBoxCache 512 上限量化缓存与内边距下限。</summary>
    [Test]
    public void ThemeTokensAndStyleBoxCache_Should_EnforceContracts()
    {
        var reader = new GodotThemeTokenReader(new StubThemeSource(
            colors: new Dictionary<(string, string), Color>
            {
                [("surface", "ThemeTokens")] = new Color(0.2f, 0.3f, 0.4f, 1f),
                [("font_color", "Label")] = new Color(0.9f, 0.95f, 1f, 1f),
            },
            constants: new Dictionary<(string, string), int> { [("padding_md", "ThemeTokens")] = 18 },
            fontSizes: new Dictionary<(string, string), int> { [("font_size_title", "ThemeTokens")] = 30 },
            defaultFontSize: 17));
        var tokens = GodotThemeTokens.FromReader(reader);
        var normalized = new GodotStyleBoxSpec
        {
            Background = new Color(0.1f, 0.2f, 0.3f, 1f),
            Border = new Color(0.8f, 0.8f, 0.8f, 1f),
            BorderLeft = 4,
            BorderTop = 0,
            BorderRight = 2,
            BorderBottom = 3,
            PadLeft = 1f,
            PadTop = 1f,
            PadRight = 10f,
            PadBottom = 2f,
        }.Normalize();

        var cache = new GodotStyleBoxCache.BoundedQuantizedCache<int>(capacity: 2, static _ => 1);
        _ = cache.GetOrCreate(GodotStyleBoxSpec.Uniform(new Color(0.5f, 0.5f, 0.5f, 1f), new Color(1f, 1f, 1f, 1f), padX: 10.0f));
        _ = cache.GetOrCreate(GodotStyleBoxSpec.Uniform(new Color(0.5005f, 0.5f, 0.5f, 1f), new Color(1f, 1f, 1f, 1f), padX: 10.1f));
        _ = cache.GetOrCreate(GodotStyleBoxSpec.Uniform(new Color(0.1f, 0.1f, 0.1f, 1f), new Color(1f, 1f, 1f, 1f)));
        _ = cache.GetOrCreate(GodotStyleBoxSpec.Uniform(new Color(0.2f, 0.2f, 0.2f, 1f), new Color(1f, 1f, 1f, 1f)));
        var (countAtCap, hitsBeforeClear) = (cache.Count, cache.Hits);
        cache.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(tokens.Surface, Is.EqualTo(new Color(0.2f, 0.3f, 0.4f, 1f)));
            Assert.That(tokens.TextPrimary, Is.EqualTo(new Color(0.9f, 0.95f, 1f, 1f)));
            Assert.That(tokens.PaddingMd, Is.EqualTo(18));
            Assert.That(tokens.FontSizeBody, Is.EqualTo(17));
            Assert.That(tokens.FontSizeTitle, Is.EqualTo(30));
            Assert.That((normalized.PadLeft, normalized.PadTop, normalized.PadRight, normalized.PadBottom), Is.EqualTo((6f, 1f, 10f, 5f)));
            Assert.That((countAtCap, hitsBeforeClear, cache.Count), Is.EqualTo((2, 1L, 0)));
        });
    }

    /// <summary>验证四角锚点、悬停提示延迟与整像素对齐以及轻提示优先级淘汰/暂停过期契约。</summary>
    [Test]
    public void AnchorsTooltipAndToast_Should_EnforceContracts()
    {
        var br = GodotControlAnchors.ComputeBottomRight(new Vector2(200f, 60f), marginX: 16f, marginY: 12f);

        var tooltip = new TooltipHoverStateMachine(hoverDelaySeconds: 0.4, switchDelaySeconds: 0.05, switchGraceSeconds: 0.2);
        Assert.That(tooltip.RequestShow("itemA", "Body A", new Rect2(10.4f, 20.6f, 40f, 20f)), Is.False);
        Assert.That(tooltip.Update(0.2), Is.False);
        // 逐帧刷新同一待显示目标不得重置已累计的悬停计时。
        Assert.That(tooltip.RequestShow("itemA", "Body A Updated", new Rect2(12f, 20.6f, 40f, 20f)), Is.False);
        Assert.That(tooltip.Update(0.25), Is.True);
        Assert.That(tooltip.ActiveBody, Is.EqualTo("Body A Updated"));
        Assert.That(tooltip.RequestShow("itemB", "Body B", new Rect2(50f, 20f, 40f, 20f)), Is.False);
        Assert.That(tooltip.Update(0.06), Is.True);
        var snapped = TooltipHoverStateMachine.ComputeSnappedRect(
            new Rect2(10.3f, 20.7f, 40f, 20f),
            new Vector2(120.2f, 44.3f),
            new Rect2(0f, 0f, 1280f, 720f));

        var toasts = new ToastQueueController(maxVisible: 2, defaultDurationSeconds: 2.0);
        var high = toasts.Enqueue("Critical", ToastSeverity.Error, priority: ToastPriority.Critical)!;
        var low = toasts.Enqueue("Low", ToastSeverity.Info, priority: ToastPriority.Low)!;
        var normal = toasts.Enqueue("Normal", ToastSeverity.Info, priority: ToastPriority.Normal)!;
        var droppedLow = toasts.Enqueue("ShouldDrop", ToastSeverity.Info, priority: ToastPriority.Low);
        Assert.That(toasts.PauseExpiration(high.Id, paused: true), Is.True);
        toasts.Update(5.0);

        Assert.Multiple(() =>
        {
            Assert.That(br, Is.EqualTo(new ControlAnchorLayout(1f, 1f, 1f, 1f, -216f, -72f, -16f, -12f)));
            Assert.That(tooltip.ActiveTarget, Is.EqualTo("itemB"));
            Assert.That(snapped.Position.X % 1f, Is.EqualTo(0f));
            Assert.That(snapped.Position.Y % 1f, Is.EqualTo(0f));
            Assert.That(snapped.Size.X % 1f, Is.EqualTo(0f));
            Assert.That(snapped.Size.Y % 1f, Is.EqualTo(0f));
            Assert.That(low, Is.Not.Null);
            Assert.That(normal, Is.Not.Null);
            Assert.That(droppedLow, Is.Null);
            Assert.That(toasts.ActiveMessages.Select(static m => m.Id), Is.EqualTo((long[])[high.Id]));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotFocusHelper" /> 的模态方向焦点陷阱决策：
    ///     对滑条/文本框/树/列表等消费方向键的控件以及模态内原生邻居一律透传不拦截，仅当焦点缺失或将逃逸模态外时才拦截循环；
    ///     并验证祖先 <see cref="CanvasLayer" /> 隐藏检查与 <see cref="GodotShaderPrewarmer" /> 双重启动延迟挂载隔离。
    /// </summary>
    [Test]
    public void GodotFocusHelper_DirectionalTrapAndAncestorCanvasLayerVisibility_ShouldPreventFocusEscape()
    {
        var modalA = new FakeControl(focusable: true);
        var modalB = new FakeControl(focusable: true);
        var modalC = new FakeControl(focusable: true);
        var outsideHud = new FakeControl(focusable: true);
        var focusables = new[] { modalA, modalB, modalC };

        // 聚焦滑条/输入框消费对应方向键时必须透传，不能抢占 _GuiInput。
        var sliderLeft = GodotFocusHelper.EvaluateDirectionalFocusTrap(
            focusables, modalA, outsideHud, Side.Left, currentConsumesDirection: true);
        // 引擎邻居仍在模态内时交由原生导航处理（保留 ScrollContainer.FollowFocus 等原生行为）。
        var inModalNeighbor = GodotFocusHelper.EvaluateDirectionalFocusTrap(
            focusables, modalA, modalB, Side.Bottom, currentConsumesDirection: false);
        // 邻居落到模态外或为空、或当前焦点落在模态外时拦截并在模态内循环。
        var escapedDown = GodotFocusHelper.EvaluateDirectionalFocusTrap(
            focusables, modalC, outsideHud, Side.Bottom, currentConsumesDirection: false);
        var escapedUp = GodotFocusHelper.EvaluateDirectionalFocusTrap(
            focusables, modalA, outsideHud, Side.Top, currentConsumesDirection: false);
        var nullLeft = GodotFocusHelper.EvaluateDirectionalFocusTrap(
            focusables, modalA, nativeNeighbor: null, Side.Left, currentConsumesDirection: false);
        var outsideFocused = GodotFocusHelper.EvaluateDirectionalFocusTrap(
            focusables, outsideHud, outsideHud, Side.Bottom, currentConsumesDirection: false);

        var hiddenLayer = new FakeTreeNode(parent: null, isHiddenCanvasLayer: true);
        var visibleLayer = new FakeTreeNode(parent: null, isHiddenCanvasLayer: false);
        var childUnderHidden = new FakeTreeNode(new FakeTreeNode(hiddenLayer, isHiddenCanvasLayer: false), isHiddenCanvasLayer: false);
        var childUnderVisible = new FakeTreeNode(new FakeTreeNode(visibleLayer, isHiddenCanvasLayer: false), isHiddenCanvasLayer: false);

        Assert.Multiple(() =>
        {
            Assert.That(sliderLeft.Action, Is.EqualTo(GodotFocusHelper.DirectionalFocusTrapAction.PassThrough));
            Assert.That(inModalNeighbor.Action, Is.EqualTo(GodotFocusHelper.DirectionalFocusTrapAction.PassThrough));
            Assert.That(escapedDown, Is.EqualTo((GodotFocusHelper.DirectionalFocusTrapAction.TrapToTarget, modalA)));
            Assert.That(escapedUp, Is.EqualTo((GodotFocusHelper.DirectionalFocusTrapAction.TrapToTarget, modalC)));
            Assert.That(nullLeft, Is.EqualTo((GodotFocusHelper.DirectionalFocusTrapAction.TrapToTarget, modalC)));
            Assert.That(outsideFocused, Is.EqualTo((GodotFocusHelper.DirectionalFocusTrapAction.TrapToTarget, modalA)));

            Assert.That(GodotFocusHelper.ConsumesDirection(GodotFocusHelper.DirectionalInputConsumerKind.Horizontal, Side.Left), Is.True);
            Assert.That(GodotFocusHelper.ConsumesDirection(GodotFocusHelper.DirectionalInputConsumerKind.Horizontal, Side.Bottom), Is.False);
            Assert.That(GodotFocusHelper.ConsumesDirection(GodotFocusHelper.DirectionalInputConsumerKind.Vertical, Side.Top), Is.True);
            Assert.That(GodotFocusHelper.ConsumesDirection(GodotFocusHelper.DirectionalInputConsumerKind.Vertical, Side.Right), Is.False);
            Assert.That(GodotFocusHelper.ConsumesDirection(GodotFocusHelper.DirectionalInputConsumerKind.All, Side.Bottom), Is.True);
            Assert.That(GodotFocusHelper.ConsumesDirection(GodotFocusHelper.DirectionalInputConsumerKind.None, Side.Bottom), Is.False);

            Assert.That(
                GodotFocusHelper.AreAncestorCanvasLayersVisible(
                    childUnderHidden,
                    static n => n.Parent,
                    static n => n.IsHiddenCanvasLayer),
                Is.False);
            Assert.That(
                GodotFocusHelper.AreAncestorCanvasLayersVisible(
                    childUnderVisible,
                    static n => n.Parent,
                    static n => n.IsHiddenCanvasLayer),
                Is.True);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotShaderPrewarmer" /> 在延迟挂载尚未运行前连续两次调用 <c>StartPrewarm</c> 时，
    ///     新代次会重新排入挂载回调，且旧代次回调返回 <see cref="GodotShaderPrewarmer.DeferredAttachDecision.IgnoreStale" />
    ///     而不会误毁新代次的临时四边形。
    /// </summary>
    [Test]
    public void GodotShaderPrewarmer_DoubleStartBeforeDeferredAttach_ShouldIgnoreStaleCallbackAndAttachNewGeneration()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotShaderPrewarmer.ShouldScheduleQuadAttach(hasParent: false, scheduledAttachGeneration: 0, currentGeneration: 1), Is.True);
            Assert.That(GodotShaderPrewarmer.ShouldScheduleQuadAttach(hasParent: false, scheduledAttachGeneration: 1, currentGeneration: 1), Is.False);
            Assert.That(GodotShaderPrewarmer.ShouldScheduleQuadAttach(hasParent: false, scheduledAttachGeneration: 1, currentGeneration: 2), Is.True);
            Assert.That(GodotShaderPrewarmer.ShouldScheduleQuadAttach(hasParent: true, scheduledAttachGeneration: 1, currentGeneration: 2), Is.False);

            Assert.That(
                GodotShaderPrewarmer.EvaluateDeferredAttach(scheduledGeneration: 1, currentGeneration: 2, isValidInTree: true, isRunning: true),
                Is.EqualTo(GodotShaderPrewarmer.DeferredAttachDecision.IgnoreStale));
            Assert.That(
                GodotShaderPrewarmer.EvaluateDeferredAttach(scheduledGeneration: 2, currentGeneration: 2, isValidInTree: true, isRunning: true),
                Is.EqualTo(GodotShaderPrewarmer.DeferredAttachDecision.Attach));
            Assert.That(
                GodotShaderPrewarmer.EvaluateDeferredAttach(scheduledGeneration: 2, currentGeneration: 2, isValidInTree: false, isRunning: true),
                Is.EqualTo(GodotShaderPrewarmer.DeferredAttachDecision.DisposeOrphan));
            // 紧随非空启动之后的空列表启动将代次推进至 3 并停机，旧代次 1/2 回调均应安全忽略而由空启动路径即时释放临时四边形。
            Assert.That(
                GodotShaderPrewarmer.EvaluateDeferredAttach(scheduledGeneration: 2, currentGeneration: 3, isValidInTree: true, isRunning: false),
                Is.EqualTo(GodotShaderPrewarmer.DeferredAttachDecision.IgnoreStale));
            Assert.That(
                GodotShaderPrewarmer.ShouldProcessDeferredStep(scheduledGeneration: 1, currentGeneration: 2, isRunning: true),
                Is.False);
            Assert.That(
                GodotShaderPrewarmer.ShouldProcessDeferredStep(scheduledGeneration: 2, currentGeneration: 2, isRunning: true),
                Is.True);
        });
    }

    private sealed class FakeTreeNode(FakeTreeNode? parent, bool isHiddenCanvasLayer)
    {
        /// <summary>获取父节点引用。</summary>
        public FakeTreeNode? Parent { get; } = parent;

        /// <summary>获取当前节点是否为隐藏的画布层。</summary>
        public bool IsHiddenCanvasLayer { get; } = isHiddenCanvasLayer;
    }

    private sealed class FakeControl(bool focusable)
    {
        public bool Focusable { get; } = focusable;
    }

    private sealed class FakePauseNode
    {
        public bool Valid { get; set; } = true;
        public Node.ProcessModeEnum Mode { get; set; } = Node.ProcessModeEnum.Inherit;
    }

    private sealed class StubAudioBackend(Dictionary<string, int> indices) : IGodotAudioBackend
    {
        public Dictionary<int, float> Volumes { get; } = [];
        public Dictionary<int, bool> Mutes { get; } = [];

        public int GetBusIndex(string busName) => indices.TryGetValue(busName, out var idx) ? idx : -1;
        public void SetBusVolumeDb(int busIndex, float volumeDb) => Volumes[busIndex] = volumeDb;
        public bool IsBusMute(int busIndex) => Mutes.TryGetValue(busIndex, out var muted) && muted;
        public void SetBusMute(int busIndex, bool mute) => Mutes[busIndex] = mute;
    }

    private sealed class StubThemeSource(
        Dictionary<(string, string), Color> colors,
        Dictionary<(string, string), int> constants,
        Dictionary<(string, string), int> fontSizes,
        int defaultFontSize) : GodotThemeTokenReader.IThemeTokenSource
    {
        public int DefaultFontSize { get; } = defaultFontSize;
        public bool TryGetColor(string name, string themeType, out Color value) => colors.TryGetValue((name, themeType), out value);
        public bool TryGetConstant(string name, string themeType, out int value) => constants.TryGetValue((name, themeType), out value);
        public bool TryGetFontSize(string name, string themeType, out int value) => fontSizes.TryGetValue((name, themeType), out value);
        public StyleBox? GetStylebox(string name, string themeType) => null;
        public Font? GetFont(string name, string themeType) => null;
    }
}
