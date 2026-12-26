// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Stats;

/// <summary>
///     Stateful, bucketed stat container managing base values, handle-tracked modifiers, per-stat dirty-flag caching,
///     source-based bulk removal, traced evaluation, and immutable snapshots backed by <see cref="StatEvaluator" />.
/// </summary>
/// <remarks>
///     Modifiers on each stat are deterministically ordered by bucket <c>Order</c> ascending and then by insertion
///     sequence (<see cref="StatModifierHandle.Id" />) ascending. When no explicit order is supplied,
///     <see cref="GetDefaultOrder" /> groups operations in standard gameplay phases (<c>Add</c> -> <c>PercentAdd</c> ->
///     <c>Multiply</c> -> <c>Maximum</c> -> <c>Minimum</c> -> <c>Override</c>) so consecutive <c>PercentAdd</c>
///     modifiers stack additively. This container has no internal locks; drive it from the owning simulation thread.
/// </remarks>
public sealed class StatContainer
{
    private readonly IEqualityComparer<string> _comparer;
    private readonly Dictionary<string, StatBucket> _stats;
    private readonly Dictionary<StatModifierHandle, string> _handleToStat = [];
    private readonly Dictionary<string, HashSet<StatModifierHandle>> _sourceToHandles = new(StringComparer.Ordinal);
    private long _nextHandleId;

    private static readonly Comparison<InternalModifier> _modifierComparison = CompareModifiers;

    /// <summary>Initializes an internal modifier record.</summary>
    /// <param name="handle">Unique modifier handle.</param>
    /// <param name="operation">Numeric stat operation.</param>
    /// <param name="order">Bucket evaluation order.</param>
    /// <param name="source">Provenance metadata.</param>
    [StructLayout(LayoutKind.Auto)]
    private readonly struct InternalModifier(
        StatModifierHandle handle,
        StatOperation operation,
        int order,
        StatOperationSource source)
    {

        /// <summary>Gets the unique modifier handle.</summary>
        public StatModifierHandle Handle
        {
            get;
        } = handle;

        /// <summary>Gets the stat operation.</summary>
        public StatOperation Operation
        {
            get;
        } = operation;

        /// <summary>Gets the bucket evaluation order.</summary>
        public int Order
        {
            get;
        } = order;

        /// <summary>Gets the provenance metadata.</summary>
        public StatOperationSource Source
        {
            get;
        } = source;
    }

    private sealed class StatBucket
    {
        /// <summary>Gets or sets the base value for this stat.</summary>
        public float BaseValue;

        /// <summary>Gets or sets the last evaluated value for this stat.</summary>
        public float CachedValue;

        /// <summary>Gets or sets a value indicating whether the cached value needs re-evaluation.</summary>
        public bool IsDirty = true;

        /// <summary>Gets or sets a value indicating whether modifiers need re-sorting before evaluation.</summary>
        public bool IsOrderDirty;

        /// <summary>Gets the active modifiers attached to this stat.</summary>
        public List<InternalModifier> Modifiers { get; } = [];

        /// <summary>Gets or sets the reusable operation buffer passed to <see cref="StatEvaluator" />.</summary>
        public StatOperation[] OperationBuffer = [];
    }

    /// <summary>Initializes an empty <see cref="StatContainer" />.</summary>
    /// <param name="comparer">Optional stat key comparer; defaults to <see cref="StringComparer.Ordinal" />.</param>
    public StatContainer(IEqualityComparer<string>? comparer = null)
    {
        _comparer = comparer ?? StringComparer.Ordinal;
        _stats = new Dictionary<string, StatBucket>(_comparer);
    }

    /// <summary>Gets the number of stats currently registered in this container.</summary>
    public int StatCount => _stats.Count;

    /// <summary>Gets the total number of active modifiers across all stats.</summary>
    public int ModifierCount => _handleToStat.Count;

    /// <summary>Gets a live read-only view of all registered stat keys.</summary>
    public IReadOnlyCollection<string> StatKeys => _stats.Keys;

