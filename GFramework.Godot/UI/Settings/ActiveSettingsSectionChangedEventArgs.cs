// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     当 <see cref="SettingsShellController" /> 切换当前激活设置分组时传递的事件参数。
/// </summary>
public sealed class ActiveSettingsSectionChangedEventArgs : EventArgs
{
    /// <summary>初始化激活分组变更事件参数。</summary>
    /// <param name="activeSection">新的当前激活设置分组；无分组时为 <see langword="null" />。</param>
    public ActiveSettingsSectionChangedEventArgs(IGameSettingsSection? activeSection)
    {
        ActiveSection = activeSection;
    }

    /// <summary>获取新的当前激活设置分组。</summary>
    public IGameSettingsSection? ActiveSection
    {
        get;
    }
}
