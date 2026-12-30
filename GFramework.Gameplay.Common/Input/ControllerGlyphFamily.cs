// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Common.Input;

/// <summary>
///     标识手柄按键提示（Glyph）的物理布局家族，用于在不同平台手柄间呈现一致的键位文案与图标。
/// </summary>
public enum ControllerGlyphFamily
{
    /// <summary>Xbox、XInput 与 Steam Deck 共用的 ABXY / LB / RB / LT / RT 布局。</summary>
    Xbox = 0,

    /// <summary>PlayStation DualShock / DualSense 的 Cross / Circle / Square / Triangle / L1 / R1 / L2 / R2 布局。</summary>
    PlayStation = 1,

    /// <summary>Nintendo Switch / Pro / Joy-Con 的 B / A / Y / X / L / R / ZL / ZR 布局。</summary>
    Nintendo = 2,
}
