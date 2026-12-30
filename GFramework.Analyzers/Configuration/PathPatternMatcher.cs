// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Immutable;

namespace GFramework.Analyzers.Configuration;

/// <summary>
///     Compiles and evaluates comma- or semicolon-separated file path glob and directory/file prefix patterns
///     declared in <c>.editorconfig</c> allowlist or exclusion options.
/// </summary>
internal sealed class PathPatternMatcher
{
    private static readonly char[] Separators = [',', ';'];

    /// <summary>
    ///     Gets an empty matcher that matches no paths.
    /// </summary>
    public static PathPatternMatcher Empty
    {
        get;
    } = new([]);

    private readonly ImmutableArray<CompiledPathPattern> _patterns;

    private PathPatternMatcher(ImmutableArray<CompiledPathPattern> patterns)
    {
        _patterns = patterns;
    }

    /// <summary>
    ///     Gets a value indicating whether this matcher contains no patterns.
    /// </summary>
    public bool IsEmpty => _patterns.IsDefaultOrEmpty;

    /// <summary>
    ///     Parses a raw comma- or semicolon-separated list of path globs or prefixes.
    /// </summary>
    /// <param name="rawPatterns">The raw <c>.editorconfig</c> option value.</param>
    /// <returns>The compiled <see cref="PathPatternMatcher" />.</returns>
    public static PathPatternMatcher Parse(string? rawPatterns)
    {
        if (string.IsNullOrWhiteSpace(rawPatterns))
        {
            return Empty;
        }

        var tokens = rawPatterns!.Split(Separators, StringSplitOptions.RemoveEmptyEntries);
        var builder = ImmutableArray.CreateBuilder<CompiledPathPattern>(tokens.Length);

        foreach (var token in tokens)
        {
            var normalized = NormalizePattern(token);
            if (normalized.Length > 0)
            {
                builder.Add(CompiledPathPattern.Create(normalized));
            }
        }

        return builder.Count == 0 ? Empty : new PathPatternMatcher(builder.ToImmutable());
    }

    /// <summary>
    ///     Tests whether <paramref name="filePath" /> matches any compiled path pattern.
    /// </summary>
    /// <param name="filePath">The syntax tree file path to test.</param>
    /// <returns><see langword="true" /> when at least one pattern matches.</returns>
    public bool IsMatch(string? filePath)
    {
        if (IsEmpty || string.IsNullOrWhiteSpace(filePath))
        {
            return false;
        }

        var normalizedPath = NormalizePath(filePath!);
        if (normalizedPath.Length == 0)
        {
            return false;
        }

        foreach (var pattern in _patterns)
        {
            if (pattern.IsMatch(normalizedPath))
            {
                return true;
            }
        }

        return false;
    }

    private static string NormalizePath(string path)
    {
        return path.Replace('\\', '/').Trim();
    }

    private static string NormalizePattern(string rawToken)
    {
        var normalized = rawToken.Trim().Replace('\\', '/');
        while (normalized.StartsWith("./", StringComparison.Ordinal))
        {
            normalized = normalized.Substring(2);
        }

        return normalized;
    }

