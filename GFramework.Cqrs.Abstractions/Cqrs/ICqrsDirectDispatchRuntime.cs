// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.ComponentModel;

namespace GFramework.Cqrs.Abstractions.Cqrs;

/// <summary>
///     Extends <see cref="ICqrsTypedRuntime" /> with low-level direct dispatch cache probes intended for
///     source-generated concrete mediators.
/// </summary>
/// <remarks>
///     Implementations may expose cached handler references or pre-wired delegates only when lifetime,
///     disposal, custom invoker, and collectible-assembly unload safety invariants remain intact.
///     Callers must check <see cref="IsDisposed" /> before reusing any cached reference and fall back to
///     <see cref="ICqrsTypedRuntime" /> or <see cref="ICqrsRuntime" /> whenever a probe returns <see langword="false" />.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface ICqrsDirectDispatchRuntime : ICqrsTypedRuntime
{
    /// <summary>
    ///     Gets a value indicating whether the runtime instance has been disposed and cached references must no longer be used.
    /// </summary>
    bool IsDisposed
    {
        get;
    }

    /// <summary>
    ///     Attempts to obtain a cached, lifetime-safe, pre-wired request delegate for the exact concrete request type.
    /// </summary>
    /// <typeparam name="TRequest">The concrete request type.</typeparam>
    /// <typeparam name="TResponse">The response type.</typeparam>
    /// <param name="invoker">
    ///     Receives the pre-wired request delegate when caching is permitted and the handler is registered;
    ///     otherwise <see langword="null" />.
    /// </param>
    /// <returns><see langword="true" /> if a cacheable direct delegate was obtained; otherwise <see langword="false" />.</returns>
    bool TryGetDirectRequestDelegate<TRequest, TResponse>(
        out Func<TRequest, CancellationToken, ValueTask<TResponse>>? invoker)
        where TRequest : IRequest<TResponse>;

    /// <summary>
    ///     Attempts to obtain a cached notification handler snapshot and its built-in dispatch mode for direct execution.
    /// </summary>
    /// <typeparam name="TNotification">The concrete notification type.</typeparam>
    /// <param name="handlers">
    ///     Receives the cached non-null handler array when caching is permitted, no custom notification invoker is registered,
    ///     and the configured publisher uses a supported built-in strategy; otherwise <see langword="null" />.
    ///     Callers MUST NOT mutate the returned array because it is shared across concurrent dispatches.
    /// </param>
    /// <param name="mode">
    ///     Receives the built-in dispatch mode corresponding to <paramref name="handlers" />, or
    ///     <see cref="CqrsDirectNotificationMode.None" /> when direct dispatch is unavailable.
    /// </param>
    /// <returns><see langword="true" /> if direct notification dispatch may be used; otherwise <see langword="false" />.</returns>
    bool TryGetDirectNotificationHandlers<TNotification>(
        out INotificationHandler<TNotification>[]? handlers,
        out CqrsDirectNotificationMode mode)
        where TNotification : INotification;

    /// <summary>
    ///     Attempts to obtain a cached, lifetime-safe, pre-wired stream delegate for the exact concrete stream request type.
    /// </summary>
    /// <typeparam name="TRequest">The concrete stream request type.</typeparam>
    /// <typeparam name="TResponse">The response element type.</typeparam>
    /// <param name="invoker">
    ///     Receives the pre-wired stream delegate when caching is permitted and the handler is registered;
    ///     otherwise <see langword="null" />.
    /// </param>
    /// <returns><see langword="true" /> if a cacheable direct delegate was obtained; otherwise <see langword="false" />.</returns>
    bool TryGetDirectStreamDelegate<TRequest, TResponse>(
        out Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>>? invoker)
        where TRequest : IStreamRequest<TResponse>;
}
