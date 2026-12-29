// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.UI;

/// <summary>
///     表示控件四角锚定所需的四组锚点与偏移量（纯托管数学结构）。
/// </summary>
/// <param name="AnchorLeft">左锚点。</param>
/// <param name="AnchorTop">上锚点。</param>
/// <param name="AnchorRight">右锚点。</param>
/// <param name="AnchorBottom">下锚点。</param>
/// <param name="OffsetLeft">左偏移。</param>
/// <param name="OffsetTop">上偏移。</param>
/// <param name="OffsetRight">右偏移。</param>
/// <param name="OffsetBottom">下偏移。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct ControlAnchorLayout(
    float AnchorLeft,
    float AnchorTop,
    float AnchorRight,
    float AnchorBottom,
    float OffsetLeft,
    float OffsetTop,
    float OffsetRight,
    float OffsetBottom);
