// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Cqrs.Abstractions.Cqrs;

/// <summary>Provides statically typed dispatch extensions for <see cref="ICqrsRuntime" />.</summary>
public static class CqrsRuntimeExtensions
{
    /// <summary>
    ///     Dispatches a statically typed request through <see cref="ICqrsTypedRuntime" /> when implemented by
    ///     <paramref name="runtime" />, falling back to <see cref="ICqrsRuntime.SendAsync{TResponse}(IRequest{TResponse}, CancellationToken)" /> otherwise.
    /// </summary>
    /// <typeparam name="TRequest">The concrete request type.</typeparam>
    /// <typeparam name="TResponse">The response type.</typeparam>
    /// <param name="runtime">The target CQRS runtime.</param>
    /// <param name="request">The request instance.</param>
    /// <param name="cancellationToken">The operation lifetime.</param>
    /// <returns>The handler response.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="runtime" /> is <see langword="null" />.</exception>
    public static ValueTask<TResponse> SendAsync<TRequest, TResponse>(
        this ICqrsRuntime runtime,
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : IRequest<TResponse>
    {
        if (runtime is null)
            throw new ArgumentNullException(nameof(runtime));

        if (runtime is ICqrsTypedRuntime typedRuntime)
            return typedRuntime.SendAsync<TRequest, TResponse>(request, cancellationToken);

        return runtime.SendAsync<TResponse>(request, cancellationToken);
    }

    /// <summary>
    ///     Creates a response stream for a statically typed request through <see cref="ICqrsTypedRuntime" /> when implemented by
    ///     <paramref name="runtime" />, falling back to <see cref="ICqrsRuntime.CreateStream{TResponse}(IStreamRequest{TResponse}, CancellationToken)" /> otherwise.
    /// </summary>
    /// <typeparam name="TRequest">The concrete stream request type.</typeparam>
    /// <typeparam name="TResponse">The element type.</typeparam>
    /// <param name="runtime">The target CQRS runtime.</param>
    /// <param name="request">The stream request instance.</param>
    /// <param name="cancellationToken">The enumeration lifetime.</param>
    /// <returns>The response sequence.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="runtime" /> is <see langword="null" />.</exception>
    public static IAsyncEnumerable<TResponse> CreateStream<TRequest, TResponse>(
        this ICqrsRuntime runtime,
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : IStreamRequest<TResponse>
    {
        if (runtime is null)
            throw new ArgumentNullException(nameof(runtime));

        if (runtime is ICqrsTypedRuntime typedRuntime)
            return typedRuntime.CreateStream<TRequest, TResponse>(request, cancellationToken);

        return runtime.CreateStream<TResponse>(request, cancellationToken);
    }
}
