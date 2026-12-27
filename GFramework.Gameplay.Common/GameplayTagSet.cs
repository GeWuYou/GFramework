// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Common;

/// <summary>
///     A reference-counted, stackable container of <see cref="GameplayTag" /> values supporting O(1) exact and
///     hierarchical queries.
/// </summary>
/// <remarks>
///     Adding a descendant tag such as <c>Status.Debuff.Burn</c> makes hierarchical lookups (<see cref="HasTag" />,
///     <see cref="HasAny(GameplayTagSet)" />, <see cref="HasAll(GameplayTagSet)" />) succeed for
///     <c>Status</c>, <c>Status.Debuff</c>, and <c>Status.Debuff.Burn</c>, while <see cref="HasExactTag" /> and
///     <see cref="GetCount" /> inspect only explicitly added tags. This container has no internal locks; drive it
///     from the owning simulation thread.
/// </remarks>
public sealed class GameplayTagSet
{
    private readonly Dictionary<GameplayTag, TagEntry> _exactEntries = [];
    private readonly Dictionary<GameplayTag, int> _hierarchicalCounts = [];
    private int _totalCount;

    [StructLayout(LayoutKind.Auto)]
    private struct TagEntry
    {
        /// <summary>Gets or sets the exact stack count for the tag.</summary>
        public int Count;

        /// <summary>Gets or sets the cached ancestor tags for O(1) hierarchical reference updates.</summary>
        public GameplayTag[] Ancestors;
    }

    /// <summary>Initializes an empty <see cref="GameplayTagSet" />.</summary>
    public GameplayTagSet()
    {
    }

