// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace GFramework.Gameplay.Timing;

/// <summary>
///     携带强类型元数据载荷的纯 C# 确定性定时状态效果追踪器：
///     将来源实体、技能参数或效果载荷内联保存在连续条目结构中，支持叠加策略、周期衰减最低保留层数下限、
///     零分配稳态 <see cref="Tick" /> 派发与无损快照恢复。
/// </summary>
/// <typeparam name="TKey">状态效果键类型。</typeparam>
/// <typeparam name="TMetadata">附着于每个状态效果实例的强类型元数据（如来源实体 ID、伤害倍率或技能上下文）。</typeparam>
/// <param name="comparer">可选键比较器。</param>
public sealed class TimedEffectTracker<TKey, TMetadata>(IEqualityComparer<TKey>? comparer = null)
    where TKey : notnull
{
    private readonly Dictionary<TKey, int> _indexByKey = new(comparer);
    private readonly List<EffectEntry> _entries = [];
    private readonly List<TKey> _tickKeySnapshot = [];
    private long _nextInstanceId;
    private int _version;
    private bool _isTicking;

    private struct EffectEntry
    {
        public TKey Key;
        public long InstanceId;
        public int Stacks;
        public int MaxStacks;
        public double Remaining;
        public double Interval;
        public double IntervalAccumulator;
        public bool DecayStacksOnTick;
        public int MinStacksAfterDecay;
        public TMetadata Metadata;
    }

    /// <summary>周期触发效果允许的最小正间隔秒数（1 微秒），防止极小间隔在浮点容差下无限触发。</summary>
    public const double MinimumIntervalSeconds = TimedEffectTracker<TKey>.MinimumIntervalSeconds;

    /// <summary>获取当前生效中的状态效果数量。</summary>
    public int ActiveCount => _entries.Count;

    /// <summary>施加或刷新指定状态效果并附着强类型元数据。</summary>
    /// <param name="key">效果键。</param>
    /// <param name="durationSeconds">持续秒数（必须大于 0）。</param>
    /// <param name="metadata">附着于该效果的元数据载荷。</param>
    /// <param name="policy">重复施加时的叠加/续期策略。</param>
    /// <param name="stacks">本次施加层数（至少为 1）。</param>
    /// <param name="maxStacks">允许的最大层数（至少为 1）。</param>
    /// <param name="intervalSeconds">可选周期触发间隔秒数（0 表示非周期效果；正数必须大于等于 <see cref="MinimumIntervalSeconds" />）。</param>
    /// <param name="minStacksAfterDecay">
    ///     周期衰减允许的最低保留层数（非负整数；<c>0</c> 表示衰减至 0 时提前移除，正整数如 <c>1</c> 表示衰减后不低于该层数直至到期）。
    /// </param>
    /// <param name="updateMetadataOnRefresh">
    ///     当目标键已存在且策略非 <see cref="TimedEffectStackPolicy.Replace" /> 时，是否以新 <paramref name="metadata" /> 覆盖旧元数据（默认 <see langword="true" />）。
    /// </param>
    public void Apply(
        TKey key,
        double durationSeconds,
        TMetadata metadata,
        TimedEffectStackPolicy policy = TimedEffectStackPolicy.RefreshDuration,
        int stacks = 1,
        int maxStacks = 1,
        double intervalSeconds = 0.0,
        int minStacksAfterDecay = 0,
        bool updateMetadataOnRefresh = true)
    {
        ValidatePositiveFinite(durationSeconds, nameof(durationSeconds));
        ValidateInterval(intervalSeconds, nameof(intervalSeconds));
        ArgumentOutOfRangeException.ThrowIfLessThan(stacks, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxStacks, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(minStacksAfterDecay);

        var clampedStacks = Math.Min(stacks, maxStacks);
        var clampedMinDecay = Math.Min(minStacksAfterDecay, maxStacks);
        if (!_indexByKey.TryGetValue(key, out var idx))
        {
            _indexByKey[key] = _entries.Count;
            _entries.Add(new EffectEntry
            {
                Key = key,
                InstanceId = ++_nextInstanceId,
                Stacks = clampedStacks,
                MaxStacks = maxStacks,
                Remaining = durationSeconds,
                Interval = intervalSeconds,
                IntervalAccumulator = 0.0,
                DecayStacksOnTick = policy == TimedEffectStackPolicy.DecayStacksOnTick,
                MinStacksAfterDecay = clampedMinDecay,
                Metadata = metadata,
            });
            _version = unchecked(_version + 1);
            return;
        }

        var entry = _entries[idx];
        UpdateExistingEntry(
            ref entry,
            durationSeconds,
            metadata,
            policy,
            stacks,
            maxStacks,
            clampedStacks,
            intervalSeconds,
            clampedMinDecay,
            updateMetadataOnRefresh);
        _entries[idx] = entry;
        _version = unchecked(_version + 1);
    }

    private void UpdateExistingEntry(
        ref EffectEntry entry,
        double durationSeconds,
        TMetadata metadata,
        TimedEffectStackPolicy policy,
        int stacks,
        int maxStacks,
        int clampedStacks,
        double intervalSeconds,
        int clampedMinDecay,
        bool updateMetadataOnRefresh)
    {
        entry.MaxStacks = Math.Max(entry.MaxStacks, maxStacks);
        switch (policy)
        {
            case TimedEffectStackPolicy.RefreshDuration:
                entry.Remaining = Math.Max(entry.Remaining, durationSeconds);
                break;
            case TimedEffectStackPolicy.ExtendDuration:
                entry.Remaining += durationSeconds;
                break;
            case TimedEffectStackPolicy.AddStackAndRefresh:
                entry.Stacks = (int)Math.Min((long)entry.Stacks + stacks, entry.MaxStacks);
                entry.Remaining = Math.Max(entry.Remaining, durationSeconds);
                break;
            case TimedEffectStackPolicy.Replace:
                entry.InstanceId = ++_nextInstanceId;
                entry.Stacks = clampedStacks;
                entry.MaxStacks = maxStacks;
                entry.Remaining = durationSeconds;
                entry.Interval = intervalSeconds;
                entry.IntervalAccumulator = 0.0;
                entry.DecayStacksOnTick = false;
                entry.MinStacksAfterDecay = clampedMinDecay;
                entry.Metadata = metadata;
                break;
            case TimedEffectStackPolicy.DecayStacksOnTick:
                entry.Stacks = (int)Math.Min((long)entry.Stacks + stacks, entry.MaxStacks);
                entry.Remaining = Math.Max(entry.Remaining, durationSeconds);
                entry.DecayStacksOnTick = true;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(policy), policy, "Unknown stack policy.");
        }

        if (policy != TimedEffectStackPolicy.Replace)
        {
            if (updateMetadataOnRefresh)
            {
                entry.Metadata = metadata;
            }

            if (clampedMinDecay > 0)
            {
                entry.MinStacksAfterDecay = Math.Min(Math.Max(entry.MinStacksAfterDecay, clampedMinDecay), entry.MaxStacks);
            }
        }

        if (intervalSeconds > 0.0 && entry.Interval <= 0.0)
        {
            entry.Interval = intervalSeconds;
        }
    }

    /// <summary>主动移除指定状态效果。</summary>
    /// <param name="key">效果键。</param>
    /// <returns>原本存在并成功移除返回 <see langword="true" />。</returns>
    public bool Remove(TKey key)
    {
        if (!_indexByKey.TryGetValue(key, out var idx))
        {
            return false;
        }

        RemoveAtSwapBack(idx);
        return true;
    }

    /// <summary>动态增减已激活状态效果的叠加层数；若扣减后层数不大于 <c>0</c> 则立即移除该状态效果。</summary>
    /// <param name="key">效果键。</param>
    /// <param name="delta">层数变化量。</param>
    /// <returns>目标效果存在并完成调整返回 <see langword="true" />。</returns>
    public bool TryAdjustStacks(TKey key, int delta) => TryAdjustStacks(key, delta, out _);

    /// <summary>动态增减已激活状态效果的叠加层数并输出调整后的剩余层数。</summary>
    /// <param name="key">效果键。</param>
    /// <param name="delta">层数变化量。</param>
    /// <param name="resultingStacks">调整后的剩余层数。</param>
    /// <returns>目标效果存在并完成调整返回 <see langword="true" />。</returns>
    public bool TryAdjustStacks(TKey key, int delta, out int resultingStacks)
    {
        if (!_indexByKey.TryGetValue(key, out var idx))
        {
            resultingStacks = 0;
            return false;
        }

        var entry = _entries[idx];
        if (delta == 0)
        {
            resultingStacks = entry.Stacks;
            return true;
        }

        var updated = (long)entry.Stacks + delta;
        if (updated <= 0)
        {
            RemoveAtSwapBack(idx);
            resultingStacks = 0;
            return true;
        }

        entry.Stacks = (int)Math.Min(updated, entry.MaxStacks);
        _entries[idx] = entry;
        _version = unchecked(_version + 1);
        resultingStacks = entry.Stacks;
        return true;
    }

    /// <summary>尝试获取指定活动状态效果附着的元数据。</summary>
    /// <param name="key">效果键。</param>
    /// <param name="metadata">存在时输出附着的元数据，否则为默认值。</param>
    /// <returns>效果处于激活状态返回 <see langword="true" />。</returns>
    public bool TryGetMetadata(TKey key, out TMetadata metadata)
    {
        if (_indexByKey.TryGetValue(key, out var idx))
        {
            metadata = _entries[idx].Metadata;
            return true;
        }

        metadata = default!;
        return false;
    }

    /// <summary>获取指定活动状态效果的元数据；不存在时返回 <typeparamref name="TMetadata" /> 的默认值。</summary>
    /// <param name="key">效果键。</param>
    /// <returns>元数据载荷或默认值。</returns>
    public TMetadata? GetMetadataOrDefault(TKey key) =>
        _indexByKey.TryGetValue(key, out var idx) ? _entries[idx].Metadata : default;

    /// <summary>就地更新指定活动状态效果的元数据而不重置其层数、持续时间或周期计时。</summary>
    /// <param name="key">效果键。</param>
    /// <param name="metadata">新的元数据载荷。</param>
    /// <returns>目标效果存在并完成更新返回 <see langword="true" />。</returns>
    public bool TrySetMetadata(TKey key, TMetadata metadata)
    {
        if (!_indexByKey.TryGetValue(key, out var idx))
        {
            return false;
        }

        var entry = _entries[idx];
        entry.Metadata = metadata;
        _entries[idx] = entry;
        _version = unchecked(_version + 1);
        return true;
    }

    /// <summary>清空全部状态效果。</summary>
    public void Clear()
    {
        _entries.Clear();
        _indexByKey.Clear();
        _version = unchecked(_version + 1);
    }

    /// <summary>
    ///     推进全部活动状态效果，并在适当时机派发携带元数据的周期触发与过期回调。
    ///     稳态非重入调用复用内部键快照缓冲，不产生托管堆分配。
    /// </summary>
    /// <param name="deltaSeconds">推进的非负有限秒数。</param>
    /// <param name="onPeriodicTick">可选周期触发回调，参数为 <c>(效果键, 当前层数, 元数据)</c>。</param>
    /// <param name="onExpired">可选过期回调，参数为 <c>(到期效果键, 元数据)</c>。</param>
    /// <returns>本次步进中过期的效果数量。</returns>
    public int Tick(
        double deltaSeconds,
        Action<TKey, int, TMetadata>? onPeriodicTick = null,
        Action<TKey, TMetadata>? onExpired = null)
    {
        ValidateNonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
        if (deltaSeconds == 0.0 || _entries.Count == 0)
        {
            return 0;
        }

        if (_isTicking)
        {
            return TickReentrant(deltaSeconds, onPeriodicTick, onExpired);
        }

        _isTicking = true;
        _tickKeySnapshot.Clear();
        if (_tickKeySnapshot.Capacity < _entries.Count)
        {
            _tickKeySnapshot.Capacity = _entries.Count;
        }

        for (var i = 0; i < _entries.Count; i++)
        {
            _tickKeySnapshot.Add(_entries[i].Key);
        }

        try
        {
            var expiredCount = 0;
            for (var i = 0; i < _tickKeySnapshot.Count; i++)
            {
                if (TickSingleEffect(_tickKeySnapshot[i], deltaSeconds, onPeriodicTick, onExpired))
                {
                    expiredCount++;
                }
            }

            return expiredCount;
        }
        finally
        {
            _tickKeySnapshot.Clear();
            _isTicking = false;
        }
    }

    private int TickReentrant(
        double deltaSeconds,
        Action<TKey, int, TMetadata>? onPeriodicTick,
        Action<TKey, TMetadata>? onExpired)
    {
        var count = _entries.Count;
        var rented = ArrayPool<TKey>.Shared.Rent(count);
        for (var i = 0; i < count; i++)
        {
            rented[i] = _entries[i].Key;
        }

        try
        {
            var expiredCount = 0;
            for (var i = 0; i < count; i++)
            {
                if (TickSingleEffect(rented[i], deltaSeconds, onPeriodicTick, onExpired))
                {
                    expiredCount++;
                }
            }

            return expiredCount;
        }
        finally
        {
            ArrayPool<TKey>.Shared.Return(rented, clearArray: RuntimeHelpers.IsReferenceOrContainsReferences<TKey>());
        }
    }

    private bool TickSingleEffect(
        TKey key,
        double deltaSeconds,
        Action<TKey, int, TMetadata>? onPeriodicTick,
        Action<TKey, TMetadata>? onExpired)
    {
        if (!_indexByKey.TryGetValue(key, out var idx))
        {
            return false;
        }

        var entry = _entries[idx];
        var instanceId = entry.InstanceId;
        var effectiveDelta = Math.Min(deltaSeconds, entry.Remaining);
        entry.Remaining -= deltaSeconds;
        if (entry.Interval > 0.0)
        {
            entry.IntervalAccumulator += effectiveDelta;
        }

        _entries[idx] = entry;
        _version = unchecked(_version + 1);

        while (entry.Interval > 0.0)
        {
            var tolerance = Math.Min(1e-12, entry.Interval * 1e-9);
            if (entry.IntervalAccumulator <= 0.0 || entry.IntervalAccumulator + tolerance < entry.Interval)
            {
                break;
            }

            entry.IntervalAccumulator = Math.Max(0.0, entry.IntervalAccumulator - entry.Interval);
            var tickStacks = entry.Stacks;
            var tickMetadata = entry.Metadata;
            _entries[idx] = entry;
            onPeriodicTick?.Invoke(key, tickStacks, tickMetadata);

            if (!TryRefreshAfterPeriodicTick(key, instanceId, onExpired, out idx, out entry, out var expiredByDecay))
            {
                return expiredByDecay;
            }
        }

        if (entry.Remaining <= 0.0)
        {
            var expiredMetadata = entry.Metadata;
            RemoveAtSwapBack(idx);
            onExpired?.Invoke(key, expiredMetadata);
            return true;
        }

        return false;
    }

    private bool TryRefreshAfterPeriodicTick(
        TKey key,
        long expectedInstanceId,
        Action<TKey, TMetadata>? onExpired,
        out int index,
        out EffectEntry entry,
        out bool expiredByDecay)
    {
        expiredByDecay = false;
        if (!_indexByKey.TryGetValue(key, out index))
        {
            entry = default;
            return false;
        }

        entry = _entries[index];
        if (entry.InstanceId != expectedInstanceId)
        {
            return false;
        }

        if (entry.DecayStacksOnTick)
        {
            if (entry.MinStacksAfterDecay > 0)
            {
                if (entry.Stacks > entry.MinStacksAfterDecay)
                {
                    entry.Stacks--;
                    _entries[index] = entry;
                }
            }
            else
            {
                entry.Stacks--;
                if (entry.Stacks <= 0)
                {
                    var expiredMetadata = entry.Metadata;
                    RemoveAtSwapBack(index);
                    onExpired?.Invoke(key, expiredMetadata);
                    expiredByDecay = true;
                    return false;
                }

                _entries[index] = entry;
            }
        }

        return true;
    }

    /// <summary>判断指定状态效果当前是否处于激活状态。</summary>
    /// <param name="key">效果键。</param>
    /// <returns>处于激活状态返回 <see langword="true" />。</returns>
    public bool HasEffect(TKey key) => _indexByKey.ContainsKey(key);

    /// <summary>获取指定状态效果的当前叠加层数；不存在时返回 <c>0</c>。</summary>
    /// <param name="key">效果键。</param>
    /// <returns>当前层数。</returns>
    public int GetStacks(TKey key) => _indexByKey.TryGetValue(key, out var idx) ? _entries[idx].Stacks : 0;

    /// <summary>获取指定状态效果的剩余持续秒数；不存在时返回 <c>0</c>。</summary>
    /// <param name="key">效果键。</param>
    /// <returns>剩余秒数。</returns>
    public double GetRemaining(TKey key) => _indexByKey.TryGetValue(key, out var idx) ? _entries[idx].Remaining : 0.0;

    /// <summary>获取指定状态效果的周期衰减最低保留层数下限；不存在或未设置时返回 <c>0</c>。</summary>
    /// <param name="key">效果键。</param>
    /// <returns>最低保留层数下限。</returns>
    public int GetMinStacksAfterDecay(TKey key) =>
        _indexByKey.TryGetValue(key, out var idx) ? _entries[idx].MinStacksAfterDecay : 0;

    /// <summary>
    ///     零堆分配地遍历全部当前活动状态效果（含元数据）并回调 <paramref name="visitor" />。
    ///     遍历期间禁止对当前追踪器执行任何修改（如施加、移除、调层、改元数据、清空、步进或恢复快照），
    ///     否则将通过版本守卫立即抛出 <see cref="InvalidOperationException" />。
    /// </summary>
    /// <typeparam name="TState">透传给回调的上下文状态类型。</typeparam>
    /// <param name="visitor">对每个活动效果快照执行的无状态回调。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <exception cref="ArgumentNullException"><paramref name="visitor" /> 为空时抛出。</exception>
    /// <exception cref="InvalidOperationException">回调期间修改了当前追踪器时抛出。</exception>
    public void ForEachActive<TState>(Action<TimedEffectSnapshot<TKey, TMetadata>, TState> visitor, TState state)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        var expectedVersion = _version;
        var count = _entries.Count;
        for (var i = 0; i < count; i++)
        {
            visitor(CreateSnapshot(_entries[i]), state);
            if (_version != expectedVersion)
            {
                throw new InvalidOperationException(
                    "TimedEffectTracker was modified during ForEachActive enumeration.");
            }
        }
    }

    /// <summary>
    ///     零堆分配地将当前活动状态效果快照（含元数据）复制到调用方提供的目标切片（写满即停止）。
    /// </summary>
    /// <param name="destination">接收快照的调用方切片。</param>
    /// <returns>实际写入 <paramref name="destination" /> 的快照数量。</returns>
    public int CopyActiveTo(Span<TimedEffectSnapshot<TKey, TMetadata>> destination)
    {
        var count = Math.Min(_entries.Count, destination.Length);
        for (var i = 0; i < count; i++)
        {
            destination[i] = CreateSnapshot(_entries[i]);
        }

        return count;
    }

    /// <summary>导出当前全部活动状态效果的可序列化快照（含元数据与衰减下限）。</summary>
    /// <returns>状态效果快照数组。</returns>
    public TimedEffectSnapshot<TKey, TMetadata>[] CaptureState()
    {
        if (_entries.Count == 0)
        {
            return [];
        }

        var result = new TimedEffectSnapshot<TKey, TMetadata>[_entries.Count];
        for (var i = 0; i < _entries.Count; i++)
        {
            result[i] = CreateSnapshot(_entries[i]);
        }

        return result;
    }

    private static TimedEffectSnapshot<TKey, TMetadata> CreateSnapshot(EffectEntry e)
    {
        return new TimedEffectSnapshot<TKey, TMetadata>(
            e.Key,
            e.Stacks,
            e.MaxStacks,
            e.Remaining,
            e.Interval,
            e.IntervalAccumulator,
            e.Metadata)
        {
            DecayStacksOnTick = e.DecayStacksOnTick,
            MinStacksAfterDecay = e.MinStacksAfterDecay,
        };
    }

    /// <summary>从快照无损恢复全部活动状态效果与元数据载荷（重复键按末项覆盖去重）。</summary>
    /// <param name="snapshots">待恢复的状态快照集合。</param>
    public void RestoreState(ReadOnlySpan<TimedEffectSnapshot<TKey, TMetadata>> snapshots)
    {
        for (var i = 0; i < snapshots.Length; i++)
        {
            if (snapshots[i].Key is null)
            {
                throw new ArgumentException("Timed effect snapshot contains a null key.", nameof(snapshots));
            }
        }

        Clear();
        for (var i = 0; i < snapshots.Length; i++)
        {
            var s = snapshots[i];
            if (!double.IsFinite(s.RemainingSeconds) || s.RemainingSeconds <= 0.0)
            {
                continue;
            }

            var maxStacks = Math.Max(1, s.MaxStacks);
            var stacks = Math.Clamp(s.Stacks, 1, maxStacks);
            var interval = double.IsFinite(s.IntervalSeconds) && s.IntervalSeconds >= MinimumIntervalSeconds
                ? s.IntervalSeconds
                : 0.0;
            var acc = interval > 0.0 && double.IsFinite(s.IntervalAccumulatorSeconds) && s.IntervalAccumulatorSeconds > 0.0
                ? s.IntervalAccumulatorSeconds
                : 0.0;
            var entry = new EffectEntry
            {
                Key = s.Key,
                InstanceId = ++_nextInstanceId,
                Stacks = stacks,
                MaxStacks = maxStacks,
                Remaining = s.RemainingSeconds,
                Interval = interval,
                IntervalAccumulator = acc,
                DecayStacksOnTick = s.DecayStacksOnTick,
                MinStacksAfterDecay = Math.Clamp(s.MinStacksAfterDecay, 0, maxStacks),
                Metadata = s.Metadata,
            };

            if (_indexByKey.TryGetValue(s.Key, out var existingIndex))
            {
                _entries[existingIndex] = entry;
            }
            else
            {
                _indexByKey[s.Key] = _entries.Count;
                _entries.Add(entry);
            }
        }
    }

    private void RemoveAtSwapBack(int index)
    {
        var removedKey = _entries[index].Key;
        var lastIndex = _entries.Count - 1;
        if (index != lastIndex)
        {
            var moved = _entries[lastIndex];
            _entries[index] = moved;
            _indexByKey[moved.Key] = index;
        }

        _entries.RemoveAt(lastIndex);
        _indexByKey.Remove(removedKey);
        _version = unchecked(_version + 1);
    }

    private static void ValidatePositiveFinite(double value, string paramName)
    {
        if (!double.IsFinite(value) || value <= 0.0)
        {
            throw new ArgumentOutOfRangeException(paramName, value, "Value must be finite and positive.");
        }
    }

    private static void ValidateInterval(double value, string paramName)
    {
        ValidateNonNegativeFinite(value, paramName);
        if (value > 0.0 && value < MinimumIntervalSeconds)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                value,
                string.Create(CultureInfo.InvariantCulture, $"Positive interval must be at least {MinimumIntervalSeconds} seconds."));
        }
    }

    private static void ValidateNonNegativeFinite(double value, string paramName)
    {
        if (!double.IsFinite(value) || value < 0.0)
        {
            throw new ArgumentOutOfRangeException(paramName, value, "Value must be finite and non-negative.");
        }
    }
}
