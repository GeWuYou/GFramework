// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.SourceGenerators.Common.Incremental;

namespace GFramework.Godot.SourceGenerators.Shaders;

/// <summary>
///     承载 Godot <c>.gdshader</c> 注释剥离、顶层 <c>uniform</c> 声明解析与路径规范化逻辑。
/// </summary>
public sealed partial class GodotShaderMetadataGenerator
{
    private readonly record struct ShaderUniformEntry(
        string Name,
        string GlslType);

    private readonly record struct ShaderFileParseResult(
        string FilePath,
        EquatableArray<ShaderUniformEntry> Uniforms);

    private readonly record struct GeneratedShaderUniform(
        string RawName,
        string GlslType,
        string Identifier);

    private sealed class GeneratedShaderClass(
        string className,
        string resourcePath,
        IReadOnlyList<GeneratedShaderUniform> uniforms)
    {
        public string ClassName { get; } = className;

        public string ResourcePath { get; } = resourcePath;

        public IReadOnlyList<GeneratedShaderUniform> Uniforms { get; } = uniforms;
    }

    private static ShaderFileParseResult? ParseShaderFile(
        AdditionalText file,
        CancellationToken cancellationToken)
    {
        var sourceText = file.GetText(cancellationToken);
        if (sourceText is null)
        {
            return null;
        }

        var cleaned = StripCommentsAndPreprocessorDirectives(sourceText.ToString());
        var uniforms = ExtractTopLevelUniforms(cleaned);
        return new ShaderFileParseResult(file.Path, uniforms);
    }

    private static string StripCommentsAndPreprocessorDirectives(string content)
    {
        var sb = new StringBuilder(content.Length);
        var i = content.Length > 0 && content[0] == '\uFEFF' ? 1 : 0;
        var atLineStart = true;

        while (i < content.Length)
        {
            if (TryConsumeSpecialToken(content, ref i, ref atLineStart, sb))
            {
                continue;
            }

            var ch = content[i++];
            sb.Append(ch);
            if (ch == '\n')
            {
                atLineStart = true;
            }
            else if (ch is not (' ' or '\t' or '\r'))
            {
                atLineStart = false;
            }
        }

        return sb.ToString();
    }

    private static bool TryConsumeSpecialToken(
        string content,
        ref int index,
        ref bool atLineStart,
        StringBuilder output)
    {
        var ch = content[index];
        if (atLineStart && ch == '#')
        {
            index = SkipPreprocessorLine(content, index);
            output.Append('\n');
            atLineStart = true;
            return true;
        }

        if (ch == '/' && index + 1 < content.Length)
        {
            if (content[index + 1] == '/')
            {
                index = SkipToLineEnd(content, index + 2);
                return true;
            }

            if (content[index + 1] == '*')
            {
                index = SkipBlockComment(content, index + 2, output);
                return true;
            }
        }

        if (ch == '"')
        {
            index = CopyQuotedLiteral(content, index, output);
            atLineStart = false;
            return true;
        }

        return false;
    }

    private static int SkipPreprocessorLine(string content, int index)
    {
        var i = index;
        while (i < content.Length)
        {
            if (content[i] == '\\' && i + 1 < content.Length)
            {
                if (content[i + 1] == '\r' && i + 2 < content.Length && content[i + 2] == '\n')
                {
                    i += 3;
                    continue;
                }

                if (content[i + 1] == '\n')
                {
                    i += 2;
                    continue;
                }
            }

            if (content[i] == '\n')
            {
                return i + 1;
            }

            i++;
        }

        return i;
    }

    private static int SkipToLineEnd(string content, int index)
    {
        var i = index;
        while (i < content.Length && content[i] != '\n')
        {
            i++;
        }

        return i;
    }

