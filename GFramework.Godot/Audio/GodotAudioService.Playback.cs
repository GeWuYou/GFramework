// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using GFramework.Game.Abstractions.Audio;

namespace GFramework.Godot.Audio;

/// <summary>
///     承载 <see cref="GodotAudioService" /> 的标准 SFX、BGM、环境音播放调度与子类扩展钩子。
/// </summary>
public partial class GodotAudioService
{
    /// <summary>
    ///     通过完整请求对象在对应声道组中播放一条已注册音效（多变体音效自动无连续重复轮选，
    ///     并在启用 2D 空间声像池且 <see cref="AudioCuePlayRequest.Pan" /> 非零时在同声道组预算内渲染立体声声像）。
    /// </summary>
    /// <param name="request">音效播放请求参数。</param>
    /// <returns>通过限流与声道分配时返回 <see langword="true" />；未注册、被限流或被高优先级占满时返回 <see langword="false" />。</returns>
    public bool PlaySfx(AudioCuePlayRequest request)
    {
        if (_frameDeduplicator.IsFrameActive)
        {
            var kept = _frameDeduplicator.EnqueueStandard(request);
            if (!kept)
            {
                RecordPlaybackHistory(
                    request.CueId,
                    request.VoiceGroup,
                    channelIndex: -1,
                    request.GainDb,
                    pitchScale: 1f,
                    request.Pan,
                    isSpatial2D: false,
                    playbackSuppressed: IsPlaybackSuppressed || IsMuted,
                    admitted: false,
                    "frame_deduplicated",
                    request.BusOverride,
                    request.Priority,
                    _activePlaybackTag);
            }

            return kept;
        }

        return PlaySfxImmediate(request);
    }

    private bool PlaySfxImmediate(AudioCuePlayRequest request)
    {
        if (_voicePool is null || string.IsNullOrEmpty(request.CueId) || !HasSfx(request.CueId))
        {
            RecordRejectedPlay(request.CueId, request.VoiceGroup, request.GainDb, request.Pan, isSpatial2D: false, "unregistered", request.BusOverride, request.Priority, _activePlaybackTag);
            return false;
        }

        if (!TryPassPerFrameDedupWindow(in request, request.Pan, isSpatial2D: false, out var dedupNowMsec))
        {
            return false;
        }

        if (!_voicePool.TryAcquireChannel(request, out var channel, out var pitchScale, out var gainDbOffset))
        {
            RecordRejectedPlay(request.CueId, request.VoiceGroup, request.GainDb, request.Pan, isSpatial2D: false, "voice_pool_rejected", request.BusOverride, request.Priority, _activePlaybackTag);
            return false;
        }

        if (!TryResolveStream(request.CueId, out var stream))
        {
            RecordRejectedPlay(request.CueId, request.VoiceGroup, request.GainDb, request.Pan, isSpatial2D: false, "missing_stream", request.BusOverride, request.Priority, _activePlaybackTag);
            return false;
        }

        CommitPerFrameDedupWindow(in request, dedupNowMsec);

        var baseGainDb = float.IsFinite(request.GainDb) ? request.GainDb : 0f;
        var effectiveGainDb = baseGainDb + gainDbOffset;
        var pan = float.IsFinite(request.Pan) ? Math.Clamp(request.Pan, -1f, 1f) : 0f;
        var suppressed = IsPlaybackSuppressed || IsMuted;
        var useSpatialPan = ShouldUseSpatialPanning(pan, _options.Spatial2DPoolMode);
        if (!suppressed)
        {
            DispatchStandardOrPannedSfx(channel, stream, request, effectiveGainDb, pitchScale, pan, useSpatialPan);
        }

        CancelVoiceFadeForChannel(channel);
        var effectiveBus = string.IsNullOrWhiteSpace(request.BusOverride)
            ? _voicePool.GetChannelDefaultBus(channel)
            : request.BusOverride;
        RecordAdmittedPlay(
            request.CueId,
            request.VoiceGroup,
            channel,
            effectiveGainDb,
            pitchScale,
            pan,
            useSpatialPan,
            suppressed,
            effectiveBus,
            request.Priority,
            _activePlaybackTag);
        return true;
    }

