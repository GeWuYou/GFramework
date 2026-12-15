// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Localization;

/// <summary>
///     抽象 <see cref="GodotLocalizationService" /> 依赖的最小翻译服务后端，
///     以便在无原生 Godot 引擎的单元测试中验证语言切换、单复数解析、格式化与缺失键回退逻辑。
/// </summary>
public interface IGodotTranslationBackend
{
    /// <summary>
    ///     获取底层翻译服务器当前生效的 locale 标识。
    /// </summary>
    /// <returns>当前 locale 标识。</returns>
    string GetLocale();

    /// <summary>
    ///     设置底层翻译服务器的活动 locale 标识。
    /// </summary>
    /// <param name="locale">目标 locale 标识。</param>
    void SetLocale(string locale);

    /// <summary>
    ///     根据本地化键查询当前语言对应的翻译文本模板。
    /// </summary>
    /// <param name="key">本地化键。</param>
    /// <returns>翻译后的文本；未命中时通常返回原键。</returns>
    string Translate(string key);

    /// <summary>
    ///     根据单数键、复数键与数量查询底层翻译服务器的单复数翻译文本模板。
    /// </summary>
    /// <param name="singularKey">单数本地化键。</param>
    /// <param name="pluralKey">复数本地化键。</param>
    /// <param name="count">用于复数规则计算的数量值。</param>
    /// <returns>翻译后的文本；若底层未注册复数条目则通常返回原键。</returns>
    string TranslatePlural(string singularKey, string pluralKey, int count);
}
