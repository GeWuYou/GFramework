// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     配置 <see cref="SettingsRowFactory" /> 生成设置行时的布局尺寸与间距参数。
/// </summary>
public sealed record SettingsRowFactoryOptions
{
    /// <summary>获取或设置标签列最小宽度（像素）。</summary>
    public float LabelMinWidth { get; init; } = 220f;

    /// <summary>获取或设置右侧编辑控件最小宽度（像素）。</summary>
    public float ControlMinWidth { get; init; } = 200f;

    /// <summary>获取或设置滑条数值读数标签的最小宽度（像素）。</summary>
    public float SliderValueMinWidth { get; init; } = 56f;

    /// <summary>获取或设置单行内左右元素之间的水平间距（像素）。</summary>
    public int RowSeparation { get; init; } = 12;

    /// <summary>获取或设置单行最小高度（像素）。</summary>
    public float RowMinHeight { get; init; } = 36f;

    /// <summary>获取或设置分组小标题使用的可选 <c>ThemeTypeVariation</c> 名称。</summary>
    public string? SectionHeaderVariation
    {
        get; init;
    }

    /// <summary>获取或设置行标签使用的可选 <c>ThemeTypeVariation</c> 名称。</summary>
    public string? RowLabelVariation
    {
        get; init;
    }

    /// <summary>获取或设置行副标题/说明文案标签使用的可选 <c>ThemeTypeVariation</c> 名称。</summary>
    public string? SubtitleLabelVariation
    {
        get; init;
    }

    /// <summary>
    ///     获取或设置可选的自定义卡片/行外层包装委托（例如包入 <c>PanelContainer</c> 或带内边距的 <c>MarginContainer</c>）；
    ///     为空时直接返回原始行容器。
    /// </summary>
    public Func<Control, Control>? RowWrapper
    {
        get; init;
    }

    /// <summary>
    ///     获取或设置由 <see cref="SettingsRowFactory" /> 创建的 <see cref="HSlider" /> 是否响应鼠标滚轮直接调值。
    ///     默认为 <see langword="false" />，防止玩家在可滚动设置页中滚动滚轮时误改音量或灵敏度滑条。
    /// </summary>
    public bool SliderScrollable
    {
        get; init;
    }

    /// <summary>
    ///     获取或设置 <see cref="OptionButton" /> 是否随最长项撑开宽度（默认 <see langword="false" />，防止超长译文破坏行布局）。
    /// </summary>
    public bool OptionFitToLongestItem
    {
        get; init;
    }

    /// <summary>
    ///     获取或设置 <see cref="OptionButton" /> 是否在行内横向拉伸占满剩余空间（默认 <see langword="false" />，保持受控表单宽度）。
    /// </summary>
    public bool OptionExpandFill
    {
        get; init;
    }

    /// <summary>获取或设置 <see cref="OptionButton" /> 弹出菜单占逻辑视口高度的最大比例（默认 <c>0.45f</c>）。</summary>
    public float OptionMaxPopupViewportRatio { get; init; } = 0.45f;

    /// <summary>获取或设置 <see cref="OptionButton" /> 弹出菜单的最大逻辑像素高度（默认 <c>380f</c>）。</summary>
    public float OptionMaxPopupHeight { get; init; } = 380f;

    /// <summary>获取或设置行容器的可选 <c>ThemeTypeVariation</c>；设置后不再调用内联 <c>AddThemeConstantOverride("separation")</c>。</summary>
    public string? RowContainerVariation
    {
        get; init;
    }

    /// <summary>获取或设置滑条编辑区容器的可选 <c>ThemeTypeVariation</c>；设置后不再调用内联 <c>AddThemeConstantOverride("separation")</c>。</summary>
    public string? EditorContainerVariation
    {
        get; init;
    }
}
