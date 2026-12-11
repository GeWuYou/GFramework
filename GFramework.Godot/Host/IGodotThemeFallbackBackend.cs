// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Host;

/// <summary>
///     抽象 <see cref="GodotThemeSync" /> 对 Godot 默认主题与回退字体的最小写入操作，
///     以便在无原生引擎环境下验证主题合并与选择性字体补齐语义。
/// </summary>
internal interface IGodotThemeFallbackBackend
{
    /// <summary>
    ///     获取一个值，指示源主题是否声明了非空默认字体。
    /// </summary>
    bool HasProjectDefaultFont
    {
        get;
    }

    /// <summary>
    ///     将项目默认字体写入全局回退字体并将源主题合并至默认主题。
    /// </summary>
    void ApplyFallbackFontAndMerge();

    /// <summary>
    ///     列举默认主题中已注册字体条目的控件类型名称。
    /// </summary>
    /// <returns>控件类型名称序列。</returns>
    IEnumerable<string> GetDefaultThemeFontTypes();

    /// <summary>
    ///     列举默认主题在指定控件类型下声明的全部字体项名称。
    /// </summary>
    /// <param name="typeName">控件类型名称。</param>
    /// <returns>字体项名称序列。</returns>
    IEnumerable<string> GetDefaultThemeFontNames(string typeName);

    /// <summary>
    ///     判断源项目主题是否已为指定控件类型与字体项声明显式字体覆写。
    /// </summary>
    /// <param name="fontName">字体项名称。</param>
    /// <param name="typeName">控件类型名称。</param>
    /// <returns>源主题存在显式字体覆写时返回 <see langword="true" />。</returns>
    bool ProjectThemeHasFont(string fontName, string typeName);

    /// <summary>
    ///     将项目默认字体写入默认主题中尚未被源主题覆写的指定字体槽位。
    /// </summary>
    /// <param name="fontName">字体项名称。</param>
    /// <param name="typeName">控件类型名称。</param>
    void SetDefaultThemeFont(string fontName, string typeName);
}
