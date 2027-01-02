// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.IO;

namespace GFramework.Testing.Contracts;

/// <summary>
///     为 <see cref="ReflectionGateContractAssert" /> 提供线性时间 C# 注释与字面量掩码器、
///     调用参数列表拆分器、目录遍历与路径白名单辅助实现。
/// </summary>
public static partial class ReflectionGateContractAssert
{
    private static readonly string[] GeneratedFileSuffixes = [".g.cs", ".generated.cs", ".designer.cs"];

    private static string ExtractBalancedParenthesisContent(string text, int openParenIndex)
    {
        var depth = 0;
        for (var i = openParenIndex; i < text.Length; i++)
        {
            var ch = text[i];
            if (ch == '(')
            {
                depth++;
            }
            else if (ch == ')')
            {
                depth--;
                if (depth == 0)
                {
                    return text.Substring(openParenIndex + 1, i - openParenIndex - 1);
                }
            }
        }

        return text[(openParenIndex + 1)..];
    }

    private static List<string> SplitTopLevelArguments(string argsSlice)
    {
        var result = new List<string>();
        var parenDepth = 0;
        var bracketDepth = 0;
        var braceDepth = 0;
        var angleDepth = 0;
        var start = 0;

        for (var i = 0; i < argsSlice.Length; i++)
        {
            var ch = argsSlice[i];
            switch (ch)
            {
                case '(':
                    parenDepth++;
                    break;
                case ')':
                    parenDepth = Math.Max(0, parenDepth - 1);
                    break;
                case '[':
                    bracketDepth++;
                    break;
                case ']':
                    bracketDepth = Math.Max(0, bracketDepth - 1);
                    break;
                case '{':
                    braceDepth++;
                    break;
                case '}':
                    braceDepth = Math.Max(0, braceDepth - 1);
                    break;
                case '<' when parenDepth == 0 && bracketDepth == 0 && braceDepth == 0 &&
                              IsBalancedGenericTypeArgumentList(argsSlice, i):
                    angleDepth++;
                    break;
                case '>' when parenDepth == 0 && bracketDepth == 0 && braceDepth == 0 && angleDepth > 0:
                    angleDepth--;
                    break;
                case ',' when parenDepth == 0 && bracketDepth == 0 && braceDepth == 0 && angleDepth == 0:
                    AddTrimmedIfNonEmpty(result, argsSlice.AsSpan(start, i - start));
                    start = i + 1;
                    break;
            }
        }

        AddTrimmedIfNonEmpty(result, argsSlice.AsSpan(start));
        return result;
    }

    private static bool IsBalancedGenericTypeArgumentList(string text, int openAngleIndex)
    {
        var depth = 0;
        for (var i = openAngleIndex; i < text.Length; i++)
        {
            var ch = text[i];
            if (ch == '<')
            {
                depth++;
                continue;
            }

            if (ch == '>')
            {
                depth--;
                if (depth == 0)
                {
                    return true;
                }

                continue;
            }

            if (!IsGenericTypeArgumentChar(ch))
            {
                return false;
            }
        }

        return false;
    }

    private static bool IsGenericTypeArgumentChar(char ch) =>
        char.IsLetterOrDigit(ch) ||
        char.IsWhiteSpace(ch) ||
        ch is '_' or '.' or ',' or '?' or '[' or ']' or '(' or ')' or ':' or '@' or '*';

    private static void AddTrimmedIfNonEmpty(List<string> list, ReadOnlySpan<char> slice)
    {
        var trimmed = slice.Trim();
        if (!trimmed.IsEmpty)
        {
            list.Add(trimmed.ToString());
        }
    }

    private static string MaskCommentsAndLiterals(string source)
    {
        var buffer = new char[source.Length];
        var i = 0;
        while (i < source.Length)
        {
            if (TryMaskComment(source, buffer, ref i) || TryMaskStringOrChar(source, buffer, ref i))
            {
                continue;
            }

            buffer[i] = source[i];
            i++;
        }

        return new string(buffer);
    }

