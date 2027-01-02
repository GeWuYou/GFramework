// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using GFramework.Game.Abstractions.Input;

namespace GFramework.Godot.Input;

/// <summary>
///     负责在 Godot 原生输入事件与框架绑定描述之间做双向转换。
/// </summary>
internal static class GodotInputBindingCodec
{
    /// <summary>
    ///     尝试把原生输入事件转换成框架绑定描述。
    /// </summary>
    /// <param name="inputEvent">原生输入事件。</param>
    /// <param name="binding">转换后的绑定描述。</param>
    /// <returns>如果转换成功则返回 <see langword="true" />。</returns>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Inspects native Godot InputEvent instances and OS keycode helpers.")]
    public static bool TryCreateBinding(InputEvent inputEvent, out InputBindingDescriptor binding)
    {
        ArgumentNullException.ThrowIfNull(inputEvent);

        switch (inputEvent)
        {
            case InputEventKey keyEvent when GodotKeyboardBinding.TryRead(keyEvent, out var keyboardBinding):
                var keyName = OS.GetKeycodeString(keyboardBinding.Code | (Key)keyEvent.GetModifiersMask());
                if (keyboardBinding.Location != KeyLocation.Unspecified)
                {
                    keyName = $"{keyName} ({keyEvent.AsTextLocation()})";
                }

                binding = new InputBindingDescriptor(
                    InputDeviceKind.KeyboardMouse,
                    InputBindingKind.Key,
                    keyboardBinding.ToCode(),
                    keyName);
                return true;
            case InputEventMouseButton mouseButtonEvent:
                binding = new InputBindingDescriptor(
                    InputDeviceKind.KeyboardMouse,
                    InputBindingKind.MouseButton,
string.Create(CultureInfo.InvariantCulture, $"mouse:{(int)mouseButtonEvent.ButtonIndex}"),
                    mouseButtonEvent.ButtonIndex.ToString());
                return true;
            case InputEventJoypadButton joypadButtonEvent:
                binding = new InputBindingDescriptor(
                    InputDeviceKind.Gamepad,
                    InputBindingKind.GamepadButton,
string.Create(CultureInfo.InvariantCulture, $"joy-button:{(int)joypadButtonEvent.ButtonIndex}"),
                    joypadButtonEvent.ButtonIndex.ToString());
                return true;
            case InputEventJoypadMotion joypadMotionEvent:
                var direction = joypadMotionEvent.AxisValue >= 0f ? 1f : -1f;
                binding = new InputBindingDescriptor(
                    InputDeviceKind.Gamepad,
                    InputBindingKind.GamepadAxis,
string.Create(CultureInfo.InvariantCulture, $"joy-axis:{(int)joypadMotionEvent.Axis}:{direction}"),
                    GetAxisDisplayName(joypadMotionEvent.Axis, direction),
                    direction);
                return true;
            default:
                binding = null!;
                return false;
        }
    }

    /// <summary>
    ///     把框架绑定描述还原为 Godot 输入事件。
    /// </summary>
    /// <param name="binding">绑定描述。</param>
    /// <returns>可写回 `InputMap` 的输入事件。</returns>
    /// <exception cref="ArgumentException">当绑定描述无法转换时抛出。</exception>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Constructs native Godot InputEvent instances.")]
    public static InputEvent CreateInputEvent(InputBindingDescriptor binding)
    {
        ArgumentNullException.ThrowIfNull(binding);

        return binding.BindingKind switch
        {
            InputBindingKind.Key => GodotKeyboardBinding.Parse(binding.Code).CreateEvent(),
            InputBindingKind.MouseButton => CreateMouseButtonEvent(binding),
            InputBindingKind.GamepadButton => CreateGamepadButtonEvent(binding),
            InputBindingKind.GamepadAxis => CreateGamepadAxisEvent(binding),
            _ => throw new ArgumentException($"Unsupported binding kind '{binding.BindingKind}'.", nameof(binding)),
        };
    }

    /// <summary>
    ///     尝试为逻辑键盘绑定构造伴生纯物理键兜底描述符（保留原修饰符且不限定键位位置）；非逻辑键盘绑定返回 <see langword="null" />。
    /// </summary>
    /// <param name="binding">原始输入绑定描述符。</param>
    /// <returns>伴生纯物理键绑定描述符；不适用时返回 <see langword="null" />。</returns>
    internal static InputBindingDescriptor? TryCreatePhysicalFallbackDescriptor(InputBindingDescriptor? binding)
    {
        if (binding is not { DeviceKind: InputDeviceKind.KeyboardMouse, BindingKind: InputBindingKind.Key })
        {
            return null;
        }

        if (!GodotKeyboardBinding.TryParse(binding.Code, out var parsed) ||
            parsed.Mode != GodotKeyboardBinding.MatchMode.Logical ||
            parsed.Code is Key.None or Key.Unknown)
        {
            return null;
        }

        var fallback = parsed.CreatePhysicalFallback();
        return new InputBindingDescriptor(
            InputDeviceKind.KeyboardMouse,
            InputBindingKind.Key,
            fallback.ToCode(),
            binding.DisplayName);
    }

