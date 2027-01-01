// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     原生 Godot <see cref="Control" /> 的轻量组合扩展方法，保持原生控件互操作并减少命令式样板语句数。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control node hierarchy and layout properties.")]
public static class UiControlExtensions
{
    /// <summary>将控件挂载到指定父节点并返回自身，便于单行组合声明。</summary>
    /// <typeparam name="TControl">目标控件类型。</typeparam>
    /// <param name="control">待挂载控件。</param>
    /// <param name="parent">目标父节点。</param>
    /// <returns>原控件实例。</returns>
    public static TControl AddTo<TControl>(this TControl control, Node parent)
        where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(parent);
        parent.AddChild(control);
        return control;
    }

    /// <summary>设置控件节点名称并返回自身。</summary>
    /// <typeparam name="TControl">目标控件类型。</typeparam>
    /// <param name="control">目标控件。</param>
    /// <param name="name">节点名称。</param>
    /// <returns>原控件实例。</returns>
    public static TControl WithName<TControl>(this TControl control, string name)
        where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        control.Name = name;
        return control;
    }

    /// <summary>设置控件主题变体（<c>ThemeTypeVariation</c>）并返回自身。</summary>
    /// <typeparam name="TControl">目标控件类型。</typeparam>
    /// <param name="control">目标控件。</param>
    /// <param name="variation">强类型主题变体名称。</param>
    /// <returns>原控件实例。</returns>
    public static TControl WithVariation<TControl>(this TControl control, StringName? variation)
        where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(control);
        if (variation is not null && !variation.IsEmpty)
        {
            control.ThemeTypeVariation = variation;
        }

        return control;
    }

    /// <summary>设置控件最小逻辑尺寸并返回自身。</summary>
    /// <typeparam name="TControl">目标控件类型。</typeparam>
    /// <param name="control">目标控件。</param>
    /// <param name="minSize">最小逻辑尺寸。</param>
    /// <returns>原控件实例。</returns>
    public static TControl WithMinSize<TControl>(this TControl control, Vector2 minSize)
        where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(control);
        control.CustomMinimumSize = GodotControlAnchors.SanitizeSize(minSize);
        return control;
    }

    /// <summary>设置控件最小逻辑宽高并返回自身。</summary>
    /// <typeparam name="TControl">目标控件类型。</typeparam>
    /// <param name="control">目标控件。</param>
    /// <param name="width">最小宽度（像素）。</param>
    /// <param name="height">最小高度（像素）。</param>
    /// <returns>原控件实例。</returns>
    public static TControl WithMinSize<TControl>(this TControl control, float width, float height = 0f)
        where TControl : Control =>
        control.WithMinSize(new Vector2(width, height));

    /// <summary>设置控件悬停提示文案并返回自身。</summary>
    /// <typeparam name="TControl">目标控件类型。</typeparam>
    /// <param name="control">目标控件。</param>
    /// <param name="tooltip">悬停提示文本。</param>
    /// <returns>原控件实例。</returns>
    public static TControl WithTooltip<TControl>(this TControl control, string? tooltip)
        where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(control);
        control.TooltipText = tooltip ?? string.Empty;
        return control;
    }

    /// <summary>设置控件鼠标事件过滤策略并返回自身。</summary>
    /// <typeparam name="TControl">目标控件类型。</typeparam>
    /// <param name="control">目标控件。</param>
    /// <param name="filter">鼠标事件过滤模式。</param>
    /// <returns>原控件实例。</returns>
    public static TControl WithMouseFilter<TControl>(this TControl control, Control.MouseFilterEnum filter)
        where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(control);
        control.MouseFilter = filter;
        return control;
    }
}
