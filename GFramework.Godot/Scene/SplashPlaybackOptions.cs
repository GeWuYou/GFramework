// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Scene;

/// <summary>
///     配置启动开屏序列的全局播放行为、跳过防抖、无障碍降级与底色表现。
/// </summary>
public sealed class SplashPlaybackOptions
{
    /// <summary>
    ///     全屏遮罩底色（默认深暗中性底色）。
    /// </summary>
    public Color BackgroundColor { get; init; } = new(0.031f, 0.039f, 0.059f, 1f);

    /// <summary>
    ///     播放开始后的跳过冷却时长（秒），用于防止冷启动瞬间的误触直接跳过首屏。
    /// </summary>
    public double SkipCooldownSeconds { get; init; } = 0.15;

    /// <summary>
    ///     所有幻灯片结束后，底层全屏遮罩淡出以显露底层界面的时长（秒）。
    /// </summary>
    public double FinalBackdropFadeOutSeconds { get; init; } = 0.30;

    /// <summary>
    ///     播放经过该时长（秒）后显现可选的角落跳过提示。
    /// </summary>
    public double ShowSkipHintAfterSeconds { get; init; } = 0.55;

    /// <summary>
    ///     单帧时间步长钳制上限（秒），用于避免冷启动首帧加载卡顿导致首张幻灯片被瞬间快进。
    ///     设为不大于 <c>0</c> 时不进行钳制。
    /// </summary>
    public double MaxFrameDeltaSeconds { get; init; } = 0.10;

    /// <summary>
    ///     指示是否启用无障碍减少动态偏好。
    /// </summary>
    public bool ReducedMotion
    {
        get; init;
    }

    /// <summary>
    ///     在 <see cref="ReducedMotion" /> 为 <see langword="true" /> 时采用的降级行为。
    /// </summary>
    public SplashReducedMotionMode ReducedMotionMode { get; init; } = SplashReducedMotionMode.ShortenAndFadeOnly;

    /// <summary>
    ///     指示是否立即零延迟跳过整个开屏序列（适用于无头模式、自动化冒烟测试或命令行跳过参数）。
    /// </summary>
    public bool SkipImmediately
    {
        get; init;
    }

    /// <summary>
    ///     可选的本地化跳过提示文案；为空或空白时不显示角落提示标签。
    /// </summary>
    public string? SkipHintText
    {
        get; init;
    }
}
