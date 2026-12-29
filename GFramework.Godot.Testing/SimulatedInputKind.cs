// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Testing;

/// <summary>
///     标识 <see cref="GodotInputSimulator" /> 派发的合成输入事件类别。
/// </summary>
public enum SimulatedInputKind
{
    /// <summary>键盘按下事件。</summary>
    KeyPress = 0,

    /// <summary>键盘抬起事件。</summary>
    KeyRelease = 1,

    /// <summary>鼠标按键按下事件。</summary>
    MouseButtonPress = 2,

    /// <summary>鼠标按键抬起事件。</summary>
    MouseButtonRelease = 3,

    /// <summary>鼠标移动事件。</summary>
    MouseMotion = 4,

    /// <summary>逻辑输入动作按下事件。</summary>
    ActionPress = 5,

    /// <summary>逻辑输入动作释放事件。</summary>
    ActionRelease = 6,

    /// <summary>手柄按钮按下事件。</summary>
    JoypadButtonPress = 7,

    /// <summary>手柄按钮抬起事件。</summary>
    JoypadButtonRelease = 8,
}
