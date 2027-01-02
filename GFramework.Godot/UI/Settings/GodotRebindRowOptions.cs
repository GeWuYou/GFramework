// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     配置 <see cref="GodotRebindRow" /> 的展示文案与交互行为选项。
/// </summary>
public sealed record GodotRebindRowOptions
{
    /// <summary>获取或设置动作未绑定时的展示文本。</summary>
    public string UnboundText { get; init; } = "Unbound";

    /// <summary>获取或设置监听按键时按钮上的提示文本。</summary>
    public string ListeningPromptText { get; init; } = "Press any key...";

    /// <summary>获取或设置恢复默认按钮文本。</summary>
    public string ResetButtonText { get; init; } = "Reset";

    /// <summary>获取或设置冲突确认按钮文本。</summary>
    public string SwapConfirmText { get; init; } = "Swap";

    /// <summary>获取或设置冲突取消按钮文本。</summary>
    public string CancelText { get; init; } = "Cancel";

    /// <summary>获取或设置发生冲突时是否弹出内联确认条（默认 <see langword="true" />）。</summary>
    public bool PromptOnConflict { get; init; } = true;

    /// <summary>获取或设置冲突提示文案格式化委托。</summary>
    public Func<RebindConflictInfo, string>? ConflictPromptFormatter
    {
        get; init;
    }

    /// <summary>获取或设置绑定展示标签自定义格式化委托。</summary>
    public Func<InputBindingDescriptor, string>? BindingDisplayFormatter
    {
        get; init;
    }

    /// <summary>获取或设置整行根容器的 <c>ThemeTypeVariation</c> 名称。</summary>
    public string? ThemeTypeVariation
    {
        get; init;
    }

    /// <summary>获取或设置动作标题标签的 <c>ThemeTypeVariation</c> 名称。</summary>
    public string? ActionLabelThemeTypeVariation
    {
        get; init;
    }

    /// <summary>获取或设置绑定按钮的 <c>ThemeTypeVariation</c> 名称。</summary>
    public string? BindingButtonThemeTypeVariation
    {
        get; init;
    }

    /// <summary>获取或设置进入按键监听态时绑定按钮临时切换的 <c>ThemeTypeVariation</c> 名称（退出监听态时自动还原）。</summary>
    public string? ListeningThemeTypeVariation
    {
        get; init;
    }

    /// <summary>获取或设置主行水平容器（<see cref="GodotRebindRowElements.MainRow" />）的 <c>ThemeTypeVariation</c> 名称；配置后跳过默认内联间距覆写。</summary>
    public string? MainRowThemeTypeVariation
    {
        get; init;
    }

    /// <summary>获取或设置冲突确认栏水平容器（<see cref="GodotRebindRowElements.ConflictBar" />）的 <c>ThemeTypeVariation</c> 名称；配置后跳过默认内联间距覆写。</summary>
    public string? ConflictBarThemeTypeVariation
    {
        get; init;
    }

    /// <summary>获取或设置重置按钮的 <c>ThemeTypeVariation</c> 名称。</summary>
    public string? ResetButtonThemeTypeVariation
    {
        get; init;
    }

    /// <summary>获取或设置冲突提示标签的 <c>ThemeTypeVariation</c> 名称。</summary>
    public string? ConflictLabelThemeTypeVariation
    {
        get; init;
    }

    /// <summary>获取或设置冲突确认按钮的 <c>ThemeTypeVariation</c> 名称。</summary>
    public string? ConfirmButtonThemeTypeVariation
    {
        get; init;
    }

    /// <summary>获取或设置冲突取消按钮的 <c>ThemeTypeVariation</c> 名称。</summary>
    public string? CancelButtonThemeTypeVariation
    {
        get; init;
    }

    /// <summary>获取或设置绑定按钮最小尺寸；为空时保持默认宽度 <c>(160, 0)</c>。</summary>
    public Vector2? BindingButtonMinSize
    {
        get; init;
    }

    /// <summary>获取或设置重置按钮最小尺寸；为空时由主题内容自动决定。</summary>
    public Vector2? ResetButtonMinSize
    {
        get; init;
    }

    /// <summary>获取或设置动作标题标签的稳定节点名称（便于主题调试或自动化定位）。</summary>
    public string? ActionLabelName
    {
        get; init;
    }

    /// <summary>获取或设置绑定按钮的稳定节点名称。</summary>
    public string? BindingButtonName
    {
        get; init;
    }

    /// <summary>获取或设置重置按钮的稳定节点名称。</summary>
    public string? ResetButtonName
    {
        get; init;
    }

    /// <summary>获取或设置在子控件创建完成后执行的强类型自定义样式委托，避免通过下标访问子节点。</summary>
    public Action<GodotRebindRowElements>? StyleRow
    {
        get; init;
    }
}
