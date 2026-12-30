// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     定义 <see cref="GodotToastStack" /> 在视口走廊内的停靠对齐预设。
/// </summary>
public enum ToastAlignment
{
    /// <summary>右上角停靠（默认，卡片向左与向下生长）。</summary>
    TopRight = 0,

    /// <summary>顶部居中停靠（卡片水平居中并向下生长）。</summary>
    TopCenter = 1,

    /// <summary>右下角停靠（卡片向左与向上生长）。</summary>
    BottomRight = 2,

    /// <summary>底部居中停靠（卡片水平居中并向上生长）。</summary>
    BottomCenter = 3,

    /// <summary>左上角停靠（卡片向右与向下生长）。</summary>
    TopLeft = 4,

    /// <summary>左下角停靠（卡片向右与向上生长）。</summary>
    BottomLeft = 5,
}
