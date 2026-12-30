// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Game.Abstractions.Input;

namespace GFramework.Godot.Input;

/// <summary>
///     包含活跃输入设备切换结果的事件参数。
/// </summary>
/// <param name="device">切换后的活跃输入设备上下文。</param>
public sealed class InputDeviceChangedEventArgs(InputDeviceContext device) : EventArgs
{
    /// <summary>获取切换后的活跃输入设备上下文。</summary>
    public InputDeviceContext Device { get; } = device ?? throw new ArgumentNullException(nameof(device));
}
