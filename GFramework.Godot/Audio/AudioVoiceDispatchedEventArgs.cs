// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     表示一条音效在底层播放器（标准 <see cref="AudioStreamPlayer" /> 或 2D 空间 <see cref="AudioStreamPlayer2D" />）
///     上完成调度并开始播放时的统一事件参数。
/// </summary>
public sealed class AudioVoiceDispatchedEventArgs : EventArgs
{
    /// <summary>
    ///     使用标准非空间播放器初始化统一声道派发事件参数。
    /// </summary>
    /// <param name="request">夹取声像后的音效播放请求。</param>
    /// <param name="channelIndex">分配到的声道槽索引。</param>
    /// <param name="standardPlayer">实际播放的标准播放器节点。</param>
    /// <param name="resolvedBusName">最终生效的音频总线名称。</param>
    /// <param name="effectiveGainDb">实际应用的分贝增益（dB）。</param>
    /// <param name="pitchScale">实际应用的音高倍率。</param>
    /// <exception cref="ArgumentNullException"><paramref name="standardPlayer" /> 为空引用时抛出。</exception>
    public AudioVoiceDispatchedEventArgs(
        AudioCuePlayRequest request,
        int channelIndex,
        AudioStreamPlayer standardPlayer,
        string resolvedBusName,
        float effectiveGainDb,
        float pitchScale)
    {
        ArgumentNullException.ThrowIfNull(standardPlayer);
        Request = request;
        ChannelIndex = channelIndex;
        IsSpatial2D = false;
        StandardPlayer = standardPlayer;
        PlayerNode = standardPlayer;
        ResolvedBusName = resolvedBusName ?? string.Empty;
        EffectiveGainDb = effectiveGainDb;
        PitchScale = pitchScale;
    }

    /// <summary>
    ///     使用 2D 空间播放器初始化统一声道派发事件参数。
    /// </summary>
    /// <param name="request">夹取声像后的音效播放请求。</param>
    /// <param name="channelIndex">分配到的声道槽索引。</param>
    /// <param name="spatialPlayer">实际播放的 2D 空间播放器节点。</param>
    /// <param name="resolvedBusName">最终生效的音频总线名称。</param>
    /// <param name="effectiveGainDb">实际应用的分贝增益（dB）。</param>
    /// <param name="pitchScale">实际应用的音高倍率。</param>
    /// <param name="worldPosition">派发到 2D 空间播放器的世界坐标。</param>
    /// <exception cref="ArgumentNullException"><paramref name="spatialPlayer" /> 为空引用时抛出。</exception>
    public AudioVoiceDispatchedEventArgs(
        AudioCuePlayRequest request,
        int channelIndex,
        AudioStreamPlayer2D spatialPlayer,
        string resolvedBusName,
        float effectiveGainDb,
        float pitchScale,
        Vector2 worldPosition)
    {
        ArgumentNullException.ThrowIfNull(spatialPlayer);
        Request = request;
        ChannelIndex = channelIndex;
        IsSpatial2D = true;
        SpatialPlayer = spatialPlayer;
        PlayerNode = spatialPlayer;
        ResolvedBusName = resolvedBusName ?? string.Empty;
        EffectiveGainDb = effectiveGainDb;
        PitchScale = pitchScale;
        WorldPosition = worldPosition;
    }

    /// <summary>
    ///     使用纯托管元数据构造统一声道派发事件参数（供无引擎单元测试验证事件载荷）。
    /// </summary>
    /// <param name="request">音效播放请求。</param>
    /// <param name="channelIndex">声道槽索引。</param>
    /// <param name="isSpatial2D">是否为 2D 空间声道。</param>
    /// <param name="resolvedBusName">最终音频总线名称。</param>
    /// <param name="effectiveGainDb">实际分贝增益（dB）。</param>
    /// <param name="pitchScale">实际音高倍率。</param>
    /// <param name="worldPosition">可选 2D 世界坐标。</param>
    internal AudioVoiceDispatchedEventArgs(
        AudioCuePlayRequest request,
        int channelIndex,
        bool isSpatial2D,
        string resolvedBusName,
        float effectiveGainDb,
        float pitchScale,
        Vector2? worldPosition = null)
    {
        Request = request;
        ChannelIndex = channelIndex;
        IsSpatial2D = isSpatial2D;
        ResolvedBusName = resolvedBusName ?? string.Empty;
        EffectiveGainDb = effectiveGainDb;
        PitchScale = pitchScale;
        WorldPosition = worldPosition;
    }

    /// <summary>获取本次派发的音效播放请求（声像已夹取至 <c>[-1, +1]</c>）。</summary>
    public AudioCuePlayRequest Request
    {
        get;
    }

    /// <summary>获取分配到的统一声道槽索引。</summary>
    public int ChannelIndex
    {
        get;
    }

    /// <summary>获取本次播放是否通过 2D 空间播放器（<see cref="AudioStreamPlayer2D" />）派发。</summary>
    public bool IsSpatial2D
    {
        get;
    }

    /// <summary>当 <see cref="IsSpatial2D" /> 为 <see langword="false" /> 时返回对应的标准播放器节点。</summary>
    public AudioStreamPlayer? StandardPlayer
    {
        get;
    }

    /// <summary>当 <see cref="IsSpatial2D" /> 为 <see langword="true" /> 时返回对应的 2D 空间播放器节点。</summary>
    public AudioStreamPlayer2D? SpatialPlayer
    {
        get;
    }

    /// <summary>获取实际承载播放的统一 <see cref="Node" /> 引用（纯托管测试场景下可能为 <see langword="null" />）。</summary>
    public Node? PlayerNode
    {
        get;
    }

    /// <summary>获取最终解析生效的音频总线名称。</summary>
    public string ResolvedBusName
    {
        get;
    }

    /// <summary>获取实际应用到播放器的分贝增益（dB）。</summary>
    public float EffectiveGainDb
    {
        get;
    }

    /// <summary>获取实际应用到播放器的音高倍率。</summary>
    public float PitchScale
    {
        get;
    }

    /// <summary>当 <see cref="IsSpatial2D" /> 为 <see langword="true" /> 时返回 2D 空间坐标；标准声道为 <see langword="null" />。</summary>
    public Vector2? WorldPosition
    {
        get;
    }
}
