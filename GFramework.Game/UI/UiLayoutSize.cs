// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Game.UI;

/// <summary>
///     纯托管二维布局尺寸值类型。
/// </summary>
/// <param name="Width">宽度。</param>
/// <param name="Height">高度。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct UiLayoutSize(float Width, float Height);
