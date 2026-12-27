// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Globalization;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Abstractions.State;
using Microsoft.Extensions.DependencyInjection;
using MinimalGameLoop;

// #region game-loop-entry
var architecture = new GameArchitecture();
await architecture.InitializeAsync().ConfigureAwait(false);
try
{
    var playerState = architecture.Services.GetRequiredService<PlayerState>();
    var eventBus = architecture.Services.GetRequiredService<IEventBus>();
    var stateMachine = architecture.Services.GetRequiredService<IStateMachine>();
    var combat = architecture.Services.GetRequiredService<CombatService>();

    using var hud = new CombatHud(playerState, eventBus);

    await combat.BeginRunAsync().ConfigureAwait(false);

    // Wave 1: 直接承伤，观察 BindableProperty<int> 与 PlayerDamagedEvent 通知。
    Console.WriteLine("--- Wave 1: Goblin Ambush (30 dmg, no dodge) ---");
    await combat.ResolveWaveAsync(incomingDamage: 30, elapsedSeconds: 0.0).ConfigureAwait(false);

    // Wave 2: 提前 0.12s 按下闪避（落在 0.20s 输入缓冲窗口内），成功化解重击。
    Console.WriteLine("--- Wave 2: Orc Heavy Strike (45 dmg, dodge buffered 0.12s early) ---");
    combat.BufferDodge();
    await combat.ResolveWaveAsync(incomingDamage: 45, elapsedSeconds: 0.12).ConfigureAwait(false);

    // Wave 3: 提前 0.35s 按下闪避（超出 0.20s 窗口已过期），硬吃伤害后顽强通关。
    Console.WriteLine("--- Wave 3: Dungeon Boss (25 dmg, dodge buffered 0.35s early -> expired) ---");
    combat.BufferDodge();
    await combat.ResolveWaveAsync(incomingDamage: 25, elapsedSeconds: 0.35).ConfigureAwait(false);

    Console.WriteLine(string.Create(
        CultureInfo.InvariantCulture,
        $"Run finished in {stateMachine.Current?.GetType().Name} with {playerState.Hp.Value}/{PlayerState.MaxHp} HP."));
}
finally
{
    // DestroyAsync 自动按逆序停止受托管的 StateMachine 并释放容器与日志工厂。
    await architecture.DestroyAsync().ConfigureAwait(false);
}
// #endregion game-loop-entry
