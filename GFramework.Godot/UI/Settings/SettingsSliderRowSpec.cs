// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     构造滑条设置行所需的参数配置对象，避免过长参数列表并明确范围与步长契约。
/// </summary>
/// <param name="Label">设置项展示标签。</param>
/// <param name="Min">滑条最小值。</param>
/// <param name="Max">滑条最大值。</param>
/// <param name="Step">滑条步进值（必须大于 0）。</param>
/// <param name="InitialValue">初始数值。</param>
/// <param name="OnChanged">值变化时的回调。</param>
/// <param name="ValueFormatter">可选数值读数格式化器；为空时按小数格式化。</param>
/// <param name="Tooltip">可选悬停说明文本。</param>
public sealed record SettingsSliderRowSpec(
    string Label,
    double Min,
    double Max,
    double Step,
    double InitialValue,
    Action<double> OnChanged,
    Func<double, string>? ValueFormatter = null,
    string? Tooltip = null)
{
    /// <summary>获取或设置显示在主标签下方的可选副标题/提示说明文本。</summary>
    public string? Subtitle
    {
        get;
        init;
    }
}
