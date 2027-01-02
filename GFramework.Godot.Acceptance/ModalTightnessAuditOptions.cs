// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     配置 <see cref="ModalTightnessAudit" /> 的视口安全边距、留白比例与占屏上限选项，并提供面向常规桌面、
///     紧凑视口（720p / 1280×800）与严格验收的预设工厂。
/// </summary>
public sealed class ModalTightnessAuditOptions
{
    /// <summary>获取或设置模态卡片四边距离视口边缘的最低建议留白（像素，默认 <c>16f</c>）。</summary>
    public float MinViewportMarginPx { get; set; } = 16f;

    /// <summary>获取或设置模态卡片内部允许的最大空白占比（<c>0..1</c>，默认 <c>0.72f</c>）。</summary>
    public float MaxBlankRatio { get; set; } = 0.72f;

    /// <summary>获取或设置模态卡片允许占据视口宽度的最大比例（<c>0..1</c>，默认 <c>1.0f</c> 表示仅禁止越界）。</summary>
    public float MaxViewportWidthRatio { get; set; } = 1.0f;

    /// <summary>获取或设置模态卡片允许占据视口高度的最大比例（<c>0..1</c>，默认 <c>1.0f</c> 表示仅禁止越界）。</summary>
    public float MaxViewportHeightRatio { get; set; } = 1.0f;

    /// <summary>获取或设置模态卡片内可见内容覆盖面积的最低比例下限（<c>0..1</c>，默认 <c>0f</c> 表示关闭）。</summary>
    public float MinContentCoverageRatio
    {
        get;
        set;
    }

    /// <summary>获取或设置扫描内容控件时跳过的节点名称集合。</summary>
    public IReadOnlyCollection<string> IgnoredControlNames { get; set; } = [];

    /// <summary>创建标准默认模态紧致度审计配置。</summary>
    /// <returns>默认配置实例。</returns>
    public static ModalTightnessAuditOptions CreateDefault() => new();

    /// <summary>创建适用于 720p / 1280×800 与大字号缩放场景的紧凑视口模态紧致度预设。</summary>
    /// <returns>紧凑视口配置实例。</returns>
    public static ModalTightnessAuditOptions CreateCompactViewport() => new()
    {
        MinViewportMarginPx = 12f,
        MaxBlankRatio = 0.68f,
        MaxViewportWidthRatio = 0.95f,
        MaxViewportHeightRatio = 0.92f,
        MinContentCoverageRatio = 0.22f,
    };

    /// <summary>创建用于 CI 严格视觉门禁的高标准模态紧致度预设。</summary>
    /// <returns>严格模式配置实例。</returns>
    public static ModalTightnessAuditOptions CreateStrict() => new()
    {
        MinViewportMarginPx = 20f,
        MaxBlankRatio = 0.65f,
        MaxViewportWidthRatio = 0.92f,
        MaxViewportHeightRatio = 0.90f,
        MinContentCoverageRatio = 0.25f,
    };
}
