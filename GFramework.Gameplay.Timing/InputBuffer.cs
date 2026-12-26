// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Core.Time;

/// <summary>
///     String-keyed convenience <see cref="InputBuffer{TAction}" /> defaulting to <see cref="StringComparer.Ordinal" />.
/// </summary>
public sealed class InputBuffer : InputBuffer<string>
{
    /// <summary>Initializes an empty <see cref="InputBuffer" /> without a default expiration window.</summary>
    /// <param name="comparer">Optional action key comparer; defaults to <see cref="StringComparer.Ordinal" />.</param>
    public InputBuffer(IEqualityComparer<string>? comparer = null)
        : base(comparer ?? StringComparer.Ordinal)
    {
    }

    /// <summary>Initializes an empty <see cref="InputBuffer" /> with a positive default expiration window.</summary>
    /// <param name="defaultDurationSeconds">Default buffer duration in seconds (must be finite and positive).</param>
    /// <param name="comparer">Optional action key comparer; defaults to <see cref="StringComparer.Ordinal" />.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="defaultDurationSeconds" /> is not finite or is less than or equal to <c>0</c>.
    /// </exception>
    public InputBuffer(double defaultDurationSeconds, IEqualityComparer<string>? comparer = null)
        : base(defaultDurationSeconds, comparer ?? StringComparer.Ordinal)
    {
    }
}
