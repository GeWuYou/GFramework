// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.IO;
using System.Text;

namespace GFramework.Godot.Typography;

/// <summary>
///     CJK 字体图集与 OpenType 变体管理工具：
///     提供 <c>1.0</c> / <c>1.5</c> / <c>2.0</c> 量化超采样（避免连续缩放抖动导致 FreeType 字形图集反复重建）、
///     基于 <c>.po</c> 翻译文件与自定义文本的时间分片 / 空闲帧字形预热队列、
///     世界空间与 UI 空间相互隔离的 <see cref="FontFile" /> 克隆辅助，以及 OpenType <c>wght</c>（字重）与 <c>tnum</c>（等宽数字）变体辅助。
/// </summary>
/// <remarks>
///     初始化 CJK 字体图集预热管理器。
/// </remarks>
/// <param name="defaultGlyphsPerSlice">单次时间分片默认预热字形预算（最小为 <c>1</c>，默认 <c>32</c>）。</param>
/// <param name="prewarmSink">可选的纯托管预热回调（参数依次为本批字形字符串与像素字号），供单元测试或自定义渲染后端使用。</param>
public sealed class GodotCjkFontAtlasManager(int defaultGlyphsPerSlice = 32, Action<string, int>? prewarmSink = null)
{
    /// <summary>OpenType 字重可变轴（<c>"wght"</c>）的 4 字节整型标签。</summary>
    public const int WeightAxisTag = 0x77676874;

    /// <summary>OpenType 等宽数字特性（<c>"tnum"</c>）的 4 字节整型标签。</summary>
    public const int TabularNumeralsFeatureTag = 0x746E756D;

    /// <summary>OpenType <c>wght</c> 轴最小合法值。</summary>
    public const float MinFontWeight = 1f;

    /// <summary>OpenType <c>wght</c> 轴最大合法值。</summary>
    public const float MaxFontWeight = 1000f;

    /// <summary>OpenType <c>wght</c> 轴常规默认字重（Regular = 400）。</summary>
    public const float DefaultFontWeight = 400f;

    private readonly Queue<GlyphPrewarmItem> _pending = [];
    private readonly HashSet<GlyphCacheKey> _scheduledOrPrewarmed = [];
    private readonly Action<string, int>? _managedPrewarmSink = prewarmSink;
    private int _defaultGlyphsPerSlice = Math.Max(1, defaultGlyphsPerSlice);

    /// <summary>获取或设置单次时间分片默认预热字形预算（自动钳制为不小于 <c>1</c>）。</summary>
    public int DefaultGlyphsPerSlice
    {
        get => _defaultGlyphsPerSlice;
        set => _defaultGlyphsPerSlice = Math.Max(1, value);
    }

    /// <summary>获取当前仍在队列中等待分片预热的字形总数。</summary>
    public int PendingGlyphCount => _pending.Count;

    /// <summary>获取自创建或上次 <see cref="Reset" /> 以来已完成预热的字形总数。</summary>
    public int PrewarmedGlyphCount
    {
        get;
        private set;
    }

    /// <summary>获取当前预热队列是否已全部排空。</summary>
    public bool IsIdle => _pending.Count == 0;

    /// <summary>
    ///     将连续超采样倍率量化至固定档位 <c>{ 1.0, 1.5, 2.0 }</c>，防止缩放动画或非整数 DPI 持续击穿 CJK 字形图集缓存。
    /// </summary>
    /// <param name="rawOversampling">原始超采样倍率。</param>
    /// <returns>量化后的超采样倍率（<c>1.0f</c>、<c>1.5f</c> 或 <c>2.0f</c>）。</returns>
    public static float QuantizeOversampling(float rawOversampling)
    {
        if (!float.IsFinite(rawOversampling) || rawOversampling < 1.25f)
        {
            return 1.0f;
        }

        return rawOversampling < 1.75f ? 1.5f : 2.0f;
    }

