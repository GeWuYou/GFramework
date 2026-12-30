// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     表示存在未保存设置修改时，通过 <see cref="GodotSettingsShell.ConfirmUnsavedChangesAsync" /> 返回的用户关闭决策。
/// </summary>
public enum SettingsCloseDecision
{
    /// <summary>取消关闭，继续停留在设置界面。</summary>
    Cancel = 0,

    /// <summary>保存并应用全部未保存设置后关闭界面。</summary>
    SaveAndClose = 1,

    /// <summary>放弃并回滚全部未保存设置后关闭界面。</summary>
    DiscardAndClose = 2,
}
