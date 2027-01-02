// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.UI;

/// <summary>
///     停靠卡片布局求解请求。
/// </summary>
/// <param name="CardSize">待停靠卡片的逻辑尺寸。</param>
/// <param name="ViewportRect">当前逻辑视口矩形。</param>
public sealed record DockedCardLayoutRequest(UiLayoutSize CardSize, UiLayoutRect ViewportRect)
{
    /// <summary>获取或设置首选停靠锚位（默认 <see cref="DockedCardAnchor.BottomRight" />）。</summary>
    public DockedCardAnchor Anchor { get; init; } = DockedCardAnchor.BottomRight;

    /// <summary>获取或设置当 <see cref="Anchor" /> 为 <see cref="DockedCardAnchor.AnchorTarget" /> 时的目标锚点矩形。</summary>
    public UiLayoutRect? TargetRect
    {
        get;
        init;
    }

    /// <summary>获取或设置四边视口安全留白（默认四边 <c>12f</c>）。</summary>
    public UiLayoutInsets SafeInsets { get; init; } = UiLayoutInsets.Uniform(12f);

    /// <summary>获取或设置卡片与避让障碍物或目标锚点之间的最小间距（像素，默认 <c>8f</c>）。</summary>
    public float ObstacleGap { get; init; } = 8f;

    /// <summary>获取或设置是否将超出安全区宽高的卡片尺寸同步夹取到安全区内部（默认 <see langword="false" />）。</summary>
    public bool ClampSizeToViewport
    {
        get;
        init;
    }

    /// <summary>获取或设置需要避让的常驻 HUD 或障碍矩形集合。</summary>
    public IReadOnlyList<UiLayoutRect>? AvoidRects
    {
        get;
        init;
    }
}
