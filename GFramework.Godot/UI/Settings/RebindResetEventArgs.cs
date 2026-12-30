// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Game.Abstractions.Input;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     当改键行执行单项恢复默认操作完成后的事件参数。
/// </summary>
/// <param name="actionName">已恢复默认的逻辑动作名称。</param>
/// <param name="restoredBinding">恢复默认后的当前主绑定（无绑定时为 <see langword="null" />）。</param>
public sealed class RebindResetEventArgs(string actionName, InputBindingDescriptor? restoredBinding) : EventArgs
{
    /// <summary>获取已恢复默认的逻辑动作名称。</summary>
    public string ActionName { get; } = actionName ?? throw new ArgumentNullException(nameof(actionName));

    /// <summary>获取恢复默认后的当前主绑定描述。</summary>
    public InputBindingDescriptor? RestoredBinding { get; } = restoredBinding;
}
