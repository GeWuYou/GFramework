// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Timing;

/// <summary>
///     String-keyed convenience wrapper over <see cref="InputBuffer{TAction}" /> defaulting to
///     <see cref="StringComparer.Ordinal" />.
/// </summary>
public sealed class InputBuffer
{
    private readonly InputBuffer<string> _inner;

    /// <summary>Initializes an empty <see cref="InputBuffer" /> without a default expiration window.</summary>
    /// <param name="comparer">Optional action key comparer; defaults to <see cref="StringComparer.Ordinal" />.</param>
    public InputBuffer(IEqualityComparer<string>? comparer = null)
    {
        _inner = new InputBuffer<string>(comparer ?? StringComparer.Ordinal);
    }

    /// <summary>Initializes an empty <see cref="InputBuffer" /> with a positive default expiration window.</summary>
    /// <param name="defaultDurationSeconds">Default buffer duration in seconds (must be finite and positive).</param>
    /// <param name="comparer">Optional action key comparer; defaults to <see cref="StringComparer.Ordinal" />.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="defaultDurationSeconds" /> is not finite or is less than or equal to <c>0</c>.
    /// </exception>
    public InputBuffer(double defaultDurationSeconds, IEqualityComparer<string>? comparer = null)
    {
        _inner = new InputBuffer<string>(defaultDurationSeconds, comparer ?? StringComparer.Ordinal);
    }

    /// <summary>Gets the number of actions currently buffered and unexpired.</summary>
    public int BufferedCount => _inner.BufferedCount;

    /// <summary>Gets the configured default buffer duration in seconds, or <c>0</c> if none was specified.</summary>
    public double DefaultDurationSeconds => _inner.DefaultDurationSeconds;

    /// <inheritdoc cref="InputBuffer{TAction}.Buffer(TAction, double)" />
    public void Buffer(string action, double durationSeconds) => _inner.Buffer(action, durationSeconds);

    /// <inheritdoc cref="InputBuffer{TAction}.Buffer(TAction)" />
    public void Buffer(string action) => _inner.Buffer(action);

    /// <inheritdoc cref="InputBuffer{TAction}.TryConsume(TAction)" />
    public bool TryConsume(string action) => _inner.TryConsume(action);

    /// <inheritdoc cref="InputBuffer{TAction}.HasBuffered(TAction)" />
    public bool HasBuffered(string action) => _inner.HasBuffered(action);

    /// <inheritdoc cref="InputBuffer{TAction}.GetRemaining(TAction)" />
    public double GetRemaining(string action) => _inner.GetRemaining(action);

    /// <inheritdoc cref="InputBuffer{TAction}.Advance(double)" />
    public int Advance(double deltaSeconds) => _inner.Advance(deltaSeconds);

    /// <inheritdoc cref="InputBuffer{TAction}.Clear(TAction)" />
    public bool Clear(string action) => _inner.Clear(action);

    /// <inheritdoc cref="InputBuffer{TAction}.Clear()" />
    public void Clear() => _inner.Clear();
}
