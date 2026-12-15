// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     纯托管多轨同步分轨（Stem）权重平滑过渡状态机：
///     驱动各同步音频层在静默分贝与激活分贝之间按独立的淡入/淡出速率平滑插值，适用于战斗紧张度、阶段叠加等动态配乐控制。
/// </summary>
public sealed class AudioStemBlendState
{
    private const float BlendEpsilon = 1e-4f;
    private const float MinLinearFloor = 0.0001f;

    private readonly float[] _currentBlends;
    private readonly float[] _targetBlends;
    private readonly float[] _activeDb;
    private readonly float _silentDb;
    private readonly float _riseSeconds;
    private readonly float _fallSeconds;

    /// <summary>
    ///     初始化同步分轨权重状态机。
    /// </summary>
    /// <param name="stemCount">同步分轨数量（至少为 1）。</param>
    /// <param name="silentDb">分轨完全静音时的分贝下限（默认 <c>-80f</c>）。</param>
    /// <param name="defaultActiveDb">各分轨满激活时的默认分贝增益（默认 <c>0f</c>）。</param>
    /// <param name="riseSeconds">从 0 淡入至 1 所需时长（秒，默认 <c>1.5f</c>）。</param>
    /// <param name="fallSeconds">从 1 淡出至 0 所需时长（秒，默认 <c>2.0f</c>）。</param>
    public AudioStemBlendState(
        int stemCount,
        float silentDb = -80f,
        float defaultActiveDb = 0f,
        float riseSeconds = 1.5f,
        float fallSeconds = 2.0f)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(stemCount, 1);
        StemCount = stemCount;
        _silentDb = float.IsFinite(silentDb) ? silentDb : -80f;
        var safeActiveDb = float.IsFinite(defaultActiveDb) ? defaultActiveDb : 0f;
        _riseSeconds = float.IsFinite(riseSeconds) && riseSeconds > 0f ? riseSeconds : 1.5f;
        _fallSeconds = float.IsFinite(fallSeconds) && fallSeconds > 0f ? fallSeconds : 2.0f;

        _currentBlends = new float[stemCount];
        _targetBlends = new float[stemCount];
        _activeDb = new float[stemCount];
        Array.Fill(_activeDb, safeActiveDb);
    }

    /// <summary>获取托管的同步分轨总数。</summary>
    public int StemCount
    {
        get;
    }

    /// <summary>配置指定分轨满激活时的目标分贝增益。</summary>
    /// <param name="stemIndex">分轨索引。</param>
    /// <param name="activeDb">满激活分贝增益（dB）。</param>
    public void SetStemActiveDb(int stemIndex, float activeDb)
    {
        ValidateIndex(stemIndex);
        _activeDb[stemIndex] = float.IsFinite(activeDb) ? activeDb : 0f;
    }

    /// <summary>以开关语义设置指定分轨目标权重（0 或 1）。</summary>
    /// <param name="stemIndex">分轨索引。</param>
    /// <param name="active">是否激活。</param>
    /// <param name="immediate">为 <see langword="true" /> 时立即落位到目标权重。</param>
    public void SetStemActive(int stemIndex, bool active, bool immediate = false) =>
        SetStemTarget(stemIndex, active ? 1f : 0f, immediate);

    /// <summary>设置指定分轨的连续目标权重（夹取至 <c>[0, 1]</c>）。</summary>
    /// <param name="stemIndex">分轨索引。</param>
    /// <param name="target">目标权重。</param>
    /// <param name="immediate">为 <see langword="true" /> 时立即落位到目标权重。</param>
    public void SetStemTarget(int stemIndex, float target, bool immediate = false)
    {
        ValidateIndex(stemIndex);
        var clamped = float.IsFinite(target) ? Math.Clamp(target, 0f, 1f) : 0f;
        _targetBlends[stemIndex] = clamped;
        if (immediate)
        {
            _currentBlends[stemIndex] = clamped;
        }
    }

    /// <summary>获取指定分轨当前的归一化混合权重（<c>[0, 1]</c>）。</summary>
    /// <param name="stemIndex">分轨索引。</param>
    /// <returns>当前混合权重。</returns>
    public float GetStemBlend(int stemIndex)
    {
        ValidateIndex(stemIndex);
        return _currentBlends[stemIndex];
    }

    /// <summary>获取指定分轨当前对应的分贝音量（dB）。</summary>
    /// <param name="stemIndex">分轨索引。</param>
    /// <returns>当前音量（dB）。</returns>
    public float GetStemVolumeDb(int stemIndex)
    {
        ValidateIndex(stemIndex);
        var blend = _currentBlends[stemIndex];
        if (blend <= 0.001f)
        {
            return _silentDb;
        }

        var activeLinear = AudioGainMath.DbToLinear(_activeDb[stemIndex]);
        var currentLinear = AudioGainMath.Lerp(MinLinearFloor, activeLinear, blend);
        return AudioGainMath.GainToDb(currentLinear, _silentDb);
    }

    /// <summary>按增量时间推进所有分轨的混合权重平滑过渡。</summary>
    /// <param name="deltaSeconds">本帧增量时间（秒）。</param>
    /// <returns>任一分轨权重发生变化时返回 <see langword="true" />。</returns>
    public bool Update(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds <= 0f)
        {
            return false;
        }

        var changed = false;
        for (var i = 0; i < StemCount; i++)
        {
            var current = _currentBlends[i];
            var target = _targetBlends[i];
            if (MathF.Abs(target - current) <= BlendEpsilon)
            {
                if (current != target)
                {
                    _currentBlends[i] = target;
                    changed = true;
                }

                continue;
            }

            var rate = target > current ? (1f / _riseSeconds) : (1f / _fallSeconds);
            var step = deltaSeconds * rate;
            _currentBlends[i] = target > current
                ? MathF.Min(target, current + step)
                : MathF.Max(target, current - step);
            changed = true;
        }

        return changed;
    }

    private void ValidateIndex(int stemIndex)
    {
        if ((uint)stemIndex >= (uint)StemCount)
        {
            throw new ArgumentOutOfRangeException(nameof(stemIndex), stemIndex, "Stem index is out of range.");
        }
    }
}
