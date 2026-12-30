// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Input;

/// <summary>
///     配置键鼠与手柄之间的自动设备切换迟滞阈值，防止摇杆轻微漂移或桌面震动引起鼠标微颤导致提示图标来回闪烁。
/// </summary>
public sealed record GodotInputDeviceSwitchOptions
{
    /// <summary>默认模拟摇杆/扳机触发切换至手柄模式所需的最小绝对值阈值（<c>0.35f</c>）。</summary>
    public const float DefaultGamepadAxisThreshold = 0.35f;

    /// <summary>默认鼠标移动触发切换至键鼠模式所需的最小单事件位移平方（<c>144f</c>，即 <c>12px</c>）。</summary>
    public const float DefaultMouseMotionDistanceSquared = 144f;

    private readonly float _gamepadAxisThreshold = DefaultGamepadAxisThreshold;
    private readonly float _mouseMotionDistanceSquared = DefaultMouseMotionDistanceSquared;

    /// <summary>
    ///     获取或设置模拟手柄轴触发切换至手柄模式的最小绝对值阈值（范围 <c>(0, 1]</c>，默认 <c>0.35f</c>）。
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">设置非有限值或不在 <c>(0, 1]</c> 范围内时抛出。</exception>
    public float GamepadAxisThreshold
    {
        get => _gamepadAxisThreshold;
        init
        {
            if (!float.IsFinite(value) || value <= 0f || value > 1f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    value,
                    "Gamepad axis switch threshold must be finite and within (0, 1].");
            }

            _gamepadAxisThreshold = value;
        }
    }

    /// <summary>
    ///     获取或设置鼠标移动触发切换至键鼠模式的最小位移平方像素值（必须为有限非负数，默认 <c>144f</c>）。
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">设置非有限值或负数时抛出。</exception>
    public float MouseMotionDistanceSquared
    {
        get => _mouseMotionDistanceSquared;
        init
        {
            if (!float.IsFinite(value) || value < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    value,
                    "Mouse motion distance squared threshold must be finite and non-negative.");
            }

            _mouseMotionDistanceSquared = value;
        }
    }
}
