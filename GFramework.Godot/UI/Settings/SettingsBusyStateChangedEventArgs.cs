// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     设置外壳异步事务忙碌状态变化时的事件参数。
/// </summary>
/// <param name="isBusy">当前是否存在正在进行的异步应用/回滚/恢复默认操作。</param>
public sealed class SettingsBusyStateChangedEventArgs(bool isBusy) : EventArgs
{
    /// <summary>获取当前是否正忙于异步设置操作。</summary>
    public bool IsBusy { get; } = isBusy;
}
