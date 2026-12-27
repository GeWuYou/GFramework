// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.State;
using GFramework.Core.State;
using Microsoft.Extensions.Logging;

namespace MinimalGameLoop;

/// <summary>通关终态；进入后不再允许向其他游戏状态流转。</summary>
/// <param name="logger">用于记录状态流转的标准日志记录器。</param>
internal sealed class VictoryState(ILogger<VictoryState> logger) : StateBase
{
    /// <inheritdoc />
    public override void OnEnter(IState? from)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Entered VictoryState! All dungeon waves cleared.");
        }
    }

    /// <inheritdoc />
    public override bool CanTransitionTo(IState target)
    {
        return false;
    }
}
