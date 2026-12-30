// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;
using Godot;

namespace GFramework.Godot.Testing;

/// <summary>
///     将 <see cref="SimulatedInputRecord" /> 翻译为原生 Godot <see cref="InputEvent" /> 并通过
///     <see cref="global::Godot.Input.ParseInputEvent" /> 注入真实无头场景的接收端实现（同时驱动动作事件回调与轮询状态，并为可打印按键填充 <c>Unicode</c>）。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Calls native Godot Input singleton and allocates native InputEvent objects.")]
public sealed class GodotNativeInputEventSink : IInputEventSink
{
    /// <summary>
    ///     动作事件的纯托管翻译描述符（供无原生宿主单元测试断言 <see cref="SimulatedInputKind.ActionPress" /> /
    ///     <see cref="SimulatedInputKind.ActionRelease" /> 的派发参数）。
    /// </summary>
    /// <param name="ActionName">逻辑动作名称。</param>
    /// <param name="Pressed">动作是否处于按下态。</param>
    /// <param name="Strength">归一化动作强度（按下时钳制至 <c>[0, 1]</c>，释放时为 <c>0</c>）。</param>
    internal readonly record struct ActionEventSpec(string ActionName, bool Pressed, float Strength);

    /// <inheritdoc />
    public void Dispatch(SimulatedInputRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        switch (record.Kind)
        {
            case SimulatedInputKind.KeyPress:
            case SimulatedInputKind.KeyRelease:
                DispatchKey(record);
                break;

            case SimulatedInputKind.MouseButtonPress:
            case SimulatedInputKind.MouseButtonRelease:
                DispatchMouseButton(record);
                break;

            case SimulatedInputKind.MouseMotion:
                global::Godot.Input.ParseInputEvent(new InputEventMouseMotion
                {
                    Position = record.Position,
                    GlobalPosition = record.Position,
                    Relative = record.Relative,
                });
                break;

            case SimulatedInputKind.ActionPress:
            case SimulatedInputKind.ActionRelease:
                DispatchAction(record);
                break;

            case SimulatedInputKind.JoypadButtonPress:
            case SimulatedInputKind.JoypadButtonRelease:
                global::Godot.Input.ParseInputEvent(new InputEventJoypadButton
                {
                    ButtonIndex = record.JoyButton,
                    Pressed = record.Kind == SimulatedInputKind.JoypadButtonPress,
                    Device = record.DeviceId,
                });
                break;
        }
    }

    /// <summary>
    ///     构造 <see cref="InputEventAction" /> 的参数规格（纯托管可测试辅助）。
    /// </summary>
    /// <param name="record">模拟输入记录。</param>
    /// <returns>对应的动作事件参数；动作名为空或非动作记录时返回 <see langword="null" />。</returns>
    internal static ActionEventSpec? BuildActionEventSpec(SimulatedInputRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        if (string.IsNullOrWhiteSpace(record.ActionName))
        {
            return null;
        }

        return record.Kind switch
        {
            SimulatedInputKind.ActionPress => new ActionEventSpec(
                record.ActionName,
                Pressed: true,
                Strength: float.IsFinite(record.Strength) ? Math.Clamp(record.Strength, 0f, 1f) : 1f),
            SimulatedInputKind.ActionRelease => new ActionEventSpec(
                record.ActionName,
                Pressed: false,
                Strength: 0f),
            _ => null,
        };
    }

