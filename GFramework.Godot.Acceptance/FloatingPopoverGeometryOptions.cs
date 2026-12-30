// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     配置浮动气泡/悬浮卡片（Tooltip、上下文菜单、检查卡）几何合理性校验阈值。
/// </summary>
public sealed class FloatingPopoverGeometryOptions
{
    /// <summary>获取或设置浮层内部允许的最大留白面积占比（<c>[0, 1]</c>，默认 <c>0.60f</c>）。</summary>
    public float MaxBlankRatio { get; set; } = 0.60f;

    /// <summary>获取或设置浮层允许的最大宽高比或高宽比上限（默认 <c>4.5f</c>，用于捕获窄栏重排拉长膨胀）。</summary>
    public float MaxAspectRatio { get; set; } = 4.5f;

    /// <summary>获取或设置浮层宽度占视口宽度的最大允许比例（默认 <c>0.65f</c>）。</summary>
    public float MaxViewportWidthRatio { get; set; } = 0.65f;

    /// <summary>获取或设置浮层高度占视口高度的最大允许比例（默认 <c>0.80f</c>）。</summary>
    public float MaxViewportHeightRatio { get; set; } = 0.80f;

    /// <summary>获取或设置可选基准期望高度（像素）；提供时若实际高度超过 <c>BaselineHeightPx * MaxReflowHeightRatio</c> 则判定为重排膨胀。</summary>
    public float? BaselineHeightPx
    {
        get;
        set;
    }

    /// <summary>获取或设置相对 <see cref="BaselineHeightPx" /> 允许的最大高度膨胀倍率（默认 <c>1.8f</c>）。</summary>
    public float MaxReflowHeightRatio { get; set; } = 1.8f;

    /// <summary>获取或设置浮层视口边界裁切容差（像素，默认 <c>2f</c>）。</summary>
    public float ViewportClipTolerancePx { get; set; } = 2f;
}
