// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     配置 <see cref="UiBorderAuditProbe" /> 的边框缩放容差、圆角裁剪比例、九宫格与聚焦环开关及同层边框重叠阈值，
///     提供默认、高 DPI 与严格验收三套预设。
/// </summary>
public sealed class UiBorderAuditOptions
{
    /// <summary>获取或设置有效内容/像素缩放系数（默认 <c>1f</c>）。</summary>
    public float ContentScaleFactor { get; set; } = 1f;

    /// <summary>获取或设置亚像素边框与坐标整像素对齐容差（像素，默认 <c>0.01f</c>）。</summary>
    public float SubpixelTolerancePx { get; set; } = 0.01f;

    /// <summary>获取或设置按钮多状态内容边距差异容差（像素，默认 <c>0.5f</c>）。</summary>
    public float ButtonMarginParityTolerancePx { get; set; } = 0.5f;

    /// <summary>获取或设置单个圆角半径占控件最短边长的最大建议比例（默认 <c>0.5f</c>）。</summary>
    public float MaxCornerRadiusRatio { get; set; } = 0.5f;

    /// <summary>获取或设置是否检查亚像素边框与整像素位置对齐（默认 <see langword="true" />）。</summary>
    public bool CheckSubpixelBorders { get; set; } = true;

    /// <summary>获取或设置是否检查按钮九宫格与状态边距一致性（默认 <see langword="true" />）。</summary>
    public bool CheckButtonChromeFit { get; set; } = true;

    /// <summary>获取或设置是否检查按钮聚焦框为空心描边 <c>UIB006</c>（默认 <see langword="true" />）。</summary>
    public bool CheckFocusRingHollow { get; set; } = true;

    /// <summary>获取或设置是否检查圆角半径越界或相邻圆角碰撞裁剪（默认 <see langword="true" />）。</summary>
    public bool CheckCornerRadiusOverflow { get; set; } = true;

    /// <summary>获取或设置是否检查同层相邻带边框面板的重叠冲突（默认 <see langword="true" />）。</summary>
    public bool CheckSiblingBorderOverlap { get; set; } = true;

    /// <summary>获取或设置相邻边框面板触发重叠告警的交集面积占比阈值（默认 <c>0.05f</c>）。</summary>
    public float OverlapThreshold { get; set; } = 0.05f;

    /// <summary>获取或设置跳过检查的子树节点名称集合。</summary>
    public IReadOnlyCollection<string> IgnoredSubtreeNames { get; set; } = [];

    /// <summary>获取或设置是否检查非滚动、非动画态静止 <c>ClipContents = true</c> 祖先对内部文本/交互子控件的静默裁切（默认 <see langword="false" />，在 <see cref="CreateStrict" /> 中启用）。</summary>
    public bool CheckStationaryClipOverflow
    {
        get;
        set;
    }

    /// <summary>获取或设置静止 <c>ClipContents</c> 越界检测的像素容差（像素，默认 <c>2f</c>）。</summary>
    public float ClipOverflowTolerancePx { get; set; } = 2f;

    /// <summary>获取或设置用于声明节点豁免静止 <c>ClipContents</c> 越界检测的 Godot 元数据键名（默认 <c>"gf_clip_exempt"</c>）。</summary>
    public string ClipExemptMetaKey { get; set; } = "gf_clip_exempt";

    /// <summary>获取或设置按节点名称豁免静止 <c>ClipContents</c> 裁剪检查的宿主白名单（例如自定义视口/画布容器）。</summary>
    public IReadOnlyCollection<string> ExemptClipHostNames { get; set; } = [];

    /// <summary>创建标准默认 UI 边框审计配置。</summary>
    /// <returns>默认配置实例。</returns>
    public static UiBorderAuditOptions CreateDefault() => new();

    /// <summary>创建适用于高 DPI / 非整倍缩放显示环境的 UI 边框审计预设。</summary>
    /// <param name="contentScaleFactor">有效视口内容缩放系数。</param>
    /// <returns>高 DPI 配置实例。</returns>
    public static UiBorderAuditOptions CreateHighDpi(float contentScaleFactor) => new()
    {
        ContentScaleFactor = float.IsFinite(contentScaleFactor) && contentScaleFactor > 0f ? contentScaleFactor : 1f,
        SubpixelTolerancePx = 0.02f,
        ButtonMarginParityTolerancePx = 0.5f,
    };

    /// <summary>创建用于 CI 严格视觉门禁的 UI 边框审计预设。</summary>
    /// <returns>严格模式配置实例。</returns>
    public static UiBorderAuditOptions CreateStrict() => new()
    {
        ContentScaleFactor = 1f,
        SubpixelTolerancePx = 0.005f,
        ButtonMarginParityTolerancePx = 0.25f,
        MaxCornerRadiusRatio = 0.45f,
        OverlapThreshold = 0.02f,
        CheckStationaryClipOverflow = true,
    };
}
