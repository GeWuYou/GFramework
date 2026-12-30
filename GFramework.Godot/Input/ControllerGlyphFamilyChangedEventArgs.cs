// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Gameplay.Common.Input;

namespace GFramework.Godot.Input;

/// <summary>
///     包含活跃手柄键位提示家族变更前后状态的事件参数。
/// </summary>
/// <param name="previousFamily">变更前的手柄布局家族。</param>
/// <param name="currentFamily">变更后的手柄布局家族。</param>
/// <param name="deviceIndex">关联的手柄设备索引；无明确设备时为 <see langword="null" />。</param>
/// <param name="deviceName">关联的手柄展示名称。</param>
public sealed class ControllerGlyphFamilyChangedEventArgs(
    ControllerGlyphFamily previousFamily,
    ControllerGlyphFamily currentFamily,
    int? deviceIndex = null,
    string? deviceName = null) : EventArgs
{
    /// <summary>获取变更前的手柄键位提示布局家族。</summary>
    public ControllerGlyphFamily PreviousFamily { get; } = previousFamily;

    /// <summary>获取变更后的手柄键位提示布局家族。</summary>
    public ControllerGlyphFamily CurrentFamily { get; } = currentFamily;

    /// <summary>获取关联的手柄设备索引（无关联设备时为 <see langword="null" />）。</summary>
    public int? DeviceIndex { get; } = deviceIndex;

    /// <summary>获取关联的手柄设备名称。</summary>
    public string DeviceName { get; } = deviceName ?? string.Empty;
}
