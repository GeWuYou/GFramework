// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     单个审计画面的完整布局、像素、对比度与可选业务元数据条目。
/// </summary>
/// <param name="ScreenId">画面稳定标识符。</param>
/// <param name="FileName">导出的截图文件名。</param>
/// <param name="Title">用于人类审计报告的画面标题。</param>
/// <param name="Width">截图像素宽度。</param>
/// <param name="Height">截图像素高度。</param>
/// <param name="FileSizeBytes">截图文件大小（字节）。</param>
/// <param name="IsNonBlank">截图是否包含有效非纯色画面内容。</param>
/// <param name="LumaStdDev">采样像素亮度标准差。</param>
/// <param name="NonBlackRatio">非纯黑采样像素占比（0.0–1.0）。</param>
/// <param name="DistinctSampledColors">采样区域内的独立颜色数量。</param>
/// <param name="HudCoveragePercent">可见 HUD 控件占视口面积百分比。</param>
/// <param name="VisibleControls">当前画面中可见控件总数。</param>
/// <param name="VisibleLabels">当前画面中可见标签总数。</param>
/// <param name="VisibleButtons">当前画面中可见按钮总数。</param>
/// <param name="OverlapCount">检测到的非预期控件重叠数量。</param>
/// <param name="ViewportClipCount">超出视口边界被裁切的控件数量。</param>
/// <param name="LabelTruncationCount">文本发生截断的标签数量。</param>
/// <param name="UnlocalizedKeyCount">疑似未本地化的原始键文本数量。</param>
/// <param name="SmallButtonCount">点击区域小于最小触控/易读阈值的按钮数量。</param>
/// <param name="Contrast">画面前景与背景文字对比度汇总指标。</param>
/// <param name="Issues">当前画面检测到的全部可读性问题明细。</param>
/// <param name="Metadata">可选的附加业务元数据键值对。</param>
public sealed record UiAuditScreenEntry(
    string ScreenId,
    string FileName,
    string Title,
    int Width,
    int Height,
    long FileSizeBytes,
    bool IsNonBlank,
    double LumaStdDev,
    double NonBlackRatio,
    int DistinctSampledColors,
    double HudCoveragePercent,
    int VisibleControls,
    int VisibleLabels,
    int VisibleButtons,
    int OverlapCount,
    int ViewportClipCount,
    int LabelTruncationCount,
    int UnlocalizedKeyCount,
    int SmallButtonCount,
    UiContrastSummary Contrast,
    IReadOnlyList<UiReadabilityIssue> Issues,
    IReadOnlyDictionary<string, string>? Metadata = null);