    private bool TryPassPerFrameDedupWindow(in AudioCuePlayRequest request, float pan, bool isSpatial2D, out ulong nowMsec)
    {
        if (_options.PerFrameCueDedupWindowMsec == 0UL)
        {
            nowMsec = 0UL;
            return true;
        }

        nowMsec = Time.GetTicksMsec();
        if (_frameDeduplicator.CanAdmitInWindow(request.CueId, request.Priority, nowMsec, _options.PerFrameCueDedupWindowMsec))
        {
            return true;
        }

        RecordRejectedPlay(request.CueId, request.VoiceGroup, request.GainDb, pan, isSpatial2D, "frame_deduplicated", request.BusOverride, request.Priority, _activePlaybackTag);
        return false;
    }

    private void CommitPerFrameDedupWindow(in AudioCuePlayRequest request, ulong nowMsec)
    {
        if (_options.PerFrameCueDedupWindowMsec > 0UL)
        {
            _frameDeduplicator.CommitWindowAdmission(request.CueId, request.Priority, nowMsec);
        }
    }

    private void RecordAdmittedPlay(
        string cueId,
        string voiceGroup,
        int channel,
        float effectiveGainDb,
        float pitchScale,
        float pan,
        bool isSpatial2D,
        bool suppressed,
        string? bus = null,
        int priority = 0,
        string? tag = null)
    {
        AdmittedCueCount++;
        _telemetry.RecordAdmitted(voiceGroup, CountActiveSfxVoices());
        RecordPlaybackHistory(
            cueId,
            voiceGroup,
            channel,
            effectiveGainDb,
            pitchScale,
            pan,
            isSpatial2D,
            suppressed,
            admitted: true,
            "admitted",
            bus,
            priority,
            tag);
        CueAdmitted?.Invoke(this, new AudioCueAdmittedEventArgs(
            cueId,
            voiceGroup,
            channel,
            effectiveGainDb,
            pitchScale,
            suppressed,
            pan));
    }

    private void DispatchStandardOrPannedSfx(
        int channel,
        AudioStream stream,
        AudioCuePlayRequest request,
        float effectiveGainDb,
        float pitchScale,
        float pan,
        bool useSpatialPan)
    {
        if (useSpatialPan && EnsureSpatial2DPlayerForChannel(channel) is not null)
        {
            DispatchPannedSfxVoice(channel, stream, request, effectiveGainDb, pitchScale, pan);
            return;
        }

        if (ShouldWarnDisabledSpatialPan(pan, _options.Spatial2DPoolMode, ref _warnedDisabledSpatialPan))
        {
            GD.PushWarning(string.Create(
                CultureInfo.InvariantCulture,
                $"[GodotAudioService] Cue '{request.CueId}' requested non-zero Pan={pan:0.##}, but GodotAudioServiceOptions.Spatial2DPoolMode is Disabled; playing centered. Enable Spatial2DPoolMode (LazyOnDemand or Eager) to render stereo panning."));
        }

        DispatchSfxVoice(channel, stream, request, effectiveGainDb, pitchScale, pan);
    }

    private void RecordRejectedPlay(
        string cueId,
        string voiceGroup,
        float gainDb,
        float pan,
        bool isSpatial2D,
        string reason,
        string? bus = null,
        int priority = 0,
        string? tag = null)
    {
        _telemetry.RecordRejected();
        RecordPlaybackHistory(
            cueId,
            voiceGroup,
            channelIndex: -1,
            gainDb,
            pitchScale: 1f,
            pan,
            isSpatial2D,
            playbackSuppressed: IsPlaybackSuppressed || IsMuted,
            admitted: false,
            reason,
            bus,
            priority,
            tag);
    }

    private void RecordPlaybackHistory(
        string cueId,
        string voiceGroup,
        int channelIndex,
        float effectiveGainDb,
        float pitchScale,
        float pan,
        bool isSpatial2D,
        bool playbackSuppressed,
        bool admitted,
        string reason,
        string? bus = null,
        int priority = 0,
        string? tag = null)
    {
        if (!_playbackHistory.IsEnabled)
        {
            return;
        }

        _ = _playbackHistory.Record(
            Time.GetTicksMsec(),
            cueId,
            voiceGroup,
            channelIndex,
            effectiveGainDb,
            pitchScale,
            pan,
            isSpatial2D,
            playbackSuppressed,
            admitted,
            reason,
            bus,
            priority,
            tag);
    }

