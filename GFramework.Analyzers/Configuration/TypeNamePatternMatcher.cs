// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;

namespace GFramework.Analyzers.Configuration;

/// <summary>
///     Compiles and evaluates comma- or semicolon-separated type name patterns (simple names, fully qualified
///     <c>Namespace.Type</c> names, or wildcard patterns containing <c>*</c>) declared in <c>.editorconfig</c>.
/// </summary>
internal sealed class TypeNamePatternMatcher
{
    private static readonly char[] Separators = [',', ';'];

    /// <summary>
    ///     Gets an empty matcher that matches no types.
    /// </summary>
    public static TypeNamePatternMatcher Empty
    {
        get;
    } = new([]);

    private readonly ImmutableArray<CompiledTypePattern> _patterns;

    private TypeNamePatternMatcher(ImmutableArray<CompiledTypePattern> patterns)
    {
        _patterns = patterns;
    }

    /// <summary>
    ///     Gets a value indicating whether this matcher contains no patterns.
    /// </summary>
    public bool IsEmpty => _patterns.IsDefaultOrEmpty;

    /// <summary>
    ///     Parses a raw comma- or semicolon-separated list of type names or wildcard patterns.
    /// </summary>
    /// <param name="rawPatterns">The raw <c>.editorconfig</c> option value.</param>
    /// <returns>The compiled <see cref="TypeNamePatternMatcher" />.</returns>
    public static TypeNamePatternMatcher Parse(string? rawPatterns)
    {
        if (string.IsNullOrWhiteSpace(rawPatterns))
        {
            return Empty;
        }

        var tokens = rawPatterns!.Split(Separators, StringSplitOptions.RemoveEmptyEntries);
        var builder = ImmutableArray.CreateBuilder<CompiledTypePattern>(tokens.Length);

        foreach (var token in tokens)
        {
            var trimmed = token.Trim();
            if (trimmed.Length > 0)
            {
                builder.Add(CompiledTypePattern.Create(trimmed));
            }
        }

        return builder.Count == 0 ? Empty : new TypeNamePatternMatcher(builder.ToImmutable());
    }

    /// <summary>
    ///     Tests whether <paramref name="typeSymbol" /> or any of its enclosing containing types matches any pattern.
    /// </summary>
    /// <param name="typeSymbol">The enclosing type symbol to inspect.</param>
    /// <returns><see langword="true" /> when the type or an enclosing type matches an allowlist pattern.</returns>
    public bool IsMatch(INamedTypeSymbol? typeSymbol)
    {
        if (IsEmpty || typeSymbol is null)
        {
            return false;
        }

        for (var current = typeSymbol; current is not null; current = current.ContainingType)
        {
            var simpleName = current.Name;
            var qualifiedName = BuildQualifiedName(current);

            foreach (var pattern in _patterns)
            {
                if (pattern.IsMatch(simpleName, qualifiedName))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static string BuildQualifiedName(INamedTypeSymbol typeSymbol)
    {
        var typeNames = new Stack<string>();
        for (var current = typeSymbol; current is not null; current = current.ContainingType)
        {
            typeNames.Push(current.Name);
        }

        var namespaceName = SymbolAnalysisHelper.GetFullNamespace(typeSymbol.ContainingNamespace);
        var sb = new StringBuilder();
        if (namespaceName.Length > 0)
        {
            sb.Append(namespaceName);
        }

        while (typeNames.Count > 0)
        {
            if (sb.Length > 0)
            {
                sb.Append('.');
            }

            sb.Append(typeNames.Pop());
        }

        return sb.ToString();
    }

    /// <summary>
    ///     Represents a single compiled type-name allowlist entry.
    /// </summary>
    private readonly struct CompiledTypePattern
    {
        private readonly string _pattern;
        private readonly bool _hasDot;
        private readonly bool _hasWildcard;

        private CompiledTypePattern(string pattern, bool hasDot, bool hasWildcard)
        {
            _pattern = pattern;
            _hasDot = hasDot;
            _hasWildcard = hasWildcard;
        }

        /// <summary>
        ///     Compiles a trimmed type-name pattern token, stripping any leading <c>global::</c> prefix.
        /// </summary>
        /// <param name="trimmed">The trimmed pattern text.</param>
        /// <returns>The compiled type pattern.</returns>
        public static CompiledTypePattern Create(string trimmed)
        {
            var normalized = trimmed.StartsWith("global::", StringComparison.Ordinal)
                ? trimmed.Substring("global::".Length)
                : trimmed;
            return new CompiledTypePattern(
                normalized,
                normalized.IndexOf('.') >= 0,
                normalized.IndexOf('*') >= 0);
        }

        /// <summary>
        ///     Evaluates whether the specified simple or namespace-qualified type name matches this pattern.
        /// </summary>
        /// <param name="simpleName">The unqualified type name without generic arguments.</param>
        /// <param name="qualifiedName">The namespace- and containing-type-qualified name without generic arguments.</param>
        /// <returns><see langword="true" /> when the pattern matches.</returns>
        public bool IsMatch(string simpleName, string qualifiedName)
        {
            if (!_hasWildcard)
            {
                if (_hasDot)
                {
                    return string.Equals(_pattern, qualifiedName, StringComparison.Ordinal)
                           || qualifiedName.EndsWith("." + _pattern, StringComparison.Ordinal);
                }

                return string.Equals(_pattern, simpleName, StringComparison.Ordinal);
            }

            if (_hasDot)
            {
                return MatchWildcard(_pattern, qualifiedName);
            }

            return MatchWildcard(_pattern, simpleName) || MatchWildcard(_pattern, qualifiedName);
        }

        private static bool MatchWildcard(string pattern, string target)
        {
            var pIndex = 0;
            var tIndex = 0;
            var starIndex = -1;
            var matchIndex = 0;

            while (tIndex < target.Length)
            {
                if (pIndex < pattern.Length && pattern[pIndex] == '*')
                {
                    starIndex = pIndex;
                    matchIndex = tIndex;
                    pIndex++;
                }
                else if (pIndex < pattern.Length && pattern[pIndex] == target[tIndex])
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

            while (pIndex < pattern.Length && pattern[pIndex] == '*')
            {
                pIndex++;
            }

            return pIndex == pattern.Length;
        }
    }
}
