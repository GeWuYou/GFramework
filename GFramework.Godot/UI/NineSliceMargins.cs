// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.UI;

/// <summary>
///     九宫格切片或内容内边距四边值（逻辑像素），用于在交互控件全部状态间强制保持边距一致（<c>UIB002</c>）。
/// </summary>
/// <param name="Left">左边距（像素）。</param>
/// <param name="Top">上边距（像素）。</param>
/// <param name="Right">右边距（像素）。</param>
/// <param name="Bottom">下边距（像素）。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct NineSliceMargins(float Left, float Top, float Right, float Bottom)
{
    /// <summary>获取水平边距之和（<c>Left + Right</c>）。</summary>
    public float HorizontalSum => Left + Right;

    /// <summary>获取垂直边距之和（<c>Top + Bottom</c>）。</summary>
    public float VerticalSum => Top + Bottom;

    /// <summary>判断四边是否均为非负有限值。</summary>
    public bool IsValid =>
        float.IsFinite(Left) && Left >= 0f &&
        float.IsFinite(Top) && Top >= 0f &&
        float.IsFinite(Right) && Right >= 0f &&
        float.IsFinite(Bottom) && Bottom >= 0f;

    /// <summary>创建四边等宽边距。</summary>
    /// <param name="all">四边像素值。</param>
    /// <returns>等宽边距实例。</returns>
    public static NineSliceMargins Uniform(float all) => new(all, all, all, all);

    /// <summary>创建水平/垂直对称边距。</summary>
    /// <param name="horizontal">左右像素值。</param>
    /// <param name="vertical">上下像素值。</param>
    /// <returns>对称边距实例。</returns>
    public static NineSliceMargins Symmetric(float horizontal, float vertical) =>
        new(horizontal, vertical, horizontal, vertical);
}