    /// <summary>
    ///     使用便捷参数在指定声道组中播放一条已注册音效。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="voiceGroup">目标声道组名称。</param>
    /// <param name="minIntervalMsec">最小限流间隔（毫秒）。</param>
    /// <param name="gainDb">附加分贝增益偏移（dB）。</param>
    /// <param name="pitchJitter">音高对称抖动幅度。</param>
    /// <param name="priority">抢占优先级。</param>
    /// <param name="busOverride">可选音频总线覆写。</param>
    /// <returns>成功准入时返回 <see langword="true" />。</returns>
    public bool PlaySfx(
        string cueId,
        string voiceGroup = AudioVoiceGroups.Interface,
        ulong minIntervalMsec = 0,
        float gainDb = 0f,
        float pitchJitter = 0f,
        int priority = 0,
        string? busOverride = null)
    {
        return PlaySfx(new AudioCuePlayRequest(
            cueId,
            voiceGroup,
            priority,
            minIntervalMsec,
            gainDb,
            pitchJitter,
            busOverride));
    }

    /// <inheritdoc />
    bool IAudioCuePlayer.PlaySfx(string cueId, AudioCueOptions? options) => PlayCue(cueId, options);

    /// <summary>
    ///     按音效清单目录中的默认策略播放音效，并合并可选单次覆写参数（不与旧版 <see cref="PlaySfx(string, string, ulong, float, float, int, string?)" /> 产生单参重载冲突）。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="options">可选单次覆写选项。</param>
    /// <returns>成功准入时返回 <see langword="true" />。</returns>
    public bool PlayCue(string cueId, AudioCueOptions? options = null) =>
        PlayCue(cueId, options, pitchScaleBias: 0f);

    /// <summary>
    ///     按音效清单目录中的默认策略播放音效，合并可选单次覆写参数并附加加性音高倍率偏移。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="options">可选单次覆写选项。</param>
    /// <param name="pitchScaleBias">附加加性音高倍率偏移（累加到清单默认 <see cref="AudioCueDefinition.PitchScaleBias" /> 上）。</param>
    /// <returns>成功准入时返回 <see langword="true" />。</returns>
    public bool PlayCue(string cueId, AudioCueOptions? options, float pitchScaleBias)
    {
        var hasDef = _catalog.TryGetDefinition(cueId, out var def);
        var optionPitchBias = options is not null && float.IsFinite(options.PitchScaleBias) ? options.PitchScaleBias : 0f;
        var effectivePitchBias = (hasDef ? def!.PitchScaleBias : 0f)
            + optionPitchBias
            + (float.IsFinite(pitchScaleBias) ? pitchScaleBias : 0f);
        var voiceGroup = !string.IsNullOrWhiteSpace(options?.VoiceGroup)
            ? options!.VoiceGroup!
            : _catalog.ResolveVoiceGroup(cueId, AudioVoiceGroups.Interface);
        var request = new AudioCuePlayRequest(
            cueId,
            voiceGroup,
            options?.Priority ?? (hasDef ? def!.Priority : 0),
            options?.MinIntervalMsec ?? (hasDef ? def!.MinIntervalMsec : 0UL),
            (hasDef ? def!.GainDb : 0f) + (options?.GainDb ?? 0f),
            options?.PitchJitter ?? (hasDef ? def!.PitchJitter : 0f),
            options?.BusOverride ?? (hasDef ? def!.BusOverride : null))
        {
            VolumeJitterDb = options?.VolumeJitterDb ?? (hasDef ? def!.VolumeJitterDb : 0f),
            MaxConcurrentSameCue = options?.MaxConcurrentSameCue ?? (hasDef ? def!.MaxConcurrentSameCue : 0),
            Pan = options?.Pan ?? 0f,
            PitchScaleBias = effectivePitchBias,
        };
        return PlaySfx(request);
    }

    /// <summary>
    ///     使用清单默认策略播放指定标识音效，并显式传入附加增益偏移与可选限流/总线覆写。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="gainDbOffset">附加分贝增益偏移（dB）。</param>
    /// <param name="minIntervalOverride">可选最小限流间隔覆写（毫秒）。</param>
    /// <param name="busOverride">可选音频总线覆写。</param>
    /// <returns>成功准入时返回 <see langword="true" />。</returns>
    public bool PlayCue(
        string cueId,
        float gainDbOffset,
        ulong? minIntervalOverride = null,
        string? busOverride = null)
    {
        return PlayCue(cueId, new AudioCueOptions
        {
            GainDb = gainDbOffset,
            MinIntervalMsec = minIntervalOverride,
            BusOverride = busOverride,
        });
    }

