// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Diagnostics;

/// <summary>
///     配置指数移动平均（EMA）自适应帧卡顿检测器的平滑因子、绝对/相对阈值、预热帧数与恢复宽限帧数。
/// </summary>
public sealed class EmaHitchDetectorOptions
{
    /// <summary>获取或设置帧耗时 EMA 平滑系数 <c>alpha</c>（范围 <c>(0, 1]</c>，默认 <c>0.10</c>）。</summary>
    public double EmaAlpha { get; set; } = 0.10;

    /// <summary>获取或设置判定常规卡顿所需的最低绝对帧耗时阈值（毫秒，默认 <c>33.3</c> ms）。</summary>
    public double AbsoluteThresholdMs { get; set; } = 33.3;

    /// <summary>获取或设置相对 EMA 基线的倍数阈值（默认 <c>2.0</c>，即超过 <c>max(AbsoluteThresholdMs, Ema * RelativeMultiplier)</c> 触发卡顿）。</summary>
    public double RelativeMultiplier { get; set; } = 2.0;

    /// <summary>获取或设置严重卡顿绝对阈值（毫秒，默认 <c>50.0</c> ms；达到该值时无论当前 EMA 基线高低均触发卡顿）。</summary>
    public double SevereThresholdMs { get; set; } = 50.0;

    /// <summary>获取或设置馈入 EMA 更新前的单帧最大夹取上限（毫秒，默认 <c>50.0</c> ms），防止极端长顿帧污染基线。</summary>
    public double EmaUpdateClampMs { get; set; } = 50.0;

    /// <summary>获取或设置基线稳定所需的启动预热帧数（默认 <c>15</c> 帧，期间仅训练 EMA 不触发卡顿）。</summary>
    public int WarmupFrames { get; set; } = 15;

    /// <summary>获取或设置焦点/暂停恢复后自动抑制卡顿判定的宽限帧数（默认 <c>2</c> 帧）。</summary>
    public int PostResumeSuppressionFrames { get; set; } = 2;
}
