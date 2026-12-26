// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Common;

/// <summary>
///     Fluent builder for composing an immutable <see cref="GameplayTagQuery" /> from <c>RequireAll</c>,
///     <c>RequireAny</c>, <c>BlockAny</c>, and nested sub-queries.
/// </summary>
public sealed class GameplayTagQueryBuilder
{
    private readonly List<GameplayTag> _requireAll = [];
    private readonly List<GameplayTag> _requireAny = [];
    private readonly List<GameplayTag> _blockAny = [];
    private readonly List<GameplayTagQuery> _subQueries = [];

    /// <summary>Adds a tag that must be hierarchically present.</summary>
    /// <param name="tag">The required non-empty tag.</param>
    /// <returns>This builder for fluent chaining.</returns>
    /// <exception cref="ArgumentException"><paramref name="tag" /> is empty.</exception>
    public GameplayTagQueryBuilder RequireAll(GameplayTag tag)
    {
        ValidateNonEmpty(tag, nameof(tag));
        _requireAll.Add(tag);
        return this;
    }

    /// <summary>Adds tags that must all be hierarchically present.</summary>
    /// <param name="tags">The required tags.</param>
    /// <returns>This builder for fluent chaining.</returns>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public GameplayTagQueryBuilder RequireAll(ReadOnlySpan<GameplayTag> tags)
    {
        AddValidated(_requireAll, tags, nameof(tags));
        return this;
    }

