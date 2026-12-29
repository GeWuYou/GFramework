// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     配置 <see cref="GodotSettingsShell" /> 底部操作栏、本地化文案提供器、取消输入策略与布局选项。
/// </summary>
public sealed record GodotSettingsShellOptions
{
    /// <summary>获取或设置应用按钮默认文案。</summary>
    public string ApplyButtonText { get; init; } = "Apply";

    /// <summary>获取或设置放弃/取消按钮默认文案。</summary>
    public string RevertButtonText { get; init; } = "Cancel";

    /// <summary>获取或设置恢复当前分组默认设置按钮默认文案。</summary>
    public string ResetSectionButtonText { get; init; } = "Reset Section";

    /// <summary>获取或设置可选的应用按钮动态本地化文案提供器；调用 <see cref="GodotSettingsShell.RefreshLocalizedTexts" /> 时重新求值。</summary>
    public Func<string>? ApplyButtonTextProvider
    {
        get; init;
    }

    /// <summary>获取或设置可选的取消/放弃按钮动态本地化文案提供器。</summary>
    public Func<string>? RevertButtonTextProvider
    {
        get; init;
    }

    /// <summary>获取或设置可选的恢复当前分组默认按钮动态本地化文案提供器。</summary>
    public Func<string>? ResetSectionButtonTextProvider
    {
        get; init;
    }

    /// <summary>
    ///     获取或设置当 <see cref="GodotSettingsShell.HandleCancelInput" /> 未被活动分组或 <c>CancelRequested</c> 事件消费
    ///     且存在未保存更改时，是否自动触发受观察的回滚操作（默认 <see langword="true" />）。
    /// </summary>
    public bool RevertUnsavedChangesOnCancel { get; init; } = true;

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
