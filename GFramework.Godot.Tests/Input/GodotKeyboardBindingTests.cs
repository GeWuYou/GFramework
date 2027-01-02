// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Godot;
using GFramework.Godot.Input;

namespace GFramework.Godot.Tests.Input;

/// <summary>Verifies the Godot keyboard identities that appear in persisted binding snapshots.</summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotKeyboardBindingTests
{
    /// <summary>Checks that legacy unmodified codes still match the logical keycode.</summary>
    [Test]
    public void ParseKeepsLegacyLogicalKeycodes()
    {
        var binding = GodotKeyboardBinding.Parse("key:49");

        Assert.That(binding, Is.EqualTo(new GodotKeyboardBinding(Key.Key1, GodotKeyboardBinding.MatchMode.Logical)));
        Assert.That(binding.ToCode(), Is.EqualTo("key:49"));
    }

    /// <summary>Checks that mode, required modifiers, and physical location survive serialization.</summary>
    [Test]
    public void CodeRoundTripRetainsKeyboardMatchFields()
    {
        var bindings = new[]
        {
            new GodotKeyboardBinding(Key.Key1, GodotKeyboardBinding.MatchMode.Logical),
            new GodotKeyboardBinding(Key.Key1, GodotKeyboardBinding.MatchMode.Logical, KeyModifierMask.MaskShift),
            new GodotKeyboardBinding(Key.Key1, GodotKeyboardBinding.MatchMode.Logical, KeyModifierMask.MaskMeta),
            new GodotKeyboardBinding(Key.Key1, GodotKeyboardBinding.MatchMode.Physical),
            new GodotKeyboardBinding(Key.Shift, GodotKeyboardBinding.MatchMode.Physical, Location: KeyLocation.Left),
            new GodotKeyboardBinding(Key.Shift, GodotKeyboardBinding.MatchMode.Physical, Location: KeyLocation.Right),
            new GodotKeyboardBinding(Key.Key1, GodotKeyboardBinding.MatchMode.Label,
                KeyModifierMask.MaskCmdOrCtrl | KeyModifierMask.MaskAlt),
        };
        var codes = bindings.Select(static binding => binding.ToCode()).ToArray();

        Assert.That(codes, Is.Unique);
        Assert.That(codes.Select(GodotKeyboardBinding.Parse), Is.EqualTo(bindings));
    }

    /// <summary>Rejects incomplete or unsupported native match identities.</summary>
    /// <param name="code">The malformed snapshot code to decode.</param>
    [TestCase("key:49:1:0")]
    [TestCase("key:49:3:0:0")]
    [TestCase("key:49:1:1:0")]
    [TestCase("key:49:0:0:1")]
    [TestCase("mouse:49")]
    [TestCase("key:not-a-number")]
    [TestCase("key:49:abc:0:0")]
    [TestCase("key:49:0:abc:0")]
    [TestCase("key:49:0:0:abc")]
    [TestCase("key:49:1:0:0:extra")]
    [TestCase("key:49:2:0:1")]
    public void ParseRejectsInvalidKeyboardMatchFields(string code)
    {
        Assert.That(() => GodotKeyboardBinding.Parse(code), Throws.ArgumentException);
    }

    /// <summary>拒绝 CmdOrCtrl 与显式 Ctrl/Meta 冲突组合以及未知修饰位。</summary>
    [Test]
    public void ParseRejectsConflictingOrUnsupportedModifierMasks()
    {
        var cmdAndCtrl = (int)(KeyModifierMask.MaskCmdOrCtrl | KeyModifierMask.MaskCtrl);
        var cmdAndMeta = (int)(KeyModifierMask.MaskCmdOrCtrl | KeyModifierMask.MaskMeta);
        const int unsupported = 1;

        Assert.Multiple(() =>
        {
            Assert.That(
                () => GodotKeyboardBinding.Parse(string.Create(CultureInfo.InvariantCulture, $"key:49:0:{cmdAndCtrl}:0")),
                Throws.ArgumentException);
            Assert.That(
                () => GodotKeyboardBinding.Parse(string.Create(CultureInfo.InvariantCulture, $"key:49:0:{cmdAndMeta}:0")),
                Throws.ArgumentException);
            Assert.That(
                () => GodotKeyboardBinding.Parse(string.Create(CultureInfo.InvariantCulture, $"key:49:0:{unsupported}:0")),
                Throws.ArgumentException);
        });
    }

    /// <summary>验证 <see cref="GodotKeyboardBinding.TryParse" /> 与 <see cref="GodotKeyboardBinding.CreatePhysicalFallback" /> 的无异常解析与修饰键保真。</summary>
    [Test]
    public void TryParseAndCreatePhysicalFallback_ShouldPreserveKeyAndModifiers()
    {
        var chord = new GodotKeyboardBinding(Key.R, GodotKeyboardBinding.MatchMode.Logical, KeyModifierMask.MaskCmdOrCtrl | KeyModifierMask.MaskShift);
        var fallback = chord.CreatePhysicalFallback();

        Assert.Multiple(() =>
        {
            Assert.That(GodotKeyboardBinding.TryParse(chord.ToCode(), out var parsed), Is.True);
            Assert.That(parsed, Is.EqualTo(chord));
            Assert.That(GodotKeyboardBinding.TryParse("not-a-key", out _), Is.False);
            Assert.That(GodotKeyboardBinding.TryParse(null, out _), Is.False);
            Assert.That(fallback.Mode, Is.EqualTo(GodotKeyboardBinding.MatchMode.Physical));
            Assert.That(fallback.Code, Is.EqualTo(Key.R));
            Assert.That(fallback.Modifiers, Is.EqualTo(KeyModifierMask.MaskCmdOrCtrl | KeyModifierMask.MaskShift));
            Assert.That(fallback.Location, Is.EqualTo(KeyLocation.Unspecified));
        });
    }
}
