// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Godot;

namespace GFramework.Godot.Testing;

/// <summary>
///     描述一条由 <see cref="GodotInputSimulator" /> 产生的确定性输入事件记录，
///     既可由原生 Godot 接收端转换为 <see cref="InputEvent" />，也可在无原生宿主的测试中被直接断言。
/// </summary>
/// <param name="Kind">输入事件类别。</param>
/// <param name="Key">相关键盘逻辑键（非键盘事件时为 <see cref="Key.None" />）。</param>
/// <param name="Modifiers">键盘或鼠标修饰键掩码。</param>
/// <param name="MouseButton">相关鼠标按键（非鼠标按键事件时为 <see cref="MouseButton.None" />）。</param>
/// <param name="Position">鼠标屏幕坐标。</param>
/// <param name="Relative">鼠标相对位移。</param>
/// <param name="ActionName">逻辑动作名称（非动作事件时为空字符串）。</param>
/// <param name="Strength">逻辑动作强度（<c>[0, 1]</c>）。</param>
/// <param name="JoyButton">手柄按钮枚举。</param>
/// <param name="DeviceId">设备索引（默认 0）。</param>
public sealed record SimulatedInputRecord(
    SimulatedInputKind Kind,
    Key Key = Key.None,
    KeyModifierMask Modifiers = default,
    MouseButton MouseButton = MouseButton.None,
    Vector2 Position = default,
    Vector2 Relative = default,
    string ActionName = "",
    float Strength = 1f,
    JoyButton JoyButton = JoyButton.Invalid,
    int DeviceId = 0);
