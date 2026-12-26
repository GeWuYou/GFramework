// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Diagnostics;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     零稳态分配的 8 桶帧耗时直方图与滚动分位统计器（P50 / P95 / P99 / Max）。
/// </summary>
/// <remarks>
///     线程安全契约：所有公开方法通过内部互斥锁保护，可在主帧循环记录并从诊断导出或 UI 线程安全抓取只读快照；
///     <see cref="Record(double)" /> 仅写入预分配数组，不产生托管堆分配。
/// </remarks>
public sealed class FrameTimeHistogram
{
    /// <summary>
    ///     8 个默认帧耗时统计桶的可读标签（单位：毫秒）。
    /// </summary>
    public static readonly IReadOnlyList<string> DefaultBucketLabels =
        Array.AsReadOnly([
            "<8ms",
            "8-12ms",
            "12-16.7ms",
            "16.7-25ms",
            "25-33.3ms",
            "33.3-50ms",
            "50-100ms",
            ">=100ms",
        ]);

    private static readonly double[] _bucketUpperBoundsMs = [8.0, 12.0, 16.7, 25.0, 33.3, 50.0, 100.0];

#if NET9_0_OR_GREATER
    private readonly Lock _sync = new();
#else
    private readonly object _sync = new();
#endif
    private readonly long[] _bucketCounts = new long[8];
    private readonly double[] _windowRing;
    private readonly double[] _sortScratch;
    private int _windowHead;
    private int _windowCount;
    private long _totalFrames;
    private double _maxMs;

    /// <summary>
    ///     使用指定分位统计滚动窗口容量初始化帧耗时直方图。
    /// </summary>
    /// <param name="percentileWindowSize">用于估算 P50/P95/P99 的滚动样本容量（默认 600 帧，范围 16..10000）。</param>
    public FrameTimeHistogram(int percentileWindowSize = 600)
    {
        var capacity = Math.Clamp(percentileWindowSize, 16, 10_000);
        _windowRing = new double[capacity];
        _sortScratch = new double[capacity];
    }

    /// <summary>
    ///     获取已累计记录的总帧数。
    /// </summary>
    public long TotalFrames
    {
        get
        {
            lock (_sync)
            {
                return _totalFrames;
            }
        }
    }

    /// <summary>
    ///     记录单帧耗时（毫秒），更新对应耗时桶计数、滚动分位窗口与历史峰值。
    /// </summary>
    /// <param name="frameMs">帧耗时（毫秒）；非有限或负值将被忽略。</param>
    public void Record(double frameMs)
    {
        if (!double.IsFinite(frameMs) || frameMs < 0.0)
        {
            return;
        }

        var bucket = ResolveBucketIndex(frameMs);
        lock (_sync)
        {
            _totalFrames++;
            _bucketCounts[bucket]++;
            if (frameMs > _maxMs)
            {
                _maxMs = frameMs;
            }

            _windowRing[_windowHead] = frameMs;
            _windowHead++;
            if (_windowHead >= _windowRing.Length)
            {
                _windowHead = 0;
            }

            if (_windowCount < _windowRing.Length)
            {
                _windowCount++;
            }
        }
    }

    /// <summary>
    ///     捕获当前直方图与滚动分位统计的不可变快照。
    /// </summary>
    /// <returns>包含 8 桶计数与 P50/P95/P99/Max 的快照对象。</returns>
    public FrameHistogramSnapshot CaptureSnapshot()
    {
        lock (_sync)
        {
            var countsCopy = new long[_bucketCounts.Length];
            Array.Copy(_bucketCounts, countsCopy, _bucketCounts.Length);

            if (_windowCount == 0)
            {
                return new FrameHistogramSnapshot(0, DefaultBucketLabels, countsCopy, 0.0, 0.0, 0.0, 0.0);
            }

            Array.Copy(_windowRing, 0, _sortScratch, 0, _windowCount);
            Array.Sort(_sortScratch, 0, _windowCount);
            var p50 = SelectPercentile(_sortScratch, _windowCount, 0.50);
            var p95 = SelectPercentile(_sortScratch, _windowCount, 0.95);
            var p99 = SelectPercentile(_sortScratch, _windowCount, 0.99);

            return new FrameHistogramSnapshot(
                _totalFrames,
                DefaultBucketLabels,
                countsCopy,
                Math.Round(p50, 2, MidpointRounding.ToEven),
                Math.Round(p95, 2, MidpointRounding.ToEven),
                Math.Round(p99, 2, MidpointRounding.ToEven),
                Math.Round(_maxMs, 2, MidpointRounding.ToEven));
        }
    }

    /// <summary>
    ///     清空全部统计桶、滚动窗口与峰值记录。
    /// </summary>
    public void Reset()
    {
        lock (_sync)
        {
            Array.Clear(_bucketCounts);
            Array.Clear(_windowRing);
            _windowHead = 0;
            _windowCount = 0;
            _totalFrames = 0;
            _maxMs = 0.0;
        }
    }

    private static int ResolveBucketIndex(double frameMs)
    {
        for (var i = 0; i < _bucketUpperBoundsMs.Length; i++)
        {
            if (frameMs < _bucketUpperBoundsMs[i])
            {
                return i;
            }
        }

        return _bucketUpperBoundsMs.Length;
    }

    private static double SelectPercentile(double[] sorted, int count, double ratio)
    {
        var idx = Math.Clamp((int)Math.Ceiling(count * ratio) - 1, 0, count - 1);
        return sorted[idx];
    }
}
