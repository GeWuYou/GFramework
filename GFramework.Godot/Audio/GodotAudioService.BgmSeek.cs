// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     承载 <see cref="GodotAudioService" /> 的背景音乐起始定位（Seek / 相位对齐 / 中点切入）切换重载与声道定位探针实现。
/// </summary>
public partial class GodotAudioService
{
    /// <summary>
    ///     使用指定定位模式（如相位对齐或音轨中点切入）交叉淡入淡出切换背景音乐。
    /// </summary>
    /// <param name="trackId">目标音轨标识键；为空或未注册时淡出至静音。</param>
    /// <param name="seekMode">新音轨起始定位策略。</param>
    /// <param name="targetGainDb">调用方目标分贝增益（默认 <c>0f</c>）。</param>
    /// <param name="fadeSeconds">交叉淡变时长（秒）；为空时使用默认配置。</param>
    /// <param name="seekSeconds">可选显式起始秒数；非空时优先于 <paramref name="seekMode" />。</param>
    /// <param name="gainMode">分贝增益合成模式（默认相对清单定义叠加）。</param>
    public void SetBgm(
        string? trackId,
        BgmSeekMode seekMode,
        float targetGainDb = 0f,
        float? fadeSeconds = null,
        float? seekSeconds = null,
        AudioTrackGainMode gainMode = AudioTrackGainMode.RelativeToDefinition) =>
        SetBgm(
            trackId,
            targetGainDb,
            gainMode,
            fadeSeconds,
            BgmTransitionMode.Crossfade,
            gapSeconds: 0f,
            fadeOutSeconds: null,
            seekSeconds,
            seekMode);

    /// <summary>
    ///     按指定增益合成模式、过渡模式与起始定位策略切换背景音乐。
    /// </summary>
    /// <param name="trackId">目标音轨标识键；为空或未注册时淡出至静音。</param>
    /// <param name="targetGainDb">调用方目标分贝增益（含义由 <paramref name="gainMode" /> 决定）。</param>
    /// <param name="gainMode">分贝增益合成模式（相对清单定义叠加或绝对覆盖）。</param>
    /// <param name="fadeSeconds">淡入或交叉淡变时长（秒）。</param>
    /// <param name="mode">背景音乐切换模式。</param>
    /// <param name="gapSeconds">三拍式过渡的静默留白时长（秒）。</param>
    /// <param name="fadeOutSeconds">三拍式过渡的旧曲淡出时长（秒）；为空时使用默认停止淡出时长。</param>
    /// <param name="seekSeconds">可选显式起始定位秒数；提供有效非负值时覆盖 <paramref name="seekMode" />。</param>
    /// <param name="seekMode">未指定显式定位时使用的自动定位策略。</param>
    public void SetBgm(
        string? trackId,
        float targetGainDb,
        AudioTrackGainMode gainMode,
        float? fadeSeconds,
        BgmTransitionMode mode,
        float gapSeconds,
        float? fadeOutSeconds,
        float? seekSeconds,
        BgmSeekMode seekMode = BgmSeekMode.FromStart)
    {
        var effectiveTrack = !string.IsNullOrWhiteSpace(trackId) && _bgmBank.ContainsKey(trackId)
            ? trackId
            : null;
        var definition = effectiveTrack is not null && _catalog.TryGetBgmDefinition(effectiveTrack, out var bgmDef)
            ? bgmDef
            : null;
        var effectiveGainDb = ResolveEffectiveTrackGainDb(targetGainDb, definition, gainMode);
        _crossfader?.RequestTrack(effectiveTrack, effectiveGainDb, fadeSeconds, mode, gapSeconds, fadeOutSeconds, seekSeconds, seekMode);
    }

    /// <inheritdoc />
    void IAudioMusicVoiceSink.StartVoice(int slot, string trackId, float initialVolumeDb, float seekSeconds) =>
        StartMusicVoiceInternal(slot, trackId, initialVolumeDb, seekSeconds);

    /// <inheritdoc />
    float IAudioMusicVoiceSink.GetVoicePlaybackPosition(int slot)
    {
        if (slot < 0 || slot >= _musicPlayers.Length)
        {
            return 0f;
        }

        var player = _musicPlayers[slot];
        if (!GodotObject.IsInstanceValid(player) || !player.Playing)
        {
            return 0f;
        }

        var position = player.GetPlaybackPosition() + (float)AudioServer.GetTimeSinceLastMix();
        return float.IsFinite(position) && position > 0f ? position : 0f;
    }

    /// <inheritdoc />
    float IAudioMusicVoiceSink.GetTrackLengthSeconds(string trackId)
    {
        if (string.IsNullOrWhiteSpace(trackId) || !_bgmBank.TryGetValue(trackId, out var stream) || !GodotObject.IsInstanceValid(stream))
        {
            return 0f;
        }

        var length = (float)stream.GetLength();
        return float.IsFinite(length) && length > 0f ? length : 0f;
    }

    private void StartMusicVoiceInternal(int slot, string trackId, float initialVolumeDb, float seekSeconds)
    {
        if (slot < 0 || slot >= _musicPlayers.Length || !_bgmBank.TryGetValue(trackId, out var stream))
        {
            return;
        }

        var player = _musicPlayers[slot];
        if (!GodotObject.IsInstanceValid(player))
        {
            return;
        }

        _ = _catalog.TryGetBgmDefinition(trackId, out var bgmDef);
        player.Bus = ResolveBusName(ResolveTrackBusName(_options.MusicBusName, bgmDef));
        player.Stream = stream;
        player.VolumeDb = initialVolumeDb;
        var safeSeek = float.IsFinite(seekSeconds) && seekSeconds > 0f ? seekSeconds : 0f;
        if (!IsPlaybackSuppressed)
        {
            if (safeSeek > 0f)
            {
                player.Play(safeSeek);
            }
            else
            {
                player.Play();
            }

            ApplyInitialSuspensionState(player);
        }
    }
}
