// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Networking.Abstractions.Authority;
using GFramework.Networking.Authority;
using NUnit.Framework;

namespace GFramework.Networking.Tests.Authority;

/// <summary>
///     验证 <see cref="SeatCommandSequenceGuard{TVerdict}" /> 的单调序号校验、句柄隔离、幂等裁决缓存与断点恢复行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SeatCommandSequenceGuardTests
{
    [Test]
    public void TryAcceptEnforcesMonotonicSequenceAndIdempotentReplay()
    {
        var guard = new SeatCommandSequenceGuard<string>();

        Assert.That(guard.TryAccept(1, 0, out _, out _), Is.EqualTo(SequenceCheckOutcome.InvalidSequence));
        Assert.That(guard.TryAccept(1, -5, out _, out _), Is.EqualTo(SequenceCheckOutcome.InvalidSequence));
        Assert.That(guard.TryAccept(1, long.MaxValue, out _, out _), Is.EqualTo(SequenceCheckOutcome.InvalidSequence));

        Assert.That(guard.TryAccept(1, 1, out _, out var handle1), Is.EqualTo(SequenceCheckOutcome.Accepted));
        Assert.That(guard.TryAccept(1, 1, out _, out _), Is.EqualTo(SequenceCheckOutcome.Replayed));

        Assert.That(guard.TryRecordVerdict(handle1, "ok:1"), Is.True);
        Assert.That(guard.TryAccept(1, 1, out var cached, out _), Is.EqualTo(SequenceCheckOutcome.IdempotentReplay));
        Assert.That(cached, Is.EqualTo("ok:1"));

        Assert.That(guard.TryAccept(1, 2, out _, out _), Is.EqualTo(SequenceCheckOutcome.Accepted));
        Assert.That(guard.TryAccept(1, 1, out _, out _), Is.EqualTo(SequenceCheckOutcome.Replayed));
        Assert.That(guard.TryAccept(2, 1, out _, out _), Is.EqualTo(SequenceCheckOutcome.Accepted));
        Assert.That(guard.GetLastSequence(1), Is.EqualTo(2));
        Assert.That(guard.GetLastSequence(2), Is.EqualTo(1));
    }

    [Test]
    public void StaleAcceptHandleCannotOverwriteVerdictAfterResetOrRestore()
    {
        var guard = new SeatCommandSequenceGuard<string>();

        Assert.That(guard.TryAccept(1, 1, out _, out var staleHandleAfterReset), Is.EqualTo(SequenceCheckOutcome.Accepted));
        guard.Reset();
        Assert.That(guard.TryAccept(1, 1, out _, out var freshHandle), Is.EqualTo(SequenceCheckOutcome.Accepted));

        Assert.That(guard.TryRecordVerdict(staleHandleAfterReset, "stale-reset"), Is.False);
        Assert.That(guard.TryAccept(1, 1, out _, out _), Is.EqualTo(SequenceCheckOutcome.Replayed));

        Assert.That(guard.TryRecordVerdict(freshHandle, "fresh-ok"), Is.True);
        Assert.That(guard.TryAccept(1, 1, out var cached, out _), Is.EqualTo(SequenceCheckOutcome.IdempotentReplay));
        Assert.That(cached, Is.EqualTo("fresh-ok"));

        Assert.That(guard.TryAccept(2, 1, out _, out var staleHandleAfterRestore), Is.EqualTo(SequenceCheckOutcome.Accepted));
        guard.RestoreSeatState(2, 0);
        Assert.That(guard.TryAccept(2, 1, out _, out var restoredHandle), Is.EqualTo(SequenceCheckOutcome.Accepted));

        Assert.That(guard.TryRecordVerdict(staleHandleAfterRestore, "stale-restore"), Is.False);
        Assert.That(guard.TryRecordVerdict(restoredHandle, "restored-ok"), Is.True);
        Assert.That(guard.TryAccept(2, 1, out var restoredCached, out _), Is.EqualTo(SequenceCheckOutcome.IdempotentReplay));
        Assert.That(restoredCached, Is.EqualTo("restored-ok"));
    }

    [Test]
    public void RestoreSeatStateAndResetManagePersistedProgress()
    {
        var guard = new SeatCommandSequenceGuard<int>();
        guard.RestoreSeatState(2, 42);

        Assert.That(guard.GetLastSequence(2), Is.EqualTo(42));
        Assert.That(guard.TryAccept(2, 42, out _, out _), Is.EqualTo(SequenceCheckOutcome.Replayed));
        Assert.That(guard.TryAccept(2, 43, out _, out _), Is.EqualTo(SequenceCheckOutcome.Accepted));
        Assert.That(() => guard.RestoreSeatState(2, -1), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(() => guard.RestoreSeatState(2, long.MaxValue), Throws.TypeOf<ArgumentOutOfRangeException>());

        guard.Reset();
        Assert.That(guard.GetLastSequence(2), Is.EqualTo(0));
    }
}