    private static int SkipBlockComment(string content, int index, StringBuilder output)
    {
        var i = index;
        while (i < content.Length)
        {
            if (content[i] == '*' && i + 1 < content.Length && content[i + 1] == '/')
            {
                output.Append(' ');
                return i + 2;
            }

            if (content[i] == '\n')
            {
                output.Append('\n');
            }

            i++;
        }

        return i;
    }

    private static int CopyQuotedLiteral(string content, int startIndex, StringBuilder output)
    {
        output.Append('"');
        var i = startIndex + 1;
        while (i < content.Length)
        {
            var ch = content[i];
            output.Append(ch);
            if (ch == '\\' && i + 1 < content.Length)
            {
                i++;
                output.Append(content[i]);
                i++;
                continue;
            }

            if (ch == '"')
            {
                return i + 1;
            }

            i++;
        }

        return i;
    }

    private static EquatableArray<ShaderUniformEntry> ExtractTopLevelUniforms(string cleaned)
    {
        var uniforms = ImmutableArray.CreateBuilder<ShaderUniformEntry>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var statement = new StringBuilder();
        var braceDepth = 0;

        for (var i = 0; i < cleaned.Length; i++)
        {
            var ch = cleaned[i];
            if (ch == '"')
            {
                i = ConsumeQuotedInStatement(cleaned, i, braceDepth == 0 ? statement : null);
                continue;
            }

            if (TryHandleTopLevelDelimiter(ch, ref braceDepth, statement, seen, uniforms))
            {
                continue;
            }

            if (braceDepth == 0)
            {
                statement.Append(ch);
            }
        }

        uniforms.Sort(static (left, right) => StringComparer.Ordinal.Compare(left.Name, right.Name));
        return new EquatableArray<ShaderUniformEntry>(uniforms.ToImmutable());
    }

    private static int ConsumeQuotedInStatement(string cleaned, int quoteStart, StringBuilder? target)
    {
        target?.Append('"');
        var i = quoteStart + 1;
        while (i < cleaned.Length)
        {
            var ch = cleaned[i];
            target?.Append(ch);
            if (ch == '\\' && i + 1 < cleaned.Length)
            {
                i++;
                target?.Append(cleaned[i]);
                i++;
                continue;
            }

            if (ch == '"')
            {
                return i;
            }

            i++;
        }

        return cleaned.Length - 1;
    }

    private static bool TryHandleTopLevelDelimiter(
        char ch,
        ref int braceDepth,
        StringBuilder statement,
        HashSet<string> seen,
        ImmutableArray<ShaderUniformEntry>.Builder uniforms)
    {
        if (ch == '{')
        {
            braceDepth++;
            statement.Clear();
            return true;
        }

        if (ch == '}')
        {
            if (braceDepth > 0)
            {
                braceDepth--;
            }

            if (braceDepth == 0)
            {
                statement.Clear();
            }

            return true;
        }

        if (braceDepth == 0 && ch == ';')
        {
            TryCollectUniformFromStatement(statement.ToString(), seen, uniforms);
            statement.Clear();
            return true;
        }

        return false;
    }

    private static void TryCollectUniformFromStatement(
        string statement,
        HashSet<string> seen,
        ImmutableArray<ShaderUniformEntry>.Builder uniforms)
    {
        var cursor = 0;
        if (!TryReadWord(statement, ref cursor, out var firstWord))
        {
            return;
        }

        if (string.Equals(firstWord, "global", StringComparison.Ordinal) ||
            string.Equals(firstWord, "instance", StringComparison.Ordinal))
        {
            if (!TryReadWord(statement, ref cursor, out firstWord))
            {
                return;
            }
        }

        if (!string.Equals(firstWord, "uniform", StringComparison.Ordinal))
        {
            return;
        }

        if (!TryReadWord(statement, ref cursor, out var typeWord))
        {
            return;
        }

        if (IsPrecisionQualifier(typeWord) && !TryReadWord(statement, ref cursor, out typeWord))
        {
            return;
        }

        SkipOptionalBracketSuffix(statement, ref cursor);

        if (!TryReadWord(statement, ref cursor, out var nameWord))
        {
            return;
        }

        if (seen.Add(nameWord))
        {
            uniforms.Add(new ShaderUniformEntry(nameWord, typeWord));
        }
    }

