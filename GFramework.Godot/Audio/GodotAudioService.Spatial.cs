// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Audio;

namespace GFramework.Godot.Audio;

/// <summary>
///     承载 <see cref="GodotAudioService" /> 的 2D 空间音效衰减调度与音频总线解析逻辑。
/// </summary>
public partial class GodotAudioService
{
    /// <summary>
    ///     结合当前 2D 相机缩放倍率计算缩放感知的距离衰减与声像，并合并可选 <see cref="AudioCueOptions" /> 后播放音效。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="worldPosition">声源世界坐标。</param>
    /// <param name="listenerPosition">听者世界坐标。</param>
    /// <param name="cameraZoom">当前 2D 相机缩放倍率（正有限值按 <c>1 / cameraZoom</c> 缩放有效听距与声像半宽）。</param>
    /// <param name="spatialOptions">可选空间衰减配置。</param>
    /// <param name="cueOptions">可选单次音效播放覆写选项。</param>
    /// <returns>未被空间剔除且成功准入时返回 <see langword="true" />。</returns>
    public bool PlayCueAt(
        string cueId,
        Vector2 worldPosition,
        Vector2 listenerPosition,
        float cameraZoom,
        AudioSpatialOptions? spatialOptions = null,
        AudioCueOptions? cueOptions = null)
    {
        var spatial = AudioSpatialCalculator.Compute(
            worldPosition.X,
            worldPosition.Y,
            listenerPosition.X,
            listenerPosition.Y,
            cameraZoom,
            spatialOptions);
        var effectiveSpatialOptions = _options.Spatial2DPoolMode != Spatial2DPoolMode.Disabled
            ? BuildZoomScaledSpatialOptions(spatialOptions, _options.Spatial2DMaxDistance, cameraZoom)
            : spatialOptions;
        return DispatchComputedSpatialCue(cueId, worldPosition, listenerPosition, spatial, effectiveSpatialOptions, cueOptions);
    }

    internal static AudioSpatialOptions? BuildZoomScaledSpatialOptions(
        AudioSpatialOptions? spatialOptions,
        float fallbackMaxDistance,
        float cameraZoom)
    {
        var safeZoom = AudioSpatialCalculator.SanitizeCameraZoom(cameraZoom);
        if (MathF.Abs(safeZoom - 1f) <= 0.0001f)
        {
            return spatialOptions;
        }

        var invZoom = 1f / safeZoom;
        var baseMax = spatialOptions is not null && float.IsFinite(spatialOptions.MaxDistance) && spatialOptions.MaxDistance > 0f
            ? spatialOptions.MaxDistance
            : (float.IsFinite(fallbackMaxDistance) && fallbackMaxDistance > 0f ? fallbackMaxDistance : 2000f);
        var baseRef = spatialOptions is not null && float.IsFinite(spatialOptions.ReferenceDistance) && spatialOptions.ReferenceDistance > 0f
            ? spatialOptions.ReferenceDistance
            : 120f;
        var basePanHalf = spatialOptions is not null && float.IsFinite(spatialOptions.PanHalfWidth) && spatialOptions.PanHalfWidth > 0f
            ? spatialOptions.PanHalfWidth
            : 720f;
        return new AudioSpatialOptions
        {
            ReferenceDistance = baseRef * invZoom,
            MaxDistance = baseMax * invZoom,
            MaxAttenuationDb = spatialOptions?.MaxAttenuationDb ?? 18f,
            PanHalfWidth = basePanHalf * invZoom,
            CullBeyondMaxDistance = spatialOptions?.CullBeyondMaxDistance ?? false,
        };
    }

    /// <summary>
    ///     基于 2D 声源与听者坐标计算距离衰减与声像，并合并可选 <see cref="AudioCueOptions" /> 后播放音效。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="worldPosition">声源世界坐标。</param>
    /// <param name="listenerPosition">听者世界坐标。</param>
    /// <param name="spatialOptions">可选空间衰减配置。</param>
    /// <param name="cueOptions">可选单次音效播放覆写选项。</param>
    /// <returns>未被空间剔除且成功准入时返回 <see langword="true" />。</returns>
    public bool PlayCueAt(
        string cueId,
        Vector2 worldPosition,
        Vector2 listenerPosition,
        AudioSpatialOptions? spatialOptions,
        AudioCueOptions? cueOptions)
    {
        var spatial = AudioSpatialCalculator.Compute(
            worldPosition.X,
            worldPosition.Y,
            listenerPosition.X,
            listenerPosition.Y,
            spatialOptions);
        return DispatchComputedSpatialCue(cueId, worldPosition, listenerPosition, spatial, spatialOptions, cueOptions);
    }

