// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Host;

/// <summary>
///     将项目主题与默认字体同步到 Godot 窗口及运行期默认主题（<see cref="ThemeDB" />），
///     避免 <see cref="CanvasLayer" />、<see cref="SubViewport" /> 或脱离主主题树的弹窗回退到引擎内置字体。
/// </summary>
public static class GodotThemeSync
{
    /// <summary>
    ///     将指定主题应用到窗口，并按需同步至 Godot 运行期默认主题回退链。
    /// </summary>
    /// <param name="window">目标宿主窗口。</param>
    /// <param name="theme">项目主题资源。</param>
    /// <param name="syncDefaultThemeFallback">是否同时同步至 <see cref="ThemeDB" /> 默认主题与回退字体。</param>
    /// <returns>当同步了默认主题回退字体时返回 <see langword="true" />；未启用同步或主题缺少默认字体时返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="window" /> 或 <paramref name="theme" /> 为 <see langword="null" /> 时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Window and ThemeDB native runtime.")]
    public static bool ApplyWindowTheme(Window window, Theme theme, bool syncDefaultThemeFallback = true)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(theme);

        window.Theme = theme;
        return syncDefaultThemeFallback && ApplyDefaultThemeFallback(theme);
    }

    /// <summary>
    ///     将项目主题合并至 <see cref="ThemeDB.GetDefaultTheme" />，并将未覆写的默认字体槽位统一补齐为项目默认字体。
    /// </summary>
    /// <param name="theme">源项目主题资源。</param>
    /// <returns>主题包含有效 <see cref="Theme.DefaultFont" /> 并完成同步时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="theme" /> 为 <see langword="null" /> 时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot ThemeDB native runtime.")]
    public static bool ApplyDefaultThemeFallback(Theme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return ApplyDefaultThemeFallbackCore(new GodotThemeDbFallbackBackend(theme));
    }

    /// <summary>
    ///     执行主题回退同步核心流程（纯托管实现，供单元测试直接验证）。
    /// </summary>
    /// <param name="backend">默认主题回退后端。</param>
    /// <returns>成功同步默认字体时返回 <see langword="true" />；源主题缺少默认字体时返回 <see langword="false" />。</returns>
    internal static bool ApplyDefaultThemeFallbackCore(IGodotThemeFallbackBackend backend)
    {
        ArgumentNullException.ThrowIfNull(backend);
        if (!backend.HasProjectDefaultFont)
        {
            return false;
        }

        backend.ApplyFallbackFontAndMerge();
        foreach (var typeName in backend.GetDefaultThemeFontTypes())
        {
            foreach (var fontName in backend.GetDefaultThemeFontNames(typeName))
            {
                if (!backend.ProjectThemeHasFont(fontName, typeName))
                {
                    backend.SetDefaultThemeFont(fontName, typeName);
                }
            }
        }

        return true;
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot ThemeDB native runtime.")]
    private sealed class GodotThemeDbFallbackBackend(Theme theme) : IGodotThemeFallbackBackend
    {
        private readonly Theme _theme = theme;
        private readonly Font? _projectFont = theme.DefaultFont;
        private Theme? _defaultTheme;

        public bool HasProjectDefaultFont => _projectFont is not null;

        public void ApplyFallbackFontAndMerge()
        {
            if (_projectFont is null)
            {
                return;
            }

            ThemeDB.FallbackFont = _projectFont;
            var defaultTheme = ThemeDB.GetDefaultTheme();
            defaultTheme.MergeWith(_theme);
            defaultTheme.DefaultFont = _projectFont;
            _defaultTheme = defaultTheme;
        }

        public IEnumerable<string> GetDefaultThemeFontTypes()
        {
            return _defaultTheme is null ? [] : _defaultTheme.GetFontTypeList();
        }

        public IEnumerable<string> GetDefaultThemeFontNames(string typeName)
        {
            return _defaultTheme is null ? [] : _defaultTheme.GetFontList(typeName);
        }

        public bool ProjectThemeHasFont(string fontName, string typeName)
        {
            return _theme.HasFont(fontName, typeName);
        }

        public void SetDefaultThemeFont(string fontName, string typeName)
        {
            if (_defaultTheme is not null && _projectFont is not null)
            {
                _defaultTheme.SetFont(fontName, typeName, _projectFont);
            }
        }
    }
}
