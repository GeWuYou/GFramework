// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Godot.Vfx.Choreography;

/// <summary>
///     纯托管确定性动作编排时间轴播放器：按时间推进严格按序且不重复地派发 <see cref="ActHitBeat" />，支持零时刻节拍与随时中止。
/// </summary>
public sealed class ActTimelinePlayer
{
    private readonly List<ActHitBeat> _sortedBeats = new();
    private ActChoreography? _current;
    private int _nextBeatIndex;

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
    ///     获取当前正在播放的编排定义；未播放时为 <see langword="null" />。
    /// </summary>
    public ActChoreography? Current => _current;

    /// <summary>
    ///     获取当前归一化播放进度（<c>[0, 1]</c>）。
    /// </summary>
    public float NormalizedProgress => _current is null
        ? 0f
        : (float)Math.Clamp(ElapsedSeconds / _current.DurationSeconds, 0d, 1d);

    /// <summary>
    ///     启动指定动作编排并按节拍时刻稳定排序准备播放。
    /// </summary>
    /// <param name="choreography">要播放的动作编排定义。</param>
    /// <exception cref="ArgumentNullException"><paramref name="choreography" /> 为 <see langword="null" /> 时抛出。</exception>
    public void Start(ActChoreography choreography)
    {
        ArgumentNullException.ThrowIfNull(choreography);
        choreography.Validate(nameof(choreography));

        _current = choreography;
        _sortedBeats.Clear();
        _sortedBeats.AddRange(choreography.Beats);
        _sortedBeats.Sort(static (a, b) => a.TimeSeconds.CompareTo(b.TimeSeconds));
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
        if (!IsPlaying || _current is null)
        {
            return 0;
        }

        if (!double.IsFinite(deltaSeconds) || deltaSeconds < 0d)
        {
            return 0;
        }

        ElapsedSeconds = Math.Min(_current.DurationSeconds, ElapsedSeconds + deltaSeconds);
        var fired = 0;
        while (_nextBeatIndex < _sortedBeats.Count && _sortedBeats[_nextBeatIndex].TimeSeconds <= ElapsedSeconds)
        {
            var beat = _sortedBeats[_nextBeatIndex++];
            fired++;
            onBeat?.Invoke(beat);
            if (!IsPlaying)
            {
                return fired;
            }
        }

        if (ElapsedSeconds >= _current.DurationSeconds)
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
        IsPlaying = false;
        ElapsedSeconds = 0d;
        _nextBeatIndex = 0;
        _sortedBeats.Clear();
        _current = null;
    }
}