    /// <summary>
    ///     Represents a single compiled path glob or segment-boundary prefix pattern.
    /// </summary>
    private readonly struct CompiledPathPattern
    {
        private readonly string _pattern;
        private readonly bool _hasWildcards;
        private readonly bool _isRooted;
        private readonly bool _directoryOnly;

        private CompiledPathPattern(string pattern, bool hasWildcards, bool isRooted, bool directoryOnly)
        {
            _pattern = pattern;
            _hasWildcards = hasWildcards;
            _isRooted = isRooted;
            _directoryOnly = directoryOnly;
        }

        /// <summary>
        ///     Compiles a normalized forward-slash path pattern into a matcher value.
        /// </summary>
        /// <param name="normalized">The normalized pattern string.</param>
        /// <returns>The compiled path pattern.</returns>
        public static CompiledPathPattern Create(string normalized)
        {
            var hasWildcards = normalized.IndexOf('*') >= 0 || normalized.IndexOf('?') >= 0;
            var isRooted = normalized.StartsWith("/", StringComparison.Ordinal)
                           || (normalized.Length >= 2 && normalized[1] == ':');
            var directoryOnly = !hasWildcards && normalized.EndsWith("/", StringComparison.Ordinal);
            var trimmedPattern = directoryOnly ? normalized.TrimEnd('/') : normalized;
            return new CompiledPathPattern(trimmedPattern, hasWildcards, isRooted, directoryOnly);
        }

        /// <summary>
        ///     Tests whether the normalized source file path matches this compiled pattern.
        /// </summary>
        /// <param name="normalizedPath">The forward-slash normalized file path.</param>
        /// <returns><see langword="true" /> when the path matches.</returns>
        public bool IsMatch(string normalizedPath)
        {
            if (_pattern.Length == 0)
            {
                return false;
            }

            if (_isRooted)
            {
                return MatchAtOffset(normalizedPath, 0);
            }

            // Try matching from the start of the path (skipping any leading '/') and at every '/' segment boundary
            // so relative patterns like "game/Storage/**" or "Storage/" match both relative and absolute Roslyn paths.
            var start = normalizedPath[0] == '/' ? 1 : 0;
            if (MatchAtOffset(normalizedPath, start))
            {
                return true;
            }

            var slashIndex = normalizedPath.IndexOf('/', start);
            while (slashIndex >= 0 && slashIndex + 1 < normalizedPath.Length)
            {
                if (MatchAtOffset(normalizedPath, slashIndex + 1))
                {
                    return true;
                }

                slashIndex = normalizedPath.IndexOf('/', slashIndex + 1);
            }

            return false;
        }

        private bool MatchAtOffset(string path, int offset)
        {
            if (!_hasWildcards)
            {
                return MatchPrefixAtOffset(path, offset);
            }

            return MatchGlob(_pattern, path, offset);
        }

        private bool MatchPrefixAtOffset(string path, int offset)
        {
            var remainingLength = path.Length - offset;
            if (remainingLength < _pattern.Length)
            {
                return false;
            }

            if (string.Compare(path, offset, _pattern, 0, _pattern.Length, StringComparison.OrdinalIgnoreCase) != 0)
            {
                return false;
            }

            var endOffset = offset + _pattern.Length;
            if (endOffset == path.Length)
            {
                return !_directoryOnly;
            }

            return path[endOffset] == '/';
        }

        /// <summary>
        ///     Matches a glob pattern supporting <c>**</c> (multi-segment wildcard), <c>*</c> (single-segment wildcard),
        ///     and <c>?</c> (single non-separator character) using bounded O(P * T) dynamic programming.
        /// </summary>
        private static bool MatchGlob(string pattern, string text, int textOffset)
        {
            var textLength = text.Length - textOffset;
            var patternLength = pattern.Length;
            var prev = new bool[textLength + 1];
            var curr = new bool[textLength + 1];
            prev[0] = true;

            var pIndex = 0;
            while (pIndex < patternLength)
            {
                Array.Clear(curr, 0, curr.Length);

                if (pIndex + 2 < patternLength
                    && pattern[pIndex] == '*'
                    && pattern[pIndex + 1] == '*'
                    && pattern[pIndex + 2] == '/')
                {
                    // "**/": matches zero segments or any prefix ending at '/'.
                    ApplyMultiSegmentSlashWildcard(prev, curr, text, textOffset, textLength);
                    pIndex += 3;
                }
                else if (pIndex + 1 < patternLength
                         && pattern[pIndex] == '*'
                         && pattern[pIndex + 1] == '*')
                {
                    // "**": matches zero or more of any character including '/'.
                    ApplyAnyCharWildcard(prev, curr, textLength);
                    pIndex += 2;
                }
                else if (pattern[pIndex] == '*')
                {
                    // "*": matches zero or more non-'/' characters.
                    ApplySingleSegmentWildcard(prev, curr, text, textOffset, textLength);
                    pIndex++;
                }
                else
                {
                    ApplySingleChar(prev, curr, pattern[pIndex], text, textOffset, textLength);
                    pIndex++;
                }

                (prev, curr) = (curr, prev);
            }

            return prev[textLength];
        }

        private static void ApplyMultiSegmentSlashWildcard(
            bool[] prev,
            bool[] curr,
            string text,
            int textOffset,
            int textLength)
        {
            var anyActive = false;
            for (var t = 0; t <= textLength; t++)
            {
                if (prev[t])
                {
                    curr[t] = true;
                    anyActive = true;
                }

                if (anyActive && t < textLength && text[textOffset + t] == '/')
                {
                    curr[t + 1] = true;
                }
            }
        }

        private static void ApplyAnyCharWildcard(bool[] prev, bool[] curr, int textLength)
        {
            var seen = false;
            for (var t = 0; t <= textLength; t++)
            {
                if (prev[t])
                {
                    seen = true;
                }

                curr[t] = seen;
            }
        }

        private static void ApplySingleSegmentWildcard(
            bool[] prev,
            bool[] curr,
            string text,
            int textOffset,
            int textLength)
        {
            var active = false;
            for (var t = 0; t <= textLength; t++)
            {
                if (prev[t])
                {
                    active = true;
                }

                curr[t] = active;
                if (t < textLength && text[textOffset + t] == '/')
                {
                    active = false;
                }
            }
        }

        private static void ApplySingleChar(
            bool[] prev,
            bool[] curr,
            char patternChar,
            string text,
            int textOffset,
            int textLength)
        {
            var isQuestion = patternChar == '?';
            var lowerPattern = char.ToLowerInvariant(patternChar);
            for (var t = 0; t < textLength; t++)
            {
                if (!prev[t])
                {
                    continue;
                }

                var ch = text[textOffset + t];
                if (isQuestion)
                {
                    if (ch != '/')
                    {
                        curr[t + 1] = true;
                    }
                }
                else if (char.ToLowerInvariant(ch) == lowerPattern)
                {
                    curr[t + 1] = true;
                }
            }
        }
    }
}
