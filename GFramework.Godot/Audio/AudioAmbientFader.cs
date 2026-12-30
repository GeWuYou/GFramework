// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     单声道环境音铺底平滑切轨控制器：切轨时先线性淡出当前音轨，静音后切换流再平滑淡入。
/// </summary>
/// <param name="sink">底层环境音播放器接收端。</param>
/// <param name="silentDb">静音底噪分贝下限（dB），默认 <c>-72f</c>。</param>
/// <param name="fadeOutRate">淡出速率（每秒增益衰减量），默认 <c>2.2f</c>。</param>
/// <param name="fadeInRate">淡入速率（每秒增益增长量），默认 <c>1.4f</c>。</param>
/// <exception cref="ArgumentNullException"><paramref name="sink" /> 为 <see langword="null" /> 时抛出。</exception>
public sealed class AudioAmbientFader(
    IAudioAmbientVoiceSink sink,
    float silentDb = -72f,
    float fadeOutRate = 2.2f,
    float fadeInRate = 1.4f)
{
    private const float SilenceLevelThreshold = 0.001f;
    private readonly IAudioAmbientVoiceSink _sink = sink ?? throw new ArgumentNullException(nameof(sink));
    private readonly float _silentDb = float.IsFinite(silentDb) ? silentDb : -72f;
    private readonly float _fadeOutRate = float.IsFinite(fadeOutRate) && fadeOutRate > 0f ? fadeOutRate : 2.2f;
    private readonly float _fadeInRate = float.IsFinite(fadeInRate) && fadeInRate > 0f ? fadeInRate : 1.4f;
    private string? _activeTrack;
    private float _activeTargetGainDb;
    private float _requestedTargetGainDb;
    private float _level;
    private float _lastAppliedVolumeDb = float.NaN;

    /// <summary>
    ///     获取调用方最新请求的环境音轨。
    /// </summary>
    public string? RequestedTrack
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取当前正在播放的环境音轨。
    /// </summary>
    public string? ActiveTrack => _activeTrack;

    /// <summary>
    ///     获取当前归一化淡入淡出增益（<c>0..1</c>）。
    /// </summary>
    public float CurrentLevel => _level;

    /// <summary>
    ///     设置目标环境音轨与稳态分贝增益；传入 <see langword="null" /> 或空白将平滑淡出至静音。
    /// </summary>
    /// <param name="trackId">目标环境音轨标识键。</param>
    /// <param name="targetGainDb">稳态分贝增益（dB），默认 <c>0f</c>。</param>
    public void SetTrack(string? trackId, float targetGainDb = 0f)
    {
        RequestedTrack = string.IsNullOrWhiteSpace(trackId) ? null : trackId;
        _requestedTargetGainDb = float.IsFinite(targetGainDb) ? targetGainDb : 0f;
        if (string.Equals(_activeTrack, RequestedTrack, StringComparison.Ordinal))
        {
            _activeTargetGainDb = _requestedTargetGainDb;
        }
    }

    /// <summary>
    ///     按帧推进环境音淡出、切轨与淡入流程。
    /// </summary>
    /// <param name="deltaSeconds">本帧增量时间（秒）。</param>
    public void Update(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds <= 0f)
        {
            return;
        }

        if (!string.Equals(_activeTrack, RequestedTrack, StringComparison.Ordinal))
        {
            _level = AudioGainMath.MoveToward(_level, 0f, deltaSeconds * _fadeOutRate);
            if (_level <= SilenceLevelThreshold)
            {
                _level = 0f;
                if (_activeTrack is not null)
                {
                    _sink.StopAmbient();
                }

                _activeTrack = RequestedTrack;
                _activeTargetGainDb = _requestedTargetGainDb;
                _lastAppliedVolumeDb = float.NaN;
                if (_activeTrack is not null)
                {
                    _sink.StartAmbient(_activeTrack, _silentDb);
                    _lastAppliedVolumeDb = _silentDb;
                }
            }
        }
        else if (_activeTrack is not null && _level < 1f)
        {
            _level = AudioGainMath.MoveToward(_level, 1f, deltaSeconds * _fadeInRate);
        }

        var volumeDb = _level <= SilenceLevelThreshold || _activeTrack is null
            ? _silentDb
            : AudioGainMath.GainToDb(_level * AudioGainMath.DbToLinear(_activeTargetGainDb), _silentDb);
        if (float.IsNaN(_lastAppliedVolumeDb) || MathF.Abs(volumeDb - _lastAppliedVolumeDb) >= 0.001f)
        {
            _sink.SetAmbientVolumeDb(volumeDb);
            _lastAppliedVolumeDb = volumeDb;
        }
    }

    /// <summary>
    ///     立即停止环境音播放并清空状态。
    /// </summary>
    public void Reset()
    {
        RequestedTrack = null;
        _activeTrack = null;
        _activeTargetGainDb = 0f;
        _requestedTargetGainDb = 0f;
        _level = 0f;
        _lastAppliedVolumeDb = float.NaN;
        _sink.StopAmbient();
        _sink.SetAmbientVolumeDb(_silentDb);
        _lastAppliedVolumeDb = _silentDb;
    }
}
