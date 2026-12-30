// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Timing;

/// <summary>
///     携带强类型元数据载荷的单个定时状态效果可序列化快照。
/// </summary>
/// <typeparam name="TKey">效果键类型。</typeparam>
/// <typeparam name="TMetadata">附着于该效果实例的强类型元数据（如来源实体标识、施加者快照或技能参数）。</typeparam>
/// <param name="Key">效果唯一键。</param>
/// <param name="Stacks">当前叠加层数。</param>
/// <param name="MaxStacks">允许的最大层数。</param>
/// <param name="RemainingSeconds">当前剩余持续秒数。</param>
/// <param name="IntervalSeconds">周期触发间隔秒数；0 表示无周期回调。</param>
/// <param name="IntervalAccumulatorSeconds">当前周期触发已累计秒数。</param>
/// <param name="Metadata">附着于该效果的元数据载荷。</param>
public readonly record struct TimedEffectSnapshot<TKey, TMetadata>(
    TKey Key,
    int Stacks,
    int MaxStacks,
    double RemainingSeconds,
    double IntervalSeconds,
    double IntervalAccumulatorSeconds,
    TMetadata Metadata)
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
    ///     设为正整数时衰减至该下限后保持存活直至持续时间到期）。
    /// </summary>
    public int MinStacksAfterDecay
    {
        get;
        init;
    }
}
