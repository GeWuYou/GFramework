// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Core.Property;

namespace MinimalGameLoop;

/// <summary>
///     保存玩家在本局波次防御中的响应式状态。
///     所有外部观察者（如 HUD 或音效系统）均通过 <see cref="BindableProperty{T}" /> 订阅变更，无需轮询。
/// </summary>
internal sealed class PlayerState
{
    /// <summary>玩家初始与最大生命值。</summary>
    public const int MaxHp = 100;

    /// <summary>本局通关所需的总波次数。</summary>
    public const int TotalWaves = 3;

    /// <summary>当前生命值，变更时自动通知已注册的观察者。</summary>
    public BindableProperty<int> Hp { get; } = new(MaxHp);

    /// <summary>当前已清除的波次计数。</summary>
    public BindableProperty<int> Wave { get; } = new(0);

    /// <summary>指示玩家是否已阵亡。</summary>
    public bool IsDefeated => Hp.Value <= 0;

    /// <summary>扣减生命值并限制下限为 0，返回本次实际扣除的伤害值。</summary>
    /// <param name="amount">待结算的非负伤害值。</param>
    /// <returns>实际生效的伤害值。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount" /> 为负数。</exception>
    public int ApplyDamage(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);

        var nextHp = Math.Max(0, Hp.Value - amount);
        var actualDamage = Hp.Value - nextHp;
        Hp.Value = nextHp;
        return actualDamage;
    }

    /// <summary>推进已通关波次计数并返回最新波次编号。</summary>
    /// <returns>递增后的波次编号。</returns>
    public int AdvanceWave()
    {
        var nextWave = Wave.Value + 1;
        Wave.Value = nextWave;
        return nextWave;
    }
}
