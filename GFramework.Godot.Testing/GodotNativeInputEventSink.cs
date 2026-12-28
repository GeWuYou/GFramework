// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;
using Godot;

namespace GFramework.Godot.Testing;

/// <summary>
///     将 <see cref="SimulatedInputRecord" /> 翻译为原生 Godot <see cref="InputEvent" /> 并通过
///     <see cref="global::Godot.Input.ParseInputEvent" /> / <see cref="global::Godot.Input.ActionPress" /> 注入真实无头场景的接收端实现。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Calls native Godot Input singleton and allocates native InputEvent objects.")]
public sealed class GodotNativeInputEventSink : IInputEventSink
{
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
                global::Godot.Input.ActionPress(record.ActionName, Math.Clamp(record.Strength, 0f, 1f));
                break;

            case SimulatedInputKind.ActionRelease:
                global::Godot.Input.ActionRelease(record.ActionName);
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

    private static void DispatchKey(SimulatedInputRecord record)
    {
        var keyEvent = new InputEventKey
        {
            Keycode = record.Key,
            PhysicalKeycode = record.Key,
            Pressed = record.Kind == SimulatedInputKind.KeyPress,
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
