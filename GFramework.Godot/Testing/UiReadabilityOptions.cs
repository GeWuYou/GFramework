// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Testing;

/// <summary>
///     配置 <see cref="GodotUiReadabilityProbe" /> 的检测阈值、作用域过滤与文本规则。
/// </summary>
public sealed class UiReadabilityOptions
{
    /// <summary>
    ///     非祖先控件交集面积占较小控件面积的告警阈值，默认 <c>0.15f</c>（15%）。
    /// </summary>
    public float OverlapThreshold { get; set; } = 0.15f;

    /// <summary>
    ///     交互按钮最小建议宽度（像素），默认 <c>24f</c>。
    /// </summary>
    public float MinButtonWidth { get; set; } = 24f;

    /// <summary>
    ///     交互按钮最小建议高度（像素），默认 <c>22f</c>。
    /// </summary>
    public float MinButtonHeight { get; set; } = 22f;

    /// <summary>
    ///     文本 WCAG 2.1 最低可读对比度告警阈值，默认 <c>3.0</c>。
    /// </summary>
    public double MinWcagContrast { get; set; } = 3.0;

    /// <summary>
    ///     文本 WCAG 2.1 严重低对比度阈值，默认 <c>2.0</c>。
    /// </summary>
    public double CriticalWcagContrast { get; set; } = 2.0;

    /// <summary>
    ///     判定渲染帧非纯色/非空屏的最低亮度标准差，默认 <c>0.008</c>。
    /// </summary>
    public double MinBlankLumaStdDev { get; set; } = 0.008;

    /// <summary>
    ///     判定渲染帧非黑屏的最低非黑像素比例，默认 <c>0.01</c>。
    /// </summary>
    public double MinNonBlackRatio { get; set; } = 0.01;

    /// <summary>
    ///     视口边界裁切检测的像素容差，默认 <c>2f</c>。
    /// </summary>
    public float ViewportClipTolerancePx { get; set; } = 2f;

    /// <summary>
    ///     标签最小尺寸超过实际尺寸的截断判定容差，默认 <c>2f</c>。
    /// </summary>
    public float TruncationTolerancePx { get; set; } = 2f;

    /// <summary>
    ///     是否跳过位于 <see cref="ScrollContainer" /> 可视区之外的裁剪控件，默认 <see langword="true" />。
    /// </summary>
    public bool SkipScrollClippedControls { get; set; } = true;

    /// <summary>
    ///     按优先级顺序排列的模态覆盖层节点名称列表；匹配首个当前可见的模态子树，避免被遮挡底层控件产生误报。
    /// </summary>
    public IReadOnlyCollection<string> ModalScopeNames { get; set; } = [];

    /// <summary>
    ///     跳过重叠/裁切检查的结构性容器或全屏遮罩节点名称列表。
    /// </summary>
    public IReadOnlyCollection<string> IgnoredControlNames { get; set; } = [];

    /// <summary>
    ///     跳过重叠/裁切检查的子树根节点名称列表（匹配节点本身及其全部后代均跳过检查）。
    /// </summary>
    public IReadOnlyCollection<string> IgnoredSubtreeNames { get; set; } = [];

    /// <summary>
    ///     可选的重叠检查候选控件过滤器；非空时替代默认叶控件集合以决定参与重叠检查的可见控件。
    /// </summary>
    public Func<Control, bool>? OverlapCandidateFilter
    {
        get; set;
    }

    /// <summary>
    ///     可选的重叠豁免谓词；返回 <see langword="true" /> 时忽略指定两个控件之间的预期重叠（如容器背景与覆盖瓦片）。
    /// </summary>
    public Func<Control, Control, bool>? OverlapExemption
    {
        get; set;
    }

    /// <summary>
    ///     用于统计 HUD 屏幕占比的顶层区域节点名称列表（为空时跳过占比统计）。
    /// </summary>
    public IReadOnlyCollection<string> HudRegionNames { get; set; } = [];

    /// <summary>
    ///     用于检测未本地化原始键名的正则表达式列表（例如 <c>\bl10n\.[a-z0-9_.]+\b</c>）。
    /// </summary>
    public IReadOnlyList<string> RawKeyRegexPatterns { get; set; } = [];

    /// <summary>
    ///     禁止出现在玩家可见文本中的原始子串列表（例如占位符或内部开发术语）。
    /// </summary>
    public IReadOnlyList<string> ForbiddenSubstrings { get; set; } = [];
}