    /// <summary>
    ///     尝试为逻辑键盘绑定构造独立的纯物理键原生事件（<c>Keycode = Key.None, PhysicalKeycode = key</c>）；
    ///     非逻辑键盘绑定返回 <see langword="null" />。
    /// </summary>
    /// <param name="binding">原始输入绑定描述符。</param>
    /// <returns>可追加到 Godot <c>InputMap</c> 的物理键兜底事件；不适用时返回 <see langword="null" />。</returns>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Constructs native Godot InputEventKey instances.")]
    internal static InputEventKey? TryCreatePhysicalFallbackEvent(InputBindingDescriptor? binding)
    {
        if (binding is not { DeviceKind: InputDeviceKind.KeyboardMouse, BindingKind: InputBindingKind.Key })
        {
            return null;
        }

        if (!GodotKeyboardBinding.TryParse(binding.Code, out var parsed) ||
            parsed.Mode != GodotKeyboardBinding.MatchMode.Logical ||
            parsed.Code is Key.None or Key.Unknown)
        {
            return null;
        }

        return parsed.CreatePhysicalFallback().CreateEvent();
    }

    /// <summary>
    ///     从原生输入事件推断当前设备上下文。
    /// </summary>
    /// <param name="inputEvent">原生输入事件。</param>
    /// <returns>推断出的设备上下文。</returns>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Inspects native Godot InputEvent instances.")]
    public static InputDeviceContext GetDeviceContext(InputEvent inputEvent)
    {
        ArgumentNullException.ThrowIfNull(inputEvent);

        return inputEvent switch
        {
            InputEventKey => new InputDeviceContext(InputDeviceKind.KeyboardMouse),
            InputEventMouse => new InputDeviceContext(InputDeviceKind.KeyboardMouse),
            InputEventJoypadButton joypadButtonEvent => CreateGamepadContext(joypadButtonEvent.Device),
            InputEventJoypadMotion joypadMotionEvent => CreateGamepadContext(joypadMotionEvent.Device),
            InputEventScreenTouch => new InputDeviceContext(InputDeviceKind.Touch),
            _ => new InputDeviceContext(InputDeviceKind.Unknown),
        };
    }

    /// <summary>
    ///     为手柄设备索引创建统一的输入设备上下文。
    /// </summary>
    /// <param name="deviceIndex">手柄设备索引。</param>
    /// <returns>手柄输入设备上下文。</returns>
    internal static InputDeviceContext CreateGamepadContext(int deviceIndex)
    {
        return new InputDeviceContext(
            InputDeviceKind.Gamepad,
            deviceIndex,
            "gamepad");
    }

    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Constructs native Godot InputEventMouseButton instances.")]
    private static InputEventMouseButton CreateMouseButtonEvent(InputBindingDescriptor binding)
    {
        var buttonIndex = ParseSingleSegment(binding.Code, "mouse");
        return new InputEventMouseButton
        {
            ButtonIndex = (MouseButton)buttonIndex,
        };
    }

    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Constructs native Godot InputEventJoypadButton instances.")]
    private static InputEventJoypadButton CreateGamepadButtonEvent(InputBindingDescriptor binding)
    {
        var buttonIndex = ParseSingleSegment(binding.Code, "joy-button");
        return new InputEventJoypadButton
        {
            ButtonIndex = (JoyButton)buttonIndex,
        };
    }

    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Constructs native Godot InputEventJoypadMotion instances.")]
    private static InputEventJoypadMotion CreateGamepadAxisEvent(InputBindingDescriptor binding)
    {
        var (axis, direction) = ParseJoyAxisCode(binding.Code);
        return new InputEventJoypadMotion
        {
            Axis = axis,
            AxisValue = direction,
        };
    }

    /// <summary>
    ///     解析形如 <c>joy-axis:&lt;axis&gt;:&lt;direction&gt;</c> 的手柄轴绑定编码。
    /// </summary>
    /// <param name="code">绑定编码字符串。</param>
    /// <returns>解析后的手柄轴与方向值。</returns>
    /// <exception cref="ArgumentException">当编码格式、轴索引或方向值无效时抛出。</exception>
    internal static (JoyAxis Axis, float Direction) ParseJoyAxisCode(string code)
    {
        var parts = code.Split(':', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 3 || !string.Equals(parts[0], "joy-axis", StringComparison.Ordinal))
        {
            throw new ArgumentException($"Binding code '{code}' is not a valid joy-axis code.", nameof(code));
        }

        if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var axis))
        {
            throw new ArgumentException($"Binding code '{code}' does not contain a valid axis index.", nameof(code));
        }

        if (!float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var direction))
        {
            throw new ArgumentException($"Binding code '{code}' does not contain a valid axis direction.", nameof(code));
        }

        return ((JoyAxis)axis, direction);
    }

    /// <summary>
    ///     解析单段数值绑定编码（例如 <c>mouse:1</c> 或 <c>joy-button:0</c>）。
    /// </summary>
    /// <param name="code">绑定编码字符串。</param>
    /// <param name="prefix">期望的编码前缀。</param>
    /// <returns>解析得到的整型键值。</returns>
    /// <exception cref="ArgumentException">当编码格式或数值无效时抛出。</exception>
    internal static int ParseSingleSegment(string code, string prefix)
    {
        var parts = code.Split(':', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2 || !string.Equals(parts[0], prefix, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Binding code '{code}' is not a valid {prefix} code.", nameof(code));
        }

        if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            throw new ArgumentException($"Binding code '{code}' does not contain a valid numeric value.", nameof(code));
        }

        return value;
    }

    /// <summary>
    ///     获取手柄轴与方向对应的可读显示名称。
    /// </summary>
    /// <param name="axis">手柄轴。</param>
    /// <param name="direction">轴方向值。</param>
    /// <returns>可读显示名称。</returns>
    internal static string GetAxisDisplayName(JoyAxis axis, float direction)
    {
        return direction >= 0f
            ? $"{axis} Positive" : $"{axis} Negative";
    }
}
