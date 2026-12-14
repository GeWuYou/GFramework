// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     表示一次音效请求通过限流与声道分配后的准入事件参数（包含无头/冒烟抑制输出模式下的准入记录）。
/// </summary>
/// <param name="cueId">准入的音效标识键。</param>
/// <param name="voiceGroup">命中的声道组名称。</param>
/// <param name="channelIndex">分配到的音效槽索引。</param>
/// <param name="gainDb">应用的分贝增益（dB）。</param>
/// <param name="pitchScale">应用的音高倍率。</param>
/// <param name="playbackSuppressed">是否因无头/冒烟或静音模式抑制了实际硬件输出。</param>
/// <param name="pan">可选的归一化立体声声像偏移（<c>-1</c> 最左，<c>0</c> 居中，<c>+1</c> 最右），默认 <c>0f</c>。</param>
public sealed class AudioCueAdmittedEventArgs(
    string cueId,
    string voiceGroup,
    int channelIndex,
    float gainDb,
    float pitchScale,
    bool playbackSuppressed,
    float pan = 0f) : EventArgs
{
    /// <summary>
    ///     获取准入的音效标识键。
    /// </summary>
    public string CueId { get; } = cueId;

    /// <summary>
    ///     获取命中的声道组名称。
    /// </summary>
    public string VoiceGroup { get; } = voiceGroup;

    /// <summary>
    ///     获取分配到的音效槽索引。
    /// </summary>
    public int ChannelIndex { get; } = channelIndex;

    /// <summary>
    ///     获取应用的分贝增益（dB）。
    /// </summary>
    public float GainDb { get; } = gainDb;

    /// <summary>
    ///     获取应用的音高倍率。
    /// </summary>
    public float PitchScale { get; } = pitchScale;

    /// <summary>
    ///     获取一个值，指示此次准入是否抑制了实际播放器输出。
    /// </summary>
    public bool PlaybackSuppressed { get; } = playbackSuppressed;

    /// <summary>
    ///     获取此次准入请求的归一化立体声声像偏移（<c>-1..+1</c>）。
    /// </summary>
    public float Pan { get; } = pan;
}
