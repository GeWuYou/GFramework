// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     标识当前活跃的 UI 与游戏控制输入设备家族，用于驱动动态按键图标（Glyph）切换与提示文案。
/// </summary>
[Obsolete("Use ControllerGlyphFamily / GamepadStickMath; scheduled for removal in v6.0.0.", DiagnosticId = "GF_GODOT_0618")]
public enum GodotControllerFamily
{
    /// <summary>键盘与鼠标。</summary>
    KeyboardMouse = 0,

    /// <summary>Xbox / XInput 布局手柄。</summary>
    Xbox = 1,

    /// <summary>PlayStation DualShock / DualSense 布局手柄。</summary>
    PlayStation = 2,

    /// <summary>Nintendo Switch / Pro / Joy-Con 布局手柄。</summary>
    Nintendo = 3,

    /// <summary>Steam Deck 内置或 Steam 虚拟手柄布局。</summary>
    SteamDeck = 4,

    /// <summary>其他未归类的通用手柄。</summary>
    GenericGamepad = 5,
}
