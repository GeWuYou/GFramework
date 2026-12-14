// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;

namespace GFramework.Godot.Vfx.Choreography;

/// <summary>
///     纯托管确定性动作编排时间轴播放器：按时间推进严格按序且不重复地派发 <see cref="ActHitBeat" />，支持零时刻节拍与随时中止。
/// </summary>
public sealed class ActTimelinePlayer
{
    private readonly List<ActHitBeat> _sortedBeats = [];
    private ActChoreography? _current;
    private double _durationSeconds;
    private int _nextBeatIndex;
    private long _playbackGeneration;

    /// <summary>
    ///     获取当前是否正处于播放状态。
    /// </summary>
    public bool IsPlaying
    {
        get; private set;
    }

    /// <summary>
    ///     获取当前已播放的累计时长（秒）。
    /// </summary>
    public double ElapsedSeconds
    {
        get; private set;
    }

    /// <summary>
    ///     获取当前正在播放的编排定义；未播放或自然结束后为 <see langword="null" />。
    /// </summary>
    public ActChoreography? Current => IsPlaying ? _current : null;

    /// <summary>
    ///     获取当前归一化播放进度（<c>[0, 1]</c>）。
    /// </summary>
    public float NormalizedProgress => _durationSeconds <= 0d
        ? 0f
        : (float)Math.Clamp(ElapsedSeconds / _durationSeconds, 0d, 1d);

    /// <summary>
    ///     启动指定动作编排并按节拍时刻稳定排序准备播放。
    /// </summary>
    /// <remarks>
    ///     调用时会快照 <see cref="ActChoreography.DurationSeconds" /> 与排序后的节拍列表；播放期间对原始编排对象的修改不会影响当前播放。
    /// </remarks>
    /// <param name="choreography">要播放的动作编排定义。</param>
    /// <exception cref="ArgumentNullException"><paramref name="choreography" /> 为 <see langword="null" /> 时抛出。</exception>
    public void Start(ActChoreography choreography)
    {
        ArgumentNullException.ThrowIfNull(choreography);
        choreography.Validate(nameof(choreography));

        _playbackGeneration++;
        _current = choreography;
        _durationSeconds = choreography.DurationSeconds;
        _sortedBeats.Clear();
        _sortedBeats.AddRange(choreography.Beats.OrderBy(static beat => beat.TimeSeconds));
        _nextBeatIndex = 0;
        ElapsedSeconds = 0d;
        IsPlaying = true;
    }

    /// <summary>
    ///     以帧增量时间推进编排并触发区间内的全部节拍回调。
    /// </summary>
    /// <param name="deltaSeconds">帧增量时间（秒）；非正数或非有限值时仅在首次零时刻检查时不推进时间。</param>
    /// <param name="onBeat">每个命中节拍的回调委托。</param>
    /// <returns>本次推进触发的节拍数量。</returns>
    public int Advance(double deltaSeconds, Action<ActHitBeat>? onBeat = null)
    {
        if (!IsPlaying || _durationSeconds <= 0d)
        {
            return 0;
        }

        if (!double.IsFinite(deltaSeconds) || deltaSeconds < 0d)
        {
            return 0;
        }

        var generation = _playbackGeneration;
        ElapsedSeconds = Math.Min(_durationSeconds, ElapsedSeconds + deltaSeconds);
        var fired = 0;
        while (_nextBeatIndex < _sortedBeats.Count && _sortedBeats[_nextBeatIndex].TimeSeconds <= ElapsedSeconds)
        {
            var beat = _sortedBeats[_nextBeatIndex++];
            fired++;
            onBeat?.Invoke(beat);
            if (!IsPlaying || _playbackGeneration != generation)
            {
                return fired;
            }
        }

        if (ElapsedSeconds >= _durationSeconds)
        {
            IsPlaying = false;
        }

        return fired;
    }

    /// <summary>
    ///     立即停止当前编排并清空内部播放进度。
    /// </summary>
    public void Stop()
    {
        _playbackGeneration++;
        IsPlaying = false;
        ElapsedSeconds = 0d;
        _durationSeconds = 0d;
        _nextBeatIndex = 0;
        _sortedBeats.Clear();
        _current = null;
    }
}
