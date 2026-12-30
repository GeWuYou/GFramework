// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;
using GFramework.Game.Setting;
using GFramework.Godot.Input;
using GFramework.Godot.UI.Settings;
using Godot;
using NUnit.Framework;

namespace GFramework.Godot.Tests.UI.Settings;

/// <summary>
///     验证 <see cref="SettingsShellController" />、<see cref="RebindRowController" /> 与 <see cref="SettingsRowFactory" /> 纯逻辑契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SettingsShellAndRebindTests
{
    /// <summary>验证设置外壳按 Order 与 SectionId 稳定排序并事务性地 Apply/Revert/Reset。</summary>
    [Test]
    public async Task SettingsShellController_Should_OrderSectionsAndCoordinateTransactions()
    {
        var controller = new SettingsShellController();
        var controls = new StubSettingsSection("controls", "Controls", SettingsSectionOrders.Controls);
        var audio = new StubSettingsSection("audio", "Audio", SettingsSectionOrders.Audio);
        var customB = new StubSettingsSection("z_custom", "Z", SettingsSectionOrders.CustomBase);
        var customA = new StubSettingsSection("a_custom", "A", SettingsSectionOrders.CustomBase);

        controller.RegisterSection(controls);
        controller.RegisterSection(audio);
        controller.RegisterSection(customB);
        controller.RegisterSection(customA);

        Assert.That(
            new[] { controller.Sections[0].SectionId, controller.Sections[1].SectionId, controller.Sections[2].SectionId, controller.Sections[3].SectionId },
            Is.EqualTo(["audio", "controls", "a_custom", "z_custom"]));

        var dirtyNotifications = new List<bool>();
        controller.DirtyStateChanged += (_, args) => dirtyNotifications.Add(args.HasUnsavedChanges);

        audio.MarkDirty(dirty: true);
        Assert.That(controller.HasUnsavedChanges, Is.True);
        Assert.That(dirtyNotifications[^1], Is.True);

        var appliedCount = await controller.ApplyAllAsync();
        Assert.That(appliedCount, Is.EqualTo(1));
        Assert.That(audio.ApplyCalls, Is.EqualTo(1));
        Assert.That(controls.ApplyCalls, Is.EqualTo(0));
        Assert.That(controller.HasUnsavedChanges, Is.False);

        controls.MarkDirty(dirty: true);
        await controller.RevertAllAsync();
        Assert.That(controls.RevertCalls, Is.EqualTo(1));
        Assert.That(controller.HasUnsavedChanges, Is.False);

        Assert.That(controller.SelectSectionById("controls"), Is.True);
        Assert.That(await controller.ResetActiveSectionAsync(), Is.True);
        Assert.That(controls.ResetCalls, Is.EqualTo(1));
    }

    /// <summary>验证改键行控制器检测冲突、弹出挂起确认、确认互换与取消恢复语义。</summary>
    [Test]
    public void RebindRowController_Should_PromptOnConflictAndSwapWhenConfirmed()
    {
        var keyW = GodotInputBindingStore.LogicalKey(Key.W);
        var keyE = GodotInputBindingStore.LogicalKey(Key.E);
        var keyF = GodotInputBindingStore.LogicalKey(Key.F);
        var baseline = new InputBindingSnapshot([
            new InputActionBinding("move_up", [keyW]),
            new InputActionBinding("interact", [keyE]),
        ]);
        var draft = new InputBindingDraft(baseline, baseline);
        var row = new RebindRowController("move_up", draft, promptOnConflict: true);

        RebindConflictInfo? observedConflict = null;
        row.ConflictDetected += (_, args) => observedConflict = args.Conflict;

        row.BeginListening();
        Assert.That(row.IsListening, Is.True);

        // Pressing key already bound to "interact" enters conflict confirmation instead of silently clobbering.
        var conflictOutcome = row.HandleCapturedBinding(keyE);
        Assert.Multiple(() =>
        {
            Assert.That(conflictOutcome.Handled, Is.True);
            Assert.That(conflictOutcome.Applied, Is.False);
            Assert.That(conflictOutcome.Conflict, Is.Not.Null);
            Assert.That(observedConflict?.ConflictingAction, Is.EqualTo("interact"));
            Assert.That(row.Status, Is.EqualTo(RebindRowStatus.AwaitingConflictConfirmation));
        });

        // Confirming swap exchanges W and E between move_up and interact.
        var swapResult = row.ConfirmConflictSwap();
        Assert.Multiple(() =>
        {
            Assert.That(swapResult, Is.Not.Null);
            Assert.That(swapResult!.Changed, Is.True);
            Assert.That(row.Status, Is.EqualTo(RebindRowStatus.Idle));
            Assert.That(draft.GetBindings("move_up").Bindings[0].Code, Is.EqualTo(keyE.Code));
            Assert.That(draft.GetBindings("interact").Bindings[0].Code, Is.EqualTo(keyW.Code));
        });

        // Unconflicted rebind applies immediately, and ResetToDefault restores W.
        row.BeginListening();
        var directOutcome = row.HandleCapturedBinding(keyF);
        Assert.That(directOutcome.Applied, Is.True);
        Assert.That(row.GetCurrentPrimaryBinding()?.Code, Is.EqualTo(keyF.Code));

        row.ResetToDefault();
        Assert.That(row.GetCurrentPrimaryBinding()?.Code, Is.EqualTo(keyW.Code));
    }

    /// <summary>
    ///     验证 <see cref="GodotRebindRow" /> 监听态输入过滤与取消规则：
    ///     忽略滚轮滚动与重置/取消按钮点击、点击行外区域取消监听并透传、支持 Escape/<c>ui_cancel</c>/手柄 B 取消，
    ///     并按阈值接受手柄扳机轴（<see cref="InputEventJoypadMotion" />）输入。
    /// </summary>
    [Test]
    public void GodotRebindRow_InputFilters_ShouldIgnoreWheelAndButtons_SupportCancelTriggers_AndAcceptJoypadAxes()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotRebindRow.IsMouseWheelButton(MouseButton.WheelUp), Is.True);
            Assert.That(GodotRebindRow.IsMouseWheelButton(MouseButton.WheelDown), Is.True);
            Assert.That(GodotRebindRow.IsMouseWheelButton(MouseButton.Left), Is.False);

            Assert.That(
                GodotRebindRow.ClassifyMouseInput(MouseButton.WheelUp, isInsideRow: true, isOnControlActionButton: false),
                Is.EqualTo(GodotRebindRow.MouseListeningDecision.IgnorePassThrough));
            Assert.That(
                GodotRebindRow.ClassifyMouseInput(MouseButton.Left, isInsideRow: true, isOnControlActionButton: true),
                Is.EqualTo(GodotRebindRow.MouseListeningDecision.IgnorePassThrough));
            Assert.That(
                GodotRebindRow.ClassifyMouseInput(MouseButton.Left, isInsideRow: false, isOnControlActionButton: false),
                Is.EqualTo(GodotRebindRow.MouseListeningDecision.CancelPassThrough));
            Assert.That(
                GodotRebindRow.ClassifyMouseInput(MouseButton.Right, isInsideRow: true, isOnControlActionButton: false),
                Is.EqualTo(GodotRebindRow.MouseListeningDecision.CaptureBinding));

            Assert.That(GodotRebindRow.IsCancelTrigger(Key.Escape, JoyButton.Invalid, isUiCancelActionPressed: false), Is.True);
            Assert.That(GodotRebindRow.IsCancelTrigger(Key.None, JoyButton.B, isUiCancelActionPressed: false), Is.True);
            Assert.That(GodotRebindRow.IsCancelTrigger(Key.None, JoyButton.Invalid, isUiCancelActionPressed: true), Is.True);
            Assert.That(GodotRebindRow.IsCancelTrigger(Key.Space, JoyButton.A, isUiCancelActionPressed: false), Is.False);

            Assert.That(GodotRebindRow.IsJoypadAxisAboveThreshold(0.15f), Is.False);
            Assert.That(GodotRebindRow.IsJoypadAxisAboveThreshold(float.NaN), Is.False);
            Assert.That(GodotRebindRow.IsJoypadAxisAboveThreshold(0.5f), Is.True);
            Assert.That(GodotRebindRow.IsJoypadAxisAboveThreshold(-0.85f), Is.True);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotRebindRow.IsViewportPointInsideControl" /> 在缩放、平移与旋转的
    ///     <see cref="CanvasLayer" /> / 控件变换下通过逆矩阵转换视口坐标进行命中检测，而非错误依赖未含画布变换的全局矩形；
    ///     并验证奇异变换（零缩放）与非正尺寸安全返回 <see langword="false" />。
    /// </summary>
    [Test]
    public void GodotRebindRow_IsViewportPointInsideControl_ShouldRespectScaledOffsetAndRotatedCanvasTransforms()
    {
        // CanvasLayer Offset=(200, 100), Scale=(2, 2); Control 本地位置=(10, 20), 尺寸=(100, 40)
        // 视口空间对应矩形为 [220..420, 140..220]。
        var canvasTransform = new Transform2D(new Vector2(2f, 0f), new Vector2(0f, 2f), new Vector2(200f, 100f));
        var controlGlobalTransform = new Transform2D(0f, new Vector2(10f, 20f));
        var globalWithCanvas = canvasTransform * controlGlobalTransform;
        var controlSize = new Vector2(100f, 40f);

        // 顺时针旋转 90° 后位于原点 (300, 100)：局部 (x, y) 映射至 (300 - y, 100 + x)。
        // 局部尺寸 (100, 40) 在视口中占据 X:[260..300], Y:[100..200]。
        var rotatedTransform = new Transform2D(MathF.PI / 2f, new Vector2(300f, 100f));
        var degenerateScale = new Transform2D(Vector2.Zero, Vector2.Zero, new Vector2(50f, 50f));

        Assert.Multiple(() =>
        {
            // 位于缩放+偏移后视口矩形内部的点命中。
            Assert.That(
                GodotRebindRow.IsViewportPointInsideControl(globalWithCanvas, controlSize, new Vector2(300f, 180f)),
                Is.True);
            // 若错误比较未含 CanvasLayer 变换的 GetGlobalRect ([10..110, 20..60]) 会误判为命中，此处必须返回 false。
            Assert.That(
                GodotRebindRow.IsViewportPointInsideControl(globalWithCanvas, controlSize, new Vector2(50f, 40f)),
                Is.False);
            Assert.That(
                GodotRebindRow.IsViewportPointInsideControl(globalWithCanvas, controlSize, new Vector2(421f, 180f)),
                Is.False);

            // 旋转 90° 控件内部点 (280, 150) 命中，旋转前未变换区域点 (350, 120) 不命中。
            Assert.That(
                GodotRebindRow.IsViewportPointInsideControl(rotatedTransform, controlSize, new Vector2(280f, 150f)),
                Is.True);
            Assert.That(
                GodotRebindRow.IsViewportPointInsideControl(rotatedTransform, controlSize, new Vector2(350f, 120f)),
                Is.False);

            // 零缩放奇异变换与零尺寸控件必须安全返回 false。
            Assert.That(
                GodotRebindRow.IsViewportPointInsideControl(degenerateScale, controlSize, new Vector2(50f, 50f)),
                Is.False);
            Assert.That(
                GodotRebindRow.IsViewportPointInsideControl(globalWithCanvas, Vector2.Zero, new Vector2(220f, 140f)),
                Is.False);
            Assert.That(
                GodotRebindRow.IsViewportPointInsideControl(globalWithCanvas, controlSize, new Vector2(float.NaN, 180f)),
                Is.False);
        });
    }

    /// <summary>验证设置行工厂的纯格式化与滑条范围夹取辅助方法。</summary>
    [Test]
    public void SettingsRowFactoryHelpers_Should_FormatAndClampValuesDeterministically()
    {
        Assert.Multiple(() =>
        {
            Assert.That(SettingsRowFactory.FormatPercentage(0.756), Is.EqualTo("76%"));
            Assert.That(SettingsRowFactory.FormatPercentage(double.NaN), Is.EqualTo("0%"));
            Assert.That(SettingsRowFactory.FormatDecimal(1.2345, decimals: 2), Is.EqualTo("1.23"));
            Assert.That(SettingsRowFactory.ClampSliderValue(1.5, 0.0, 1.0), Is.EqualTo(1.0));
            Assert.That(SettingsRowFactory.ClampSliderValue(double.PositiveInfinity, 0.2, 1.0), Is.EqualTo(0.2));
        });
    }

    /// <summary>验证异步事务保留调用方同步上下文并串行阻止重叠调用。</summary>
    [Test]
    public async Task SettingsShellController_Should_PreserveContextAndSerializeOperations()
    {
        var controller = new SettingsShellController();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = new StubSettingsSection("first", "First", SettingsSectionOrders.Audio) { OnApplyAsync = _ => gate.Task };
        var second = new StubSettingsSection("second", "Second", SettingsSectionOrders.Video);
        SynchronizationContext? secondObservedContext = null;
        SynchronizationContext? dirtyEventObservedContext = null;
        second.OnApplyAsync = _ =>
        {
            secondObservedContext = SynchronizationContext.Current;
            return Task.CompletedTask;
        };

        controller.RegisterSection(first);
        controller.RegisterSection(second);
        first.MarkDirty(dirty: true);
        second.MarkDirty(dirty: true);

        var customContext = new InlineTrackingSynchronizationContext();
        var previousContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(customContext);
        try
        {
            controller.DirtyStateChanged += (_, _) => dirtyEventObservedContext = SynchronizationContext.Current;

            var applyTask = controller.ApplyAllAsync();
            Assert.That(controller.IsBusy, Is.True);
            Assert.That(controller.SelectSection(1), Is.False);
            _ = Assert.ThrowsAsync<InvalidOperationException>(() => controller.RevertAllAsync());
            Assert.That(await controller.TryApplyAllAsync(), Is.False);

            gate.SetResult();
            var applied = await applyTask;
            Assert.Multiple(() =>
            {
                Assert.That(applied, Is.EqualTo(2));
                Assert.That(controller.IsBusy, Is.False);
                Assert.That(secondObservedContext, Is.SameAs(customContext));
                Assert.That(dirtyEventObservedContext, Is.SameAs(customContext));
            });
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
        }
    }

    /// <summary>验证保存异常被 TryApplyAllAsync 捕获上报，同时保留未保存草稿供重试。</summary>
    [Test]
    public async Task SettingsShellController_Should_SurfaceRecoverableErrorsAndPreserveDirtyDraft()
    {
        var controller = new SettingsShellController();
        var section = new StubSettingsSection("audio", "Audio", SettingsSectionOrders.Audio)
        {
            OnApplyAsync = _ => Task.FromException(new InvalidOperationException("Disk full")),
        };
        controller.RegisterSection(section);
        section.MarkDirty(dirty: true);

        SettingsShellOperationFailedEventArgs? failure = null;
        controller.OperationFailed += (_, args) => failure = args;

        var ok = await controller.TryApplyAllAsync();
        Assert.Multiple(() =>
        {
            Assert.That(ok, Is.False);
            Assert.That(controller.IsBusy, Is.False);
            Assert.That(controller.HasUnsavedChanges, Is.True);
            Assert.That(failure?.OperationName, Is.EqualTo("Apply"));
            Assert.That(failure?.Exception.Message, Is.EqualTo("Disk full"));
        });
    }

    /// <summary>验证未注册任何分组时 TryResetActiveSectionAsync 返回 false，注册激活分组后返回 true。</summary>
    [Test]
    public async Task TryResetActiveSectionAsync_Should_PreserveInnerBooleanResult()
    {
        var controller = new SettingsShellController();
        Assert.That(await controller.TryResetActiveSectionAsync(), Is.False);

        var section = new StubSettingsSection("audio", "Audio", SettingsSectionOrders.Audio);
        controller.RegisterSection(section);

        Assert.That(await controller.TryResetActiveSectionAsync(), Is.True);
        Assert.That(section.ResetCalls, Is.EqualTo(1));
    }

    /// <summary>
    ///     验证跨分组共享 <see cref="SettingsDraftController{TDraft}" /> 的联合脏追踪、原子提交、回滚、
    ///     单分组默认重置（保留其他分组未保存修改）与全分组默认重置。
    /// </summary>
    [Test]
    public async Task SettingsShellController_SharedDraft_Should_CoordinateDirtyCommitRevertAndScopedReset()
    {
        var committed = new TestShellDraft(Volume: 0.8f, Fullscreen: false);
        var defaults = new TestShellDraft(Volume: 1.0f, Fullscreen: true);
        var previewSnapshots = new List<TestShellDraft>();
        var draftController = new SettingsDraftController<TestShellDraft>();
        using var shell = CreateSharedDraftShell(
            draftController,
            () => committed,
            defaults,
            next => committed = next,
            previewSnapshots.Add,
            out var audio,
            out var video);

        var dirtyEvents = new List<bool>();
        shell.DirtyStateChanged += (_, args) => dirtyEvents.Add(args.HasUnsavedChanges);

        draftController.Update(static d => d with { Volume = 0.4f });
        Assert.That(shell.HasSharedDraft && shell.HasUnsavedChanges && dirtyEvents[^1], Is.True);
        draftController.Update(static d => d with { Volume = 0.8f });
        Assert.That(shell.HasUnsavedChanges, Is.False);

        await draftController.PreviewAsync(
            static d => d with { Volume = 0.3f, Fullscreen = true },
            static (_, _) => Task.CompletedTask);
        Assert.That(shell.SelectSectionById("video"), Is.True);
        Assert.That(await shell.ResetActiveSectionAsync(), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(draftController.Current.Volume, Is.EqualTo(0.3f));
            Assert.That(draftController.Current.Fullscreen, Is.True);
            Assert.That(audio.SyncedDrafts[^1].Volume, Is.EqualTo(0.3f));
            Assert.That(video.SyncedDrafts[^1].Fullscreen, Is.True);
        });

        await shell.RevertAllAsync();
        Assert.That(shell.HasUnsavedChanges, Is.False);
        Assert.That(previewSnapshots, Is.EqualTo((TestShellDraft[])[committed]));

        await shell.ResetAllSectionsAsync();
        var applied = await shell.ApplyAllAsync();
        Assert.Multiple(() =>
        {
            Assert.That(applied, Is.EqualTo(1));
            Assert.That(committed, Is.EqualTo(defaults));
            Assert.That(shell.HasUnsavedChanges, Is.False);
        });
    }

    private static SettingsShellController CreateSharedDraftShell(
        SettingsDraftController<TestShellDraft> draftController,
        Func<TestShellDraft> readCommitted,
        TestShellDraft defaults,
        Action<TestShellDraft> writeCommitted,
        Action<TestShellDraft> onPreviewRevert,
        out StubDraftSection audio,
        out StubDraftSection video)
    {
        var shell = new SettingsShellController();
        shell.ConfigureDraft(
            draftController,
            readCommitted,
            () => defaults,
            (next, _) =>
            {
                writeCommitted(next);
                return Task.CompletedTask;
            },
            (reverted, _) =>
            {
                onPreviewRevert(reverted);
                return Task.CompletedTask;
            });

        audio = new StubDraftSection("audio", "Audio", SettingsSectionOrders.Audio, static (c, d) => c with { Volume = d.Volume });
        video = new StubDraftSection("video", "Video", SettingsSectionOrders.Video, static (c, d) => c with { Fullscreen = d.Fullscreen });
        shell.RegisterDraftSection(audio);
        shell.RegisterDraftSection(video);
        return shell;
    }

    /// <summary>验证 RefreshLocalizedTexts、HandleCancelInput 路由优先级与 Dispose 解绑清理。</summary>
    [Test]
    public async Task SettingsShellController_LocalizationCancelRoutingAndDispose_Should_Work()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var section = new StubSettingsSection("controls", "Controls", SettingsSectionOrders.Controls)
        {
            OnApplyAsync = _ => gate.Task,
        };
        var controller = new SettingsShellController();
        controller.RegisterSection(section);

        var localizedRefreshed = 0;
        controller.LocalizedTextsRefreshed += (_, _) => localizedRefreshed++;
        controller.RefreshLocalizedTexts();
        Assert.Multiple(() =>
        {
            Assert.That(section.LocalizedRefreshCalls, Is.EqualTo(1));
            Assert.That(localizedRefreshed, Is.EqualTo(1));
        });

        // 1. 活动分组消费取消输入（如取消改键监听）时优先拦截且不触发 CancelRequested。
        var cancelRequestedCount = 0;
        controller.CancelRequested += (_, args) =>
        {
            cancelRequestedCount++;
            args.Handled = true;
        };
        section.ConsumeCancelInput = true;
        Assert.Multiple(() =>
        {
            Assert.That(controller.HandleCancelInput(), Is.True);
            Assert.That(cancelRequestedCount, Is.Zero);
        });

        // 2. 活动分组未消费时交由 CancelRequested 订阅者处理。
        section.ConsumeCancelInput = false;
        Assert.Multiple(() =>
        {
            Assert.That(controller.HandleCancelInput(), Is.True);
            Assert.That(cancelRequestedCount, Is.EqualTo(1));
        });

        // 3. 事务忙碌时直接吞掉取消输入，避免中途关闭导致半落盘。
        section.MarkDirty(dirty: true);
        var busyApply = controller.ApplyAllAsync();
        Assert.Multiple(() =>
        {
            Assert.That(controller.HandleCancelInput(), Is.True);
            Assert.That(cancelRequestedCount, Is.EqualTo(1));
        });
        gate.SetResult();
        await busyApply;

        // 4. Dispose 解绑所有分组事件，后续分组状态变化不再触发外壳事件。
        var dirtyAfterDispose = 0;
        controller.DirtyStateChanged += (_, _) => dirtyAfterDispose++;
        controller.Dispose();
        section.MarkDirty(dirty: true);
        Assert.That(dirtyAfterDispose, Is.Zero);
    }

    /// <summary>验证已注册草稿分组时重复调用 <see cref="SettingsShellController.ConfigureDraft{TDraft}" /> 会抛出 <see cref="InvalidOperationException" />，避免孤立既有分组。</summary>
    [Test]
    public async Task SettingsShellController_ConfigureDraft_WhenDraftSectionsRegistered_ShouldThrowInvalidOperationException()
    {
        var committed = new TestShellDraft(Volume: 0.7f, Fullscreen: false);
        var defaults = new TestShellDraft(Volume: 1.0f, Fullscreen: true);
        var firstDraft = new SettingsDraftController<TestShellDraft>();
        using var shell = CreateSharedDraftShell(
            firstDraft,
            () => committed,
            defaults,
            next => committed = next,
            static _ => { },
            out _,
            out _);

        var secondDraft = new SettingsDraftController<TestShellDraft>();
        _ = Assert.Throws<InvalidOperationException>(() =>
            shell.ConfigureDraft(
                secondDraft,
                () => committed,
                () => defaults,
                static (_, _) => Task.CompletedTask));

        // 原草稿绑定仍保持有效，既有分组可正常提交。
        firstDraft.Update(static d => d with { Volume = 0.25f });
        Assert.That(await shell.ApplyAllAsync(), Is.EqualTo(1));
        Assert.That(committed.Volume, Is.EqualTo(0.25f));

        // 全部注销草稿分组后允许重新配置共享草稿。
        Assert.That(shell.UnregisterSection("audio"), Is.True);
        Assert.That(shell.UnregisterSection("video"), Is.True);
        Assert.DoesNotThrow(() =>
            shell.ConfigureDraft(
                secondDraft,
                () => committed,
                () => defaults,
                static (_, _) => Task.CompletedTask));
    }

    /// <summary>验证 <see cref="SettingsShellTreeLifecycle" /> 在节点离开并重新进入场景树时重建令牌并幂等重连事件，而不重复构建视觉树。</summary>
    [Test]
    public void SettingsShellTreeLifecycle_ReenterTreeAfterExit_ShouldReconnectWithoutRebuildingTree()
    {
        var buildCount = 0;
        var wireCount = 0;
        var unwireCount = 0;
        var syncCount = 0;
        var lifecycle = new SettingsShellTreeLifecycle(
            () => buildCount++,
            () => wireCount++,
            () => unwireCount++,
            () => syncCount++);

        // 首次进入场景树：_EnterTree 先于 _Ready，尚未建树时不提前绑定。
        lifecycle.OnEnterTree();
        Assert.Multiple(() =>
        {
            Assert.That(lifecycle.IsTreeBuilt, Is.False);
            Assert.That(lifecycle.IsWired, Is.False);
            Assert.That(wireCount, Is.Zero);
        });

        lifecycle.OnReady();
        var firstToken = lifecycle.LifetimeToken;
        Assert.Multiple(() =>
        {
            Assert.That(buildCount, Is.EqualTo(1));
            Assert.That(wireCount, Is.EqualTo(1));
            Assert.That(syncCount, Is.EqualTo(1));
            Assert.That(firstToken.IsCancellationRequested, Is.False);
        });

        // 从场景树移除：解绑并取消当前挂载令牌。
        lifecycle.OnExitTree();
        Assert.Multiple(() =>
        {
            Assert.That(lifecycle.IsWired, Is.False);
            Assert.That(unwireCount, Is.EqualTo(1));
            Assert.That(firstToken.IsCancellationRequested, Is.True);
        });

        // 重新加入场景树（Godot 不再触发 _Ready）：自动重连且不重建树、不双绑。
        lifecycle.OnEnterTree();
        lifecycle.OnEnterTree();
        var secondToken = lifecycle.LifetimeToken;
        Assert.Multiple(() =>
        {
            Assert.That(buildCount, Is.EqualTo(1));
            Assert.That(wireCount, Is.EqualTo(2));
            Assert.That(unwireCount, Is.EqualTo(1));
            Assert.That(syncCount, Is.EqualTo(3));
            Assert.That(lifecycle.IsWired, Is.True);
            Assert.That(secondToken.IsCancellationRequested, Is.False);
        });

        lifecycle.OnExitTree();
        Assert.That(secondToken.IsCancellationRequested, Is.True);
    }

    /// <summary>验证在途 Commit 或 Revert 等待期间取消令牌触发（例如节点离开场景树）后，完成后不再回写 <see cref="IGameSettingsSection{TDraft}.SyncFromDraft" /> 触碰已释放控件。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SettingsShellController_SharedDraft_WhenCanceledDuringInFlightCommitOrRevert_ShouldNotSyncFreedSections()
    {
        var committed = new TestShellDraft(Volume: 0.8f, Fullscreen: false);
        var defaults = new TestShellDraft(Volume: 1.0f, Fullscreen: true);
        var commitStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseCommit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var revertStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseRevert = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var draft = new SettingsDraftController<TestShellDraft>();
        using var shell = new SettingsShellController();
        shell.ConfigureDraft(
            draft,
            () => committed,
            () => defaults,
            async (next, _) =>
            {
                commitStarted.TrySetResult();
                await releaseCommit.Task.ConfigureAwait(false);
                committed = next;
            },
            async (_, _) =>
            {
                revertStarted.TrySetResult();
                await releaseRevert.Task.ConfigureAwait(false);
            });

        var audio = new StubDraftSection("audio", "Audio", SettingsSectionOrders.Audio, static (c, d) => c with { Volume = d.Volume });
        shell.RegisterDraftSection(audio);

        draft.Update(static d => d with { Volume = 0.4f });
        using var commitCts = new CancellationTokenSource();
        var applyTask = shell.ApplyAllAsync(commitCts.Token);
        await commitStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None).ConfigureAwait(false);
        var syncedBeforeCommitCancel = audio.SyncedDrafts.Count;
        await commitCts.CancelAsync().ConfigureAwait(false);
        releaseCommit.TrySetResult();
        _ = await Assert.CatchAsync<OperationCanceledException>(() => applyTask).ConfigureAwait(false);
        Assert.That(audio.SyncedDrafts, Has.Count.EqualTo(syncedBeforeCommitCancel));

        await draft.PreviewAsync(static d => d with { Volume = 0.2f }, static (_, _) => Task.CompletedTask, CancellationToken.None)
            .ConfigureAwait(false);
        using var revertCts = new CancellationTokenSource();
        var revertTask = shell.RevertAllAsync(revertCts.Token);
        await revertStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None).ConfigureAwait(false);
        var syncedBeforeRevertCancel = audio.SyncedDrafts.Count;
        await revertCts.CancelAsync().ConfigureAwait(false);
        releaseRevert.TrySetResult();
        _ = await Assert.CatchAsync<OperationCanceledException>(() => revertTask).ConfigureAwait(false);
        Assert.That(audio.SyncedDrafts, Has.Count.EqualTo(syncedBeforeRevertCancel));
    }

    /// <summary>验证永久销毁调用 <see cref="SettingsShellTreeLifecycle.OnPermanentDestroy" /> 会释放内部控制器并解绑共享草稿，而临时退出场景树仍保持可复用。</summary>
    [Test]
    public void SettingsShellTreeLifecycle_PermanentDestroy_ShouldDisposeControllerAndUnsubscribeDraft()
    {
        var committed = new TestShellDraft(Volume: 0.7f, Fullscreen: false);
        var defaults = new TestShellDraft(Volume: 1.0f, Fullscreen: true);
        var draft = new SettingsDraftController<TestShellDraft>();
        var controller = CreateSharedDraftShell(
            draft,
            () => committed,
            defaults,
            next => committed = next,
            static _ => { },
            out _,
            out _);

        var dirtyCount = 0;
        controller.DirtyStateChanged += (_, _) => dirtyCount++;

        var disposeCalls = 0;
        var lifecycle = new SettingsShellTreeLifecycle(
            static () => { },
            static () => { },
            static () => { },
            static () => { },
            () =>
            {
                disposeCalls++;
                controller.Dispose();
            });

        lifecycle.OnReady();
        lifecycle.OnExitTree();
        lifecycle.OnEnterTree();
        draft.Update(static d => d with { Volume = 0.5f });
        Assert.Multiple(() =>
        {
            Assert.That(disposeCalls, Is.Zero);
            Assert.That(dirtyCount, Is.EqualTo(1));
        });

        lifecycle.OnPermanentDestroy();
        lifecycle.OnPermanentDestroy();
        lifecycle.OnEnterTree();
        draft.Update(static d => d with { Volume = 0.2f });

        Assert.Multiple(() =>
        {
            Assert.That(lifecycle.IsPermanentlyDisposed, Is.True);
            Assert.That(lifecycle.IsWired, Is.False);
            Assert.That(disposeCalls, Is.EqualTo(1));
            Assert.That(dirtyCount, Is.EqualTo(1));
        });
    }

    /// <summary>验证在途 <see cref="SettingsShellController.ApplyAllAsync" /> 或 <see cref="SettingsShellController.RevertAllAsync" /> 等待期间释放控制器不会因集合被清空而抛出 <see cref="InvalidOperationException" />。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SettingsShellController_DisposeDuringInFlightApplyOrRevert_ShouldCompleteWithoutCollectionModifiedError()
    {
        var applyStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseApply = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var applyController = new SettingsShellController();
        var applyFirst = new StubSettingsSection("first", "First", SettingsSectionOrders.Audio)
        {
            OnApplyAsync = async _ =>
            {
                applyStarted.TrySetResult();
                await releaseApply.Task.ConfigureAwait(false);
            },
        };
        var applySecond = new StubSettingsSection("second", "Second", SettingsSectionOrders.Video);
        applyController.RegisterSection(applyFirst);
        applyController.RegisterSection(applySecond);
        applyFirst.MarkDirty(dirty: true);
        applySecond.MarkDirty(dirty: true);

        var applyTask = applyController.ApplyAllAsync();
        await applyStarted.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        applyController.Dispose();
        releaseApply.TrySetResult();
        var applied = await applyTask.ConfigureAwait(false);

        var revertStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseRevert = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var revertController = new SettingsShellController();
        var revertFirst = new StubSettingsSection("first", "First", SettingsSectionOrders.Audio)
        {
            OnRevertAsync = async _ =>
            {
                revertStarted.TrySetResult();
                await releaseRevert.Task.ConfigureAwait(false);
            },
        };
        var revertSecond = new StubSettingsSection("second", "Second", SettingsSectionOrders.Video);
        revertController.RegisterSection(revertFirst);
        revertController.RegisterSection(revertSecond);

        var revertTask = revertController.RevertAllAsync();
        await revertStarted.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        revertController.Dispose();
        releaseRevert.TrySetResult();
        await revertTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(applied, Is.EqualTo(1));
            Assert.That(applySecond.ApplyCalls, Is.Zero);
            Assert.That(applyController.IsBusy, Is.False);
            Assert.That(revertSecond.RevertCalls, Is.Zero);
            Assert.That(revertController.IsBusy, Is.False);
        });
    }

    /// <summary>验证在遍历快照期间若后续分组被中途注销，控制器不会再调用已注销分组的回调。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SettingsShellController_UnregisterSectionMidLoop_ShouldSkipRemovedSection()
    {
        using var controller = new SettingsShellController();
        var second = new StubSettingsSection("second", "Second", SettingsSectionOrders.Video);
        var first = new StubSettingsSection("first", "First", SettingsSectionOrders.Audio)
        {
            OnApplyAsync = ct =>
            {
                _ = ct;
                _ = controller.UnregisterSection("second");
                return Task.CompletedTask;
            },
        };
        controller.RegisterSection(first);
        controller.RegisterSection(second);
        first.MarkDirty(dirty: true);
        second.MarkDirty(dirty: true);

        var applied = await controller.ApplyAllAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(applied, Is.EqualTo(1));
            Assert.That(first.ApplyCalls, Is.EqualTo(1));
            Assert.That(second.ApplyCalls, Is.Zero);
        });
    }

    private sealed record TestShellDraft(float Volume, bool Fullscreen);

    private sealed class StubDraftSection(
        string id,
        string title,
        int order,
        Func<TestShellDraft, TestShellDraft, TestShellDraft> resetFunc)
        : IGameSettingsSection<TestShellDraft>
    {
        /// <inheritdoc />
        public string SectionId { get; } = id;

        /// <inheritdoc />
        public string Title { get; } = title;

        /// <inheritdoc />
        public int Order { get; } = order;

        /// <summary>获取分组历次通过 SyncFromDraft 接收到的草稿快照记录。</summary>
        public List<TestShellDraft> SyncedDrafts { get; } = [];

        public int LocalizedRefreshCalls
        {
            get; private set;
        }

        public bool ConsumeCancelInput
        {
            get; set;
        }

        /// <inheritdoc />
        public Control BuildContent(SettingsRowFactory rows, SettingsDraftController<TestShellDraft> draft) =>
            throw new NotSupportedException();

        /// <inheritdoc />
        public void SyncFromDraft(TestShellDraft draft) => SyncedDrafts.Add(draft);

        /// <inheritdoc />
        public void RefreshLocalizedTexts() => LocalizedRefreshCalls++;

        /// <inheritdoc />
        public bool HandleCancelInput() => ConsumeCancelInput;

        /// <summary>仅将指定草稿分组对应字段重置为默认值并同步全部分组。</summary>
        public TestShellDraft ResetSectionToDefaults(TestShellDraft currentDraft, TestShellDraft defaultDraft) =>
            resetFunc(currentDraft, defaultDraft);
    }

    private sealed class InlineTrackingSynchronizationContext : SynchronizationContext
    {
        /// <inheritdoc />
        public override void Post(SendOrPostCallback d, object? state)
        {
            var prev = Current;
            SetSynchronizationContext(this);
            try
            {
                d(state);
            }
            finally
            {
                SetSynchronizationContext(prev);
            }
        }
    }

    private sealed class StubSettingsSection(string id, string title, int order) : IGameSettingsSection
    {
        public Func<CancellationToken, Task>? OnApplyAsync
        {
            get; set;
        }

        public Func<CancellationToken, Task>? OnRevertAsync
        {
            get; set;
        }

        /// <inheritdoc />
        public string SectionId { get; } = id;

        /// <inheritdoc />
        public string Title { get; } = title;

        /// <inheritdoc />
        public int Order { get; } = order;

        public bool IsDirty
        {
            get; private set;
        }

        public int ApplyCalls
        {
            get; private set;
        }

        public int RevertCalls
        {
            get; private set;
        }

        public int ResetCalls
        {
            get; private set;
        }

        public int LocalizedRefreshCalls
        {
            get; private set;
        }

        public bool ConsumeCancelInput
        {
            get; set;
        }

        /// <inheritdoc />
        public event EventHandler? DirtyStateChanged;

        /// <summary>设置测试分组脏状态并触发脏状态变更事件。</summary>
        public void MarkDirty(bool dirty)
        {
            IsDirty = dirty;
            DirtyStateChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <inheritdoc />
        public Control BuildContent(SettingsRowFactory rows) => throw new NotSupportedException();

        /// <inheritdoc />
        public void RefreshFromSource()
        {
        }

        /// <inheritdoc />
        public void RefreshLocalizedTexts() => LocalizedRefreshCalls++;

        /// <inheritdoc />
        public bool HandleCancelInput() => ConsumeCancelInput;

        /// <inheritdoc />
        public async Task ApplyAsync(CancellationToken cancellationToken = default)
        {
            ApplyCalls++;
            if (OnApplyAsync is not null)
            {
                await OnApplyAsync(cancellationToken).ConfigureAwait(true);
            }

            MarkDirty(dirty: false);
        }

        /// <summary>异步回滚共享草稿与预览并在宿主仍有效时同步全部草稿分组。</summary>
        public async Task RevertAsync(CancellationToken cancellationToken = default)
        {
            RevertCalls++;
            if (OnRevertAsync is not null)
            {
                await OnRevertAsync(cancellationToken).ConfigureAwait(true);
            }

            MarkDirty(dirty: false);
        }

        /// <inheritdoc />
        public Task ResetToDefaultsAsync(CancellationToken cancellationToken = default)
        {
            ResetCalls++;
            MarkDirty(dirty: false);
            return Task.CompletedTask;
        }
    }
}
