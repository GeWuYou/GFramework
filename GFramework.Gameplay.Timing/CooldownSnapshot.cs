// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Timing;

/// <summary>
///     单个冷却条目的可序列化快照。
/// </summary>
/// <typeparam name="TKey">冷却键类型。</typeparam>
/// <param name="Key">冷却键。</param>
/// <param name="RemainingSeconds">当前剩余冷却秒数。</param>
/// <param name="TotalSeconds">本轮冷却初始总秒数（用于 UI 进度条计算）。</param>
public readonly record struct CooldownSnapshot<TKey>(
    TKey Key,
    double RemainingSeconds,
    double TotalSeconds)
    where TKey : notnull;
