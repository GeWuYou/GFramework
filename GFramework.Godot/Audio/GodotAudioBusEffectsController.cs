// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Audio;

/// <summary>
///     Godot 音频总线低通滤波效果控制器：驱动指定总线上的 <see cref="AudioEffectLowPassFilter" /> 平滑过渡（自动定位或按需附加滤波器），
///     在常规态自动旁路以零成本保持干声质量。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Mutates live Godot AudioServer bus effects.")]
public sealed class GodotAudioBusEffectsController
{
    private readonly string _busName;
    private readonly AudioBusEffectState _state;
    private int _busIndex = -1;
    private int _effectIndex = -1;
    private AudioEffectLowPassFilter? _filter;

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
    }

    /// <summary>获取底层纯托管效果插值状态机。</summary>
    public AudioBusEffectState State => _state;

    /// <summary>切换总线闷音目标状态。</summary>
    /// <param name="muffled">是否闷音。</param>
    /// <param name="immediate">是否立即生效而不经过过渡。</param>
    public void SetMuffled(bool muffled, bool immediate = false)
    {
        _state.SetMuffled(muffled);
        if (immediate)
        {
            _state.SnapToTarget();
            ApplyToAudioServer();
        }
    }

    /// <summary>每帧推进滤波截止频率平滑过渡并同步到 <see cref="AudioServer" />。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    public void Update(float deltaSeconds)
    {
        if (_state.Update(deltaSeconds))
        {
            ApplyToAudioServer();
        }
    }

    private void ApplyToAudioServer()
    {
        if (!EnsureFilterBound())
        {
            return;
        }

        _filter!.CutoffHz = _state.CurrentCutoffHz;
        AudioServer.SetBusEffectEnabled(_busIndex, _effectIndex, _state.ShouldEnableEffect);
    }

    private bool EnsureFilterBound()
    {
        if (_busIndex >= 0 && _effectIndex >= 0 && _filter is not null && GodotObject.IsInstanceValid(_filter))
        {
            return true;
        }

        _busIndex = AudioServer.GetBusIndex(_busName);
        if (_busIndex < 0)
        {
            return false;
        }

        var count = AudioServer.GetBusEffectCount(_busIndex);
        for (var i = 0; i < count; i++)
        {
            if (AudioServer.GetBusEffect(_busIndex, i) is AudioEffectLowPassFilter existing)
            {
                _effectIndex = i;
                _filter = existing;
                return true;
            }
        }

        var created = new AudioEffectLowPassFilter { CutoffHz = _state.OpenCutoffHz };
        AudioServer.AddBusEffect(_busIndex, created);
        _effectIndex = AudioServer.GetBusEffectCount(_busIndex) - 1;
        _filter = created;
        AudioServer.SetBusEffectEnabled(_busIndex, _effectIndex, enabled: false);
        return true;
    }
}
