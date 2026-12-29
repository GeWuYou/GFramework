// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     当 <see cref="SettingsShellController.HandleCancelInput" /> 或 <see cref="GodotSettingsShell.HandleCancelInput" />
///     收到未被活动分组消费的取消输入时传递的事件参数。
/// </summary>
/// <param name="hasUnsavedChanges">当前是否存在未保存的跨分组草稿修改。</param>
public sealed class SettingsCancelRequestedEventArgs(bool hasUnsavedChanges) : EventArgs
{
    /// <summary>获取当前是否存在未保存的设置更改。</summary>
    public bool HasUnsavedChanges { get; } = hasUnsavedChanges;

    /// <summary>
    ///     获取或设置取消输入是否已被订阅方接管处理（例如弹出“是否放弃未保存修改”确认框或直接关闭弹窗）；
    ///     设为 <see langword="true" /> 将阻止外壳执行默认自动回滚。
    /// </summary>
    public bool Handled
    {
        get;
        set;
    }
}
