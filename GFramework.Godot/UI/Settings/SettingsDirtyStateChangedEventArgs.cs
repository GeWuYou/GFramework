// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     当 <see cref="SettingsShellController" /> 聚合的未保存脏状态发生变化时传递的事件参数。
/// </summary>
public sealed class SettingsDirtyStateChangedEventArgs : EventArgs
{
    /// <summary>初始化脏状态变更事件参数。</summary>
    /// <param name="hasUnsavedChanges">当前是否存在任意未保存草稿差异。</param>
    public SettingsDirtyStateChangedEventArgs(bool hasUnsavedChanges)
    {
        HasUnsavedChanges = hasUnsavedChanges;
    }

    /// <summary>获取当前是否存在未保存更改。</summary>
    public bool HasUnsavedChanges
    {
        get;
    }
}
