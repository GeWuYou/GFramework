// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Setting;

namespace GFramework.Game.Setting;

/// <summary>
///     内部协定，供 <see cref="SettingsSystem.FlushOnShutdownAsync" /> 直接委托给设置模型的原生写保护与重试冲刷实现。
/// </summary>
internal interface ISettingsShutdownFlushProvider
{
    /// <summary>执行带写保护感知与重试的宿主退出冲刷流程。</summary>
    /// <param name="maxAttempts">最大落盘尝试次数（至少为 <c>1</c>）。</param>
    /// <param name="retryDelay">相邻两次重试之间的等待间隔。</param>
    /// <param name="discardPendingOnFailure">全部尝试失败时是否自动调用 <see cref="ISettingsModel.DiscardPending" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>退出冲刷结果。</returns>
    Task<SettingsShutdownFlushResult> FlushOnShutdownAsync(
        int maxAttempts = 2,
        TimeSpan? retryDelay = null,
        bool discardPendingOnFailure = false,
        CancellationToken cancellationToken = default);
}
