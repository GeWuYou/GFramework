// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Common;

/// <summary>
///     An immutable, NativeAOT-compatible composable query over <see cref="GameplayTagSet" /> supporting
///     <c>RequireAll</c>, <c>RequireAny</c>, <c>BlockAny</c>, and boolean combinators (<see cref="And(GameplayTagQuery)" />,
///     <see cref="Or(GameplayTagQuery)" />, <see cref="Not()" />).
/// </summary>
public sealed class GameplayTagQuery
{
    private enum NodeKind
    {
        Clause,
        And,
        Or,
        Not,
    }

    private readonly NodeKind _kind;
    private readonly GameplayTag[] _requireAll;
    private readonly GameplayTag[] _requireAny;
    private readonly GameplayTag[] _blockAny;
    private readonly GameplayTagQuery[] _children;

    /// <summary>Gets an empty query that matches every non-null <see cref="GameplayTagSet" />.</summary>
    public static GameplayTagQuery Empty { get; } = new(NodeKind.Clause, [], [], [], []);

    private GameplayTagQuery(
        NodeKind kind,
        GameplayTag[] requireAll,
        GameplayTag[] requireAny,
        GameplayTag[] blockAny,
        GameplayTagQuery[] children)
    {
        _kind = kind;
        _requireAll = requireAll;
        _requireAny = requireAny;
        _blockAny = blockAny;
        _children = children;
    }

    /// <summary>Creates a new mutable <see cref="GameplayTagQueryBuilder" /> for composing queries fluently.</summary>
    /// <returns>A fresh <see cref="GameplayTagQueryBuilder" />.</returns>
    public static GameplayTagQueryBuilder CreateBuilder() => new();

    /// <summary>
    ///     Creates an immutable leaf query combining optional <c>RequireAll</c>, <c>RequireAny</c>, and <c>BlockAny</c> clauses.
    /// </summary>
    /// <param name="requireAll">Tags that must all be hierarchically present.</param>
    /// <param name="requireAny">Tags of which at least one must be hierarchically present (ignored when empty).</param>
    /// <param name="blockAny">Tags of which none may be hierarchically present.</param>
    /// <returns>An immutable <see cref="GameplayTagQuery" />.</returns>
    /// <exception cref="ArgumentException">Any supplied tag is empty.</exception>
    public static GameplayTagQuery Create(
        ReadOnlySpan<GameplayTag> requireAll = default,
        ReadOnlySpan<GameplayTag> requireAny = default,
        ReadOnlySpan<GameplayTag> blockAny = default)
    {
        var allCopy = CopyAndValidateTags(requireAll, nameof(requireAll));
        var anyCopy = CopyAndValidateTags(requireAny, nameof(requireAny));
        var blockCopy = CopyAndValidateTags(blockAny, nameof(blockAny));

        if (allCopy.Length == 0 && anyCopy.Length == 0 && blockCopy.Length == 0)
        {
            return Empty;
        }

        return new GameplayTagQuery(NodeKind.Clause, allCopy, anyCopy, blockCopy, []);
    }

    /// <summary>Creates a query requiring a single tag (or any descendant of it) to be present.</summary>
    /// <param name="tag">The required non-empty tag.</param>
    /// <returns>A query matching sets that contain <paramref name="tag" /> hierarchically.</returns>
    /// <exception cref="ArgumentException"><paramref name="tag" /> is empty.</exception>
    public static GameplayTagQuery Require(GameplayTag tag) => Create(requireAll: [tag]);

    /// <summary>Creates a query requiring every tag in <paramref name="tags" /> to be hierarchically present.</summary>
    /// <param name="tags">The required tags.</param>
    /// <returns>An immutable <see cref="GameplayTagQuery" />.</returns>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public static GameplayTagQuery RequireAll(ReadOnlySpan<GameplayTag> tags) => Create(requireAll: tags);

