// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Networking.Transport;

namespace GFramework.Networking.Authority;

/// <summary>在主机轮询线程跟踪一个席位的重连期限。多席位可各自持有窗口，暂停与结算由宿主决定。</summary>
public sealed class ReconnectGraceWindow
{
    /// <summary>当前等待的正数席位，空闲时为空。</summary>
    public int? Seat
    {
        get; private set;
    }

    /// <summary>等待尚未取消或到期。</summary>
    public bool IsWaiting => Seat.HasValue;

    /// <summary>剩余的精确秒数。</summary>
    public double RemainingSeconds
    {
        get; private set;
    }

    /// <summary>用于显示倒计时的向上取整秒数。</summary>
    public int SecondsRemaining => (int)Math.Ceiling(RemainingSeconds);

    /// <summary>用新的席位和时限替换当前等待窗口。</summary>
    /// <param name="seat">从一开始的席位编号。</param>
    /// <param name="seconds">等待时长，单位为秒。</param>
    /// <exception cref="ArgumentOutOfRangeException">席位非正，或时限不在 (0, Int32.MaxValue] 范围内。</exception>
    public void Start(int seat, double seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seat);
        if (!(seconds > 0 && seconds <= int.MaxValue))
        {
            throw new ArgumentOutOfRangeException(nameof(seconds));
        }

        Seat = seat;
        RemainingSeconds = seconds;
    }

    /// <summary>仅取消匹配席位的等待。</summary>
    /// <param name="seat">已通过主机验证的返回席位。</param>
    /// <returns>是否取消了等待。</returns>
    public bool Cancel(int seat)
    {
        if (Seat != seat)
        {
            return false;
        }

        Reset();
        return true;
    }

    /// <summary>切换会话或结束等待时清除计时。</summary>
    public void Reset()
    {
        Seat = null;
        RemainingSeconds = 0;
    }

    /// <summary>在等待期间推进真实时间。</summary>
    /// <param name="deltaSeconds">本轮经过的时间。</param>
    /// <returns>仅到期的那次调用返回真，之后窗口为空闲状态。</returns>
    /// <exception cref="ArgumentOutOfRangeException">时间为负数或非有限值。</exception>
    public bool Advance(double deltaSeconds)
    {
        if (!IsWaiting)
        {
            return false;
        }

        RemainingSeconds = ReconnectTimer.Advance(RemainingSeconds, deltaSeconds);
        if (RemainingSeconds > 0)
        {
            return false;
        }

        Reset();
        return true;
    }
}
