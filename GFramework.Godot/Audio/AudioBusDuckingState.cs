// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Audio;

/// <summary>
///     纯托管音频总线增益闪避（Ducking）平滑插值状态机（驱动 <c>AudioEffectAmplify</c> 音量衰减，
///     支持单目标设置以及多来源命名闪避栈与定时自动回弹，回归 0 dB 时自动旁路）。
/// </summary>
/// <remarks>
///     当同时存在多个活跃命名闪避源（通过 <see cref="SetDuckSource" /> 或 <see cref="TriggerTimedDuck" /> 注册）时，
///     最终生效的 <see cref="TargetGainDb" /> 采用“最深衰减优先（最小分贝值）”语义：
///     <c>TargetGainDb = min(BaseTargetGainDb, min(ActiveDuckSources))</c>，
///     从而避免多个并发事件叠加导致音频被过度压低；当较深来源过期或清除后，会自动平滑恢复至其余活跃来源或基准目标。
/// </remarks>
/// <param name="smoothingRate">指数平滑逼近速率（每秒，默认 <c>10.0f</c>）。</param>
public sealed class AudioBusDuckingState(float smoothingRate = 10.0f)
{
    private const float MinGainDb = -80f;
    private const float MaxGainDb = 24f;

    private readonly Dictionary<string, DuckSourceEntry> _duckSources = new(StringComparer.Ordinal);
    private float _baseTargetGainDb;

    /// <summary>获取指数平滑逼近速率。</summary>
    public float SmoothingRate { get; } = MathF.Max(0.1f, float.IsFinite(smoothingRate) ? smoothingRate : 10.0f);

    /// <summary>获取当前生效增益（dB，常规态为 <c>0f</c>）。</summary>
    public float CurrentGainDb
    {
        get;
        private set;
    }

    /// <summary>获取合成后的当前目标增益（dB；取基准目标与所有活跃命名闪避源中的最小值）。</summary>
    public float TargetGainDb
    {
        get;
        private set;
    }

    /// <summary>获取当前活跃的命名闪避源数量。</summary>
    public int ActiveDuckSourceCount => _duckSources.Count;

    /// <summary>获取是否应启用放大/衰减效果（增益偏离 <c>0 dB</c> 超过 <c>0.05 dB</c> 时启用，否则旁路）。</summary>
    public bool ShouldEnableEffect => MathF.Abs(CurrentGainDb) > 0.05f;

    /// <summary>设置基准目标增益（dB，夹取至 <c>[-80, 24]</c>）；若同时存在更深的命名闪避源，则最终目标保持最深衰减。</summary>
    /// <param name="gainDb">目标增益分贝值。</param>
    public void SetTargetGainDb(float gainDb)
    {
        _baseTargetGainDb = ClampGain(gainDb);
        RecomputeEffectiveTarget();
    }

    /// <summary>切换标准闪避状态（作用于基准目标增益，不清除独立命名闪避源）。</summary>
    /// <param name="ducked">为 <see langword="true" /> 时压低至 <paramref name="duckGainDb" />，否则将基准目标恢复至 <c>0 dB</c>。</param>
    /// <param name="duckGainDb">闪避目标分贝偏移（默认 <c>-6.0f</c> dB）。</param>
    public void SetDucked(bool ducked, float duckGainDb = -6.0f) =>
        SetTargetGainDb(ducked ? duckGainDb : 0f);