    private bool DispatchComputedSpatialCue(
        string cueId,
        Vector2 worldPosition,
        Vector2 listenerPosition,
        AudioSpatialResult spatial,
        AudioSpatialOptions? spatialOptions,
        AudioCueOptions? cueOptions)
    {
        if (spatial.IsCulled)
        {
            RecordRejectedPlay(
                cueId,
                cueOptions?.VoiceGroup ?? _catalog.ResolveVoiceGroup(cueId, AudioVoiceGroups.Combat),
                cueOptions?.GainDb ?? 0f,
                spatial.Pan,
                isSpatial2D: _options.Spatial2DPoolMode != Spatial2DPoolMode.Disabled,
                "spatial_culled",
                cueOptions?.BusOverride,
                cueOptions?.Priority ?? 0,
                _activePlaybackTag);
            return false;
        }

        var extraGainDb = cueOptions?.GainDb ?? 0f;
        if (_options.Spatial2DPoolMode != Spatial2DPoolMode.Disabled)
        {
            return PlayCueAtSpatial2D(
                cueId,
                worldPosition,
                listenerPosition,
                spatial,
                extraGainDb,
                cueOptions,
                spatialOptions);
        }

        var merged = new AudioCueOptions
        {
            VoiceGroup = cueOptions?.VoiceGroup,
            Priority = cueOptions?.Priority,
            MinIntervalMsec = cueOptions?.MinIntervalMsec,
            GainDb = extraGainDb + spatial.GainDbOffset,
            PitchJitter = cueOptions?.PitchJitter,
            VolumeJitterDb = cueOptions?.VolumeJitterDb,
            MaxConcurrentSameCue = cueOptions?.MaxConcurrentSameCue,
            BusOverride = cueOptions?.BusOverride,
            Pan = spatial.Pan,
            PitchScaleBias = cueOptions?.PitchScaleBias ?? 0f,
        };
        return PlayCue(cueId, merged);
    }

    /// <summary>
    ///     基于 2D 声源与听者坐标计算距离衰减与声像后，按清单策略播放音效。
    ///     启用 2D 空间池时在对应逻辑 <see cref="GodotAudioServiceOptions.VoiceGroups" /> 预算内渲染左右声像；
    ///     否则通过标准池应用距离分贝衰减，并把夹取后的声像透传给 <see cref="CueAdmitted" /> 与 <see cref="OnVoiceDispatched(AudioStreamPlayer, AudioCuePlayRequest)" />。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="worldPosition">声源世界坐标。</param>
    /// <param name="listenerPosition">听者世界坐标（如镜头中心）。</param>
    /// <param name="spatialOptions">可选空间衰减配置。</param>
    /// <param name="gainDbOffset">附加分贝增益偏移（dB）。</param>
    /// <returns>未被空间剔除且成功准入时返回 <see langword="true" />。</returns>
    public bool PlayCueAt(
        string cueId,
        Vector2 worldPosition,
        Vector2 listenerPosition,
        AudioSpatialOptions? spatialOptions = null,
        float gainDbOffset = 0f)
    {
        var spatial = AudioSpatialCalculator.Compute(
            worldPosition.X,
            worldPosition.Y,
            listenerPosition.X,
            listenerPosition.Y,
            spatialOptions);
        if (spatial.IsCulled)
        {
            RecordRejectedPlay(cueId, _catalog.ResolveVoiceGroup(cueId, AudioVoiceGroups.Combat), gainDbOffset, spatial.Pan, isSpatial2D: _options.Spatial2DPoolMode != Spatial2DPoolMode.Disabled, "spatial_culled");
            return false;
        }

        if (_options.Spatial2DPoolMode != Spatial2DPoolMode.Disabled)
        {
            return PlayCueAtSpatial2D(
                cueId,
                worldPosition,
                listenerPosition,
                spatial,
                gainDbOffset,
                cueOptions: null,
                spatialOptions);
        }

        return PlayCue(cueId, new AudioCueOptions
        {
            GainDb = gainDbOffset + spatial.GainDbOffset,
            Pan = spatial.Pan,
        });
    }