    /// <summary>
    ///     将连续双精度超采样倍率量化至固定档位 <c>{ 1.0, 1.5, 2.0 }</c>。
    /// </summary>
    /// <param name="rawOversampling">原始双精度超采样倍率。</param>
    /// <returns>量化后的双精度超采样倍率。</returns>
    public static double QuantizeOversampling(double rawOversampling)
    {
        if (!double.IsFinite(rawOversampling) || rawOversampling < 1.25d)
        {
            return 1.0d;
        }

        return rawOversampling < 1.75d ? 1.5d : 2.0d;
    }

    /// <summary>
    ///     将 4 字符 ASCII OpenType 标签（如 <c>"wght"</c>、<c>"tnum"</c>）编码为 32 位大端整型标签。
    /// </summary>
    /// <param name="tag">长度必须为 4 的可打印 ASCII 标签字符串。</param>
    /// <returns>对应的 32 位 OpenType 整型标签。</returns>
    /// <exception cref="ArgumentException">标签长度不是 4 或包含非 ASCII 字符时抛出。</exception>
    public static int EncodeOpenTypeTag(string tag)
    {
        ArgumentException.ThrowIfNullOrEmpty(tag);
        if (tag.Length != 4)
        {
            throw new ArgumentException("OpenType tag must be exactly 4 ASCII characters.", nameof(tag));
        }

        for (var i = 0; i < 4; i++)
        {
            if (tag[i] < 0x20 || tag[i] > 0x7E)
            {
                throw new ArgumentException("OpenType tag must contain printable ASCII characters only.", nameof(tag));
            }
        }

        return (tag[0] << 24) | (tag[1] << 16) | (tag[2] << 8) | tag[3];
    }

    /// <summary>将 OpenType <c>wght</c> 字重值归一化到合法区间 <c>[1, 1000]</c>（非有限值回退为 <c>400</c>）。</summary>
    /// <param name="weight">输入字重值。</param>
    /// <returns>钳制后的合法字重值。</returns>
    public static float NormalizeWeight(float weight) =>
        float.IsFinite(weight) ? Math.Clamp(weight, MinFontWeight, MaxFontWeight) : DefaultFontWeight;

    /// <summary>
    ///     判断给定 Unicode 标量值是否落入常见 CJK（中日韩统一表意文字、假名、谚文与全角/CJK 标点）区间。
    /// </summary>
    /// <param name="rune">Unicode 标量值。</param>
    /// <returns>属于 CJK 区间时返回 <see langword="true" />。</returns>
    public static bool IsCjkRune(Rune rune)
    {
        var v = rune.Value;
        return (v >= 0x3000 && v <= 0x30FF) ||   // CJK Symbols, Hiragana, Katakana
               (v >= 0x3100 && v <= 0x31FF) ||   // Bopomofo, Hangul Compat, Katakana Ext
               (v >= 0x3400 && v <= 0x4DBF) ||   // CJK Unified Ideographs Extension A
               (v >= 0x4E00 && v <= 0x9FFF) ||   // CJK Unified Ideographs
               (v >= 0xAC00 && v <= 0xD7AF) ||   // Hangul Syllables
               (v >= 0xF900 && v <= 0xFAFF) ||   // CJK Compatibility Ideographs
               (v >= 0xFE30 && v <= 0xFE4F) ||   // CJK Compatibility Forms
               (v >= 0xFF00 && v <= 0xFFEF) ||   // Halfwidth and Fullwidth Forms
               (v >= 0x20000 && v <= 0x2CEAF);   // CJK Unified Ideographs Extensions B-E
    }

