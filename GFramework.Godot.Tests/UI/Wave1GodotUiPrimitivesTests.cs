// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;
using GFramework.Core.Abstractions.Pause;
using GFramework.Core.Pause;
using GFramework.Game.UI;
using GFramework.Godot.Typography;
using GFramework.Godot.UI;
using GFramework.Godot.UI.Settings;
using Godot;

namespace GFramework.Godot.Tests.UI;

/// <summary>
///     验证 Wave 1 分片 2A 新增的 Godot UI 原语、模态栈优先级/互斥/防抖/焦点根解析、对象池列表引擎、
///     停靠检查卡与浮层 HUD 避让、设置弹窗增强、常驻覆盖层释放防泄漏与基准字号弱引用追踪（100% 纯托管确定性测试）。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class Wave1GodotUiPrimitivesTests
{
    /// <summary>清理全局静态基准字号追踪状态，确保用例之间相互隔离。</summary>
    [TearDown]
    public void TearDown() => GodotTextScaleCoordinator.ClearGlobalBaseSizeTracking();

    /// <summary>验证 <see cref="UiModalStackCoordinator" /> 按优先级排序栈顶并保留同优先级 LIFO 语义。</summary>
    [Test]
    public void UiModalStackCoordinator_PriorityOrdering_ShouldKeepHigherPriorityOnTopAndSamePriorityLifo()
    {
        var dismissed = new List<string>();
        using var coordinator = new UiModalStackCoordinator();

        Assert.Multiple(() =>
        {
            Assert.That(coordinator.Push(new UiModalEntry("base_1", () => dismissed.Add("base_1")) { Priority = 0 }), Is.True);
            Assert.That(coordinator.Push(new UiModalEntry("urgent", () => dismissed.Add("urgent")) { Priority = 10 }), Is.True);
            Assert.That(coordinator.Push(new UiModalEntry("base_2", () => dismissed.Add("base_2")) { Priority = 0 }), Is.True);
            Assert.That(coordinator.TopModalId, Is.EqualTo("urgent"));
            Assert.That(coordinator.TopEntry?.Priority, Is.EqualTo(10));
        });

        Assert.That(coordinator.HandleCancel(), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(dismissed, Is.EqualTo(["urgent"]));
            Assert.That(coordinator.TopModalId, Is.EqualTo("base_2"));
        });

        Assert.That(coordinator.HandleCancel(), Is.True);
        Assert.That(coordinator.HandleCancel(), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(dismissed, Is.EqualTo(["urgent", "base_2", "base_1"]));
            Assert.That(coordinator.HasActiveModal, Is.False);
        });
    }

    /// <summary>验证 <see cref="UiModalEntry.ExclusivityGroup" /> 与 <see cref="UiModalStackCoordinator.PushExclusive" /> 的分组互斥与全局互斥。</summary>
    [Test]
    public void UiModalStackCoordinator_ExclusivityGroupAndPushExclusive_ShouldDismissMatchingModalsAndReleasePause()
    {
        var pauseManager = new PauseStackManager();
        var dismissed = new List<string>();
        using var coordinator = new UiModalStackCoordinator(pauseManager, allowStacking: true);

        _ = coordinator.Push(new UiModalEntry("inv", () => dismissed.Add("inv"), PauseGroup: PauseGroup.Gameplay)
        {
            ExclusivityGroup = "panel",
        });
        _ = coordinator.Push(new UiModalEntry("chat", () => dismissed.Add("chat"))
        {
            ExclusivityGroup = "overlay",
        });

        Assert.That(pauseManager.IsPaused(PauseGroup.Gameplay), Is.True);

        // 同组新模态自动关闭旧同组模态并释放其暂停令牌，但不影响其他互斥组。
        Assert.That(
            coordinator.Push(new UiModalEntry("craft", () => dismissed.Add("craft")) { ExclusivityGroup = "panel" }),
            Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(dismissed, Is.EqualTo(["inv"]));
            Assert.That(pauseManager.IsPaused(PauseGroup.Gameplay), Is.False);
            Assert.That(coordinator.IsOpen("craft"), Is.True);
            Assert.That(coordinator.IsOpen("chat"), Is.True);
            Assert.That(coordinator.Count, Is.EqualTo(2));
        });

        // PushExclusive 显式指定互斥组仅关闭该组内模态。
        Assert.That(
            coordinator.PushExclusive(new UiModalEntry("skills", () => dismissed.Add("skills")), "panel"),
            Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(dismissed, Is.EqualTo(["inv", "craft"]));
            Assert.That(coordinator.IsOpen("skills"), Is.True);
            Assert.That(coordinator.IsOpen("chat"), Is.True);
            Assert.That(coordinator.TopEntry?.ExclusivityGroup, Is.EqualTo("panel"));
        });

        // 重复 ModalId 的 PushExclusive 不关闭任何已有模态。
        Assert.That(
            coordinator.PushExclusive(new UiModalEntry("skills", () => dismissed.Add("dup"))),
            Is.False);
        Assert.That(coordinator.Count, Is.EqualTo(2));

        // 无分组的 PushExclusive 执行全局互斥，清空所有活跃模态后压入新条目。
        Assert.That(
            coordinator.PushExclusive(new UiModalEntry("confirm", () => dismissed.Add("confirm")) { Priority = 50 }),
            Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(coordinator.Count, Is.EqualTo(1));
            Assert.That(coordinator.TopModalId, Is.EqualTo("confirm"));
            Assert.That(dismissed, Is.EqualTo(["inv", "craft", "skills", "chat"]));
        });
    }

    /// <summary>验证 <see cref="UiModalStackCoordinator.IsInputDebounced" /> 基于注入时钟精确评估防抖保护窗口。</summary>
    [Test]
    public void UiModalStackCoordinator_ConfirmDebounceMs_ShouldTrackPerModalDebounceWindow()
    {
        var nowMs = 1000L;
        using var coordinator = new UiModalStackCoordinator(pauseManager: null, allowStacking: true, () => nowMs);

        Assert.That(coordinator.IsInputDebounced(), Is.False);

        _ = coordinator.Push(new UiModalEntry("dialog", static () => { }) { ConfirmDebounceMs = 250 });
        Assert.Multiple(() =>
        {
            Assert.That(coordinator.IsInputDebounced(), Is.True);
            Assert.That(coordinator.IsInputDebounced("dialog"), Is.True);
            Assert.That(coordinator.IsInputDebounced("missing"), Is.False);
        });

        nowMs = 1249L;
        Assert.That(coordinator.IsInputDebounced(), Is.True);

        nowMs = 1250L;
        Assert.That(coordinator.IsInputDebounced(), Is.False);

        // 时钟回拨保护与非正防抖时长。
        Assert.Multiple(() =>
        {
            Assert.That(UiModalStackCoordinator.IsWithinDebounceWindow(1000L, 900L, 300), Is.False);
            Assert.That(UiModalStackCoordinator.IsWithinDebounceWindow(1000L, 1000L, 0), Is.False);
        });
    }

    /// <summary>验证 <see cref="UiModalStackCoordinator.ResolveActiveFocusRoot" /> 按优先级自顶向下回落至首个有效根或兜底解析器。</summary>
    [Test]
    public void UiModalStackCoordinator_ResolveActiveFocusRoot_ShouldWalkTopDownAndUseFallback()
    {
        var lowControl = CreateDummyControl();
        var highControl = CreateDummyControl();
        var fallbackControl = CreateDummyControl();
        var highIsValid = false;

        using var coordinator = new UiModalStackCoordinator
        {
            FallbackFocusRootResolver = () => fallbackControl,
            FocusRootValidityCheck = c => !ReferenceEquals(c, highControl) || highIsValid,
        };

        Assert.That(coordinator.ResolveActiveFocusRoot(), Is.SameAs(fallbackControl));

        _ = coordinator.Push(new UiModalEntry("low", static () => { })
        {
            Priority = 0,
            FocusRootResolver = () => lowControl,
        });
        _ = coordinator.Push(new UiModalEntry("high", static () => { })
        {
            Priority = 20,
            FocusRootResolver = () => highControl,
        });

        // 高优先级焦点根失效时回落至次高有效模态。
        Assert.That(coordinator.ResolveActiveFocusRoot(), Is.SameAs(lowControl));

        highIsValid = true;
        Assert.That(coordinator.ResolveActiveFocusRoot(), Is.SameAs(highControl));
    }

    /// <summary>验证 <see cref="PooledListEngine{TKey, TItem, TRow}" /> 复用存活行与对象池并按目标顺序重排。</summary>
    [Test]
    public void PooledListEngine_Sync_ShouldReuseReorderAndRecycleToPool()
    {
        var harness = new PooledListHarness(maxPoolSize: 2);
        using var engine = harness.Engine;

        var firstPlan = engine.Sync([("a", 1), ("b", 2), ("c", 3)]);
        Assert.Multiple(() =>
        {
            Assert.That(firstPlan.Added, Has.Count.EqualTo(3));
            Assert.That(harness.CreatedCount, Is.EqualTo(3));
            Assert.That(engine.ActiveCount, Is.EqualTo(3));
            Assert.That(engine.PooledCount, Is.Zero);
            Assert.That(harness.Mounted.Select(static r => r.BoundKey), Is.EqualTo(["a", "b", "c"]));
        });

        Assert.That(engine.TryGetActiveRow("a", out var rowA), Is.True);
        Assert.That(engine.TryGetActiveRow("c", out var rowC), Is.True);

        var secondPlan = engine.Sync([("c", 30), ("a", 10)]);
        Assert.Multiple(() =>
        {
            Assert.That(secondPlan.Removed, Has.Count.EqualTo(1));
            Assert.That(secondPlan.Reordered, Has.Count.EqualTo(1));
            Assert.That(harness.CreatedCount, Is.EqualTo(3));
            Assert.That(harness.ResetCount, Is.EqualTo(1));
            Assert.That(engine.ActiveCount, Is.EqualTo(2));
            Assert.That(engine.PooledCount, Is.EqualTo(1));
            Assert.That(harness.Mounted.Select(static r => r.BoundKey), Is.EqualTo(["c", "a"]));
            Assert.That(rowC!.BoundValue, Is.EqualTo(30));
            Assert.That(rowA!.BoundValue, Is.EqualTo(10));
        });

        _ = engine.Sync([("c", 30), ("d", 40), ("a", 10)]);
        Assert.Multiple(() =>
        {
            Assert.That(harness.CreatedCount, Is.EqualTo(3));
            Assert.That(engine.PooledCount, Is.Zero);
            Assert.That(harness.Mounted.Select(static r => r.BoundKey), Is.EqualTo(["c", "d", "a"]));
        });
    }

    /// <summary>验证 <see cref="PooledListEngine{TKey, TItem, TRow}" /> 的池容量上限裁剪、清空与释放防护。</summary>
    [Test]
    public void PooledListEngine_MaxPoolSizeClearAndDispose_ShouldTrimAndGuard()
    {
        var harness = new PooledListHarness(maxPoolSize: 2);
        var engine = harness.Engine;
        _ = engine.Sync([("a", 1), ("b", 2), ("c", 3)]);

        engine.Clear();
        Assert.Multiple(() =>
        {
            Assert.That(engine.ActiveCount, Is.Zero);
            Assert.That(engine.PooledCount, Is.EqualTo(2));
            Assert.That(harness.DestroyedCount, Is.EqualTo(1));
        });

        engine.MaxPoolSize = 1;
        Assert.Multiple(() =>
        {
            Assert.That(engine.PooledCount, Is.EqualTo(1));
            Assert.That(harness.DestroyedCount, Is.EqualTo(2));
        });

        engine.Dispose();
        Assert.Multiple(() =>
        {
            Assert.That(engine.PooledCount, Is.Zero);
            Assert.That(harness.DestroyedCount, Is.EqualTo(3));
            Assert.That(() => engine.Sync([("x", 1)]), Throws.TypeOf<ObjectDisposedException>());
        });
    }

    /// <summary>验证 <see cref="GodotDockedInspectorCard.ComputeDockedLayout" /> 结合 <see cref="HudAvoidRectRegistry" /> 避让常驻 HUD 区域。</summary>
    [Test]
    public void GodotDockedInspectorCard_ComputeDockedLayout_ShouldAvoidRegisteredHudRects()
    {
        var viewport = new Rect2(0f, 0f, 1280f, 720f);
        var hudRegistry = new HudAvoidRectRegistry();
        var minimap = new Rect2(1020f, 520f, 248f, 188f);
        hudRegistry.SetRect("Minimap", minimap);

        var docked = GodotDockedInspectorCard.ComputeDockedLayout(
            new Vector2(260f, 160f),
            viewport,
            DockedCardAnchor.BottomRight,
            viewportInsets: null,
            viewportMargin: 12f,
            obstacleGap: 8f,
            avoidRegistry: hudRegistry);
        Assert.Multiple(() =>
        {
            Assert.That(docked.WasShifted, Is.True);
            Assert.That(docked.OverlapArea, Is.EqualTo(0f).Within(0.5f));
            Assert.That(GodotDockedInspectorCard.ToRect2(docked.Rect).Intersects(minimap), Is.False);
        });
    }

    /// <summary>验证 <see cref="GodotTooltipOverlay" /> 与 <see cref="GodotAnchoredPopover" /> 在可选接入 <see cref="HudAvoidRectRegistry" /> 时避让常驻 HUD。</summary>
    [Test]
    public void TooltipAndPopover_HudAvoidance_ShouldRespectOptionalRegistryAndInsets()
    {
        var viewport = new Rect2(0f, 0f, 1280f, 720f);
        var hudRegistry = new HudAvoidRectRegistry();
        var minimap = new Rect2(1020f, 520f, 248f, 188f);
        hudRegistry.SetRect("Minimap", minimap);

        var anchorNearMinimap = new Rect2(1050f, 490f, 40f, 24f);
        var tooltipWithoutAvoid = GodotTooltipOverlay.ComputePlacedRect(
            anchorNearMinimap,
            new Vector2(200f, 100f),
            viewport,
            viewportMargin: 8f,
            anchorGap: 6f,
            avoidRegistry: null);
        var tooltipWithAvoid = GodotTooltipOverlay.ComputePlacedRect(
            anchorNearMinimap,
            new Vector2(200f, 100f),
            viewport,
            viewportMargin: 8f,
            anchorGap: 6f,
            avoidRegistry: hudRegistry);
        Assert.Multiple(() =>
        {
            Assert.That(tooltipWithoutAvoid.Intersects(minimap), Is.True);
            Assert.That(tooltipWithAvoid.Intersects(minimap), Is.False);
        });

        var rawPopover = new Rect2(1040f, 540f, 200f, 120f);
        var unchangedPopover = GodotAnchoredPopover.ApplyHudAvoidance(
            rawPopover,
            viewport,
            viewportInsets: null,
            viewportMargin: 8f,
            avoidRegistry: null);
        var avoidedPopover = GodotAnchoredPopover.ApplyHudAvoidance(
            rawPopover,
            viewport,
            viewportInsets: SafeAreaInsets.Uniform(12),
            viewportMargin: 8f,
            avoidRegistry: hudRegistry);
        Assert.Multiple(() =>
        {
            Assert.That(unchangedPopover, Is.EqualTo(rawPopover));
            Assert.That(avoidedPopover.Intersects(minimap), Is.False);
            Assert.That(avoidedPopover.Position.X, Is.GreaterThanOrEqualTo(12f));
            Assert.That(avoidedPopover.Position.Y, Is.GreaterThanOrEqualTo(12f));
        });
    }

    /// <summary>验证 <see cref="GodotSettingsModal" /> 新增规格开关与肩键切页守卫（含 OptionButton 弹窗与改键监听防护）。</summary>
    [Test]
    public void GodotSettingsModal_ShoulderSwitchGuardAndSpecDefaults_ShouldBehaveDeterministically()
    {
        var defaultSpec = new GodotSettingsModalSpec();
        var enhancedSpec = defaultSpec with
        {
            ShowHeaderCloseButton = true,
            ShowStatusBanner = true,
            EnableShoulderTabSwitch = true,
            PreviousTabAction = "ui_page_prev",
            NextTabAction = "ui_page_next",
        };
        var texts = new GodotSettingsModalTexts() with
        {
            HeaderClose = static () => "X",
            DefaultStatusMessage = static () => "Ready",
        };

        Assert.Multiple(() =>
        {
            Assert.That(defaultSpec.ShowHeaderCloseButton, Is.False);
            Assert.That(defaultSpec.ShowStatusBanner, Is.False);
            Assert.That(defaultSpec.EnableShoulderTabSwitch, Is.False);
            Assert.That(enhancedSpec.ShowHeaderCloseButton, Is.True);
            Assert.That(enhancedSpec.ShowStatusBanner, Is.True);
            Assert.That(enhancedSpec.EnableShoulderTabSwitch, Is.True);
            Assert.That(texts.HeaderClose!(), Is.EqualTo("X"));
            Assert.That(texts.DefaultStatusMessage!(), Is.EqualTo("Ready"));
            Assert.That(EvaluateShoulderGuard(), Is.True);
            Assert.That(EvaluateShoulderGuard(hasOpenOptionPopup: true), Is.False);
            Assert.That(EvaluateShoulderGuard(isRebindListening: true), Is.False);
            Assert.That(EvaluateShoulderGuard(isBusy: true), Is.False);
            Assert.That(EvaluateShoulderGuard(hasUnsavedDialogOpen: true), Is.False);
            Assert.That(EvaluateShoulderGuard(tabCount: 1), Is.False);
            Assert.That(EvaluateShoulderGuard(enableShoulderTabSwitch: false), Is.False);
            Assert.That(GodotSettingsModal.ComputeNextShoulderTabIndex(0, 3, -1), Is.EqualTo(2));
            Assert.That(GodotSettingsModal.ComputeNextShoulderTabIndex(2, 3, 1), Is.Zero);
            Assert.That(GodotSettingsModal.ComputeNextShoulderTabIndex(0, 0, 1), Is.EqualTo(-1));
            Assert.That(GodotSettingsModal.ResolveShoulderTabDirection(isPreviousTriggered: true, isNextTriggered: false), Is.EqualTo(-1));
            Assert.That(GodotSettingsModal.ResolveShoulderTabDirection(isPreviousTriggered: false, isNextTriggered: true), Is.EqualTo(1));
            Assert.That(GodotSettingsModal.ResolveShoulderTabDirection(isPreviousTriggered: true, isNextTriggered: true), Is.Zero);
        });
    }

    /// <summary>验证设置行副标题列 <c>separation=2</c> 主题跳过、改键行 <see cref="StringName" /> 间距跳过与选项派生兼容。</summary>
    [Test]
    public void SettingsOptions_SubtitleSeparationThemeSkipAndWithThemeVariations_ShouldPreserveDefaults()
    {
        Assert.Multiple(() =>
        {
            Assert.That(SettingsRowFactory.ShouldApplyInlineSubtitleSeparation(labelColumnVariation: null, hasLabelColumnVariationName: false, subtitleLabelVariation: null, hasSubtitleLabelVariationName: false), Is.True);
            Assert.That(SettingsRowFactory.ShouldApplyInlineSubtitleSeparation(labelColumnVariation: "VBoxCompact", hasLabelColumnVariationName: false, subtitleLabelVariation: null, hasSubtitleLabelVariationName: false), Is.False);
            Assert.That(SettingsRowFactory.ShouldApplyInlineSubtitleSeparation(labelColumnVariation: null, hasLabelColumnVariationName: true, subtitleLabelVariation: null, hasSubtitleLabelVariationName: false), Is.False);
            Assert.That(SettingsRowFactory.ShouldApplyInlineSubtitleSeparation(labelColumnVariation: null, hasLabelColumnVariationName: false, subtitleLabelVariation: "LabelMuted", hasSubtitleLabelVariationName: false), Is.False);
            Assert.That(SettingsRowFactory.ShouldApplyInlineSubtitleSeparation(labelColumnVariation: null, hasLabelColumnVariationName: false, subtitleLabelVariation: null, hasSubtitleLabelVariationName: true), Is.False);

            Assert.That(GodotRebindRow.ShouldApplyInlineSeparation(containerVariation: null, hasContainerVariationName: false), Is.True);
            Assert.That(GodotRebindRow.ShouldApplyInlineSeparation(containerVariation: null, hasContainerVariationName: true), Is.False);
            Assert.That(GodotRebindRow.ShouldApplyInlineSeparation(containerVariation: "RebindRow", hasContainerVariationName: false), Is.False);
        });

        var rowOpts = new SettingsRowFactoryOptions { LabelColumnVariation = "VBoxCompact" }.WithThemeVariations();
        var confirmOpts = new GodotConfirmDialogOptions { PanelThemeTypeVariation = "ModalCard" };
        var confirmCopy = confirmOpts.WithThemeVariations();
        var rebindOpts = new GodotRebindRowOptions { ThemeTypeVariation = "RebindCard" }.WithThemeVariations();
        Assert.Multiple(() =>
        {
            Assert.That(rowOpts.LabelColumnVariation, Is.EqualTo("VBoxCompact"));
            Assert.That(confirmCopy, Is.Not.SameAs(confirmOpts));
            Assert.That(confirmCopy.PanelThemeTypeVariation, Is.EqualTo("ModalCard"));
            Assert.That(rebindOpts.ThemeTypeVariation, Is.EqualTo("RebindCard"));
        });
    }

    /// <summary>验证 <see cref="GodotUiRoot.ResolvePersistentOverlayCleanup" /> 消除树内先 RemoveChild 后 QueueFree 的游离 ObjectDB 泄漏。</summary>
    [Test]
    public void GodotUiRoot_ResolvePersistentOverlayCleanup_ShouldPreventDetachedQueueFreeLeak()
    {
        Assert.Multiple(() =>
        {
            Assert.That(
                GodotUiRoot.ResolvePersistentOverlayCleanup(
                    isValid: true,
                    isQueuedForDeletion: false,
                    isInsideTree: true,
                    isParentedToPersistentLayer: true,
                    queueFree: true),
                Is.EqualTo(GodotUiRoot.PersistentOverlayCleanupMode.HideAndQueueFreeInTree));

            Assert.That(
                GodotUiRoot.ResolvePersistentOverlayCleanup(
                    isValid: true,
                    isQueuedForDeletion: false,
                    isInsideTree: false,
                    isParentedToPersistentLayer: false,
                    queueFree: true),
                Is.EqualTo(GodotUiRoot.PersistentOverlayCleanupMode.FreeDetachedImmediately));

            Assert.That(
                GodotUiRoot.ResolvePersistentOverlayCleanup(
                    isValid: true,
                    isQueuedForDeletion: false,
                    isInsideTree: true,
                    isParentedToPersistentLayer: true,
                    queueFree: false),
                Is.EqualTo(GodotUiRoot.PersistentOverlayCleanupMode.DetachOnly));

            Assert.That(
                GodotUiRoot.ResolvePersistentOverlayCleanup(
                    isValid: true,
                    isQueuedForDeletion: true,
                    isInsideTree: true,
                    isParentedToPersistentLayer: true,
                    queueFree: true),
                Is.EqualTo(GodotUiRoot.PersistentOverlayCleanupMode.None));

            Assert.That(
                GodotUiRoot.ResolvePersistentOverlayCleanup(
                    isValid: false,
                    isQueuedForDeletion: false,
                    isInsideTree: false,
                    isParentedToPersistentLayer: false,
                    queueFree: true),
                Is.EqualTo(GodotUiRoot.PersistentOverlayCleanupMode.None));
        });
    }

    /// <summary>验证 <see cref="WeakBaseSizeRegistry{TControl}" /> 与 <see cref="GodotTextScaleCoordinator" /> 的弱引用基准字号同步与防泄漏清理。</summary>
    [Test]
    public void WeakBaseSizeRegistry_AndGlobalScaleFactor_ShouldSyncAndPruneFreedControlsWithoutLeak()
    {
        var registry = new WeakBaseSizeRegistry<FakeTextControl>();
        var alive = new FakeTextControl();
        var disposedNode = new FakeTextControl();

        var initialAliveSize = registry.RegisterAndResolve(alive, baseFontSize: 16, minSize: 10, maxSize: 96);
        var initialDisposedSize = registry.RegisterAndResolve(disposedNode, baseFontSize: 20, minSize: 10, maxSize: 96);
        alive.FontSize = initialAliveSize;
        disposedNode.FontSize = initialDisposedSize;

        // 重复注册同一控件应更新基准字号且不重复计数。
        _ = registry.RegisterAndResolve(alive, baseFontSize: 18, minSize: 10, maxSize: 22);
        Assert.Multiple(() =>
        {
            Assert.That(registry.TryGetBaseSize(alive, out var recordedBase), Is.True);
            Assert.That(recordedBase, Is.EqualTo(18));
            Assert.That(registry.GetTrackedCount(), Is.EqualTo(2));
        });

        // 模拟控件已释放（isAlive == false）并在全局缩放更新时自动裁剪，同时钳制存活控件字号。
        disposedNode.IsFreed = true;
        var updatedCount = registry.SetScaleFactor(
            1.5f,
            isAlive: static c => !c.IsFreed,
            applyFontSize: static (c, size) => c.FontSize = size);

        Assert.Multiple(() =>
        {
            Assert.That(updatedCount, Is.EqualTo(1));
            Assert.That(registry.GetTrackedCount(static c => !c.IsFreed), Is.EqualTo(1));
            Assert.That(alive.FontSize, Is.EqualTo(22));
            Assert.That(disposedNode.FontSize, Is.EqualTo(20));
        });

        // 验证弱引用不阻止 GC 回收临时控件。
        RegisterShortLivedControl(registry);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.That(registry.GetTrackedCount(static c => !c.IsFreed), Is.EqualTo(1));
        Assert.That(registry.Unregister(alive), Is.True);
        Assert.That(registry.GetTrackedCount(), Is.Zero);

        // 验证协调器档位切换同步推进 GodotTextScaleCoordinator.GlobalScaleFactor。
        using var coordinator = GodotTextScaleCoordinator.CreateDefault(GodotTextScalePreset.Standard);
        coordinator.SetPreset(GodotTextScalePreset.ExtraLarge, applyToSceneTree: false);
        Assert.That(GodotTextScaleCoordinator.GlobalScaleFactor, Is.EqualTo(coordinator.CurrentScaleFactor).Within(0.001f));

        GodotTextScaleCoordinator.SetGlobalScaleFactor(float.NaN, applyToControls: false);
        Assert.That(GodotTextScaleCoordinator.GlobalScaleFactor, Is.EqualTo(1f).Within(0.001f));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RegisterShortLivedControl(WeakBaseSizeRegistry<FakeTextControl> registry)
    {
        var temp = new FakeTextControl();
        _ = registry.RegisterAndResolve(temp, baseFontSize: 14, minSize: 10, maxSize: 96);
    }

    private static Control CreateDummyControl() =>
        (Control)RuntimeHelpers.GetUninitializedObject(typeof(Control));

    private static bool EvaluateShoulderGuard(
        bool enableShoulderTabSwitch = true,
        bool isVisibleInTree = true,
        bool isBusy = false,
        bool hasUnsavedDialogOpen = false,
        bool hasOpenOptionPopup = false,
        bool isRebindListening = false,
        int tabCount = 3,
        int direction = 1) =>
        GodotSettingsModal.ShouldAllowShoulderTabSwitch(
            enableShoulderTabSwitch,
            isVisibleInTree,
            isBusy,
            hasUnsavedDialogOpen,
            hasOpenOptionPopup,
            isRebindListening,
            tabCount,
            direction);

    private sealed class PooledListHarness
    {
        public PooledListHarness(int maxPoolSize)
        {
            Engine = new PooledListEngine<string, (string Id, int Value), FakeRow>(
                keySelector: static item => item.Id,
                createRow: () => new FakeRow(++CreatedCount),
                bindRow: static (row, item, index) =>
                {
                    row.BoundKey = item.Id;
                    row.BoundValue = item.Value;
                    row.BoundIndex = index;
                },
                resetRow: row =>
                {
                    ResetCount++;
                    row.BoundKey = null;
                },
                attachRow: Attach,
                detachRow: row => Mounted.Remove(row),
                moveRow: Move,
                destroyRow: Destroy,
                isRowValid: static row => !row.Destroyed,
                keyComparer: StringComparer.Ordinal,
                maxPoolSize: maxPoolSize);
        }

        public PooledListEngine<string, (string Id, int Value), FakeRow> Engine
        {
            get;
        }

        public List<FakeRow> Mounted { get; } = [];

        public int CreatedCount
        {
            get;
            private set;
        }

        public int DestroyedCount
        {
            get;
            private set;
        }

        public int ResetCount
        {
            get;
            private set;
        }

        private void Attach(FakeRow row)
        {
            if (!Mounted.Contains(row))
            {
                Mounted.Add(row);
            }
        }

        private void Move(FakeRow row, int targetIndex)
        {
            var current = Mounted.IndexOf(row);
            if (current >= 0 && current != targetIndex)
            {
                Mounted.RemoveAt(current);
                Mounted.Insert(Math.Clamp(targetIndex, 0, Mounted.Count), row);
            }
        }

        private void Destroy(FakeRow row)
        {
            Mounted.Remove(row);
            row.Destroyed = true;
            DestroyedCount++;
        }
    }

    private sealed class FakeRow(int id)
    {
        public int Id { get; } = id;

        public string? BoundKey
        {
            get;
            set;
        }

        public int BoundValue
        {
            get;
            set;
        }

        public int BoundIndex
        {
            get;
            set;
        }

        public bool Destroyed
        {
            get;
            set;
        }
    }

    private sealed class FakeTextControl
    {
        public int FontSize
        {
            get;
            set;
        }

        public bool IsFreed
        {
            get;
            set;
        }
    }
}
