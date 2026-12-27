// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.State;

/// <summary>
///     Defines a synchronous state that accepts a strongly typed payload when entered.
/// </summary>
/// <typeparam name="TPayload">The payload type accepted during state entry.</typeparam>
public interface IPayloadState<in TPayload> : IState
{
    /// <summary>
    ///     Called when the state becomes active with a strongly typed transition payload.
    /// </summary>
    /// <param name="from">The previous active state, or <see langword="null" /> for an initial entry.</param>
    /// <param name="payload">The payload supplied for this transition.</param>
    void OnEnter(IState? from, TPayload payload);
}