    /// <summary>Initializes a <see cref="GameplayTagSet" /> with one stack of each tag in <paramref name="tags" />.</summary>
    /// <param name="tags">Initial tags to add.</param>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public GameplayTagSet(IEnumerable<GameplayTag> tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        foreach (var tag in tags)
        {
            Add(tag);
        }
    }

    /// <summary>Initializes a <see cref="GameplayTagSet" /> with one stack of each tag in <paramref name="tags" />.</summary>
    /// <param name="tags">Initial tags to add.</param>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public GameplayTagSet(ReadOnlySpan<GameplayTag> tags)
    {
        for (var i = 0; i < tags.Length; i++)
        {
            Add(tags[i]);
        }
    }

    /// <summary>Initializes a <see cref="GameplayTagSet" /> with one stack of each tag in <paramref name="tags" />.</summary>
    /// <param name="tags">Initial tags to add.</param>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public GameplayTagSet(GameplayTag[] tags)
        : this((tags ?? throw new ArgumentNullException(nameof(tags))).AsSpan())
    {
    }

    /// <summary>Gets the number of distinct explicitly added tags currently present.</summary>
    public int Count => _exactEntries.Count;

    /// <summary>Gets the total reference count summed across all explicitly added tags.</summary>
    public int TotalCount => _totalCount;

    /// <summary>Gets a value indicating whether the container holds no tags.</summary>
    public bool IsEmpty => _exactEntries.Count == 0;

    /// <summary>Gets a live read-only view of all distinct explicitly added tags currently present.</summary>
    public IReadOnlyCollection<GameplayTag> Tags => _exactEntries.Keys;

    /// <summary>Adds one reference count stack of <paramref name="tag" /> to the set.</summary>
    /// <param name="tag">The non-empty tag to add.</param>
    /// <returns>The updated reference count for <paramref name="tag" />.</returns>
    /// <exception cref="ArgumentException"><paramref name="tag" /> is empty.</exception>
    /// <exception cref="OverflowException">Adding one stack would overflow <see cref="int" />.</exception>
    public int Add(GameplayTag tag) => Add(tag, 1);

    /// <summary>Adds <paramref name="count" /> reference count stacks of <paramref name="tag" /> to the set.</summary>
    /// <param name="tag">The non-empty tag to add.</param>
    /// <param name="count">The positive number of stacks to add.</param>
    /// <returns>The updated reference count for <paramref name="tag" />.</returns>
    /// <exception cref="ArgumentException"><paramref name="tag" /> is empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count" /> is less than 1.</exception>
    /// <exception cref="OverflowException">Adding <paramref name="count" /> stacks would overflow <see cref="int" />.</exception>
    public int Add(GameplayTag tag, int count)
    {
        ValidateNonEmptyTag(tag, nameof(tag));
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);

        var nextTotal = checked(_totalCount + count);
        if (_exactEntries.TryGetValue(tag, out var entry))
        {
            entry.Count += count;
            _exactEntries[tag] = entry;
            IncrementHierarchical(tag, entry.Ancestors, count);
            _totalCount = nextTotal;
            return entry.Count;
        }

        var ancestors = BuildAncestors(tag);
        _exactEntries[tag] = new TagEntry { Count = count, Ancestors = ancestors };
        IncrementHierarchical(tag, ancestors, count);
        _totalCount = nextTotal;
        return count;
    }

    /// <summary>Removes one reference count stack of <paramref name="tag" /> if present.</summary>
    /// <param name="tag">The tag to decrement.</param>
    /// <returns><see langword="true" /> if <paramref name="tag" /> was present and decremented; otherwise <see langword="false" />.</returns>
    public bool Remove(GameplayTag tag) => Remove(tag, 1) > 0;

    /// <summary>Removes up to <paramref name="count" /> reference count stacks of <paramref name="tag" />.</summary>
    /// <param name="tag">The tag to decrement.</param>
    /// <param name="count">The positive number of stacks to remove.</param>
    /// <returns>The actual number of stacks removed (<c>0</c> if <paramref name="tag" /> was absent).</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count" /> is less than 1.</exception>
    public int Remove(GameplayTag tag, int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        if (tag.IsEmpty || !_exactEntries.TryGetValue(tag, out var entry))
        {
            return 0;
        }

        var removed = Math.Min(entry.Count, count);
        var remaining = entry.Count - removed;
        if (remaining == 0)
        {
            _exactEntries.Remove(tag);
        }
        else
        {
            entry.Count = remaining;
            _exactEntries[tag] = entry;
        }

        DecrementHierarchical(tag, entry.Ancestors, removed);
        _totalCount -= removed;
        return removed;
    }

    /// <summary>Removes all stacks of <paramref name="tag" /> regardless of its current reference count.</summary>
    /// <param name="tag">The tag to remove completely.</param>
    /// <returns><see langword="true" /> if <paramref name="tag" /> was present and removed; otherwise <see langword="false" />.</returns>
    public bool RemoveAll(GameplayTag tag)
    {
        if (tag.IsEmpty || !_exactEntries.TryGetValue(tag, out var entry))
        {
            return false;
        }

        _exactEntries.Remove(tag);
        DecrementHierarchical(tag, entry.Ancestors, entry.Count);
        _totalCount -= entry.Count;
        return true;
    }

    /// <summary>Removes all tags and resets all reference counts to zero.</summary>
    public void Clear()
    {
        _exactEntries.Clear();
        _hierarchicalCounts.Clear();
        _totalCount = 0;
    }

    /// <summary>Gets the exact reference count of <paramref name="tag" /> (excluding descendants).</summary>
    /// <param name="tag">The tag to query.</param>
    /// <returns>The exact stack count, or <c>0</c> if <paramref name="tag" /> is empty or absent.</returns>
    public int GetCount(GameplayTag tag) =>
        !tag.IsEmpty && _exactEntries.TryGetValue(tag, out var entry) ? entry.Count : 0;

    /// <summary>Gets the total reference count matching <paramref name="tag" /> and all of its descendants.</summary>
    /// <param name="tag">The tag or ancestor tag to query.</param>
    /// <returns>The hierarchical stack count, or <c>0</c> if <paramref name="tag" /> is empty or unmatched.</returns>
    public int GetHierarchicalCount(GameplayTag tag) =>
        !tag.IsEmpty && _hierarchicalCounts.TryGetValue(tag, out var count) ? count : 0;

    /// <summary>Determines whether <paramref name="tag" /> was explicitly added to the set.</summary>
    /// <param name="tag">The tag to check.</param>
    /// <returns><see langword="true" /> if <paramref name="tag" /> is explicitly present; otherwise <see langword="false" />.</returns>
    public bool HasExactTag(GameplayTag tag) => !tag.IsEmpty && _exactEntries.ContainsKey(tag);

    /// <summary>
    ///     Determines whether <paramref name="tag" /> or any of its descendants is currently present in the set.
    /// </summary>
    /// <param name="tag">The tag or ancestor tag to check.</param>
    /// <returns><see langword="true" /> if the tag or any descendant is present; otherwise <see langword="false" />.</returns>
    public bool HasTag(GameplayTag tag) => !tag.IsEmpty && _hierarchicalCounts.ContainsKey(tag);

    /// <summary>Determines whether this set hierarchically matches at least one tag present in <paramref name="other" />.</summary>
    /// <param name="other">The tag set whose tags are tested.</param>
    /// <returns><see langword="true" /> if any tag in <paramref name="other" /> is matched; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="other" /> is <see langword="null" />.</exception>
    public bool HasAny(GameplayTagSet other)
    {
        ArgumentNullException.ThrowIfNull(other);
        foreach (var tag in other._exactEntries.Keys)
        {
            if (HasTag(tag))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether this set hierarchically matches at least one tag in <paramref name="tags" />.</summary>
    /// <param name="tags">The candidate tags to test.</param>
    /// <returns><see langword="true" /> if any tag in <paramref name="tags" /> is matched; otherwise <see langword="false" />.</returns>
    public bool HasAny(ReadOnlySpan<GameplayTag> tags)
    {
        for (var i = 0; i < tags.Length; i++)
        {
            if (HasTag(tags[i]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether this set hierarchically matches at least one tag in <paramref name="tags" />.</summary>
    /// <param name="tags">The candidate tags to test.</param>
    /// <returns><see langword="true" /> if any tag in <paramref name="tags" /> is matched; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    public bool HasAny(GameplayTag[] tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        return HasAny(tags.AsSpan());
    }

    /// <summary>Determines whether this set hierarchically matches at least one tag in <paramref name="tags" />.</summary>
    /// <param name="tags">The candidate tags to test.</param>
    /// <returns><see langword="true" /> if any tag in <paramref name="tags" /> is matched; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    public bool HasAny(IEnumerable<GameplayTag> tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        foreach (var tag in tags)
        {
            if (HasTag(tag))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether this set hierarchically matches every tag present in <paramref name="other" />.</summary>
    /// <param name="other">The tag set whose tags must all be matched.</param>
    /// <returns>
    ///     <see langword="true" /> if every tag in <paramref name="other" /> is matched (including when
    ///     <paramref name="other" /> is empty); otherwise <see langword="false" />.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="other" /> is <see langword="null" />.</exception>
    public bool HasAll(GameplayTagSet other)
    {
        ArgumentNullException.ThrowIfNull(other);
        foreach (var tag in other._exactEntries.Keys)
        {
            if (!HasTag(tag))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether this set hierarchically matches every tag in <paramref name="tags" />.</summary>
    /// <param name="tags">The tags that must all be matched.</param>
    /// <returns>
    ///     <see langword="true" /> if every tag in <paramref name="tags" /> is matched (including when empty);
    ///     otherwise <see langword="false" />.
    /// </returns>
    public bool HasAll(ReadOnlySpan<GameplayTag> tags)
    {
        for (var i = 0; i < tags.Length; i++)
        {
            if (!HasTag(tags[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether this set hierarchically matches every tag in <paramref name="tags" />.</summary>
    /// <param name="tags">The tags that must all be matched.</param>
    /// <returns>
    ///     <see langword="true" /> if every tag in <paramref name="tags" /> is matched (including when empty);
    ///     otherwise <see langword="false" />.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    public bool HasAll(GameplayTag[] tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        return HasAll(tags.AsSpan());
    }

    /// <summary>Determines whether this set hierarchically matches every tag in <paramref name="tags" />.</summary>
    /// <param name="tags">The tags that must all be matched.</param>
    /// <returns>
    ///     <see langword="true" /> if every tag in <paramref name="tags" /> is matched (including when empty);
    ///     otherwise <see langword="false" />.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    public bool HasAll(IEnumerable<GameplayTag> tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        foreach (var tag in tags)
        {
            if (!HasTag(tag))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Captures a deterministic, ordinal-sorted snapshot array of distinct explicitly added tags.</summary>
    /// <returns>An independent array containing the current distinct tags in ordinal order.</returns>
    public GameplayTag[] ToTagArray()
    {
        if (_exactEntries.Count == 0)
        {
            return [];
        }

        var result = new GameplayTag[_exactEntries.Count];
        var index = 0;
        foreach (var tag in _exactEntries.Keys)
        {
            result[index++] = tag;
        }

        Array.Sort(result);
        return result;
    }

    /// <summary>Captures an immutable snapshot dictionary mapping each distinct tag to its current reference count.</summary>
    /// <returns>A read-only snapshot of exact tag counts.</returns>
    public IReadOnlyDictionary<GameplayTag, int> CaptureSnapshot()
    {
        var copy = new Dictionary<GameplayTag, int>(_exactEntries.Count);
        foreach (var pair in _exactEntries)
        {
            copy[pair.Key] = pair.Value.Count;
        }

        return new ReadOnlyDictionary<GameplayTag, int>(copy);
    }

    private void IncrementHierarchical(GameplayTag tag, GameplayTag[] ancestors, int delta)
    {
        AddHierarchicalCount(tag, delta);
        for (var i = 0; i < ancestors.Length; i++)
        {
            AddHierarchicalCount(ancestors[i], delta);
        }
    }

    private void DecrementHierarchical(GameplayTag tag, GameplayTag[] ancestors, int delta)
    {
        SubtractHierarchicalCount(tag, delta);
        for (var i = 0; i < ancestors.Length; i++)
        {
            SubtractHierarchicalCount(ancestors[i], delta);
        }
    }

    private void AddHierarchicalCount(GameplayTag tag, int delta)
    {
        _hierarchicalCounts.TryGetValue(tag, out var current);
        _hierarchicalCounts[tag] = current + delta;
    }

    private void SubtractHierarchicalCount(GameplayTag tag, int delta)
    {
        if (!_hierarchicalCounts.TryGetValue(tag, out var current))
        {
            return;
        }

        var next = current - delta;
        if (next <= 0)
        {
            _hierarchicalCounts.Remove(tag);
        }
        else
        {
            _hierarchicalCounts[tag] = next;
        }
    }

    private static GameplayTag[] BuildAncestors(GameplayTag tag)
    {
        var depth = tag.Depth;
        if (depth <= 1)
        {
            return [];
        }

        var ancestors = new GameplayTag[depth - 1];
        var current = tag.Parent;
        for (var i = 0; i < ancestors.Length; i++)
        {
            ancestors[i] = current;
            current = current.Parent;
        }

        return ancestors;
    }

    private static void ValidateNonEmptyTag(GameplayTag tag, string paramName)
    {
        if (tag.IsEmpty)
        {
            throw new ArgumentException("Gameplay tag cannot be empty.", paramName);
        }
    }
}