    /// <summary>Adds tags that must all be hierarchically present.</summary>
    /// <param name="tags">The required tags.</param>
    /// <returns>This builder for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public GameplayTagQueryBuilder RequireAll(GameplayTag[] tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        AddValidated(_requireAll, tags.AsSpan(), nameof(tags));
        return this;
    }

    /// <summary>Adds tags that must all be hierarchically present.</summary>
    /// <param name="tags">The required tags.</param>
    /// <returns>This builder for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public GameplayTagQueryBuilder RequireAll(IEnumerable<GameplayTag> tags)
    {
        AddValidated(_requireAll, tags, nameof(tags));
        return this;
    }

    /// <summary>Adds a tag to the <c>RequireAny</c> clause (at least one tag in the clause must match).</summary>
    /// <param name="tag">The candidate non-empty tag.</param>
    /// <returns>This builder for fluent chaining.</returns>
    /// <exception cref="ArgumentException"><paramref name="tag" /> is empty.</exception>
    public GameplayTagQueryBuilder RequireAny(GameplayTag tag)
    {
        ValidateNonEmpty(tag, nameof(tag));
        _requireAny.Add(tag);
        return this;
    }

    /// <summary>Adds tags to the <c>RequireAny</c> clause (at least one tag in the clause must match).</summary>
    /// <param name="tags">The candidate tags.</param>
    /// <returns>This builder for fluent chaining.</returns>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public GameplayTagQueryBuilder RequireAny(ReadOnlySpan<GameplayTag> tags)
    {
        AddValidated(_requireAny, tags, nameof(tags));
        return this;
    }

    /// <summary>Adds tags to the <c>RequireAny</c> clause (at least one tag in the clause must match).</summary>
    /// <param name="tags">The candidate tags.</param>
    /// <returns>This builder for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public GameplayTagQueryBuilder RequireAny(GameplayTag[] tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        AddValidated(_requireAny, tags.AsSpan(), nameof(tags));
        return this;
    }

    /// <summary>Adds tags to the <c>RequireAny</c> clause (at least one tag in the clause must match).</summary>
    /// <param name="tags">The candidate tags.</param>
    /// <returns>This builder for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public GameplayTagQueryBuilder RequireAny(IEnumerable<GameplayTag> tags)
    {
        AddValidated(_requireAny, tags, nameof(tags));
        return this;
    }

    /// <summary>Adds a tag that must not be hierarchically present.</summary>
    /// <param name="tag">The blocked non-empty tag.</param>
    /// <returns>This builder for fluent chaining.</returns>
    /// <exception cref="ArgumentException"><paramref name="tag" /> is empty.</exception>
    public GameplayTagQueryBuilder BlockAny(GameplayTag tag)
    {
        ValidateNonEmpty(tag, nameof(tag));
        _blockAny.Add(tag);
        return this;
    }

    /// <summary>Adds tags of which none may be hierarchically present.</summary>
    /// <param name="tags">The blocked tags.</param>
    /// <returns>This builder for fluent chaining.</returns>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public GameplayTagQueryBuilder BlockAny(ReadOnlySpan<GameplayTag> tags)
    {
        AddValidated(_blockAny, tags, nameof(tags));
        return this;
    }

    /// <summary>Adds tags of which none may be hierarchically present.</summary>
    /// <param name="tags">The blocked tags.</param>
    /// <returns>This builder for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public GameplayTagQueryBuilder BlockAny(GameplayTag[] tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        AddValidated(_blockAny, tags.AsSpan(), nameof(tags));
        return this;
    }

    /// <summary>Adds tags of which none may be hierarchically present.</summary>
    /// <param name="tags">The blocked tags.</param>
    /// <returns>This builder for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public GameplayTagQueryBuilder BlockAny(IEnumerable<GameplayTag> tags)
    {
        AddValidated(_blockAny, tags, nameof(tags));
        return this;
    }

    /// <summary>Adds a nested sub-query that must also match alongside the builder's clauses.</summary>
    /// <param name="query">The sub-query to conjoin.</param>
    /// <returns>This builder for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="query" /> is <see langword="null" />.</exception>
    public GameplayTagQueryBuilder WithSubQuery(GameplayTagQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        _subQueries.Add(query);
        return this;
    }

    /// <summary>Builds an immutable <see cref="GameplayTagQuery" /> from the accumulated clauses and sub-queries.</summary>
    /// <returns>An immutable <see cref="GameplayTagQuery" />.</returns>
    public GameplayTagQuery Build()
    {
        var hasClause = _requireAll.Count > 0 || _requireAny.Count > 0 || _blockAny.Count > 0;
        var clause = hasClause
            ? GameplayTagQuery.Create(
                CollectionsMarshal.AsSpan(_requireAll),
                CollectionsMarshal.AsSpan(_requireAny),
                CollectionsMarshal.AsSpan(_blockAny))
            : GameplayTagQuery.Empty;

        if (_subQueries.Count == 0)
        {
            return clause;
        }

        if (!hasClause)
        {
            return GameplayTagQuery.All(CollectionsMarshal.AsSpan(_subQueries));
        }

        var combined = new GameplayTagQuery[_subQueries.Count + 1];
        combined[0] = clause;
        for (var i = 0; i < _subQueries.Count; i++)
        {
            combined[i + 1] = _subQueries[i];
        }

        return GameplayTagQuery.All(combined);
    }

    private static void AddValidated(List<GameplayTag> target, ReadOnlySpan<GameplayTag> tags, string paramName)
    {
        for (var i = 0; i < tags.Length; i++)
        {
            ValidateNonEmpty(tags[i], paramName);
        }

        for (var i = 0; i < tags.Length; i++)
        {
            target.Add(tags[i]);
        }
    }

    private static void AddValidated(List<GameplayTag> target, IEnumerable<GameplayTag> tags, string paramName)
    {
        ArgumentNullException.ThrowIfNull(tags, paramName);
        var staging = new List<GameplayTag>();
        foreach (var tag in tags)
        {
            ValidateNonEmpty(tag, paramName);
            staging.Add(tag);
        }

        target.AddRange(staging);
    }

    private static void ValidateNonEmpty(GameplayTag tag, string paramName)
    {
        if (tag.IsEmpty)
        {
            throw new ArgumentException("Gameplay tag query clauses cannot contain empty tags.", paramName);
        }
    }
}
