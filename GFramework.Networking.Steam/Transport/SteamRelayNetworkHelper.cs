// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Networking.Steam.Lobby;

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     提供 Steam Datagram Relay（SDR）中继网络预热与异步就绪等待辅助方法。
/// </summary>
public static class SteamRelayNetworkHelper
{
    /// <summary>默认 SDR 状态轮询间隔（50 毫秒）。</summary>
    public static readonly TimeSpan DefaultPollInterval = TimeSpan.FromMilliseconds(50);

    /// <summary>
    ///     触发 SDR 中继网络预热并轮询等待其进入 <see cref="SteamRelayNetworkStatus.IsReady" /> 状态，
    ///     在就绪、进入终态失败或超时后立即返回最新状态快照。
    /// </summary>
    /// <param name="platform">目标 Steam 平台实例。</param>
    /// <param name="timeout">最大等待超时时长（必须为正数）。</param>
    /// <param name="pollInterval">可选轮询间隔；默认 <see cref="DefaultPollInterval" />。</param>
    /// <param name="pumpCallbacks">
    ///     是否在每次轮询前调用 <see cref="ISteamPlatform.RunCallbacks" />（仅当调用方运行在 Steam 主线程时开启；
    ///     为 <see langword="true" /> 时轮询等待将保留调用方的 <see cref="SynchronizationContext" />）。
    /// </param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>等待结束时的最新 <see cref="SteamRelayNetworkStatus" /> 快照。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="platform" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeout" /> 或 <paramref name="pollInterval" /> 非正数时抛出。</exception>
    public static async Task<SteamRelayNetworkStatus> WaitForRelayNetworkReadyAsync(
        this ISteamPlatform platform,
        TimeSpan timeout,
        TimeSpan? pollInterval = null,
        bool pumpCallbacks = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(platform);
        if (timeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(timeout), timeout, "Timeout must be positive.");
        }

        var interval = pollInterval ?? DefaultPollInterval;
        if (interval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(pollInterval), interval, "Poll interval must be positive.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        platform.EnsureRelayNetworkAccess();

        var deadline = Environment.TickCount64 + Math.Max(1L, (long)timeout.TotalMilliseconds);
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (pumpCallbacks)
            {
                platform.RunCallbacks();
            }

            var status = platform.GetRelayNetworkStatus();
            if (status.IsReady || status.IsTerminalFailure)
            {
                return status;
            }

            var remainingMs = deadline - Environment.TickCount64;
            if (remainingMs <= 0)
            {
                return status;
            }

            var delayMs = Math.Min(remainingMs, Math.Max(1L, (long)interval.TotalMilliseconds));
            if (pumpCallbacks)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(delayMs), cancellationToken).ConfigureAwait(true);
            }
            else
            {
                await Task.Delay(TimeSpan.FromMilliseconds(delayMs), cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
