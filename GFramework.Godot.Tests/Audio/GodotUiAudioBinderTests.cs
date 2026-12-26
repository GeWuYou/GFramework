// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Audio;

namespace GFramework.Godot.Tests.Audio;

/// <summary>
///     验证 <see cref="GodotUiAudioBinder" /> 的悬停与焦点进入（<c>FocusEntered</c>）音效解析和禁用状态门控逻辑。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotUiAudioBinderTests
{
    /// <summary>验证默认配置下可用按钮同时解析悬停与焦点音效，禁用按钮或显式关闭焦点音效时不触发。</summary>
    [Test]
    public void TryResolveHoverAndFocusCue_ShouldRespectDisabledAndEnableFlags()
    {
        var defaults = new GodotUiAudioOptions();

        var hoverOk = GodotUiAudioBinder.TryResolveHoverCue(defaults, isDisabled: false, out var hoverCue, out var hoverInterval);
        var focusOk = GodotUiAudioBinder.TryResolveFocusCue(defaults, isDisabled: false, out var focusCue, out var focusInterval);
        var focusDisabledBtn = GodotUiAudioBinder.TryResolveFocusCue(defaults, isDisabled: true, out _, out _);

        var focusMuted = new GodotUiAudioOptions { EnableFocusAudio = false };
        var focusOff = GodotUiAudioBinder.TryResolveFocusCue(focusMuted, isDisabled: false, out _, out _);

        var emptyCue = new GodotUiAudioOptions { FocusCueId = "   " };
        var focusBlank = GodotUiAudioBinder.TryResolveFocusCue(emptyCue, isDisabled: false, out _, out _);

        Assert.Multiple(() =>
        {
            Assert.That(hoverOk, Is.True);
            Assert.That(hoverCue, Is.EqualTo("ui.hover"));
            Assert.That(hoverInterval, Is.EqualTo(70UL));
            Assert.That(focusOk, Is.True);
            Assert.That(focusCue, Is.EqualTo("ui.focus"));
            Assert.That(focusInterval, Is.EqualTo(70UL));
            Assert.That(focusDisabledBtn, Is.False);
            Assert.That(focusOff, Is.False);
            Assert.That(focusBlank, Is.False);
        });
    }
}
