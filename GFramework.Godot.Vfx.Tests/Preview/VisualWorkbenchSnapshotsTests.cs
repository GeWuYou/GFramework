// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Godot.Vfx.Preview;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Preview;

/// <summary>
///     验证 <see cref="VisualWorkbenchSnapshots" /> 的默认值登记、A/B 槽位切换、默认重置、序数差异导出与非法输入拒绝行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class VisualWorkbenchSnapshotsTests
{
    private static readonly string[] ExpectedOrdinalDiffLines =
    [
        "A_gain = 1.75",
        "a_gain = 0.25",
        "b_bias = -0.5",
    ];

    /// <summary>
    ///     验证默认值登记以及未保存槽位前的初始状态读取。
    /// </summary>
    [Test]
    public void Snapshots_Should_ManageRegisteredDefaultsBeforeSavingSlots()
    {
        var snapshots = new VisualWorkbenchSnapshots();
        snapshots.RegisterDefault("glow", 0.5d);
        snapshots.RegisterDefault("rim", 0.2d);

        Assert.Multiple(() =>
        {
            Assert.That(snapshots.ActiveSlot, Is.EqualTo("Default"));
            Assert.That(snapshots.HasSlotA, Is.False);
            Assert.That(snapshots.HasSlotB, Is.False);
            Assert.That(snapshots.ApplySlotA(), Is.False);
            Assert.That(snapshots.ApplySlotB(), Is.False);
            Assert.That(snapshots.TryGetValue("glow", out var glow), Is.True);
            Assert.That(glow, Is.EqualTo(0.5d));
            Assert.That(snapshots.GetValue("rim"), Is.EqualTo(0.2d));
        });
    }

    /// <summary>
    ///     验证 A/B 槽位保存、交替切换以及默认重置保留已保存对比槽位的行为。
    /// </summary>
    [Test]
    public void Snapshots_Should_ToggleSlotAAndSlotBAndResetToDefaults()
    {
        var snapshots = new VisualWorkbenchSnapshots();
        snapshots.RegisterDefault("glow", 0.5d);
        snapshots.RegisterDefault("rim", 0.2d);

        snapshots.SetValue("glow", 1.25d);
        Assert.That(snapshots.ActiveSlot, Is.EqualTo("Custom"));
        snapshots.SaveSlotA();

        snapshots.SetValue("glow", 2.5d);
        snapshots.SetValue("rim", 0.8d);
        snapshots.SaveSlotB();

        var firstToggle = snapshots.ToggleAB();
        Assert.Multiple(() =>
        {
            Assert.That(snapshots.HasSlotA, Is.True);
            Assert.That(snapshots.HasSlotB, Is.True);
            Assert.That(firstToggle, Is.EqualTo("A"));
            Assert.That(snapshots.ActiveSlot, Is.EqualTo("A"));
            Assert.That(snapshots.GetValue("glow"), Is.EqualTo(1.25d));
            Assert.That(snapshots.GetValue("rim"), Is.EqualTo(0.2d));
        });

        var secondToggle = snapshots.ToggleAB();
        Assert.Multiple(() =>
        {
            Assert.That(secondToggle, Is.EqualTo("B"));
            Assert.That(snapshots.ActiveSlot, Is.EqualTo("B"));
            Assert.That(snapshots.GetValue("glow"), Is.EqualTo(2.5d));
            Assert.That(snapshots.GetValue("rim"), Is.EqualTo(0.8d));
        });

        snapshots.ResetToDefaults();
        Assert.Multiple(() =>
        {
            Assert.That(snapshots.ActiveSlot, Is.EqualTo("Default"));
            Assert.That(snapshots.GetValue("glow"), Is.EqualTo(0.5d));
            Assert.That(snapshots.GetValue("rim"), Is.EqualTo(0.2d));
            Assert.That(snapshots.ExportDiffLines(), Is.Empty);
        });
    }

    /// <summary>
    ///     验证 <see cref="VisualWorkbenchSnapshots.ExportDiffLines" /> 按序数排序、使用不变文化格式化并严格过滤 <c>1e-6</c> 容差内的参数。
    /// </summary>
    [Test]
    public void ExportDiffLines_Should_SortOrdinallyAndFilterByTolerance()
    {
        var snapshots = new VisualWorkbenchSnapshots();
        snapshots.RegisterDefault("b_bias", 0.0d);
        snapshots.RegisterDefault("a_gain", 1.0d);
        snapshots.RegisterDefault("A_gain", 1.0d);
        snapshots.RegisterDefault("unchanged", 2.0d);
        snapshots.RegisterDefault("within_epsilon", 3.0d);

        snapshots.SetValue("b_bias", -0.5d);
        snapshots.SetValue("a_gain", 0.25d);
        snapshots.SetValue("A_gain", 1.75d);
        snapshots.SetValue("within_epsilon", 3.0d + 5e-7d);

        var diffLines = snapshots.ExportDiffLines();
        Assert.That(diffLines, Is.EqualTo(ExpectedOrdinalDiffLines));
    }

    /// <summary>
    ///     验证 <see cref="VisualWorkbenchSnapshots.ExportDiffLines" /> 转义键中的回车与换行符并保留字面反斜杠，确保每条差异输出严格单行。
    /// </summary>
    [Test]
    public void ExportDiffLines_Should_EscapeCarriageReturnsAndNewlinesWhilePreservingBackslashes()
    {
        var snapshots = new VisualWorkbenchSnapshots();
        snapshots.SetValue("both\r\nline", 1.5d);
        snapshots.SetValue("col\rrow", 2.0d);
        snapshots.SetValue("path\\key", 3.25d);
        snapshots.SetValue("rim\nflash", 0.5d);

        var diffLines = snapshots.ExportDiffLines();

        Assert.Multiple(() =>
        {
            Assert.That(
                diffLines,
                Is.EqualTo(
                [
                    "both\\r\\nline = 1.5",
                    "col\\rrow = 2",
                    "path\\key = 3.25",
                    "rim\\nflash = 0.5",
                ]));
            foreach (var line in diffLines)
            {
                Assert.That(line, Does.Not.Contain("\r"));
                Assert.That(line, Does.Not.Contain("\n"));
            }
        });
    }

    /// <summary>
    ///     验证空白键、未登记键、非有限浮点值以及空槽位切换均被拒绝。
    /// </summary>
    [Test]
    public void Snapshots_Should_RejectInvalidKeysNonFiniteValuesAndEmptyToggle()
    {
        var snapshots = new VisualWorkbenchSnapshots();

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => snapshots.RegisterDefault(null!, 1.0d));
            Assert.Throws<ArgumentException>(() => snapshots.RegisterDefault("   ", 1.0d));
            Assert.Throws<ArgumentOutOfRangeException>(() => snapshots.RegisterDefault("k", double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => snapshots.RegisterDefault("k", double.PositiveInfinity));
            Assert.Throws<ArgumentException>(() => snapshots.SetValue(string.Empty, 1.0d));
            Assert.Throws<ArgumentOutOfRangeException>(() => snapshots.SetValue("k", double.NegativeInfinity));
            Assert.Throws<ArgumentException>(() => _ = snapshots.GetValue(" "));
            Assert.Throws<KeyNotFoundException>(() => _ = snapshots.GetValue("missing"));
            Assert.That(snapshots.TryGetValue(" ", out _), Is.False);
            Assert.Throws<InvalidOperationException>(() => _ = snapshots.ToggleAB());
        });
    }
}
