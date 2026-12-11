// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
#if NET9_0_OR_GREATER
using System.Threading;
#endif

namespace GFramework.Networking.Authority;

/// <summary>
///     按席位隔离的冷却时间限频器，适用于战术信号标点、聊天气泡或高频控制请求的权威节流。
/// </summary>
/// <remarks>
///     线程安全：全部方法均通过内部互斥锁同步。若外部时钟出现回拨（当前 ticks 小于上次记录值），
///     限频器将放行本次请求并刷新基准时间，避免单个席位被永久锁定。
/// </remarks>
public sealed class PeerSeatRateLimiter
{
#if NET9_0_OR_GREATER
    private readonly Lock _gate = new();
#else
    private readonly object _gate = new();
#endif

    private readonly Dictionary<int, long> _lastAcceptedTicksBySeat = [];
    private readonly long _cooldownTicks;

    /// <summary>
    ///     使用指定冷却时长初始化按席位限频器。
    /// </summary>
    /// <param name="cooldown">同一席位两次允许操作之间的最小时间间隔；不得为负数。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="cooldown" /> 小于 <see cref="TimeSpan.Zero" /> 时抛出。</exception>
    public PeerSeatRateLimiter(TimeSpan cooldown)
    {
        if (cooldown < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(cooldown), cooldown, "Cooldown must be non-negative.");
        }

        Cooldown = cooldown;
        _cooldownTicks = cooldown.Ticks;
    }

    /// <summary>
    ///     获取当前配置的冷却时长。
    /// </summary>
    public TimeSpan Cooldown
    {
        get;
    }

    /// <summary>
    ///     尝试在指定时间戳为某席位消耗一次配额。
    /// </summary>
    /// <param name="seat">1 起始的权威席位编号。</param>
    /// <param name="nowUtcTicks">当前单调或 UTC 时间戳（以 <see cref="TimeSpan.TicksPerMillisecond" /> 计）。</param>
    /// <returns>允许通过并已更新记录返回 <see langword="true" />；处于冷却期内返回 <see langword="false" />。</returns>
    public bool TryConsume(int seat, long nowUtcTicks)
    {
        lock (_gate)
        {
            if (_cooldownTicks > 0
                && _lastAcceptedTicksBySeat.TryGetValue(seat, out var lastTicks)
                && nowUtcTicks >= lastTicks
                && nowUtcTicks - lastTicks < _cooldownTicks)
            {
                return false;
            }

            _lastAcceptedTicksBySeat[seat] = nowUtcTicks;
            return true;
        }
    }

    /// <summary>
    ///     清除指定席位的冷却记录。
    /// </summary>
    /// <param name="seat">目标席位编号。</param>
    /// <returns>若存在记录并成功移除返回 <see langword="true" />。</returns>
    public bool ResetSeat(int seat)
    {
        lock (_gate)
        {
            return _lastAcceptedTicksBySeat.Remove(seat);
        }
    }

    /// <summary>
    ///     清除全部席位的冷却记录。
    /// </summary>
    public void Reset()
    {
        lock (_gate)
        {
            _lastAcceptedTicksBySeat.Clear();
        }
    }
}