    /// <summary>
    ///     平滑淡出并停止指定声道组中所有正在播放的音效通道（含伴随 2D 空间音效声道，适用于切场或跳过过场时消除突兀截断）。
    /// </summary>
    /// <param name="voiceGroup">目标声道组名称（可传入逻辑声道组名或 <c>"spatial2d"</c>）。</param>
    /// <param name="fadeSeconds">淡出时长（秒，默认 <c>0.25f</c>；不大于 <c>0.01f</c> 时立即停止）。</param>
    /// <returns>受到淡出或停止影响的活跃通道数量。</returns>
    public int FadeOutVoiceGroup(string voiceGroup, float fadeSeconds = 0.25f)
    {
        if (string.IsNullOrWhiteSpace(voiceGroup))
        {
            return 0;
        }

        var immediate = !float.IsFinite(fadeSeconds) || fadeSeconds <= 0.01f;
        var affected = FadeOutStandardVoiceGroup(voiceGroup, fadeSeconds, immediate);
        affected += FadeOutSpatial2DVoiceGroup(voiceGroup, fadeSeconds, immediate);
        return affected;
    }

    private int FadeOutStandardVoiceGroup(string voiceGroup, float fadeSeconds, bool immediate)
    {
        if (_voicePool is null || !_voicePool.TryGetGroupChannelRange(voiceGroup, out var start, out var count))
        {
            return 0;
        }

        var affected = 0;
        for (var i = 0; i < count; i++)
        {
            var channel = start + i;
            if ((uint)channel >= (uint)_sfxPool.Length)
            {
                continue;
            }

            var player = _sfxPool[channel];
            if (!GodotObject.IsInstanceValid(player) || !player.Playing)
            {
                continue;
            }

            affected++;
            _voiceFadeTracker.Cancel(channel, isSpatial2D: false);
            if (immediate)
            {
                player.Stop();
                player.StreamPaused = false;
                _suspendedPlayers.Remove(player);
            }
            else
            {
                _voiceFadeTracker.Schedule(channel, player.VolumeDb, fadeSeconds, isSpatial2D: false);
            }
        }

        return affected;
    }

    /// <summary>
    ///     平滑交叉淡入淡出切换到目标背景音乐；传入 <see langword="null" /> 或未注册音轨将淡出至静音。
    /// </summary>
    /// <param name="trackId">目标音轨标识键。</param>
    /// <param name="targetGainDb">
    ///     调用方附加分贝增益偏移（dB，与清单 <see cref="AudioTrackDefinition.GainDb" /> 加法合成：<c>effectiveGainDb = targetGainDb + definition.GainDb</c>；
    ///     传入 <c>0f</c> 即按清单定义基准音量播放）。
    /// </param>
    /// <param name="fadeSeconds">可选自定义过渡时长（秒）。</param>
    public void SetBgm(string? trackId, float targetGainDb = 0f, float? fadeSeconds = null) =>
        SetBgm(trackId, targetGainDb, fadeSeconds, BgmTransitionMode.Crossfade, gapSeconds: 0f, fadeOutSeconds: null);

    /// <summary>
    ///     按指定过渡模式切换背景音乐（支持等功率交叉淡入或淡出-静默留白-淡入三拍式过渡）。
    /// </summary>
    /// <param name="trackId">目标音轨标识键；为空或未注册时淡出至静音。</param>
    /// <param name="targetGainDb">
    ///     调用方附加分贝增益偏移（dB，与清单 <see cref="AudioTrackDefinition.GainDb" /> 加法合成：<c>effectiveGainDb = targetGainDb + definition.GainDb</c>；
    ///     传入 <c>0f</c> 即按清单定义基准音量播放）。
    /// </param>
    /// <param name="fadeSeconds">淡入或交叉淡变时长（秒）。</param>
    /// <param name="mode">背景音乐切换模式。</param>
    /// <param name="gapSeconds">三拍式过渡的静默留白时长（秒）。</param>
    /// <param name="fadeOutSeconds">三拍式过渡的旧曲淡出时长（秒）；为空时使用默认停止淡出时长。</param>
    public void SetBgm(
        string? trackId,
        float targetGainDb,
        float? fadeSeconds,
        BgmTransitionMode mode,
        float gapSeconds = 0f,
        float? fadeOutSeconds = null) =>
        SetBgm(trackId, targetGainDb, AudioTrackGainMode.RelativeToDefinition, fadeSeconds, mode, gapSeconds, fadeOutSeconds);