    private static bool TryMaskComment(string source, char[] buffer, ref int index)
    {
        if (source[index] != '/' || index + 1 >= source.Length)
        {
            return false;
        }

        var next = source[index + 1];
        if (next == '/')
        {
            while (index < source.Length && source[index] != '\n')
            {
                buffer[index] = source[index] == '\r' ? '\r' : ' ';
                index++;
            }

            return true;
        }

        if (next == '*')
        {
            buffer[index++] = ' ';
            buffer[index++] = ' ';
            while (index < source.Length)
            {
                if (source[index] == '*' && index + 1 < source.Length && source[index + 1] == '/')
                {
                    buffer[index++] = ' ';
                    buffer[index++] = ' ';
                    break;
                }

                buffer[index] = PreserveLineBreakOrSpace(source[index]);
                index++;
            }

            return true;
        }

        return false;
    }

    private static bool TryMaskStringOrChar(string source, char[] buffer, ref int index)
    {
        if (TryMaskRawString(source, buffer, ref index))
        {
            return true;
        }

        if (TryMaskVerbatimString(source, buffer, ref index))
        {
            return true;
        }

        if (source[index] == '$' && index + 1 < source.Length && source[index + 1] == '"')
        {
            MaskInterpolatedQuotedString(source, buffer, ref index);
            return true;
        }

        if (source[index] == '"')
        {
            MaskQuotedLiteral(source, buffer, ref index, delimiter: '"');
            return true;
        }

        if (source[index] == '\'')
        {
            MaskQuotedLiteral(source, buffer, ref index, delimiter: '\'');
            return true;
        }

        return false;
    }

    private static bool TryMaskRawString(string source, char[] buffer, ref int index)
    {
        var probe = index;
        while (probe < source.Length && source[probe] == '$')
        {
            probe++;
        }

        var dollarCount = probe - index;
        var quoteStart = probe;
        while (probe < source.Length && source[probe] == '"')
        {
            probe++;
        }

        var quoteCount = probe - quoteStart;
        if (quoteCount < 3)
        {
            return false;
        }

        while (index < probe)
        {
            buffer[index++] = ' ';
        }

        if (dollarCount == 0)
        {
            MaskPlainRawStringBody(source, buffer, ref index, quoteCount);
        }
        else
        {
            MaskInterpolatedRawStringBody(source, buffer, ref index, quoteCount, dollarCount);
        }

        return true;
    }

    private static void MaskPlainRawStringBody(string source, char[] buffer, ref int index, int quoteCount)
    {
        var consecutiveQuotes = 0;
        while (index < source.Length)
        {
            var ch = source[index];
            buffer[index++] = PreserveLineBreakOrSpace(ch);
            consecutiveQuotes = ch == '"' ? consecutiveQuotes + 1 : 0;
            if (consecutiveQuotes == quoteCount)
            {
                break;
            }
        }
    }

    private static void MaskInterpolatedRawStringBody(
        string source,
        char[] buffer,
        ref int index,
        int quoteCount,
        int dollarCount)
    {
        while (index < source.Length)
        {
            if (HasConsecutiveChars(source, index, '"', quoteCount))
            {
                MaskCountSpaces(source, buffer, ref index, quoteCount);
                break;
            }

            if (source[index] == '{')
            {
                var braceRun = CountConsecutiveChars(source, index, '{');
                if (braceRun >= dollarCount)
                {
                    MaskCountSpaces(source, buffer, ref index, braceRun - 1);
                    buffer[index++] = '{';
                    ScanInterpolationHole(source, buffer, ref index, dollarCount);
                }
                else
                {
                    MaskCountSpaces(source, buffer, ref index, braceRun);
                }

                continue;
            }

            buffer[index] = PreserveLineBreakOrSpace(source[index]);
            index++;
        }
    }

    private static bool TryMaskVerbatimString(string source, char[] buffer, ref int index)
    {
        var prefixLen = GetVerbatimPrefixLength(source, index);
        if (prefixLen == 0)
        {
            return false;
        }

        var isInterpolated = prefixLen == 3;
        MaskCountSpaces(source, buffer, ref index, prefixLen);
        while (index < source.Length)
        {
            var ch = source[index];
            if (ch == '"')
            {
                buffer[index++] = ' ';
                if (index < source.Length && source[index] == '"')
                {
                    buffer[index++] = ' ';
                    continue;
                }

                break;
            }

            if (isInterpolated && TryHandleSingleDollarBrace(source, buffer, ref index))
            {
                continue;
            }

            buffer[index++] = PreserveLineBreakOrSpace(ch);
        }

        return true;
    }

