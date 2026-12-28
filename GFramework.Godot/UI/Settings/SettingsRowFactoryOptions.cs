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
}
