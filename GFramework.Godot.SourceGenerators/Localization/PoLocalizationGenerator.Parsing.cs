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
            ProcessPoLine(line.ToString().TrimStart('\uFEFF').Trim(), file.Path, state, entries, diagnostics);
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
            if (state.HasMsgId)
            {
                FlushCurrentPoEntry(filePath, state, entries, diagnostics);
            }
            else
            {
                state.ResetEntry();
            }

            return;
        }

        if (trimmed[0] == '#')
            return;

        if (TryStartDirective(trimmed, "msgctxt ", out var ctxtSegment))
        {
            FlushCurrentPoEntry(filePath, state, entries, diagnostics);
            state.BeginMsgCtxt(ctxtSegment);
            return;
        }

        if (TryStartDirective(trimmed, "msgid ", out var idSegment))
        {
            FlushCurrentPoEntry(filePath, state, entries, diagnostics);
            state.BeginMsgId(idSegment);
            return;
        }

        if (TryStartDirective(trimmed, "msgid_plural ", out _))
        {
            state.MarkPlural();
            return;
        }

        if (TryStartDirective(trimmed, "msgstr ", out var strSegment))
        {
            state.BeginMsgStr(strSegment);
            return;
        }

        if (trimmed.StartsWith("msgstr[", StringComparison.Ordinal) && TryExtractQuoted(trimmed, out var pluralSegment))
        {
            state.BeginPluralMsgStr(pluralSegment);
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
        {
            return;
        }

        var context = state.HasMsgCtxt && state.MsgCtxt.Length > 0
            ? state.MsgCtxt.ToString()
            : null;
        var key = state.MsgId.ToString();
        var isPlural = state.IsPlural;
        var singularValue = state.MsgStr.ToString();
        var pluralValues = state.SnapshotPluralForms();
        state.ResetEntry();

        if (key.Length == 0)
        {
            var headerSource = singularValue.Length > 0
                ? singularValue
                : pluralValues.Count > 0 ? pluralValues[0] : string.Empty;
            var headerLocale = ExtractLanguageHeader(headerSource);
            if (!string.IsNullOrWhiteSpace(headerLocale))
                state.Locale = headerLocale!;
            return;
        }

        var (placeholderCount, hasTranslation, malformed) = AnalyzeEntryPlaceholders(
            isPlural,
            singularValue,
            pluralValues);

        if (malformed)
        {
            var diagnosticKey = string.IsNullOrEmpty(context) ? key : $"{context}|{key}";
            diagnostics.Add(DiagnosticInfo.Create(
                LocalizationDiagnostics.MalformedFormatPlaceholder,
                CreateFileLocationInfo(filePath),
                diagnosticKey,
                state.Locale));
        }

        entries.Add(new PoEntryInfo(context, key, placeholderCount, hasTranslation, isPlural));
    }

    private static (int PlaceholderCount, bool HasTranslation, bool Malformed) AnalyzeEntryPlaceholders(
        bool isPlural,
        string singularValue,
        List<string> pluralValues)
    {
        if (isPlural && pluralValues.Count > 0)
        {
            var maxCount = 0;
            var hasTranslation = false;
            var malformed = false;
            foreach (var form in pluralValues)
            {
                if (form.Length == 0)
                    continue;

                hasTranslation = true;
                var formCount = CountCompositePlaceholders(form, out var formMalformed);
                if (formMalformed)
                    malformed = true;
                if (formCount > maxCount)
                    maxCount = formCount;
            }

            return (maxCount, hasTranslation, malformed);
        }

        if (singularValue.Length > 0)
        {
            var count = CountCompositePlaceholders(singularValue, out var malformed);
            return (count, true, malformed);
        }

        return (0, false, false);
    }

    private static string? ParseProjectFallbackLocale(AdditionalText file, CancellationToken cancellationToken)
    {
        var text = file.GetText(cancellationToken);
        if (text is null)
            return null;

        var inInternationalization = false;
        foreach (var line in text.Lines)
        {
            var trimmed = line.ToString().TrimStart('\uFEFF').Trim();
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

                if (!TryReadPlaceholder(template, ref i, out var isPositional, out var index))
                {
                    malformed = true;
                    break;
                }

                if (isPositional && index > maxIndex)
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

    private static bool TryReadPlaceholder(
        string template,
        ref int position,
        out bool isPositional,
        out int index)
    {
        isPositional = false;
        index = -1;
        var start = position + 1;
        if (start >= template.Length)
            return false;

        int cursor;
        if (char.IsDigit(template[start]))
        {
            var digitEnd = start;
            while (digitEnd < template.Length && char.IsDigit(template[digitEnd]))
                digitEnd++;

            if (!int.TryParse(
                    template.Substring(start, digitEnd - start),
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out index))
            {
                return false;
            }

            isPositional = true;
            cursor = digitEnd;
        }
        else if (IsNamedPlaceholderStart(template[start]))
        {
            var nameEnd = start + 1;
            while (nameEnd < template.Length && IsNamedPlaceholderPart(template[nameEnd]))
                nameEnd++;

            cursor = nameEnd;
        }
        else
        {
            return false;
        }

        return TryConsumePlaceholderSuffix(template, ref cursor, ref position);
    }

    private static bool TryConsumePlaceholderSuffix(string template, ref int cursor, ref int position)
    {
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

    private static bool IsNamedPlaceholderStart(char ch) => char.IsLetter(ch) || ch == '_';

    private static bool IsNamedPlaceholderPart(char ch) =>
        char.IsLetterOrDigit(ch) || ch is '_' or '.' or '-';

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
    ///     解析单个 <c>.po</c> 文件时跟踪当前条目（含 <c>msgctxt</c> 与复数槽位）和语言头的可变状态机。
    /// </summary>
    /// <param name="initialLocale">由路径推断的初始 locale 标识。</param>
    private sealed class PoParseState(string initialLocale)
    {
        private readonly List<StringBuilder> _pluralForms = [];
        private ActiveField _activeField;

        /// <summary>获取或设置当前目录解析出的 locale。</summary>
        public string Locale { get; set; } = initialLocale;

        /// <summary>获取当前条目是否声明了 <c>msgctxt</c>。</summary>
        public bool HasMsgCtxt
        {
            get;
            private set;
        }

        /// <summary>获取当前是否已读取到待提交的 <c>msgid</c>。</summary>
        public bool HasMsgId
        {
            get;
            private set;
        }

        /// <summary>获取当前条目是否为复数条目（出现 <c>msgid_plural</c> 或 <c>msgstr[n]</c>）。</summary>
        public bool IsPlural
        {
            get;
            private set;
        }

        /// <summary>获取当前正在拼接的 <c>msgctxt</c> 缓冲。</summary>
        public StringBuilder MsgCtxt { get; } = new();

        /// <summary>获取当前正在拼接的 <c>msgid</c> 缓冲。</summary>
        public StringBuilder MsgId { get; } = new();

        /// <summary>获取当前正在拼接的 <c>msgstr</c> 缓冲。</summary>
        public StringBuilder MsgStr { get; } = new();

        /// <summary>开始读取新的 <c>msgctxt</c> 上下文。</summary>
        /// <param name="segment">首行去引号后的文本段。</param>
        public void BeginMsgCtxt(string segment)
        {
            HasMsgCtxt = true;
            MsgCtxt.Clear();
            MsgCtxt.Append(segment);
            _activeField = ActiveField.MsgCtxt;
        }

        /// <summary>开始读取新的 <c>msgid</c> 条目（保留已读取的 <c>msgctxt</c>）。</summary>
        /// <param name="segment">首行去引号后的文本段。</param>
        public void BeginMsgId(string segment)
        {
            HasMsgId = true;
            IsPlural = false;
            MsgId.Clear();
            MsgStr.Clear();
            _pluralForms.Clear();
            MsgId.Append(segment);
            _activeField = ActiveField.MsgId;
        }

        /// <summary>标记当前条目为复数条目并停止当前续行追加（遇到 <c>msgid_plural</c> 时调用）。</summary>
        public void MarkPlural()
        {
            IsPlural = true;
            _activeField = ActiveField.None;
        }

        /// <summary>开始读取当前条目的 <c>msgstr</c> 译文。</summary>
        /// <param name="segment">首行去引号后的译文段。</param>
        public void BeginMsgStr(string segment)
        {
            MsgStr.Clear();
            MsgStr.Append(segment);
            _activeField = ActiveField.MsgStr;
        }

        /// <summary>开始读取复数形式 <c>msgstr[n]</c> 译文槽位并支持后续多行续写。</summary>
        /// <param name="segment">去引号后的译文段。</param>
        public void BeginPluralMsgStr(string segment)
        {
            IsPlural = true;
            var formBuilder = new StringBuilder(segment);
            _pluralForms.Add(formBuilder);
            _activeField = ActiveField.PluralMsgStr;
        }

        /// <summary>向当前活跃字段追加多行续写字符串段。</summary>
        /// <param name="segment">续行去引号后的文本段。</param>
        public void AppendContinuation(string segment)
        {
            if (_activeField == ActiveField.MsgCtxt)
                MsgCtxt.Append(segment);
            else if (_activeField == ActiveField.MsgId)
                MsgId.Append(segment);
            else if (_activeField == ActiveField.MsgStr)
                MsgStr.Append(segment);
            else if (_activeField == ActiveField.PluralMsgStr && _pluralForms.Count > 0)
                _pluralForms[_pluralForms.Count - 1].Append(segment);
        }

        /// <summary>导出当前条目的全部复数译文快照。</summary>
        /// <returns>复数译文列表。</returns>
        public List<string> SnapshotPluralForms()
        {
            if (_pluralForms.Count == 0)
                return [];

            var results = new List<string>(_pluralForms.Count);
            foreach (var builder in _pluralForms)
                results.Add(builder.ToString());
            return results;
        }

        /// <summary>清空当前条目缓冲并重置活跃字段状态。</summary>
        public void ResetEntry()
        {
            HasMsgCtxt = false;
            HasMsgId = false;
            IsPlural = false;
            MsgCtxt.Clear();
            MsgId.Clear();
            MsgStr.Clear();
            _pluralForms.Clear();
            _activeField = ActiveField.None;
        }

        private enum ActiveField
        {
            None = 0,
            MsgCtxt = 1,
            MsgId = 2,
            MsgStr = 3,
            PluralMsgStr = 4,
        }
    }
}
