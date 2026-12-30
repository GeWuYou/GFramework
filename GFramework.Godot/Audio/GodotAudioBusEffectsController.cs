// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Audio;

/// <summary>
///     Godot 音频总线动态效果控制器：统一驱动指定总线上的低通滤波（<see cref="AudioEffectLowPassFilter" />）、
///     多来源增益闪避（<see cref="AudioEffectAmplify" />）与 6 段均衡器（<see cref="AudioEffectEQ6" />）平滑过渡，
///     通过按实例/名称/类型安全解析总线效果索引（避免效果链重排引发的硬编码索引漂移），并在回归常规态或释放时自动旁路与清理。
/// </summary>
public sealed class GodotAudioBusEffectsController : IDisposable
{
    private const string DefaultLowPassEffectName = "GF_LowPassFilter";
    private const string DefaultDuckingEffectName = "GF_DuckingAmplify";
    private const string DefaultEq6EffectName = "GF_Eq6";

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
    private bool _disposed;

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

    /// <summary>获取控制器绑定的目标音频总线名称。</summary>
    public string BusName => _busName;

    /// <summary>获取底层纯托管低通滤波插值状态机。</summary>
    public AudioBusEffectState State => _state;

    /// <summary>获取底层纯托管增益闪避插值状态机。</summary>
    public AudioBusDuckingState DuckingState => _duckingState;

    /// <summary>获取底层纯托管 6 段均衡器插值状态机。</summary>
    public AudioBusEq6State Eq6State => _eq6State;

    /// <summary>获取控制器是否已释放。</summary>
    public bool IsDisposed => _disposed;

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

    /// <summary>设置总线基准目标增益闪避分贝值（通过 <see cref="AudioEffectAmplify" /> 驱动）。</summary>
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

    /// <summary>注册或更新一个命名闪避源（与其它活跃来源按“最深衰减优先”合并）。</summary>
    /// <param name="key">闪避源唯一键名（如 <c>"dialogue"</c>）。</param>
    /// <param name="duckDb">该来源期望的衰减分贝（通常为负值）。</param>
    /// <param name="immediate">是否立即生效而不经过过渡。</param>
    public void SetDuckSource(string key, float duckDb, bool immediate = false)
    {
        _duckingState.SetDuckSource(key, duckDb);
        if (immediate)
        {
            _duckingState.SnapToTarget();
            ApplyDuckingToAudioServer();
        }
    }

    /// <summary>触发或续期一个定时命名闪避源，保持 <paramref name="holdSeconds" /> 秒后自动移除并平滑回弹。</summary>
    /// <param name="key">闪避源唯一键名（如 <c>"impact"</c>）。</param>
    /// <param name="duckDb">该来源期望的衰减分贝。</param>
    /// <param name="holdSeconds">保持时长（秒）。</param>
    /// <param name="immediate">是否立即生效而不经过过渡。</param>
    public void TriggerTimedDuck(string key, float duckDb, float holdSeconds, bool immediate = false)
    {
        _duckingState.TriggerTimedDuck(key, duckDb, holdSeconds);
        if (immediate)
        {
            _duckingState.SnapToTarget();
            ApplyDuckingToAudioServer();
        }
    }

    /// <summary>移除指定命名闪避源并平滑恢复至剩余最深闪避源或常规态。</summary>
    /// <param name="key">闪避源键名。</param>
    /// <param name="immediate">是否立即生效而不经过过渡。</param>
    /// <returns>成功移除已存在键时返回 <see langword="true" />。</returns>
    public bool ClearDuckSource(string key, bool immediate = false)
    {
        var removed = _duckingState.ClearDuckSource(key);
        if (removed && immediate)
        {
            _duckingState.SnapToTarget();
            ApplyDuckingToAudioServer();
        }

        return removed;
    }

