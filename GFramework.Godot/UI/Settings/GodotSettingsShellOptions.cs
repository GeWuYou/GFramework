// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     配置 <see cref="GodotSettingsShell" /> 底部操作栏与布局文案选项。
/// </summary>
public sealed record GodotSettingsShellOptions
{
    /// <summary>获取或设置应用按钮文案。</summary>
    public string ApplyButtonText { get; init; } = "Apply";

    /// <summary>获取或设置放弃/取消按钮文案。</summary>
    public string RevertButtonText { get; init; } = "Cancel";

    /// <summary>获取或设置恢复当前分组默认设置按钮文案。</summary>
    public string ResetSectionButtonText { get; init; } = "Reset Section";

    /// <summary>获取或设置底部操作栏按钮间距（像素）。</summary>
    public int FooterSeparation { get; init; } = 10;

    /// <summary>获取或设置主垂直容器间距（像素）。</summary>
    public int ShellSeparation { get; init; } = 12;

    /// <summary>获取或设置传递给各设置分组的行控件工厂配置。</summary>
    public SettingsRowFactoryOptions? RowFactoryOptions
    {
        get; init;
    }
}