    /// <summary>
    ///     注册或更新一个持续生效的命名闪避源（直至显式调用 <see cref="ClearDuckSource" /> 或 <see cref="ClearAllDuckSources" />）。
    /// </summary>
    /// <param name="key">闪避源唯一键名（如 <c>"dialogue"</c>、<c>"pause_menu"</c>）。</param>
    /// <param name="duckDb">该来源期望的分贝增益偏移（夹取至 <c>[-80, 24]</c> dB）。</param>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或仅空白时抛出。</exception>
    public void SetDuckSource(string key, float duckDb)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        _duckSources[key] = new DuckSourceEntry(ClampGain(duckDb), RemainingHoldSeconds: null);
        RecomputeEffectiveTarget();
    }

    /// <summary>
    ///     触发或续期一个定时命名闪避源；在保持 <paramref name="holdSeconds" /> 秒后于 <see cref="Update" /> 中自动移除并平滑恢复。
    ///     当 <paramref name="holdSeconds" /> 非正或非有限时，立即清除该键的闪避源。
    /// </summary>
    /// <param name="key">闪避源唯一键名（如 <c>"boss_roar"</c>、<c>"stinger"</c>）。</param>
    /// <param name="duckDb">该来源期望的分贝增益偏移（夹取至 <c>[-80, 24]</c> dB）。</param>
    /// <param name="holdSeconds">保持时长（秒）。</param>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或仅空白时抛出。</exception>
    public void TriggerTimedDuck(string key, float duckDb, float holdSeconds)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!float.IsFinite(holdSeconds) || holdSeconds <= 0f)
        {
            ClearDuckSource(key);
            return;
        }

        _duckSources[key] = new DuckSourceEntry(ClampGain(duckDb), holdSeconds);
        RecomputeEffectiveTarget();
    }

    /// <summary>移除指定键名的闪避源并重新计算合成目标增益。</summary>
    /// <param name="key">闪避源键名。</param>
    /// <returns>成功移除已存在键时返回 <see langword="true" />。</returns>
    public bool ClearDuckSource(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || !_duckSources.Remove(key))
        {
            return false;
        }

        RecomputeEffectiveTarget();
        return true;
    }

    /// <summary>清除全部命名闪避源并恢复为基准目标增益。</summary>
    public void ClearAllDuckSources()
    {
        if (_duckSources.Count == 0)
        {
            return;
        }

        _duckSources.Clear();
        RecomputeEffectiveTarget();
    }

    /// <summary>检查指定键名的闪避源当前是否处于活跃状态。</summary>
    /// <param name="key">闪避源键名。</param>
    /// <returns>存在该活跃闪避源时返回 <see langword="true" />。</returns>
    public bool HasDuckSource(string key) =>
        !string.IsNullOrWhiteSpace(key) && _duckSources.ContainsKey(key);

    /// <summary>尝试查询指定活跃命名闪避源的分贝偏移值。</summary>
    /// <param name="key">闪避源键名。</param>
    /// <param name="gainDb">命中时输出对应分贝偏移。</param>
    /// <returns>存在该活跃闪避源时返回 <see langword="true" />。</returns>
    public bool TryGetDuckSourceGainDb(string key, out float gainDb)
    {
        if (!string.IsNullOrWhiteSpace(key) && _duckSources.TryGetValue(key, out var entry))
        {
            gainDb = entry.GainDb;
            return true;
        }

        gainDb = 0f;
        return false;
    }

    /// <summary>立即跳转至目标增益而不经过插值过渡。</summary>
    public void SnapToTarget() => CurrentGainDb = TargetGainDb;

    /// <summary>按帧增量推进定时闪避倒计时并平滑逼近当前目标增益。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <returns>增益发生有效变化时返回 <see langword="true" />。</returns>
    public bool Update(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds <= 0f)
        {
            return false;
        }

        AdvanceTimedSources(deltaSeconds);

        var diff = TargetGainDb - CurrentGainDb;
        if (MathF.Abs(diff) <= 0.02f)
        {
            if (CurrentGainDb == TargetGainDb)
            {
                return false;
            }

            CurrentGainDb = TargetGainDb;
            return true;
        }

        var factor = 1f - MathF.Exp(-SmoothingRate * deltaSeconds);
        CurrentGainDb += diff * factor;
        return true;
    }

    private void AdvanceTimedSources(float deltaSeconds)
    {
        if (_duckSources.Count == 0)
        {
            return;
        }

        List<string>? expired = null;
        List<(string Key, DuckSourceEntry Updated)>? decremented = null;

        foreach (var (key, entry) in _duckSources)
        {
            if (!entry.RemainingHoldSeconds.HasValue)
            {
                continue;
            }

            var remaining = entry.RemainingHoldSeconds.Value - deltaSeconds;
            if (remaining <= 0f)
            {
                expired ??= [];
                expired.Add(key);
            }
            else
            {
                decremented ??= [];
                decremented.Add((key, entry with
                {
                    RemainingHoldSeconds = remaining,
                }));
            }
        }

        if (decremented is not null)
        {
            for (var i = 0; i < decremented.Count; i++)
            {
                var (key, updated) = decremented[i];
                _duckSources[key] = updated;
            }
        }

        if (expired is not null)
        {
            for (var i = 0; i < expired.Count; i++)
            {
                _duckSources.Remove(expired[i]);
            }

            RecomputeEffectiveTarget();
        }
    }

    private void RecomputeEffectiveTarget()
    {
        if (_duckSources.Count == 0)
        {
            TargetGainDb = _baseTargetGainDb;
            return;
        }

        var deepestDb = _baseTargetGainDb;
        foreach (var entry in _duckSources.Values)
        {
            if (entry.GainDb < deepestDb)
            {
                deepestDb = entry.GainDb;
            }
        }

        TargetGainDb = deepestDb;
    }

    private static float ClampGain(float gainDb) =>
        Math.Clamp(float.IsFinite(gainDb) ? gainDb : 0f, MinGainDb, MaxGainDb);

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct DuckSourceEntry(float GainDb, float? RemainingHoldSeconds);
}
