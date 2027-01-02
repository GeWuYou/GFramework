// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.UI;

/// <summary>
///     停靠检查卡片的首选停靠锚位策略。
/// </summary>
public enum DockedCardAnchor
{
    /// <summary>停靠于安全区左上角。</summary>
    TopLeft,

    /// <summary>停靠于安全区顶部居中。</summary>
    TopCenter,

    /// <summary>停靠于安全区右上角。</summary>
    TopRight,

    /// <summary>停靠于安全区左侧居中。</summary>
    MiddleLeft,

    /// <summary>停靠于安全区右侧居中。</summary>
    MiddleRight,

    /// <summary>停靠于安全区左下角。</summary>
    BottomLeft,

    /// <summary>停靠于安全区底部居中。</summary>
    BottomCenter,

    /// <summary>停靠于安全区右下角。</summary>
    BottomRight,

    /// <summary>优先停靠于指定目标矩形旁，空间不足或被 HUD 遮挡时自动翻边与避让。</summary>
    AnchorTarget,
}