    /// <summary>
    ///     按指定增益合成模式与过渡模式切换背景音乐。
    /// </summary>
    /// <param name="trackId">目标音轨标识键；为空或未注册时淡出至静音。</param>
    /// <param name="targetGainDb">调用方目标分贝增益（含义由 <paramref name="gainMode" /> 决定）。</param>
    /// <param name="gainMode">分贝增益合成模式（相对清单定义叠加或绝对覆盖）。</param>
    /// <param name="fadeSeconds">淡入或交叉淡变时长（秒）。</param>
    /// <param name="mode">背景音乐切换模式。</param>
    /// <param name="gapSeconds">三拍式过渡的静默留白时长（秒）。</param>
    /// <param name="fadeOutSeconds">三拍式过渡的旧曲淡出时长（秒）；为空时使用默认停止淡出时长。</param>
    public void SetBgm(
        string? trackId,
        float targetGainDb,
        AudioTrackGainMode gainMode,
        float? fadeSeconds = null,
        BgmTransitionMode mode = BgmTransitionMode.Crossfade,
        float gapSeconds = 0f,
        float? fadeOutSeconds = null) =>
        SetBgm(
            trackId,
            targetGainDb,
            gainMode,
            fadeSeconds,
            mode,
            gapSeconds,
            fadeOutSeconds,
            seekSeconds: null,
            BgmSeekMode.FromStart);

    /// <summary>
    ///     平滑切换背景环境音铺底；传入 <see langword="null" /> 或未注册音轨将淡出至静音。
    /// </summary>
    /// <param name="trackId">目标环境音轨标识键。</param>
    /// <param name="targetGainDb">
    ///     调用方附加分贝增益偏移（dB，与清单 <see cref="AudioTrackDefinition.GainDb" /> 加法合成：<c>effectiveGainDb = targetGainDb + definition.GainDb</c>；
    ///     传入 <c>0f</c> 即按清单定义基准音量播放）。
    /// </param>
    public void SetAmbient(string? trackId, float targetGainDb = 0f) =>
        SetAmbient(trackId, targetGainDb, AudioTrackGainMode.RelativeToDefinition);

    /// <summary>
    ///     按指定增益合成模式平滑切换主环境音铺底；传入 <see langword="null" /> 或未注册音轨将淡出至静音。
    /// </summary>
    /// <param name="trackId">目标环境音轨标识键。</param>
    /// <param name="targetGainDb">调用方目标分贝增益（含义由 <paramref name="gainMode" /> 决定）。</param>
    /// <param name="gainMode">分贝增益合成模式（相对清单定义叠加或绝对覆盖）。</param>
    public void SetAmbient(string? trackId, float targetGainDb, AudioTrackGainMode gainMode)
    {
        var effectiveTrack = !string.IsNullOrWhiteSpace(trackId) && _ambientBank.ContainsKey(trackId)
            ? trackId
            : null;
        var definition = effectiveTrack is not null && _catalog.TryGetAmbientDefinition(effectiveTrack, out var ambientDef)
            ? ambientDef
            : null;
        var effectiveGainDb = ResolveEffectiveTrackGainDb(targetGainDb, definition, gainMode);
        _ambientFader?.SetTrack(effectiveTrack, effectiveGainDb);
    }

    /// <summary>
    ///     在指定命名环境音通道上平滑切换环境音轨（支持多层并行环境音，例如天气、场景氛围与背景人声）；
    ///     传入 <see langword="null" /> 或未注册音轨将平滑淡出该通道。
    /// </summary>
    /// <param name="channel">非空命名通道标识键。</param>
    /// <param name="trackId">目标环境音轨标识键。</param>
    /// <param name="targetGainDb">调用方目标分贝增益（默认 <c>0f</c>）。</param>
    /// <param name="gainMode">分贝增益合成模式（默认相对清单定义叠加）。</param>
    public void SetAmbient(
        string channel,
        string? trackId,
        float targetGainDb = 0f,
        AudioTrackGainMode gainMode = AudioTrackGainMode.RelativeToDefinition)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(channel);
        if (_namedAmbientChannels is null)
        {
            return;
        }

