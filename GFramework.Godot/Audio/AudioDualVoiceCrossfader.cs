// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     双声道等功率（equal-power）背景音乐交叉淡入淡出状态机：
///     支持反向切换时平滑复用仍在播放的旧声道，以及双槽占满时挂起最新目标并在当前过渡结束后自动续切。
/// </summary>
public sealed class AudioDualVoiceCrossfader
{
    private const int VoiceCount = 2;
    private const float GainChangeEpsilon = 0.001f;
    private readonly IAudioMusicVoiceSink _sink;
    private readonly float _silentDb;
    private readonly float _defaultCrossfadeSeconds;
    private readonly float _defaultStopFadeSeconds;
    private readonly string?[] _voiceTracks = new string?[VoiceCount];
    private readonly float[] _currentVolumesDb;
    private readonly float[] _fadeFrom = new float[VoiceCount];
    private readonly float[] _fadeTo = new float[VoiceCount];
    private string? _mixTarget;
    private float _mixTargetGainDb;
    private float _requestedGainDb;
    private float? _requestedFadeSeconds;
    private float _fadeProgress = 1f;
    private float _fadeDuration;

    /// <summary>
    ///     初始化双声道交叉淡入淡出控制器。
    /// </summary>
    /// <param name="sink">底层双槽播放器接收端。</param>
    /// <param name="silentDb">静音底噪分贝下限（dB），默认 <c>-72f</c>。</param>
    /// <param name="defaultCrossfadeSeconds">默认切歌交叉淡入淡出时长（秒），默认 <c>0.85f</c>。</param>
    /// <param name="defaultStopFadeSeconds">默认淡出至静音的时长（秒），默认 <c>0.25f</c>。</param>
    /// <exception cref="ArgumentNullException"><paramref name="sink" /> 为 <see langword="null" /> 时抛出。</exception>
    public AudioDualVoiceCrossfader(
        IAudioMusicVoiceSink sink,
        float silentDb = -72f,
        float defaultCrossfadeSeconds = 0.85f,
        float defaultStopFadeSeconds = 0.25f)
    {
        _sink = sink ?? throw new ArgumentNullException(nameof(sink));
        _silentDb = float.IsFinite(silentDb) ? silentDb : -72f;
        _defaultCrossfadeSeconds = float.IsFinite(defaultCrossfadeSeconds) && defaultCrossfadeSeconds >= 0f
            ? defaultCrossfadeSeconds
            : 0.85f;
        _defaultStopFadeSeconds = float.IsFinite(defaultStopFadeSeconds) && defaultStopFadeSeconds >= 0f
            ? defaultStopFadeSeconds
            : 0.25f;
        _currentVolumesDb = [_silentDb, _silentDb];
    }

    /// <summary>
    ///     获取调用方最新请求的目标音轨（即使双槽占满尚未开始过渡也会保留最新目标）。
    /// </summary>
    public string? RequestedTrack
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取当前正在过渡或已稳定的混音目标音轨。
    /// </summary>
    public string? ActiveTargetTrack => _mixTarget;

    /// <summary>
    ///     获取一个值，指示当前是否正在进行交叉淡入淡出过渡。
    /// </summary>
    public bool IsTransitioning => _fadeProgress < 1f;

    /// <summary>
    ///     请求切换到目标音轨或淡出至静音（<paramref name="trackId" /> 为 <see langword="null" /> 或空白）。
    /// </summary>
    /// <param name="trackId">目标音轨标识键；为空表示淡出停止。</param>
    /// <param name="targetGainDb">目标音轨的稳态分贝增益（dB），默认 <c>0f</c>。</param>
    /// <param name="fadeSeconds">可选自定义过渡时长（秒）；为 <see langword="null" /> 时使用默认配置。</param>
    public void RequestTrack(string? trackId, float targetGainDb = 0f, float? fadeSeconds = null)
    {
        var normalized = string.IsNullOrWhiteSpace(trackId) ? null : trackId;
        var safeGain = float.IsFinite(targetGainDb) ? targetGainDb : 0f;
        RequestedTrack = normalized;
        _requestedGainDb = safeGain;
        _requestedFadeSeconds = fadeSeconds;

        if (NeedsTransition(normalized, safeGain))
        {
            StartTransition(normalized, safeGain, fadeSeconds);
        }
    }