    /// <summary>Returns the default bucket evaluation order for <paramref name="kind" />.</summary>
    /// <param name="kind">The stat operation kind.</param>
    /// <returns>The default bucket order value (lower values evaluate earlier).</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind" /> is not a recognized <see cref="StatOperationKind" />.</exception>
    public static int GetDefaultOrder(StatOperationKind kind) => kind switch
    {
        StatOperationKind.Add => 100,
        StatOperationKind.PercentAdd => 200,
        StatOperationKind.Multiply => 300,
        StatOperationKind.Maximum => 400,
        StatOperationKind.Minimum => 500,
        StatOperationKind.Override => 600,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown stat operation kind."),
    };

    /// <summary>Determines whether <paramref name="statKey" /> exists in this container.</summary>
    /// <param name="statKey">The stat key to check.</param>
    /// <returns><see langword="true" /> if registered; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    public bool ContainsStat(string statKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statKey);
        return _stats.ContainsKey(statKey);
    }

    /// <summary>Determines whether <paramref name="statKey" /> currently requires re-evaluation.</summary>
    /// <param name="statKey">The stat key to inspect.</param>
    /// <returns><see langword="true" /> if the stat is dirty; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    /// <exception cref="KeyNotFoundException"><paramref name="statKey" /> is not registered.</exception>
    public bool IsDirty(string statKey) => GetBucketOrThrow(statKey).IsDirty;

    /// <summary>Sets or updates the base value for <paramref name="statKey" /> and marks the stat dirty if the value changed.</summary>
    /// <param name="statKey">The stat key to define or update.</param>
    /// <param name="baseValue">The new base value.</param>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    public void SetBaseValue(string statKey, float baseValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statKey);
        if (_stats.TryGetValue(statKey, out var bucket))
        {
            if (BitConverter.SingleToInt32Bits(bucket.BaseValue) == BitConverter.SingleToInt32Bits(baseValue))
            {
                return;
            }

            bucket.BaseValue = baseValue;
            bucket.IsDirty = true;
            return;
        }

        _stats[statKey] = new StatBucket { BaseValue = baseValue, IsDirty = true };
    }

    /// <summary>Gets the base value of <paramref name="statKey" />.</summary>
    /// <param name="statKey">The stat key to look up.</param>
    /// <returns>The base value before modifiers.</returns>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    /// <exception cref="KeyNotFoundException"><paramref name="statKey" /> is not registered.</exception>
    public float GetBaseValue(string statKey) => GetBucketOrThrow(statKey).BaseValue;

    /// <summary>Attempts to retrieve the base value of <paramref name="statKey" />.</summary>
    /// <param name="statKey">The stat key to look up.</param>
    /// <param name="baseValue">When this method returns <see langword="true" />, contains the base value; otherwise <c>0</c>.</param>
    /// <returns><see langword="true" /> if <paramref name="statKey" /> is registered; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    public bool TryGetBaseValue(string statKey, out float baseValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statKey);
        if (_stats.TryGetValue(statKey, out var bucket))
        {
            baseValue = bucket.BaseValue;
            return true;
        }

        baseValue = 0f;
        return false;
    }

    /// <summary>Removes <paramref name="statKey" /> and all modifiers currently attached to it.</summary>
    /// <param name="statKey">The stat key to remove.</param>
    /// <returns><see langword="true" /> if the stat existed and was removed; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    public bool RemoveStat(string statKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statKey);
        if (!_stats.Remove(statKey, out var bucket))
        {
            return false;
        }

        for (var i = 0; i < bucket.Modifiers.Count; i++)
        {
            var modifier = bucket.Modifiers[i];
            _handleToStat.Remove(modifier.Handle);
            UntrackSourceHandle(modifier.Source.SourceId, modifier.Handle);
        }

        return true;
    }

    /// <summary>
    ///     Registers a modifier on <paramref name="statKey" /> (creating the stat with a base value of <c>0</c> if needed)
    ///     and returns a unique <see cref="StatModifierHandle" />.
    /// </summary>
    /// <param name="statKey">The target stat key.</param>
    /// <param name="operation">The numeric operation to apply.</param>
    /// <param name="source">Optional provenance metadata (label, source ID, category).</param>
    /// <param name="order">Optional explicit bucket order; defaults to <see cref="GetDefaultOrder" /> for <see cref="StatOperation.Kind" />.</param>
    /// <returns>The unique handle assigned to this modifier.</returns>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="StatOperation.Kind" /> is unrecognized.</exception>
    public StatModifierHandle AddModifier(
        string statKey,
        StatOperation operation,
        StatOperationSource source = default,
        int? order = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statKey);
        var defaultOrder = GetDefaultOrder(operation.Kind);
        var effectiveOrder = order ?? defaultOrder;

        var bucket = GetOrCreateBucket(statKey);
        var handle = new StatModifierHandle(checked(++_nextHandleId));
        var modifier = new InternalModifier(handle, operation, effectiveOrder, source);

        bucket.Modifiers.Add(modifier);
        bucket.IsOrderDirty = true;
        bucket.IsDirty = true;
        _handleToStat[handle] = statKey;
        TrackSourceHandle(source.SourceId, handle);
        return handle;
    }

    /// <summary>Removes a previously registered modifier by its handle.</summary>
    /// <param name="handle">The handle returned by <see cref="AddModifier" />.</param>
    /// <returns><see langword="true" /> if the modifier was found and removed; otherwise <see langword="false" />.</returns>
    public bool RemoveModifier(StatModifierHandle handle)
    {
        if (!handle.IsValid || !_handleToStat.Remove(handle, out var statKey))
        {
            return false;
        }

        if (!_stats.TryGetValue(statKey, out var bucket))
        {
            return false;
        }

        return RemoveHandleFromBucket(bucket, handle, untrackSource: true);
    }

    /// <summary>Removes all modifiers across all stats whose <see cref="StatOperationSource.SourceId" /> matches <paramref name="sourceId" />.</summary>
    /// <param name="sourceId">The non-empty source identifier to clear.</param>
    /// <returns>The number of modifiers removed.</returns>
    /// <exception cref="ArgumentException"><paramref name="sourceId" /> is <see langword="null" />, empty, or whitespace.</exception>
    public int ClearSource(string sourceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceId);
        if (!_sourceToHandles.Remove(sourceId, out var handles))
        {
            return 0;
        }

        var removed = 0;
        foreach (var handle in handles)
        {
            if (!_handleToStat.Remove(handle, out var statKey))
            {
                continue;
            }

            if (_stats.TryGetValue(statKey, out var bucket)
                && RemoveHandleFromBucket(bucket, handle, untrackSource: false))
            {
                removed++;
            }
        }

        return removed;
    }

    /// <summary>Removes all modifiers attached to <paramref name="statKey" /> while preserving its base value.</summary>
    /// <param name="statKey">The stat key whose modifiers should be cleared.</param>
    /// <returns>The number of modifiers removed.</returns>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    public int ClearModifiers(string statKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statKey);
        if (!_stats.TryGetValue(statKey, out var bucket) || bucket.Modifiers.Count == 0)
        {
            return 0;
        }

        var count = bucket.Modifiers.Count;
        for (var i = 0; i < count; i++)
        {
            var modifier = bucket.Modifiers[i];
            _handleToStat.Remove(modifier.Handle);
            UntrackSourceHandle(modifier.Source.SourceId, modifier.Handle);
        }

        bucket.Modifiers.Clear();
        bucket.IsOrderDirty = false;
        bucket.IsDirty = true;
        return count;
    }

    /// <summary>Removes all modifiers across every stat while preserving all registered base values.</summary>
    /// <returns>The total number of modifiers removed.</returns>
    public int ClearModifiers()
    {
        if (_handleToStat.Count == 0)
        {
            return 0;
        }

        var removed = _handleToStat.Count;
        foreach (var bucket in _stats.Values)
        {
            if (bucket.Modifiers.Count > 0)
            {
                bucket.Modifiers.Clear();
                bucket.IsOrderDirty = false;
                bucket.IsDirty = true;
            }
        }

        _handleToStat.Clear();
        _sourceToHandles.Clear();
        return removed;
    }

    /// <summary>Removes all stats, base values, and modifiers from the container.</summary>
    public void Clear()
    {
        _stats.Clear();
        _handleToStat.Clear();
        _sourceToHandles.Clear();
    }

    /// <summary>Returns a read-only snapshot of active modifiers on <paramref name="statKey" /> in evaluation order.</summary>
    /// <param name="statKey">The stat key to inspect.</param>
    /// <returns>An immutable ordered list of active modifiers (empty if the stat has none).</returns>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    /// <exception cref="KeyNotFoundException"><paramref name="statKey" /> is not registered.</exception>
    public IReadOnlyList<StatModifierEntry> GetModifiers(string statKey)
    {
        var bucket = GetBucketOrThrow(statKey);
        if (bucket.Modifiers.Count == 0)
        {
            return [];
        }

        EnsureSorted(bucket);
        var entries = new StatModifierEntry[bucket.Modifiers.Count];
        for (var i = 0; i < entries.Length; i++)
        {
            var modifier = bucket.Modifiers[i];
            entries[i] = new StatModifierEntry(
                modifier.Handle,
                statKey,
                modifier.Operation,
                modifier.Order,
                modifier.Source);
        }

        return Array.AsReadOnly(entries);
    }

    /// <summary>
    ///     Gets the evaluated value of <paramref name="statKey" />, returning the cached value when the stat is not dirty.
    /// </summary>
    /// <param name="statKey">The stat key to evaluate.</param>
    /// <returns>The evaluated stat value.</returns>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    /// <exception cref="KeyNotFoundException"><paramref name="statKey" /> is not registered.</exception>
    public float GetValue(string statKey)
    {
        var bucket = GetBucketOrThrow(statKey);
        EnsureEvaluated(bucket);
        return bucket.CachedValue;
    }

    /// <summary>
    ///     Attempts to get the evaluated value of <paramref name="statKey" />, returning the cached value when not dirty.
    /// </summary>
    /// <param name="statKey">The stat key to evaluate.</param>
    /// <param name="value">When this method returns <see langword="true" />, contains the evaluated stat value; otherwise <c>0</c>.</param>
    /// <returns><see langword="true" /> if <paramref name="statKey" /> is registered; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    public bool TryGetValue(string statKey, out float value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statKey);
        if (!_stats.TryGetValue(statKey, out var bucket))
        {
            value = 0f;
            return false;
        }

        EnsureEvaluated(bucket);
        value = bucket.CachedValue;
        return true;
    }

    /// <summary>Evaluates <paramref name="statKey" /> and captures its full step-by-step <see cref="StatEvaluationTrace" />.</summary>
    /// <param name="statKey">The stat key to evaluate.</param>
    /// <param name="trace">Receives the immutable step-by-step evaluation trace.</param>
    /// <returns>The evaluated final stat value.</returns>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    /// <exception cref="KeyNotFoundException"><paramref name="statKey" /> is not registered.</exception>
    public float GetValue(string statKey, out StatEvaluationTrace trace)
    {
        trace = EvaluateWithTrace(statKey);
        return trace.FinalValue;
    }

    /// <summary>
    ///     Evaluates <paramref name="statKey" /> via <see cref="StatEvaluator.EvaluateWithSourceTrace" />, refreshes the
    ///     per-stat cache, and returns the detailed provenance trace.
    /// </summary>
    /// <param name="statKey">The stat key to evaluate.</param>
    /// <returns>An immutable <see cref="StatEvaluationTrace" /> detailing every applied modifier step.</returns>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    /// <exception cref="KeyNotFoundException"><paramref name="statKey" /> is not registered.</exception>
    public StatEvaluationTrace EvaluateWithTrace(string statKey)
    {
        var bucket = GetBucketOrThrow(statKey);
        var count = bucket.Modifiers.Count;
        if (count == 0)
        {
            bucket.CachedValue = bucket.BaseValue;
            bucket.IsDirty = false;
            bucket.IsOrderDirty = false;
            return StatEvaluator.EvaluateWithSourceTrace(bucket.BaseValue, [], []);
        }

        EnsureSorted(bucket);
        var operations = new StatOperation[count];
        var sources = new StatOperationSource[count];
        for (var i = 0; i < count; i++)
        {
            var modifier = bucket.Modifiers[i];
            operations[i] = modifier.Operation;
            sources[i] = modifier.Source;
        }

        var trace = StatEvaluator.EvaluateWithSourceTrace(bucket.BaseValue, operations, sources);
        bucket.CachedValue = trace.FinalValue;
        bucket.IsDirty = false;
        return trace;
    }

    /// <summary>
    ///     Evaluates all dirty stats and captures an immutable <see cref="StatContainerSnapshot" /> of all current
    ///     evaluated and base values.
    /// </summary>
    /// <returns>An immutable snapshot independent of subsequent mutations to this container.</returns>
    public StatContainerSnapshot CaptureSnapshot()
    {
        var values = new Dictionary<string, float>(_stats.Count, _comparer);
        var baseValues = new Dictionary<string, float>(_stats.Count, _comparer);
        foreach (var pair in _stats)
        {
            var bucket = pair.Value;
            EnsureEvaluated(bucket);
            values[pair.Key] = bucket.CachedValue;
            baseValues[pair.Key] = bucket.BaseValue;
        }

        return new StatContainerSnapshot(values, baseValues);
    }

    private StatBucket GetOrCreateBucket(string statKey)
    {
        if (!_stats.TryGetValue(statKey, out var bucket))
        {
            bucket = new StatBucket();
            _stats[statKey] = bucket;
        }

        return bucket;
    }

    private StatBucket GetBucketOrThrow(string statKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statKey);
        if (!_stats.TryGetValue(statKey, out var bucket))
        {
            throw new KeyNotFoundException(
$"Stat '{statKey}' is not registered in this container.");
        }

        return bucket;
    }

    private bool RemoveHandleFromBucket(StatBucket bucket, StatModifierHandle handle, bool untrackSource)
    {
        for (var i = 0; i < bucket.Modifiers.Count; i++)
        {
            if (bucket.Modifiers[i].Handle != handle)
            {
                continue;
            }

            var sourceId = bucket.Modifiers[i].Source.SourceId;
            bucket.Modifiers.RemoveAt(i);
            bucket.IsDirty = true;
            if (untrackSource)
            {
                UntrackSourceHandle(sourceId, handle);
            }

            return true;
        }

        return false;
    }

    private void TrackSourceHandle(string? sourceId, StatModifierHandle handle)
    {
        if (string.IsNullOrEmpty(sourceId))
        {
            return;
        }

        if (!_sourceToHandles.TryGetValue(sourceId, out var handles))
        {
            handles = [];
            _sourceToHandles[sourceId] = handles;
        }

        handles.Add(handle);
    }

    private void UntrackSourceHandle(string? sourceId, StatModifierHandle handle)
    {
        if (string.IsNullOrEmpty(sourceId))
        {
            return;
        }

        if (_sourceToHandles.TryGetValue(sourceId, out var handles))
        {
            handles.Remove(handle);
            if (handles.Count == 0)
            {
                _sourceToHandles.Remove(sourceId);
            }
        }
    }

    private static int CompareModifiers(InternalModifier left, InternalModifier right)
    {
        var orderCmp = left.Order.CompareTo(right.Order);
        return orderCmp != 0 ? orderCmp : left.Handle.Id.CompareTo(right.Handle.Id);
    }

    private static void EnsureSorted(StatBucket bucket)
    {
        if (!bucket.IsOrderDirty)
        {
            return;
        }

        if (bucket.Modifiers.Count > 1)
        {
            bucket.Modifiers.Sort(_modifierComparison);
        }

        bucket.IsOrderDirty = false;
    }

    private static void EnsureEvaluated(StatBucket bucket)
    {
        if (!bucket.IsDirty)
        {
            return;
        }

        var count = bucket.Modifiers.Count;
        if (count == 0)
        {
            bucket.CachedValue = bucket.BaseValue;
            bucket.IsDirty = false;
            bucket.IsOrderDirty = false;
            return;
        }

        EnsureSorted(bucket);
        if (bucket.OperationBuffer.Length < count)
        {
            bucket.OperationBuffer = new StatOperation[count];
        }

        for (var i = 0; i < count; i++)
        {
            bucket.OperationBuffer[i] = bucket.Modifiers[i].Operation;
        }

        bucket.CachedValue = StatEvaluator.Evaluate(bucket.BaseValue, bucket.OperationBuffer.AsSpan(0, count));
        bucket.IsDirty = false;
    }
}
