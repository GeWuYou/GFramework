// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Godot.Typography;

namespace GFramework.Godot.UI;

/// <summary>
///     三角色字体变体工厂：仅接受 <see cref="FontFile" /> 作为基础字体，
///     在编译期杜绝 Godot 4 中嵌套 <see cref="FontVariation" /> 导致 OpenType <c>wght</c> 轴重置为 <c>400</c> 的缺陷。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Allocates live Godot FontVariation native resources.")]
public static class FontRoleFactory
{
    /// <summary>基于单个 <see cref="FontFile" /> 创建单层 <see cref="FontVariation" /> 角色字体。</summary>
    /// <param name="baseFont">底层物理字体文件（严禁传入 <see cref="FontVariation" />）。</param>
    /// <param name="weight">OpenType <c>wght</c> 字重（默认 <c>400f</c>）。</param>
    /// <param name="tabularNumerals">是否启用 OpenType <c>tnum=1</c> 等宽数字。</param>
    /// <param name="fallbacks">可选回退字体链。</param>
    /// <returns>配置完成的单层 <see cref="FontVariation" />。</returns>
    public static FontVariation CreateRole(
        FontFile baseFont,
        float weight = GodotCjkFontAtlasManager.DefaultFontWeight,
        bool tabularNumerals = false,
        IReadOnlyList<Font>? fallbacks = null)
    {
        ArgumentNullException.ThrowIfNull(baseFont);
        return GodotCjkFontAtlasManager.CreateOpenTypeVariation(baseFont, weight, tabularNumerals, fallbacks);
    }

    /// <summary>创建标题/展示角色字体（默认字重 <c>700</c>）。</summary>
    /// <param name="baseFont">底层物理字体文件。</param>
    /// <param name="weight">OpenType 字重（默认 <c>700f</c>）。</param>
    /// <param name="fallbacks">可选回退字体链。</param>
    /// <returns>标题角色 <see cref="FontVariation" />。</returns>
    public static FontVariation CreateDisplayRole(
        FontFile baseFont,
        float weight = 700f,
        IReadOnlyList<Font>? fallbacks = null) =>
        CreateRole(baseFont, weight, tabularNumerals: false, fallbacks);

    /// <summary>创建 HUD 计数/计时器等宽数字角色字体（强制开启 <c>tnum=1</c> 防止数字跳动）。</summary>
    /// <param name="baseFont">底层物理字体文件。</param>
    /// <param name="weight">OpenType 字重（默认 <c>500f</c>）。</param>
    /// <param name="fallbacks">可选回退字体链。</param>
    /// <returns>等宽数字角色 <see cref="FontVariation" />。</returns>
    public static FontVariation CreateTabularRole(
        FontFile baseFont,
        float weight = 500f,
        IReadOnlyList<Font>? fallbacks = null) =>
        CreateRole(baseFont, weight, tabularNumerals: true, fallbacks);

    /// <summary>创建正文/说明/对话角色字体（默认字重 <c>400</c>）。</summary>
    /// <param name="baseFont">底层物理字体文件。</param>
    /// <param name="weight">OpenType 字重（默认 <c>400f</c>）。</param>
    /// <param name="fallbacks">可选回退字体链。</param>
    /// <returns>正文角色 <see cref="FontVariation" />。</returns>
    public static FontVariation CreateBodyRole(
        FontFile baseFont,
        float weight = GodotCjkFontAtlasManager.DefaultFontWeight,
        IReadOnlyList<Font>? fallbacks = null) =>
        CreateRole(baseFont, weight, tabularNumerals: false, fallbacks);
}
