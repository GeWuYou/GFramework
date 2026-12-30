// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Timing;

/// <summary>
///     单个定时状态效果的可序列化快照。
/// </summary>
/// <typeparam name="TKey">效果键类型。</typeparam>
/// <param name="Key">效果唯一键。</param>
/// <param name="Stacks">当前叠加层数。</param>
/// <param name="MaxStacks">允许的最大层数。</param>
/// <param name="RemainingSeconds">当前剩余持续秒数。</param>
/// <param name="IntervalSeconds">周期触发间隔秒数；0 表示无周期回调。</param>
/// <param name="IntervalAccumulatorSeconds">当前周期触发已累计秒数。</param>
public readonly record struct TimedEffectSnapshot<TKey>(
    TKey Key,
    int Stacks,
    int MaxStacks,
    double RemainingSeconds,
    double IntervalSeconds,
    double IntervalAccumulatorSeconds)
    where TKey : notnull
{
    /// <summary>获取或设置是否在每次周期触发后自动衰减 1 层叠加层数。</summary>
    public bool DecayStacksOnTick
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置启用 <see cref="DecayStacksOnTick" /> 后允许衰减到的最低保留层数（默认 <c>0</c> 表示衰减至 0 时提前移除；
    ///     设为正整数如 <c>1</c> 时衰减至该下限后停止继续扣减，仅在剩余持续时间归零或显式移除时结束）。
    /// </summary>
    public int MinStacksAfterDecay
    {
        get;
        init;
    }
}
