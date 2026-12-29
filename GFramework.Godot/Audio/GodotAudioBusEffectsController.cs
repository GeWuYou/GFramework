// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Audio;

/// <summary>
///     Godot 音频总线动态效果控制器：统一驱动指定总线上的低通滤波（<see cref="AudioEffectLowPassFilter" />）、
///     增益闪避（<see cref="AudioEffectAmplify" />）与 6 段均衡器（<see cref="AudioEffectEQ6" />）平滑过渡，
///     按需惰性绑定效果器并在回归常规态时自动旁路以保持零成本干声质量。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Mutates live Godot AudioServer bus effects.")]
public sealed class GodotAudioBusEffectsController
{
    private readonly string _busName;
    private readonly AudioBusEffectState _state;
    private readonly AudioBusDuckingState _duckingState;
    private readonly AudioBusEq6State _eq6State;
    private int _busIndex = -1;
    private int _filterEffectIndex = -1;
    private AudioEffectLowPassFilter? _filter;
    private int _amplifyEffectIndex = -1;
    private AudioEffectAmplify? _amplify;
    private int _eq6EffectIndex = -1;
    private AudioEffectEQ6? _eq6;
    private bool _filterPendingSync;
    private bool _duckingPendingSync;
    private bool _eq6PendingSync;

