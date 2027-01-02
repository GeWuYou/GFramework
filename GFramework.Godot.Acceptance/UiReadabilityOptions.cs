// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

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

    /// <summary>
    ///     可选的 HUD 最大屏幕占比阈值（百分比，如 <c>35.0</c>）；启用后若 <c>HudCoveragePercent</c> 超出该阈值将上报 <c>hud_coverage_exceeded</c> 错误。
    /// </summary>
    public double? MaxHudCoveragePercent
    {
        get;
        set;
    }

    /// <summary>
    ///     可选的最小可见字号下限（像素，如 <c>12</c>）；启用后若可见文本控件有效字号低于该值将上报 <c>font_too_small</c> 告警。
    /// </summary>
    public int? MinFontSizePx
    {
        get;
        set;
    }

    /// <summary>
    ///     是否要求所有可见且未禁用的交互按钮开启焦点模式（非 <see cref="Control.FocusModeEnum.None" />），默认 <see langword="false" />。
    /// </summary>
    public bool RequireFocusVisibleOnInteractive
    {
        get;
        set;
    }

    /// <summary>
    ///     可选的未换行单行标签最大字符长度上限（如 <c>120</c>）；启用后超出上限的可见标签将上报 <c>line_too_long</c> 告警。
    /// </summary>
    public int? MaxTextLineLengthChars
    {
        get;
        set;
    }

    /// <summary>
    ///     是否禁止可见且未禁用的无图标按钮显示空白文案，默认 <see langword="false" />。
    /// </summary>
    public bool DisallowEmptyInteractiveLabels
    {
        get;
        set;
    }

    /// <summary>
    ///     是否将非祖先重叠检查限定在同一个 <see cref="CanvasLayer" /> / 可见渲染层分组内（默认 <see langword="true" />），
    ///     避免不同层级浮层与底层 HUD 之间产生误报。
    /// </summary>
    public bool ScopeOverlapsByCanvasLayer { get; set; } = true;

    /// <summary>
    ///     是否在 <see cref="GodotUiReadabilityProbe.InspectScreen" /> 中同时执行亚像素安全边框断言，默认 <see langword="false" />。
    /// </summary>
    public bool CheckSubpixelSafeBorders
    {
        get;
        set;
    }

    /// <summary>
    ///     亚像素边框与整像素坐标对齐判定的容差（像素，默认 <c>0.01f</c>）。
    /// </summary>
    public float SubpixelBorderTolerancePx { get; set; } = 0.01f;

    /// <summary>
    ///     是否在 <see cref="GodotUiReadabilityProbe.InspectScreen" /> 中同时执行按钮九宫格贴合与多状态边距一致性断言，默认 <see langword="false" />。
    /// </summary>
    public bool CheckButtonChromeFit
    {
        get;
        set;
    }

    /// <summary>
    ///     按钮 <c>normal</c>/<c>hover</c>/<c>pressed</c>/<c>disabled</c> 样式盒内容边距差异容差（像素，默认 <c>0.5f</c>）。
    /// </summary>
    public float ButtonChromeMarginParityTolerancePx { get; set; } = 0.5f;

    /// <summary>
    ///     是否在 <see cref="GodotUiReadabilityProbe.InspectScreen" /> 中同时执行自动换行标签坍塌与垂直裁切断言，默认 <see langword="false" />。
    /// </summary>
    public bool CheckCollapsedWrappedLabels
    {
        get;
        set;
    }

    /// <summary>
    ///     自动换行文本控件允许的最小有效宽度（像素，默认 <c>24f</c>）。
    /// </summary>
    public float MinWrappedLabelWidthPx { get; set; } = 24f;

    /// <summary>
    ///     自动换行文本控件垂直裁切判定容差（像素，默认 <c>2f</c>）。
    /// </summary>
    public float CollapsedLabelVerticalClipTolerancePx { get; set; } = 2f;

    /// <summary>
    ///     可选的多行文本最小行高/字号比下限（例如 <c>1.12f</c>）；启用后若有效行高比低于该值将上报 <c>line_height_too_tight</c> 告警。
    /// </summary>
    public float? MinLineHeightRatio
    {
        get;
        set;
    }

    /// <summary>创建标准默认可读性探针配置（保持向后兼容默认阈值）。</summary>
    /// <returns>默认配置实例。</returns>
    public static UiReadabilityOptions CreateDefault() => new();

    /// <summary>创建面向常规 1080p 桌面画面的可读性审计预设（启用最小字号、WCAG 4.5 对比度、行高比与自动换行坍塌检测）。</summary>
    /// <returns>桌面标准预设实例。</returns>
    public static UiReadabilityOptions CreateDesktopStandard() => new()
    {
        MinButtonWidth = 32f,
        MinButtonHeight = 28f,
        MinWcagContrast = 4.5,
        CriticalWcagContrast = 3.0,
        MinFontSizePx = 12,
        MaxTextLineLengthChars = 120,
        MinLineHeightRatio = 1.12f,
        CheckCollapsedWrappedLabels = true,
    };

    /// <summary>创建面向 720p / 1280×800 与高字号缩放视口的紧凑画面可读性预设（同时开启 HUD 占屏上限、边框与按钮九宫格检查）。</summary>
    /// <returns>紧凑视口预设实例。</returns>
    public static UiReadabilityOptions CreateCompactViewport() => new()
    {
        MinButtonWidth = 32f,
        MinButtonHeight = 28f,
        MinWcagContrast = 4.5,
        CriticalWcagContrast = 3.0,
        MinFontSizePx = 12,
        MaxHudCoveragePercent = 35.0,
        MaxTextLineLengthChars = 100,
        MinLineHeightRatio = 1.12f,
        CheckSubpixelSafeBorders = true,
        CheckButtonChromeFit = true,
        CheckCollapsedWrappedLabels = true,
    };

    /// <summary>创建面向 CI 严格无障碍门禁的全量可读性预设（强制焦点可见、禁止空白按钮文案、WCAG AA 对比度与完整几何检查）。</summary>
    /// <returns>严格无障碍预设实例。</returns>
    public static UiReadabilityOptions CreateStrictAccessibility() => new()
    {
        OverlapThreshold = 0.08f,
        MinButtonWidth = 36f,
        MinButtonHeight = 32f,
        MinWcagContrast = 4.5,
        CriticalWcagContrast = 3.0,
        MinFontSizePx = 14,
        MaxHudCoveragePercent = 32.0,
        MaxTextLineLengthChars = 90,
        MinLineHeightRatio = 1.15f,
        RequireFocusVisibleOnInteractive = true,
        DisallowEmptyInteractiveLabels = true,
        CheckSubpixelSafeBorders = true,
        CheckButtonChromeFit = true,
        CheckCollapsedWrappedLabels = true,
    };
}
