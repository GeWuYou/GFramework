// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using Godot;

namespace GFramework.Godot.Vfx.Text;

/// <summary>
///     纯托管世界空间飘字数值聚合器：在短时间窗内合并同一目标与分类的连续伤害/治疗跳字，
///     支持同屏条目上限、单目标条目上限、局部空间聚簇上限、径向防重叠分离、上升位移推进与自定义格式化，
///     避免高频 DoT/霰弹满屏堆叠掉帧与文字互遮。
/// </summary>
public sealed class FloatingNumberAggregator
{
    private const float GoldenAngleRadians = 2.39996323f;

    private struct EntrySlot
    {
        public long Id;
        public long TargetId;
        public string Category;
        public double Amount;
        public string DisplayText;
        public Vector2 WorldPosition;
        public Color Color;
        public float Scale;
        public double AgeSeconds;
        public double LifetimeSeconds;
        public FloatingTextStyleOverride StyleOverride;
        public FloatingTextEntry? CachedEntry;

        public readonly FloatingTextSnapshot ToSnapshot() =>
            new(
                Id,
                TargetId,
                Category,
                Amount,
                DisplayText,
                WorldPosition,
                Color,
                Scale,
                AgeSeconds,
                LifetimeSeconds,
                StyleOverride);
    }

    private readonly List<EntrySlot> _slots = [];
    private readonly LiveEntriesView _entriesView;
    private int _version;
    private readonly int _maxEntries;
    private readonly double _mergeWindowSeconds;
    private readonly float _riseSpeedPxPerSecond;
    private int _maxPerTarget;
    private int _maxPerSpatialCluster;
    private float _spatialClusterRadiusPx = 36f;
    private float _radialSeparationPx;
    private long _nextId;

