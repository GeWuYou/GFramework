// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Game.UI;

/// <summary>
///     纯托管四边安全留白值类型。
/// </summary>
/// <param name="Left">左侧留白。</param>
/// <param name="Top">顶部留白。</param>
/// <param name="Right">右侧留白。</param>
/// <param name="Bottom">底部留白。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct UiLayoutInsets(float Left, float Top, float Right, float Bottom)
{
    /// <summary>创建四边相等的安全留白。</summary>
    /// <param name="margin">统一留白像素值。</param>
    /// <returns>四边均为 <paramref name="margin" /> 的留白结构。</returns>
    public static UiLayoutInsets Uniform(float margin) => new(margin, margin, margin, margin);
}
