// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Timing;

/// <summary>
///     定义同名定时状态效果（Buff / Debuff / DoT）重复施加时的叠加与续期策略。
/// </summary>
public enum TimedEffectStackPolicy
{
    /// <summary>保留原有层数并将剩余持续时间刷新为新施加时长与剩余时长的较大值。</summary>
    RefreshDuration = 0,

    /// <summary>在原剩余持续时间基础上累加新施加时长。</summary>
    ExtendDuration = 1,

    /// <summary>叠加层数（受上限约束）并刷新剩余持续时间。</summary>
    AddStackAndRefresh = 2,

    /// <summary>以新施加参数直接替换原有层数与持续时间。</summary>
    Replace = 3,

    /// <summary>叠加层数并刷新持续时间，且在每次周期触发后自动衰减 1 层（层数归零时提前移除并触发过期回调）。</summary>
    DecayStacksOnTick = 4,
}
