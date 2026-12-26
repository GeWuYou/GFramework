// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Common;

/// <summary>
///     Represents an immutable, canonical dot-separated hierarchical gameplay tag (for example,
///     <c>Status.Debuff.Burn</c>).
/// </summary>
/// <remarks>
///     Tag comparisons are case-sensitive ordinal comparisons. Segments must be non-empty and contain only
///     ASCII letters, digits, underscores (<c>_</c>), or hyphens (<c>-</c>). A default-initialized tag has
///     <see cref="IsEmpty" /> equal to <see langword="true" /> and never matches any tag under
///     <see cref="Matches" /> or <see cref="MatchesExact" />.
/// </remarks>
[StructLayout(LayoutKind.Auto)]
public readonly struct GameplayTag : IEquatable<GameplayTag>, IComparable<GameplayTag>
{
    private readonly string? _value;

    /// <summary>Gets the empty (unset) gameplay tag.</summary>
    public static GameplayTag Empty => default;

    /// <summary>Initializes a new <see cref="GameplayTag" /> from a validated canonical tag string.</summary>
    /// <param name="value">Dot-separated hierarchical tag string.</param>
    /// <exception cref="ArgumentNullException"><paramref name="value" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="value" /> is empty, contains whitespace, has leading/trailing/consecutive dots,
    ///     or contains characters outside ASCII letters, digits, <c>_</c>, and <c>-</c>.
    /// </exception>
    public GameplayTag(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!IsValid(value.AsSpan()))
        {
            throw new ArgumentException(
                "Gameplay tag must consist of non-empty dot-separated ASCII identifier segments.",
                nameof(value));
        }

        _value = value;
    }

    private GameplayTag(string validatedValue, bool validated)
    {
        _ = validated;
        _value = validatedValue;
    }

    /// <summary>Gets the canonical tag string, or <see cref="string.Empty" /> when <see cref="IsEmpty" /> is <see langword="true" />.</summary>
    public string Value => _value ?? string.Empty;

    /// <summary>Gets a value indicating whether this tag is empty (unset).</summary>
    public bool IsEmpty => string.IsNullOrEmpty(_value);

    /// <summary>
    ///     Gets the number of hierarchical segments in this tag (<c>0</c> for <see cref="Empty" />,
    ///     <c>1</c> for a root tag, <c>3</c> for <c>A.B.C</c>).
    /// </summary>
    public int Depth
    {
        get
        {
            if (string.IsNullOrEmpty(_value))
            {
                return 0;
            }

            var depth = 1;
            var span = _value.AsSpan();
            for (var i = 0; i < span.Length; i++)
            {
                if (span[i] == '.')
                {
                    depth++;
                }
            }

            return depth;
        }
    }

    /// <summary>
    ///     Gets the immediate parent tag, or <see cref="Empty" /> if this tag is empty or a root segment.
    /// </summary>
    public GameplayTag Parent
    {
        get
        {
            if (string.IsNullOrEmpty(_value))
            {
                return Empty;
            }

            var lastDot = _value.LastIndexOf('.');
            return lastDot < 0 ? Empty : new GameplayTag(_value[..lastDot], validated: true);
        }
    }

    /// <summary>
    ///     Validates whether <paramref name="value" /> is a well-formed canonical gameplay tag without allocating.
    /// </summary>
    /// <param name="value">The candidate character span.</param>
    /// <returns><see langword="true" /> if <paramref name="value" /> is a valid gameplay tag; otherwise <see langword="false" />.</returns>
    public static bool IsValid(ReadOnlySpan<char> value)
    {
        if (value.IsEmpty)
        {
            return false;
        }

        var segmentLength = 0;
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (c == '.')
            {
                if (segmentLength == 0)
                {
                    return false;
                }

                segmentLength = 0;
                continue;
            }

            if (!IsValidSegmentChar(c))
            {
                return false;
            }

            segmentLength++;
        }

        return segmentLength > 0;
    }

    /// <summary>
    ///     Attempts to parse a gameplay tag from a string without allocating on either success or failure.
    /// </summary>
    /// <param name="value">The candidate tag string.</param>
    /// <param name="tag">When this method returns <see langword="true" />, contains the parsed tag; otherwise <see cref="Empty" />.</param>
    /// <returns><see langword="true" /> if parsing succeeded; otherwise <see langword="false" />.</returns>
    public static bool TryParse(string? value, out GameplayTag tag)
    {
        if (value is null || !IsValid(value.AsSpan()))
        {
            tag = Empty;
            return false;
        }

        tag = new GameplayTag(value, validated: true);
        return true;
    }

    /// <summary>
    ///     Attempts to parse a gameplay tag from a character span, validating without allocation before materializing a valid tag.
    /// </summary>
    /// <param name="value">The candidate tag span.</param>
    /// <param name="tag">When this method returns <see langword="true" />, contains the parsed tag; otherwise <see cref="Empty" />.</param>
    /// <returns><see langword="true" /> if parsing succeeded; otherwise <see langword="false" />.</returns>
    public static bool TryParse(ReadOnlySpan<char> value, out GameplayTag tag)
    {
        if (!IsValid(value))
        {
            tag = Empty;
            return false;
        }

        tag = new GameplayTag(value.ToString(), validated: true);
        return true;
    }

    /// <summary>Parses a canonical gameplay tag from a string.</summary>
    /// <param name="value">The tag string to parse.</param>
    /// <returns>The parsed <see cref="GameplayTag" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value" /> is <see langword="null" />.</exception>
    /// <exception cref="FormatException"><paramref name="value" /> is not a valid canonical gameplay tag.</exception>
    public static GameplayTag Parse(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!TryParse(value, out var tag))
        {
            throw new FormatException(
                "Gameplay tag must consist of non-empty dot-separated ASCII identifier segments.");
        }

        return tag;
    }

    /// <summary>Parses a canonical gameplay tag from a character span.</summary>
    /// <param name="value">The character span to parse.</param>
    /// <returns>The parsed <see cref="GameplayTag" />.</returns>
    /// <exception cref="FormatException"><paramref name="value" /> is not a valid canonical gameplay tag.</exception>
    public static GameplayTag Parse(ReadOnlySpan<char> value)
    {
        if (!TryParse(value, out var tag))
        {
            throw new FormatException(
                "Gameplay tag must consist of non-empty dot-separated ASCII identifier segments.");
        }

        return tag;
    }

    /// <summary>
    ///     Determines whether this tag hierarchically matches <paramref name="other" /> (that is, this tag is equal to
    ///     or a descendant of <paramref name="other" />).
    /// </summary>
    /// <param name="other">The target tag or ancestor tag to match against.</param>
    /// <returns>
    ///     <see langword="true" /> if neither tag is empty and this tag equals or descends from <paramref name="other" />;
    ///     otherwise <see langword="false" />.
    /// </returns>
    public bool Matches(GameplayTag other) => MatchesExact(other) || IsDescendantOf(other);

    /// <summary>
    ///     Determines whether this tag is non-empty and exactly equals <paramref name="other" /> using ordinal comparison.
    /// </summary>
    /// <param name="other">The tag to compare against.</param>
    /// <returns>
    ///     <see langword="true" /> if this tag is non-empty and has the exact same canonical value as <paramref name="other" />;
    ///     otherwise <see langword="false" />.
    /// </returns>
    public bool MatchesExact(GameplayTag other) =>
        !string.IsNullOrEmpty(_value)
        && string.Equals(_value, other._value, StringComparison.Ordinal);

    /// <summary>
    ///     Determines whether this tag is the immediate parent of <paramref name="other" />.
    /// </summary>
    /// <param name="other">The potential direct child tag.</param>
    /// <returns><see langword="true" /> if <paramref name="other" /> has this tag as its immediate parent; otherwise <see langword="false" />.</returns>
    public bool IsParentOf(GameplayTag other)
    {
        if (!other.IsDescendantOf(this))
        {
            return false;
        }

        var remainder = other._value!.AsSpan(_value!.Length + 1);
        return remainder.IndexOf('.') < 0;
    }

    /// <summary>
    ///     Determines whether this tag is a strict ancestor of <paramref name="other" />.
    /// </summary>
    /// <param name="other">The potential descendant tag.</param>
    /// <returns><see langword="true" /> if <paramref name="other" /> strictly descends from this tag; otherwise <see langword="false" />.</returns>
    public bool IsAncestorOf(GameplayTag other) => other.IsDescendantOf(this);

    /// <summary>
    ///     Determines whether this tag is a strict descendant of <paramref name="other" />.
    /// </summary>
    /// <param name="other">The potential ancestor tag.</param>
    /// <returns>
    ///     <see langword="true" /> if neither tag is empty and this tag is strictly nested beneath <paramref name="other" />;
    ///     otherwise <see langword="false" />.
    /// </returns>
    public bool IsDescendantOf(GameplayTag other)
    {
        if (string.IsNullOrEmpty(_value) || string.IsNullOrEmpty(other._value))
        {
            return false;
        }

        var otherValue = other._value;
        return _value.Length > otherValue.Length
            && _value[otherValue.Length] == '.'
            && _value.AsSpan().StartsWith(otherValue.AsSpan(), StringComparison.Ordinal);
    }

    /// <summary>Returns the canonical string representation of this tag.</summary>
    /// <returns>The canonical tag value, or <see cref="string.Empty" /> when empty.</returns>
    public override string ToString() => Value;

    /// <summary>Determines whether this tag equals <paramref name="other" /> using ordinal string comparison.</summary>
    /// <param name="other">The tag to compare.</param>
    /// <returns><see langword="true" /> if both tags have the same canonical value; otherwise <see langword="false" />.</returns>
    public bool Equals(GameplayTag other) => string.Equals(Value, other.Value, StringComparison.Ordinal);

    /// <summary>Determines whether this tag equals <paramref name="obj" />.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns><see langword="true" /> if <paramref name="obj" /> is a <see cref="GameplayTag" /> with the same value; otherwise <see langword="false" />.</returns>
    public override bool Equals(object? obj) => obj is GameplayTag other && Equals(other);

    /// <summary>Returns an ordinal hash code for this tag.</summary>
    /// <returns>The ordinal hash code of <see cref="Value" />.</returns>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    /// <summary>Compares this tag to <paramref name="other" /> using ordinal string ordering.</summary>
    /// <param name="other">The tag to compare against.</param>
    /// <returns>A signed integer indicating the relative ordinal order of this tag and <paramref name="other" />.</returns>
    public int CompareTo(GameplayTag other) => string.CompareOrdinal(Value, other.Value);

    /// <summary>Determines whether two tags are equal.</summary>
    /// <param name="left">The left tag.</param>
    /// <param name="right">The right tag.</param>
    /// <returns><see langword="true" /> if the tags are equal; otherwise <see langword="false" />.</returns>
    public static bool operator ==(GameplayTag left, GameplayTag right) => left.Equals(right);

    /// <summary>Determines whether two tags are not equal.</summary>
    /// <param name="left">The left tag.</param>
    /// <param name="right">The right tag.</param>
    /// <returns><see langword="true" /> if the tags differ; otherwise <see langword="false" />.</returns>
    public static bool operator !=(GameplayTag left, GameplayTag right) => !left.Equals(right);

    /// <summary>Determines whether <paramref name="left" /> precedes <paramref name="right" /> in ordinal order.</summary>
    /// <param name="left">The left tag.</param>
    /// <param name="right">The right tag.</param>
    /// <returns><see langword="true" /> if <paramref name="left" /> is less than <paramref name="right" />; otherwise <see langword="false" />.</returns>
    public static bool operator <(GameplayTag left, GameplayTag right) => left.CompareTo(right) < 0;

    /// <summary>Determines whether <paramref name="left" /> precedes or equals <paramref name="right" /> in ordinal order.</summary>
    /// <param name="left">The left tag.</param>
    /// <param name="right">The right tag.</param>
    /// <returns><see langword="true" /> if <paramref name="left" /> is less than or equal to <paramref name="right" />; otherwise <see langword="false" />.</returns>
    public static bool operator <=(GameplayTag left, GameplayTag right) => left.CompareTo(right) <= 0;

    /// <summary>Determines whether <paramref name="left" /> follows <paramref name="right" /> in ordinal order.</summary>
    /// <param name="left">The left tag.</param>
    /// <param name="right">The right tag.</param>
    /// <returns><see langword="true" /> if <paramref name="left" /> is greater than <paramref name="right" />; otherwise <see langword="false" />.</returns>
    public static bool operator >(GameplayTag left, GameplayTag right) => left.CompareTo(right) > 0;

    /// <summary>Determines whether <paramref name="left" /> follows or equals <paramref name="right" /> in ordinal order.</summary>
    /// <param name="left">The left tag.</param>
    /// <param name="right">The right tag.</param>
    /// <returns><see langword="true" /> if <paramref name="left" /> is greater than or equal to <paramref name="right" />; otherwise <see langword="false" />.</returns>
    public static bool operator >=(GameplayTag left, GameplayTag right) => left.CompareTo(right) >= 0;

    private static bool IsValidSegmentChar(char c) =>
        char.IsAsciiLetterOrDigit(c) || c == '_' || c == '-';
}
