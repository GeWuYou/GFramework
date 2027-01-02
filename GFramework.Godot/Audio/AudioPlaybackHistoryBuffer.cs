// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     线程安全的有界音频播放历史环形缓冲区：记录准入与拒绝的音效调度历史，
///     当 <see cref="Capacity" /> 为 <c>0</c> 时作为零分配空操作禁用历史留痕。
/// </summary>
public sealed class AudioPlaybackHistoryBuffer
{
    private readonly Lock _sync = new();
    private AudioPlaybackRecord[] _ring;
    private int _head;
    private int _count;
    private long _nextSequence;

    /// <summary>
    ///     使用指定容量初始化音频播放历史环形缓冲区。
    /// </summary>
    /// <param name="capacity">最大保留记录数（<c>0</c> 表示禁用历史记录）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity" /> 小于 <c>0</c> 时抛出。</exception>
    public AudioPlaybackHistoryBuffer(int capacity = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(capacity);
        _ring = capacity > 0 ? new AudioPlaybackRecord[capacity] : [];
    }

    /// <summary>获取缓冲区容量（<c>0</c> 表示已禁用）。</summary>
    public int Capacity
    {
        get
        {
            lock (_sync)
            {
                return _ring.Length;
            }
        }
    }

    /// <summary>获取缓冲区当前是否启用了记录采集。</summary>
    public bool IsEnabled => Capacity > 0;

    /// <summary>获取当前缓冲区中保留的记录条数。</summary>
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

    /// <summary>获取最近一次写入记录的单调递增序列号；尚未记录时为 <c>0</c>。</summary>
    public long LatestSequence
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
    ///     调整历史缓冲区容量并清空既有缓冲内容。
    /// </summary>
    /// <param name="capacity">新容量（<c>0</c> 表示禁用）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity" /> 小于 <c>0</c> 时抛出。</exception>
    public void Resize(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(capacity);
        lock (_sync)
        {
            _ring = capacity > 0 ? new AudioPlaybackRecord[capacity] : [];
            _head = 0;
            _count = 0;
        }
    }

    /// <summary>
    ///     写入一条音效播放历史记录（当缓冲区禁用时直接返回 <c>0</c> 且不分配内存）。
    /// </summary>
    /// <param name="timestampMsec">单调毫秒时间戳。</param>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="voiceGroup">声道组名称。</param>
    /// <param name="channelIndex">声道槽索引。</param>
    /// <param name="effectiveGainDb">实际分贝增益（dB）。</param>
    /// <param name="pitchScale">实际音高倍率。</param>
    /// <param name="pan">立体声声像偏移。</param>
    /// <param name="isSpatial2D">是否为 2D 空间声道。</param>
    /// <param name="playbackSuppressed">是否抑制硬件输出。</param>
    /// <param name="admitted">是否成功准入。</param>
    /// <param name="outcomeReason">可选结果原因标签。</param>
    /// <returns>分配的单调递增序列号；禁用时返回 <c>0</c>。</returns>
    public long Record(
        ulong timestampMsec,
        string cueId,
        string voiceGroup,
        int channelIndex,
        float effectiveGainDb,
        float pitchScale,
        float pan,
        bool isSpatial2D,
        bool playbackSuppressed,
        bool admitted,
        string? outcomeReason = null) =>
        Record(
            timestampMsec,
            cueId,
            voiceGroup,
            channelIndex,
            effectiveGainDb,
            pitchScale,
            pan,
            isSpatial2D,
            playbackSuppressed,
            admitted,
            outcomeReason,
            bus: null,
            priority: 0,
            tag: null);

    /// <summary>
    ///     写入一条附带可选音频总线、优先级与分类标签的音效播放历史记录（当缓冲区禁用时直接返回 <c>0</c> 且不分配内存）。
    /// </summary>
    /// <param name="timestampMsec">单调毫秒时间戳。</param>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="voiceGroup">声道组名称。</param>
    /// <param name="channelIndex">声道槽索引。</param>
    /// <param name="effectiveGainDb">实际分贝增益（dB）。</param>
    /// <param name="pitchScale">实际音高倍率。</param>
    /// <param name="pan">立体声声像偏移。</param>
    /// <param name="isSpatial2D">是否为 2D 空间声道。</param>
    /// <param name="playbackSuppressed">是否抑制硬件输出。</param>
    /// <param name="admitted">是否成功准入。</param>
    /// <param name="outcomeReason">可选结果原因标签。</param>
    /// <param name="bus">可选目标音频总线名称。</param>
    /// <param name="priority">可选请求抢占优先级。</param>
    /// <param name="tag">可选调用方诊断分类标签。</param>
    /// <returns>分配的单调递增序列号；禁用时返回 <c>0</c>。</returns>
    public long Record(
        ulong timestampMsec,
        string cueId,
        string voiceGroup,
        int channelIndex,
        float effectiveGainDb,
        float pitchScale,
        float pan,
        bool isSpatial2D,
        bool playbackSuppressed,
        bool admitted,
        string? outcomeReason,
        string? bus,
        int priority = 0,
        string? tag = null)
    {
        lock (_sync)
        {
            if (_ring.Length == 0)
            {
                return 0L;
            }

            var seq = ++_nextSequence;
            _ring[_head] = new AudioPlaybackRecord(
                seq,
                timestampMsec,
                cueId ?? string.Empty,
                voiceGroup ?? string.Empty,
                channelIndex,
                effectiveGainDb,
                pitchScale,
                pan,
                isSpatial2D,
                playbackSuppressed,
                admitted,
                outcomeReason)
            {
                Bus = bus,
                Priority = priority,
                Tag = tag,
            };
            _head = (_head + 1) % _ring.Length;
            if (_count < _ring.Length)
            {
                _count++;
            }

            return seq;
        }
    }

    /// <summary>按时间从旧到新返回缓冲区内保留的全部播放记录副本。</summary>
    /// <returns>按序列号升序排列的记录数组。</returns>
    public AudioPlaybackRecord[] Snapshot()
    {
        lock (_sync)
        {
            if (_count == 0)
            {
                return [];
            }

            var result = new AudioPlaybackRecord[_count];
            var start = (_head - _count + _ring.Length) % _ring.Length;
            for (var i = 0; i < _count; i++)
            {
                result[i] = _ring[(start + i) % _ring.Length];
            }

            return result;
        }
    }

    /// <summary>按时间从旧到新返回序列号严格大于 <paramref name="sinceSequence" /> 的增量记录副本。</summary>
    /// <param name="sinceSequence">上次查询的水位序列号。</param>
    /// <returns>新增记录数组。</returns>
    public AudioPlaybackRecord[] GetSince(long sinceSequence)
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

            var result = new AudioPlaybackRecord[matches];
            var writeIdx = 0;
            for (var i = 0; i < _count; i++)
            {
                var item = _ring[(start + i) % _ring.Length];
                if (item.Sequence > sinceSequence)
                {
                    result[writeIdx++] = item;
                }
            }

            return result;
        }
    }

    /// <summary>清空当前保留的播放历史记录。</summary>
    /// <param name="resetSequence">为 <see langword="true" /> 时同时将序列号重置为 <c>0</c>。</param>
    public void Clear(bool resetSequence = false)
    {
        lock (_sync)
        {
            Array.Clear(_ring);
            _head = 0;
            _count = 0;
            if (resetSequence)
            {
                _nextSequence = 0L;
            }
        }
    }
}
