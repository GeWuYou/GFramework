// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Abstractions.State;
using GFramework.Gameplay.Timing;
using Microsoft.Extensions.Logging;

namespace MinimalGameLoop;

/// <summary>
///     驱动波次防御战斗回合的领域服务。
///     通过构造函数注入组合状态、事件总线、状态机与输入缓冲，不依赖任何全局静态入口。
/// </summary>
/// <param name="playerState">玩家响应式状态。</param>
/// <param name="eventBus">实例级事件总线。</param>
/// <param name="stateMachine">游戏阶段状态机。</param>
/// <param name="inputBuffer">动作输入缓冲，用于在判定瞬间消费提前按下的闪避键。</param>
/// <param name="logger">标准日志记录器。</param>
internal sealed class CombatService(
    PlayerState playerState,
    IEventBus eventBus,
    IStateMachine stateMachine,
    InputBuffer inputBuffer,
    ILogger<CombatService> logger)
{
    /// <summary>闪避动作在 <see cref="InputBuffer" /> 中的键名。</summary>
    public const string DodgeAction = "dodge";

    /// <summary>启动新一局探索流程，将状态机切入 <see cref="ExploringState" />。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>状态切换任务。</returns>
    public async Task BeginRunAsync(CancellationToken cancellationToken = default)
    {
        await stateMachine.ChangeToAsync<ExploringState>(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>在受击前缓存一次闪避输入，保留时间由 <see cref="InputBuffer.DefaultDurationSeconds" /> 决定。</summary>
    public void BufferDodge()
    {
        inputBuffer.Buffer(DodgeAction);
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "Buffered '{Action}' input for {WindowSeconds:F2}s",
                DodgeAction,
                inputBuffer.DefaultDurationSeconds);
        }
    }

    /// <summary>结算一个战斗波次：切入战斗、消耗输入缓冲、结算伤害、发布事件并推进下一阶段。</summary>
    /// <param name="incomingDamage">本波次敌方攻击的基础伤害值。</param>
    /// <param name="elapsedSeconds">距离上次输入经过的时间（秒），用于推进输入缓冲窗口。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>波次结算任务。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="incomingDamage" /> 或 <paramref name="elapsedSeconds" /> 为负数。</exception>
    public async Task ResolveWaveAsync(
        int incomingDamage,
        double elapsedSeconds,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(incomingDamage);
        ArgumentOutOfRangeException.ThrowIfNegative(elapsedSeconds);

        await stateMachine.ChangeToAsync<CombatState>(cancellationToken).ConfigureAwait(false);

        inputBuffer.Advance(elapsedSeconds);
        var dodged = inputBuffer.TryConsume(DodgeAction);
        var appliedDamage = dodged ? 0 : playerState.ApplyDamage(incomingDamage);

        eventBus.Publish(new PlayerDamagedEvent(appliedDamage, playerState.Hp.Value, dodged));

        if (playerState.IsDefeated)
        {
            await stateMachine.ChangeToAsync<GameOverState>(cancellationToken).ConfigureAwait(false);
            return;
        }

        var clearedWave = playerState.AdvanceWave();
        eventBus.Publish(new WaveClearedEvent(clearedWave, playerState.Hp.Value));

        if (clearedWave >= PlayerState.TotalWaves)
        {
            await stateMachine.ChangeToAsync<VictoryState>(cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await stateMachine.ChangeToAsync<ExploringState>(cancellationToken).ConfigureAwait(false);
        }
    }
}
