// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;
using GFramework.Core.Pause;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;
using GFramework.Game.Setting;
using GFramework.Godot.Input;
using GFramework.Godot.UI;
using GFramework.Godot.UI.Settings;
using Godot;

namespace GFramework.Godot.Tests.UI;

/// <summary>
///     验证 Wave 0 分片 B 的 UI、输入改键、轻提示队列与设置契约修复（纯托管可确定性测试）。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class Wave0UiAndInputFixesTests
{
    private static readonly string[] SampleChoiceIds = ["display", "audio", "controls"];
    private static readonly string[] ExpectedFirstOnly = ["First"];

    /// <summary>验证 <see cref="ToastQueueController.DismissByDedupeKey" /> 可按去重键精准撤回活跃、等待与退出占位条目并同步刷新懒缓存。</summary>
    [Test]
    public void ToastQueueController_DismissByDedupeKey_ShouldDismissActiveQueuedAndExiting()
    {
        var controller = new ToastQueueController(maxVisible: 1, defaultDurationSeconds: 5.0)
        {
            MaxQueuedItems = 2,
            ExitHoldDurationSeconds = 0.5,
        };

        var active = controller.Enqueue("Active", ToastSeverity.Info, deduplicationKey: "k_active")!;
        var queued = controller.Enqueue("Queued", ToastSeverity.Warning, deduplicationKey: "k_queued")!;

        Assert.Multiple(() =>
        {
            Assert.That(controller.ActiveCount, Is.EqualTo(1));
            Assert.That(controller.QueuedCount, Is.EqualTo(1));
            Assert.That(controller.DismissByDedupeKey(string.Empty), Is.False);
            Assert.That(controller.DismissByDedupeKey("k_missing"), Is.False);
        });

        // 撤回等待队列条目：不影响活跃条目。
        Assert.That(controller.DismissByDedupeKey("k_queued"), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(controller.QueuedCount, Is.Zero);
            Assert.That(controller.QueuedMessages, Is.Empty);
            Assert.That(controller.ActiveCount, Is.EqualTo(1));
            Assert.That(controller.ActiveMessages[0].Id, Is.EqualTo(active.Id));
            Assert.That(queued.Id, Is.GreaterThan(active.Id));
        });

        // 撤回活跃条目：进入退出占位槽，再按同一去重键可提前结束退出占位。
        Assert.That(controller.DismissByDedupeKey("k_active"), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(controller.ActiveCount, Is.Zero);
            Assert.That(controller.ExitingCount, Is.EqualTo(1));
            Assert.That(controller.ExitingMessages[0].Id, Is.EqualTo(active.Id));
        });

        Assert.That(controller.DismissByDedupeKey("k_active"), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(controller.ExitingCount, Is.Zero);
            Assert.That(controller.ExitingMessages, Is.Empty);
        });
    }

    /// <summary>验证预先缓存的 <see cref="ToastQueueController.ActiveMessages" />、<see cref="ToastQueueController.QueuedMessages" /> 与 <see cref="ToastQueueController.ExitingMessages" /> 引用实时反映后续入队、推进、撤回、晋升与清空。</summary>
    [Test]
    public void ToastQueueController_CachedMessageViews_ShouldReflectMutationsInRealTime()
    {
        var controller = new ToastQueueController(maxVisible: 1, defaultDurationSeconds: 1.0)
        {
            MaxQueuedItems = 2,
            ExitHoldDurationSeconds = 0.5,
        };
        var activeView = controller.ActiveMessages;
        var queuedView = controller.QueuedMessages;
        var exitingView = controller.ExitingMessages;

        var first = controller.Enqueue("First", ToastSeverity.Info, durationSeconds: 1.0)!;
        var second = controller.Enqueue("Second", ToastSeverity.Warning, durationSeconds: 2.0)!;

        Assert.Multiple(() =>
        {
            Assert.That(controller.ActiveMessages, Is.SameAs(activeView));
            Assert.That(controller.QueuedMessages, Is.SameAs(queuedView));
            Assert.That(controller.ExitingMessages, Is.SameAs(exitingView));
            Assert.That(activeView, Has.Count.EqualTo(1));
            Assert.That(activeView[0], Is.SameAs(first));
            Assert.That(activeView.Select(static m => m.Text), Is.EqualTo(ExpectedFirstOnly));
            Assert.That(queuedView, Has.Count.EqualTo(1));
            Assert.That(queuedView[0], Is.SameAs(second));
            Assert.That(exitingView, Is.Empty);
        });

        Assert.That(controller.Update(0.25), Is.False);
        var updatedFirst = activeView[0];
        Assert.That(updatedFirst.RemainingSeconds, Is.EqualTo(0.75).Within(0.001));
        Assert.That(activeView[0], Is.SameAs(updatedFirst));

        Assert.That(controller.Dismiss(first.Id), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(activeView, Is.Empty);
            Assert.That(exitingView, Has.Count.EqualTo(1));
            Assert.That(exitingView[0].Id, Is.EqualTo(first.Id));
            Assert.That(queuedView, Has.Count.EqualTo(1));
        });

        Assert.That(controller.CompleteExitHold(first.Id), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(exitingView, Is.Empty);
            Assert.That(queuedView, Is.Empty);
            Assert.That(activeView, Has.Count.EqualTo(1));
            Assert.That(activeView[0].Id, Is.EqualTo(second.Id));
        });

        controller.Clear();
        Assert.That(activeView, Is.Empty);
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = activeView[0]);
    }

    /// <summary>验证 <see cref="ToastQueueController.TryGetExitingProgress" /> 按槽位索引返回归一化剩余进度并拒绝越界访问。</summary>
    [Test]
    public void ToastQueueController_TryGetExitingProgress_ShouldReportNormalizedProgressAndRejectOutOfBounds()
    {
        var controller = new ToastQueueController(maxVisible: 2, defaultDurationSeconds: 1.0)
        {
            ExitHoldDurationSeconds = 1.0,
        };
        var msg = controller.Enqueue("Done", ToastSeverity.Success, durationSeconds: 0.5)!;

        Assert.That(controller.TryGetExitingProgress(0, out _, out _), Is.False);
        Assert.That(controller.Update(0.55), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(controller.ExitingCount, Is.EqualTo(1));
            Assert.That(controller.TryGetExitingProgress(-1, out _, out _), Is.False);
            Assert.That(controller.TryGetExitingProgress(1, out _, out _), Is.False);
            Assert.That(controller.TryGetExitingProgress(0, out var exitingId, out var fullProgress), Is.True);
            Assert.That(exitingId, Is.EqualTo(msg.Id));
            Assert.That(fullProgress, Is.EqualTo(1.0f).Within(0.001f));
        });

        Assert.That(controller.Update(0.4), Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(controller.TryGetExitingProgress(0, out var idAfterStep, out var progressAfterStep), Is.True);
            Assert.That(idAfterStep, Is.EqualTo(msg.Id));
            Assert.That(progressAfterStep, Is.EqualTo(0.6f).Within(0.001f));
            Assert.That(controller.ExitingMessages[0].RemainingSeconds, Is.EqualTo(0.6).Within(0.001));
        });
    }

    /// <summary>验证 <see cref="GodotToastStack" /> 的复用暂存集合同步路径与 4 级语义样式缓存索引映射。</summary>
    [Test]
    public void GodotToastStack_ScratchSyncAndSeverityStyleIndex_ShouldReuseBuffersAndMapAllSeverities()
    {
        var controller = new ToastQueueController(maxVisible: 4, defaultDurationSeconds: 5.0);
        var first = controller.Enqueue("Alpha", ToastSeverity.Info, deduplicationKey: "a")!;
        var second = controller.Enqueue("Beta", ToastSeverity.Warning, deduplicationKey: "b")!;
        var cards = new Dictionary<long, (FakeCard Card, ToastMessage VisualState)>();
        var activeIdsScratch = new HashSet<long>();
        var staleIdsScratch = new List<long>();
        var created = 0;
        var updated = 0;
        var removed = 0;

        void Sync() => GodotToastStack.SyncCardsCore(
            controller.ActiveMessages,
            cards,
            static c => !c.Freed,
            msg =>
            {
                created++;
                return new FakeCard(msg.Id, msg.Text);
            },
            (card, msg) =>
            {
                updated++;
                card.Text = msg.Text;
                return true;
            },
            card =>
            {
                removed++;
                card.Freed = true;
            },
            static (_, _) => { },
            activeIdsScratch,
            staleIdsScratch);

        Sync();
        _ = controller.Enqueue("Alpha v2", ToastSeverity.Error, deduplicationKey: "a");
        _ = controller.Dismiss(second.Id);
        Sync();

        Assert.Multiple(() =>
        {
            Assert.That(created, Is.EqualTo(2));
            Assert.That(updated, Is.EqualTo(1));
            Assert.That(removed, Is.EqualTo(1));
            Assert.That(cards.ContainsKey(first.Id), Is.True);
            Assert.That(cards.ContainsKey(second.Id), Is.False);
            Assert.That(cards[first.Id].Card.Text, Is.EqualTo("Alpha v2"));
            Assert.That(GodotToastStack.ResolveSeverityStyleIndex(ToastSeverity.Info), Is.EqualTo(0));
            Assert.That(GodotToastStack.ResolveSeverityStyleIndex(ToastSeverity.Success), Is.EqualTo(1));
            Assert.That(GodotToastStack.ResolveSeverityStyleIndex(ToastSeverity.Warning), Is.EqualTo(2));
            Assert.That(GodotToastStack.ResolveSeverityStyleIndex(ToastSeverity.Error), Is.EqualTo(3));
        });
    }

    /// <summary>验证 <see cref="GodotToastStack.RunCoalescedSync" /> 在更新回调同步重入触发变更时不破坏复用暂存集合且补跑收敛。</summary>
    [Test]
    public void GodotToastStack_RunCoalescedSync_ShouldCoalesceReentrantUpdatesWithoutCorruptingScratchBuffers()
    {
        var controller = new ToastQueueController(maxVisible: 4, defaultDurationSeconds: 5.0);
        var first = controller.Enqueue("First", ToastSeverity.Info, deduplicationKey: "first")!;
        var cards = new Dictionary<long, (FakeCard Card, ToastMessage VisualState)>();
        var proxyScratch = new Dictionary<long, (FakeCard Card, ToastMessage VisualState)>();
        var activeIdsScratch = new HashSet<long>();
        var staleIdsScratch = new List<long>();
        var syncing = false;
        var resyncPending = false;
        var triggeredReentry = false;
        ToastMessage? addedDuringUpdate = null;

        int Sync() => GodotToastStack.RunCoalescedSync(ref syncing, ref resyncPending, () =>
        {
            CopyCardMap(cards, proxyScratch);
            GodotToastStack.SyncCardsCore(
                controller.ActiveMessages,
                proxyScratch,
                static c => !c.Freed,
                static msg => new FakeCard(msg.Id, msg.Text),
                (card, msg) =>
                {
                    card.Text = msg.Text;
                    if (!triggeredReentry)
                    {
                        triggeredReentry = true;
                        _ = controller.PauseExpiration(msg.Id, paused: true);
                        addedDuringUpdate = controller.Enqueue("AddedDuringUpdate", ToastSeverity.Success);
                        Assert.That(Sync(), Is.Zero);
                    }

                    return true;
                },
                static card => card.Freed = true,
                static (_, _) => { },
                activeIdsScratch,
                staleIdsScratch);
            CopyCardMap(proxyScratch, cards);
            proxyScratch.Clear();
        });

        Assert.That(Sync(), Is.EqualTo(1));
        _ = controller.Enqueue("First Updated", ToastSeverity.Warning, deduplicationKey: "first");
        var passes = Sync();

        Assert.Multiple(() =>
        {
            Assert.That(passes, Is.EqualTo(2));
            Assert.That(syncing, Is.False);
            Assert.That(resyncPending, Is.False);
            Assert.That(addedDuringUpdate, Is.Not.Null);
            Assert.That(cards, Has.Count.EqualTo(2));
            Assert.That(cards[first.Id].Card.Text, Is.EqualTo("First Updated"));
            Assert.That(cards[addedDuringUpdate!.Id].Card.Text, Is.EqualTo("AddedDuringUpdate"));
        });
    }

    /// <summary>验证 <see cref="GodotModalShellSpec.WithUiRootManagedHost" /> 一键关闭 4 项宿主冲突开关且保留尺寸与标识。</summary>
    [Test]
    public void GodotModalShellSpec_WithUiRootManagedHost_ShouldDisableAllFourConflictingHostFlags()
    {
        var original = new GodotModalShellSpec(
            WidthTier: ModalWidthTier.Wide,
            PreferredSize: new Vector2(720f, 520f),
            ViewportMargin: 32f,
            ShowBackdropScrim: true,
            DismissOnBackdropClick: true,
            DismissOnCancel: true,
            AnimateEntrance: false,
            CaptureAndRestoreFocus: true,
            ModalId: "pause_menu");

        var managed = original.WithUiRootManagedHost();

        Assert.Multiple(() =>
        {
            Assert.That(managed.ShowBackdropScrim, Is.False);
            Assert.That(managed.DismissOnBackdropClick, Is.False);
            Assert.That(managed.DismissOnCancel, Is.False);
            Assert.That(managed.CaptureAndRestoreFocus, Is.False);
            Assert.That(managed.WidthTier, Is.EqualTo(ModalWidthTier.Wide));
            Assert.That(managed.PreferredSize, Is.EqualTo(new Vector2(720f, 520f)));
            Assert.That(managed.ViewportMargin, Is.EqualTo(32f));
            Assert.That(managed.AnimateEntrance, Is.False);
            Assert.That(managed.ModalId, Is.EqualTo("pause_menu"));
        });
    }

    /// <summary>验证 <see cref="GodotModalShell.ResolveBackdropColor" /> 在配置主题遮罩变体时不强写默认暗色遮罩，并遵循显式颜色优先。</summary>
    [Test]
    public void GodotModalShell_ResolveBackdropColor_ShouldRespectExplicitColorAndBackdropVariation()
    {
        var explicitColor = new Color(0.1f, 0.2f, 0.3f, 0.6f);
        var defaultDark = GodotThemeTokens.CreateDefaultDark().OverlayScrim;

        Assert.Multiple(() =>
        {
            Assert.That(GodotModalShell.ResolveBackdropColor(explicitColor, hasBackdropVariation: true), Is.EqualTo(explicitColor));
            Assert.That(GodotModalShell.ResolveBackdropColor(explicitColor, hasBackdropVariation: false), Is.EqualTo(explicitColor));
            Assert.That(GodotModalShell.ResolveBackdropColor(explicitColor: null, hasBackdropVariation: true), Is.EqualTo(Colors.Transparent));
            Assert.That(GodotModalShell.ResolveBackdropColor(explicitColor: null, hasBackdropVariation: false), Is.EqualTo(defaultDark));
        });
    }

    /// <summary>验证 <see cref="GodotModalShell.HandleDismissCore" /> 在背景点击与取消路径均先走前置守卫并在放行时释放模态栈条目与暂停锁。</summary>
    [Test]
    public void GodotModalShell_HandleDismissCore_ShouldHonorBeforeCancelAndReleaseStackEntry()
    {
        var pauseManager = new PauseStackManager();
        using var coordinator = new UiModalStackCoordinator(pauseManager);
        var dismissCount = 0;
        var blockCancel = true;

        var entry = new UiModalEntry("settings_modal", () => dismissCount++, DismissOnCancel: true, PauseGroup: PauseGroup.Gameplay);
        Assert.That(coordinator.Push(entry), Is.True);

        // 1. beforeCancel 拦截未保存草稿时：不得关闭、不得释放栈条目与暂停令牌。
        var intercepted = GodotModalShell.HandleDismissCore(
            allowDismiss: true,
            beforeCancel: () => blockCancel,
            releaseStackRegistration: () => _ = coordinator.Remove(entry),
            onDismissRequested: () => dismissCount++);

        // 2. allowDismiss 为 false 时：即使未拦截也保持打开与栈条目存活。
        blockCancel = false;
        _ = GodotModalShell.HandleDismissCore(
            allowDismiss: false,
            beforeCancel: () => blockCancel,
            releaseStackRegistration: () => _ = coordinator.Remove(entry),
            onDismissRequested: () => dismissCount++);

        Assert.Multiple(() =>
        {
            Assert.That(intercepted, Is.True);
            Assert.That(dismissCount, Is.Zero);
            Assert.That(coordinator.Count, Is.EqualTo(1));
            Assert.That(pauseManager.IsPaused(PauseGroup.Gameplay), Is.True);
        });

        // 3. 放行关闭时：先移除精确栈条目释放暂停锁，再触发关闭回调（即使回调未调 OnClose 也不滞留栈条目）。
        var stackCountDuringDismiss = -1;
        _ = GodotModalShell.HandleDismissCore(
            allowDismiss: true,
            beforeCancel: () => blockCancel,
            releaseStackRegistration: () => _ = coordinator.Remove(entry),
            onDismissRequested: () =>
            {
                stackCountDuringDismiss = coordinator.Count;
                dismissCount++;
            });

        Assert.Multiple(() =>
        {
            Assert.That(dismissCount, Is.EqualTo(1));
            Assert.That(stackCountDuringDismiss, Is.Zero);
            Assert.That(coordinator.HasActiveModal, Is.False);
            Assert.That(pauseManager.IsPaused(PauseGroup.Gameplay), Is.False);
        });
    }

    /// <summary>验证 <see cref="GodotModalShell.HandleDismissCore" /> 在未配置关闭回调时保留模态栈条目与暂停令牌直至 <c>OnClose</c>。</summary>
    [Test]
    public void GodotModalShell_HandleDismissCore_WhenOnDismissIsNull_ShouldKeepStackEntryAndPauseToken()
    {
        var pauseManager = new PauseStackManager();
        using var coordinator = new UiModalStackCoordinator(pauseManager);
        var entry = new UiModalEntry("info_modal", static () => { }, DismissOnCancel: true, PauseGroup: PauseGroup.Gameplay);
        Assert.That(coordinator.Push(entry), Is.True);

        var handled = GodotModalShell.HandleDismissCore(
            allowDismiss: true,
            beforeCancel: null,
            releaseStackRegistration: () => _ = coordinator.Remove(entry),
            onDismissRequested: null);

        Assert.Multiple(() =>
        {
            Assert.That(handled, Is.True);
            Assert.That(coordinator.Count, Is.EqualTo(1));
            Assert.That(coordinator.TopModalId, Is.EqualTo("info_modal"));
            Assert.That(pauseManager.IsPaused(PauseGroup.Gameplay), Is.True);
        });
    }

    /// <summary>验证 <see cref="GodotRebindRow" /> 的 IME 有效键码判定：拒绝物理单修饰键、识别物理 Escape 取消并接受有效物理按键。</summary>
    [Test]
    public void GodotRebindRow_ImePhysicalKeyHelpers_ShouldRejectModifierAndAcceptEscapeAndActionKeys()
    {
        Assert.Multiple(() =>
        {
            // IME 激活时逻辑键码退化为 Key.None，物理修饰键必须被拒绝而不可误绑。
            Assert.That(GodotRebindRow.IsKeyboardCaptureCandidate(Key.None, Key.Shift, Key.None, isPressed: true, isEcho: false), Is.False);
            Assert.That(GodotRebindRow.IsKeyboardCaptureCandidate(Key.None, Key.Ctrl, Key.None, isPressed: true, isEcho: false), Is.False);
            Assert.That(GodotRebindRow.IsKeyboardCaptureCandidate(Key.None, Key.Alt, Key.None, isPressed: true, isEcho: false), Is.False);
            Assert.That(GodotRebindRow.IsKeyboardCaptureCandidate(Key.None, Key.Meta, Key.None, isPressed: true, isEcho: false), Is.False);
            Assert.That(GodotRebindRow.IsKeyboardCaptureCandidate(Key.None, Key.None, Key.None, isPressed: true, isEcho: false), Is.False);

            // IME 下非修饰物理键允许捕获，回声与松开事件被过滤。
            Assert.That(GodotRebindRow.IsKeyboardCaptureCandidate(Key.None, Key.F, Key.None, isPressed: true, isEcho: false), Is.True);
            Assert.That(GodotRebindRow.IsKeyboardCaptureCandidate(Key.None, Key.F, Key.None, isPressed: true, isEcho: true), Is.False);
            Assert.That(GodotRebindRow.IsKeyboardCaptureCandidate(Key.None, Key.F, Key.None, isPressed: false, isEcho: false), Is.False);

            // IME 下物理 Escape 必须正确触发监听取消。
            Assert.That(GodotRebindRow.IsCancelKeyEvent(Key.None, Key.Escape, Key.None, isPressed: true, isEcho: false, isUiCancelActionPressed: false), Is.True);
            Assert.That(GodotRebindRow.IsCancelKeyEvent(Key.None, Key.Escape, Key.None, isPressed: true, isEcho: true, isUiCancelActionPressed: false), Is.False);
            Assert.That(GodotRebindRow.IsCancelKeyEvent(Key.None, Key.F, Key.None, isPressed: true, isEcho: false, isUiCancelActionPressed: false), Is.False);
        });
    }

    /// <summary>验证 <see cref="GodotRebindRowOptions" /> 文案原地更新、容器变体内联间距抑制与监听态按钮变体解析。</summary>
    [Test]
    public void GodotRebindRow_OptionsAndLocalizationHelpers_ShouldPreserveUnspecifiedTextsAndRespectVariations()
    {
        var initial = new GodotRebindRowOptions
        {
            BindingButtonThemeTypeVariation = "SecondaryButton",
            ListeningThemeTypeVariation = "PrimaryButton",
            MainRowThemeTypeVariation = "HBoxStandard",
            ConflictBarThemeTypeVariation = "HBoxTight",
        };

        var updated = GodotRebindRow.ApplyLocalizedTexts(
            initial,
            resetButtonText: "重置",
            swapConfirmText: null,
            cancelText: "取消",
            listeningText: "请按键...");

        Assert.Multiple(() =>
        {
            Assert.That(initial.PromptOnConflict, Is.True);
            Assert.That(updated.ResetButtonText, Is.EqualTo("重置"));
            Assert.That(updated.SwapConfirmText, Is.EqualTo(initial.SwapConfirmText));
            Assert.That(updated.CancelText, Is.EqualTo("取消"));
            Assert.That(updated.ListeningPromptText, Is.EqualTo("请按键..."));

            Assert.That(GodotRebindRow.ShouldApplyInlineSeparation(initial.MainRowThemeTypeVariation), Is.False);
            Assert.That(GodotRebindRow.ShouldApplyInlineSeparation(initial.ConflictBarThemeTypeVariation), Is.False);
            Assert.That(GodotRebindRow.ShouldApplyInlineSeparation(containerVariation: null), Is.True);
            Assert.That(GodotRebindRow.ShouldApplyInlineSeparation("  "), Is.True);

            Assert.That(
                GodotRebindRow.ResolveBindingButtonVariation(isListening: true, "SecondaryButton", "PrimaryButton"),
                Is.EqualTo("PrimaryButton"));
            Assert.That(
                GodotRebindRow.ResolveBindingButtonVariation(isListening: false, "SecondaryButton", "PrimaryButton"),
                Is.EqualTo("SecondaryButton"));
            Assert.That(
                GodotRebindRow.ResolveBindingButtonVariation(isListening: true, "SecondaryButton", listeningVariation: null),
                Is.EqualTo("SecondaryButton"));
        });
    }

    /// <summary>验证 <see cref="GodotRebindRow.ComputeListeningVariationTransition" /> 在外部设置了自定义常规变体时，进监听捕获原变体、退监听精准还原且常态刷新不误清空。</summary>
    [Test]
    public void GodotRebindRow_ListeningVariationTransition_ShouldPreserveCustomNormalVariation()
    {
        var (idleApplied, idleCaptured, idleTarget) = GodotRebindRow.ComputeListeningVariationTransition(
            isListening: false, wasListeningApplied: false, "CustomStyleRowButton", capturedNormalVariation: null, configuredNormalVariation: null, "PrimaryButton");
        var (enterApplied, enterCaptured, enterTarget) = GodotRebindRow.ComputeListeningVariationTransition(
            isListening: true, idleApplied, "CustomStyleRowButton", idleCaptured, configuredNormalVariation: null, "PrimaryButton");
        var (stayApplied, stayCaptured, _) = GodotRebindRow.ComputeListeningVariationTransition(
            isListening: true, enterApplied, "PrimaryButton", enterCaptured, configuredNormalVariation: null, "PrimaryButton");
        var (exitApplied, exitCaptured, exitTarget) = GodotRebindRow.ComputeListeningVariationTransition(
            isListening: false, stayApplied, "PrimaryButton", stayCaptured, configuredNormalVariation: null, "PrimaryButton");
        var (_, _, exitNoNormalTarget) = GodotRebindRow.ComputeListeningVariationTransition(
            isListening: false, wasListeningApplied: true, "PrimaryButton", capturedNormalVariation: null, configuredNormalVariation: null, "PrimaryButton");

        Assert.Multiple(() =>
        {
            Assert.That(idleApplied, Is.False);
            Assert.That(idleTarget, Is.Null);
            Assert.That(enterApplied, Is.True);
            Assert.That(enterCaptured, Is.EqualTo("CustomStyleRowButton"));
            Assert.That(enterTarget, Is.EqualTo("PrimaryButton"));
            Assert.That(stayCaptured, Is.EqualTo("CustomStyleRowButton"));
            Assert.That(exitApplied, Is.False);
            Assert.That(exitCaptured, Is.Null);
            Assert.That(exitTarget, Is.EqualTo("CustomStyleRowButton"));
            Assert.That(exitNoNormalTarget, Is.Empty);
        });
    }

    /// <summary>验证 <see cref="RebindRowController.LastRejectedBinding" /> 记录被拒绝的候选绑定并在重试、成功或重置后清除。</summary>
    [Test]
    public void RebindRowController_LastRejectedBinding_ShouldRecordRejectedCandidateAndClearOnRetryOrReset()
    {
        var keyW = GodotInputBindingStore.LogicalKey(Key.W);
        var keyEsc = GodotInputBindingStore.LogicalKey(Key.Escape);
        var keyF = GodotInputBindingStore.LogicalKey(Key.F);
        var baseline = new InputBindingSnapshot([new InputActionBinding("move_up", [keyW])]);
        var options = new InputRebindOptions
        {
            ReservedBindings = [keyEsc],
        };
        var draft = new InputBindingDraft(baseline, baseline, options);

        var promptController = new RebindRowController("move_up", draft, promptOnConflict: true);
        promptController.BeginListening();
        var rejectedA = promptController.HandleCapturedBinding(keyEsc);
        Assert.Multiple(() =>
        {
            Assert.That(rejectedA.Rejected, Is.True);
            Assert.That(promptController.WasLastAttemptRejected, Is.True);
            Assert.That(promptController.LastRejectedBinding, Is.EqualTo(keyEsc));
        });

        promptController.BeginListening();
        Assert.That(promptController.LastRejectedBinding, Is.Null);
        _ = promptController.HandleCapturedBinding(keyF);
        Assert.Multiple(() =>
        {
            Assert.That(promptController.WasLastAttemptRejected, Is.False);
            Assert.That(promptController.LastRejectedBinding, Is.Null);
        });

        var autoSwapController = new RebindRowController("move_up", draft, promptOnConflict: false);
        autoSwapController.BeginListening();
        var rejectedB = autoSwapController.HandleCapturedBinding(keyEsc);
        Assert.Multiple(() =>
        {
            Assert.That(rejectedB.Rejected, Is.True);
            Assert.That(autoSwapController.LastRejectedBinding, Is.EqualTo(keyEsc));
        });

        autoSwapController.ResetToDefault();
        Assert.Multiple(() =>
        {
            Assert.That(autoSwapController.WasLastAttemptRejected, Is.False);
            Assert.That(autoSwapController.LastRejectedBinding, Is.Null);
        });
    }

    /// <summary>验证 <see cref="GodotRebindRowGroup" /> 自动执行同组互斥监听取消、一键全取消及移除/释放解绑。</summary>
    [Test]
    public void GodotRebindRowGroup_ShouldEnforceMutualExclusionAndCancelAllListening()
    {
        var keyW = GodotInputBindingStore.LogicalKey(Key.W);
        var keyE = GodotInputBindingStore.LogicalKey(Key.E);
        var baseline = new InputBindingSnapshot([
            new InputActionBinding("move_up", [keyW]),
            new InputActionBinding("interact", [keyE]),
        ]);
        var draft = new InputBindingDraft(baseline, baseline);
        var rowA = new RebindRowController("move_up", draft);
        var rowB = new RebindRowController("interact", draft);

        using var group = new GodotRebindRowGroup();
        Assert.Multiple(() =>
        {
            Assert.That(group.Add(rowA), Is.True);
            Assert.That(group.Add(rowA), Is.False);
            Assert.That(group.Add(rowB), Is.True);
            Assert.That(group.Count, Is.EqualTo(2));
            Assert.That(group.IsAnyListening, Is.False);
        });

        rowA.BeginListening();
        Assert.Multiple(() =>
        {
            Assert.That(rowA.IsListening, Is.True);
            Assert.That(rowB.IsListening, Is.False);
            Assert.That(group.IsAnyListening, Is.True);
        });

        rowB.BeginListening();
        Assert.Multiple(() =>
        {
            Assert.That(rowA.IsListening, Is.False);
            Assert.That(rowB.IsListening, Is.True);
            Assert.That(group.CancelAllListening(), Is.True);
            Assert.That(rowB.IsListening, Is.False);
            Assert.That(group.CancelAllListening(), Is.False);
        });

        Assert.That(group.Remove(rowA), Is.True);
        rowA.BeginListening();
        rowB.BeginListening();
        Assert.Multiple(() =>
        {
            Assert.That(rowA.IsListening, Is.True);
            Assert.That(rowB.IsListening, Is.True);
        });
    }

    /// <summary>验证 <see cref="GodotRebindRowGroup" /> 在取消旧行期间外部订阅者重入调用 <c>BeginListening</c> 时仍收敛至最多一行监听且不无限递归。</summary>
    [Test]
    public void GodotRebindRowGroup_ReentrantBeginListeningDuringCancel_ShouldConvergeToSingleListeningRow()
    {
        var baseline = new InputBindingSnapshot([
            new InputActionBinding("move_up", [GodotInputBindingStore.LogicalKey(Key.W)]),
            new InputActionBinding("interact", [GodotInputBindingStore.LogicalKey(Key.E)]),
            new InputActionBinding("reload", [GodotInputBindingStore.LogicalKey(Key.R)]),
        ]);
        var draft = new InputBindingDraft(baseline, baseline);
        var rowA = new RebindRowController("move_up", draft);
        var rowB = new RebindRowController("interact", draft);
        var rowC = new RebindRowController("reload", draft);

        using var group = new GodotRebindRowGroup();
        _ = group.Add(rowA);
        _ = group.Add(rowB);
        _ = group.Add(rowC);

        var reenteredOnce = false;
        rowA.StateChanged += (_, _) =>
        {
            if (!reenteredOnce && !rowA.IsListening)
            {
                reenteredOnce = true;
                rowC.BeginListening();
            }
        };

        rowA.BeginListening();
        rowB.BeginListening();

        Assert.Multiple(() =>
        {
            Assert.That(reenteredOnce, Is.True);
            Assert.That(rowA.IsListening, Is.False);
            Assert.That(rowB.IsListening, Is.False);
            Assert.That(rowC.IsListening, Is.True);
            Assert.That(group.IsAnyListening, Is.True);
        });
    }

    /// <summary>验证 <see cref="GodotRebindRowGroup" /> 面对互相重入激活的对抗订阅者时在有限轮次内安全终止，避免无限递归或栈溢出。</summary>
    [Test]
    public void GodotRebindRowGroup_MutualPingPongReentrantListeners_ShouldTerminateWithinBoundedPasses()
    {
        var baseline = new InputBindingSnapshot([
            new InputActionBinding("move_up", [GodotInputBindingStore.LogicalKey(Key.W)]),
            new InputActionBinding("interact", [GodotInputBindingStore.LogicalKey(Key.E)]),
        ]);
        var draft = new InputBindingDraft(baseline, baseline);
        var rowA = new RebindRowController("move_up", draft);
        var rowB = new RebindRowController("interact", draft);

        using var group = new GodotRebindRowGroup();
        _ = group.Add(rowA);
        _ = group.Add(rowB);

        var pingPongCount = 0;
        rowA.StateChanged += (_, _) =>
        {
            if (!rowA.IsListening && ++pingPongCount < 100)
            {
                rowB.BeginListening();
            }
        };
        rowB.StateChanged += (_, _) =>
        {
            if (!rowB.IsListening && ++pingPongCount < 100)
            {
                rowA.BeginListening();
            }
        };

        rowA.BeginListening();
        Assert.DoesNotThrow(() => rowB.BeginListening());
        Assert.That(pingPongCount, Is.LessThan(100));
    }

    /// <summary>验证 <see cref="SafeOptionButton.ResolveSelectedTooltip" /> 优先保留自定义项提示并验证幂等信号守卫。</summary>
    [Test]
    public void SafeOptionButton_ResolveSelectedTooltipAndIdempotency_ShouldPreferItemTooltipAndGuardDuplicateWiring()
    {
        Assert.Multiple(() =>
        {
            Assert.That(SafeOptionButton.ResolveSelectedTooltip("Custom detail", "Short label"), Is.EqualTo("Custom detail"));
            Assert.That(SafeOptionButton.ResolveSelectedTooltip(string.Empty, "Fallback label"), Is.EqualTo("Fallback label"));
            Assert.That(SafeOptionButton.ResolveSelectedTooltip("   ", "Fallback label"), Is.EqualTo("Fallback label"));
            Assert.That(SafeOptionButton.ResolveSelectedTooltip(itemTooltip: null, "Fallback label"), Is.EqualTo("Fallback label"));
            Assert.That(SafeOptionButton.ResolveSelectedTooltip(itemTooltip: null, itemText: null), Is.Empty);

            Assert.That(SafeOptionButton.ShouldAttachSignal(alreadyWired: false, requested: true), Is.True);
            Assert.That(SafeOptionButton.ShouldAttachSignal(alreadyWired: true, requested: true), Is.False);
            Assert.That(SafeOptionButton.ShouldAttachSignal(alreadyWired: false, requested: false), Is.False);
        });
    }

    /// <summary>验证 <see cref="SegmentedChoiceBar" /> 重复点击去重、紧凑/拉伸标志映射与按标识查找辅助。</summary>
    [Test]
    public void SegmentedChoiceBar_PureHelpers_ShouldDeduplicateActiveClickAndResolveExpandFlagsAndIdLookup()
    {
        Assert.Multiple(() =>
        {
            Assert.That(SegmentedChoiceBar.ShouldEmitChoiceSelected(currentActiveIndex: 1, clickedIndex: 1, itemCount: 3), Is.False);
            Assert.That(SegmentedChoiceBar.ShouldEmitChoiceSelected(currentActiveIndex: 1, clickedIndex: 2, itemCount: 3), Is.True);
            Assert.That(SegmentedChoiceBar.ShouldEmitChoiceSelected(currentActiveIndex: -1, clickedIndex: 0, itemCount: 3), Is.True);
            Assert.That(SegmentedChoiceBar.ShouldEmitChoiceSelected(currentActiveIndex: 0, clickedIndex: -1, itemCount: 3), Is.False);
            Assert.That(SegmentedChoiceBar.ShouldEmitChoiceSelected(currentActiveIndex: 0, clickedIndex: 3, itemCount: 3), Is.False);

            Assert.That(SegmentedChoiceBar.ResolveItemHorizontalSizeFlags(expandItems: true), Is.EqualTo(Control.SizeFlags.ExpandFill));
            Assert.That(SegmentedChoiceBar.ResolveItemHorizontalSizeFlags(expandItems: false), Is.EqualTo(Control.SizeFlags.ShrinkCenter));

            Assert.That(SegmentedChoiceBar.FindChoiceIndexById(SampleChoiceIds, "audio"), Is.EqualTo(1));
            Assert.That(SegmentedChoiceBar.FindChoiceIndexById(SampleChoiceIds, "AUDIO"), Is.EqualTo(-1));
            Assert.That(SegmentedChoiceBar.FindChoiceIndexById(SampleChoiceIds, "missing"), Is.EqualTo(-1));
            Assert.That(SegmentedChoiceBar.FindChoiceIndexById(SampleChoiceIds, " "), Is.EqualTo(-1));
        });
    }

    /// <summary>验证 <see cref="IGameSettingsSection{TDraft}.ResetTransientState" /> 默认接口方法兼容旧实现，且模态切页与关闭清理分发准确。</summary>
    [Test]
    public void SettingsSectionTransientReset_DefaultInterfaceMethodAndModalDispatch_ShouldWorkWithoutBreakingExistingSections()
    {
        IGameSettingsSection<int> legacySection = new LegacyDraftSection("display");
        var customSection = new TrackingTransientDraftSection("controls");
        var otherSection = new TrackingTransientDraftSection("audio");

        Assert.DoesNotThrow(() => legacySection.ResetTransientState());

        var resetters = new Dictionary<string, Action>(StringComparer.Ordinal)
        {
            [legacySection.SectionId] = legacySection.ResetTransientState,
            [customSection.SectionId] = customSection.ResetTransientState,
            [otherSection.SectionId] = otherSection.ResetTransientState,
        };

        GodotSettingsModal.InvokeSectionTransientReset(resetters, "controls");
        GodotSettingsModal.InvokeSectionTransientReset(resetters, "unknown");
        GodotSettingsModal.InvokeSectionTransientReset(resetters, sectionId: null);

        Assert.Multiple(() =>
        {
            Assert.That(customSection.ResetTransientCalls, Is.EqualTo(1));
            Assert.That(otherSection.ResetTransientCalls, Is.Zero);
        });

        GodotSettingsModal.InvokeAllSectionTransientResets(resetters);
        Assert.Multiple(() =>
        {
            Assert.That(customSection.ResetTransientCalls, Is.EqualTo(2));
            Assert.That(otherSection.ResetTransientCalls, Is.EqualTo(1));
        });
    }

    private static void CopyCardMap(
        Dictionary<long, (FakeCard Card, ToastMessage VisualState)> source,
        Dictionary<long, (FakeCard Card, ToastMessage VisualState)> destination)
    {
        destination.Clear();
        foreach (var (id, entry) in source)
        {
            destination[id] = entry;
        }
    }

    private sealed class FakeCard(long id, string text)
    {
        public long Id { get; } = id;

        public string Text { get; set; } = text;

        public bool Freed
        {
            get;
            set;
        }
    }

    private sealed class LegacyDraftSection(string sectionId) : IGameSettingsSection<int>
    {
        public string SectionId { get; } = sectionId;

        public string Title => SectionId;

        public int Order => 0;

        public Control BuildContent(SettingsRowFactory rows, SettingsDraftController<int> draft) =>
            throw new NotSupportedException("Pure managed unit test does not build Godot nodes.");

        public void SyncFromDraft(int draft)
        {
        }

        public void RefreshLocalizedTexts()
        {
        }

        public bool HandleCancelInput() => false;

        public int ResetSectionToDefaults(int currentDraft, int defaultDraft) => defaultDraft;
    }

    private sealed class TrackingTransientDraftSection(string sectionId) : IGameSettingsSection<int>
    {
        public int ResetTransientCalls
        {
            get;
            private set;
        }

        public string SectionId { get; } = sectionId;

        public string Title => SectionId;

        public int Order => 0;

        public Control BuildContent(SettingsRowFactory rows, SettingsDraftController<int> draft) =>
            throw new NotSupportedException("Pure managed unit test does not build Godot nodes.");

        public void SyncFromDraft(int draft)
        {
        }

        public void RefreshLocalizedTexts()
        {
        }

        public bool HandleCancelInput() => false;

        public int ResetSectionToDefaults(int currentDraft, int defaultDraft) => defaultDraft;

        public void ResetTransientState() => ResetTransientCalls++;
    }
}

