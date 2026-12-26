// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using System.Threading.Tasks;

namespace GFramework.Core.Abstractions.State;

/// <summary>
///     Defines an asynchronous state that accepts a strongly typed payload when entered.
/// </summary>
/// <typeparam name="TPayload">The payload type accepted during state entry.</typeparam>
public interface IAsyncPayloadState<in TPayload> : IState
{
    /// <summary>
    ///     Asynchronously called when the state becomes active with a strongly typed transition payload.
    /// </summary>
    /// <param name="from">The previous active state, or <see langword="null" /> for an initial entry.</param>
    /// <param name="payload">The payload supplied for this transition.</param>
    /// <param name="cancellationToken">Cancels resource acquisition during state entry.</param>
    /// <returns>A task representing entry completion.</returns>
    Task OnEnterAsync(IState? from, TPayload payload, CancellationToken cancellationToken = default);
}