    /// <summary>Creates a query requiring every tag in <paramref name="tags" /> to be hierarchically present.</summary>
    /// <param name="tags">The required tags.</param>
    /// <returns>An immutable <see cref="GameplayTagQuery" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public static GameplayTagQuery RequireAll(GameplayTag[] tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        return Create(requireAll: tags.AsSpan());
    }

    /// <summary>Creates a query requiring every tag in <paramref name="tags" /> to be hierarchically present.</summary>
    /// <param name="tags">The required tags.</param>
    /// <returns>An immutable <see cref="GameplayTagQuery" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public static GameplayTagQuery RequireAll(IEnumerable<GameplayTag> tags)
    {
        var copy = CopyAndValidateTags(tags, nameof(tags));
        return copy.Length == 0 ? Empty : new GameplayTagQuery(NodeKind.Clause, copy, [], [], []);
    }

    /// <summary>Creates a query requiring at least one tag in <paramref name="tags" /> to be hierarchically present.</summary>
    /// <param name="tags">The candidate tags.</param>
    /// <returns>An immutable <see cref="GameplayTagQuery" />.</returns>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public static GameplayTagQuery RequireAny(ReadOnlySpan<GameplayTag> tags) => Create(requireAny: tags);

    /// <summary>Creates a query requiring at least one tag in <paramref name="tags" /> to be hierarchically present.</summary>
    /// <param name="tags">The candidate tags.</param>
    /// <returns>An immutable <see cref="GameplayTagQuery" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public static GameplayTagQuery RequireAny(GameplayTag[] tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        return Create(requireAny: tags.AsSpan());
    }

    /// <summary>Creates a query requiring at least one tag in <paramref name="tags" /> to be hierarchically present.</summary>
    /// <param name="tags">The candidate tags.</param>
    /// <returns>An immutable <see cref="GameplayTagQuery" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public static GameplayTagQuery RequireAny(IEnumerable<GameplayTag> tags)
    {
        var copy = CopyAndValidateTags(tags, nameof(tags));
        return copy.Length == 0 ? Empty : new GameplayTagQuery(NodeKind.Clause, [], copy, [], []);
    }

    /// <summary>Creates a query requiring that none of the tags in <paramref name="tags" /> are hierarchically present.</summary>
    /// <param name="tags">The blocked tags.</param>
    /// <returns>An immutable <see cref="GameplayTagQuery" />.</returns>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public static GameplayTagQuery BlockAny(ReadOnlySpan<GameplayTag> tags) => Create(blockAny: tags);

    /// <summary>Creates a query requiring that none of the tags in <paramref name="tags" /> are hierarchically present.</summary>
    /// <param name="tags">The blocked tags.</param>
    /// <returns>An immutable <see cref="GameplayTagQuery" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public static GameplayTagQuery BlockAny(GameplayTag[] tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        return Create(blockAny: tags.AsSpan());
    }

    /// <summary>Creates a query requiring that none of the tags in <paramref name="tags" /> are hierarchically present.</summary>
    /// <param name="tags">The blocked tags.</param>
    /// <returns>An immutable <see cref="GameplayTagQuery" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">Any tag in <paramref name="tags" /> is empty.</exception>
    public static GameplayTagQuery BlockAny(IEnumerable<GameplayTag> tags)
    {
        var copy = CopyAndValidateTags(tags, nameof(tags));
        return copy.Length == 0 ? Empty : new GameplayTagQuery(NodeKind.Clause, [], [], copy, []);
    }

    /// <summary>Combines two queries with logical conjunction (both must match).</summary>
    /// <param name="left">The first query.</param>
    /// <param name="right">The second query.</param>
    /// <returns>A composite conjunction query.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="left" /> or <paramref name="right" /> is <see langword="null" />.</exception>
    public static GameplayTagQuery And(GameplayTagQuery left, GameplayTagQuery right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return new GameplayTagQuery(NodeKind.And, [], [], [], [left, right]);
    }

    /// <summary>Combines multiple queries with logical conjunction (all must match).</summary>
    /// <param name="queries">The sub-queries to combine.</param>
    /// <returns>A composite conjunction query, or <see cref="Empty" /> when <paramref name="queries" /> is empty.</returns>
    /// <exception cref="ArgumentException">Any element in <paramref name="queries" /> is <see langword="null" />.</exception>
    public static GameplayTagQuery All(ReadOnlySpan<GameplayTagQuery> queries)
    {
        if (queries.IsEmpty)
        {
            return Empty;
        }

        var copy = CopyAndValidateQueries(queries, nameof(queries));
        return copy.Length == 1 ? copy[0] : new GameplayTagQuery(NodeKind.And, [], [], [], copy);
    }

    /// <summary>Combines two queries with logical disjunction (at least one must match).</summary>
    /// <param name="left">The first query.</param>
    /// <param name="right">The second query.</param>
    /// <returns>A composite disjunction query.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="left" /> or <paramref name="right" /> is <see langword="null" />.</exception>
    public static GameplayTagQuery Or(GameplayTagQuery left, GameplayTagQuery right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return new GameplayTagQuery(NodeKind.Or, [], [], [], [left, right]);
    }

    /// <summary>Combines multiple queries with logical disjunction (at least one must match).</summary>
    /// <param name="queries">The sub-queries to combine.</param>
    /// <returns>A composite disjunction query. An empty span produces a query that evaluates to <see langword="false" />.</returns>
    /// <exception cref="ArgumentException">Any element in <paramref name="queries" /> is <see langword="null" />.</exception>
    public static GameplayTagQuery Any(ReadOnlySpan<GameplayTagQuery> queries)
    {
        var copy = CopyAndValidateQueries(queries, nameof(queries));
        return copy.Length == 1 ? copy[0] : new GameplayTagQuery(NodeKind.Or, [], [], [], copy);
    }

    /// <summary>Negates a query so it matches if and only if <paramref name="query" /> does not match.</summary>
    /// <param name="query">The inner query to negate.</param>
    /// <returns>A negated query.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="query" /> is <see langword="null" />.</exception>
    public static GameplayTagQuery Not(GameplayTagQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return new GameplayTagQuery(NodeKind.Not, [], [], [], [query]);
    }

    /// <summary>Combines this query with <paramref name="other" /> using logical conjunction.</summary>
    /// <param name="other">The query to conjoin with this query.</param>
    /// <returns>A composite conjunction query.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="other" /> is <see langword="null" />.</exception>
    public GameplayTagQuery And(GameplayTagQuery other) => And(this, other);

    /// <summary>Combines this query with <paramref name="other" /> using logical disjunction.</summary>
    /// <param name="other">The query to disjoin with this query.</param>
    /// <returns>A composite disjunction query.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="other" /> is <see langword="null" />.</exception>
    public GameplayTagQuery Or(GameplayTagQuery other) => Or(this, other);

    /// <summary>Returns the logical negation of this query.</summary>
    /// <returns>A negated query.</returns>
    public GameplayTagQuery Not() => Not(this);

    /// <summary>Evaluates whether <paramref name="tags" /> satisfies this query.</summary>
    /// <param name="tags">The tag set to test.</param>
    /// <returns><see langword="true" /> if <paramref name="tags" /> satisfies the query; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    public bool Matches(GameplayTagSet tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        return EvaluateCore(tags);
    }

    /// <summary>Evaluates whether <paramref name="tags" /> satisfies this query.</summary>
    /// <param name="tags">The tag set to test.</param>
    /// <returns><see langword="true" /> if <paramref name="tags" /> satisfies the query; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags" /> is <see langword="null" />.</exception>
    public bool Evaluate(GameplayTagSet tags) => Matches(tags);

    private bool EvaluateCore(GameplayTagSet tags)
    {
        return _kind switch
        {
            NodeKind.Clause => EvaluateClause(tags),
            NodeKind.And => EvaluateAll(tags),
            NodeKind.Or => EvaluateAny(tags),
            NodeKind.Not => !_children[0].EvaluateCore(tags),
            _ => false,
        };
    }

    private bool EvaluateClause(GameplayTagSet tags)
    {
        if (_requireAll.Length > 0 && !tags.HasAll(_requireAll.AsSpan()))
        {
            return false;
        }

        if (_requireAny.Length > 0 && !tags.HasAny(_requireAny.AsSpan()))
        {
            return false;
        }

        if (_blockAny.Length > 0 && tags.HasAny(_blockAny.AsSpan()))
        {
            return false;
        }

        return true;
    }

    private bool EvaluateAll(GameplayTagSet tags)
    {
        for (var i = 0; i < _children.Length; i++)
        {
            if (!_children[i].EvaluateCore(tags))
            {
                return false;
            }
        }

        return true;
    }

    private bool EvaluateAny(GameplayTagSet tags)
    {
        for (var i = 0; i < _children.Length; i++)
        {
            if (_children[i].EvaluateCore(tags))
            {
                return true;
            }
        }

        return false;
    }

    private static GameplayTag[] CopyAndValidateTags(ReadOnlySpan<GameplayTag> tags, string paramName)
    {
        if (tags.IsEmpty)
        {
            return [];
        }

        var copy = new GameplayTag[tags.Length];
        for (var i = 0; i < tags.Length; i++)
        {
            if (tags[i].IsEmpty)
            {
                throw new ArgumentException("Gameplay tag query clauses cannot contain empty tags.", paramName);
            }

            copy[i] = tags[i];
        }

        return copy;
    }

    private static GameplayTag[] CopyAndValidateTags(IEnumerable<GameplayTag> tags, string paramName)
    {
        ArgumentNullException.ThrowIfNull(tags, paramName);
        var list = new List<GameplayTag>();
        foreach (var tag in tags)
        {
            if (tag.IsEmpty)
            {
                throw new ArgumentException("Gameplay tag query clauses cannot contain empty tags.", paramName);
            }

            list.Add(tag);
        }

        return list.Count == 0 ? [] : [.. list];
    }

    private static GameplayTagQuery[] CopyAndValidateQueries(ReadOnlySpan<GameplayTagQuery> queries, string paramName)
    {
        if (queries.IsEmpty)
        {
            return [];
        }

        var copy = new GameplayTagQuery[queries.Length];
        for (var i = 0; i < queries.Length; i++)
        {
            if (queries[i] is null)
            {
                throw new ArgumentException("Composite query cannot contain null sub-queries.", paramName);
            }

            copy[i] = queries[i];
        }

        return copy;
    }
}