        var effectiveTrack = !string.IsNullOrWhiteSpace(trackId) && _ambientBank.ContainsKey(trackId)
            ? trackId
            : null;
        var definition = effectiveTrack is not null && _catalog.TryGetAmbientDefinition(effectiveTrack, out var ambientDef)
            ? ambientDef
            : null;
        var effectiveGainDb = ResolveEffectiveTrackGainDb(targetGainDb, definition, gainMode);
        _namedAmbientChannels.SetChannelTrack(channel, effectiveTrack, effectiveGainDb);
    }

    /// <summary>
    ///     获取指定命名环境音通道最新请求的环境音轨键。
    /// </summary>
    /// <param name="channel">命名通道标识键。</param>
    /// <returns>请求中的音轨键；通道未创建或已停播时返回 <see langword="null" />。</returns>
    public string? GetRequestedAmbient(string channel) => _namedAmbientChannels?.GetRequestedTrack(channel);

    /// <summary>
    ///     停止指定命名环境音通道（支持平滑淡出或立即停止）。
    /// </summary>
    /// <param name="channel">命名通道标识键。</param>
    /// <param name="immediate">为 <see langword="true" /> 时立即停止；为 <see langword="false" /> 时平滑淡出至静音。</param>
    public void StopAmbient(string channel, bool immediate = false)
    {
        _ = _namedAmbientChannels?.StopChannel(channel, immediate);
    }

    /// <summary>
    ///     停止主环境音通道以及全部命名环境音通道。
    /// </summary>
    /// <param name="immediate">为 <see langword="true" /> 时立即停止；为 <see langword="false" /> 时全部平滑淡出至静音。</param>
    public void StopAllAmbientChannels(bool immediate = false)
    {
        StopAmbient(immediate);
        _namedAmbientChannels?.StopAll(immediate);
    }

    /// <summary>
    ///     合并调用方目标增益与清单音轨定义中的 <see cref="AudioTrackDefinition.GainDb" />（默认相对叠加，纯托管可测试辅助）。
    /// </summary>
    /// <param name="callerGainDb">调用方传入的附加目标增益（dB）。</param>
    /// <param name="definition">可选清单音轨定义。</param>
    /// <returns>合成后的目标分贝增益（dB）。</returns>
    internal static float ResolveEffectiveTrackGainDb(float callerGainDb, AudioTrackDefinition? definition) =>
        ResolveEffectiveTrackGainDb(callerGainDb, definition, AudioTrackGainMode.RelativeToDefinition);

    /// <summary>
    ///     按指定 <see cref="AudioTrackGainMode" /> 解析音轨最终目标分贝增益（纯托管可测试辅助）。
    /// </summary>
    /// <param name="callerGainDb">调用方传入的目标增益（dB）。</param>
    /// <param name="definition">可选清单音轨定义。</param>
    /// <param name="gainMode">增益合成模式。</param>
    /// <returns>最终目标分贝增益（dB）。</returns>
    internal static float ResolveEffectiveTrackGainDb(
        float callerGainDb,
        AudioTrackDefinition? definition,
        AudioTrackGainMode gainMode)
    {
        var safeCaller = float.IsFinite(callerGainDb) ? callerGainDb : 0f;
        if (gainMode == AudioTrackGainMode.AbsoluteOverride)
        {
            return safeCaller;
        }

        var safeDefinition = definition is not null && float.IsFinite(definition.GainDb) ? definition.GainDb : 0f;
        return safeCaller + safeDefinition;
    }

    /// <summary>
    ///     解析音轨生效的目标音频总线名称：优先使用清单音轨定义中的 <see cref="AudioTrackDefinition.BusOverride" />，否则回退至默认总线（纯托管可测试辅助）。
    /// </summary>
    /// <param name="defaultBusName">服务配置默认总线名称。</param>
    /// <param name="definition">可选清单音轨定义。</param>
    /// <returns>最终目标音频总线名称。</returns>
    internal static string ResolveTrackBusName(string defaultBusName, AudioTrackDefinition? definition) =>
        !string.IsNullOrWhiteSpace(definition?.BusOverride) ? definition.BusOverride : defaultBusName;

    /// <summary>
    ///     停止当前环境音铺底播放；支持平滑淡出或立即停止并彻底清理流引用与挂起追踪状态。
    /// </summary>
    /// <param name="immediate">为 <see langword="true" /> 时立即停止并重置淡入状态机；为 <see langword="false" /> 时平滑淡出至静音。</param>
    public void StopAmbient(bool immediate = false)
    {
        if (immediate)
        {
            _ambientFader?.Reset();
            StopAmbientPlayerImmediate();
            return;
        }

        SetAmbient(trackId: null);
    }

    private bool TryResolveStream(string cueId, [NotNullWhen(true)] out AudioStream? stream)
    {
        if (_sfxVariants.TryGetValue(cueId, out var variants) && variants.Length > 0)
        {
            var idx = _catalog.SelectNextVariantIndex(cueId, variants.Length);
            stream = variants[idx];
            return true;
        }

        return _sfxBank.TryGetValue(cueId, out stream);
    }

    private void DispatchSfxVoice(
        int channel,
        AudioStream stream,
        AudioCuePlayRequest request,
        float effectiveGainDb,
        float pitchScale,
        float pan)
    {
        StopCompanionSpatialPlayer(channel);

        var player = _sfxPool[channel];
        if (!GodotObject.IsInstanceValid(player))
        {
            return;
        }

        if (player.Playing)
        {
            player.Stop();
        }

        var preferredBus = string.IsNullOrWhiteSpace(request.BusOverride)
            ? _voicePool!.GetChannelDefaultBus(channel)
            : request.BusOverride;
        var resolvedBus = ResolveBus(preferredBus);
        player.Stream = stream;
        player.Bus = GetOrCreateBusStringName(resolvedBus);
        player.VolumeDb = effectiveGainDb;
        player.PitchScale = pitchScale;
        player.Play();
        ApplyInitialSuspensionState(player);
        var clampedRequest = request with
        {
            Pan = pan,
        };
        OnVoiceDispatched(player, clampedRequest);
        NotifyUnifiedVoiceDispatched(new AudioVoiceDispatchedEventArgs(
            clampedRequest,
            channel,
            player,
            resolvedBus,
            effectiveGainDb,
            pitchScale));
    }

    private void DispatchPannedSfxVoice(
        int channel,
        AudioStream stream,
        AudioCuePlayRequest request,
        float effectiveGainDb,
        float pitchScale,
        float pan)
    {
        StopCompanionStandardPlayer(channel);
        if ((uint)channel < (uint)_spatial2DChannelGroups.Length)
        {
            _spatial2DChannelGroups[channel] = request.VoiceGroup;
        }

        var listenerPosition = ResolveCurrentListenerPosition2D();
        var panSpan = ResolveCurrentPanSpanPixels();
        var virtualPosition = new Vector2(
            listenerPosition.X + ComputePanOffsetX(pan, panSpan),
            listenerPosition.Y);
        var maxDistance = MathF.Max(_options.Spatial2DMaxDistance, panSpan + 100f);
        var preferredBus = string.IsNullOrWhiteSpace(request.BusOverride)
            ? _voicePool!.GetChannelDefaultBus(channel)
            : request.BusOverride;
        var clampedRequest = request with
        {
            Pan = pan,
        };
        DispatchSpatial2DVoice(channel, stream, virtualPosition, preferredBus, effectiveGainDb, pitchScale, maxDistance, clampedRequest);
    }

    private void StopCompanionStandardPlayer(int channel)
    {
        if ((uint)channel >= (uint)_sfxPool.Length)
        {
            return;
        }

        var player = _sfxPool[channel];
        if (GodotObject.IsInstanceValid(player) && player.Playing)
        {
            player.Stop();
            player.StreamPaused = false;
            _suspendedPlayers.Remove(player);
        }
    }

    private void StopCompanionSpatialPlayer(int channel)
    {
        if ((uint)channel >= (uint)_spatial2DPool.Length)
        {
            return;
        }

        var player = _spatial2DPool[channel];
        if (player is not null && GodotObject.IsInstanceValid(player) && player.Playing)
        {
            player.Stop();
            player.StreamPaused = false;
            _suspendedSpatialPlayers.Remove(player);
        }

        if ((uint)channel < (uint)_spatial2DChannelGroups.Length)
        {
            _spatial2DChannelGroups[channel] = null;
        }
    }

    private void StopAmbientPlayerImmediate()
    {
        if (_ambientPlayer is not null)
        {
            StopAmbientPlayer(_ambientPlayer);
        }
    }

    private void StopAmbientPlayer(AudioStreamPlayer player)
    {
        if (!GodotObject.IsInstanceValid(player))
        {
            return;
        }

        player.Stop();
        player.StreamPaused = false;
        player.Stream = null;
        player.VolumeDb = _options.SilentDb;
        _suspendedPlayers.Remove(player);
    }

    private void StartAmbientOnPlayer(AudioStreamPlayer player, string trackId, float initialVolumeDb)
    {
        if (!GodotObject.IsInstanceValid(player) || !_ambientBank.TryGetValue(trackId, out var stream))
        {
            return;
        }

        _ = _catalog.TryGetAmbientDefinition(trackId, out var ambientDef);
        player.Bus = ResolveBusName(ResolveTrackBusName(_options.AmbientBusName, ambientDef));
        player.Stream = stream;
        player.VolumeDb = initialVolumeDb;
        if (!IsPlaybackSuppressed)
        {
            player.Play();
            ApplyInitialSuspensionState(player);
        }
    }

    /// <inheritdoc />
    void IAudioMusicVoiceSink.StartVoice(int slot, string trackId, float initialVolumeDb) =>
        StartMusicVoiceInternal(slot, trackId, initialVolumeDb, seekSeconds: 0f);

    /// <inheritdoc />
    void IAudioMusicVoiceSink.SetVoiceVolumeDb(int slot, float volumeDb)
    {
        if (slot >= 0 && slot < _musicPlayers.Length && GodotObject.IsInstanceValid(_musicPlayers[slot]))
        {
            _musicPlayers[slot].VolumeDb = volumeDb;
        }
    }

    /// <inheritdoc />
    void IAudioMusicVoiceSink.StopVoice(int slot)
    {
        if (slot < 0 || slot >= _musicPlayers.Length || !GodotObject.IsInstanceValid(_musicPlayers[slot]))
        {
            return;
        }

        var player = _musicPlayers[slot];
        player.Stop();
        player.StreamPaused = false;
        player.Stream = null;
        player.VolumeDb = _options.SilentDb;
        _suspendedPlayers.Remove(player);
    }

    /// <inheritdoc />
    void IAudioAmbientVoiceSink.StartAmbient(string trackId, float initialVolumeDb)
    {
        if (_ambientPlayer is not null)
        {
            StartAmbientOnPlayer(_ambientPlayer, trackId, initialVolumeDb);
        }
    }

    /// <inheritdoc />
    void IAudioAmbientVoiceSink.SetAmbientVolumeDb(float volumeDb)
    {
        if (_ambientPlayer is not null && GodotObject.IsInstanceValid(_ambientPlayer))
        {
            _ambientPlayer.VolumeDb = volumeDb;
        }
    }

    /// <inheritdoc />
    void IAudioAmbientVoiceSink.StopAmbient() => StopAmbientPlayerImmediate();

    /// <summary>
    ///     子类可扩展钩子：在基础声道池创建完成后注册游戏专属音效库或配置总线效果。
    /// </summary>
    protected virtual void OnAudioReady()
    {
    }

    /// <summary>
    ///     子类可扩展钩子：在单条音效开始于标准池化播放器上播放后触发，可用于应用自定义立体声声像或空间总线路由。
    /// </summary>
    /// <param name="player">当前分配的 Godot 音频播放器节点。</param>
    /// <param name="request">夹取 <see cref="AudioCuePlayRequest.Pan" /> 后的本次播放请求。</param>
    protected virtual void OnVoiceDispatched(AudioStreamPlayer player, AudioCuePlayRequest request)
    {
    }

    /// <summary>
    ///     子类可扩展钩子：在单条音效开始于 2D 空间播放器上播放后触发。
    /// </summary>
    /// <param name="player">当前分配的 Godot 2D 空间音频播放器节点。</param>
    /// <param name="request">夹取 <see cref="AudioCuePlayRequest.Pan" /> 后的本次播放请求。</param>
    /// <param name="worldPosition">派发至 2D 播放器的世界坐标。</param>
    protected virtual void OnSpatial2DVoiceDispatched(
        AudioStreamPlayer2D player,
        AudioCuePlayRequest request,
        Vector2 worldPosition)
    {
    }

    /// <summary>
    ///     子类可扩展统一钩子：在标准声道或 2D 空间声道派发播放时均触发。
    /// </summary>
    /// <param name="args">统一声道派发事件参数。</param>
    protected virtual void OnVoiceDispatched(AudioVoiceDispatchedEventArgs args)
    {
    }

    private void NotifyUnifiedVoiceDispatched(AudioVoiceDispatchedEventArgs args)
    {
        OnVoiceDispatched(args);
        VoiceDispatched?.Invoke(this, args);
    }

    /// <summary>
    ///     子类可扩展钩子：在基础 BGM 与环境音混音更新后执行自定义动态混音逻辑（例如战斗紧张度 EQ）。
    /// </summary>
    /// <param name="delta">当前帧增量时间（秒）。</param>
    protected virtual void OnAudioProcess(double delta)
    {
    }
}
