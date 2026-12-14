// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Common.Feedback;

/// <summary>
///     引擎无关的自适应视听反馈密度控制器：根据活跃实体数与滑动窗口事件速率输出归一化拥挤度 <see cref="Density" />（<c>0..1</c>），
///     采用快升慢降的非对称平滑避免高频抖动，用于联动调节粒子比例、震屏衰减、音频冷却拉长与动态增益压低。
/// </summary>
/// <remarks>
///     适用于高并发场景下的视听可读性保护；内部仅维护纯托管队列与标量状态，不依赖任何引擎节点或全局时钟。
/// </remarks>
public sealed class FeedbackDensityGovernor
{
    private readonly FeedbackDensityOptions _options;
    private readonly Queue<(double ExpiresAt, int Count)> _window = new();
    private double _clock;
    private int _pendingEvents;
    private long _recentEvents;

    /// <summary>
    ///     使用指定配置初始化自适应反馈密度控制器。
    /// </summary>
    /// <param name="options">可选配置；为空时使用默认阈值与平滑参数。</param>
    /// <exception cref="ArgumentOutOfRangeException">配置中存在非法阈值或时长时抛出。</exception>
    public FeedbackDensityGovernor(FeedbackDensityOptions? options = null)
    {
        _options = options ?? new FeedbackDensityOptions();
        _options.Validate();
    }

    /// <summary>
    ///     获取当前平滑后的归一化拥挤度，范围 <c>[0, 1]</c>。
    /// </summary>
    public float Density
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取当前滑动窗口内累计的有效反馈事件数（超出 <see cref="int.MaxValue" /> 时饱和至上限）。
    /// </summary>
    public int RecentEventCount => (int)Math.Min(_recentEvents, int.MaxValue);

    /// <summary>
    ///     记录当前帧观察到的可见反馈事件数量；单帧累计超过高密上限时自动截断。
    /// </summary>
    /// <param name="count">本次新增事件数；非正数将被忽略。</param>
    public void RecordEvents(int count)
    {
        if (count <= 0)
        {
            return;
        }

        var remaining = _options.DenseEventsPerWindow - _pendingEvents;
        if (remaining <= 0)
        {
            return;
        }

        _pendingEvents += Math.Min(count, remaining);
    }

    /// <summary>
    ///     以客户端帧时间推进滑动窗口并按非对称平滑更新 <see cref="Density" />。
    /// </summary>
    /// <param name="deltaSeconds">帧增量时间（秒）；非正数或非有限值时直接返回当前密度。</param>
    /// <param name="activeEntityCount">当前视野内活跃实体数量；负数按 <c>0</c> 处理。</param>
    /// <returns>更新后的归一化拥挤度（<c>0..1</c>）。</returns>
    public float Step(double deltaSeconds, int activeEntityCount)
    {
        if (!double.IsFinite(deltaSeconds) || deltaSeconds <= 0d)
        {
            return Density;
        }

        _clock += deltaSeconds;
        while (_window.TryPeek(out var batch) && batch.ExpiresAt <= _clock)
        {
            _recentEvents -= _window.Dequeue().Count;
        }

        if (_pendingEvents > 0)
        {
            _window.Enqueue((_clock + _options.WindowSeconds, _pendingEvents));
            _recentEvents += _pendingEvents;
            _pendingEvents = 0;
        }

        var clampedEntities = Math.Clamp(activeEntityCount, 0, _options.DenseEntityThreshold);
        var entityRatio = (clampedEntities - _options.SparseEntityThreshold) /
                          (float)(_options.DenseEntityThreshold - _options.SparseEntityThreshold);
        var eventRatio = (float)((_recentEvents - (double)_options.SparseEventsPerWindow) /
                                 (_options.DenseEventsPerWindow - (double)_options.SparseEventsPerWindow));
        var target = Math.Clamp(MathF.Max(entityRatio, eventRatio), 0f, 1f);

        var duration = target > Density ? _options.RiseSeconds : _options.FallSeconds;
        var maxDelta = (float)(deltaSeconds / duration);
        Density = MoveToward(Density, target, maxDelta);
        return Density;
    }

    /// <summary>
    ///     按当前 <see cref="Density" /> 在稀疏值与高密值之间做线性插值。
    /// </summary>
    /// <param name="sparseValue">拥挤度为 <c>0</c> 时的取值。</param>
    /// <param name="denseValue">拥挤度为 <c>1</c> 时的取值。</param>
    /// <returns>插值结果。</returns>
    public float ScaleBetween(float sparseValue, float denseValue)
    {
        return sparseValue + ((denseValue - sparseValue) * Density);
    }

    /// <summary>
    ///     根据当前拥挤度计算拉长后的音频最小触发间隔（毫秒）。
    /// </summary>
    /// <param name="baseIntervalMsec">稀疏状态下的基础限流间隔（毫秒）。</param>
    /// <param name="maxAddedMsec">满载时额外增加的最大间隔（毫秒）。</param>
    /// <returns>调整后的最小触发间隔（毫秒）。</returns>
    public ulong ComputeAudioIntervalMsec(ulong baseIntervalMsec, ulong maxAddedMsec)
    {
        var added = (ulong)Math.Round(maxAddedMsec * (double)Density, MidpointRounding.AwayFromZero);
        return added >= ulong.MaxValue - baseIntervalMsec ? ulong.MaxValue : baseIntervalMsec + added;
    }

    /// <summary>
    ///     根据当前拥挤度计算高密压低的分贝增益偏移（非正值，dB）。
    /// </summary>
    /// <param name="maxAttenuationDb">满载时的最大衰减幅度（dB，取绝对值）。</param>
    /// <returns>附加在播放增益上的非正分贝偏移。</returns>
    public float ComputeGainAttenuationDb(float maxAttenuationDb)
    {
        if (!float.IsFinite(maxAttenuationDb) || maxAttenuationDb == 0f)
        {
            return 0f;
        }

        return -MathF.Abs(maxAttenuationDb) * Density;
    }

    /// <summary>
    ///     清空滑动窗口并重置密度状态至 <c>0</c>。
    /// </summary>
    public void Reset()
    {
        _window.Clear();
        _clock = 0d;
        _pendingEvents = 0;
        _recentEvents = 0;
        Density = 0f;
    }

    private static float MoveToward(float current, float target, float maxDelta)
    {
        if (MathF.Abs(target - current) <= maxDelta)
        {
            return target;
        }

        return current + (MathF.Sign(target - current) * maxDelta);
    }
}
