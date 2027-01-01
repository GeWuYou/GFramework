// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using GFramework.SourceGenerators.Common.Incremental;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Godot.SourceGenerators.Theme;

/// <summary>
///     承载 Godot <c>Theme</c> <c>.tres</c> 与 <c>project.godot</c> 主题路径的解析逻辑。
/// </summary>
public sealed partial class GodotThemeMetadataGenerator
{
    private static readonly string[] TokenThemeTypeNames = ["ThemeTokens", "UiPalette", "UiSpacing"];

    private static ThemeConfigSelection? ParseConfiguredCustomThemePath(
        AdditionalText file,
        CancellationToken cancellationToken)
    {
        var text = file.GetText(cancellationToken);
        if (text is null)
        {
            return null;
        }

        var projectDir = NormalizeDirectoryPath(Path.GetDirectoryName(file.Path));
        var currentSection = string.Empty;
        foreach (var line in text.Lines)
        {
            var content = line.ToString().TrimStart('\uFEFF').Trim();
            if (string.IsNullOrWhiteSpace(content) || content.StartsWith(";", StringComparison.Ordinal))
            {
                continue;
            }

            if (content.Length >= 2 && content[0] == '[' && content[content.Length - 1] == ']')
            {
                currentSection = content.Substring(1, content.Length - 2).Trim();
                continue;
            }

            if (!string.Equals(currentSection, "gui", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var eqIndex = content.IndexOf('=');
            if (eqIndex <= 0)
            {
                continue;
            }

            var key = content.Substring(0, eqIndex).Trim();
            if (!string.Equals(key, "theme/custom", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var rawValue = content.Substring(eqIndex + 1).Trim();
            var unquoted = UnquoteConfigString(rawValue);
            if (!string.IsNullOrWhiteSpace(unquoted))
            {
                return new ThemeConfigSelection(projectDir, unquoted);
            }
        }

        return null;
    }

    private static ThemeResourceParseResult? ParseThemeResourceFile(
        AdditionalText file,
        CancellationToken cancellationToken)
    {
        var text = file.GetText(cancellationToken);
        if (text is null || !IsThemeResourceHeader(text))
        {
            return null;
        }

        var collector = new ThemeParseCollector();
        var inResourceSection = false;
        foreach (var line in text.Lines)
        {
            var content = line.ToString().TrimStart('\uFEFF').Trim();
            if (string.IsNullOrWhiteSpace(content) || content.StartsWith(";", StringComparison.Ordinal))
            {
                continue;
            }

            if (content[0] == '[')
            {
                inResourceSection = string.Equals(content, "[resource]", StringComparison.Ordinal);
                continue;
            }

            if (!inResourceSection)
            {
                continue;
            }

            var eqIndex = content.IndexOf('=');
            if (eqIndex > 0)
            {
                collector.ProcessEntry(
                    content.Substring(0, eqIndex).Trim(),
                    content.Substring(eqIndex + 1).Trim());
            }
        }

        return collector.Build(file.Path);
    }

    private sealed class ThemeParseCollector
    {
        private readonly ImmutableArray<ThemeVariationEntry>.Builder _variations =
            ImmutableArray.CreateBuilder<ThemeVariationEntry>();
        private readonly ImmutableArray<string>.Builder _colors = ImmutableArray.CreateBuilder<string>();
        private readonly ImmutableArray<string>.Builder _constants = ImmutableArray.CreateBuilder<string>();
        private readonly ImmutableArray<string>.Builder _fontSizes = ImmutableArray.CreateBuilder<string>();

        private readonly HashSet<string> _seenVariations = new(StringComparer.Ordinal);
        private readonly HashSet<string> _seenColors = new(StringComparer.Ordinal);
        private readonly HashSet<string> _seenConstants = new(StringComparer.Ordinal);
        private readonly HashSet<string> _seenFontSizes = new(StringComparer.Ordinal);

        public void ProcessEntry(string lhs, string rhs)
        {
            ProcessThemeResourceEntry(
                lhs,
                rhs,
                _seenVariations,
                _variations,
                _seenColors,
                _colors,
                _seenConstants,
                _constants,
                _seenFontSizes,
                _fontSizes);
        }

        public ThemeResourceParseResult Build(string filePath)
        {
            _variations.Sort(static (a, b) => StringComparer.Ordinal.Compare(a.Name, b.Name));
            _colors.Sort(StringComparer.Ordinal);
            _constants.Sort(StringComparer.Ordinal);
            _fontSizes.Sort(StringComparer.Ordinal);

            return new ThemeResourceParseResult(
                filePath,
                new EquatableArray<ThemeVariationEntry>(_variations.ToImmutable()),
                new EquatableArray<string>(_colors.ToImmutable()),
                new EquatableArray<string>(_constants.ToImmutable()),
                new EquatableArray<string>(_fontSizes.ToImmutable()));
        }
    }

    private static bool IsThemeResourceHeader(SourceText text)
    {
        foreach (var line in text.Lines)
        {
            var content = line.ToString().TrimStart('\uFEFF').Trim();
            if (string.IsNullOrWhiteSpace(content) || content.StartsWith(";", StringComparison.Ordinal))
            {
                continue;
            }

            return content.StartsWith("[gd_resource", StringComparison.Ordinal) &&
                   content.IndexOf("type=\"Theme\"", StringComparison.Ordinal) >= 0;
        }

        return false;
    }

    private static void ProcessThemeResourceEntry(
        string lhs,
        string rhs,
        HashSet<string> seenVariations,
        ImmutableArray<ThemeVariationEntry>.Builder variations,
        HashSet<string> seenColors,
        ImmutableArray<string>.Builder colors,
        HashSet<string> seenConstants,
        ImmutableArray<string>.Builder constants,
        HashSet<string> seenFontSizes,
        ImmutableArray<string>.Builder fontSizes)
    {
        var decodedLhs = UnquoteString(lhs);
        const string baseTypeSuffix = "/base_type";
        if (decodedLhs.EndsWith(baseTypeSuffix, StringComparison.Ordinal) && decodedLhs.Length > baseTypeSuffix.Length)
        {
            var variationName = decodedLhs.Substring(0, decodedLhs.Length - baseTypeSuffix.Length).Trim();
            var baseType = UnquoteStringName(rhs);
            if (!string.IsNullOrWhiteSpace(variationName) && seenVariations.Add(variationName))
            {
                variations.Add(new ThemeVariationEntry(variationName, baseType));
            }

            return;
        }

        var firstSlash = decodedLhs.IndexOf('/');
        if (firstSlash <= 0 || firstSlash + 1 >= decodedLhs.Length)
        {
            return;
        }

        var secondSlash = decodedLhs.IndexOf('/', firstSlash + 1);
        if (secondSlash <= firstSlash + 1 || secondSlash + 1 >= decodedLhs.Length)
        {
            return;
        }

        var typeName = decodedLhs.Substring(0, firstSlash).Trim();
        if (!IsTokenThemeType(typeName))
        {
            return;
        }

        var category = decodedLhs.Substring(firstSlash + 1, secondSlash - firstSlash - 1).Trim();
        var tokenKey = decodedLhs.Substring(secondSlash + 1).Trim();
        if (string.IsNullOrWhiteSpace(tokenKey))
        {
            return;
        }

        AddTokenByCategory(category, tokenKey, seenColors, colors, seenConstants, constants, seenFontSizes, fontSizes);
    }

    private static void AddTokenByCategory(
        string category,
        string tokenKey,
        HashSet<string> seenColors,
        ImmutableArray<string>.Builder colors,
        HashSet<string> seenConstants,
        ImmutableArray<string>.Builder constants,
        HashSet<string> seenFontSizes,
        ImmutableArray<string>.Builder fontSizes)
    {
        if (string.Equals(category, "colors", StringComparison.Ordinal))
        {
            if (seenColors.Add(tokenKey))
            {
                colors.Add(tokenKey);
            }
        }
        else if (string.Equals(category, "constants", StringComparison.Ordinal))
        {
            if (seenConstants.Add(tokenKey))
            {
                constants.Add(tokenKey);
            }
        }
        else if (string.Equals(category, "font_sizes", StringComparison.Ordinal) && seenFontSizes.Add(tokenKey))
        {
            fontSizes.Add(tokenKey);
        }
    }

    private static bool IsTokenThemeType(string typeName)
    {
        for (var i = 0; i < TokenThemeTypeNames.Length; i++)
        {
            if (string.Equals(typeName, TokenThemeTypeNames[i], StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static string UnquoteStringName(string raw)
    {
        var trimmed = raw.Trim();
        if (trimmed.StartsWith("&", StringComparison.Ordinal))
        {
            trimmed = trimmed.Substring(1).Trim();
        }

        return UnquoteString(trimmed);
    }

    private static string UnquoteString(string raw)
    {
        var trimmed = raw.Trim();
        if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[trimmed.Length - 1] == '"')
        {
            return trimmed.Substring(1, trimmed.Length - 2);
        }

        return trimmed;
    }

    private static string UnquoteConfigString(string raw)
    {
        var trimmed = raw.Trim();
        if (trimmed.Length > 0 && trimmed[0] == '"')
        {
            var sb = new StringBuilder(trimmed.Length);
            for (var i = 1; i < trimmed.Length; i++)
            {
                var ch = trimmed[i];
                if (ch == '\\' && i + 1 < trimmed.Length)
                {
                    sb.Append(trimmed[++i]);
                    continue;
                }

                if (ch == '"')
                {
                    return sb.ToString();
                }

                sb.Append(ch);
            }

            return sb.ToString();
        }

        var commentIndex = trimmed.IndexOf(';');
        return commentIndex >= 0 ? trimmed.Substring(0, commentIndex).Trim() : trimmed;
    }

    private static string NormalizeDirectoryPath(string? directoryPath)
    {
        if (string.IsNullOrWhiteSpace(directoryPath))
        {
            return string.Empty;
        }

        return directoryPath!.Trim().Replace('\\', '/').TrimEnd('/');
    }

    private static string NormalizeResourceSuffix(string resourcePath)
    {
        var normalized = resourcePath.Trim().Replace('\\', '/');
        if (normalized.StartsWith("res://", StringComparison.OrdinalIgnoreCase))
        {
            normalized = normalized.Substring("res://".Length);
        }

        return normalized.TrimStart('/');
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

        if (!char.IsLetter(sb[0]) && sb[0] != '_')
        {
            sb.Insert(0, '_');
        }

        var result = sb.ToString();
        return SyntaxFacts.GetKeywordKind(result) != SyntaxKind.None ? "@" + result : result;
    }
}