    private int FadeOutSpatial2DVoiceGroup(string voiceGroup, float fadeSeconds, bool immediate)
    {
        if (_spatial2DPool.Length == 0)
        {
            return 0;
        }

        var matchAllSpatial = string.Equals(voiceGroup, Spatial2DVoiceGroupName, StringComparison.OrdinalIgnoreCase);
        var groupStart = 0;
        var groupCount = 0;
        var hasRange = !matchAllSpatial &&
                       _voicePool is not null &&
                       _voicePool.TryGetGroupChannelRange(voiceGroup, out groupStart, out groupCount);
        var affected = 0;

        for (var channel = 0; channel < _spatial2DPool.Length; channel++)
        {
            var player = _spatial2DPool[channel];
            if (player is null || !GodotObject.IsInstanceValid(player) || !player.Playing)
            {
                continue;
            }

            if (!IsSpatialChannelInGroup(channel, voiceGroup, matchAllSpatial, hasRange, groupStart, groupCount))
            {
                continue;
            }

            affected++;
            _voiceFadeTracker.Cancel(channel, isSpatial2D: true);
            if (immediate)
            {
                player.Stop();
                player.StreamPaused = false;
                _suspendedSpatialPlayers.Remove(player);
            }
            else
            {
                _voiceFadeTracker.Schedule(channel, player.VolumeDb, fadeSeconds, isSpatial2D: true);
            }
        }

        return affected;
    }

    private bool IsSpatialChannelInGroup(
        int channel,
        string voiceGroup,
        bool matchAllSpatial,
        bool hasRange,
        int groupStart,
        int groupCount)
    {
        if (matchAllSpatial)
        {
            return true;
        }

        if (hasRange && channel >= groupStart && channel < groupStart + groupCount)
        {
            return true;
        }

        var channelGroup = (uint)channel < (uint)_spatial2DChannelGroups.Length
            ? _spatial2DChannelGroups[channel]
            : null;
        return string.Equals(channelGroup, voiceGroup, StringComparison.OrdinalIgnoreCase);
    }

    private bool PlayCueAtSpatial2D(
        string cueId,
        Vector2 worldPosition,
        Vector2 listenerPosition,
        AudioSpatialResult spatial,
        float gainDbOffset,
        AudioCueOptions? cueOptions,
        AudioSpatialOptions? spatialOptions)
    {
        var request = BuildSpatial2DPlayRequest(cueId, spatial, gainDbOffset, cueOptions, out _);
        if (_frameDeduplicator.IsFrameActive)
        {
            var kept = _frameDeduplicator.EnqueueSpatial(
                request,
                worldPosition,
                listenerPosition,
                spatial,
                gainDbOffset,
                cueOptions,
                spatialOptions);
            if (!kept)
            {
                RecordPlaybackHistory(
                    request.CueId,
                    request.VoiceGroup,
                    channelIndex: -1,
                    request.GainDb,
                    pitchScale: 1f,
                    spatial.Pan,
                    isSpatial2D: true,
                    playbackSuppressed: IsPlaybackSuppressed || IsMuted,
                    admitted: false,
                    "frame_deduplicated");
            }

            return kept;
        }

        return PlayCueAtSpatial2DImmediate(request, worldPosition, listenerPosition, spatial, spatialOptions);
    }

    private void DispatchDeferredSpatialFrameCue(AudioCueFrameDeduplicator.PendingFrameCue cue)
    {
        _ = PlayCueAtSpatial2DImmediate(
            cue.Request,
            cue.WorldPosition,
            cue.ListenerPosition,
            cue.SpatialResult,
            cue.SpatialOptions);
    }

