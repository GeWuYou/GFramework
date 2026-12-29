// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     从 Godot <see cref="Theme" /> 资源（如 <c>.tres</c> 主题文件）或可测试的抽象数据源安全读取强类型设计令牌的读取器。
/// </summary>
public sealed class GodotThemeTokenReader
{
    private readonly IThemeTokenSource _source;
    private readonly string _defaultThemeType;

    /// <summary>使用 Godot <see cref="Theme" /> 资源与默认令牌类型段名称初始化读取器。</summary>
    /// <param name="theme">Godot 主题资源。</param>
    /// <param name="defaultThemeType">主题中存放自定义令牌的类型段名称（默认 <c>"ThemeTokens"</c>）。</param>
    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Theme native resource.")]
    public GodotThemeTokenReader(Theme theme, string defaultThemeType = "ThemeTokens")
        : this(new GodotThemeSource(theme ?? throw new ArgumentNullException(nameof(theme))), defaultThemeType)
    {
    }

    /// <summary>使用可替换令牌数据源初始化读取器（用于无引擎单元测试）。</summary>
    /// <param name="source">令牌数据源实现。</param>
    /// <param name="defaultThemeType">默认类型段名称。</param>
    internal GodotThemeTokenReader(IThemeTokenSource source, string defaultThemeType = "ThemeTokens")
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _defaultThemeType = string.IsNullOrWhiteSpace(defaultThemeType) ? "ThemeTokens" : defaultThemeType;
    }

    /// <summary>获取主题的默认字号（未设置或小于等于 0 时返回 <c>0</c>）。</summary>
    public int DefaultFontSize => _source.DefaultFontSize;

    /// <summary>尝试读取指定名称的颜色令牌。</summary>
    /// <param name="name">令牌键名。</param>
    /// <param name="value">命中时输出颜色值。</param>
    /// <param name="themeType">可选主题类型段名称；为空时使用构造期默认段名。</param>
    /// <returns>命中有效令牌返回 <see langword="true" />。</returns>
    public bool TryGetColor(string name, out Color value, string? themeType = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            value = default;
            return false;
        }

        return _source.TryGetColor(name, ResolveThemeType(themeType), out value);
    }

    /// <summary>读取指定名称的颜色令牌，缺失时返回 <paramref name="fallback" />。</summary>
    /// <param name="name">令牌键名。</param>
    /// <param name="fallback">未命中时的回退颜色。</param>
    /// <param name="themeType">可选主题类型段名称。</param>
    /// <returns>解析到的颜色或回退值。</returns>
    public Color GetColor(string name, Color fallback, string? themeType = null) =>
        TryGetColor(name, out var value, themeType) ? value : fallback;

    /// <summary>尝试读取指定名称的整型常量令牌。</summary>
    /// <param name="name">令牌键名。</param>
    /// <param name="value">命中时输出整型值。</param>
    /// <param name="themeType">可选主题类型段名称。</param>
    /// <returns>命中有效令牌返回 <see langword="true" />。</returns>
    public bool TryGetConstant(string name, out int value, string? themeType = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            value = 0;
            return false;
        }

        return _source.TryGetConstant(name, ResolveThemeType(themeType), out value);
    }

    /// <summary>读取指定名称的整型常量令牌，缺失时返回 <paramref name="fallback" />。</summary>
    /// <param name="name">令牌键名。</param>
    /// <param name="fallback">未命中时的回退整数。</param>
    /// <param name="themeType">可选主题类型段名称。</param>
    /// <returns>解析到的常量或回退值。</returns>
    public int GetConstant(string name, int fallback, string? themeType = null) =>
        TryGetConstant(name, out var value, themeType) ? value : fallback;

    /// <summary>尝试读取指定名称的字号令牌。</summary>
    /// <param name="name">令牌键名。</param>
    /// <param name="value">命中时输出字号（像素）。</param>
    /// <param name="themeType">可选主题类型段名称。</param>
    /// <returns>命中且大于 0 时返回 <see langword="true" />。</returns>
    public bool TryGetFontSize(string name, out int value, string? themeType = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            value = 0;
            return false;
        }

        if (_source.TryGetFontSize(name, ResolveThemeType(themeType), out value) && value > 0)
        {
            return true;
        }

        value = 0;
        return false;
    }

    /// <summary>读取指定名称的字号令牌，缺失或非正时返回 <paramref name="fallback" />。</summary>
    /// <param name="name">令牌键名。</param>
    /// <param name="fallback">未命中时的回退字号。</param>
    /// <param name="themeType">可选主题类型段名称。</param>
    /// <returns>解析到的字号或回退值。</returns>
    public int GetFontSize(string name, int fallback, string? themeType = null) =>
        TryGetFontSize(name, out var value, themeType) ? value : fallback;

    /// <summary>读取指定名称的样式盒令牌；不存在时返回 <see langword="null" />。</summary>
    /// <param name="name">样式盒键名。</param>
    /// <param name="themeType">可选主题类型段名称。</param>
    /// <returns>命中的 <see cref="StyleBox" /> 或 <see langword="null" />。</returns>
    public StyleBox? GetStylebox(string name, string? themeType = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        return _source.GetStylebox(name, ResolveThemeType(themeType));
    }

    /// <summary>读取指定名称的字体令牌；不存在时返回 <see langword="null" />。</summary>
    /// <param name="name">字体键名。</param>
    /// <param name="themeType">可选主题类型段名称。</param>
    /// <returns>命中的 <see cref="Font" /> 或 <see langword="null" />。</returns>
    public Font? GetFont(string name, string? themeType = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        return _source.GetFont(name, ResolveThemeType(themeType));
    }

    private string ResolveThemeType(string? themeType) =>
        string.IsNullOrWhiteSpace(themeType) ? _defaultThemeType : themeType;

    /// <summary>抽象主题令牌数据源，隔离原生 <see cref="Theme" /> 以便纯托管单元测试。</summary>
    internal interface IThemeTokenSource
    {
        /// <summary>获取主题默认字号。</summary>
        int DefaultFontSize
        {
            get;
        }

        /// <summary>尝试按名称与类型段查询颜色。</summary>
        bool TryGetColor(string name, string themeType, out Color value);

        /// <summary>尝试按名称与类型段查询常量。</summary>
        bool TryGetConstant(string name, string themeType, out int value);

        /// <summary>尝试按名称与类型段查询字号。</summary>
        bool TryGetFontSize(string name, string themeType, out int value);

        /// <summary>按名称与类型段查询样式盒。</summary>
        StyleBox? GetStylebox(string name, string themeType);

        /// <summary>按名称与类型段查询字体。</summary>
        Font? GetFont(string name, string themeType);
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Theme native resource.")]
    private sealed class GodotThemeSource(Theme theme) : IThemeTokenSource
    {
        public int DefaultFontSize => theme.DefaultFontSize;

        public bool TryGetColor(string name, string themeType, out Color value)
        {
            var key = new StringName(name);
            var type = new StringName(themeType);
            if (!theme.HasColor(key, type))
            {
                value = default;
                return false;
            }

            value = theme.GetColor(key, type);
            return true;
        }

        public bool TryGetConstant(string name, string themeType, out int value)
        {
            var key = new StringName(name);
            var type = new StringName(themeType);
            if (!theme.HasConstant(key, type))
            {
                value = 0;
                return false;
            }

            value = theme.GetConstant(key, type);
            return true;
        }

        public bool TryGetFontSize(string name, string themeType, out int value)
        {
            var key = new StringName(name);
            var type = new StringName(themeType);
            if (!theme.HasFontSize(key, type))
            {
                value = 0;
                return false;
            }

            value = theme.GetFontSize(key, type);
            return true;
        }

        public StyleBox? GetStylebox(string name, string themeType)
        {
            var key = new StringName(name);
            var type = new StringName(themeType);
            return theme.HasStylebox(key, type) ? theme.GetStylebox(key, type) : null;
        }

        public Font? GetFont(string name, string themeType)
        {
            var key = new StringName(name);
            var type = new StringName(themeType);
            return theme.HasFont(key, type) ? theme.GetFont(key, type) : null;
        }
    }
}
