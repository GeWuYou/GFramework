// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Audio;

/// <summary>
///     驱动 Godot <see cref="AudioStreamSynchronized" /> 多分轨动态配乐的轻量控制器：
///     内部复用 <see cref="AudioStemBlendState" /> 管理各分轨目标权重与平滑升降，自动同步写入各同步流音量。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot AudioStreamSynchronized native resource.")]
public sealed class GodotSynchronizedMusicController
{
    private readonly AudioStreamSynchronized _stream;
    private readonly AudioStemBlendState _blendState;

    /// <summary>
    ///     使用同步音频流与分轨渐变参数初始化动态分轨音乐控制器。
    /// </summary>
    /// <param name="stream">已配置好 <see cref="AudioStreamSynchronized.StreamCount" /> 与各分轨流的同步音频资源。</param>
    /// <param name="silentDb">静音底噪分贝（默认 <c>-80f</c>）。</param>
    /// <param name="defaultActiveDb">满激活分贝增益（默认 <c>0f</c>）。</param>
    /// <param name="riseSeconds">淡入时长（秒，默认 <c>1.5f</c>）。</param>
    /// <param name="fallSeconds">淡出时长（秒，默认 <c>2.0f</c>）。</param>
    public GodotSynchronizedMusicController(
        AudioStreamSynchronized stream,
        float silentDb = -80f,
        float defaultActiveDb = 0f,
        float riseSeconds = 1.5f,
        float fallSeconds = 2.0f)
    {
        _stream = stream ?? throw new ArgumentNullException(nameof(stream));
        if (stream.StreamCount < 1)
        {
            throw new ArgumentException("AudioStreamSynchronized must contain at least one stream.", nameof(stream));
        }

        _blendState = new AudioStemBlendState(stream.StreamCount, silentDb, defaultActiveDb, riseSeconds, fallSeconds);
        ApplyAllVolumes();
    }

    /// <summary>获取底层同步音频流资源。</summary>
    public AudioStreamSynchronized Stream => _stream;

    /// <summary>获取托管的纯逻辑分轨权重状态机。</summary>
    public AudioStemBlendState State => _blendState;

    /// <summary>配置指定分轨满激活时的分贝增益并立即刷新当前音量。</summary>
    /// <param name="stemIndex">分轨索引。</param>
    /// <param name="activeDb">满激活分贝增益（dB）。</param>
    public void SetStemActiveDb(int stemIndex, float activeDb)
    {
        _blendState.SetStemActiveDb(stemIndex, activeDb);
        _stream.SetSyncStreamVolume(stemIndex, _blendState.GetStemVolumeDb(stemIndex));
    }

    /// <summary>设置指定分轨的激活开关状态。</summary>
    /// <param name="stemIndex">分轨索引。</param>
    /// <param name="active">是否激活。</param>
    /// <param name="immediate">为 <see langword="true" /> 时立即应用目标分贝音量。</param>
    public void SetStemActive(int stemIndex, bool active, bool immediate = false)
    {
        _blendState.SetStemActive(stemIndex, active, immediate);
        if (immediate)
        {
            _stream.SetSyncStreamVolume(stemIndex, _blendState.GetStemVolumeDb(stemIndex));
        }
    }

    /// <summary>设置指定分轨的连续目标混合权重（<c>[0, 1]</c>）。</summary>
    /// <param name="stemIndex">分轨索引。</param>
    /// <param name="target">目标权重。</param>
    /// <param name="immediate">为 <see langword="true" /> 时立即应用目标分贝音量。</param>
    public void SetStemTarget(int stemIndex, float target, bool immediate = false)
    {
        _blendState.SetStemTarget(stemIndex, target, immediate);
        if (immediate)
        {
            _stream.SetSyncStreamVolume(stemIndex, _blendState.GetStemVolumeDb(stemIndex));
        }
    }

    /// <summary>每帧推进分轨权重过渡，并在有变化时同步更新 <see cref="AudioStreamSynchronized" /> 音量。</summary>
    /// <param name="deltaSeconds">本帧增量时间（秒）。</param>
    /// <returns>本帧有分轨音量变更时返回 <see langword="true" />。</returns>
    public bool Update(float deltaSeconds)
    {
        if (!_blendState.Update(deltaSeconds))
        {
            return false;
        }

        ApplyAllVolumes();
        return true;
    }

    /// <summary>立即将所有分轨当前状态机计算的分贝音量写入底层同步音频流。</summary>
    public void ApplyAllVolumes()
    {
        for (var i = 0; i < _blendState.StemCount; i++)
        {
            _stream.SetSyncStreamVolume(i, _blendState.GetStemVolumeDb(i));
        }
    }
}
