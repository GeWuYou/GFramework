// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Diagnostics;

/// <summary>
///     带单调递增序列号的有界环形卡顿样本缓冲区，支持增量水位切片查询与线程安全快照读取。
/// </summary>
/// <typeparam name="TSample">单次卡顿采样数据类型。</typeparam>
/// <remarks>
///     线程安全契约：所有公开方法通过内部互斥锁保护，可在主循环写入并在诊断导出线程并发抓取不可变副本；
///     达到容量上限后按 FIFO 覆盖最旧条目，同时保持 <see cref="TotalRecordedCount" /> 与序列号单调递增。
/// </remarks>
public sealed class HitchRingBuffer<TSample>
{
    private readonly record struct Entry(long Sequence, TSample Sample);

    private readonly Lock _sync = new();
    private readonly Entry[] _ring;
    private int _head;
    private int _count;
    private long _nextSequence;
    private bool _inFactory;

    /// <summary>
    ///     使用指定容量初始化有界卡顿样本环形缓冲区。
    /// </summary>
    /// <param name="capacity">保留的最大样本条数（默认 64，最小为 1）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity" /> 小于或等于 0 时抛出。</exception>
    public HitchRingBuffer(int capacity = 64)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _ring = new Entry[capacity];
    }

    /// <summary>
    ///     获取缓冲区可保留的最大样本条数。
    /// </summary>
    public int Capacity => _ring.Length;

    /// <summary>
    ///     获取当前缓冲区内保留的样本条数（不超过 <see cref="Capacity" />）。
    /// </summary>
    public int Count
    {
        get
        {
            lock (_sync)
            {
                return _count;
            }
        }
    }

    /// <summary>
    ///     获取自创建或清空以来累计写入的总样本数（等价于最新序列号）。
    /// </summary>
    public long TotalRecordedCount
    {
        get
        {
            lock (_sync)
            {
                return _nextSequence;
            }
        }
    }

    /// <summary>
    ///     获取最近一次写入样本分配的单调序列号；尚未记录时为 <c>0</c>。
    /// </summary>
    public long LatestSequence => TotalRecordedCount;

    /// <summary>
    ///     分配下一个单调序列号并写入给定卡顿样本。
    /// </summary>
    /// <param name="sample">卡顿样本实例。</param>
    /// <returns>本次写入分配的单调递增序列号。</returns>
    public long Record(TSample sample)
    {
        lock (_sync)
        {
            EnsureNotInFactoryLocked();
            var seq = ++_nextSequence;
            WriteLocked(seq, sample);
            return seq;
        }
    }

    /// <summary>
    ///     先分配单调递增序列号，再通过工厂委托构造携带该序列号的样本并写入缓冲区。
    /// </summary>
    /// <param name="sampleFactory">接收已分配序列号并返回样本的委托（禁止在回调内重入修改同一缓冲区）。</param>
    /// <returns>写入后的样本实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="sampleFactory" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="InvalidOperationException">在工厂回调执行期间重入修改同一缓冲区时抛出。</exception>
    public TSample Record(Func<long, TSample> sampleFactory)
    {
        ArgumentNullException.ThrowIfNull(sampleFactory);
        lock (_sync)
        {
            EnsureNotInFactoryLocked();
            _inFactory = true;
            try
            {
                var seq = _nextSequence + 1;
                var sample = sampleFactory(seq);
                _nextSequence = seq;
                WriteLocked(seq, sample);
                return sample;
            }
            finally
            {
                _inFactory = false;
            }
        }
    }

    /// <summary>
    ///     按时间从旧到新返回当前缓冲区中保留的全部样本副本。
    /// </summary>
    /// <returns>按序列号升序排列的样本数组。</returns>
    public TSample[] Snapshot()
    {
        lock (_sync)
        {
            if (_count == 0)
            {
                return [];
            }

            var result = new TSample[_count];
            var start = (_head - _count + _ring.Length) % _ring.Length;
            for (var i = 0; i < _count; i++)
            {
                result[i] = _ring[(start + i) % _ring.Length].Sample;
            }

            return result;
        }
    }

    /// <summary>
    ///     按时间从旧到新返回序列号严格大于 <paramref name="sinceSequence" /> 的新增样本副本。
    /// </summary>
    /// <param name="sinceSequence">上次导出的水位序列号。</param>
    /// <returns>新增样本数组。</returns>
    public TSample[] GetSince(long sinceSequence)
    {
        lock (_sync)
        {
            if (_count == 0)
            {
                return [];
            }

            var start = (_head - _count + _ring.Length) % _ring.Length;
            var matches = 0;
            for (var i = 0; i < _count; i++)
            {
                if (_ring[(start + i) % _ring.Length].Sequence > sinceSequence)
                {
                    matches++;
                }
            }

            if (matches == 0)
            {
                return [];
            }

            var result = new TSample[matches];
            var writeIdx = 0;
            for (var i = 0; i < _count; i++)
            {
                var item = _ring[(start + i) % _ring.Length];
                if (item.Sequence > sinceSequence)
                {
                    result[writeIdx++] = item.Sample;
                }
            }

            return result;
        }
    }

    /// <summary>
    ///     清空当前缓冲内容（保留已分配的单调序列号语义以防与外部导出水位倒退）。
    /// </summary>
    /// <param name="resetSequence">为 <see langword="true" /> 时同时将单调序列号重置为 <c>0</c>。</param>
    public void Clear(bool resetSequence = false)
    {
        lock (_sync)
        {
            EnsureNotInFactoryLocked();
            Array.Clear(_ring);
            _head = 0;
            _count = 0;
            if (resetSequence)
            {
                _nextSequence = 0;
            }
        }
    }

    private void EnsureNotInFactoryLocked()
    {
        if (_inFactory)
        {
            throw new InvalidOperationException("Re-entrant modification of HitchRingBuffer inside sampleFactory is not supported.");
        }
    }

    private void WriteLocked(long sequence, TSample sample)
    {
        _ring[_head] = new Entry(sequence, sample);
        _head++;
        if (_head >= _ring.Length)
        {
            _head = 0;
        }

        if (_count < _ring.Length)
        {
            _count++;
        }
    }
}