    private bool PlayCueAtSpatial2DImmediate(
        AudioCuePlayRequest request,
        Vector2 worldPosition,
        Vector2 listenerPosition,
        AudioSpatialResult spatial,
        AudioSpatialOptions? spatialOptions)
    {
        if (_voicePool is null || string.IsNullOrEmpty(request.CueId) || !HasSfx(request.CueId))
        {
            RecordRejectedPlay(request.CueId, request.VoiceGroup, request.GainDb, spatial.Pan, isSpatial2D: true, "unregistered");
            return false;
        }

        if (!TryPassPerFrameDedupWindow(in request, spatial.Pan, isSpatial2D: true, out var dedupNowMsec))
        {
            return false;
        }

        if (!_voicePool.TryAcquireChannel(request, out var channel, out var pitchScale, out var gainDbJitter) ||
            !TryResolveStream(request.CueId, out var stream))
        {
            RecordRejectedPlay(request.CueId, request.VoiceGroup, request.GainDb, spatial.Pan, isSpatial2D: true, "voice_pool_rejected");
            return false;
        }

        CommitPerFrameDedupWindow(in request, dedupNowMsec);

        var effectiveGainDb = (float.IsFinite(request.GainDb) ? request.GainDb : 0f) + gainDbJitter;
        var suppressed = IsPlaybackSuppressed || IsMuted;
        var maxDistance = ResolveSpatial2DMaxDistance(
            spatialOptions,
            _options.Spatial2DMaxDistance,
            worldPosition.DistanceTo(listenerPosition));
        EnsureSpatial2DPoolSlots(Math.Max(channel + 1, _voicePool.TotalChannels));
        if ((uint)channel < (uint)_spatial2DChannelGroups.Length)
        {
            _spatial2DChannelGroups[channel] = request.VoiceGroup;
        }

        if (!suppressed)
        {
            StopCompanionStandardPlayer(channel);
            var preferredBus = string.IsNullOrWhiteSpace(request.BusOverride)
                ? _voicePool.GetChannelDefaultBus(channel)
                : request.BusOverride;
            DispatchSpatial2DVoice(channel, stream, worldPosition, preferredBus, effectiveGainDb, pitchScale, maxDistance, request);
        }

        CancelVoiceFadeForChannel(channel);
        var effectiveBus = string.IsNullOrWhiteSpace(request.BusOverride)
            ? _voicePool.GetChannelDefaultBus(channel)
            : request.BusOverride;
        RecordAdmittedPlay(request.CueId, request.VoiceGroup, channel, effectiveGainDb, pitchScale, spatial.Pan, isSpatial2D: true, suppressed, effectiveBus, request.Priority, _activePlaybackTag ?? "spatial2d");
        return true;
    }

    internal static AudioCuePlayRequest BuildSpatial2DPlayRequestCore(
        AudioCueCatalog catalog,
        string cueId,
        AudioSpatialResult spatial,
        float gainDbOffset,
        AudioCueOptions? cueOptions,
        out string logicalVoiceGroup)
    {
        var hasDef = catalog.TryGetDefinition(cueId, out var def);
        logicalVoiceGroup = !string.IsNullOrWhiteSpace(cueOptions?.VoiceGroup)
            ? cueOptions!.VoiceGroup!
            : catalog.ResolveVoiceGroup(cueId, AudioVoiceGroups.Combat);
        var defPitchBias = hasDef && float.IsFinite(def!.PitchScaleBias) ? def.PitchScaleBias : 0f;
        var optionPitchBias = cueOptions is not null && float.IsFinite(cueOptions.PitchScaleBias)
            ? cueOptions.PitchScaleBias
            : 0f;
        return new AudioCuePlayRequest(
            cueId,
            logicalVoiceGroup,
            cueOptions?.Priority ?? (hasDef ? def!.Priority : 0),
            cueOptions?.MinIntervalMsec ?? (hasDef ? def!.MinIntervalMsec : 0UL),
            (hasDef ? def!.GainDb : 0f) + gainDbOffset + spatial.GainDbOffset,
            cueOptions?.PitchJitter ?? (hasDef ? def!.PitchJitter : 0f),
            cueOptions?.BusOverride ?? (hasDef ? def!.BusOverride : null))
        {
            VolumeJitterDb = cueOptions?.VolumeJitterDb ?? (hasDef ? def!.VolumeJitterDb : 0f),
            MaxConcurrentSameCue = cueOptions?.MaxConcurrentSameCue ?? (hasDef ? def!.MaxConcurrentSameCue : 0),
            Pan = spatial.Pan,
            PitchScaleBias = defPitchBias + optionPitchBias,
        };
    }

    private AudioCuePlayRequest BuildSpatial2DPlayRequest(
        string cueId,
        AudioSpatialResult spatial,
        float gainDbOffset,
        AudioCueOptions? cueOptions,
        out string logicalVoiceGroup) =>
        BuildSpatial2DPlayRequestCore(_catalog, cueId, spatial, gainDbOffset, cueOptions, out logicalVoiceGroup);

    private Vector2 ResolveCurrentListenerPosition2D()
    {
        var viewport = GetViewport();
        if (viewport is not null && GodotObject.IsInstanceValid(viewport))
        {
            var camera = viewport.GetCamera2D();
            if (camera is not null && GodotObject.IsInstanceValid(camera))
            {
                return camera.GetScreenCenterPosition();
            }

            var rect = viewport.GetVisibleRect();
            return rect.Position + (rect.Size * 0.5f);
        }

        return Vector2.Zero;
    }

