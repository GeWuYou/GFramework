// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Godot.Setting;
using GFramework.Godot.UI;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Setting;

/// <summary>
///     验证 <see cref="GodotAccessibilitySettings" /> 的纯内存减少动态同步与重置行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotAccessibilitySettingsTests
{
    /// <summary>验证无障碍设置应用器将 ReducedMotion 同步到全局 GodotUiMotion 并支持重置。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task GodotAccessibilitySettings_Should_SyncGlobalReducedMotionAndCallback()
    {
        var previousGlobal = GodotUiMotion.GlobalReducedMotion;
        try
        {
            var data = new AccessibilitySettings { ReducedMotion = true };
            AccessibilitySettings? observed = null;
            var applicator = GodotAccessibilitySettings.ForData(data, applied => observed = applied);

            await applicator.ApplyAsync().ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(GodotUiMotion.GlobalReducedMotion, Is.True);
                Assert.That(observed, Is.SameAs(data));
            });

            await applicator.ResetAndApplyAsync().ConfigureAwait(false);
            Assert.That(GodotUiMotion.GlobalReducedMotion, Is.False);
        }
        finally
        {
            GodotUiMotion.GlobalReducedMotion = previousGlobal;
        }
    }
}
