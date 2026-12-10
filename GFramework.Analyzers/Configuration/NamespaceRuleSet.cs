// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;

namespace GFramework.Analyzers.Configuration;

/// <summary>
///     Compiled set of forbidden and allowed namespace patterns parsed from <c>.editorconfig</c>.
/// </summary>
internal sealed class NamespaceRuleSet
{
    private static readonly char[] Separators = [',', ';'];

    /// <summary>
    ///     Gets an empty rule set that forbids no namespaces.
    /// </summary>
    public static NamespaceRuleSet Empty
    {
        get;
    } = new(
        [],
        [],
        []);

    private NamespaceRuleSet(
        ImmutableArray<NamespacePattern> forbidden,
        ImmutableArray<NamespacePattern> allowed,
        ImmutableArray<(string OptionKey, string InvalidValue)> invalidEntries)
    {
        Forbidden = forbidden;
        Allowed = allowed;
        InvalidEntries = invalidEntries;
    }

    /// <summary>
    ///     Gets the compiled forbidden namespace patterns.
    /// </summary>
    public ImmutableArray<NamespacePattern> Forbidden
    {
        get;
    }

    /// <summary>
    ///     Gets the compiled allowed exception patterns that override <see cref="Forbidden" />.
    /// </summary>
    public ImmutableArray<NamespacePattern> Allowed
    {
        get;
    }

    /// <summary>
    ///     Gets invalid pattern tokens encountered while parsing the configuration strings.
    /// </summary>
    public ImmutableArray<(string OptionKey, string InvalidValue)> InvalidEntries
    {
        get;
    }

    /// <summary>
    ///     Gets a value indicating whether at least one forbidden namespace pattern is active.
    /// </summary>
    public bool HasForbiddenPatterns => !Forbidden.IsDefaultOrEmpty;

    /// <summary>
    ///     Parses raw forbidden and allowed namespace configuration strings into an immutable rule set.
    /// </summary>
    /// <param name="rawForbidden">Raw value of <c>gframework_arch.forbidden_namespaces</c>.</param>
    /// <param name="rawAllowed">Raw value of <c>gframework_arch.allowed_namespaces</c>.</param>
    /// <returns>The compiled <see cref="NamespaceRuleSet" />.</returns>
    public static NamespaceRuleSet Parse(string? rawForbidden, string? rawAllowed)
    {
        if (string.IsNullOrWhiteSpace(rawForbidden) && string.IsNullOrWhiteSpace(rawAllowed))
        {
            return Empty;
        }

        var invalid = ImmutableArray.CreateBuilder<(string OptionKey, string InvalidValue)>();
        var forbidden = ParseList(rawForbidden, AnalyzerOptionKeys.ForbiddenNamespaces, invalid);
        var allowed = ParseList(rawAllowed, AnalyzerOptionKeys.AllowedNamespaces, invalid);

        return new NamespaceRuleSet(forbidden, allowed, invalid.ToImmutable());
    }

    /// <summary>
    ///     Evaluates whether <paramref name="namespaceName" /> is forbidden by this rule set.
    /// </summary>
    /// <param name="namespaceName">The full dot-separated namespace to test.</param>
    /// <param name="matchedPattern">The matched forbidden pattern raw text when forbidden.</param>
    /// <returns><see langword="true" /> when the namespace matches a forbidden rule and no allowed exception.</returns>
    public bool TryGetForbiddenPattern(string namespaceName, out string matchedPattern)
    {
        matchedPattern = string.Empty;
        if (!HasForbiddenPatterns || string.IsNullOrEmpty(namespaceName))
        {
            return false;
        }

        foreach (var allowed in Allowed)
        {
            if (allowed.IsMatch(namespaceName))
            {
                return false;
            }
        }

        foreach (var forbidden in Forbidden)
        {
            if (forbidden.IsMatch(namespaceName))
            {
                matchedPattern = forbidden.Raw;
                return true;
            }
        }

        return false;
    }

    private static ImmutableArray<NamespacePattern> ParseList(
        string? rawList,
        string optionKey,
        ImmutableArray<(string OptionKey, string InvalidValue)>.Builder invalid)
    {
        if (string.IsNullOrWhiteSpace(rawList))
        {
            return [];
        }

        var tokens = rawList!.Split(Separators);
        var patterns = ImmutableArray.CreateBuilder<NamespacePattern>(tokens.Length);

        foreach (var token in tokens)
        {
            var trimmed = token.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            if (NamespacePattern.TryParse(trimmed, out var pattern) && pattern is not null)
            {
                patterns.Add(pattern);
            }
            else
            {
                invalid.Add((optionKey, trimmed));
            }
        }

        return patterns.ToImmutable();
    }
}
