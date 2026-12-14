// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Vfx.Pooling;

/// <summary>
///     单类视觉特效的并发预算、限流冷却、优先级与持续时长策略。
/// </summary>
public sealed class VfxEffectPolicy
{
    /// <summary>
    ///     获取或设置特效唯一标识键。
    /// </summary>
    public string EffectId { get; set; } = string.Empty;

    /// <summary>
    ///     获取或设置同类特效允许同时存在的最大实例数（<c>0</c> 表示仅受全局槽位上限约束）。
    /// </summary>
    public int MaxConcurrent { get; set; } = 8;

    /// <summary>
    ///     获取或设置同类特效最小触发间隔（毫秒）。
    /// </summary>
    public ulong MinIntervalMsec { get; set; } = 25UL;

    /// <summary>
    ///     获取或设置高密拥挤状态（<c>density = 1</c>）下附加的最大限流间隔（毫秒）。
    /// </summary>
    public ulong MaxDensityAddedIntervalMsec { get; set; } = 75UL;

    /// <summary>
    ///     获取或设置特效默认优先级（数值越大越不易被抢占）。
    /// </summary>
    public int Priority
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置默认存活时长（秒，必须为有限正数）。
    /// </summary>
    public float DefaultDurationSeconds { get; set; } = 0.45f;

    /// <summary>
    ///     获取或设置在开启无障碍减少动态模式时是否压低特效强度。
    /// </summary>
    public bool RespectReducedMotion { get; set; } = true;

    /// <summary>
    ///     校验特效策略各项参数合法性。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentException">标识空白时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">并发上限或默认时长非法时抛出。</exception>
    public void Validate(string paramName = "policy")
    {
        if (string.IsNullOrWhiteSpace(EffectId))
        {
            throw new ArgumentException("VfxEffectPolicy.EffectId cannot be null or whitespace.", paramName);
        }

        if (MaxConcurrent < 0)
        {
            throw new ArgumentOutOfRangeException(paramName, MaxConcurrent, "MaxConcurrent cannot be negative.");
        }

        if (!float.IsFinite(DefaultDurationSeconds) || DefaultDurationSeconds <= 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, DefaultDurationSeconds, "DefaultDurationSeconds must be a finite positive number.");
        }
    }
}
