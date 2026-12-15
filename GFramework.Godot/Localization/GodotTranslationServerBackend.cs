// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Localization;

/// <summary>
///     基于 Godot 原生 <see cref="TranslationServer" /> 的默认翻译后端实现。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot TranslationServer native runtime.")]
public sealed class GodotTranslationServerBackend : IGodotTranslationBackend
{
    /// <summary>
    ///     获取无状态的默认单例实例。
    /// </summary>
    public static GodotTranslationServerBackend Instance { get; } = new();

    private GodotTranslationServerBackend()
    {
    }

    /// <inheritdoc />
    public string GetLocale() => TranslationServer.GetLocale();

    /// <inheritdoc />
    public void SetLocale(string locale) => TranslationServer.SetLocale(locale);

    /// <inheritdoc />
    public string Translate(string key) => TranslationServer.Translate(key);

    /// <inheritdoc />
    public string TranslatePlural(string singularKey, string pluralKey, int count) =>
        TranslationServer.TranslatePlural(singularKey, pluralKey, count);
}