    /// <summary>初始化指定音频总线的效果控制器。</summary>
    /// <param name="busName">目标音频总线名称（如 <c>"Music"</c> 或 <c>"SFX"</c>）。</param>
    /// <param name="openCutoffHz">开放态截止频率（Hz）。</param>
    /// <param name="muffledCutoffHz">闷音态截止频率（Hz）。</param>
    /// <param name="smoothingRate">平滑速率。</param>
    public GodotAudioBusEffectsController(
        string busName,
        float openCutoffHz = 20500f,
        float muffledCutoffHz = 1100f,
        float smoothingRate = 8.0f)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(busName);
        _busName = busName;
        _state = new AudioBusEffectState(openCutoffHz, muffledCutoffHz, smoothingRate);
        _duckingState = new AudioBusDuckingState(smoothingRate);
        _eq6State = new AudioBusEq6State(smoothingRate);
    }

    /// <summary>获取底层纯托管低通滤波插值状态机。</summary>
    public AudioBusEffectState State => _state;

    /// <summary>获取底层纯托管增益闪避插值状态机。</summary>
    public AudioBusDuckingState DuckingState => _duckingState;

    /// <summary>获取底层纯托管 6 段均衡器插值状态机。</summary>
    public AudioBusEq6State Eq6State => _eq6State;

    /// <summary>切换总线闷音目标状态。</summary>
    /// <param name="muffled">是否闷音。</param>
    /// <param name="immediate">是否立即生效而不经过过渡。</param>
    public void SetMuffled(bool muffled, bool immediate = false)
    {
        _state.SetMuffled(muffled);
        if (immediate)
        {
            _state.SnapToTarget();
            ApplyFilterToAudioServer();
        }
    }

    /// <summary>设置总线目标增益闪避分贝值（通过 <see cref="AudioEffectAmplify" /> 驱动）。</summary>
    /// <param name="targetGainDb">目标增益偏移（dB，通常为负值如 <c>-6f</c>，<c>0f</c> 表示恢复常规态）。</param>
    /// <param name="immediate">是否立即生效而不经过过渡。</param>
    public void SetDucking(float targetGainDb, bool immediate = false)
    {
        _duckingState.SetTargetGainDb(targetGainDb);
        if (immediate)
        {
            _duckingState.SnapToTarget();
            ApplyDuckingToAudioServer();
        }
    }

    /// <summary>切换总线闪避开关状态。</summary>
    /// <param name="ducked">是否启用闪避压低。</param>
    /// <param name="duckGainDb">闪避目标分贝衰减（默认 <c>-6.0f</c> dB）。</param>
    /// <param name="immediate">是否立即生效而不经过过渡。</param>
    public void SetDucked(bool ducked, float duckGainDb = -6.0f, bool immediate = false)
    {
        _duckingState.SetDucked(ducked, duckGainDb);
        if (immediate)
        {
            _duckingState.SnapToTarget();
            ApplyDuckingToAudioServer();
        }
    }

    /// <summary>设置 6 段均衡器指定频段的目标增益（通过 <see cref="AudioEffectEQ6" /> 驱动）。</summary>
    /// <param name="bandIndex">频段索引（<c>0..5</c>）。</param>
    /// <param name="gainDb">目标增益（dB）。</param>
    /// <param name="immediate">是否立即生效而不经过过渡。</param>
    public void SetEqBandGainDb(int bandIndex, float gainDb, bool immediate = false)
    {
        _eq6State.SetBandGainDb(bandIndex, gainDb);
        if (immediate)
        {
            _eq6State.SnapToTarget();
            ApplyEq6ToAudioServer();
        }
    }

    /// <summary>一次性设置 6 段均衡器全部频段的目标增益（dB）。</summary>
    /// <param name="gainsDb">长度必须为 6 的目标增益切片。</param>
    /// <param name="immediate">是否立即生效而不经过过渡。</param>
    public void SetEq6GainsDb(ReadOnlySpan<float> gainsDb, bool immediate = false)
    {
        _eq6State.SetBandGainsDb(gainsDb);
        if (immediate)
        {
            _eq6State.SnapToTarget();
            ApplyEq6ToAudioServer();
        }
    }

    /// <summary>将 6 段均衡器全部频段恢复为平直（<c>0 dB</c>）。</summary>
    /// <param name="immediate">是否立即生效而不经过过渡。</param>
    public void ResetEq6(bool immediate = false)
    {
        _eq6State.ResetFlat();
        if (immediate)
        {
            _eq6State.SnapToTarget();
            ApplyEq6ToAudioServer();
        }
    }

    /// <summary>每帧推进低通滤波、增益闪避与 6 段均衡器平滑过渡并按需同步到 <see cref="AudioServer" />。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    public void Update(float deltaSeconds)
    {
        if (_state.Update(deltaSeconds) || _filterPendingSync)
        {
            ApplyFilterToAudioServer();
        }

        if (_duckingState.Update(deltaSeconds) || _duckingPendingSync)
        {
            ApplyDuckingToAudioServer();
        }

        if (_eq6State.Update(deltaSeconds) || _eq6PendingSync)
        {
            ApplyEq6ToAudioServer();
        }
    }

    private void ApplyFilterToAudioServer()
    {
        if (!EnsureFilterBound())
        {
            _filterPendingSync = true;
            return;
        }

        _filter!.CutoffHz = _state.CurrentCutoffHz;
        AudioServer.SetBusEffectEnabled(_busIndex, _filterEffectIndex, _state.ShouldEnableEffect);
        _filterPendingSync = false;
    }

    private void ApplyDuckingToAudioServer()
    {
        if (!EnsureAmplifyBound())
        {
            _duckingPendingSync = true;
            return;
        }

        _amplify!.VolumeDb = _duckingState.CurrentGainDb;
        AudioServer.SetBusEffectEnabled(_busIndex, _amplifyEffectIndex, _duckingState.ShouldEnableEffect);
        _duckingPendingSync = false;
    }

    private void ApplyEq6ToAudioServer()
    {
        if (!EnsureEq6Bound())
        {
            _eq6PendingSync = true;
            return;
        }

        for (var i = 0; i < AudioBusEq6State.BandCount; i++)
        {
            _eq6!.SetBandGainDb(i, _eq6State.GetBandGainDb(i));
        }

        AudioServer.SetBusEffectEnabled(_busIndex, _eq6EffectIndex, _eq6State.ShouldEnableEffect);
        _eq6PendingSync = false;
    }

    private bool EnsureBusResolved()
    {
        if (_busIndex >= 0)
        {
            return true;
        }

        _busIndex = AudioServer.GetBusIndex(_busName);
        return _busIndex >= 0;
    }

    private bool EnsureFilterBound()
    {
        if (_busIndex >= 0 && _filterEffectIndex >= 0 && _filter is not null && GodotObject.IsInstanceValid(_filter))
        {
            return true;
        }

        if (!EnsureBusResolved())
        {
            return false;
        }

        var count = AudioServer.GetBusEffectCount(_busIndex);
        for (var i = 0; i < count; i++)
        {
            if (AudioServer.GetBusEffect(_busIndex, i) is AudioEffectLowPassFilter existing)
            {
                _filterEffectIndex = i;
                _filter = existing;
                return true;
            }
        }

        var created = new AudioEffectLowPassFilter { CutoffHz = _state.OpenCutoffHz };
        AudioServer.AddBusEffect(_busIndex, created);
        _filterEffectIndex = AudioServer.GetBusEffectCount(_busIndex) - 1;
        _filter = created;
        AudioServer.SetBusEffectEnabled(_busIndex, _filterEffectIndex, enabled: false);
        return true;
    }

    private bool EnsureAmplifyBound()
    {
        if (_busIndex >= 0 && _amplifyEffectIndex >= 0 && _amplify is not null && GodotObject.IsInstanceValid(_amplify))
        {
            return true;
        }

        if (!EnsureBusResolved())
        {
            return false;
        }

        var count = AudioServer.GetBusEffectCount(_busIndex);
        for (var i = 0; i < count; i++)
        {
            if (AudioServer.GetBusEffect(_busIndex, i) is AudioEffectAmplify existing)
            {
                _amplifyEffectIndex = i;
                _amplify = existing;
                return true;
            }
        }

        var created = new AudioEffectAmplify { VolumeDb = 0f };
        AudioServer.AddBusEffect(_busIndex, created);
        _amplifyEffectIndex = AudioServer.GetBusEffectCount(_busIndex) - 1;
        _amplify = created;
        AudioServer.SetBusEffectEnabled(_busIndex, _amplifyEffectIndex, enabled: false);
        return true;
    }

    private bool EnsureEq6Bound()
    {
        if (_busIndex >= 0 && _eq6EffectIndex >= 0 && _eq6 is not null && GodotObject.IsInstanceValid(_eq6))
        {
            return true;
        }

        if (!EnsureBusResolved())
        {
            return false;
        }

        var count = AudioServer.GetBusEffectCount(_busIndex);
        for (var i = 0; i < count; i++)
        {
            if (AudioServer.GetBusEffect(_busIndex, i) is AudioEffectEQ6 existing)
            {
                _eq6EffectIndex = i;
                _eq6 = existing;
                return true;
            }
        }

        var created = new AudioEffectEQ6();
        AudioServer.AddBusEffect(_busIndex, created);
        _eq6EffectIndex = AudioServer.GetBusEffectCount(_busIndex) - 1;
        _eq6 = created;
        AudioServer.SetBusEffectEnabled(_busIndex, _eq6EffectIndex, enabled: false);
        return true;
    }
}