    /// <summary>
    ///     从任意文本提取去重后的字形字符串（保持首次出现顺序；默认仅提取非 ASCII 字符，跳过空白与控制字符）。
    /// </summary>
    /// <param name="text">源文本。</param>
    /// <param name="includeAscii">为 <see langword="true" /> 时同时保留可打印 ASCII 字符。</param>
    /// <param name="cjkOnly">为 <see langword="true" /> 时仅保留 <see cref="IsCjkRune" /> 命中的 CJK 字符。</param>
    /// <returns>去重后的字形字符串。</returns>
    public static string ExtractUniqueGlyphs(string? text, bool includeAscii = false, bool cjkOnly = false)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var seen = new HashSet<int>();
        var sb = new StringBuilder();
        foreach (var rune in text.EnumerateRunes())
        {
            if (Rune.IsControl(rune) || Rune.IsWhiteSpace(rune))
            {
                continue;
            }

            if (cjkOnly)
            {
                if (!IsCjkRune(rune))
                {
                    continue;
                }
            }
            else if (!includeAscii && rune.Value < 0x80)
            {
                continue;
            }

            if (seen.Add(rune.Value))
            {
                sb.Append(rune.ToString());
            }
        }

        return sb.ToString();
    }

    /// <summary>
    ///     解析 Gettext <c>.po</c> 翻译文本中的 <c>msgstr</c> 条目（自动跳过头部元数据块与注释并还原转义符），
    ///     提取去重后的字形集合供图集预热。
    /// </summary>
    /// <param name="poContent">Gettext <c>.po</c> 文件完整文本。</param>
    /// <param name="includeAscii">为 <see langword="true" /> 时保留可打印 ASCII 字符；默认仅提取非 ASCII 字形。</param>
    /// <param name="cjkOnly">为 <see langword="true" /> 时仅保留 CJK 区间字形。</param>
    /// <returns>按首次出现顺序去重后的预热字形字符串。</returns>
    public static string ExtractPoGlyphs(string? poContent, bool includeAscii = false, bool cjkOnly = false)
    {
        if (string.IsNullOrWhiteSpace(poContent))
        {
            return string.Empty;
        }

        var translated = new StringBuilder();
        var inMsgId = false;
        var inMsgStr = false;
        var currentMsgId = new StringBuilder();
        var currentMsgStr = new StringBuilder();

        using var reader = new StringReader(poContent);
        while (reader.ReadLine() is { } rawLine)
        {
            ProcessPoLine(rawLine.Trim(), currentMsgId, currentMsgStr, translated, ref inMsgId, ref inMsgStr);
        }

        FlushPoEntry(currentMsgId, currentMsgStr, translated);
        return ExtractUniqueGlyphs(translated.ToString(), includeAscii, cjkOnly);
    }

    private static void ProcessPoLine(
        string line,
        StringBuilder currentMsgId,
        StringBuilder currentMsgStr,
        StringBuilder translated,
        ref bool inMsgId,
        ref bool inMsgStr)
    {
        if (line.Length == 0 || line[0] == '#')
        {
            FlushPoEntry(currentMsgId, currentMsgStr, translated);
            inMsgId = false;
            inMsgStr = false;
            return;
        }

        if (line.StartsWith("msgid_plural", StringComparison.Ordinal))
        {
            inMsgId = false;
            inMsgStr = false;
            return;
        }

        if (line.StartsWith("msgid", StringComparison.Ordinal))
        {
            FlushPoEntry(currentMsgId, currentMsgStr, translated);
            inMsgId = true;
            inMsgStr = false;
            AppendQuotedPoSegment(line, currentMsgId);
            return;
        }

        if (line.StartsWith("msgstr", StringComparison.Ordinal))
        {
            inMsgId = false;
            inMsgStr = true;
            AppendQuotedPoSegment(line, currentMsgStr);
            return;
        }

        if (line[0] == '"')
        {
            if (inMsgId)
            {
                AppendQuotedPoSegment(line, currentMsgId);
            }
            else if (inMsgStr)
            {
                AppendQuotedPoSegment(line, currentMsgStr);
            }
        }
    }

    /// <summary>
    ///     为指定 <see cref="Font" /> 应用量化后的超采样倍率，同时更新 <see cref="FontFile.Oversampling" /> 与底层
    ///     <see cref="TextServer.FontSetOversampling" />。
    /// </summary>
    /// <param name="font">目标 Godot 字体资源。</param>
    /// <param name="rawOversampling">原始超采样倍率。</param>
    /// <param name="textServer">可选指定文本服务器；为空时使用主 <see cref="TextServer" />。</param>
    /// <returns>实际应用的量化超采样倍率（<c>1.0f</c>、<c>1.5f</c> 或 <c>2.0f</c>）。</returns>
    [ExcludeFromCodeCoverage(Justification = "Calls live Godot Font and TextServer native APIs.")]
    public static float ApplyQuantizedOversampling(Font font, float rawOversampling, TextServer? textServer = null)
    {
        ArgumentNullException.ThrowIfNull(font);
        var quantized = QuantizeOversampling(rawOversampling);
        if (!GodotObject.IsInstanceValid(font))
        {
            return quantized;
        }

        if (font is FontFile fontFile)
        {
            fontFile.Oversampling = quantized;
        }

        var server = textServer ?? TextServerManager.GetPrimaryInterface();
        if (server is null)
        {
            return quantized;
        }

        var rids = font.GetRids();
        for (var i = 0; i < rids.Count; i++)
        {
            var rid = rids[i];
            if (rid.IsValid)
            {
                server.FontSetOversampling(rid, quantized);
            }
        }

        return quantized;
    }

    /// <summary>
    ///     直接为单个 <see cref="TextServer" /> 字体 <see cref="Rid" /> 应用量化超采样倍率。
    /// </summary>
    /// <param name="fontRid">字体资源 <see cref="Rid" />。</param>
    /// <param name="rawOversampling">原始超采样倍率。</param>
    /// <param name="textServer">可选指定文本服务器；为空时使用主 <see cref="TextServer" />。</param>
    /// <returns>实际应用的量化双精度超采样倍率。</returns>
    [ExcludeFromCodeCoverage(Justification = "Calls live Godot TextServer.FontSetOversampling.")]
    public static double ApplyQuantizedOversampling(Rid fontRid, double rawOversampling, TextServer? textServer = null)
    {
        var quantized = QuantizeOversampling(rawOversampling);
        if (!fontRid.IsValid)
        {
            return quantized;
        }

        var server = textServer ?? TextServerManager.GetPrimaryInterface();
        server?.FontSetOversampling(fontRid, quantized);
        return quantized;
    }

    /// <summary>
    ///     克隆一份独立隔离的 <see cref="FontFile" /> 实例，避免世界空间与 UI 空间共享同一字体资源导致超采样或 Mipmap 相互覆盖。
    /// </summary>
    /// <param name="source">源 <see cref="FontFile" />。</param>
    /// <param name="oversampling">可选目标超采样倍率（自动量化至 <c>1.0 / 1.5 / 2.0</c>）。</param>
    /// <param name="generateMipmaps">可选是否开启 Mipmap 生成。</param>
    /// <returns>独立的 <see cref="FontFile" /> 副本。</returns>
    [ExcludeFromCodeCoverage(Justification = "Duplicates live Godot FontFile native resource.")]
    public static FontFile CloneIsolatedFontFile(
        FontFile source,
        float? oversampling = null,
        bool? generateMipmaps = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.Duplicate(deep: false) is not FontFile clone)
        {
            throw new InvalidOperationException("Failed to duplicate FontFile resource.");
        }

        if (oversampling.HasValue)
        {
            clone.Oversampling = QuantizeOversampling(oversampling.Value);
        }

        if (generateMipmaps.HasValue)
        {
            clone.GenerateMipmaps = generateMipmaps.Value;
        }

        return clone;
    }

    /// <summary>
    ///     从共享源 <see cref="FontFile" /> 一次性派生彼此隔离的 UI 与世界空间字体副本（UI 默认关闭 Mipmap，世界空间默认开启 Mipmap 并量化超采样）。
    /// </summary>
    /// <param name="source">共享源 <see cref="FontFile" />。</param>
    /// <param name="uiOversampling">UI 字体期望超采样倍率（自动量化）。</param>
    /// <param name="worldOversampling">世界空间字体期望超采样倍率（自动量化）。</param>
    /// <param name="worldGenerateMipmaps">世界空间字体是否开启 Mipmap（默认 <see langword="true" />）。</param>
    /// <returns>包含独立 <c>UiFont</c> 与 <c>WorldFont</c> 副本的元组。</returns>
    [ExcludeFromCodeCoverage(Justification = "Duplicates live Godot FontFile native resources.")]
    public static (FontFile UiFont, FontFile WorldFont) CreateIsolatedUiAndWorldFonts(
        FontFile source,
        float uiOversampling = 1.0f,
        float worldOversampling = 1.5f,
        bool worldGenerateMipmaps = true)
    {
        ArgumentNullException.ThrowIfNull(source);
        var uiFont = CloneIsolatedFontFile(source, uiOversampling, generateMipmaps: false);
        var worldFont = CloneIsolatedFontFile(source, worldOversampling, generateMipmaps: worldGenerateMipmaps);
        return (uiFont, worldFont);
    }

    /// <summary>
    ///     创建一个基于 <paramref name="baseFont" /> 的 <see cref="FontVariation" />，按需配置 OpenType <c>wght</c>（字重）轴、
    ///     <c>tnum</c>（等宽数字）特性及回退字体链。
    /// </summary>
    /// <param name="baseFont">主基础字体。</param>
    /// <param name="weight">可选 OpenType <c>wght</c> 字重（钳制至 <c>[1, 1000]</c>）。</param>
    /// <param name="tabularNumerals">是否启用 OpenType <c>tnum</c> 等宽数字特性（适用于计时器、伤害数字与 HUD 计数）。</param>
    /// <param name="fallbacks">可选回退字体集合。</param>
    /// <returns>配置完成的 <see cref="FontVariation" /> 实例。</returns>
    [ExcludeFromCodeCoverage(Justification = "Instantiates live Godot FontVariation native resource.")]
    public static FontVariation CreateOpenTypeVariation(
        Font baseFont,
        float? weight = null,
        bool tabularNumerals = false,
        IReadOnlyList<Font>? fallbacks = null)
    {
        ArgumentNullException.ThrowIfNull(baseFont);
        var variation = new FontVariation
        {
            BaseFont = baseFont,
        };

        if (fallbacks is { Count: > 0 })
        {
            var array = new global::Godot.Collections.Array<Font>();
            for (var i = 0; i < fallbacks.Count; i++)
            {
                if (fallbacks[i] is { } fallback && GodotObject.IsInstanceValid(fallback))
                {
                    array.Add(fallback);
                }
            }

            variation.Fallbacks = array;
        }

        if (weight.HasValue)
        {
            ApplyWeight(variation, weight.Value);
        }

        if (tabularNumerals)
        {
            ApplyTabularNumerals(variation, enabled: true);
        }

        return variation;
    }

    /// <summary>
    ///     在指定 <see cref="FontVariation" /> 上设置 OpenType <c>wght</c> 可变字重轴并回写字典以触发 Godot 重建字形缓存。
    /// </summary>
    /// <param name="variation">目标字体变体。</param>
    /// <param name="weight">目标字重值（钳制至 <c>[1, 1000]</c>）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot FontVariation.VariationOpentype dictionary.")]
    public static void ApplyWeight(FontVariation variation, float weight)
    {
        ArgumentNullException.ThrowIfNull(variation);
        var normalized = NormalizeWeight(weight);
        var updated = new global::Godot.Collections.Dictionary();
        if (variation.VariationOpentype is { } existing)
        {
            foreach (var key in existing.Keys)
            {
                updated[key] = existing[key];
            }
        }

        updated[WeightAxisTag] = normalized;
        variation.VariationOpentype = updated;
    }

    /// <summary>
    ///     在指定 <see cref="FontVariation" /> 上启用或关闭 OpenType <c>tnum</c>（等宽数字）特性。
    /// </summary>
    /// <param name="variation">目标字体变体。</param>
    /// <param name="enabled">为 <see langword="true" /> 时启用 <c>tnum=1</c>，否则设为 <c>tnum=0</c>。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot FontVariation.OpentypeFeatures dictionary.")]
    public static void ApplyTabularNumerals(FontVariation variation, bool enabled = true)
    {
        ArgumentNullException.ThrowIfNull(variation);
        var updated = new global::Godot.Collections.Dictionary();
        if (variation.OpentypeFeatures is { } existing)
        {
            foreach (var key in existing.Keys)
            {
                updated[key] = existing[key];
            }
        }

        updated[TabularNumeralsFeatureTag] = enabled ? 1 : 0;
        variation.OpentypeFeatures = updated;
    }

    /// <summary>
    ///     将文本中的去重字形加入时间分片预热队列；已入队或已预热的 <c>(font, fontSize, glyph)</c> 组合会自动跳过。
    /// </summary>
    /// <param name="text">包含待预热字形的文本。</param>
    /// <param name="fontSize">目标像素字号（必须大于 0）。</param>
    /// <param name="font">可选目标 Godot 字体资源（纯托管单元测试可传 <see langword="null" />）。</param>
    /// <param name="includeAscii">是否包含可打印 ASCII 字符；默认仅预热非 ASCII 字形。</param>
    /// <param name="cjkOnly">是否仅预热 CJK 区间字符。</param>
    /// <returns>本次新加入队列的字形数量。</returns>
    public int EnqueueGlyphs(
        string? text,
        int fontSize,
        Font? font = null,
        bool includeAscii = false,
        bool cjkOnly = false)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(fontSize, 1);
        var unique = ExtractUniqueGlyphs(text, includeAscii, cjkOnly);
        if (unique.Length == 0)
        {
            return 0;
        }

        var fontIdentity = font is not null ? System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(font) : 0;
        var weakFont = font is not null ? new WeakReference<Font>(font) : null;
        var added = 0;
        foreach (var rune in unique.EnumerateRunes())
        {
            var key = new GlyphCacheKey(fontIdentity, fontSize, rune.Value);
            if (_scheduledOrPrewarmed.Add(key))
            {
                _pending.Enqueue(new GlyphPrewarmItem(weakFont, fontIdentity, fontSize, rune));
                added++;
            }
        }

        return added;
    }

    /// <summary>
    ///     解析 Gettext <c>.po</c> 文本并将其中的译文字形加入时间分片预热队列。
    /// </summary>
    /// <param name="poContent">Gettext <c>.po</c> 文本内容。</param>
    /// <param name="fontSize">目标像素字号（必须大于 0）。</param>
    /// <param name="font">可选目标 Godot 字体资源。</param>
    /// <param name="includeAscii">是否同时包含可打印 ASCII 字符。</param>
    /// <param name="cjkOnly">是否仅提取 CJK 区间字符。</param>
    /// <returns>本次新加入队列的字形数量。</returns>
    public int EnqueuePoContent(
        string? poContent,
        int fontSize,
        Font? font = null,
        bool includeAscii = false,
        bool cjkOnly = false)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(fontSize, 1);
        var glyphs = ExtractPoGlyphs(poContent, includeAscii, cjkOnly);
        return EnqueueGlyphs(glyphs, fontSize, font, includeAscii, cjkOnly);
    }

    /// <summary>
    ///     从文件系统或 Godot 资源路径（如 <c>res://localization/zh_CN.po</c>）读取 <c>.po</c> 文件并将译文字形加入预热队列。
    /// </summary>
    /// <param name="path">文件路径或 Godot <c>res://</c> / <c>user://</c> 路径。</param>
    /// <param name="fontSize">目标像素字号（必须大于 0）。</param>
    /// <param name="font">可选目标 Godot 字体资源。</param>
    /// <param name="includeAscii">是否同时包含可打印 ASCII 字符。</param>
    /// <param name="cjkOnly">是否仅提取 CJK 区间字符。</param>
    /// <returns>本次新加入队列的字形数量；文件缺失或为空时返回 <c>0</c>。</returns>
    public int EnqueuePoFile(
        string path,
        int fontSize,
        Font? font = null,
        bool includeAscii = false,
        bool cjkOnly = false)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(fontSize, 1);
        if (string.IsNullOrWhiteSpace(path))
        {
            return 0;
        }

        string? content = null;
        if (File.Exists(path))
        {
            content = File.ReadAllText(path, Encoding.UTF8);
        }
        else if (path.StartsWith("res://", StringComparison.OrdinalIgnoreCase) ||
                 path.StartsWith("user://", StringComparison.OrdinalIgnoreCase))
        {
            content = ReadGodotTextFile(path);
        }

        return string.IsNullOrWhiteSpace(content)
            ? 0
            : EnqueuePoContent(content, fontSize, font, includeAscii, cjkOnly);
    }

    /// <summary>
    ///     推进一次时间分片预热，最多处理 <paramref name="maxGlyphs" />（默认 <see cref="DefaultGlyphsPerSlice" />）个待预热字形。
    /// </summary>
    /// <param name="maxGlyphs">本次分片允许预热的最大字形数量。</param>
    /// <returns>本分片实际预热的字形数量。</returns>
    public int StepPrewarm(int? maxGlyphs = null)
    {
        if (_pending.Count == 0)
        {
            return 0;
        }

        var budget = Math.Max(1, maxGlyphs ?? _defaultGlyphsPerSlice);
        var processed = 0;
        var batchBuilder = new StringBuilder();
        var hasBatch = false;
        WeakReference<Font>? batchFontRef = null;
        var batchFontIdentity = 0;
        var batchFontSize = 0;

        while (processed < budget && _pending.Count > 0)
        {
            var item = _pending.Dequeue();
            if (hasBatch && (item.FontIdentity != batchFontIdentity || item.FontSize != batchFontSize))
            {
                DispatchPrewarmBatch(batchFontRef, batchFontSize, batchBuilder.ToString());
                batchBuilder.Clear();
                hasBatch = false;
            }

            if (!hasBatch)
            {
                batchFontRef = item.FontRef;
                batchFontIdentity = item.FontIdentity;
                batchFontSize = item.FontSize;
                hasBatch = true;
            }

            batchBuilder.Append(item.Glyph.ToString());
            processed++;
        }

        if (hasBatch && batchBuilder.Length > 0)
        {
            DispatchPrewarmBatch(batchFontRef, batchFontSize, batchBuilder.ToString());
        }

        PrewarmedGlyphCount += processed;
        return processed;
    }

    /// <summary>
    ///     空闲帧守卫版时间分片预热：仅当上一帧耗时 <paramref name="lastFrameDeltaSeconds" /> 不超过预算
    ///     <paramref name="maxFrameBudgetSeconds" /> 时才推进字形预热，避免在掉帧尖峰期雪上加霜。
    /// </summary>
    /// <param name="lastFrameDeltaSeconds">上一帧耗时（秒）。</param>
    /// <param name="maxFrameBudgetSeconds">允许触发空闲预热的最大帧耗时阈值（秒，默认 <c>0.012f</c>，约 12 ms）。</param>
    /// <param name="maxGlyphs">可选本次分片最大字形预算。</param>
    /// <returns>本帧实际预热的字形数量；帧忙碌或队列为空时返回 <c>0</c>。</returns>
    public int StepPrewarmOnIdle(
        float lastFrameDeltaSeconds,
        float maxFrameBudgetSeconds = 0.012f,
        int? maxGlyphs = null)
    {
        if (!float.IsFinite(lastFrameDeltaSeconds) ||
            !float.IsFinite(maxFrameBudgetSeconds) ||
            lastFrameDeltaSeconds < 0f ||
            maxFrameBudgetSeconds <= 0f ||
            lastFrameDeltaSeconds > maxFrameBudgetSeconds)
        {
            return 0;
        }

        return StepPrewarm(maxGlyphs);
    }

    /// <summary>清空当前尚未执行的待预热队列，并将其从去重集合中撤销以便后续重新入队；已完成预热的字形历史保持保留。</summary>
    public void ClearPending()
    {
        while (_pending.Count > 0)
        {
            var item = _pending.Dequeue();
            _scheduledOrPrewarmed.Remove(new GlyphCacheKey(item.FontIdentity, item.FontSize, item.Glyph.Value));
        }
    }

    /// <summary>清空所有待预热队列、去重历史与已预热计数。</summary>
    public void Reset()
    {
        _pending.Clear();
        _scheduledOrPrewarmed.Clear();
        PrewarmedGlyphCount = 0;
    }

    private void DispatchPrewarmBatch(WeakReference<Font>? fontRef, int fontSize, string glyphs)
    {
        _managedPrewarmSink?.Invoke(glyphs, fontSize);

        if (fontRef is not null && fontRef.TryGetTarget(out var font))
        {
            PrewarmGodotFontBatch(font, fontSize, glyphs);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Calls live Godot TextServer rasterization and shaping APIs.")]
    private static void PrewarmGodotFontBatch(Font font, int fontSize, string glyphs)
    {
        if (!GodotObject.IsInstanceValid(font) || string.IsNullOrEmpty(glyphs))
        {
            return;
        }

        var server = TextServerManager.GetPrimaryInterface();
        if (server is null)
        {
            return;
        }

        var rids = font.GetRids();
        if (rids.Count == 0)
        {
            return;
        }

        var sizeVec = new Vector2I(fontSize, 0);
        var renderedAny = false;
        foreach (var rune in glyphs.EnumerateRunes())
        {
            for (var i = 0; i < rids.Count; i++)
            {
                var rid = rids[i];
                if (!rid.IsValid || !server.FontHasChar(rid, rune.Value))
                {
                    continue;
                }

                var glyphIndex = server.FontGetGlyphIndex(rid, fontSize, rune.Value, 0);
                if (glyphIndex != 0)
                {
                    server.FontRenderGlyph(rid, sizeVec, glyphIndex);
                    renderedAny = true;
                }

                break;
            }
        }

        if (!renderedAny)
        {
            var shaped = server.CreateShapedText();
            if (shaped.IsValid)
            {
                try
                {
                    server.ShapedTextAddString(shaped, glyphs, rids, fontSize);
                    server.ShapedTextShape(shaped);
                }
                finally
                {
                    server.FreeRid(shaped);
                }
            }
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot FileAccess resource.")]
    private static string? ReadGodotTextFile(string path)
    {
        if (!global::Godot.FileAccess.FileExists(path))
        {
            return null;
        }

        using var file = global::Godot.FileAccess.Open(path, global::Godot.FileAccess.ModeFlags.Read);
        return file?.GetAsText();
    }

    private static void FlushPoEntry(StringBuilder currentMsgId, StringBuilder currentMsgStr, StringBuilder output)
    {
        // Gettext .po 头部元数据固定使用空 msgid ""；仅收集非空译文且非头部条目的 msgstr。
        if (currentMsgId.Length > 0 && currentMsgStr.Length > 0)
        {
            output.Append(currentMsgStr);
        }

        currentMsgId.Clear();
        currentMsgStr.Clear();
    }

    private static void AppendQuotedPoSegment(string line, StringBuilder destination)
    {
        var firstQuote = line.IndexOf('"', StringComparison.Ordinal);
        var lastQuote = line.LastIndexOf('"');
        if (firstQuote < 0 || lastQuote <= firstQuote)
        {
            return;
        }

        for (var i = firstQuote + 1; i < lastQuote; i++)
        {
            var ch = line[i];
            if (ch == '\\' && i + 1 < lastQuote)
            {
                i++;
                destination.Append(line[i] switch
                {
                    'n' => '\n',
                    'r' => '\r',
                    't' => '\t',
                    '"' => '"',
                    '\\' => '\\',
                    var other => other,
                });
            }
            else
            {
                destination.Append(ch);
            }
        }
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct GlyphCacheKey(int FontIdentity, int FontSize, int RuneValue);

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct GlyphPrewarmItem(WeakReference<Font>? FontRef, int FontIdentity, int FontSize, Rune Glyph);
}
