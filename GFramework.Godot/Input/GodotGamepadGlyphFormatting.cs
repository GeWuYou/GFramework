// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Game.Abstractions.Input;
using GFramework.Gameplay.Common.Input;
using GFramework.Godot.UI;

namespace GFramework.Godot.Input;

/// <summary>
///     提供跨平台手柄（Xbox/Steam Deck、PlayStation、Nintendo）按钮与扳机/摇杆轴的可读键位提示格式化工具，
///     并支持将通用 <see cref="InputBindingDescriptor" /> 统一格式化为标准或紧凑键帽文案。
/// </summary>
public static class GodotGamepadGlyphFormatting
{
#pragma warning disable CS0618 // Legacy GodotControllerFamily conversion bridge; scheduled for removal in v6.0.0.
    /// <summary>
    ///     将 <see cref="GodotControllerFamily" /> 转换为对应的 <see cref="ControllerGlyphFamily" />（Steam Deck 映射为 Xbox ABXY 布局）。
    /// </summary>
    /// <param name="controllerFamily">Godot 控制器家族枚举。</param>
    /// <returns>对应的按键提示布局家族。</returns>
    public static ControllerGlyphFamily ToGlyphFamily(GodotControllerFamily controllerFamily) => controllerFamily switch
    {
        GodotControllerFamily.PlayStation => ControllerGlyphFamily.PlayStation,
        GodotControllerFamily.Nintendo => ControllerGlyphFamily.Nintendo,
        _ => ControllerGlyphFamily.Xbox,
    };
#pragma warning restore CS0618

    /// <summary>
    ///     按指定手柄布局家族格式化手柄按键文本（例如 <see cref="JoyButton.A" /> 在 Xbox 下为 <c>"A"</c>，PlayStation 下为 <c>"Cross"</c>/<c>"✕"</c>，Nintendo 下为 <c>"B"</c>）。
    /// </summary>
    /// <param name="button">Godot 手柄按键枚举。</param>
    /// <param name="family">目标控制器布局家族。</param>
    /// <param name="compact">为 <see langword="true" /> 时对 PlayStation 面键使用紧凑符号（<c>✕</c>/<c>○</c>/<c>□</c>/<c>△</c>）等短标签。</param>
    /// <param name="unboundText">无效按钮时返回的回退文本。</param>
    /// <returns>适合显示在 HUD 或设置界面的手柄按键提示文本。</returns>
    public static string FormatJoyButton(
        JoyButton button,
        ControllerGlyphFamily family = ControllerGlyphFamily.Xbox,
        bool compact = false,
        string unboundText = "")
    {
        if (button == JoyButton.Invalid)
        {
            return unboundText;
        }

        return TryFormatFaceButton(button, family, compact)
            ?? TryFormatShoulderOrSystemButton(button, family, compact)
            ?? button.ToString();
    }

    private static string? TryFormatFaceButton(JoyButton button, ControllerGlyphFamily family, bool compact) => button switch
    {
        JoyButton.A => family switch
        {
            ControllerGlyphFamily.PlayStation => compact ? "✕" : "Cross",
            ControllerGlyphFamily.Nintendo => "B",
            _ => "A",
        },
        JoyButton.B => family switch
        {
            ControllerGlyphFamily.PlayStation => compact ? "○" : "Circle",
            ControllerGlyphFamily.Nintendo => "A",
            _ => "B",
        },
        JoyButton.X => family switch
        {
            ControllerGlyphFamily.PlayStation => compact ? "□" : "Square",
            ControllerGlyphFamily.Nintendo => "Y",
            _ => "X",
        },
        JoyButton.Y => family switch
        {
            ControllerGlyphFamily.PlayStation => compact ? "△" : "Triangle",
            ControllerGlyphFamily.Nintendo => "X",
            _ => "Y",
        },
        _ => null,
    };

    private static string? TryFormatShoulderOrSystemButton(JoyButton button, ControllerGlyphFamily family, bool compact) => button switch
    {
        JoyButton.LeftShoulder => family switch
        {
            ControllerGlyphFamily.PlayStation => "L1",
            ControllerGlyphFamily.Nintendo => "L",
            _ => "LB",
        },
        JoyButton.RightShoulder => family switch
        {
            ControllerGlyphFamily.PlayStation => "R1",
            ControllerGlyphFamily.Nintendo => "R",
            _ => "RB",
        },
        JoyButton.LeftStick => family == ControllerGlyphFamily.PlayStation ? "L3" : "LS",
        JoyButton.RightStick => family == ControllerGlyphFamily.PlayStation ? "R3" : "RS",
        JoyButton.Start => family switch
        {
            ControllerGlyphFamily.PlayStation => compact ? "OPT" : "Options",
            ControllerGlyphFamily.Nintendo => "+",
            _ => compact ? "MENU" : "Menu",
        },
        JoyButton.Back => family switch
        {
            ControllerGlyphFamily.PlayStation => compact ? "SHR" : "Share",
            ControllerGlyphFamily.Nintendo => "-",
            _ => compact ? "VIEW" : "View",
        },
        JoyButton.DpadUp => compact ? "D↑" : "D-Pad ↑",
        JoyButton.DpadDown => compact ? "D↓" : "D-Pad ↓",
        JoyButton.DpadLeft => compact ? "D←" : "D-Pad ←",
        JoyButton.DpadRight => compact ? "D→" : "D-Pad →",
        JoyButton.Guide => family switch
        {
            ControllerGlyphFamily.PlayStation => "PS",
            ControllerGlyphFamily.Nintendo => "Home",
            _ => "Guide",
        },
        _ => null,
    };

