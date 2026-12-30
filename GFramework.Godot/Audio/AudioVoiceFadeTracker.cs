// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Audio;

/// <summary>
///     纯托管声道淡出调度器：追踪正在平滑淡出的标准与 2D 空间音效通道，
///     按帧线性推进分贝衰减直至 <c>silentDb</c> 后通知停止并清理条目（便于无 Godot 运行时的单元测试）。
/// </summary>
internal sealed class AudioVoiceFadeTracker
{
    private readonly List<VoiceFadeEntry> _entries = [];

    /// <summary>获取当前活跃的声道淡出条目数量。</summary>
    public int ActiveCount => _entries.Count;

    /// <summary>为指定通道登记一条平滑淡出任务（自动覆盖该通道同类型的旧淡出任务）。</summary>
    /// <param name="channel">声道索引。</param>
    /// <param name="startDb">起始音量分贝。</param>
    /// <param name="durationSeconds">淡出时长（秒，必须大于 0）。</param>
    /// <param name="isSpatial2D">是否为 2D 空间伴随通道。</param>
    public void Schedule(int channel, float startDb, float durationSeconds, bool isSpatial2D)
    {
        Cancel(channel, isSpatial2D);
        var safeStartDb = float.IsFinite(startDb) ? startDb : 0f;
        var safeDuration = float.IsFinite(durationSeconds) && durationSeconds > 0f ? durationSeconds : 0.01f;
        _entries.Add(new VoiceFadeEntry(channel, safeStartDb, safeDuration, Elapsed: 0f, isSpatial2D));
    }

    /// <summary>取消指定通道上正在进行的标准与 2D 空间淡出任务。</summary>
    /// <param name="channel">声道索引。</param>
    public void CancelAllForChannel(int channel)
    {
        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            if (_entries[i].Channel == channel)
            {
                _entries.RemoveAt(i);
            }
        }
    }

    /// <summary>取消指定通道与指定类型的淡出任务。</summary>
    /// <param name="channel">声道索引。</param>
    /// <param name="isSpatial2D">是否为 2D 空间伴随通道。</param>
    public void Cancel(int channel, bool isSpatial2D)
    {
        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            if (_entries[i].Channel == channel && _entries[i].IsSpatial2D == isSpatial2D)
            {
                _entries.RemoveAt(i);
            }
        }
    }

    /// <summary>清空全部待完成淡出任务。</summary>
    public void Clear() => _entries.Clear();

    /// <summary>按帧增量推进全部活跃通道淡出并回调应用音量或停止播放。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <param name="silentDb">目标静音底噪分贝。</param>
    /// <param name="isChannelPlaying">查询指定通道当前是否仍在播放的委托。</param>
    /// <param name="setVolumeDb">设置通道音量的委托。</param>
    /// <param name="stopChannel">停止通道并恢复初始音量的委托。</param>
    public void Update(
        float deltaSeconds,
        float silentDb,
        Func<int, bool, bool> isChannelPlaying,
        Action<int, bool, float> setVolumeDb,
        Action<int, bool, float> stopChannel)
    {
        if (_entries.Count == 0 || !float.IsFinite(deltaSeconds) || deltaSeconds <= 0f)
        {
            return;
        }

        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            var entry = _entries[i];
            if (!isChannelPlaying(entry.Channel, entry.IsSpatial2D))
            {
                _entries.RemoveAt(i);
                continue;
            }

            var elapsed = entry.Elapsed + deltaSeconds;
            var t = Math.Clamp(elapsed / entry.Duration, 0f, 1f);
            if (t >= 1f)
            {
                stopChannel(entry.Channel, entry.IsSpatial2D, entry.StartDb);
                _entries.RemoveAt(i);
            }
            else
            {
                var volumeDb = entry.StartDb + ((silentDb - entry.StartDb) * t);
                setVolumeDb(entry.Channel, entry.IsSpatial2D, volumeDb);
                _entries[i] = entry with
                {
                    Elapsed = elapsed,
                };
            }
        }
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct VoiceFadeEntry(int Channel, float StartDb, float Duration, float Elapsed, bool IsSpatial2D);
}
