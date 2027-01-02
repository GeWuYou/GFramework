---
title: "GFramework.Gameplay.Common API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Gameplay.Common."
packages:
  - "GeWuYou.GFramework.Gameplay.Common"
doc_type: "reference"
generated: true
---

# GFramework.Gameplay.Common {#overview}

Embedded JSON data and event buffers.

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Gameplay.Common` |
| Assembly | `GFramework.Gameplay.Common` |
| Target Frameworks | `net10.0` |
| Namespaces | 7 |
| Documented Types | 42 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-gameplay-common) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Gameplay.Common`](#ns-gframework-gameplay-common) | 20 |
| [`GFramework.Gameplay.Common.Commands`](#ns-gframework-gameplay-common-commands) | 3 |
| [`GFramework.Gameplay.Common.Display`](#ns-gframework-gameplay-common-display) | 8 |
| [`GFramework.Gameplay.Common.Feedback`](#ns-gframework-gameplay-common-feedback) | 2 |
| [`GFramework.Gameplay.Common.Input`](#ns-gframework-gameplay-common-input) | 3 |
| [`GFramework.Gameplay.Common.Localization`](#ns-gframework-gameplay-common-localization) | 4 |
| [`GFramework.Gameplay.Common.Persistence`](#ns-gframework-gameplay-common-persistence) | 2 |

## `GFramework.Gameplay.Common` {#ns-gframework-gameplay-common}

### `BoundedExpressionEvaluator` {#type-gframework-gameplay-common-boundedexpressionevaluator}

`public static class BoundedExpressionEvaluator`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool TryEvaluate(string expression, out double value, out string? error, IReadOnlyDictionary<string, double>? variables, int maxDepth, int maxTokens)` | — |
| Method | `bool TryEvaluateWithResolvers(string expression, out double value, out string? error, BoundedExpressionResolvers resolvers, int maxDepth, int maxTokens)` | — |
| Method | `bool TryValidate(string expression, out string? error, int maxDepth, int maxTokens, bool allowCustomFunctions)` | — |
| Method | `double Evaluate(string expression, Func<string, double?>? variableResolver, BoundedExpressionFunctionResolver? functionResolver, BoundedExpressionStringFunctionResolver? stringFunctionResolver, int maxDepth, int maxTokens)` | — |
| Method | `double Evaluate(string expression, Func<string, double?>? variableResolver, int maxDepth, int maxTokens)` | — |
| Method | `double Evaluate(string expression, IReadOnlyDictionary<string, double>? variables, int maxDepth, int maxTokens)` | — |
| Field | `const int DefaultMaxDepth` | — |
| Field | `const int DefaultMaxTokens` | — |

### `BoundedExpressionFunctionResolver` {#type-gframework-gameplay-common-boundedexpressionfunctionresolver}

`public delegate double? BoundedExpressionFunctionResolver(string name, ReadOnlySpan<double> arguments)`

### `BoundedExpressionResolvers` {#type-gframework-gameplay-common-boundedexpressionresolvers}

`public readonly struct BoundedExpressionResolvers`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `BoundedExpressionFunctionResolver? FunctionResolver { get; init; }` | — |
| Property | `BoundedExpressionStringFunctionResolver? StringFunctionResolver { get; init; }` | — |
| Property | `Func<string, double?>? VariableResolver { get; init; }` | — |

### `BoundedExpressionStringFunctionResolver` {#type-gframework-gameplay-common-boundedexpressionstringfunctionresolver}

`public delegate double? BoundedExpressionStringFunctionResolver(string name, ReadOnlySpan<string> arguments)`

### `DeterministicRandom` {#type-gframework-gameplay-common-deterministicrandom}

`public sealed class DeterministicRandom`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DeterministicRandom(DeterministicRandomState state)` | — |
| Constructor | `DeterministicRandom(int seed)` | — |
| Constructor | `DeterministicRandom(ulong seed)` | — |
| Method | `bool NextChance(double probability)` | — |
| Method | `bool NextChance(float probability)` | — |
| Method | `DeterministicRandom Derive(string salt)` | — |
| Method | `DeterministicRandom Fork(ulong salt)` | — |
| Method | `DeterministicRandomState CaptureState()` | — |
| Method | `double NextDouble()` | — |
| Method | `double NextRange(double minInclusive, double maxExclusive)` | — |
| Method | `float NextRange(float minInclusive, float maxExclusive)` | — |
| Method | `float NextSingle()` | — |
| Method | `int NextInt(int maxExclusive)` | — |
| Method | `int NextInt(int minInclusive, int maxExclusive)` | — |
| Method | `int PickWeightedIndex(ReadOnlySpan<float> weights)` | — |
| Method | `int PickWeightedIndex(ReadOnlySpan<int> weights)` | — |
| Method | `int PickWeightedIndex<TState>(int count, Func<int, TState, double> weightSelector, TState state)` | — |
| Method | `int PickWeightedIndex<TState>(int count, Func<int, TState, int> weightSelector, TState state)` | — |
| Method | `T Pick<T>(IReadOnlyList<T> items)` | — |
| Method | `T Pick<T>(ReadOnlySpan<T> items)` | — |
| Method | `ulong NextUInt64()` | — |
| Method | `void RestoreState(DeterministicRandomState state)` | — |
| Method | `void Shuffle<T>(IList<T> items)` | — |
| Method | `void Shuffle<T>(Span<T> items)` | — |

### `DeterministicRandomState` {#type-gframework-gameplay-common-deterministicrandomstate}

`public readonly struct DeterministicRandomState`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DeterministicRandomState(ulong State)` | — |
| Property | `ulong State { get; init; }` | — |

### `DeterministicSeed` {#type-gframework-gameplay-common-deterministicseed}

`public static class DeterministicSeed`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `int Combine(int baseSeed, params int[] parts)` | — |
| Method | `int Combine(int baseSeed, ReadOnlySpan<char> salt, ReadOnlySpan<int> parts)` | — |
| Method | `int Combine(int baseSeed, ReadOnlySpan<int> parts)` | — |
| Method | `int Combine(int baseSeed, string? salt, params int[] parts)` | — |
| Method | `int FromString(ReadOnlySpan<char> text)` | — |
| Method | `int FromString(string? text)` | — |
| Method | `uint Mix32(uint value)` | — |
| Method | `ulong Combine64(ulong baseSeed, params ulong[] parts)` | — |
| Method | `ulong Combine64(ulong baseSeed, ReadOnlySpan<ulong> parts)` | — |
| Method | `ulong FromString64(ReadOnlySpan<char> text)` | — |
| Method | `ulong FromString64(string? text)` | — |
| Method | `ulong Mix64(ulong value)` | — |

### `DeterministicStateHasher` {#type-gframework-gameplay-common-deterministicstatehasher}

`public struct DeterministicStateHasher`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DeterministicStateHasher()` | — |
| Constructor | `DeterministicStateHasher(ulong initialSeed)` | — |
| Property | `ulong Value { get; }` | — |
| Method | `void Add(bool value)` | — |
| Method | `void Add(byte value)` | — |
| Method | `void Add(double value)` | — |
| Method | `void Add(float value)` | — |
| Method | `void Add(int value)` | — |
| Method | `void Add(long value)` | — |
| Method | `void Add(ReadOnlySpan<char> value)` | — |
| Method | `void Add(string? value)` | — |
| Method | `void Add(uint value)` | — |
| Method | `void Add(ulong value)` | — |
| Method | `void AddBytes(ReadOnlySpan<byte> bytes)` | — |
| Method | `void Reset()` | — |
| Field | `const ulong OffsetBasis` | — |

### `EmbeddedRules` {#type-gframework-gameplay-common-embeddedrules}

`public static class EmbeddedRules`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `byte[] ReadBytes(Assembly assembly, string name)` | — |
| Method | `T ReadJson<T>(Assembly assembly, string name, JsonTypeInfo<T> jsonTypeInfo, Action<T>? validate)` | — |

### `EventBuffer` {#type-gframework-gameplay-common-eventbuffer}

`public static class EventBuffer`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `int DrainTo<T>(List<T> events, List<T> destination)` | — |
| Method | `T[] Drain<T>(IList<T> events)` | — |

### `FrameBudgetGovernor` {#type-gframework-gameplay-common-framebudgetgovernor}

`public sealed class FrameBudgetGovernor`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FrameBudgetGovernor(FrameBudgetOptions? options)` | — |
| Property | `double SmoothedFrameMs { get; }` | — |
| Property | `int CurrentTier { get; }` | — |
| Property | `int MaxDegradationTier { get; }` | — |
| Method | `bool RecordFrameMs(double frameDeltaMs)` | — |
| Method | `bool RecordFrameSeconds(double frameDeltaSeconds)` | — |
| Method | `void Reset()` | — |

### `FrameBudgetOptions` {#type-gframework-gameplay-common-framebudgetoptions}

`public sealed class FrameBudgetOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FrameBudgetOptions()` | — |
| Property | `double DegradeThresholdMs { get; init; }` | — |
| Property | `double RecoverThresholdMs { get; init; }` | — |
| Property | `double SmoothingAlpha { get; init; }` | — |
| Property | `int DegradeConsecutiveFrames { get; init; }` | — |
| Property | `int MaxDegradationTier { get; init; }` | — |
| Property | `int RecoverConsecutiveFrames { get; init; }` | — |
| Method | `FrameBudgetOptions ForRefreshRate(double targetFps, double degradeRatio, double recoverRatio, int maxDegradationTier)` | — |

### `GameplayTag` {#type-gframework-gameplay-common-gameplaytag}

`public readonly struct GameplayTag`

Represents an immutable, canonical dot-separated hierarchical gameplay tag (for example, `Status.Debuff.Burn`).

> Tag comparisons are case-sensitive ordinal comparisons. Segments must be non-empty and contain only ASCII letters, digits, underscores (`_`), or hyphens (`-`). A default-initialized tag has `GameplayTag.IsEmpty` equal to `true` and never matches any tag under `GameplayTag.Matches(GameplayTag)` or `GameplayTag.MatchesExact(GameplayTag)`.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameplayTag(string value)` | Initializes a new `GameplayTag` from a validated canonical tag string. |
| Property | `bool IsEmpty { get; }` | Gets a value indicating whether this tag is empty (unset). |
| Property | `GameplayTag Empty { get; }` | Gets the empty (unset) gameplay tag. |
| Property | `GameplayTag Parent { get; }` | Gets the immediate parent tag, or `GameplayTag.Empty` if this tag is empty or a root segment. |
| Property | `int Depth { get; }` | Gets the number of hierarchical segments in this tag (`0` for `GameplayTag.Empty`, `1` for a root tag, `3` for `A.B.C`). |
| Property | `string Value { get; }` | Gets the canonical tag string, or `string.Empty` when `GameplayTag.IsEmpty` is `true`. |
| Method | `bool Equals(GameplayTag other)` | Determines whether this tag equals `other` using ordinal string comparison. Returns: `true` if both tags have the same canonical value; otherwise `false`. |
| Method | `bool Equals(object? obj)` | Determines whether this tag equals `obj`. Returns: `true` if `obj` is a `GameplayTag` with the same value; otherwise `false`. |
| Method | `bool IsAncestorOf(GameplayTag other)` | Determines whether this tag is a strict ancestor of `other`. Returns: `true` if `other` strictly descends from this tag; otherwise `false`. |
| Method | `bool IsDescendantOf(GameplayTag other)` | Determines whether this tag is a strict descendant of `other`. Returns: `true` if neither tag is empty and this tag is strictly nested beneath `other`; otherwise `false`. |
| Method | `bool IsParentOf(GameplayTag other)` | Determines whether this tag is the immediate parent of `other`. Returns: `true` if `other` has this tag as its immediate parent; otherwise `false`. |
| Method | `bool IsValid(ReadOnlySpan<char> value)` | Validates whether `value` is a well-formed canonical gameplay tag without allocating. Returns: `true` if `value` is a valid gameplay tag; otherwise `false`. |
| Method | `bool Matches(GameplayTag other)` | Determines whether this tag hierarchically matches `other` (that is, this tag is equal to or a descendant of `other`). Returns: `true` if neither tag is empty and this tag equals or descends from `other`; otherwise `false`. |
| Method | `bool MatchesExact(GameplayTag other)` | Determines whether this tag is non-empty and exactly equals `other` using ordinal comparison. Returns: `true` if this tag is non-empty and has the exact same canonical value as `other`; otherwise `false`. |
| Method | `bool operator !=(GameplayTag left, GameplayTag right)` | Determines whether two tags are not equal. Returns: `true` if the tags differ; otherwise `false`. |
| Method | `bool operator <(GameplayTag left, GameplayTag right)` | Determines whether `left` precedes `right` in ordinal order. Returns: `true` if `left` is less than `right`; otherwise `false`. |
| Method | `bool operator <=(GameplayTag left, GameplayTag right)` | Determines whether `left` precedes or equals `right` in ordinal order. Returns: `true` if `left` is less than or equal to `right`; otherwise `false`. |
| Method | `bool operator ==(GameplayTag left, GameplayTag right)` | Determines whether two tags are equal. Returns: `true` if the tags are equal; otherwise `false`. |
| Method | `bool operator >(GameplayTag left, GameplayTag right)` | Determines whether `left` follows `right` in ordinal order. Returns: `true` if `left` is greater than `right`; otherwise `false`. |
| Method | `bool operator >=(GameplayTag left, GameplayTag right)` | Determines whether `left` follows or equals `right` in ordinal order. Returns: `true` if `left` is greater than or equal to `right`; otherwise `false`. |
| Method | `bool TryParse(ReadOnlySpan<char> value, out GameplayTag tag)` | Attempts to parse a gameplay tag from a character span, validating without allocation before materializing a valid tag. Returns: `true` if parsing succeeded; otherwise `false`. |
| Method | `bool TryParse(string? value, out GameplayTag tag)` | Attempts to parse a gameplay tag from a string without allocating on either success or failure. Returns: `true` if parsing succeeded; otherwise `false`. |
| Method | `GameplayTag Parse(ReadOnlySpan<char> value)` | Parses a canonical gameplay tag from a character span. Returns: The parsed `GameplayTag`. |
| Method | `GameplayTag Parse(string value)` | Parses a canonical gameplay tag from a string. Returns: The parsed `GameplayTag`. |
| Method | `int CompareTo(GameplayTag other)` | Compares this tag to `other` using ordinal string ordering. Returns: A signed integer indicating the relative ordinal order of this tag and `other`. |
| Method | `int GetHashCode()` | Returns an ordinal hash code for this tag. Returns: The ordinal hash code of `GameplayTag.Value`. |
| Method | `string ToString()` | Returns the canonical string representation of this tag. Returns: The canonical tag value, or `string.Empty` when empty. |

### `GameplayTagQuery` {#type-gframework-gameplay-common-gameplaytagquery}

`public sealed class GameplayTagQuery`

An immutable, NativeAOT-compatible composable query over `GameplayTagSet` supporting `RequireAll`, `RequireAny`, `BlockAny`, and boolean combinators (`GameplayTagQuery.And(GameplayTagQuery)`, `GameplayTagQuery.Or(GameplayTagQuery)`, `GameplayTagQuery.Not()`).

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `GameplayTagQuery Empty { get; }` | Gets an empty query that matches every non-null `GameplayTagSet`. |
| Method | `bool Evaluate(GameplayTagSet tags)` | Evaluates whether `tags` satisfies this query. Returns: `true` if `tags` satisfies the query; otherwise `false`. |
| Method | `bool Matches(GameplayTagSet tags)` | Evaluates whether `tags` satisfies this query. Returns: `true` if `tags` satisfies the query; otherwise `false`. |
| Method | `GameplayTagQuery All(ReadOnlySpan<GameplayTagQuery> queries)` | Combines multiple queries with logical conjunction (all must match). Returns: A composite conjunction query, or `GameplayTagQuery.Empty` when `queries` is empty. |
| Method | `GameplayTagQuery And(GameplayTagQuery left, GameplayTagQuery right)` | Combines two queries with logical conjunction (both must match). Returns: A composite conjunction query. |
| Method | `GameplayTagQuery And(GameplayTagQuery other)` | Combines this query with `other` using logical conjunction. Returns: A composite conjunction query. |
| Method | `GameplayTagQuery Any(ReadOnlySpan<GameplayTagQuery> queries)` | Combines multiple queries with logical disjunction (at least one must match). Returns: A composite disjunction query. An empty span produces a query that evaluates to `false`. |
| Method | `GameplayTagQuery BlockAny(GameplayTag[] tags)` | Creates a query requiring that none of the tags in `tags` are hierarchically present. Returns: An immutable `GameplayTagQuery`. |
| Method | `GameplayTagQuery BlockAny(IEnumerable<GameplayTag> tags)` | Creates a query requiring that none of the tags in `tags` are hierarchically present. Returns: An immutable `GameplayTagQuery`. |
| Method | `GameplayTagQuery BlockAny(ReadOnlySpan<GameplayTag> tags)` | Creates a query requiring that none of the tags in `tags` are hierarchically present. Returns: An immutable `GameplayTagQuery`. |
| Method | `GameplayTagQuery Create(ReadOnlySpan<GameplayTag> requireAll, ReadOnlySpan<GameplayTag> requireAny, ReadOnlySpan<GameplayTag> blockAny)` | Creates an immutable leaf query combining optional `RequireAll`, `RequireAny`, and `BlockAny` clauses. Returns: An immutable `GameplayTagQuery`. |
| Method | `GameplayTagQuery Not()` | Returns the logical negation of this query. Returns: A negated query. |
| Method | `GameplayTagQuery Not(GameplayTagQuery query)` | Negates a query so it matches if and only if `query` does not match. Returns: A negated query. |
| Method | `GameplayTagQuery Or(GameplayTagQuery left, GameplayTagQuery right)` | Combines two queries with logical disjunction (at least one must match). Returns: A composite disjunction query. |
| Method | `GameplayTagQuery Or(GameplayTagQuery other)` | Combines this query with `other` using logical disjunction. Returns: A composite disjunction query. |
| Method | `GameplayTagQuery Require(GameplayTag tag)` | Creates a query requiring a single tag (or any descendant of it) to be present. Returns: A query matching sets that contain `tag` hierarchically. |
| Method | `GameplayTagQuery RequireAll(GameplayTag[] tags)` | Creates a query requiring every tag in `tags` to be hierarchically present. Returns: An immutable `GameplayTagQuery`. |
| Method | `GameplayTagQuery RequireAll(IEnumerable<GameplayTag> tags)` | Creates a query requiring every tag in `tags` to be hierarchically present. Returns: An immutable `GameplayTagQuery`. |
| Method | `GameplayTagQuery RequireAll(ReadOnlySpan<GameplayTag> tags)` | Creates a query requiring every tag in `tags` to be hierarchically present. Returns: An immutable `GameplayTagQuery`. |
| Method | `GameplayTagQuery RequireAny(GameplayTag[] tags)` | Creates a query requiring at least one tag in `tags` to be hierarchically present. Returns: An immutable `GameplayTagQuery`. |
| Method | `GameplayTagQuery RequireAny(IEnumerable<GameplayTag> tags)` | Creates a query requiring at least one tag in `tags` to be hierarchically present. Returns: An immutable `GameplayTagQuery`. |
| Method | `GameplayTagQuery RequireAny(ReadOnlySpan<GameplayTag> tags)` | Creates a query requiring at least one tag in `tags` to be hierarchically present. Returns: An immutable `GameplayTagQuery`. |
| Method | `GameplayTagQueryBuilder CreateBuilder()` | Creates a new mutable `GameplayTagQueryBuilder` for composing queries fluently. Returns: A fresh `GameplayTagQueryBuilder`. |

### `GameplayTagQueryBuilder` {#type-gframework-gameplay-common-gameplaytagquerybuilder}

`public sealed class GameplayTagQueryBuilder`

Fluent builder for composing an immutable `GameplayTagQuery` from `RequireAll`, `RequireAny`, `BlockAny`, and nested sub-queries.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameplayTagQueryBuilder()` | — |
| Method | `GameplayTagQuery Build()` | Builds an immutable `GameplayTagQuery` from the accumulated clauses and sub-queries. Returns: An immutable `GameplayTagQuery`. |
| Method | `GameplayTagQueryBuilder BlockAny(GameplayTag tag)` | Adds a tag that must not be hierarchically present. Returns: This builder for fluent chaining. |
| Method | `GameplayTagQueryBuilder BlockAny(GameplayTag[] tags)` | Adds tags of which none may be hierarchically present. Returns: This builder for fluent chaining. |
| Method | `GameplayTagQueryBuilder BlockAny(IEnumerable<GameplayTag> tags)` | Adds tags of which none may be hierarchically present. Returns: This builder for fluent chaining. |
| Method | `GameplayTagQueryBuilder BlockAny(ReadOnlySpan<GameplayTag> tags)` | Adds tags of which none may be hierarchically present. Returns: This builder for fluent chaining. |
| Method | `GameplayTagQueryBuilder RequireAll(GameplayTag tag)` | Adds a tag that must be hierarchically present. Returns: This builder for fluent chaining. |
| Method | `GameplayTagQueryBuilder RequireAll(GameplayTag[] tags)` | Adds tags that must all be hierarchically present. Returns: This builder for fluent chaining. |
| Method | `GameplayTagQueryBuilder RequireAll(IEnumerable<GameplayTag> tags)` | Adds tags that must all be hierarchically present. Returns: This builder for fluent chaining. |
| Method | `GameplayTagQueryBuilder RequireAll(ReadOnlySpan<GameplayTag> tags)` | Adds tags that must all be hierarchically present. Returns: This builder for fluent chaining. |
| Method | `GameplayTagQueryBuilder RequireAny(GameplayTag tag)` | Adds a tag to the `RequireAny` clause (at least one tag in the clause must match). Returns: This builder for fluent chaining. |
| Method | `GameplayTagQueryBuilder RequireAny(GameplayTag[] tags)` | Adds tags to the `RequireAny` clause (at least one tag in the clause must match). Returns: This builder for fluent chaining. |
| Method | `GameplayTagQueryBuilder RequireAny(IEnumerable<GameplayTag> tags)` | Adds tags to the `RequireAny` clause (at least one tag in the clause must match). Returns: This builder for fluent chaining. |
| Method | `GameplayTagQueryBuilder RequireAny(ReadOnlySpan<GameplayTag> tags)` | Adds tags to the `RequireAny` clause (at least one tag in the clause must match). Returns: This builder for fluent chaining. |
| Method | `GameplayTagQueryBuilder WithSubQuery(GameplayTagQuery query)` | Adds a nested sub-query that must also match alongside the builder's clauses. Returns: This builder for fluent chaining. |

### `GameplayTagSet` {#type-gframework-gameplay-common-gameplaytagset}

`public sealed class GameplayTagSet`

A reference-counted, stackable container of `GameplayTag` values supporting O(1) exact and hierarchical queries.

> Adding a descendant tag such as `Status.Debuff.Burn` makes hierarchical lookups (`GameplayTagSet.HasTag(GameplayTag)`, `GameplayTagSet.HasAny(GameplayTagSet)`, `GameplayTagSet.HasAll(GameplayTagSet)`) succeed for `Status`, `Status.Debuff`, and `Status.Debuff.Burn`, while `GameplayTagSet.HasExactTag(GameplayTag)` and `GameplayTagSet.GetCount(GameplayTag)` inspect only explicitly added tags. This container has no internal locks; drive it from the owning simulation thread.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameplayTagSet()` | Initializes an empty `GameplayTagSet`. |
| Constructor | `GameplayTagSet(GameplayTag[] tags)` | Initializes a `GameplayTagSet` with one stack of each tag in `tags`. |
| Constructor | `GameplayTagSet(IEnumerable<GameplayTag> tags)` | Initializes a `GameplayTagSet` with one stack of each tag in `tags`. |
| Constructor | `GameplayTagSet(ReadOnlySpan<GameplayTag> tags)` | Initializes a `GameplayTagSet` with one stack of each tag in `tags`. |
| Property | `bool IsEmpty { get; }` | Gets a value indicating whether the container holds no tags. |
| Property | `int Count { get; }` | Gets the number of distinct explicitly added tags currently present. |
| Property | `int TotalCount { get; }` | Gets the total reference count summed across all explicitly added tags. |
| Property | `IReadOnlyCollection<GameplayTag> Tags { get; }` | Gets a live read-only view of all distinct explicitly added tags currently present. |
| Method | `bool HasAll(GameplayTag[] tags)` | Determines whether this set hierarchically matches every tag in `tags`. Returns: `true` if every tag in `tags` is matched (including when empty); otherwise `false`. |
| Method | `bool HasAll(GameplayTagSet other)` | Determines whether this set hierarchically matches every tag present in `other`. Returns: `true` if every tag in `other` is matched (including when `other` is empty); otherwise `false`. |
| Method | `bool HasAll(IEnumerable<GameplayTag> tags)` | Determines whether this set hierarchically matches every tag in `tags`. Returns: `true` if every tag in `tags` is matched (including when empty); otherwise `false`. |
| Method | `bool HasAll(ReadOnlySpan<GameplayTag> tags)` | Determines whether this set hierarchically matches every tag in `tags`. Returns: `true` if every tag in `tags` is matched (including when empty); otherwise `false`. |
| Method | `bool HasAny(GameplayTag[] tags)` | Determines whether this set hierarchically matches at least one tag in `tags`. Returns: `true` if any tag in `tags` is matched; otherwise `false`. |
| Method | `bool HasAny(GameplayTagSet other)` | Determines whether this set hierarchically matches at least one tag present in `other`. Returns: `true` if any tag in `other` is matched; otherwise `false`. |
| Method | `bool HasAny(IEnumerable<GameplayTag> tags)` | Determines whether this set hierarchically matches at least one tag in `tags`. Returns: `true` if any tag in `tags` is matched; otherwise `false`. |
| Method | `bool HasAny(ReadOnlySpan<GameplayTag> tags)` | Determines whether this set hierarchically matches at least one tag in `tags`. Returns: `true` if any tag in `tags` is matched; otherwise `false`. |
| Method | `bool HasExactTag(GameplayTag tag)` | Determines whether `tag` was explicitly added to the set. Returns: `true` if `tag` is explicitly present; otherwise `false`. |
| Method | `bool HasTag(GameplayTag tag)` | Determines whether `tag` or any of its descendants is currently present in the set. Returns: `true` if the tag or any descendant is present; otherwise `false`. |
| Method | `bool Remove(GameplayTag tag)` | Removes one reference count stack of `tag` if present. Returns: `true` if `tag` was present and decremented; otherwise `false`. |
| Method | `bool RemoveAll(GameplayTag tag)` | Removes all stacks of `tag` regardless of its current reference count. Returns: `true` if `tag` was present and removed; otherwise `false`. |
| Method | `GameplayTag[] ToTagArray()` | Captures a deterministic, ordinal-sorted snapshot array of distinct explicitly added tags. Returns: An independent array containing the current distinct tags in ordinal order. |
| Method | `int Add(GameplayTag tag)` | Adds one reference count stack of `tag` to the set. Returns: The updated reference count for `tag`. |
| Method | `int Add(GameplayTag tag, int count)` | Adds `count` reference count stacks of `tag` to the set. Returns: The updated reference count for `tag`. |
| Method | `int GetCount(GameplayTag tag)` | Gets the exact reference count of `tag` (excluding descendants). Returns: The exact stack count, or `0` if `tag` is empty or absent. |
| Method | `int GetHierarchicalCount(GameplayTag tag)` | Gets the total reference count matching `tag` and all of its descendants. Returns: The hierarchical stack count, or `0` if `tag` is empty or unmatched. |
| Method | `int Remove(GameplayTag tag, int count)` | Removes up to `count` reference count stacks of `tag`. Returns: The actual number of stacks removed (`0` if `tag` was absent). |
| Method | `IReadOnlyDictionary<GameplayTag, int> CaptureSnapshot()` | Captures an immutable snapshot dictionary mapping each distinct tag to its current reference count. Returns: A read-only snapshot of exact tag counts. |
| Method | `void Clear()` | Removes all tags and resets all reference counts to zero. |

### `RunLengthCodec` {#type-gframework-gameplay-common-runlengthcodec}

`public static class RunLengthCodec`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool TryDecodeBytes(ReadOnlySpan<byte> encoded, int maxOutputLength, out byte[] decoded, out string? error)` | — |
| Method | `bool TryDecodeRuns<T>(IReadOnlyList<ValueTuple<int, T>> runs, int maxOutputLength, out T[] decoded)` | — |
| Method | `byte[] EncodeBytes(ReadOnlySpan<byte> source)` | — |
| Method | `IReadOnlyList<ValueTuple<int, T>> EncodeRuns<T>(ReadOnlySpan<T> source, IEqualityComparer<T>? comparer)` | — |

### `ShuffleBag<T>` {#type-gframework-gameplay-common-shufflebag-1}

`public sealed class ShuffleBag<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ShuffleBag(IReadOnlyCollection<T> items, ulong seed, bool avoidConsecutiveRepeat, IEqualityComparer<T>? comparer)` | — |
| Property | `int Count { get; }` | — |
| Method | `ShuffleBagState CaptureState()` | — |
| Method | `T Next()` | — |
| Method | `void Reset(ulong? seed)` | — |
| Method | `void RestoreState(ShuffleBagState state)` | — |

### `ShuffleBagState` {#type-gframework-gameplay-common-shufflebagstate}

`public readonly struct ShuffleBagState`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ShuffleBagState(DeterministicRandomState RandomState, int Cursor, int LastIndex, int[] Order)` | — |
| Property | `DeterministicRandomState RandomState { get; init; }` | — |
| Property | `int Cursor { get; init; }` | — |
| Property | `int LastIndex { get; init; }` | — |
| Property | `int[] Order { get; init; }` | — |

### `WeightedDraftSampler` {#type-gframework-gameplay-common-weighteddraftsampler}

`public static class WeightedDraftSampler`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `int DrawDistinct<T, TState>(DeterministicRandom rng, ReadOnlySpan<T> candidates, Span<T> destination, Func<T, TState, int> weightSelector, TState state, Func<T, TState, bool>? guaranteePredicate)` | — |

## `GFramework.Gameplay.Common.Commands` {#ns-gframework-gameplay-common-commands}

### `SlashCommandDefinition` {#type-gframework-gameplay-common-commands-slashcommanddefinition}

`public sealed class SlashCommandDefinition`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SlashCommandDefinition(string name, string usage, string description, Func<IReadOnlyList<string>, CancellationToken, Task<SlashCommandResult>> asyncHandler, IReadOnlyList<string>? aliases, int minArguments, int? maxArguments)` | — |
| Constructor | `SlashCommandDefinition(string name, string usage, string description, Func<IReadOnlyList<string>, SlashCommandResult> handler, IReadOnlyList<string>? aliases, int minArguments, int? maxArguments)` | — |
| Property | `bool IsAsync { get; }` | — |
| Property | `bool IsHidden { get; init; }` | — |
| Property | `Func<bool>? CanExecute { get; init; }` | — |
| Property | `Func<IReadOnlyList<string>, CancellationToken, Task<SlashCommandResult>>? AsyncHandler { get; }` | — |
| Property | `Func<IReadOnlyList<string>, SlashCommandResult> Handler { get; }` | — |
| Property | `Func<IReadOnlyList<string>, string, IReadOnlyList<string>>? ArgumentCompleter { get; init; }` | — |
| Property | `int MinArguments { get; }` | — |
| Property | `int? MaxArguments { get; }` | — |
| Property | `IReadOnlyList<string> Aliases { get; }` | — |
| Property | `IReadOnlySet<string> Tags { get; init; }` | — |
| Property | `string Description { get; }` | — |
| Property | `string Name { get; }` | — |
| Property | `string Usage { get; }` | — |
| Property | `string? GuardFailureMessage { get; init; }` | — |
| Method | `bool HasTag(string? tag)` | — |

### `SlashCommandRegistry` {#type-gframework-gameplay-common-commands-slashcommandregistry}

`public sealed class SlashCommandRegistry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SlashCommandRegistry()` | — |
| Property | `Func<SlashCommandDefinition, bool>? DefaultVisibilityFilter { get; set; }` | — |
| Property | `IReadOnlyList<SlashCommandDefinition> Definitions { get; }` | — |
| Method | `bool TryTokenize(string? input, out IReadOnlyList<string> tokens, out string? error)` | — |
| Method | `IReadOnlyList<SlashCommandDefinition> GetDefinitionsByTag(string tag, bool visibleOnly)` | — |
| Method | `IReadOnlyList<SlashCommandDefinition> GetVisibleDefinitions()` | — |
| Method | `IReadOnlyList<SlashCommandDefinition> GetVisibleDefinitions(Func<SlashCommandDefinition, bool>? visibilityFilter)` | — |
| Method | `IReadOnlyList<string> Complete(string? prefix)` | — |
| Method | `IReadOnlyList<string> Complete(string? prefix, Func<SlashCommandDefinition, bool>? visibilityFilter)` | — |
| Method | `IReadOnlyList<string> CompleteArguments(string? input)` | — |
| Method | `SlashCommandRegistry Register(SlashCommandDefinition definition)` | — |
| Method | `SlashCommandRegistry RegisterAsync(string name, string usage, string description, Func<IReadOnlyList<string>, CancellationToken, Task<SlashCommandResult>> asyncHandler, IReadOnlyList<string>? aliases, int minArguments, int? maxArguments, Func<bool>? canExecute, string? guardFailureMessage, IEnumerable<string>? tags, bool isHidden, Func<IReadOnlyList<string>, string, IReadOnlyList<string>>? argumentCompleter)` | — |
| Method | `SlashCommandResult Execute(string? input)` | — |
| Method | `Task<SlashCommandResult> ExecuteAsync(string? input, CancellationToken cancellationToken)` | — |

### `SlashCommandResult` {#type-gframework-gameplay-common-commands-slashcommandresult}

`public readonly struct SlashCommandResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SlashCommandResult(bool Succeeded, string Message)` | — |
| Property | `bool Succeeded { get; init; }` | — |
| Property | `string Message { get; init; }` | — |
| Method | `SlashCommandResult Fail(string message)` | — |
| Method | `SlashCommandResult Ok(string message)` | — |

## `GFramework.Gameplay.Common.Display` {#ns-gframework-gameplay-common-display}

### `DisplayErgonomicsRecommendation` {#type-gframework-gameplay-common-display-displayergonomicsrecommendation}

`public sealed class DisplayErgonomicsRecommendation`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DisplayErgonomicsRecommendation(DisplayTextSizePreset TextSizePreset, int TextScaleIndex, float RecommendedUiScale, float DiagonalInches, bool IsHandheldFormFactor, string ReasonCode)` | — |
| Property | `bool IsHandheldFormFactor { get; init; }` | — |
| Property | `DisplayTextSizePreset TextSizePreset { get; init; }` | — |
| Property | `float DiagonalInches { get; init; }` | — |
| Property | `float RecommendedUiScale { get; init; }` | — |
| Property | `int TextScaleIndex { get; init; }` | — |
| Property | `string ReasonCode { get; init; }` | — |

### `DisplayErgonomicsRules` {#type-gframework-gameplay-common-display-displayergonomicsrules}

`public static class DisplayErgonomicsRules`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool IsLikelySteamDeckDisplay(int screenWidthPx, int screenHeightPx, int dpi, string? steamDeckEnvValue)` | — |
| Method | `DisplayErgonomicsRecommendation RecommendFirstBoot(int screenWidthPx, int screenHeightPx, int dpi, bool isSteamDeck, bool isHandheld)` | — |
| Method | `float ComputeDiagonalInches(int screenWidthPx, int screenHeightPx, int dpi)` | — |
| Field | `const float MaxUiScale` | — |
| Field | `const float MinUiScale` | — |
| Field | `const int SteamDeckNativeHeight` | — |
| Field | `const int SteamDeckNativeWidth` | — |

### `DisplayTextSizePreset` {#type-gframework-gameplay-common-display-displaytextsizepreset}

`public enum DisplayTextSizePreset`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `ExtraLarge` | — |
| Field | `Large` | — |
| Field | `Standard` | — |

### `ZoomLodEvaluator` {#type-gframework-gameplay-common-display-zoomlodevaluator}

`public static class ZoomLodEvaluator`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `float ComputeEffectiveZoom(float actualCameraZoom, float effectiveViewportHeightPx, float referenceViewportHeightPx)` | — |
| Method | `ZoomLodSnapshot Evaluate(ZoomLodTier previousTier, float actualCameraZoom, float unitWorldPx, float effectiveViewportHeightPx, ZoomLodMode mode, bool underFramePressure, ZoomLodOptions? options)` | — |

### `ZoomLodMode` {#type-gframework-gameplay-common-display-zoomlodmode}

`public enum ZoomLodMode`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Auto` | — |
| Field | `HighDetail` | — |
| Field | `Performance` | — |

### `ZoomLodOptions` {#type-gframework-gameplay-common-display-zoomlodoptions}

`public sealed class ZoomLodOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ZoomLodOptions()` | — |
| Property | `float CloseToMediumThreshold { get; init; }` | — |
| Property | `float FarToStrategicThreshold { get; init; }` | — |
| Property | `float FramePressureThresholdBias { get; init; }` | — |
| Property | `float HighDetailThresholdBias { get; init; }` | — |
| Property | `float HysteresisMargin { get; init; }` | — |
| Property | `float MaxStrategicHeightRatio { get; init; }` | — |
| Property | `float MediumToFarThreshold { get; init; }` | — |
| Property | `float PerformanceThresholdBias { get; init; }` | — |
| Property | `float ReferenceViewportHeightPx { get; init; }` | — |
| Property | `ZoomLodOptions Default { get; }` | — |

### `ZoomLodSnapshot` {#type-gframework-gameplay-common-display-zoomlodsnapshot}

`public readonly struct ZoomLodSnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ZoomLodSnapshot(ZoomLodTier Tier, ZoomLodMode Mode, float ActualZoom, float EffectiveZoom, float UnitScreenPx, bool UnderFramePressure)` | — |
| Property | `bool UnderFramePressure { get; init; }` | — |
| Property | `float ActualZoom { get; init; }` | — |
| Property | `float EffectiveZoom { get; init; }` | — |
| Property | `float UnitScreenPx { get; init; }` | — |
| Property | `int TierIndex { get; }` | — |
| Property | `ZoomLodMode Mode { get; init; }` | — |
| Property | `ZoomLodSnapshot FullDetail { get; }` | — |
| Property | `ZoomLodTier Tier { get; init; }` | — |

### `ZoomLodTier` {#type-gframework-gameplay-common-display-zoomlodtier}

`public enum ZoomLodTier`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Close` | — |
| Field | `Far` | — |
| Field | `Medium` | — |
| Field | `Strategic` | — |

## `GFramework.Gameplay.Common.Feedback` {#ns-gframework-gameplay-common-feedback}

### `FeedbackDensityGovernor` {#type-gframework-gameplay-common-feedback-feedbackdensitygovernor}

`public sealed class FeedbackDensityGovernor`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FeedbackDensityGovernor(FeedbackDensityOptions? options)` | — |
| Property | `float Density { get; }` | — |
| Property | `int RecentEventCount { get; }` | — |
| Method | `float ComputeGainAttenuationDb(float maxAttenuationDb)` | — |
| Method | `float ScaleBetween(float sparseValue, float denseValue)` | — |
| Method | `float Step(double deltaSeconds, int activeEntityCount)` | — |
| Method | `ulong ComputeAudioIntervalMsec(ulong baseIntervalMsec, ulong maxAddedMsec)` | — |
| Method | `void RecordEvents(int count)` | — |
| Method | `void Reset()` | — |

### `FeedbackDensityOptions` {#type-gframework-gameplay-common-feedback-feedbackdensityoptions}

`public sealed class FeedbackDensityOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FeedbackDensityOptions()` | — |
| Property | `double WindowSeconds { get; init; }` | — |
| Property | `float FallSeconds { get; init; }` | — |
| Property | `float RiseSeconds { get; init; }` | — |
| Property | `int DenseEntityThreshold { get; init; }` | — |
| Property | `int DenseEventsPerWindow { get; init; }` | — |
| Property | `int SparseEntityThreshold { get; init; }` | — |
| Property | `int SparseEventsPerWindow { get; init; }` | — |
| Method | `void Validate(string paramName)` | — |

## `GFramework.Gameplay.Common.Input` {#ns-gframework-gameplay-common-input}

### `ControllerGlyphFamily` {#type-gframework-gameplay-common-input-controllerglyphfamily}

`public enum ControllerGlyphFamily`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Nintendo` | — |
| Field | `PlayStation` | — |
| Field | `Xbox` | — |

### `GamepadStickMath` {#type-gframework-gameplay-common-input-gamepadstickmath}

`public static class GamepadStickMath`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ControllerGlyphFamily DetectControllerFamily(string? joyName)` | — |
| Method | `ControllerGlyphFamily DetectControllerFamily(string? joyName, string? joyGuid)` | — |
| Method | `TriggerHysteresisResult EvaluateTriggerHysteresis(float axisValue, bool wasPressed, float pressThreshold, float releaseThreshold)` | — |
| Method | `ValueTuple<float, float> ShapeAnalogVector(float x, float y, float deadzone, float responseExponent)` | — |
| Method | `ValueTuple<int, int> QuantizeOctant(float x, float y, float deadzone)` | — |
| Field | `const float DefaultDeadzone` | — |
| Field | `const float DefaultOctantDeadzone` | — |
| Field | `const float DefaultResponseExponent` | — |
| Field | `const float DefaultTriggerPressThreshold` | — |
| Field | `const float DefaultTriggerReleaseThreshold` | — |

### `TriggerHysteresisResult` {#type-gframework-gameplay-common-input-triggerhysteresisresult}

`public readonly struct TriggerHysteresisResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TriggerHysteresisResult(bool IsPressed, bool JustPressed, bool JustReleased)` | — |
| Property | `bool IsPressed { get; init; }` | — |
| Property | `bool JustPressed { get; init; }` | — |
| Property | `bool JustReleased { get; init; }` | — |

## `GFramework.Gameplay.Common.Localization` {#ns-gframework-gameplay-common-localization}

### `LocaleDetectionRules` {#type-gframework-gameplay-common-localization-localedetectionrules}

`public static class LocaleDetectionRules`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string DetectBestLocale(IEnumerable<string?> candidates, IReadOnlyList<string> supportedLocales, string fallbackLocale)` | — |
| Method | `string DetectBestLocale(string? steamLanguage, string? osLocale, IReadOnlyList<string> supportedLocales, string fallbackLocale)` | — |
| Method | `string NormalizeLocaleTag(string? rawLocale)` | — |

### `LocaleFontProfile` {#type-gframework-gameplay-common-localization-localefontprofile}

`public sealed class LocaleFontProfile`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocaleFontProfile(LocaleScriptFamily ScriptFamily, string PrimaryFontTag, IReadOnlyList<string> FallbackFontTags, float LineHeightMultiplier, float BaseSizeScale, bool AllowWordBreakAnywhere)` | — |
| Property | `bool AllowWordBreakAnywhere { get; init; }` | — |
| Property | `float BaseSizeScale { get; init; }` | — |
| Property | `float LineHeightMultiplier { get; init; }` | — |
| Property | `IReadOnlyList<string> FallbackFontTags { get; init; }` | — |
| Property | `LocaleScriptFamily ScriptFamily { get; init; }` | — |
| Property | `string PrimaryFontTag { get; init; }` | — |
| Method | `LocaleFontProfile ResolveForLocale(string? locale)` | — |

### `LocaleScriptFamily` {#type-gframework-gameplay-common-localization-localescriptfamily}

`public enum LocaleScriptFamily`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Cyrillic` | — |
| Field | `Japanese` | — |
| Field | `Korean` | — |
| Field | `Latin` | — |
| Field | `SimplifiedChinese` | — |
| Field | `TraditionalChinese` | — |

### `LocalizedDataText` {#type-gframework-gameplay-common-localization-localizeddatatext}

`public sealed class LocalizedDataText`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizedDataText(IReadOnlyDictionary<string, string>? translations, string? defaultText)` | — |
| Property | `bool IsEmpty { get; }` | — |
| Property | `IReadOnlyDictionary<string, string> Translations { get; }` | — |
| Property | `string DefaultText { get; }` | — |
| Method | `bool TryResolve(string? locale, string? fallbackLocale, out string text)` | — |
| Method | `LocalizedDataText FromDictionary(IReadOnlyDictionary<string, string> translations, string? defaultText)` | — |
| Method | `LocalizedDataText FromText(string? text)` | — |
| Method | `string Resolve(string? locale, string? fallbackLocale)` | — |

## `GFramework.Gameplay.Common.Persistence` {#ns-gframework-gameplay-common-persistence}

### `DirtyFlushDebounceOptions` {#type-gframework-gameplay-common-persistence-dirtyflushdebounceoptions}

`public sealed class DirtyFlushDebounceOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DirtyFlushDebounceOptions(double IdleSeconds, double MinIntervalSeconds, double MaxDirtyAgeSeconds)` | — |
| Property | `double IdleSeconds { get; init; }` | — |
| Property | `double MaxDirtyAgeSeconds { get; init; }` | — |
| Property | `double MinIntervalSeconds { get; init; }` | — |
| Method | `void Validate(string paramName)` | — |

### `DirtyFlushDebouncePolicy` {#type-gframework-gameplay-common-persistence-dirtyflushdebouncepolicy}

`public sealed class DirtyFlushDebouncePolicy`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DirtyFlushDebouncePolicy(DirtyFlushDebounceOptions? options)` | — |
| Property | `bool HasFlushedRevision { get; }` | — |
| Property | `bool HasInFlightRevision { get; }` | — |
| Property | `bool IsDirty { get; }` | — |
| Property | `bool PendingHighPriorityFlush { get; }` | — |
| Property | `DirtyFlushDebounceOptions? Options { get; set; }` | — |
| Property | `double DirtyAgeSeconds { get; }` | — |
| Property | `double IdleElapsedSeconds { get; }` | — |
| Property | `double SinceLastFlushSeconds { get; }` | — |
| Property | `long DirtyRevision { get; }` | — |
| Property | `long InFlightRevision { get; }` | — |
| Property | `long LastFlushedRevision { get; }` | — |
| Method | `bool ShouldFlush(double deltaSeconds)` | — |
| Method | `bool TryReserveFlush(out long revision)` | — |
| Method | `long MarkDirty(bool highPriority)` | — |
| Method | `void MarkDirty(long revision, bool highPriority)` | — |
| Method | `void NotifyFlushFailed(long revision)` | — |
| Method | `void NotifyFlushSucceeded(long revision)` | — |
| Method | `void Reset()` | — |
| Method | `void Step(double deltaSeconds)` | — |
