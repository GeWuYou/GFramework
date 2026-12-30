// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Audio;

/// <summary>
///     纯托管多通道命名环境音编排器：为每个独立命名环境通道（如 <c>"weather"</c>、<c>"ambience"</c>、<c>"crowd"</c>）
///     按需创建并驱动独立的 <see cref="AudioAmbientFader" /> 状态机，支持多层并行环境音淡入淡出与统一清理。
/// </summary>
/// <param name="sinkFactory">为新命名的环境通道创建底层接收端的工厂委托。</param>
/// <param name="silentDb">静音底噪分贝下限（dB）。</param>
/// <param name="fadeOutRate">环境音淡出速率（每秒线性增益衰减量）。</param>
/// <param name="fadeInRate">环境音淡入速率（每秒线性增益增长量）。</param>
/// <exception cref="ArgumentNullException"><paramref name="sinkFactory" /> 为空引用时抛出。</exception>
public sealed class AudioAmbientChannelManager(
    Func<string, IAudioAmbientVoiceSink> sinkFactory,
    float silentDb = -72f,
    float fadeOutRate = 2.2f,
    float fadeInRate = 1.4f)
{
    private readonly Func<string, IAudioAmbientVoiceSink> _sinkFactory =
        sinkFactory ?? throw new ArgumentNullException(nameof(sinkFactory));

    private readonly float _silentDb = float.IsFinite(silentDb) ? silentDb : -72f;
    private readonly float _fadeOutRate = float.IsFinite(fadeOutRate) && fadeOutRate > 0f ? fadeOutRate : 2.2f;
    private readonly float _fadeInRate = float.IsFinite(fadeInRate) && fadeInRate > 0f ? fadeInRate : 1.4f;
    private readonly Dictionary<string, AudioAmbientFader> _channels = new(StringComparer.Ordinal);
    private readonly List<string> _channelOrder = [];

    /// <summary>获取已注册的命名环境通道数量。</summary>
    public int ChannelCount => _channels.Count;

    /// <summary>获取所有已创建命名环境通道名称只读列表。</summary>
    public IReadOnlyList<string> ChannelNames => _channelOrder;

    /// <summary>
    ///     在指定命名环境通道上平滑切换目标音轨；若通道尚不存在且 <paramref name="trackId" /> 非空则按需创建。
    /// </summary>
    /// <param name="channel">命名通道标识键（不可为空白）。</param>
    /// <param name="trackId">目标环境音轨标识键；为空时平滑淡出该通道。</param>
    /// <param name="targetGainDb">该通道的目标分贝增益（dB）。</param>
    /// <exception cref="ArgumentException"><paramref name="channel" /> 为空白时抛出。</exception>
    public void SetChannelTrack(string channel, string? trackId, float targetGainDb = 0f)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(channel);
        var trimmed = channel.Trim();
        if (!_channels.TryGetValue(trimmed, out var fader))
        {
            if (string.IsNullOrWhiteSpace(trackId))
            {
                return;
            }

            var sink = _sinkFactory(trimmed)
                ?? throw new InvalidOperationException($"Ambient channel sink factory returned null for '{trimmed}'.");
            fader = new AudioAmbientFader(sink, _silentDb, _fadeOutRate, _fadeInRate);
            _channels[trimmed] = fader;
            _channelOrder.Add(trimmed);
        }

        fader.SetTrack(trackId, targetGainDb);
    }

    /// <summary>
    ///     停止指定命名环境通道（支持平滑淡出或立即停止并重置）。
    /// </summary>
    /// <param name="channel">命名通道标识键。</param>
    /// <param name="immediate">为 <see langword="true" /> 时立即停止；否则平滑淡出至静音。</param>
    /// <returns>目标通道存在且已应用停止操作时返回 <see langword="true" />。</returns>
    public bool StopChannel(string channel, bool immediate = false)
    {
        if (string.IsNullOrWhiteSpace(channel))
        {
            return false;
        }

        if (!_channels.TryGetValue(channel.Trim(), out var fader))
        {
            return false;
        }

        if (immediate)
        {
            fader.Reset();
        }
        else
        {
            fader.SetTrack(trackId: null);
        }

        return true;
    }

    /// <summary>
    ///     停止所有命名环境通道（支持平滑淡出或立即停止）。
    /// </summary>
    /// <param name="immediate">是否立即停止。</param>
    public void StopAll(bool immediate = false)
    {
        for (var i = 0; i < _channelOrder.Count; i++)
        {
            var fader = _channels[_channelOrder[i]];
            if (immediate)
            {
                fader.Reset();
            }
            else
            {
                fader.SetTrack(trackId: null);
            }
        }
    }

    /// <summary>获取指定命名环境通道最新请求的音轨标识键；通道不存在时返回 <see langword="null" />。</summary>
    /// <param name="channel">命名通道标识键。</param>
    /// <returns>请求中的音轨标识键或 <see langword="null" />。</returns>
    public string? GetRequestedTrack(string channel)
    {
        if (string.IsNullOrWhiteSpace(channel))
        {
            return null;
        }

        return _channels.TryGetValue(channel.Trim(), out var fader) ? fader.RequestedTrack : null;
    }

    /// <summary>尝试获取指定命名环境通道的底层淡入淡出状态机。</summary>
    /// <param name="channel">命名通道标识键。</param>
    /// <param name="fader">成功时输出对应状态机。</param>
    /// <returns>通道存在时返回 <see langword="true" />。</returns>
    public bool TryGetFader(string channel, [NotNullWhen(true)] out AudioAmbientFader? fader)
    {
        if (string.IsNullOrWhiteSpace(channel))
        {
            fader = null;
            return false;
        }

        return _channels.TryGetValue(channel.Trim(), out fader);
    }

    /// <summary>按帧推进所有命名环境通道的淡入淡出状态机。</summary>
    /// <param name="deltaSeconds">帧增量时间（秒）。</param>
    public void Update(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds <= 0f || _channelOrder.Count == 0)
        {
            return;
        }

        for (var i = 0; i < _channelOrder.Count; i++)
        {
            _channels[_channelOrder[i]].Update(deltaSeconds);
        }
    }

    /// <summary>立即重置并清空所有命名环境通道状态。</summary>
    public void ResetAll()
    {
        for (var i = 0; i < _channelOrder.Count; i++)
        {
            _channels[_channelOrder[i]].Reset();
        }
    }
}