    /// <summary>
    ///     推进交叉淡入淡出进度并向接收端输出等功率分贝音量，必要时停止淡出完成的声道并续切挂起目标。
    /// </summary>
    /// <param name="deltaSeconds">本帧增量时间（秒）。</param>
    public void Update(float deltaSeconds)
    {
        if (_fadeProgress >= 1f || !float.IsFinite(deltaSeconds) || deltaSeconds <= 0f)
        {
            return;
        }

        _fadeProgress = _fadeDuration <= 0f
            ? 1f
            : MathF.Min(1f, _fadeProgress + (deltaSeconds / _fadeDuration));

        for (var i = 0; i < VoiceCount; i++)
        {
            var power = AudioGainMath.Lerp(_fadeFrom[i] * _fadeFrom[i], _fadeTo[i] * _fadeTo[i], _fadeProgress);
            var volumeDb = AudioGainMath.GainToDb(MathF.Sqrt(MathF.Max(0f, power)), _silentDb);
            _currentVolumesDb[i] = volumeDb;
            _sink.SetVoiceVolumeDb(i, volumeDb);

            if (_fadeProgress >= 1f && _fadeTo[i] <= 0.0005f && _voiceTracks[i] is not null)
            {
                StopSlot(i);
            }
        }

        if (_fadeProgress >= 1f && NeedsTransition(RequestedTrack, _requestedGainDb))
        {
            StartTransition(RequestedTrack, _requestedGainDb, _requestedFadeSeconds);
        }
    }

    /// <summary>
    ///     立即停止全部背景音乐声道并清空过渡状态。
    /// </summary>
    public void Reset()
    {
        RequestedTrack = null;
        _mixTarget = null;
        _mixTargetGainDb = 0f;
        _requestedGainDb = 0f;
        _requestedFadeSeconds = null;
        _fadeProgress = 1f;
        _fadeDuration = 0f;

        for (var i = 0; i < VoiceCount; i++)
        {
            _fadeFrom[i] = 0f;
            _fadeTo[i] = 0f;
            StopSlot(i);
        }
    }

    private bool NeedsTransition(string? targetTrack, float targetGainDb)
    {
        if (!string.Equals(_mixTarget, targetTrack, StringComparison.Ordinal))
        {
            return true;
        }

        return targetTrack is not null && MathF.Abs(_mixTargetGainDb - targetGainDb) > GainChangeEpsilon;
    }

    private void StartTransition(string? trackId, float targetGainDb, float? fadeSeconds)
    {
        var nextSlot = ResolveTargetSlot(trackId);
        if (trackId is not null && nextSlot < 0)
        {
            return;
        }

        var duration = ResolveFadeDuration(trackId, fadeSeconds);
        _mixTarget = trackId;
        _mixTargetGainDb = trackId is null ? 0f : targetGainDb;
        if (duration <= 0f)
        {
            SnapToTarget(nextSlot, targetGainDb);
            return;
        }

        _fadeDuration = duration;
        _fadeProgress = 0f;
        var targetLinear = trackId is null ? 0f : AudioGainMath.DbToLinear(targetGainDb);
        for (var i = 0; i < VoiceCount; i++)
        {
            _fadeFrom[i] = AudioGainMath.DbToGain(_currentVolumesDb[i], _silentDb);
            _fadeTo[i] = i == nextSlot ? targetLinear : 0f;
        }
    }

    private int ResolveTargetSlot(string? trackId)
    {
        if (trackId is null)
        {
            return -1;
        }

        var existing = Array.FindIndex(_voiceTracks, track => string.Equals(track, trackId, StringComparison.Ordinal));
        if (existing >= 0)
        {
            return existing;
        }

        var free = Array.FindIndex(_voiceTracks, static track => track is null);
        if (free < 0)
        {
            return -1;
        }

        _voiceTracks[free] = trackId;
        _currentVolumesDb[free] = _silentDb;
        _sink.StartVoice(free, trackId, _silentDb);
        return free;
    }

    private void SnapToTarget(int targetSlot, float targetGainDb)
    {
        _fadeProgress = 1f;
        _fadeDuration = 0f;
        for (var i = 0; i < VoiceCount; i++)
        {
            if (i == targetSlot)
            {
                var db = MathF.Max(_silentDb, targetGainDb);
                _currentVolumesDb[i] = db;
                _fadeFrom[i] = AudioGainMath.DbToGain(db, _silentDb);
                _fadeTo[i] = _fadeFrom[i];
                _sink.SetVoiceVolumeDb(i, db);
            }
            else if (_voiceTracks[i] is not null)
            {
                StopSlot(i);
            }
        }
    }

    private float ResolveFadeDuration(string? trackId, float? overrideSeconds)
    {
        if (overrideSeconds is { } value && float.IsFinite(value) && value >= 0f)
        {
            return value;
        }

        return trackId is null ? _defaultStopFadeSeconds : _defaultCrossfadeSeconds;
    }

    private void StopSlot(int slot)
    {
        _voiceTracks[slot] = null;
        _currentVolumesDb[slot] = _silentDb;
        _sink.StopVoice(slot);
    }
}
