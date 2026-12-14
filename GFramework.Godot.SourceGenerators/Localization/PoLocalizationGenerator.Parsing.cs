// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using GFramework.Godot.SourceGenerators.Diagnostics;
using GFramework.SourceGenerators.Common.Incremental;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Godot.SourceGenerators.Localization;

/// <summary>
///     承载 gettext <c>.po</c> 文件解析与复合格式占位符计数逻辑。
/// </summary>
public sealed partial class PoLocalizationGenerator
{
    private static PoFileParseResult ParsePoFile(AdditionalText file, CancellationToken cancellationToken)
    {
        var text = file.GetText(cancellationToken);
        var fallbackLocale = InferLocaleFromPath(file.Path);
        if (text is null)
        {
            return new PoFileParseResult(
                file.Path,
                fallbackLocale,
                EquatableArray<PoEntryInfo>.Empty,
                EquatableArray<DiagnosticInfo>.Empty);
        }

        var entries = ImmutableArray.CreateBuilder<PoEntryInfo>();
        var diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();
        var state = new PoParseState(fallbackLocale);

        foreach (var line in text.Lines)
        {
            ProcessPoLine(line.ToString().Trim(), file.Path, state, entries, diagnostics);
        }

        FlushCurrentPoEntry(file.Path, state, entries, diagnostics);

        return new PoFileParseResult(
            file.Path,
            state.Locale,
            new EquatableArray<PoEntryInfo>(entries.ToImmutable()),
            new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
    }

    private static void ProcessPoLine(
        string trimmed,
        string filePath,
        PoParseState state,
        ImmutableArray<PoEntryInfo>.Builder entries,
        ImmutableArray<DiagnosticInfo>.Builder diagnostics)
    {
        if (string.IsNullOrEmpty(trimmed))
        {
            FlushCurrentPoEntry(filePath, state, entries, diagnostics);
            return;
        }

        if (trimmed[0] == '#')
            return;

        if (TryStartDirective(trimmed, "msgid ", out var idSegment))
        {
            FlushCurrentPoEntry(filePath, state, entries, diagnostics);
            state.BeginMsgId(idSegment);
            return;
        }

        if (TryStartDirective(trimmed, "msgstr ", out var strSegment))
        {
            state.BeginMsgStr(strSegment);
            return;
        }

        if (trimmed.StartsWith("msgstr[", StringComparison.Ordinal) && TryExtractQuoted(trimmed, out var pluralSegment))
        {
            state.BeginPluralMsgStr(trimmed.StartsWith("msgstr[0]", StringComparison.Ordinal), pluralSegment);
            return;
        }

        if (trimmed.StartsWith("msgid_plural ", StringComparison.Ordinal) ||
            trimmed.StartsWith("msgctxt ", StringComparison.Ordinal))
        {
            state.StopActiveField();
            return;
        }

        if (trimmed[0] == '"' && TryExtractQuoted(trimmed, out var continuation))
        {
            state.AppendContinuation(continuation);
        }
    }

    private static void FlushCurrentPoEntry(
        string filePath,
        PoParseState state,
        ImmutableArray<PoEntryInfo>.Builder entries,
        ImmutableArray<DiagnosticInfo>.Builder diagnostics)
    {
        if (!state.HasMsgId)
            return;

        var key = state.MsgId.ToString();
        var value = state.MsgStr.ToString();
        state.ResetEntry();

        if (key.Length == 0)
        {
            var headerLocale = ExtractLanguageHeader(value);
            if (!string.IsNullOrWhiteSpace(headerLocale))
                state.Locale = headerLocale!;
            return;
        }

        var placeholderCount = CountCompositePlaceholders(value, out var malformed);
        if (malformed)
        {
            diagnostics.Add(DiagnosticInfo.Create(
                LocalizationDiagnostics.MalformedFormatPlaceholder,
                CreateFileLocationInfo(filePath),
                key,
                state.Locale));
        }

        entries.Add(new PoEntryInfo(key, placeholderCount));
    }

    private static string? ParseProjectFallbackLocale(AdditionalText file, CancellationToken cancellationToken)
    {
        var text = file.GetText(cancellationToken);
        if (text is null)
            return null;

        var inInternationalization = false;
        foreach (var line in text.Lines)
        {
            var trimmed = line.ToString().Trim();
            if (trimmed.StartsWith("[", StringComparison.Ordinal) && trimmed.EndsWith("]", StringComparison.Ordinal))
            {
                inInternationalization = string.Equals(
                    trimmed.Substring(1, trimmed.Length - 2).Trim(),
                    "internationalization",
                    StringComparison.OrdinalIgnoreCase);
                continue;
            }

            if (!inInternationalization || !trimmed.StartsWith("locale/fallback", StringComparison.OrdinalIgnoreCase))
                continue;

            var eqIndex = trimmed.IndexOf('=');
            if (eqIndex > 0 && TryExtractQuoted(trimmed.Substring(eqIndex + 1).Trim(), out var locale))
                return locale;
        }

        return null;
    }

    private static int CountCompositePlaceholders(string template, out bool malformed)
    {
        malformed = false;
        var maxIndex = -1;
        var i = 0;

        while (i < template.Length)
        {
            var ch = template[i];
            if (ch == '{')
            {
                if (i + 1 < template.Length && template[i + 1] == '{')
                {
                    i += 2;
                    continue;
                }

                if (!TryReadPlaceholderIndex(template, ref i, out var index))
                {
                    malformed = true;
                    break;
                }

                if (index > maxIndex)
                    maxIndex = index;
                continue;
            }

            if (ch == '}')
            {
                if (i + 1 < template.Length && template[i + 1] == '}')
                {
                    i += 2;
                    continue;
                }

                malformed = true;
                break;
            }

            i++;
        }

        return maxIndex + 1;
    }

    private static bool TryReadPlaceholderIndex(string template, ref int position, out int index)
    {
        index = -1;
        var start = position + 1;
        var digitEnd = start;
        while (digitEnd < template.Length && char.IsDigit(template[digitEnd]))
            digitEnd++;

        if (digitEnd == start)
            return false;

        if (!int.TryParse(
                template.Substring(start, digitEnd - start),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out index))
        {
            return false;
        }

        var cursor = digitEnd;
        if (cursor >= template.Length)
            return false;

        if (template[cursor] == ',')
        {
            cursor++;
            if (!TrySkipCompositeAlignment(template, ref cursor))
                return false;
        }

        if (cursor >= template.Length)
            return false;

        if (template[cursor] == ':')
        {
            cursor++;
            while (cursor < template.Length && template[cursor] != '}')
            {
                if (template[cursor] == '{')
                    return false;
                cursor++;
            }
        }

        if (cursor >= template.Length || template[cursor] != '}')
            return false;

        position = cursor + 1;
        return true;
    }

    private static bool TrySkipCompositeAlignment(string template, ref int cursor)
    {
        while (cursor < template.Length && template[cursor] == ' ')
            cursor++;

        if (cursor < template.Length && template[cursor] == '-')
            cursor++;

        var digitsStart = cursor;
        while (cursor < template.Length && char.IsDigit(template[cursor]))
            cursor++;

        if (cursor == digitsStart)
            return false;

        while (cursor < template.Length && template[cursor] == ' ')
            cursor++;

        return cursor < template.Length && template[cursor] is '}' or ':';
    }

    private static bool TryStartDirective(string trimmed, string prefix, out string value)
    {
        value = string.Empty;
        if (!trimmed.StartsWith(prefix, StringComparison.Ordinal))
            return false;

        return TryExtractQuoted(trimmed.Substring(prefix.Length).Trim(), out value);
    }

    private static bool TryExtractQuoted(string raw, out string unescaped)
    {
        unescaped = string.Empty;
        var firstQuote = raw.IndexOf('"');
        var lastQuote = raw.LastIndexOf('"');
        if (firstQuote < 0 || lastQuote <= firstQuote)
            return false;

        var sb = new StringBuilder(lastQuote - firstQuote - 1);
        for (var i = firstQuote + 1; i < lastQuote; i++)
        {
            var ch = raw[i];
            if (ch == '\\' && i + 1 < lastQuote)
            {
                i++;
                sb.Append(UnescapeChar(raw[i]));
                continue;
            }

            sb.Append(ch);
        }

        unescaped = sb.ToString();
        return true;
    }

    private static char UnescapeChar(char escaped) =>
        escaped switch
        {
            'n' => '\n',
            'r' => '\r',
            't' => '\t',
            '"' => '"',
            '\\' => '\\',
            _ => escaped,
        };

    private static string? ExtractLanguageHeader(string header)
    {
        foreach (var rawLine in header.Split('\n'))
        {
            var line = rawLine.Trim();
            if (!line.StartsWith("Language:", StringComparison.OrdinalIgnoreCase))
                continue;

            var value = line.Substring("Language:".Length).Trim();
            if (!string.IsNullOrWhiteSpace(value))
                return value;
        }

        return null;
    }

    private static string InferLocaleFromPath(string filePath)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            var folderName = Path.GetFileName(directory);
            if (!string.IsNullOrWhiteSpace(folderName) &&
                !string.Equals(folderName, "localization", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(folderName, "locale", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(folderName, "locales", StringComparison.OrdinalIgnoreCase))
            {
                return folderName;
            }
        }

        var stem = Path.GetFileNameWithoutExtension(filePath);
        return string.IsNullOrWhiteSpace(stem) ? "default" : stem;
    }

    private static LocationInfo CreateFileLocationInfo(string filePath) =>
        new(
            filePath,
            TextSpan.FromBounds(0, 0),
            new LinePositionSpan(new LinePosition(0, 0), new LinePosition(0, 0)));

    /// <summary>
    ///     解析单个 <c>.po</c> 文件时跟踪当前条目与语言头的可变状态机。
    /// </summary>
    /// <param name="initialLocale">由路径推断的初始 locale 标识。</param>
    private sealed class PoParseState(string initialLocale)
    {
        private ActiveField _activeField;

        /// <summary>获取或设置当前目录解析出的 locale。</summary>
        public string Locale { get; set; } = initialLocale;

        /// <summary>获取当前是否已读取到待提交的 <c>msgid</c>。</summary>
        public bool HasMsgId
        {
            get;
            private set;
        }

        /// <summary>获取当前正在拼接的 <c>msgid</c> 缓冲。</summary>
        public StringBuilder MsgId { get; } = new();

        /// <summary>获取当前正在拼接的 <c>msgstr</c> 缓冲。</summary>
        public StringBuilder MsgStr { get; } = new();

        /// <summary>开始读取新的 <c>msgid</c> 条目。</summary>
        /// <param name="segment">首行去引号后的文本段。</param>
        public void BeginMsgId(string segment)
        {
            HasMsgId = true;
            MsgId.Clear();
            MsgStr.Clear();
            MsgId.Append(segment);
            _activeField = ActiveField.MsgId;
        }

        /// <summary>开始读取当前条目的 <c>msgstr</c> 译文。</summary>
        /// <param name="segment">首行去引号后的译文段。</param>
        public void BeginMsgStr(string segment)
        {
            MsgStr.Clear();
            MsgStr.Append(segment);
            _activeField = ActiveField.MsgStr;
        }

        /// <summary>开始读取复数形式 <c>msgstr[n]</c> 译文，仅记录主复数槽位（<c>msgstr[0]</c>）。</summary>
        /// <param name="isPrimaryPlural">是否为 <c>msgstr[0]</c>。</param>
        /// <param name="segment">去引号后的译文段。</param>
        public void BeginPluralMsgStr(bool isPrimaryPlural, string segment)
        {
            if (isPrimaryPlural)
            {
                MsgStr.Clear();
                MsgStr.Append(segment);
                _activeField = ActiveField.MsgStr;
                return;
            }

            _activeField = ActiveField.None;
        }

        /// <summary>向当前活跃字段追加多行续写字符串段。</summary>
        /// <param name="segment">续行去引号后的文本段。</param>
        public void AppendContinuation(string segment)
        {
            if (_activeField == ActiveField.MsgId)
                MsgId.Append(segment);
            else if (_activeField == ActiveField.MsgStr)
                MsgStr.Append(segment);
        }

        /// <summary>暂停续行追加（遇到 <c>msgid_plural</c> 或 <c>msgctxt</c> 时调用）。</summary>
        public void StopActiveField() => _activeField = ActiveField.None;

        /// <summary>清空当前条目缓冲并重置活跃字段状态。</summary>
        public void ResetEntry()
        {
            HasMsgId = false;
            MsgId.Clear();
            MsgStr.Clear();
            _activeField = ActiveField.None;
        }

        private enum ActiveField
        {
            None = 0,
            MsgId = 1,
            MsgStr = 2,
        }
    }
}
