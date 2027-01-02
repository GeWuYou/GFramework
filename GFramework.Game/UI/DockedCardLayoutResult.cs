// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Game.UI;

/// <summary>
///     停靠卡片布局求解结果。
/// </summary>
/// <param name="Rect">最终停靠并避让后的卡片矩形。</param>
/// <param name="OverlapArea">最终落点与所有避让矩形的剩余重叠面积（理想无遮挡时为 <c>0</c>）。</param>
/// <param name="WasShifted">是否因障碍物避让偏离了初始首选停靠位置。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct DockedCardLayoutResult(UiLayoutRect Rect, float OverlapArea, bool WasShifted);
