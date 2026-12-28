// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     当交互式改键行检测到需要用户确认的键位冲突时传递的事件参数。
/// </summary>
public sealed class RebindConflictEventArgs : EventArgs
{
    /// <summary>初始化键位冲突事件参数。</summary>
    /// <param name="conflict">冲突详情。</param>
    public RebindConflictEventArgs(RebindConflictInfo conflict)
    {
        Conflict = conflict ?? throw new ArgumentNullException(nameof(conflict));
    }

    /// <summary>获取检测到的键位冲突详情。</summary>
    public RebindConflictInfo Conflict
    {
        get;
    }
}