    /// <summary>
    ///     按指定手柄布局家族格式化手柄轴与方向（如 LT/L2/ZL、RT/R2/ZR 与左右摇杆方向）。
    /// </summary>
    /// <param name="axis">Godot 手柄轴枚举。</param>
    /// <param name="direction">轴方向（非负为正向，负为反向）。</param>
    /// <param name="family">目标控制器布局家族。</param>
    /// <returns>可读的手柄轴提示文本。</returns>
    public static string FormatJoyAxis(
        JoyAxis axis,
        float direction = 1f,
        ControllerGlyphFamily family = ControllerGlyphFamily.Xbox)
    {
        var positive = !float.IsFinite(direction) || direction >= 0f;
        return axis switch
        {
            JoyAxis.TriggerLeft => family switch
            {
                ControllerGlyphFamily.PlayStation => "L2",
                ControllerGlyphFamily.Nintendo => "ZL",
                _ => "LT",
            },
            JoyAxis.TriggerRight => family switch
            {
                ControllerGlyphFamily.PlayStation => "R2",
                ControllerGlyphFamily.Nintendo => "ZR",
                _ => "RT",
            },
            JoyAxis.LeftX => positive ? "LS →" : "LS ←",
            JoyAxis.LeftY => positive ? "LS ↓" : "LS ↑",
            JoyAxis.RightX => positive ? "RS →" : "RS ←",
            JoyAxis.RightY => positive ? "RS ↓" : "RS ↑",
            _ => GodotInputBindingCodec.GetAxisDisplayName(axis, positive ? 1f : -1f),
        };
    }

    /// <summary>
    ///     将任意 <see cref="InputBindingDescriptor" />（键盘、鼠标按键、手柄按键或手柄轴）格式化为适合提示展示的键帽/手柄标签。
    /// </summary>
    /// <param name="binding">输入绑定描述。</param>
    /// <param name="family">手柄布局家族。</param>
    /// <param name="compact">是否使用紧凑键帽/符号格式。</param>
    /// <param name="unboundText">未绑定时返回的回退文本。</param>
    /// <returns>格式化后的按键提示文本。</returns>
    public static string FormatBinding(
        InputBindingDescriptor? binding,
        ControllerGlyphFamily family = ControllerGlyphFamily.Xbox,
        bool compact = false,
        string unboundText = "")
    {
        if (binding is null || binding.BindingKind == InputBindingKind.Unbound)
        {
            return unboundText;
        }

        switch (binding.BindingKind)
        {
            case InputBindingKind.Key:
                return FormatKeyBinding(binding, compact, unboundText);
            case InputBindingKind.MouseButton:
                if (GodotInputBindingStore.TryGetMouseButton(binding, out var mouseButton))
                {
                    return compact
                        ? GodotKeyFormatting.FormatMouseButtonCompact(mouseButton, unboundText)
                        : GodotKeyFormatting.FormatMouseButton(mouseButton, unboundText);
                }

                break;
            case InputBindingKind.GamepadButton:
                try
                {
                    var buttonIndex = GodotInputBindingCodec.ParseSingleSegment(binding.Code, "joy-button");
                    return FormatJoyButton((JoyButton)buttonIndex, family, compact, unboundText);
                }
                catch (ArgumentException)
                {
                    // 非标准编码回退到 DisplayName。
                }

                break;
            case InputBindingKind.GamepadAxis:
                try
                {
                    var (axis, direction) = GodotInputBindingCodec.ParseJoyAxisCode(binding.Code);
                    return FormatJoyAxis(axis, direction, family);
                }
                catch (ArgumentException)
                {
                    // 非标准编码回退到 DisplayName。
                }

                break;
        }

        return string.IsNullOrWhiteSpace(binding.DisplayName) ? binding.Code : binding.DisplayName;
    }

    private static string FormatKeyBinding(InputBindingDescriptor binding, bool compact, string unboundText)
    {
        try
        {
            var parsed = GodotKeyboardBinding.Parse(binding.Code);
            if (compact)
            {
                return GodotKeyFormatting.FormatKeyComboCompact(
                    parsed.Code,
                    parsed.Modifiers,
                    unboundText,
                    static k => k.ToString());
            }

            return GodotKeyFormatting.FormatKeyCombo(
                parsed.Code,
                parsed.Modifiers,
                unboundText,
                static k => k.ToString());
        }
        catch (ArgumentException)
        {
            return string.IsNullOrWhiteSpace(binding.DisplayName) ? binding.Code : binding.DisplayName;
        }
    }
}