    /// <summary>尝试移除指定命名闪避源（<see cref="ClearDuckSource" /> 的语义别名）。</summary>
    /// <param name="key">闪避源键名。</param>
    /// <param name="immediate">是否立即生效而不经过过渡。</param>
    /// <returns>成功移除已存在键时返回 <see langword="true" />。</returns>
    public bool TryRemoveDuckSource(string key, bool immediate = false) =>
        ClearDuckSource(key, immediate);

    /// <summary>清除全部命名闪避源。</summary>
    /// <param name="immediate">是否立即生效而不经过过渡。</param>
    public void ClearAllDuckSources(bool immediate = false)
    {
        _duckingState.ClearAllDuckSources();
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

    /// <summary>
    ///     在当前目标总线上按类型与可选资源名安全查找效果器索引；找不到时返回 <c>-1</c>。
    /// </summary>
    /// <typeparam name="TEffect">期望匹配的效果器类型。</typeparam>
    /// <param name="effectName">可选优先匹配的 <see cref="Resource.ResourceName" />。</param>
    /// <returns>匹配到的效果器零基索引；不存在时返回 <c>-1</c>。</returns>
    [ExcludeFromCodeCoverage(Justification = "Queries live Godot AudioServer bus effects.")]
    public int FindEffectIndex<TEffect>(string? effectName = null)
        where TEffect : AudioEffect
    {
        if (!EnsureBusResolved())
        {
            return -1;
        }

        return ScanBusEffectIndex<TEffect>(_busIndex, preferredInstance: null, effectName);
    }

    /// <summary>每帧推进低通滤波、增益闪避与 6 段均衡器平滑过渡并按需同步到 <see cref="AudioServer" />。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    [ExcludeFromCodeCoverage(Justification = "Synchronizes live Godot AudioServer bus effects.")]
    public void Update(float deltaSeconds)
    {
        if (_disposed)
        {
            return;
        }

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

    /// <summary>
    ///     重置所有受控纯托管状态机，将已绑定的 Godot 总线效果恢复中性值并旁路，随后释放对原生效果器的引用。
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _state.SetMuffled(muffled: false);
        _state.SnapToTarget();
        _duckingState.ClearAllDuckSources();
        _duckingState.SetTargetGainDb(0f);
        _duckingState.SnapToTarget();
        _eq6State.ResetFlat();
        _eq6State.SnapToTarget();
        _filterPendingSync = false;
        _duckingPendingSync = false;
        _eq6PendingSync = false;

        if (_busIndex >= 0 || _filter is not null || _amplify is not null || _eq6 is not null)
        {
            ResetBoundGodotEffects();
        }

        _busIndex = -1;
        _filterEffectIndex = -1;
        _filter = null;
        _amplifyEffectIndex = -1;
        _amplify = null;
        _eq6EffectIndex = -1;
        _eq6 = null;
    }

    /// <summary>
    ///     纯托管安全效果器索引选择算法：按“精确实例引用 &gt; 名称匹配 &gt; 首个同类型实例”的优先级从效果链中选择目标索引（便于单元测试）。
    /// </summary>
    /// <typeparam name="TEffect">期望查找的效果器类型。</typeparam>
    /// <param name="effects">当前总线上的全部效果器列表。</param>
    /// <param name="preferredInstance">先前缓存的效果器实例引用（用于检测索引漂移）。</param>
    /// <param name="preferredName">可选优先匹配的效果器名称。</param>
    /// <param name="nameSelector">提取效果器名称的委托。</param>
    /// <returns>匹配到的零基索引；未命中时返回 <c>-1</c>。</returns>
    internal static int SelectEffectIndex<TEffect>(
        IReadOnlyList<object?> effects,
        TEffect? preferredInstance,
        string? preferredName,
        Func<TEffect, string?> nameSelector)
        where TEffect : class
    {
        ArgumentNullException.ThrowIfNull(effects);
        ArgumentNullException.ThrowIfNull(nameSelector);

        var namedIndex = -1;
        var firstTypeIndex = -1;
        var hasPreferredName = !string.IsNullOrWhiteSpace(preferredName);

        for (var i = 0; i < effects.Count; i++)
        {
            if (effects[i] is not TEffect typed)
            {
                continue;
            }

            if (preferredInstance is not null && ReferenceEquals(typed, preferredInstance))
            {
                return i;
            }

            if (firstTypeIndex < 0)
            {
                firstTypeIndex = i;
            }

            if (namedIndex < 0 && hasPreferredName &&
                string.Equals(nameSelector(typed), preferredName, StringComparison.OrdinalIgnoreCase))
            {
                namedIndex = i;
            }
        }

        return namedIndex >= 0 ? namedIndex : firstTypeIndex;
    }

    [ExcludeFromCodeCoverage(Justification = "Resets live Godot AudioServer bus effects on disposal.")]
    private void ResetBoundGodotEffects()
    {
        if (!EnsureBusResolved())
        {
            return;
        }

        ResetSingleBoundEffect(_filter, DefaultLowPassEffectName, static filter => filter.CutoffHz = 20500f);
        ResetSingleBoundEffect(_amplify, DefaultDuckingEffectName, static amplify => amplify.VolumeDb = 0f);
        ResetSingleBoundEffect(_eq6, DefaultEq6EffectName, static eq6 =>
        {
            for (var i = 0; i < AudioBusEq6State.BandCount; i++)
            {
                eq6.SetBandGainDb(i, 0f);
            }
        });
    }

    [ExcludeFromCodeCoverage(Justification = "Resets and bypasses a single bound Godot AudioEffect.")]
    private void ResetSingleBoundEffect<TEffect>(
        TEffect? effect,
        string preferredName,
        Action<TEffect> resetAction)
        where TEffect : AudioEffect
    {
        if (effect is null || !GodotObject.IsInstanceValid(effect))
        {
            return;
        }

        resetAction(effect);
        var resolvedIndex = ScanBusEffectIndex(_busIndex, effect, preferredName);
        if (resolvedIndex >= 0)
        {
            AudioServer.SetBusEffectEnabled(_busIndex, resolvedIndex, enabled: false);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot AudioServer bus effects.")]
    private void ApplyFilterToAudioServer()
    {
        if (_disposed || !EnsureFilterBound())
        {
            _filterPendingSync = !_disposed;
            return;
        }

        _filter!.CutoffHz = _state.CurrentCutoffHz;
        AudioServer.SetBusEffectEnabled(_busIndex, _filterEffectIndex, _state.ShouldEnableEffect);
        _filterPendingSync = false;
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot AudioServer bus effects.")]
    private void ApplyDuckingToAudioServer()
    {
        if (_disposed || !EnsureAmplifyBound())
        {
            _duckingPendingSync = !_disposed;
            return;
        }

        _amplify!.VolumeDb = _duckingState.CurrentGainDb;
        AudioServer.SetBusEffectEnabled(_busIndex, _amplifyEffectIndex, _duckingState.ShouldEnableEffect);
        _duckingPendingSync = false;
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot AudioServer bus effects.")]
    private void ApplyEq6ToAudioServer()
    {
        if (_disposed || !EnsureEq6Bound())
        {
            _eq6PendingSync = !_disposed;
            return;
        }

        for (var i = 0; i < AudioBusEq6State.BandCount; i++)
        {
            _eq6!.SetBandGainDb(i, _eq6State.GetBandGainDb(i));
        }

        AudioServer.SetBusEffectEnabled(_busIndex, _eq6EffectIndex, _eq6State.ShouldEnableEffect);
        _eq6PendingSync = false;
    }

    [ExcludeFromCodeCoverage(Justification = "Queries live Godot AudioServer bus layout.")]
    private bool EnsureBusResolved()
    {
        if (_busIndex >= 0 &&
            _busIndex < AudioServer.BusCount &&
            string.Equals(AudioServer.GetBusName(_busIndex), _busName, StringComparison.Ordinal))
        {
            return true;
        }

        _busIndex = AudioServer.GetBusIndex(_busName);
        if (_busIndex < 0)
        {
            _filterEffectIndex = -1;
            _amplifyEffectIndex = -1;
            _eq6EffectIndex = -1;
            return false;
        }

        return true;
    }

    [ExcludeFromCodeCoverage(Justification = "Queries and binds live Godot AudioEffectLowPassFilter.")]
    private bool EnsureFilterBound() =>
        EnsureEffectBound(
            ref _filterEffectIndex,
            ref _filter,
            DefaultLowPassEffectName,
            () => new AudioEffectLowPassFilter
            {
                CutoffHz = _state.OpenCutoffHz,
                ResourceName = DefaultLowPassEffectName,
            });

    [ExcludeFromCodeCoverage(Justification = "Queries and binds live Godot AudioEffectAmplify.")]
    private bool EnsureAmplifyBound() =>
        EnsureEffectBound(
            ref _amplifyEffectIndex,
            ref _amplify,
            DefaultDuckingEffectName,
            static () => new AudioEffectAmplify
            {
                VolumeDb = 0f,
                ResourceName = DefaultDuckingEffectName,
            });

    [ExcludeFromCodeCoverage(Justification = "Queries and binds live Godot AudioEffectEQ6.")]
    private bool EnsureEq6Bound() =>
        EnsureEffectBound(
            ref _eq6EffectIndex,
            ref _eq6,
            DefaultEq6EffectName,
            static () => new AudioEffectEQ6
            {
                ResourceName = DefaultEq6EffectName,
            });

    [ExcludeFromCodeCoverage(Justification = "Safely resolves or adds a live Godot AudioEffect on the target bus.")]
    private bool EnsureEffectBound<TEffect>(
        ref int cachedIndex,
        ref TEffect? cachedEffect,
        string preferredResourceName,
        Func<TEffect> factory)
        where TEffect : AudioEffect
    {
        if (!EnsureBusResolved())
        {
            return false;
        }

        var count = AudioServer.GetBusEffectCount(_busIndex);
        if (cachedEffect is not null &&
            GodotObject.IsInstanceValid(cachedEffect) &&
            cachedIndex >= 0 &&
            cachedIndex < count &&
            ReferenceEquals(AudioServer.GetBusEffect(_busIndex, cachedIndex), cachedEffect))
        {
            return true;
        }

        var livePreferred = cachedEffect is not null && GodotObject.IsInstanceValid(cachedEffect)
            ? cachedEffect
            : null;
        var foundIndex = ScanBusEffectIndex(_busIndex, livePreferred, preferredResourceName);
        if (foundIndex >= 0 && AudioServer.GetBusEffect(_busIndex, foundIndex) is TEffect existing)
        {
            cachedIndex = foundIndex;
            cachedEffect = existing;
            return true;
        }

        var created = factory();
        AudioServer.AddBusEffect(_busIndex, created);
        var addedIndex = ScanBusEffectIndex(_busIndex, created, preferredResourceName);
        cachedIndex = addedIndex >= 0 ? addedIndex : AudioServer.GetBusEffectCount(_busIndex) - 1;
        cachedEffect = created;
        AudioServer.SetBusEffectEnabled(_busIndex, cachedIndex, enabled: false);
        return true;
    }

    [ExcludeFromCodeCoverage(Justification = "Scans live Godot AudioServer bus effects.")]
    private static int ScanBusEffectIndex<TEffect>(int busIndex, TEffect? preferredInstance, string? preferredName)
        where TEffect : AudioEffect
    {
        var count = AudioServer.GetBusEffectCount(busIndex);
        if (count <= 0)
        {
            return -1;
        }

        var effects = new object?[count];
        for (var i = 0; i < count; i++)
        {
            effects[i] = AudioServer.GetBusEffect(busIndex, i);
        }

        return SelectEffectIndex(effects, preferredInstance, preferredName, static effect => effect.ResourceName);
    }
}
