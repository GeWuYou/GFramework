// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Host;

/// <summary>
///     宿主应用窗口聚焦状态变更事件参数。
/// </summary>
/// <remarks>初始化聚焦状态变更事件参数。</remarks>
/// <param name="isFocused">应用窗口当前是否处于聚焦状态。</param>
public sealed class HostApplicationFocusChangedEventArgs(bool isFocused) : EventArgs
{

    /// <summary>获取应用窗口当前是否处于聚焦状态。</summary>
    public bool IsFocused
    {
        get;
    } = isFocused;
}