    /// <summary>
    ///     计算模拟键盘按键对应的 Unicode 标量值（纯托管可测试辅助），使 <c>LineEdit</c>/<c>TextEdit</c> 能正常接收无头按键输入。
    /// </summary>
    /// <param name="key">Godot 逻辑键。</param>
    /// <param name="modifiers">修饰键掩码。</param>
    /// <param name="pressed">是否为按下事件。</param>
    /// <returns>可打印字符的 Unicode 码点；释放事件、带 Ctrl/Alt/Meta 组合键或控制键返回 <c>0</c>。</returns>
    internal static long ResolveKeyUnicode(Key key, KeyModifierMask modifiers, bool pressed)
    {
        if (!pressed ||
            modifiers.HasFlag(KeyModifierMask.MaskCtrl) ||
            modifiers.HasFlag(KeyModifierMask.MaskAlt) ||
            modifiers.HasFlag(KeyModifierMask.MaskMeta))
        {
            return 0L;
        }

        var shift = modifiers.HasFlag(KeyModifierMask.MaskShift);
        if (key is >= Key.A and <= Key.Z)
        {
            return shift ? (long)key : (long)key + 32L;
        }

        if (key is >= Key.Key0 and <= Key.Key9)
        {
            if (!shift)
            {
                return (long)key;
            }

            const string shiftedDigits = ")!@#$%^&*(";
            return shiftedDigits[(int)(key - Key.Key0)];
        }

        if (key is >= Key.Kp0 and <= Key.Kp9)
        {
            return '0' + (long)(key - Key.Kp0);
        }

        return key switch
        {
            Key.Space => ' ',
            Key.KpAdd => '+',
            Key.KpSubtract => '-',
            Key.KpMultiply => '*',
            Key.KpDivide => '/',
            Key.KpPeriod => '.',
            Key.Minus => shift ? '_' : '-',
            Key.Equal => shift ? '+' : '=',
            Key.Bracketleft => shift ? '{' : '[',
            Key.Bracketright => shift ? '}' : ']',
            Key.Backslash => shift ? '|' : '\\',
            Key.Semicolon => shift ? ':' : ';',
            Key.Apostrophe => shift ? '"' : '\'',
            Key.Comma => shift ? '<' : ',',
            Key.Period => shift ? '>' : '.',
            Key.Slash => shift ? '?' : '/',
            Key.Quoteleft => shift ? '~' : '`',
            _ => (long)key is >= 0x20L and <= 0x7EL ? (long)key : 0L,
        };
    }

    private static void DispatchAction(SimulatedInputRecord record)
    {
        if (BuildActionEventSpec(record) is not { } spec)
        {
            return;
        }

        // 通过 ParseInputEvent 派发原生 InputEventAction，既驱动 _Input/_GuiInput/_UnhandledInput 回调又同步 Input.IsActionPressed 轮询态。
        global::Godot.Input.ParseInputEvent(new InputEventAction
        {
            Action = new StringName(spec.ActionName),
            Pressed = spec.Pressed,
            Strength = spec.Strength,
        });
    }

    private static void DispatchKey(SimulatedInputRecord record)
    {
        var pressed = record.Kind == SimulatedInputKind.KeyPress;
        var keyEvent = new InputEventKey
        {
            Keycode = record.Key,
            PhysicalKeycode = record.Key,
            Pressed = pressed,
            Unicode = ResolveKeyUnicode(record.Key, record.Modifiers, pressed),
            ShiftPressed = record.Modifiers.HasFlag(KeyModifierMask.MaskShift),
            CtrlPressed = record.Modifiers.HasFlag(KeyModifierMask.MaskCtrl),
            AltPressed = record.Modifiers.HasFlag(KeyModifierMask.MaskAlt),
            MetaPressed = record.Modifiers.HasFlag(KeyModifierMask.MaskMeta),
        };
        global::Godot.Input.ParseInputEvent(keyEvent);
    }

    private static void DispatchMouseButton(SimulatedInputRecord record)
    {
        var mouseEvent = new InputEventMouseButton
        {
            ButtonIndex = record.MouseButton,
            Pressed = record.Kind == SimulatedInputKind.MouseButtonPress,
            Position = record.Position,
            GlobalPosition = record.Position,
            ShiftPressed = record.Modifiers.HasFlag(KeyModifierMask.MaskShift),
            CtrlPressed = record.Modifiers.HasFlag(KeyModifierMask.MaskCtrl),
            AltPressed = record.Modifiers.HasFlag(KeyModifierMask.MaskAlt),
            MetaPressed = record.Modifiers.HasFlag(KeyModifierMask.MaskMeta),
        };
        global::Godot.Input.ParseInputEvent(mouseEvent);
    }
}
