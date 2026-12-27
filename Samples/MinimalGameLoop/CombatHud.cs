// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Globalization;
using GFramework.Core.Abstractions.Events;

namespace MinimalGameLoop;

// #region combat-events
/// <summary>
///     模拟游戏 HUD 观察层：集中订阅响应式状态与领域事件，并在释放时统一回收 <see cref="IDisposable" /> 句柄。
/// </summary>
internal sealed class CombatHud : IDisposable
{
    private readonly IDisposable _hpSubscription;
    private readonly IDisposable _damageSubscription;
    private readonly IDisposable _waveClearedSubscription;

    /// <summary>绑定玩家状态与战斗事件，并立即打印初始生命值。</summary>
    /// <param name="playerState">玩家响应式状态。</param>
    /// <param name="eventBus">实例级事件总线。</param>
    public CombatHud(PlayerState playerState, IEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(playerState);
        ArgumentNullException.ThrowIfNull(eventBus);

        _hpSubscription = playerState.Hp.RegisterWithInitValue(hp =>
            Console.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"[HUD] HP = {hp}/{PlayerState.MaxHp}")));

        _damageSubscription = eventBus.Subscribe<PlayerDamagedEvent>(evt =>
        {
            var message = evt.Dodged
                ? string.Create(
                    CultureInfo.InvariantCulture,
                    $"[Event] Dodged incoming hit! Remaining HP: {evt.RemainingHp}")
                : string.Create(
                    CultureInfo.InvariantCulture,
                    $"[Event] Took {evt.Damage} damage. Remaining HP: {evt.RemainingHp}");
            Console.WriteLine(message);
        });

        _waveClearedSubscription = eventBus.Subscribe<WaveClearedEvent>(evt =>
            Console.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"[Event] Wave {evt.WaveNumber}/{PlayerState.TotalWaves} cleared (HP {evt.RemainingHp}).")));
    }

    /// <summary>按注册逆序释放所有订阅句柄，防止界面销毁后残留悬挂回调。</summary>
    public void Dispose()
    {
        _waveClearedSubscription.Dispose();
        _damageSubscription.Dispose();
        _hpSubscription.Dispose();
    }
}
// #endregion combat-events
