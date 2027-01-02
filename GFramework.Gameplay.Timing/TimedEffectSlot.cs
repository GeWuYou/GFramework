// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Timing;

/// <summary>
///     面向小规模实体状态列表（典型 <c>N &lt;= 8</c>）的无字典轻量值类型定时状态槽，
///     配合 <see cref="TimedEffectStepper" /> 实现零字典与稳态零堆分配的确定性状态步进。
/// </summary>
/// <typeparam name="TKey">状态效果唯一键类型。</typeparam>
/// <typeparam name="TMetadata">附着于该状态效果的强类型元数据载荷。</typeparam>
/// <param name="key">状态效果唯一键。</param>
/// <param name="stacks">当前叠加层数（至少为 1）。</param>
/// <param name="maxStacks">允许的最大层数（至少为 1）。</param>
/// <param name="remainingSeconds">当前剩余持续秒数。</param>
/// <param name="intervalSeconds">周期触发间隔秒数；0 表示非周期效果。</param>
/// <param name="intervalAccumulatorSeconds">当前周期触发已累计秒数。</param>
/// <param name="metadata">附着于该状态的强类型元数据载荷。</param>
/// <param name="decayStacksOnTick">是否在每次周期触发后自动衰减 1 层。</param>
/// <param name="minStacksAfterDecay">周期衰减允许保留的最低层数下限（0 表示衰减至 0 时提前过期）。</param>
/// <param name="instanceId">用于区分同名替换实例的代际标识。</param>
[StructLayout(LayoutKind.Auto)]
public struct TimedEffectSlot<TKey, TMetadata>(
    TKey key,
    int stacks,
    int maxStacks,
    double remainingSeconds,
    double intervalSeconds,
    double intervalAccumulatorSeconds,
    TMetadata metadata,
    bool decayStacksOnTick = false,
    int minStacksAfterDecay = 0,
    long instanceId = 0)
    where TKey : notnull
{
    /// <summary>获取或设置状态效果唯一键。</summary>
    public TKey Key
    {
        get;
        set;
    } = key;

    /// <summary>获取或设置当前叠加层数。</summary>
    public int Stacks
    {
        get;
        set;
    } = stacks;

    /// <summary>获取或设置允许的最大叠加层数。</summary>
    public int MaxStacks
    {
        get;
        set;
    } = maxStacks;

    /// <summary>获取或设置当前剩余持续秒数。</summary>
    public double RemainingSeconds
    {
        get;
        set;
    } = remainingSeconds;

    /// <summary>获取或设置周期触发间隔秒数（0 表示非周期效果）。</summary>
    public double IntervalSeconds
    {
        get;
        set;
    } = intervalSeconds;

    /// <summary>获取或设置当前周期触发已累计秒数。</summary>
    public double IntervalAccumulatorSeconds
    {
        get;
        set;
    } = intervalAccumulatorSeconds;

    /// <summary>获取或设置附着于该效果的强类型元数据载荷。</summary>
    public TMetadata Metadata
    {
        get;
        set;
    } = metadata;

    /// <summary>获取或设置是否在每次周期触发后自动衰减 1 层叠加层数。</summary>
    public bool DecayStacksOnTick
    {
        get;
        set;
    } = decayStacksOnTick;

    /// <summary>获取或设置启用 <see cref="DecayStacksOnTick" /> 后允许衰减到的最低保留层数下限。</summary>
    public int MinStacksAfterDecay
    {
        get;
        set;
    } = minStacksAfterDecay;

    /// <summary>获取或设置效果实例代际标识，用于在回调期间原地替换同名效果时区分新旧实例。</summary>
    public long InstanceId
    {
        get;
        set;
    } = instanceId;

    /// <summary>将当前状态槽转换为不可变可序列化快照。</summary>
    /// <returns>对应的 <see cref="TimedEffectSnapshot{TKey, TMetadata}" />。</returns>
    public readonly TimedEffectSnapshot<TKey, TMetadata> ToSnapshot() =>
        new(
            Key,
            Stacks,
            MaxStacks,
            RemainingSeconds,
            IntervalSeconds,
            IntervalAccumulatorSeconds,
            Metadata)
        {
            DecayStacksOnTick = DecayStacksOnTick,
            MinStacksAfterDecay = MinStacksAfterDecay,
        };
}
