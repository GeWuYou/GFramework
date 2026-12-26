// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using GFramework.Core.Abstractions.Diagnostics;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     通用命名低频关键操作耗时统计器（如存档导出、序列化写盘、关卡生成、字形预热）：
///     按名称维护累计次数、平均耗时、近期滚动窗口 P95 与历史峰值。
/// </summary>
/// <remarks>
///     线程安全契约：所有公开方法均通过内部互斥锁保护，支持多线程并发记录与诊断快照采集；
///     首次注册某操作名称后，稳态 <see cref="Record(string, double)" /> 与 <see cref="BeginOperation(string)" /> 均不产生托管堆分配。
/// </remarks>
public sealed class NamedLatencyTracker
{
    private static readonly double _ticksToMs = 1000.0 / Stopwatch.Frequency;

    private sealed class CounterBucket(string name, int windowSize)
    {
        public string Name { get; } = name;
        public double[] Ring { get; } = new double[windowSize];
        public int Head;
        public int CountInRing;
        public long TotalCount;
        public double TotalMs;
        public double MaxMs;
    }

#if NET9_0_OR_GREATER
    private readonly Lock _sync = new();
#else
    private readonly object _sync = new();
#endif
    private readonly int _windowSize;
    private readonly Dictionary<string, CounterBucket> _buckets = new(StringComparer.Ordinal);
    private readonly double[] _sortScratch;

    /// <summary>
    ///     使用指定单操作 P95 滚动窗口容量初始化命名延迟追踪器。
    /// </summary>
    /// <param name="windowSizePerOperation">每个操作保留的近期样本容量（默认 64，范围 8..2048）。</param>
    public NamedLatencyTracker(int windowSizePerOperation = 64)
    {
        _windowSize = Math.Clamp(windowSizePerOperation, 8, 2048);
        _sortScratch = new double[_windowSize];
    }

    /// <summary>
    ///     开启一次带 <see langword="using" /> 自动计时的低频关键操作作用域。
    /// </summary>
    /// <param name="operationName">操作名称标识。</param>
    /// <returns>释放时自动提交耗时至当前追踪器的值类型令牌。</returns>
    public LatencyOperationToken BeginOperation(string operationName)
    {
        if (string.IsNullOrWhiteSpace(operationName))
        {
            return default;
        }

        return new LatencyOperationToken(this, operationName, Stopwatch.GetTimestamp());
    }

    /// <summary>
    ///     直接记录指定操作的耗时（毫秒）。
    /// </summary>
    /// <param name="operationName">操作名称标识。</param>
    /// <param name="elapsedMs">耗时（毫秒）；非有限或负值将被忽略。</param>
    public void Record(string operationName, double elapsedMs)
    {
        if (string.IsNullOrWhiteSpace(operationName) || !double.IsFinite(elapsedMs) || elapsedMs < 0.0)
        {
            return;
        }

        lock (_sync)
        {
            if (!_buckets.TryGetValue(operationName, out var bucket))
            {
                bucket = new CounterBucket(operationName, _windowSize);
                _buckets[operationName] = bucket;
            }

            bucket.TotalCount++;
            bucket.TotalMs += elapsedMs;
            if (elapsedMs > bucket.MaxMs)
            {
                bucket.MaxMs = elapsedMs;
            }

            bucket.Ring[bucket.Head] = elapsedMs;
            bucket.Head++;
            if (bucket.Head >= bucket.Ring.Length)
            {
                bucket.Head = 0;
            }

            if (bucket.CountInRing < bucket.Ring.Length)
            {
                bucket.CountInRing++;
            }
        }
    }

    /// <summary>
    ///     采集所有已记录操作的不可变统计快照（按操作名称字典序排列）。
    /// </summary>
    /// <returns>按名称有序的统计快照数组。</returns>
    public LatencyCounterSnapshot[] CaptureSnapshots()
    {
        lock (_sync)
        {
            if (_buckets.Count == 0)
            {
                return [];
            }

            var result = new LatencyCounterSnapshot[_buckets.Count];
            var idx = 0;
            foreach (var bucket in _buckets.Values)
            {
                var avgMs = bucket.TotalCount > 0 ? bucket.TotalMs / bucket.TotalCount : 0.0;
                var p95Ms = ComputeP95Locked(bucket);
                result[idx++] = new LatencyCounterSnapshot(
                    bucket.Name,
                    bucket.TotalCount,
                    Math.Round(avgMs, 2, MidpointRounding.ToEven),
                    Math.Round(p95Ms, 2, MidpointRounding.ToEven),
                    Math.Round(bucket.MaxMs, 2, MidpointRounding.ToEven));
            }

            Array.Sort(result, static (left, right) => StringComparer.Ordinal.Compare(left.Name, right.Name));
            return result;
        }
    }

    /// <summary>
    ///     清空全部操作统计记录。
    /// </summary>
    public void Reset()
    {
        lock (_sync)
        {
            _buckets.Clear();
        }
    }

    /// <summary>
    ///     结束由 <see cref="BeginOperation(string)" /> 开启的计时作用域，并将自 <paramref name="startTimestamp" />
    ///     起经过的耗时（毫秒）提交至当前追踪器；耗时非正时忽略。
    /// </summary>
    /// <param name="operationName">操作名称标识。</param>
    /// <param name="startTimestamp">开始计时时采集的 <see cref="Stopwatch.GetTimestamp" /> 刻度。</param>
    internal void EndOperation(string operationName, long startTimestamp)
    {
        var elapsedTicks = Stopwatch.GetTimestamp() - startTimestamp;
        if (elapsedTicks > 0)
        {
            Record(operationName, elapsedTicks * _ticksToMs);
        }
    }

    private double ComputeP95Locked(CounterBucket bucket)
    {
        if (bucket.CountInRing == 0)
        {
            return 0.0;
        }

        Array.Copy(bucket.Ring, 0, _sortScratch, 0, bucket.CountInRing);
        Array.Sort(_sortScratch, 0, bucket.CountInRing);
        var p95Idx = Math.Clamp((int)Math.Ceiling(bucket.CountInRing * 0.95) - 1, 0, bucket.CountInRing - 1);
        return _sortScratch[p95Idx];
    }

    /// <summary>
    ///     由 <see cref="NamedLatencyTracker.BeginOperation(string)" /> 返回的零分配计时令牌。
    /// </summary>
    /// <param name="tracker">所属追踪器实例。</param>
    /// <param name="operationName">操作名称标识。</param>
    /// <param name="startTimestamp">起始高精度计时器刻度。</param>
    public readonly struct LatencyOperationToken(
        NamedLatencyTracker? tracker,
        string? operationName,
        long startTimestamp) : IDisposable
    {
        /// <summary>
        ///     结束本次操作计时并将耗时提交至所属 <see cref="NamedLatencyTracker" />。
        /// </summary>
        public void Dispose()
        {
            if (tracker is not null && operationName is not null)
            {
                tracker.EndOperation(operationName, startTimestamp);
            }
        }
    }
}
