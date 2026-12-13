// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Scene;

/// <summary>
///     定义单张启动开屏幻灯片各阶段的时间分配（秒）。
/// </summary>
public sealed record SplashSlideTiming
{
    /// <summary>
    ///     获取默认节奏预设（淡入 0.45 秒、停留 1.00 秒、淡出 0.35 秒、间隔 0.12 秒）。
    /// </summary>
    public static SplashSlideTiming Default => new();

    /// <summary>
    ///     获取紧凑轻快节奏预设（淡入 0.28 秒、停留 0.72 秒、淡出 0.30 秒、无尾随间隔）。
    /// </summary>
    public static SplashSlideTiming Quick => new()
    {
        FadeInSeconds = 0.28,
        HoldSeconds = 0.72,
        FadeOutSeconds = 0.30,
        GapAfterSeconds = 0.0,
        SkipFadeOutSeconds = 0.12,
    };

    /// <summary>
    ///     淡入阶段时长（秒）。
    /// </summary>
    public double FadeInSeconds { get; init; } = 0.45;

    /// <summary>
    ///     满透明度停留阶段时长（秒）。
    /// </summary>
    public double HoldSeconds { get; init; } = 1.00;

    /// <summary>
    ///     自然淡出阶段时长（秒）。
    /// </summary>
    public double FadeOutSeconds { get; init; } = 0.35;

    /// <summary>
    ///     当前幻灯片淡出后、进入下一张幻灯片前的底色间隔时长（秒）；最后一张幻灯片自动忽略该间隔。
    /// </summary>
    public double GapAfterSeconds { get; init; } = 0.12;

    /// <summary>
    ///     触发跳过时用于平滑收尾的快速淡出时长（秒）。
    /// </summary>
    public double SkipFadeOutSeconds { get; init; } = 0.14;

    /// <summary>
    ///     将时间配置规范化为非负有限值，并在启用减少动态模式时按无障碍策略收短过渡时长。
    /// </summary>
    /// <param name="reducedMotion">是否启用无障碍减少动态模式。</param>
    /// <returns>可直接用于状态机推进的有效时间配置。</returns>
    internal SplashSlideTiming ResolveEffective(bool reducedMotion)
    {
        var fadeIn = SanitizeDuration(FadeInSeconds);
        var hold = SanitizeDuration(HoldSeconds);
        var fadeOut = SanitizeDuration(FadeOutSeconds);
        var gap = SanitizeDuration(GapAfterSeconds);
        var skipFade = SanitizeDuration(SkipFadeOutSeconds);

        if (!reducedMotion)
        {
            return new SplashSlideTiming
            {
                FadeInSeconds = fadeIn,
                HoldSeconds = hold,
                FadeOutSeconds = fadeOut,
                GapAfterSeconds = gap,
                SkipFadeOutSeconds = skipFade,
            };
        }

        return new SplashSlideTiming
        {
            FadeInSeconds = Math.Min(fadeIn, 0.22),
            HoldSeconds = hold * 0.75,
            FadeOutSeconds = Math.Min(fadeOut, 0.20),
            GapAfterSeconds = Math.Min(gap, 0.08),
            SkipFadeOutSeconds = Math.Min(skipFade, 0.10),
        };
    }

    /// <summary>
    ///     计算单张幻灯片可见生命周期（淡入 + 停留 + 淡出）的总时长（秒）。
    /// </summary>
    internal double VisibleDurationSeconds => FadeInSeconds + HoldSeconds + FadeOutSeconds;

    /// <summary>
    ///     将非法或负值时长归零，避免状态机出现 <see cref="double.NaN" /> 或负时间推进。
    /// </summary>
    internal static double SanitizeDuration(double seconds)
    {
        return !double.IsFinite(seconds) || seconds <= 0d ? 0d : seconds;
    }
}
