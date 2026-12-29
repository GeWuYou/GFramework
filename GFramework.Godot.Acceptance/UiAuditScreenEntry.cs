// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     单个审计画面的完整布局、像素、对比度与可选业务元数据条目。
/// </summary>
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
