// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     配置 <see cref="GodotConfirmDialog" /> 的主题样式、主题变体与尺寸约束。
/// </summary>
public sealed class GodotConfirmDialogOptions
{
    /// <summary>获取或设置对话框面板最小宽度（像素，默认 <c>420f</c>）。</summary>
    public float MinWidth { get; set; } = 420f;

    /// <summary>获取或设置对话框面板最大宽度（像素，默认 <c>560f</c>）。</summary>
    public float MaxWidth { get; set; } = 560f;

    /// <summary>获取或设置可选面板背景样式；为空时使用内置深色卡片样式。</summary>
    public StyleBox? PanelStyle
    {
        get;
        set;
    }

    /// <summary>获取或设置标题标签的主题类型变体名称（默认 <c>"ConfirmDialogTitle"</c>）。</summary>
    public string TitleThemeTypeVariation { get; set; } = "ConfirmDialogTitle";

    /// <summary>获取或设置正文标签的主题类型变体名称（默认 <c>"ConfirmDialogMessage"</c>）。</summary>
    public string MessageThemeTypeVariation { get; set; } = "ConfirmDialogMessage";

    /// <summary>获取或设置普通确认按钮的主题类型变体名称。</summary>
    public string? ConfirmButtonThemeTypeVariation
    {
        get;
        set;
    }

    /// <summary>获取或设置危险确认按钮的主题类型变体名称。</summary>
    public string? DestructiveButtonThemeTypeVariation
    {
        get;
        set;
    }

    /// <summary>获取或设置取消按钮的主题类型变体名称。</summary>
    public string? CancelButtonThemeTypeVariation
    {
        get;
        set;
    }

    /// <summary>获取或设置三态对话框次级操作按钮的主题类型变体名称。</summary>
    public string? SecondaryButtonThemeTypeVariation
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的自定义控件装饰回调，在控件树构建完成后触发。</summary>
    public Action<PanelContainer, Label, Label, Button, Button>? CustomizeControls
    {
        get;
        set;
    }
}
