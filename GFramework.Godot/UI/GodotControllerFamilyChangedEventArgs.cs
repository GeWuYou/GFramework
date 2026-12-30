// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

#pragma warning disable CS0618 // Legacy GodotControllerFamily event payload; scheduled for removal in v6.0.0.
/// <summary>
///     当活跃输入控制器家族发生变化时发布的事件参数。
/// </summary>
/// <param name="previousFamily">切换前的控制器家族。</param>
/// <param name="currentFamily">切换后的控制器家族。</param>
/// <param name="deviceIndex">手柄设备索引；键盘鼠标输入时为 <see langword="null" />。</param>
/// <param name="deviceName">宿主报告的原始设备名称；未知或键鼠时为空字符串。</param>
public sealed class GodotControllerFamilyChangedEventArgs(
    GodotControllerFamily previousFamily,
    GodotControllerFamily currentFamily,
    int? deviceIndex = null,
    string? deviceName = null) : EventArgs
{
    /// <summary>获取切换前的控制器家族。</summary>
    public GodotControllerFamily PreviousFamily { get; } = previousFamily;

    /// <summary>获取切换后的控制器家族。</summary>
    public GodotControllerFamily CurrentFamily { get; } = currentFamily;

    /// <summary>获取当前手柄设备索引；键盘鼠标输入时为 <see langword="null" />。</summary>
    public int? DeviceIndex { get; } = deviceIndex;

    /// <summary>获取宿主报告的设备名称。</summary>
    public string DeviceName { get; } = deviceName ?? string.Empty;
}
#pragma warning restore CS0618
