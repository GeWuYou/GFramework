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

    /// <summary>获取或设置整行根容器的强类型 <see cref="StringName" /> 主题变体（优先于 <see cref="ThemeTypeVariation" />；设置后跳过内联间距覆写）。</summary>
    public StringName? ThemeTypeVariationName
    {
        get; init;
    }

    /// <summary>获取或设置动作标题标签的强类型 <see cref="StringName" /> 主题变体（优先于 <see cref="ActionLabelThemeTypeVariation" />）。</summary>
    public StringName? ActionLabelThemeTypeVariationName
    {
        get; init;
    }

    /// <summary>获取或设置绑定按钮的强类型 <see cref="StringName" /> 主题变体（优先于 <see cref="BindingButtonThemeTypeVariation" />）。</summary>
    public StringName? BindingButtonThemeTypeVariationName
    {
        get; init;
    }

    /// <summary>获取或设置按键监听态下绑定按钮临时切换的强类型 <see cref="StringName" /> 主题变体（优先于 <see cref="ListeningThemeTypeVariation" />）。</summary>
    public StringName? ListeningThemeTypeVariationName
    {
        get; init;
    }

    /// <summary>获取或设置主行水平容器的强类型 <see cref="StringName" /> 主题变体（优先于 <see cref="MainRowThemeTypeVariation" />；设置后跳过内联间距覆写）。</summary>
    public StringName? MainRowThemeTypeVariationName
    {
        get; init;
    }

    /// <summary>获取或设置冲突确认栏水平容器的强类型 <see cref="StringName" /> 主题变体（优先于 <see cref="ConflictBarThemeTypeVariation" />；设置后跳过内联间距覆写）。</summary>
    public StringName? ConflictBarThemeTypeVariationName
    {
        get; init;
    }

    /// <summary>获取或设置重置按钮的强类型 <see cref="StringName" /> 主题变体（优先于 <see cref="ResetButtonThemeTypeVariation" />）。</summary>
    public StringName? ResetButtonThemeTypeVariationName
    {
        get; init;
    }

    /// <summary>获取或设置冲突提示标签的强类型 <see cref="StringName" /> 主题变体（优先于 <see cref="ConflictLabelThemeTypeVariation" />）。</summary>
    public StringName? ConflictLabelThemeTypeVariationName
    {
        get; init;
    }

    /// <summary>获取或设置冲突确认按钮的强类型 <see cref="StringName" /> 主题变体（优先于 <see cref="ConfirmButtonThemeTypeVariation" />）。</summary>
    public StringName? ConfirmButtonThemeTypeVariationName
    {
        get; init;
    }

    /// <summary>获取或设置冲突取消按钮的强类型 <see cref="StringName" /> 主题变体（优先于 <see cref="CancelButtonThemeTypeVariation" />）。</summary>
    public StringName? CancelButtonThemeTypeVariationName
    {
        get; init;
    }

    /// <summary>
    ///     使用强类型 <see cref="StringName" />（如源生成的 <c>ThemeVariations.*</c>）派生新的改键行选项副本，避免手动 <c>.ToString()</c> 转换。
    /// </summary>
    /// <param name="root">可选根容器主题变体。</param>
    /// <param name="actionLabel">可选动作标题标签主题变体。</param>
    /// <param name="bindingButton">可选绑定按钮主题变体。</param>
    /// <param name="listening">可选监听态绑定按钮主题变体。</param>
    /// <param name="mainRow">可选主行水平容器主题变体。</param>
    /// <param name="conflictBar">可选冲突栏水平容器主题变体。</param>
    /// <param name="resetButton">可选重置按钮主题变体。</param>
    /// <param name="conflictLabel">可选冲突提示标签主题变体。</param>
    /// <param name="confirmButton">可选冲突确认按钮主题变体。</param>
    /// <param name="cancelButton">可选冲突取消按钮主题变体。</param>
    /// <returns>合并了指定 <see cref="StringName" /> 主题变体的新选项实例。</returns>
    public GodotRebindRowOptions WithThemeVariations(
        StringName? root = null,
        StringName? actionLabel = null,
        StringName? bindingButton = null,
        StringName? listening = null,
        StringName? mainRow = null,
        StringName? conflictBar = null,
        StringName? resetButton = null,
        StringName? conflictLabel = null,
        StringName? confirmButton = null,
        StringName? cancelButton = null) =>
        this with
        {
            ThemeTypeVariationName = root ?? ThemeTypeVariationName,
            ActionLabelThemeTypeVariationName = actionLabel ?? ActionLabelThemeTypeVariationName,
            BindingButtonThemeTypeVariationName = bindingButton ?? BindingButtonThemeTypeVariationName,
            ListeningThemeTypeVariationName = listening ?? ListeningThemeTypeVariationName,
            MainRowThemeTypeVariationName = mainRow ?? MainRowThemeTypeVariationName,
            ConflictBarThemeTypeVariationName = conflictBar ?? ConflictBarThemeTypeVariationName,
            ResetButtonThemeTypeVariationName = resetButton ?? ResetButtonThemeTypeVariationName,
            ConflictLabelThemeTypeVariationName = conflictLabel ?? ConflictLabelThemeTypeVariationName,
            ConfirmButtonThemeTypeVariationName = confirmButton ?? ConfirmButtonThemeTypeVariationName,
            CancelButtonThemeTypeVariationName = cancelButton ?? CancelButtonThemeTypeVariationName,
        };
}