    /// <summary>初始化飘字聚合器。</summary>
    /// <param name="maxEntries">同屏最大飘字数量上限（默认 <c>64</c>）。</param>
    /// <param name="mergeWindowSeconds">同目标同分类数值合并窗口（秒，默认 <c>0.25</c> 秒；设 0 禁用合并）。</param>
    /// <param name="riseSpeedPxPerSecond">飘字每秒向上飘移像素速率（默认 <c>42f</c>）。</param>
    public FloatingNumberAggregator(
        int maxEntries = 64,
        double mergeWindowSeconds = 0.25,
        float riseSpeedPxPerSecond = 42f)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxEntries, 1);
        if (!double.IsFinite(mergeWindowSeconds) || mergeWindowSeconds < 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(mergeWindowSeconds), mergeWindowSeconds, "Merge window must be non-negative.");
        }

        _maxEntries = maxEntries;
        _mergeWindowSeconds = mergeWindowSeconds;
        _riseSpeedPxPerSecond = float.IsFinite(riseSpeedPxPerSecond) ? riseSpeedPxPerSecond : 42f;
        _entriesView = new LiveEntriesView(this);
    }

    /// <summary>使用完整密度控制与防重叠参数初始化飘字聚合器。</summary>
    /// <param name="maxEntries">同屏最大飘字数量上限。</param>
    /// <param name="mergeWindowSeconds">同目标同分类数值合并窗口（秒）。</param>
    /// <param name="riseSpeedPxPerSecond">飘字每秒向上飘移像素速率。</param>
    /// <param name="maxPerTarget">单个目标（非 0 <c>TargetId</c>）同时允许保留的最大飘字数（<c>0</c> 表示不限制）。</param>
    /// <param name="maxPerSpatialCluster">局部空间聚簇内允许保留的最大飘字数（<c>0</c> 表示不限制）。</param>
    /// <param name="spatialClusterRadiusPx">局部空间聚簇判定半径（像素，默认 <c>36f</c>）。</param>
    /// <param name="radialSeparationPx">重叠飘字的确定性径向散开基础半径（像素，默认 <c>0f</c> 禁用）。</param>
    public FloatingNumberAggregator(
        int maxEntries,
        double mergeWindowSeconds,
        float riseSpeedPxPerSecond,
        int maxPerTarget,
        int maxPerSpatialCluster = 0,
        float spatialClusterRadiusPx = 36f,
        float radialSeparationPx = 0f)
        : this(maxEntries, mergeWindowSeconds, riseSpeedPxPerSecond)
    {
        MaxPerTarget = maxPerTarget;
        MaxPerSpatialCluster = maxPerSpatialCluster;
        SpatialClusterRadiusPx = spatialClusterRadiusPx;
        RadialSeparationPx = radialSeparationPx;
    }

    /// <summary>获取当前活跃飘字条数（零堆分配）。</summary>
    public int Count => _slots.Count;

    /// <summary>获取当前活跃飘字列表的实时只读视图（按槽位懒缓存条目，热路径请优先使用 <see cref="ForEachActive{TState}" /> 或 <see cref="CopyActiveTo" />）。</summary>
    public IReadOnlyList<FloatingTextEntry> Entries => _entriesView;

    /// <summary>零堆分配遍历全部当前活跃飘字快照；遍历期间禁止修改集合。</summary>
    /// <typeparam name="TState">调用方上下文状态类型。</typeparam>
    /// <param name="visitor">逐条处理活跃飘字快照与状态的回调。</param>
    /// <param name="state">传递给回调的上下文状态。</param>
    /// <exception cref="InvalidOperationException">回调重入修改当前聚合器集合时抛出。</exception>
    public void ForEachActive<TState>(Action<FloatingTextSnapshot, TState> visitor, TState state)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        var expectedVersion = _version;
        var count = _slots.Count;
        for (var i = 0; i < count; i++)
        {
            if (_version != expectedVersion)
            {
                throw new InvalidOperationException("FloatingNumberAggregator was modified during ForEachActive enumeration.");
            }

            visitor(_slots[i].ToSnapshot(), state);
        }

        if (_version != expectedVersion)
        {
            throw new InvalidOperationException("FloatingNumberAggregator was modified during ForEachActive enumeration.");
        }
    }

    /// <summary>将当前活跃飘字快照零分配复制到目标切片中，返回实际写入条数。</summary>
    /// <param name="destination">目标快照切片。</param>
    /// <returns>实际写入到 <paramref name="destination" /> 的条目数量。</returns>
    public int CopyActiveTo(Span<FloatingTextSnapshot> destination)
    {
        var span = CollectionsMarshal.AsSpan(_slots);
        var count = Math.Min(span.Length, destination.Length);
        for (var i = 0; i < count; i++)
        {
            destination[i] = span[i].ToSnapshot();
        }

        return count;
    }

    /// <summary>按索引读取单条活跃飘字的零分配快照（供渲染覆盖层直接遍历）。</summary>
    /// <param name="index">槽位索引。</param>
    /// <returns>对应的只读快照。</returns>
    internal FloatingTextSnapshot GetSnapshotAt(int index) => _slots[index].ToSnapshot();

    /// <summary>获取或设置单个非零目标允许同时保留的最大飘字条目数（<c>0</c> 表示不限制）。</summary>
    public int MaxPerTarget
    {
        get => _maxPerTarget;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _maxPerTarget = value;
        }
    }

    /// <summary>获取或设置局部空间聚簇内允许同时保留的最大飘字条目数（<c>0</c> 表示不限制）。</summary>
    public int MaxPerSpatialCluster
    {
        get => _maxPerSpatialCluster;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _maxPerSpatialCluster = value;
        }
    }

    /// <summary>获取或设置局部空间聚簇检测半径（像素，默认 <c>36f</c>）。</summary>
    public float SpatialClusterRadiusPx
    {
        get => _spatialClusterRadiusPx;
        set
        {
            if (!float.IsFinite(value) || value < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "Spatial cluster radius must be finite and non-negative.");
            }

            _spatialClusterRadiusPx = value;
        }
    }

    /// <summary>获取或设置重叠飘字的确定性径向分离基础半径（像素；<c>0f</c> 表示不偏移）。</summary>
    public float RadialSeparationPx
    {
        get => _radialSeparationPx;
        set
        {
            if (!float.IsFinite(value) || value < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "Radial separation radius must be finite and non-negative.");
            }

            _radialSeparationPx = value;
        }
    }

    /// <summary>推送一条数值飘字；若存在同一 <paramref name="targetId" /> 与 <paramref name="category" /> 且仍在合并窗内，则累加数值并刷新寿命。</summary>
    /// <param name="targetId">目标实体 ID（非 0 时参与合并；0 表示不合并的独立飘字）。</param>
    /// <param name="category">飘字分类标识（如 <c>"damage"</c>、<c>"heal"</c>）。</param>
    /// <param name="amount">数值增量。</param>
    /// <param name="worldPosition">世界坐标。</param>
    /// <param name="color">文字颜色。</param>
    /// <param name="scale">文字缩放倍率（默认 <c>1.0f</c>）。</param>
    /// <param name="lifetimeSeconds">存活时长（秒，默认 <c>0.85</c> 秒）。</param>
    /// <param name="formatter">可选数值格式化委托；为空时以整数/小数紧凑格式输出。</param>
    /// <returns>新增或合并后的飘字条目。</returns>
    public FloatingTextEntry PushNumber(
        long targetId,
        string category,
        double amount,
        Vector2 worldPosition,
        Color color,
        float scale = 1.0f,
        double lifetimeSeconds = 0.85,
        Func<double, string>? formatter = null)
    {
        var safeCategory = category ?? string.Empty;
        var safeLifetime = double.IsFinite(lifetimeSeconds) && lifetimeSeconds > 0.05 ? lifetimeSeconds : 0.85;
        var safeScale = float.IsFinite(scale) && scale > 0.1f ? scale : 1.0f;

        if (targetId != 0 && _mergeWindowSeconds > 0.0)
        {
            for (var i = _slots.Count - 1; i >= 0; i--)
            {
                var existing = _slots[i];
                if (existing.TargetId == targetId &&
                    existing.AgeSeconds <= _mergeWindowSeconds &&
                    string.Equals(existing.Category, safeCategory, StringComparison.Ordinal))
                {
                    var combined = existing.Amount + amount;
                    var mergedPos = ApplyRadialSeparation(worldPosition, excludeIndex: i, angleSlot: existing.Id);
                    existing.Amount = combined;
                    existing.DisplayText = FormatAmount(combined, formatter);
                    existing.WorldPosition = mergedPos;
                    existing.Scale = MathF.Max(existing.Scale, safeScale);
                    existing.AgeSeconds = 0.0;
                    existing.LifetimeSeconds = Math.Max(existing.LifetimeSeconds, safeLifetime);
                    var updated = existing.ToSnapshot().ToEntry();
                    existing.CachedEntry = updated;
                    _slots[i] = existing;
                    _version++;
                    EnforceSpatialClusterCap(mergedPos, excludeId: existing.Id, maxAllowedOther: _maxPerSpatialCluster - 1);
                    return updated;
                }
            }
        }

        return AddEntry(targetId, safeCategory, amount, FormatAmount(amount, formatter), worldPosition, color, safeScale, safeLifetime);
    }

    /// <summary>推送一条携带单条目弹性过冲与描边样式覆写的数值飘字。</summary>
    /// <param name="targetId">目标实体 ID（非 0 时参与合并）。</param>
    /// <param name="category">飘字分类标识。</param>
    /// <param name="amount">数值增量。</param>
    /// <param name="worldPosition">世界坐标。</param>
    /// <param name="color">文字颜色。</param>
    /// <param name="styleOverride">单条目弹性过冲与描边覆写参数。</param>
    /// <param name="scale">文字缩放倍率（默认 <c>1.0f</c>）。</param>
    /// <param name="lifetimeSeconds">存活时长（秒，默认 <c>0.85</c> 秒）。</param>
    /// <param name="formatter">可选数值格式化委托。</param>
    /// <returns>新增或合并后并应用样式覆写的飘字条目。</returns>
    public FloatingTextEntry PushNumber(
        long targetId,
        string category,
        double amount,
        Vector2 worldPosition,
        Color color,
        FloatingTextStyleOverride styleOverride,
        float scale = 1.0f,
        double lifetimeSeconds = 0.85,
        Func<double, string>? formatter = null)
    {
        var entry = PushNumber(targetId, category, amount, worldPosition, color, scale, lifetimeSeconds, formatter);
        return ReplaceEntryWithStyleOverride(entry, styleOverride);
    }

    /// <summary>推送一条纯文本状态飘字（不参与数值合并，如“闪避”、“免疫”）。</summary>
    /// <param name="text">展示文本。</param>
    /// <param name="worldPosition">世界坐标。</param>
    /// <param name="color">文字颜色。</param>
    /// <param name="scale">文字缩放倍率。</param>
    /// <param name="lifetimeSeconds">存活时长（秒）。</param>
    /// <returns>新增的飘字条目。</returns>
    public FloatingTextEntry PushText(
        string text,
        Vector2 worldPosition,
        Color color,
        float scale = 1.0f,
        double lifetimeSeconds = 0.95)
    {
        var safeLifetime = double.IsFinite(lifetimeSeconds) && lifetimeSeconds > 0.05 ? lifetimeSeconds : 0.95;
        var safeScale = float.IsFinite(scale) && scale > 0.1f ? scale : 1.0f;
        return AddEntry(0L, "text", 0.0, text ?? string.Empty, worldPosition, color, safeScale, safeLifetime);
    }

    /// <summary>推送一条携带单条目弹性过冲与描边样式覆写的纯文本状态飘字。</summary>
    /// <param name="text">展示文本。</param>
    /// <param name="worldPosition">世界坐标。</param>
    /// <param name="color">文字颜色。</param>
    /// <param name="styleOverride">单条目弹性过冲与描边覆写参数。</param>
    /// <param name="scale">文字缩放倍率（默认 <c>1.0f</c>）。</param>
    /// <param name="lifetimeSeconds">存活时长（秒，默认 <c>0.95</c> 秒）。</param>
    /// <returns>新增并应用样式覆写的飘字条目。</returns>
    public FloatingTextEntry PushText(
        string text,
        Vector2 worldPosition,
        Color color,
        FloatingTextStyleOverride styleOverride,
        float scale = 1.0f,
        double lifetimeSeconds = 0.95)
    {
        var entry = PushText(text, worldPosition, color, scale, lifetimeSeconds);
        return ReplaceEntryWithStyleOverride(entry, styleOverride);
    }

    private FloatingTextEntry ReplaceEntryWithStyleOverride(FloatingTextEntry entry, FloatingTextStyleOverride styleOverride)
    {
        var styled = entry.WithStyleOverride(styleOverride);
        var span = CollectionsMarshal.AsSpan(_slots);
        for (var i = span.Length - 1; i >= 0; i--)
        {
            if (span[i].Id == entry.Id)
            {
                ref var slot = ref span[i];
                slot.StyleOverride = MergeStyleOverride(slot.StyleOverride, styleOverride);
                slot.CachedEntry = styled;
                _version++;
                break;
            }
        }

        return styled;
    }

    private static FloatingTextStyleOverride MergeStyleOverride(
        FloatingTextStyleOverride existing,
        FloatingTextStyleOverride next) =>
        new()
        {
            EnablePopOvershoot = next.EnablePopOvershoot ?? existing.EnablePopOvershoot,
            PopStartScale = next.PopStartScale ?? existing.PopStartScale,
            PopOvershootPeakScale = next.PopOvershootPeakScale ?? existing.PopOvershootPeakScale,
            PopDurationNormalized = next.PopDurationNormalized ?? existing.PopDurationNormalized,
            UseStringOutline = next.UseStringOutline ?? existing.UseStringOutline,
            OutlineSizePx = next.OutlineSizePx ?? existing.OutlineSizePx,
            DrawOutline = next.DrawOutline ?? existing.DrawOutline,
            OutlineThicknessPx = next.OutlineThicknessPx ?? existing.OutlineThicknessPx,
            OutlineColor = next.OutlineColor ?? existing.OutlineColor,
        };

    /// <summary>按帧增量原地推进全部飘字的上升位移与寿命并回收已过期条目（稳态零堆分配）。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <param name="reducedMotion">开启减少动态时停止垂直上升位移，仅保持原位淡出。</param>
    public void Update(double deltaSeconds, bool reducedMotion = false)
    {
        if (!double.IsFinite(deltaSeconds) || deltaSeconds <= 0.0 || _slots.Count == 0)
        {
            return;
        }

        var dy = reducedMotion ? 0f : -_riseSpeedPxPerSecond * (float)deltaSeconds;
        var span = CollectionsMarshal.AsSpan(_slots);
        var write = 0;
        for (var i = 0; i < span.Length; i++)
        {
            ref var slot = ref span[i];
            var nextAge = slot.AgeSeconds + deltaSeconds;
            if (nextAge >= slot.LifetimeSeconds)
            {
                continue;
            }

            slot.AgeSeconds = nextAge;
            if (dy != 0f)
            {
                slot.WorldPosition = new Vector2(slot.WorldPosition.X, slot.WorldPosition.Y + dy);
            }

            slot.CachedEntry = null;
            if (write != i)
            {
                span[write] = slot;
            }

            write++;
        }

        if (write < _slots.Count)
        {
            _slots.RemoveRange(write, _slots.Count - write);
        }

        _version++;
    }

    /// <summary>清空全部活跃飘字。</summary>
    public void Clear()
    {
        _slots.Clear();
        _version++;
    }

    private FloatingTextEntry GetEntryAt(int index)
    {
        var span = CollectionsMarshal.AsSpan(_slots);
        if ((uint)index >= (uint)span.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "Index was out of range.");
        }

        ref var slot = ref span[index];
        return slot.CachedEntry ??= slot.ToSnapshot().ToEntry();
    }

    private FloatingTextEntry AddEntry(
        long targetId,
        string category,
        double amount,
        string displayText,
        Vector2 worldPosition,
        Color color,
        float scale,
        double lifetimeSeconds)
    {
        EnforceTargetCap(targetId);
        var nextId = ++_nextId;
        var positioned = ApplyRadialSeparation(worldPosition, excludeIndex: -1, angleSlot: nextId);
        EnforceSpatialClusterCap(positioned, excludeId: -1, maxAllowedOther: _maxPerSpatialCluster - 1);
        while (_slots.Count >= _maxEntries)
        {
            _slots.RemoveAt(0);
        }

        var entry = new FloatingTextEntry(
            nextId,
            targetId,
            category,
            amount,
            displayText,
            positioned,
            color,
            scale,
            AgeSeconds: 0.0,
            lifetimeSeconds);
        _slots.Add(new EntrySlot
        {
            Id = nextId,
            TargetId = targetId,
            Category = category,
            Amount = amount,
            DisplayText = displayText,
            WorldPosition = positioned,
            Color = color,
            Scale = scale,
            AgeSeconds = 0.0,
            LifetimeSeconds = lifetimeSeconds,
            StyleOverride = default,
            CachedEntry = entry,
        });
        _version++;
        return entry;
    }

    private void EnforceTargetCap(long targetId)
    {
        if (_maxPerTarget <= 0 || targetId == 0)
        {
            return;
        }

        var count = 0;
        var oldestIndex = -1;
        for (var i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].TargetId == targetId)
            {
                if (oldestIndex < 0)
                {
                    oldestIndex = i;
                }

                count++;
            }
        }

        while (count >= _maxPerTarget && oldestIndex >= 0)
        {
            _slots.RemoveAt(oldestIndex);
            _version++;
            count--;
            oldestIndex = -1;
            for (var i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].TargetId == targetId)
                {
                    oldestIndex = i;
                    break;
                }
            }
        }
    }

    private void EnforceSpatialClusterCap(Vector2 worldPosition, long excludeId, int maxAllowedOther)
    {
        if (_maxPerSpatialCluster <= 0 || _spatialClusterRadiusPx <= 0f)
        {
            return;
        }

        var limit = Math.Max(0, maxAllowedOther);
        var radiusSq = _spatialClusterRadiusPx * _spatialClusterRadiusPx;
        while (CountEntriesWithinRadiusExcludingId(worldPosition, radiusSq, excludeId, out var oldestIndex) > limit &&
               oldestIndex >= 0)
        {
            _slots.RemoveAt(oldestIndex);
            _version++;
        }
    }

    private Vector2 ApplyRadialSeparation(Vector2 worldPosition, int excludeIndex, long angleSlot)
    {
        if (_radialSeparationPx <= 0f)
        {
            return worldPosition;
        }

        var radiusSq = _radialSeparationPx * _radialSeparationPx;
        var nearby = CountEntriesWithinRadius(worldPosition, radiusSq, excludeIndex, out _);
        if (nearby <= 0)
        {
            return worldPosition;
        }

        var baseAngle = (angleSlot * GoldenAngleRadians) - (MathF.PI * 0.5f);
        var dist = _radialSeparationPx * (0.65f + (0.25f * Math.Min(nearby - 1, 4)));
        var bestPosition = worldPosition;
        var bestMinDistSq = ComputeMinimumDistanceSq(worldPosition, excludeIndex);
        const int CandidateCount = 8;
        const float AngleStep = (MathF.PI * 2f) / CandidateCount;
        for (var c = 0; c < CandidateCount; c++)
        {
            var angle = baseAngle + (c * AngleStep);
            var candidate = worldPosition + new Vector2(MathF.Cos(angle) * dist, MathF.Sin(angle) * dist * 0.65f);
            var candidateMinDistSq = ComputeMinimumDistanceSq(candidate, excludeIndex);
            if (candidateMinDistSq > bestMinDistSq)
            {
                bestMinDistSq = candidateMinDistSq;
                bestPosition = candidate;
            }
        }

        return bestPosition;
    }

    private float ComputeMinimumDistanceSq(Vector2 position, int excludeIndex)
    {
        var minDistSq = float.PositiveInfinity;
        for (var i = 0; i < _slots.Count; i++)
        {
            if (i == excludeIndex)
            {
                continue;
            }

            var dx = _slots[i].WorldPosition.X - position.X;
            var dy = _slots[i].WorldPosition.Y - position.Y;
            var distSq = (dx * dx) + (dy * dy);
            if (distSq < minDistSq)
            {
                minDistSq = distSq;
            }
        }

        return minDistSq;
    }

    private int CountEntriesWithinRadiusExcludingId(Vector2 center, float radiusSq, long excludeId, out int oldestIndex)
    {
        var count = 0;
        oldestIndex = -1;
        for (var i = 0; i < _slots.Count; i++)
        {
            if (excludeId >= 0 && _slots[i].Id == excludeId)
            {
                continue;
            }

            var dx = _slots[i].WorldPosition.X - center.X;
            var dy = _slots[i].WorldPosition.Y - center.Y;
            if (((dx * dx) + (dy * dy)) <= radiusSq)
            {
                if (oldestIndex < 0)
                {
                    oldestIndex = i;
                }

                count++;
            }
        }

        return count;
    }

    private int CountEntriesWithinRadius(Vector2 center, float radiusSq, int excludeIndex, out int oldestIndex)
    {
        var count = 0;
        oldestIndex = -1;
        for (var i = 0; i < _slots.Count; i++)
        {
            if (i == excludeIndex)
            {
                continue;
            }

            var dx = _slots[i].WorldPosition.X - center.X;
            var dy = _slots[i].WorldPosition.Y - center.Y;
            if (((dx * dx) + (dy * dy)) <= radiusSq)
            {
                if (oldestIndex < 0)
                {
                    oldestIndex = i;
                }

                count++;
            }
        }

        return count;
    }

    private static string FormatAmount(double value, Func<double, string>? formatter)
    {
        if (formatter is not null)
        {
            return formatter(value);
        }

        var rounded = Math.Round(value, MidpointRounding.AwayFromZero);
        return Math.Abs(value - rounded) < 0.05
            ? rounded.ToString("0", CultureInfo.InvariantCulture)
            : value.ToString("0.0", CultureInfo.InvariantCulture);
    }

    private sealed class LiveEntriesView(FloatingNumberAggregator owner) : IReadOnlyList<FloatingTextEntry>
    {
        public int Count => owner._slots.Count;

        public FloatingTextEntry this[int index] => owner.GetEntryAt(index);

        public IEnumerator<FloatingTextEntry> GetEnumerator()
        {
            var expectedVersion = owner._version;
            var count = owner._slots.Count;
            for (var i = 0; i < count; i++)
            {
                if (owner._version != expectedVersion)
                {
                    throw new InvalidOperationException("FloatingNumberAggregator was modified during Entries enumeration.");
                }

                yield return owner.GetEntryAt(i);
            }

            if (owner._version != expectedVersion)
            {
                throw new InvalidOperationException("FloatingNumberAggregator was modified during Entries enumeration.");
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