    private static bool TryReadWord(string text, ref int cursor, out string word)
    {
        word = string.Empty;
        while (cursor < text.Length && char.IsWhiteSpace(text[cursor]))
        {
            cursor++;
        }

        if (cursor >= text.Length || !IsGlslIdentifierStart(text[cursor]))
        {
            return false;
        }

        var start = cursor;
        cursor++;
        while (cursor < text.Length && IsGlslIdentifierPart(text[cursor]))
        {
            cursor++;
        }

        word = text.Substring(start, cursor - start);
        return true;
    }

    private static void SkipOptionalBracketSuffix(string text, ref int cursor)
    {
        var saved = cursor;
        while (cursor < text.Length && char.IsWhiteSpace(text[cursor]))
        {
            cursor++;
        }

        if (cursor >= text.Length || text[cursor] != '[')
        {
            cursor = saved;
            return;
        }

        var depth = 0;
        while (cursor < text.Length)
        {
            if (text[cursor] == '[')
            {
                depth++;
            }
            else if (text[cursor] == ']')
            {
                depth--;
                if (depth == 0)
                {
                    cursor++;
                    return;
                }
            }

            cursor++;
        }
    }

    private static bool IsPrecisionQualifier(string token) =>
        string.Equals(token, "lowp", StringComparison.Ordinal) ||
        string.Equals(token, "mediump", StringComparison.Ordinal) ||
        string.Equals(token, "highp", StringComparison.Ordinal);

    private static bool IsGlslIdentifierStart(char ch) =>
        (ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || ch == '_';

    private static bool IsGlslIdentifierPart(char ch) =>
        IsGlslIdentifierStart(ch) || (ch >= '0' && ch <= '9');

    private static string ComputeRelativeResourcePath(string filePath, string rootDir)
    {
        var normalized = filePath.Trim().Replace('\\', '/');
        if (normalized.StartsWith("res://", StringComparison.OrdinalIgnoreCase))
        {
            return normalized.Substring("res://".Length).TrimStart('/');
        }

        if (!string.IsNullOrEmpty(rootDir))
        {
            var prefix = rootDir + "/";
            if (normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return normalized.Substring(prefix.Length).TrimStart('/');
            }
        }

        if (normalized.Length >= 2 && normalized[1] == ':')
        {
            normalized = normalized.Substring(2);
        }

        return normalized.TrimStart('/');
    }

    private static string NormalizeDirectoryPath(string? directoryPath)
    {
        if (string.IsNullOrWhiteSpace(directoryPath))
        {
            return string.Empty;
        }

        return directoryPath!.Trim().Replace('\\', '/').TrimEnd('/');
    }

    private static string StripExtension(string path)
    {
        var lastSlash = path.LastIndexOf('/');
        var lastDot = path.LastIndexOf('.');
        return lastDot > lastSlash ? path.Substring(0, lastDot) : path;
    }

    private static string SanitizeIdentifier(string rawName, string fallbackPrefix)
    {
        var sb = new StringBuilder(rawName.Length);
        var capitalizeNext = true;

        foreach (var ch in rawName)
        {
            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(capitalizeNext ? char.ToUpperInvariant(ch) : ch);
                capitalizeNext = false;
            }
            else
            {
                capitalizeNext = true;
            }
        }

        if (sb.Length == 0)
        {
            return fallbackPrefix;
        }

        if (!SyntaxFacts.IsIdentifierStartCharacter(sb[0]))
        {
            sb.Insert(0, fallbackPrefix);
        }

        var result = sb.ToString();
        return SyntaxFacts.GetKeywordKind(result) != SyntaxKind.None ? result + "Value" : result;
    }
}