    private static int GetVerbatimPrefixLength(string source, int index)
    {
        if (index + 1 < source.Length && source[index] == '@' && source[index + 1] == '"')
        {
            return 2;
        }

        if (index + 2 < source.Length &&
            ((source[index] == '$' && source[index + 1] == '@' && source[index + 2] == '"') ||
             (source[index] == '@' && source[index + 1] == '$' && source[index + 2] == '"')))
        {
            return 3;
        }

        return 0;
    }

    private static void MaskInterpolatedQuotedString(string source, char[] buffer, ref int index)
    {
        buffer[index++] = ' ';
        buffer[index++] = ' ';
        while (index < source.Length)
        {
            var ch = source[index];
            if (ch == '\\' && index + 1 < source.Length)
            {
                buffer[index++] = ' ';
                buffer[index] = PreserveLineBreakOrSpace(source[index]);
                index++;
                continue;
            }

            if (ch is '\r' or '\n')
            {
                buffer[index++] = ch;
                break;
            }

            if (ch == '"')
            {
                buffer[index++] = ' ';
                break;
            }

            if (TryHandleSingleDollarBrace(source, buffer, ref index))
            {
                continue;
            }

            buffer[index++] = ' ';
        }
    }

    private static bool TryHandleSingleDollarBrace(string source, char[] buffer, ref int index)
    {
        var ch = source[index];
        if (ch == '{')
        {
            if (index + 1 < source.Length && source[index + 1] == '{')
            {
                buffer[index++] = ' ';
                buffer[index++] = ' ';
                return true;
            }

            buffer[index++] = '{';
            ScanInterpolationHole(source, buffer, ref index, closingBraceCount: 1);
            return true;
        }

        if (ch == '}' && index + 1 < source.Length && source[index + 1] == '}')
        {
            buffer[index++] = ' ';
            buffer[index++] = ' ';
            return true;
        }

        return false;
    }

    private static void ScanInterpolationHole(string source, char[] buffer, ref int index, int closingBraceCount)
    {
        var braceDepth = 0;
        var parenDepth = 0;
        var bracketDepth = 0;

        while (index < source.Length)
        {
            if (TryMaskComment(source, buffer, ref index) || TryMaskStringOrChar(source, buffer, ref index))
            {
                continue;
            }

            var ch = source[index];
            if (ch == ':' && braceDepth == 0 && parenDepth == 0 && bracketDepth == 0)
            {
                if (index + 1 < source.Length && source[index + 1] == ':')
                {
                    buffer[index++] = ':';
                    buffer[index++] = ':';
                    continue;
                }

                MaskInterpolationFormatSpecifier(source, buffer, ref index, closingBraceCount);
                return;
            }

            if (ch == '}' && braceDepth == 0 && HasConsecutiveChars(source, index, '}', closingBraceCount))
            {
                buffer[index++] = '}';
                MaskCountSpaces(source, buffer, ref index, closingBraceCount - 1);
                return;
            }

            UpdateDelimiterDepth(ch, ref braceDepth, ref parenDepth, ref bracketDepth);
            buffer[index++] = ch;
        }
    }

    private static void MaskInterpolationFormatSpecifier(
        string source,
        char[] buffer,
        ref int index,
        int closingBraceCount)
    {
        while (index < source.Length)
        {
            if (HasConsecutiveChars(source, index, '}', closingBraceCount))
            {
                buffer[index++] = '}';
                MaskCountSpaces(source, buffer, ref index, closingBraceCount - 1);
                return;
            }

            buffer[index] = PreserveLineBreakOrSpace(source[index]);
            index++;
        }
    }

    private static void UpdateDelimiterDepth(char ch, ref int braceDepth, ref int parenDepth, ref int bracketDepth)
    {
        switch (ch)
        {
            case '{':
                braceDepth++;
                break;
            case '}':
                braceDepth = Math.Max(0, braceDepth - 1);
                break;
            case '(':
                parenDepth++;
                break;
            case ')':
                parenDepth = Math.Max(0, parenDepth - 1);
                break;
            case '[':
                bracketDepth++;
                break;
            case ']':
                bracketDepth = Math.Max(0, bracketDepth - 1);
                break;
        }
    }

    private static bool HasConsecutiveChars(string source, int index, char expected, int count)
    {
        if (index + count > source.Length)
        {
            return false;
        }

        for (var i = 0; i < count; i++)
        {
            if (source[index + i] != expected)
            {
                return false;
            }
        }

        return true;
    }

