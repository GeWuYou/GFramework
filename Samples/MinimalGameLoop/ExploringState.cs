// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.State;
using GFramework.Core.State;
using Microsoft.Extensions.Logging;

namespace MinimalGameLoop;

/// <summary>探索休整阶段，只允许切换进入 <see cref="CombatState" />。</summary>
/// <param name="logger">用于记录状态流转的标准日志记录器。</param>
internal sealed class ExploringState(ILogger<ExploringState> logger) : StateBase
{
    /// <inheritdoc />
    public override void OnEnter(IState? from)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Entered ExploringState (from {FromState})", from?.GetType().Name ?? "None");
        }
    }

    /// <inheritdoc />
    public override bool CanTransitionTo(IState target)
    {
        return target is CombatState;
    }
}