    private float ResolveCurrentPanSpanPixels()
    {
        var viewport = GetViewport();
        if (viewport is not null && GodotObject.IsInstanceValid(viewport))
        {
            var width = viewport.GetVisibleRect().Size.X;
            if (float.IsFinite(width) && width > 1f)
            {
                return width * 0.5f;
            }
        }

        return DefaultVirtualPanSpanPixels;
    }

    /// <summary>
    ///     根据本次空间选项与池默认配置解析 <see cref="AudioStreamPlayer2D.MaxDistance" />，
    ///     确保原生 2D 播放器听距与 <see cref="AudioSpatialOptions" /> 保持同步且不会在未开启剔除时过早截断远距声音。
    /// </summary>
    /// <param name="spatialOptions">本次播放的空间衰减配置。</param>
    /// <param name="fallbackMaxDistance">音频服务配置的默认 2D 听距。</param>
    /// <param name="actualDistance">声源与听者的当前距离。</param>
    /// <returns>同步给 <see cref="AudioStreamPlayer2D.MaxDistance" /> 的正有限距离值。</returns>
    internal static float ResolveSpatial2DMaxDistance(
        AudioSpatialOptions? spatialOptions,
        float fallbackMaxDistance,
        float actualDistance)
    {
        var fallback = float.IsFinite(fallbackMaxDistance) && fallbackMaxDistance > 0f
            ? fallbackMaxDistance
            : 2000f;
        var resolved = spatialOptions is not null &&
                       float.IsFinite(spatialOptions.MaxDistance) &&
                       spatialOptions.MaxDistance > 0f
            ? spatialOptions.MaxDistance
            : fallback;

        if (spatialOptions is { CullBeyondMaxDistance: false } &&
            float.IsFinite(actualDistance) &&
            actualDistance >= resolved)
        {
            return actualDistance + 1f;
        }

        return resolved;
    }

    private void DispatchSpatial2DVoice(
        int channel,
        AudioStream stream,
        Vector2 worldPosition,
        string? busOverride,
        float volumeDb,
        float pitchScale,
        float maxDistance,
        AudioCuePlayRequest request)
    {
        var player = EnsureSpatial2DPlayerForChannel(channel);
        if (player is null || !GodotObject.IsInstanceValid(player))
        {
            return;
        }

        if (player.Playing)
        {
            player.Stop();
        }

        var resolvedBus = ResolveBus(string.IsNullOrWhiteSpace(busOverride) ? _options.Spatial2DBusName : busOverride);
        player.GlobalPosition = worldPosition;
        player.MaxDistance = maxDistance;
        player.Stream = stream;
        player.Bus = GetOrCreateBusStringName(resolvedBus);
        player.VolumeDb = volumeDb;
        player.PitchScale = pitchScale;
        player.Play();
        ApplyInitialSuspensionState(player);
        OnSpatial2DVoiceDispatched(player, request, worldPosition);
        NotifyUnifiedVoiceDispatched(new AudioVoiceDispatchedEventArgs(
            request,
            channel,
            player,
            resolvedBus,
            volumeDb,
            pitchScale,
            worldPosition));
    }

    /// <summary>
    ///     将首选总线名称解析为当前 Godot 音频布局中存在的总线，不存在时回退至主总线。
    /// </summary>
    /// <param name="preferredBus">首选总线名称。</param>
    /// <returns>解析后的可用总线名称。</returns>
    protected string ResolveBus(string preferredBus)
    {
        return !string.IsNullOrWhiteSpace(preferredBus) &&
               AudioServer.GetBusIndex(GetOrCreateBusStringName(preferredBus)) >= 0
            ? preferredBus
            : _options.MasterBusName;
    }

    private StringName ResolveBusName(string preferredBus)
    {
        if (!string.IsNullOrWhiteSpace(preferredBus))
        {
            var candidate = GetOrCreateBusStringName(preferredBus);
            if (AudioServer.GetBusIndex(candidate) >= 0)
            {
                return candidate;
            }
        }

        return GetOrCreateBusStringName(_options.MasterBusName);
    }

    private StringName GetOrCreateBusStringName(string busName)
    {
        if (_busNameCache.TryGetValue(busName, out var cached))
        {
            return cached;
        }

        var created = new StringName(busName);
        if (_busNameCache.Count < MaxCachedBusNames)
        {
            _busNameCache[busName] = created;
        }

        return created;
    }
}
