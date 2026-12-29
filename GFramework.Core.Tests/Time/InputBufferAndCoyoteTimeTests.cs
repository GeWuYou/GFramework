// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Gameplay.Timing;
using NUnit.Framework;

namespace GFramework.Core.Tests.Time;

/// <summary>
///     Verifies <see cref="InputBuffer" />, <see cref="InputBuffer{TAction}" />, and <see cref="CoyoteTime" />
///     expiration, consumption, edge-case transitions, and invalid-input guards.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class InputBufferAndCoyoteTimeTests
{
    private enum TestAction
    {
        Jump,
        Dash,
        Attack,
    }

    /// <summary>Verifies InputBuffer buffers, consumes once, expires accurately, and preserves longer remaining windows.</summary>
    [Test]
    public void InputBuffer_BufferAdvanceAndConsume_Should_RespectExpirationWindow()
    {
        var buffer = new InputBuffer(defaultDurationSeconds: 0.15);
        buffer.Buffer("jump");
        buffer.Buffer("dash", 0.30);
        buffer.Buffer("dash", 0.10); // Shorter duration must not shorten existing remaining window.

        var expired1 = buffer.Advance(0.10);

        Assert.Multiple(() =>
        {
            Assert.That(expired1, Is.Zero);
            Assert.That(buffer.BufferedCount, Is.EqualTo(2));
            Assert.That(buffer.HasBuffered("jump"), Is.True);
            Assert.That(buffer.GetRemaining("jump"), Is.EqualTo(0.05).Within(1e-9));
            Assert.That(buffer.GetRemaining("dash"), Is.EqualTo(0.20).Within(1e-9));
            Assert.That(buffer.TryConsume("jump"), Is.True);
            Assert.That(buffer.TryConsume("jump"), Is.False);
            Assert.That(buffer.HasBuffered("jump"), Is.False);
            Assert.That(buffer.GetRemaining("jump"), Is.Zero);
        });

        var expired2 = buffer.Advance(0.20);
        Assert.Multiple(() =>
        {
            Assert.That(expired2, Is.EqualTo(1));
            Assert.That(buffer.BufferedCount, Is.Zero);
            Assert.That(buffer.HasBuffered("dash"), Is.False);
            Assert.That(buffer.TryConsume("dash"), Is.False);
        });
    }

    /// <summary>Verifies generic InputBuffer clears individual or all actions and rejects invalid durations and deltas.</summary>
    [Test]
    public void InputBuffer_GenericClearAndValidation_Should_HandleEnumKeysAndRejectInvalidInputs()
    {
        var buffer = new InputBuffer<TestAction>();
        buffer.Buffer(TestAction.Jump, 0.2);
        buffer.Buffer(TestAction.Attack, 0.2);

        var clearedJump = buffer.Clear(TestAction.Jump);
        var clearedJumpAgain = buffer.Clear(TestAction.Jump);
        buffer.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(clearedJump, Is.True);
            Assert.That(clearedJumpAgain, Is.False);
            Assert.That(buffer.BufferedCount, Is.Zero);
            Assert.That(buffer.Advance(0.0), Is.Zero);
            Assert.Throws<InvalidOperationException>(() => buffer.Buffer(TestAction.Dash));
            Assert.Throws<ArgumentOutOfRangeException>(() => buffer.Buffer(TestAction.Dash, 0.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => buffer.Buffer(TestAction.Dash, -0.1));
            Assert.Throws<ArgumentOutOfRangeException>(() => buffer.Buffer(TestAction.Dash, double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => buffer.Buffer(TestAction.Dash, double.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => buffer.Advance(-0.01));
            Assert.Throws<ArgumentOutOfRangeException>(() => buffer.Advance(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => buffer.Advance(double.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new InputBuffer(0.0));
        });
    }

    /// <summary>Verifies CoyoteTime grants a grace window upon leaving ground, decays with Advance, and closes on consume.</summary>
    [Test]
    public void CoyoteTime_LeaveGroundAndConsume_Should_OpenDecayAndCloseGraceWindow()
    {
        var coyote = new CoyoteTime(0.15);

        Assert.Multiple(() =>
        {
            Assert.That(coyote.Duration, Is.EqualTo(0.15));
            Assert.That(coyote.IsGrounded, Is.False);
            Assert.That(coyote.RemainingTime, Is.Zero);
            Assert.That(coyote.CanTrigger, Is.False);
        });

        coyote.MarkGrounded();
        coyote.Advance(0.10); // Must not decay while grounded.

        Assert.Multiple(() =>
        {
            Assert.That(coyote.IsGrounded, Is.True);
            Assert.That(coyote.RemainingTime, Is.EqualTo(0.15).Within(1e-9));
            Assert.That(coyote.CanTrigger, Is.True);
        });

        coyote.LeaveGround();
        coyote.Advance(0.05);
        coyote.LeaveGround(); // Leaving ground while already ungrounded must not reset timer.

        Assert.Multiple(() =>
        {
            Assert.That(coyote.IsGrounded, Is.False);
            Assert.That(coyote.RemainingTime, Is.EqualTo(0.10).Within(1e-9));
            Assert.That(coyote.CanTrigger, Is.True);
            Assert.That(coyote.TryConsume(), Is.True);
            Assert.That(coyote.CanTrigger, Is.False);
            Assert.That(coyote.RemainingTime, Is.Zero);
            Assert.That(coyote.TryConsume(), Is.False);
        });

        coyote.MarkGrounded();
        Assert.Multiple(() =>
        {
            Assert.That(coyote.IsGrounded, Is.True);
            Assert.That(coyote.CanTrigger, Is.True);
            Assert.That(coyote.RemainingTime, Is.EqualTo(0.15).Within(1e-9));
        });
    }

    /// <summary>Verifies consuming while grounded prevents LeaveGround from re-opening a coyote window, and validates edge cases.</summary>
    [Test]
    public void CoyoteTime_GroundedConsumeExpiryResetAndValidation_Should_HandleEdgeCases()
    {
        var coyote = new CoyoteTime(0.12, initiallyGrounded: true);
        var groundedJump = coyote.TryConsume();
        coyote.LeaveGround(); // Stepping off floor right after jumping must not grant a second jump.

        Assert.Multiple(() =>
        {
            Assert.That(groundedJump, Is.True);
            Assert.That(coyote.IsGrounded, Is.False);
            Assert.That(coyote.CanTrigger, Is.False);
            Assert.That(coyote.RemainingTime, Is.Zero);
            Assert.That(coyote.TryConsume(), Is.False);
        });

        // Re-ground, walk off, let window expire naturally.
        coyote.MarkGrounded();
        coyote.LeaveGround();
        coyote.Advance(0.12);
        Assert.Multiple(() =>
        {
            Assert.That(coyote.RemainingTime, Is.Zero);
            Assert.That(coyote.CanTrigger, Is.False);
            Assert.That(coyote.TryConsume(), Is.False);
        });

        coyote.MarkGrounded();
        coyote.Reset();
        Assert.Multiple(() =>
        {
            Assert.That(coyote.IsGrounded, Is.False);
            Assert.That(coyote.RemainingTime, Is.Zero);
            Assert.That(coyote.CanTrigger, Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new CoyoteTime(-0.1));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new CoyoteTime(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new CoyoteTime(double.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => coyote.Advance(-0.01));
            Assert.Throws<ArgumentOutOfRangeException>(() => coyote.Advance(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => coyote.Advance(double.PositiveInfinity));
        });
    }

    /// <summary>Verifies InputBuffer and CoyoteTime compose cleanly for responsive jump buffering across ledge transitions.</summary>
    [Test]
    public void InputBufferAndCoyoteTime_CombinedJumpFlow_Should_TriggerOnceWithinOverlapWindow()
    {
        var buffer = new InputBuffer(defaultDurationSeconds: 0.12);
        var coyote = new CoyoteTime(0.10, initiallyGrounded: true);

        // Player steps off ledge, advances 0.04s, presses jump while still inside coyote window.
        coyote.LeaveGround();
        coyote.Advance(0.04);
        buffer.Buffer("jump");

        var jumped = coyote.CanTrigger && buffer.TryConsume("jump") && coyote.TryConsume();

        Assert.Multiple(() =>
        {
            Assert.That(jumped, Is.True);
            Assert.That(buffer.HasBuffered("jump"), Is.False);
            Assert.That(coyote.CanTrigger, Is.False);
        });
    }
}
