// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     表示控件样式盒或九宫格贴图的四边像素边距（左、上、右、下）。
/// </summary>
/// <param name="Left">左边距（像素）。</param>
/// <param name="Top">上边距（像素）。</param>
/// <param name="Right">右边距（像素）。</param>
/// <param name="Bottom">下边距（像素）。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct UiBoxMargins(float Left, float Top, float Right, float Bottom)
{
    /// <summary>获取水平边距总和（<c>Left + Right</c>）。</summary>
    public float HorizontalTotal => MathF.Max(0f, Left) + MathF.Max(0f, Right);

    /// <summary>获取垂直边距总和（<c>Top + Bottom</c>）。</summary>
    public float VerticalTotal => MathF.Max(0f, Top) + MathF.Max(0f, Bottom);
}
