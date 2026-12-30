// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Common.Localization;

/// <summary>
///     标识语言对应的主要书写文字体系，用于驱动字体回退链、行距与断行排版策略。
/// </summary>
public enum LocaleScriptFamily
{
    /// <summary>拉丁字母体系（英语、法语、德语、西班牙语、葡萄牙语、意大利语、波兰语、土耳其语等）。</summary>
    Latin = 0,

    /// <summary>简体中文汉字体系（<c>zh-Hans</c> / <c>zh-CN</c> / <c>zh-SG</c>）。</summary>
    SimplifiedChinese = 1,

    /// <summary>繁体中文汉字体系（<c>zh-Hant</c> / <c>zh-TW</c> / <c>zh-HK</c> / <c>zh-MO</c>）。</summary>
    TraditionalChinese = 2,

    /// <summary>日文体系（<c>ja</c> / <c>ja-JP</c>）。</summary>
    Japanese = 3,

    /// <summary>韩文谚文体系（<c>ko</c> / <c>ko-KR</c>）。</summary>
    Korean = 4,

    /// <summary>西里尔字母体系（<c>ru</c> / <c>uk</c> / <c>bg</c> 等）。</summary>
    Cyrillic = 5,
}
