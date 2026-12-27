// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.UI;

/// <summary>
///     表示四边像素级安全区边距或附加内边距（左、上、右、下）。
/// </summary>
/// <param name="Left">左侧边距（像素）。</param>
/// <param name="Top">顶部边距（像素）。</param>
/// <param name="Right">右侧边距（像素）。</param>
/// <param name="Bottom">底部边距（像素）。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct SafeAreaInsets(int Left, int Top, int Right, int Bottom)
{
    /// <summary>获取四边均为 0 的空边距。</summary>
    public static SafeAreaInsets Zero => default;

    /// <summary>
    ///     创建四边相等的统一边距。
    /// </summary>
    /// <param name="all">四边共享的边距值。</param>
    /// <returns>统一的 <see cref="SafeAreaInsets" />。</returns>
    public static SafeAreaInsets Uniform(int all) => new(all, all, all, all);

    /// <summary>
    ///     将当前边距与另一组边距逐边相加，并将每一边钳制为非负值。
    /// </summary>
    /// <param name="other">要叠加的附加边距。</param>
    /// <returns>叠加并钳制后的新边距。</returns>
    public SafeAreaInsets Add(SafeAreaInsets other) =>
        new(
            Math.Max(0, Left + other.Left),
            Math.Max(0, Top + other.Top),
            Math.Max(0, Right + other.Right),
            Math.Max(0, Bottom + other.Bottom));
}
