// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Immutable;

namespace GFramework.Analyzers.Configuration;

/// <summary>
///     Represents a compiled dot-segment namespace glob pattern supporting exact names, subtree wildcards
///     (<c>Godot.*</c>), multi-segment wildcards (<c>*.Net.*</c>), and intra-segment wildcards (<c>*Storage</c>).
/// </summary>
internal sealed class NamespacePattern
{
    private readonly ImmutableArray<string> _segments;

    private NamespacePattern(string raw, ImmutableArray<string> segments)
    {
        Raw = raw;
        _segments = segments;
    }

    /// <summary>
    ///     Gets the normalized pattern text as declared in <c>.editorconfig</c>.
    /// </summary>
    public string Raw
    {
        get;
    }

    /// <summary>
    ///     Attempts to parse a single namespace pattern token.
    /// </summary>
    /// <param name="rawPattern">The raw pattern text.</param>
    /// <param name="pattern">The compiled pattern on success.</param>
    /// <returns><see langword="true" /> when the pattern is syntactically valid.</returns>
    public static bool TryParse(string rawPattern, out NamespacePattern? pattern)
    {
        pattern = null;
        var trimmed = rawPattern.Trim();
        if (trimmed.Length == 0)
        {
            return false;
        }

        var parts = trimmed.Split('.');
        var builder = ImmutableArray.CreateBuilder<string>(parts.Length);

        foreach (var part in parts)
        {
            if (part.Length == 0 || !IsValidSegment(part))
            {
                return false;
            }

            builder.Add(part);
        }

        pattern = new NamespacePattern(trimmed, builder.MoveToImmutable());
        return true;
    }

    /// <summary>
    ///     Tests whether the specified full namespace matches this pattern.
    /// </summary>
    /// <param name="namespaceName">The full dot-separated namespace name.</param>
    /// <returns><see langword="true" /> if <paramref name="namespaceName" /> matches.</returns>
    public bool IsMatch(string namespaceName)
    {
        if (string.IsNullOrEmpty(namespaceName))
        {
            return false;
        }

        var targetSegments = namespaceName.Split('.');
        return MatchSegments(_segments, targetSegments);
    }

    private static bool IsValidSegment(string segment)
    {
        foreach (var ch in segment)
        {
            var isValid = (ch >= 'A' && ch <= 'Z')
                          || (ch >= 'a' && ch <= 'z')
                          || (ch >= '0' && ch <= '9')
                          || ch == '_'
                          || ch == '*';
            if (!isValid)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    ///     Matches pattern segments against namespace segments using linear iterative glob semantics where
    ///     a standalone <c>*</c> segment matches zero or more namespace segments.
    /// </summary>
    private static bool MatchSegments(ImmutableArray<string> pattern, string[] target)
    {
        var pIndex = 0;
        var tIndex = 0;
        var starPatternIndex = -1;
        var starTargetIndex = 0;

        while (tIndex < target.Length)
        {
            if (pIndex < pattern.Length && string.Equals(pattern[pIndex], "*", StringComparison.Ordinal))
            {
                starPatternIndex = pIndex;
                starTargetIndex = tIndex;
                pIndex++;
            }
            else if (pIndex < pattern.Length && MatchSingleSegment(pattern[pIndex], target[tIndex]))
            {
                pIndex++;
                tIndex++;
            }
            else if (starPatternIndex >= 0)
            {
                pIndex = starPatternIndex + 1;
                starTargetIndex++;
                tIndex = starTargetIndex;
            }
            else
            {
                return false;
            }
        }

        while (pIndex < pattern.Length && string.Equals(pattern[pIndex], "*", StringComparison.Ordinal))
        {
            pIndex++;
        }

        return pIndex == pattern.Length;
    }

    private static bool MatchSingleSegment(string patternSegment, string targetSegment)
    {
        if (patternSegment.IndexOf('*') < 0)
        {
            return string.Equals(patternSegment, targetSegment, StringComparison.Ordinal);
        }

        var pIndex = 0;
        var tIndex = 0;
        var starIndex = -1;
        var matchIndex = 0;

        while (tIndex < targetSegment.Length)
        {
            if (pIndex < patternSegment.Length && patternSegment[pIndex] == '*')
            {
                starIndex = pIndex;
                matchIndex = tIndex;
                pIndex++;
            }
            else if (pIndex < patternSegment.Length && patternSegment[pIndex] == targetSegment[tIndex])
            {
                pIndex++;
                tIndex++;
            }
            else if (starIndex >= 0)
            {
                pIndex = starIndex + 1;
                matchIndex++;
                tIndex = matchIndex;
            }
            else
            {
                return false;
            }
        }

        while (pIndex < patternSegment.Length && patternSegment[pIndex] == '*')
        {
            pIndex++;
        }

        return pIndex == patternSegment.Length;
    }
}
