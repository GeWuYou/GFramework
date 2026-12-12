// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Networking.Transport;

/// <summary>为主机与客户端提供一致的重连倒计时边界。</summary>
internal static class ReconnectTimer
{
    /// <summary>扣除本轮耗时；按本次耗时的相对精度吸收倒计时尾差。</summary>
    /// <param name="remaining">尚余秒数。</param>
    /// <param name="deltaSeconds">本轮实际耗时。</param>
    /// <returns>非负剩余秒数。</returns>
    /// <exception cref="ArgumentOutOfRangeException">耗时为负或非有限值。</exception>
    internal static double Advance(double remaining, double deltaSeconds)
    {
        if (!double.IsFinite(deltaSeconds) || deltaSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
        }

        var next = remaining - deltaSeconds;
        return next <= Math.Min(1e-9, deltaSeconds * 1e-9) ? 0 : next;
    }
}
