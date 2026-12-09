// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;
using GFramework.Godot.Text;

namespace GFramework.Godot.Tests.Text;

/// <summary>
///     验证 <see cref="DefaultRichTextEffectRegistry" /> 的托管参数校验与无效/禁用条目过滤逻辑。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class DefaultRichTextEffectRegistryTests
{
    /// <summary>验证 CreateEffects 在 profile 为 null 时抛出 ArgumentNullException。</summary>
    [Test]
    public void CreateEffects_WhenProfileIsNull_ThrowsArgumentNullException()
    {
        var registry = new DefaultRichTextEffectRegistry();

        Assert.Throws<ArgumentNullException>(() => _ = registry.CreateEffects(null!, animatedEffectsEnabled: true));
    }

    /// <summary>验证 CreateEffect 对空键、空白键与未注册键返回 null。</summary>
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("unknown_effect")]
    public void CreateEffect_WithBlankOrUnknownKey_ReturnsNull(string key)
    {
        var registry = new DefaultRichTextEffectRegistry();

        Assert.That(registry.CreateEffect(key, animatedEffectsEnabled: true), Is.Null);
    }

    /// <summary>验证 CreateEffects 跳过空项、禁用项、空白键与未知键而不触发异常。</summary>
    [Test]
    public void CreateEffects_SkipsNullDisabledBlankAndUnknownEntries()
    {
        var registry = new DefaultRichTextEffectRegistry();
        var disabled = CreateManagedEntry("green", enabled: false);
        var blank = CreateManagedEntry("   ", enabled: true);
        var unknown = CreateManagedEntry("custom_missing", enabled: true);

        var profile = (RichTextProfile)RuntimeHelpers.GetUninitializedObject(typeof(RichTextProfile));
#pragma warning disable CA1816 // This guard-only test shell never acquires a Godot native handle.
        GC.SuppressFinalize(profile);
#pragma warning restore CA1816
        profile.Effects = [null!, disabled, blank, unknown];

        var effects = registry.CreateEffects(profile, animatedEffectsEnabled: false);

        Assert.That(effects, Is.Empty);
    }

    private static RichTextEffectEntry CreateManagedEntry(string key, bool enabled)
    {
        var entry = (RichTextEffectEntry)RuntimeHelpers.GetUninitializedObject(typeof(RichTextEffectEntry));
#pragma warning disable CA1816 // This guard-only test shell never acquires a Godot native handle.
        GC.SuppressFinalize(entry);
#pragma warning restore CA1816
        entry.Key = key;
        entry.Enabled = enabled;
        return entry;
    }
}
