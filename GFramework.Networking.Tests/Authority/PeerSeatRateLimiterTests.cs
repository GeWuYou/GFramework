// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Networking.Authority;
using NUnit.Framework;

namespace GFramework.Networking.Tests.Authority;

/// <summary>
///     验证 <see cref="PeerSeatRateLimiter" /> 的按席位限频与时钟回拨保护行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class PeerSeatRateLimiterTests
{
    [Test]
    public void TryConsumeEnforcesCooldownPerSeatAndHandlesBackwardClockJump()
    {
        var limiter = new PeerSeatRateLimiter(TimeSpan.FromMilliseconds(800));
        var t0 = TimeSpan.FromSeconds(10).Ticks;

        Assert.That(limiter.TryConsume(1, t0), Is.True);
        Assert.That(limiter.TryConsume(1, t0 + TimeSpan.FromMilliseconds(799).Ticks), Is.False);
        Assert.That(limiter.TryConsume(2, t0 + TimeSpan.FromMilliseconds(100).Ticks), Is.True);
        Assert.That(limiter.TryConsume(1, t0 + TimeSpan.FromMilliseconds(800).Ticks), Is.True);

        // Backward clock jump must not permanently lock out a seat.
        Assert.That(limiter.TryConsume(1, t0 - TimeSpan.FromSeconds(5).Ticks), Is.True);
    }

    [Test]
    public void ResetSeatAndResetClearCooldownHistory()
    {
        var limiter = new PeerSeatRateLimiter(TimeSpan.FromSeconds(2));
        var t0 = TimeSpan.FromSeconds(100).Ticks;

        Assert.That(limiter.TryConsume(2, t0), Is.True);
        Assert.That(limiter.TryConsume(2, t0 + TimeSpan.FromMilliseconds(500).Ticks), Is.False);
        Assert.That(limiter.ResetSeat(2), Is.True);
        Assert.That(limiter.ResetSeat(2), Is.False);
        Assert.That(limiter.TryConsume(2, t0 + TimeSpan.FromMilliseconds(500).Ticks), Is.True);

        limiter.Reset();
        Assert.That(limiter.TryConsume(2, t0 + TimeSpan.FromMilliseconds(501).Ticks), Is.True);
    }

    [Test]
    public void ConstructorRejectsNegativeCooldown()
    {
        Assert.That(() => new PeerSeatRateLimiter(TimeSpan.FromMilliseconds(-1)), Throws.TypeOf<ArgumentOutOfRangeException>());
    }
}
