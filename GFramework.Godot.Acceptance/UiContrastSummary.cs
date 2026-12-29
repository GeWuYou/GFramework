// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     单帧渲染图 WCAG 2.1 对比度采样汇总。
/// </summary>
/// <param name="EvaluatedLabels">参与对比度采样的可见文本标签数量。</param>
/// <param name="MinContrastRatio">采样到的最低对比度比值（无样本时为 <c>0</c>）。</param>
/// <param name="MeanContrastRatio">采样到的平均对比度比值（无样本时为 <c>0</c>）。</param>
/// <param name="LowContrastCount">低于最低可读阈值的标签数。</param>
/// <param name="CriticalContrastCount">低于严重低对比度阈值的标签数。</param>
public sealed record UiContrastSummary(
    int EvaluatedLabels,
    double MinContrastRatio,
    double MeanContrastRatio,
    int LowContrastCount,
    int CriticalContrastCount);
