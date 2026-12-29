// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Timing;

/// <summary>
///     Tracks a grace ("coyote time") window immediately after leaving a grounded or valid state, allowing an action
///     such as a jump to trigger cleanly just after stepping off a ledge while preventing double triggers.
/// </summary>
/// <remarks>
///     Calling <see cref="LeaveGround" /> while already ungrounded does not reset <see cref="RemainingTime" />.
///     Calling <see cref="TryConsume" /> closes the trigger/grace window until <see cref="MarkGrounded" /> is called
///     again (even if <see cref="LeaveGround" /> occurs on a subsequent tick after consuming while grounded).
/// </remarks>
public sealed class CoyoteTime
{
    private bool _isGrounded;
    private bool _consumed;
    private double _remainingTime;

    /// <summary>Initializes a new <see cref="CoyoteTime" /> tracker with the specified grace window duration.</summary>
    /// <param name="duration">Grace window length in seconds after leaving ground (must be finite and non-negative).</param>
    /// <param name="initiallyGrounded">Whether the actor begins grounded; defaults to <see langword="false" />.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="duration" /> is negative, <see cref="double.NaN" />, or infinite.
    /// </exception>
    public CoyoteTime(double duration, bool initiallyGrounded = false)
    {
        if (!double.IsFinite(duration) || duration < 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), duration, "Duration must be finite and non-negative.");
        }

        Duration = duration;
        if (initiallyGrounded)
        {
            MarkGrounded();
        }
    }

    /// <summary>Gets the configured grace window duration in seconds.</summary>
    public double Duration
    {
        get;
    }

    /// <summary>Gets a value indicating whether the actor is currently grounded.</summary>
    public bool IsGrounded => _isGrounded;

    /// <summary>
    ///     Gets the remaining grace time in seconds (<see cref="Duration" /> while grounded and unconsumed, decaying to
    ///     <c>0</c> after leaving ground or immediately upon consumption).
    /// </summary>
    public double RemainingTime => _remainingTime;

    /// <summary>
    ///     Gets a value indicating whether the action can currently trigger (either grounded and unconsumed, or within
    ///     an active unconsumed grace window).
    /// </summary>
    public bool CanTrigger => !_consumed && (_isGrounded || _remainingTime > 0.0);

    /// <summary>Marks the actor as grounded, re-arming the trigger state and refilling <see cref="RemainingTime" />.</summary>
    public void MarkGrounded()
    {
        _isGrounded = true;
        _consumed = false;
        _remainingTime = Duration;
    }

    /// <summary>
    ///     Marks the actor as having left the ground. Transitioning from grounded to ungrounded starts the grace window
    ///     unless the grounded cycle was already consumed; calling this while already ungrounded has no effect.
    /// </summary>
    public void LeaveGround()
    {
        if (!_isGrounded)
        {
            return;
        }

        _isGrounded = false;
        _remainingTime = _consumed ? 0.0 : Duration;
    }

    /// <summary>Advances the grace window timer by <paramref name="deltaSeconds" /> when ungrounded.</summary>
    /// <param name="deltaSeconds">Non-negative, finite elapsed time in seconds.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="deltaSeconds" /> is negative, <see cref="double.NaN" />, or infinite.
    /// </exception>
    public void Advance(double deltaSeconds)
    {
        if (!double.IsFinite(deltaSeconds) || deltaSeconds < 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(deltaSeconds),
                deltaSeconds,
                "Delta seconds must be finite and non-negative.");
        }

        if (_isGrounded || _remainingTime <= 0.0 || deltaSeconds == 0.0)
        {
            return;
        }

        _remainingTime = Math.Max(0.0, _remainingTime - deltaSeconds);
    }

    /// <summary>
    ///     Attempts to consume the grounded or coyote grace window. On success, closes the window until
    ///     <see cref="MarkGrounded" /> is called again.
    /// </summary>
    /// <returns><see langword="true" /> if <see cref="CanTrigger" /> was <see langword="true" /> and has been consumed; otherwise <see langword="false" />.</returns>
    public bool TryConsume()
    {
        if (!CanTrigger)
        {
            return false;
        }

        _consumed = true;
        _remainingTime = 0.0;
        return true;
    }

    /// <summary>Resets all state to ungrounded with zero remaining grace time.</summary>
    public void Reset()
    {
        _isGrounded = false;
        _consumed = false;
        _remainingTime = 0.0;
    }
}
