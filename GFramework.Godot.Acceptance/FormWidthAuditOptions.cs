// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     配置 <see cref="FormWidthAudit" /> 的表单标签最小宽度、输入控件占比上限、水平溢出容差与多行标签列对齐漂移阈值，
///     提供默认、紧凑视口与严格门禁三套预设。
/// </summary>
public sealed class FormWidthAuditOptions
{
    /// <summary>获取或设置左侧标签最低可读宽度（像素，默认 <c>80f</c>）。</summary>
    public float MinLabelWidthPx { get; set; } = 80f;

    /// <summary>获取或设置右侧编辑控件占整行宽度的最大建议比例（默认 <c>0.72f</c>）。</summary>
    public float MaxEditorWidthRatio { get; set; } = 0.72f;

    /// <summary>获取或设置右侧交互控件最低可操作宽度（像素，默认 <c>44f</c>）。</summary>
    public float MinEditorWidthPx { get; set; } = 44f;

    /// <summary>获取或设置行内子控件总宽超出容器宽度的判定容差（像素，默认 <c>2f</c>）。</summary>
    public float HorizontalOverflowTolerancePx { get; set; } = 2f;

    /// <summary>获取或设置同一表单内各行左侧标签列宽允许的最大极差漂移（像素，默认 <c>16f</c>）。</summary>
    public float MaxLabelColumnDriftPx { get; set; } = 16f;

    /// <summary>获取或设置是否检查同一表单内多行左侧标签列的宽度对齐漂移（默认 <see langword="true" />）。</summary>
    public bool CheckColumnAlignment { get; set; } = true;

    /// <summary>创建标准默认表单列宽审计配置。</summary>
    /// <returns>默认配置实例。</returns>
    public static FormWidthAuditOptions CreateDefault() => new();

    /// <summary>创建适用于 720p / 1280×800 与高缩放字号表单的紧凑视口预设。</summary>
    /// <returns>紧凑视口配置实例。</returns>
    public static FormWidthAuditOptions CreateCompactViewport() => new()
    {
        MinLabelWidthPx = 72f,
        MaxEditorWidthRatio = 0.68f,
        MinEditorWidthPx = 44f,
        HorizontalOverflowTolerancePx = 2f,
        MaxLabelColumnDriftPx = 12f,
        CheckColumnAlignment = true,
    };

    /// <summary>创建用于 CI 严格视觉门禁的表单列宽审计预设。</summary>
    /// <returns>严格模式配置实例。</returns>
    public static FormWidthAuditOptions CreateStrict() => new()
    {
        MinLabelWidthPx = 96f,
        MaxEditorWidthRatio = 0.65f,
        MinEditorWidthPx = 56f,
        HorizontalOverflowTolerancePx = 1f,
        MaxLabelColumnDriftPx = 8f,
        CheckColumnAlignment = true,
    };
}
