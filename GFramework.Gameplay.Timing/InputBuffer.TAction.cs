// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Timing;

/// <summary>
///     Deterministic, zero-steady-state-allocation action input buffer that retains recent action presses for a
///     configurable expiration window until consumed or expired.
/// </summary>
/// <typeparam name="TAction">Action key type (for example, a <see cref="string" /> or enum).</typeparam>
/// <remarks>
///     This type has no internal locks; drive it from the owning simulation thread. Steady-state
///     <see cref="Advance" /> and <see cref="TryConsume" /> reuse internal storage without managed heap allocations.
/// </remarks>
public sealed class InputBuffer<TAction>
    where TAction : notnull
{
    private readonly Dictionary<TAction, int> _indexByAction;
    private readonly List<BufferedEntry> _entries = [];

    [StructLayout(LayoutKind.Auto)]
    private struct BufferedEntry
    {
        /// <summary>Gets or sets the buffered action key.</summary>
        public TAction Action;

        /// <summary>Gets or sets the remaining expiration time in seconds.</summary>
        public double Remaining;
    }

    /// <summary>Initializes an empty <see cref="InputBuffer{TAction}" /> without a default buffer window.</summary>
    /// <param name="comparer">Optional action key comparer; defaults to <see cref="EqualityComparer{T}.Default" />.</param>
    public InputBuffer(IEqualityComparer<TAction>? comparer = null)
    {
        _indexByAction = new Dictionary<TAction, int>(comparer);
        DefaultDurationSeconds = 0.0;
    }

    /// <summary>Initializes an empty <see cref="InputBuffer{TAction}" /> with a positive default expiration window.</summary>
    /// <param name="defaultDurationSeconds">Default buffer duration in seconds (must be finite and positive).</param>
    /// <param name="comparer">Optional action key comparer; defaults to <see cref="EqualityComparer{T}.Default" />.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="defaultDurationSeconds" /> is not finite or is less than or equal to <c>0</c>.
    /// </exception>
    public InputBuffer(double defaultDurationSeconds, IEqualityComparer<TAction>? comparer = null)
    {
        ValidatePositiveFinite(defaultDurationSeconds, nameof(defaultDurationSeconds));
        _indexByAction = new Dictionary<TAction, int>(comparer);
        DefaultDurationSeconds = defaultDurationSeconds;
    }

    /// <summary>Gets the number of actions currently buffered and unexpired.</summary>
    public int BufferedCount => _entries.Count;

    /// <summary>Gets the configured default buffer duration in seconds, or <c>0</c> if none was specified.</summary>
    public double DefaultDurationSeconds
    {
        get;
    }

    /// <summary>
    ///     Buffers <paramref name="action" /> for <paramref name="durationSeconds" /> seconds. If the action is
    ///     already buffered with a longer remaining window, the longer remaining window is preserved.
    /// </summary>
    /// <param name="action">The action identifier to buffer.</param>
    /// <param name="durationSeconds">The positive, finite expiration window in seconds.</param>
    /// <exception cref="ArgumentNullException"><paramref name="action" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="durationSeconds" /> is not finite or is less than or equal to <c>0</c>.
    /// </exception>
    public void Buffer(TAction action, double durationSeconds)
    {
        ArgumentNullException.ThrowIfNull(action);
        ValidatePositiveFinite(durationSeconds, nameof(durationSeconds));

        if (_indexByAction.TryGetValue(action, out var idx))
        {
            var entry = _entries[idx];
            if (durationSeconds > entry.Remaining)
            {
                entry.Remaining = durationSeconds;
                _entries[idx] = entry;
            }

            return;
        }

        _indexByAction[action] = _entries.Count;
        _entries.Add(new BufferedEntry { Action = action, Remaining = durationSeconds });
    }

    /// <summary>Buffers <paramref name="action" /> using <see cref="DefaultDurationSeconds" />.</summary>
    /// <param name="action">The action identifier to buffer.</param>
    /// <exception cref="ArgumentNullException"><paramref name="action" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">No positive <see cref="DefaultDurationSeconds" /> was configured.</exception>
    public void Buffer(TAction action)
    {
        if (DefaultDurationSeconds <= 0.0)
        {
            throw new InvalidOperationException(
                "A positive default buffer duration must be configured to call Buffer(action) without an explicit duration.");
        }

        Buffer(action, DefaultDurationSeconds);
    }

    /// <summary>Attempts to consume a currently buffered press of <paramref name="action" />.</summary>
    /// <param name="action">The action identifier to consume.</param>
    /// <returns>
    ///     <see langword="true" /> if <paramref name="action" /> was buffered and has now been consumed;
    ///     otherwise <see langword="false" />.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="action" /> is <see langword="null" />.</exception>
    public bool TryConsume(TAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (!_indexByAction.TryGetValue(action, out var idx))
        {
            return false;
        }

        RemoveAtSwapBack(idx);
        return true;
    }

    /// <summary>Determines whether <paramref name="action" /> currently has an unexpired buffered press.</summary>
    /// <param name="action">The action identifier to query.</param>
    /// <returns><see langword="true" /> if buffered; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action" /> is <see langword="null" />.</exception>
    public bool HasBuffered(TAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        return _indexByAction.ContainsKey(action);
    }

    /// <summary>Gets the remaining expiration time in seconds for <paramref name="action" />, or <c>0</c> if not buffered.</summary>
    /// <param name="action">The action identifier to query.</param>
    /// <returns>Remaining buffer time in seconds.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action" /> is <see langword="null" />.</exception>
    public double GetRemaining(TAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        return _indexByAction.TryGetValue(action, out var idx) ? _entries[idx].Remaining : 0.0;
    }

    /// <summary>Advances all buffered timers by <paramref name="deltaSeconds" /> and removes expired entries.</summary>
    /// <param name="deltaSeconds">Non-negative, finite elapsed time in seconds.</param>
    /// <returns>The number of buffered actions that expired during this step.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="deltaSeconds" /> is negative, <see cref="double.NaN" />, or infinite.
    /// </exception>
    public int Advance(double deltaSeconds)
    {
        ValidateNonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
        if (deltaSeconds == 0.0 || _entries.Count == 0)
        {
            return 0;
        }

        var expiredCount = 0;
        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            var entry = _entries[i];
            entry.Remaining -= deltaSeconds;
            if (entry.Remaining <= 0.0)
            {
                RemoveAtSwapBack(i);
                expiredCount++;
            }
            else
            {
                _entries[i] = entry;
            }
        }

        return expiredCount;
    }

    /// <summary>Clears the buffered state for <paramref name="action" /> without consuming it.</summary>
    /// <param name="action">The action identifier to clear.</param>
    /// <returns><see langword="true" /> if the action was buffered and removed; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action" /> is <see langword="null" />.</exception>
    public bool Clear(TAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (!_indexByAction.TryGetValue(action, out var idx))
        {
            return false;
        }

        RemoveAtSwapBack(idx);
        return true;
    }

    /// <summary>Clears all currently buffered actions.</summary>
    public void Clear()
    {
        _entries.Clear();
        _indexByAction.Clear();
    }

    private void RemoveAtSwapBack(int index)
    {
        var removedAction = _entries[index].Action;
        var lastIndex = _entries.Count - 1;
        if (index != lastIndex)
        {
            var moved = _entries[lastIndex];
            _entries[index] = moved;
            _indexByAction[moved.Action] = index;
        }

        _entries.RemoveAt(lastIndex);
        _indexByAction.Remove(removedAction);
    }

    private static void ValidatePositiveFinite(double value, string paramName)
    {
        if (!double.IsFinite(value) || value <= 0.0)
        {
            throw new ArgumentOutOfRangeException(paramName, value, "Duration must be finite and positive.");
        }
    }

    private static void ValidateNonNegativeFinite(double value, string paramName)
    {
        if (!double.IsFinite(value) || value < 0.0)
        {
            throw new ArgumentOutOfRangeException(paramName, value, "Delta seconds must be finite and non-negative.");
        }
    }
}
