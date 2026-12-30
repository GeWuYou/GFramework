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

    /// <summary>获取或设置可选关闭按钮默认文案（当 <see cref="ShowCloseButton" /> 为 <see langword="true" /> 时显示）。</summary>
    public string CloseButtonText { get; init; } = "Close";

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

    /// <summary>获取或设置可选的关闭按钮动态本地化文案提供器。</summary>
    public Func<string>? CloseButtonTextProvider
    {
        get; init;
    }

    /// <summary>
    ///     获取或设置当 <see cref="GodotSettingsShell.HandleCancelInput" /> 未被活动分组或 <c>CancelRequested</c> 事件消费
    ///     且存在未保存更改时，是否自动触发受观察的回滚操作（默认 <see langword="true" />）。
    /// </summary>
    public bool RevertUnsavedChangesOnCancel { get; init; } = true;

    /// <summary>
    ///     获取或设置存在未保存修改并请求关闭时触发的可选三态确认委托（保存并关闭 / 放弃并关闭 / 取消留在界面）。
    /// </summary>
    public Func<Task<SettingsCloseDecision>>? ConfirmUnsavedChangesAsync
    {
        get; init;
    }

    /// <summary>获取或是否在底部操作栏显示独立关闭按钮（默认 <see langword="false" />，保持既有布局兼容）。</summary>
    public bool ShowCloseButton
    {
        get; init;
    }

    /// <summary>
    ///     获取或设置内容区 <see cref="ScrollContainer" /> 内部 <see cref="MarginContainer" /> 的右侧留白像素（默认 <c>14</c>），
    ///     确保垂直滚动条不遮挡右侧滑块/按钮并满足 UIB004 留白门禁。
    /// </summary>
    public int ScrollPaddingRight { get; init; } = 14;

    /// <summary>获取或设置外壳主面板的 <see cref="Control.ThemeTypeVariation" />。</summary>
    public string? PanelThemeTypeVariation
    {
        get; init;
    }

    /// <summary>获取或设置顶部 <see cref="TabBar" /> 的 <see cref="Control.ThemeTypeVariation" />。</summary>
    public string? TabBarThemeTypeVariation
    {
        get; init;
    }

    /// <summary>获取或设置应用按钮的 <see cref="Control.ThemeTypeVariation" />。</summary>
    public string? ApplyButtonThemeTypeVariation
    {
        get; init;
    }

    /// <summary>获取或设置取消/回滚按钮的 <see cref="Control.ThemeTypeVariation" />。</summary>
    public string? RevertButtonThemeTypeVariation
    {
        get; init;
    }

    /// <summary>获取或设置恢复当前分组默认按钮的 <see cref="Control.ThemeTypeVariation" />。</summary>
    public string? ResetSectionButtonThemeTypeVariation
    {
        get; init;
    }

    /// <summary>获取或设置关闭按钮的 <see cref="Control.ThemeTypeVariation" />。</summary>
    public string? CloseButtonThemeTypeVariation
    {
        get; init;
    }

    /// <summary>获取或设置是否在打开、就绪及视口尺寸变化时自动调用 <see cref="GodotUiLayoutMeasure.ClampAndResetModal(Control, Vector2, float, bool)" /> 夹取至逻辑视口内（默认 <see langword="false" />）。</summary>
    public bool ClampToViewport
    {
        get; init;
    }

    /// <summary>获取或设置启用 <see cref="ClampToViewport" /> 时的期望弹窗尺寸（任一轴不大于 0 时自动回退至测量最小尺寸）。</summary>
    public Vector2 ViewportPreferredSize
    {
        get; init;
    }

    /// <summary>获取或设置启用 <see cref="ClampToViewport" /> 时的视口四边安全留白（像素，默认 <c>24f</c>）。</summary>
    public float ViewportMargin { get; init; } = 24f;

    /// <summary>获取或设置启用 <see cref="ClampToViewport" /> 时是否在视口内居中定位（默认 <see langword="true" />）。</summary>
    public bool CenterInViewport { get; init; } = true;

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
