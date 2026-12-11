// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     包含全局静音状态变更通知的事件参数。
/// </summary>
/// <param name="isMuted">当前是否处于全局静音状态。</param>
public sealed class AudioMuteChangedEventArgs(bool isMuted) : EventArgs
{
    /// <summary>
    ///     获取当前是否处于全局静音状态。
    /// </summary>
    public bool IsMuted { get; } = isMuted;
}
