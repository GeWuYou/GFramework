// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     <see cref="EmaHitchDetector.EvaluateFrame" /> 输出的单帧卡顿判定结果（零托管堆分配）。
/// </summary>
/// <param name="IsHitch">本帧是否被判定为卡顿尖刺。</param>
/// <param name="IsSevere">本帧是否达到严重卡顿绝对阈值。</param>
/// <param name="WasSuppressed">本帧是否因激活抑制原因、恢复宽限期或预热期被抑制。</param>
/// <param name="FrameMs">本帧耗时（毫秒）。</param>
/// <param name="EmaBaselineMs">评估本帧前的 EMA 帧耗时基线（毫秒）。</param>
/// <param name="EffectiveThresholdMs">本次评估实际生效的卡顿阈值（毫秒）。</param>
/// <param name="RatioToEma">本帧耗时相对 EMA 基线的倍率。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct EmaHitchEvaluation(
    bool IsHitch,
    bool IsSevere,
    bool WasSuppressed,
    double FrameMs,
    double EmaBaselineMs,
    double EffectiveThresholdMs,
    double RatioToEma);
