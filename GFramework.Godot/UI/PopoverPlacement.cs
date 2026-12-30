// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     锚定浮层相对于锚点矩形的首选停靠方向与空间不足时的自动翻转策略。
/// </summary>
public enum PopoverPlacement
{
    /// <summary>
    ///     优先置于锚点下方，下方空间不足时自动翻转至上方（默认策略）。
    /// </summary>
    BelowOrAbove = 0,

    /// <summary>
    ///     优先置于锚点上方，上方空间不足时自动翻转至下方。
    /// </summary>
    AboveOrBelow = 1,

    /// <summary>
    ///     优先置于锚点左侧，左侧空间不足时自动翻转至右侧（适用于右侧工具栏或态势栏触发的浮层）。
    /// </summary>
    LeftOrRight = 2,

    /// <summary>
    ///     优先置于锚点右侧，右侧空间不足时自动翻转至左侧（适用于左侧栏触发的浮层）。
    /// </summary>
    RightOrLeft = 3,
}