    private static int CountConsecutiveChars(string source, int index, char expected)
    {
        var count = 0;
        while (index + count < source.Length && source[index + count] == expected)
        {
            count++;
        }

        return count;
    }

    private static void MaskCountSpaces(string source, char[] buffer, ref int index, int count)
    {
        for (var i = 0; i < count && index < source.Length; i++)
        {
            buffer[index] = PreserveLineBreakOrSpace(source[index]);
            index++;
        }
    }

    private static void MaskQuotedLiteral(string source, char[] buffer, ref int index, char delimiter)
    {
        buffer[index++] = ' ';
        while (index < source.Length)
        {
            var ch = source[index];
            if (ch == '\\' && index + 1 < source.Length)
            {
                buffer[index++] = ' ';
                buffer[index] = PreserveLineBreakOrSpace(source[index]);
                index++;
                continue;
            }

            if (ch is '\r' or '\n')
            {
                buffer[index++] = ch;
                break;
            }

            buffer[index++] = ' ';
            if (ch == delimiter)
            {
                break;
            }
        }
    }

    private static char PreserveLineBreakOrSpace(char ch) => ch is '\r' or '\n' ? ch : ' ';

    private static void CollectSourceFiles(
        string rootDirectory,
        string currentDirectory,
        HashSet<string> excludedDirs,
        List<(string RelativePath, string FullPath)> results)
    {
        foreach (var file in Directory.EnumerateFiles(currentDirectory, "*.cs"))
        {
            var relative = NormalizeRelativePath(Path.GetRelativePath(rootDirectory, file));
            results.Add((relative, file));
        }

        foreach (var subDirectory in Directory.EnumerateDirectories(currentDirectory))
        {
            var name = Path.GetFileName(subDirectory);
            if (excludedDirs.Contains(name))
            {
                continue;
            }

            CollectSourceFiles(rootDirectory, subDirectory, excludedDirs, results);
        }
    }

    private static bool ShouldSkipFile(
        string relativePath,
        ReflectionGateOptions options,
        HashSet<string> allowedFiles,
        List<string> allowedPrefixes)
    {
        if (options.SkipGeneratedFiles && IsGeneratedFileName(relativePath))
        {
            return true;
        }

        if (allowedFiles.Contains(relativePath))
        {
            return true;
        }

        for (var i = 0; i < allowedPrefixes.Count; i++)
        {
            if (relativePath.StartsWith(allowedPrefixes[i], StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsGeneratedFileName(string relativePath)
    {
        for (var i = 0; i < GeneratedFileSuffixes.Length; i++)
        {
            if (relativePath.EndsWith(GeneratedFileSuffixes[i], StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static int GetLineNumber(string text, int offset)
    {
        var line = 1;
        var limit = Math.Min(offset, text.Length);
        for (var i = 0; i < limit; i++)
        {
            if (text[i] == '\n')
            {
                line++;
            }
        }

        return line;
    }

    private static int SkipWhitespace(string text, int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index]))
        {
            index++;
        }

        return index;
    }

    private static bool IsIdentifierChar(char ch) => char.IsLetterOrDigit(ch) || ch == '_';

    private static string NormalizeRelativePath(string path) =>
        path.Replace('\\', '/').TrimStart('/');

    private static HashSet<string> BuildCaseInsensitiveSet(IEnumerable<string>? values)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (values is null)
        {
            return set;
        }

        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                set.Add(value.Trim());
            }
        }

        return set;
    }

    private static HashSet<string> BuildNormalizedPathSet(IEnumerable<string>? values)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (values is null)
        {
            return set;
        }

        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                set.Add(NormalizeRelativePath(value.Trim()));
            }
        }

        return set;
    }

    private static List<string> BuildNormalizedPrefixList(IEnumerable<string>? values)
    {
        var list = new List<string>();
        if (values is null)
        {
            return list;
        }

        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                list.Add(NormalizeRelativePath(value.Trim()));
            }
        }

        return list;
    }

    private static List<string> NormalizeNonEmptyList(IEnumerable<string>? values)
    {
        var list = new List<string>();
        if (values is null)
        {
            return list;
        }

        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                list.Add(value.Trim());
            }
        }

        return list;
    }
}