// 将 Wave 0 轻提示队列零分配性能契约夹具与同分片单元测试共置于单测文件内，便于 verifier 统一执行。
#pragma warning disable MA0048
/// <summary>
///     验证 <see cref="ToastQueueController.Update" /> 与退出进度读取在稳态帧中的零托管堆分配性能契约。
/// </summary>
[TestFixture]
[Category("PerformanceContract")]
[NonParallelizable]
public sealed class Wave0ToastQueueAllocationContractTests
{
    /// <summary>验证包含活跃提示、暂停提示、退出占位槽与等待队列的稳态帧推进严格分配 0 字节。</summary>
    [Test]
    public void ToastQueueController_SteadyStateUpdate_WithActiveAndExitingToasts_ShouldAllocateZeroBytes()
    {
        var controller = new ToastQueueController(maxVisible: 3, defaultDurationSeconds: 10.0)
        {
            MaxQueuedItems = 4,
            MaxCorridorHeightPx = 500f,
            ExitHoldDurationSeconds = 10.0,
        };

        var active = controller.Enqueue("Steady active", ToastSeverity.Info, durationSeconds: 10.0)!;
        var paused = controller.Enqueue("Paused hover", ToastSeverity.Warning, durationSeconds: 10.0)!;
        var exiting = controller.Enqueue("Exiting toast", ToastSeverity.Success, durationSeconds: 0.05)!;
        _ = controller.Enqueue("Overflow waiting", ToastSeverity.Info, durationSeconds: 10.0);
        Assert.That(controller.PauseExpiration(paused.Id, paused: true), Is.True);

        // 触发 exiting 进入退出占位槽并预热稳态路径。
        Assert.That(controller.Update(0.06), Is.True);
        for (var i = 0; i < 8; i++)
        {
            _ = controller.Update(0.001);
            _ = controller.TryGetExitingProgress(0, out _, out _);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 500; i++)
        {
            var changed = controller.Update(0.001);
            if (changed)
            {
                Assert.Fail("Steady-state frame should not expire any toast.");
            }

            for (var e = 0; e < controller.ExitingCount; e++)
            {
                _ = controller.TryGetExitingProgress(e, out _, out _);
            }
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Multiple(() =>
        {
            Assert.That(allocated, Is.Zero, "Steady-state ToastQueueController.Update and exiting progress reads must allocate 0 bytes.");
            Assert.That(controller.ActiveCount, Is.EqualTo(2));
            Assert.That(controller.ExitingCount, Is.EqualTo(1));
            Assert.That(controller.QueuedCount, Is.EqualTo(1));
            Assert.That(controller.ActiveMessages[0].Id, Is.EqualTo(active.Id));
            Assert.That(controller.ActiveMessages[0].RemainingSeconds, Is.LessThan(9.5));
            Assert.That(controller.ExitingMessages[0].Id, Is.EqualTo(exiting.Id));
            Assert.That(controller.ExitingMessages[0].RemainingSeconds, Is.LessThan(9.6));
        });
    }
}
#pragma warning restore MA0048
