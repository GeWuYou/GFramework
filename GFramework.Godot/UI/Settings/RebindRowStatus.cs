// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     描述交互式改键行（<see cref="GodotRebindRow" />）当前所处的交互状态。
/// </summary>
public enum RebindRowStatus
{
    /// <summary>空闲展示当前绑定。</summary>
    Idle = 0,

    /// <summary>正在监听下一次按键/按钮输入。</summary>
    Listening = 1,

    /// <summary>检测到与另一动作的键位冲突，等待用户确认互换或取消。</summary>
    AwaitingConflictConfirmation = 2,
}
