// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;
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
            Is.EqualTo(new[] { "audio", "controls", "a_custom", "z_custom" }));

        var dirtyNotifications = new List<bool>();
        controller.DirtyStateChanged += (_, args) => dirtyNotifications.Add(args.HasUnsavedChanges);

        audio.MarkDirty(true);
        Assert.That(controller.HasUnsavedChanges, Is.True);
        Assert.That(dirtyNotifications[^1], Is.True);

        var appliedCount = await controller.ApplyAllAsync();
        Assert.That(appliedCount, Is.EqualTo(1));
        Assert.That(audio.ApplyCalls, Is.EqualTo(1));
        Assert.That(controls.ApplyCalls, Is.EqualTo(0));
        Assert.That(controller.HasUnsavedChanges, Is.False);

        controls.MarkDirty(true);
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

    private sealed class StubSettingsSection(string id, string title, int order) : IGameSettingsSection
    {
        public string SectionId { get; } = id;

        public string Title { get; } = title;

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

        public event EventHandler? DirtyStateChanged;

        public void MarkDirty(bool dirty)
        {
            IsDirty = dirty;
            DirtyStateChanged?.Invoke(this, EventArgs.Empty);
        }

        public Control BuildContent(SettingsRowFactory rows) => throw new NotSupportedException();

        public void RefreshFromSource()
        {
        }

        public Task ApplyAsync(CancellationToken cancellationToken = default)
        {
            ApplyCalls++;
            MarkDirty(false);
            return Task.CompletedTask;
        }

        public Task RevertAsync(CancellationToken cancellationToken = default)
        {
            RevertCalls++;
            MarkDirty(false);
            return Task.CompletedTask;
        }

        public Task ResetToDefaultsAsync(CancellationToken cancellationToken = default)
        {
            ResetCalls++;
            MarkDirty(false);
            return Task.CompletedTask;
        }
    }
}
