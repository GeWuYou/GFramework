// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.State;
using GFramework.Core.State;
using Microsoft.Extensions.Logging;

namespace MinimalGameLoop;

/// <summary>战斗交锋阶段，允许返回休整、通关胜利或触发战败。</summary>
/// <param name="logger">用于记录状态流转的标准日志记录器。</param>
internal sealed class CombatState(ILogger<CombatState> logger) : StateBase
{
    /// <inheritdoc />
    public override void OnEnter(IState? from)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Entered CombatState (from {FromState})", from?.GetType().Name ?? "None");
        }
    }

    /// <inheritdoc />
    public override void OnExit(IState? to)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Exited CombatState (to {NextState})", to?.GetType().Name ?? "Stop");
        }
    }

    /// <inheritdoc />
    public override bool CanTransitionTo(IState target)
    {
        return target is ExploringState or VictoryState or GameOverState;
    }
}
