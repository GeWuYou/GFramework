// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Cqrs.Abstractions.Cqrs;

/// <summary>Extends <see cref="ICqrsRuntime" /> with statically typed dispatch overloads that avoid runtime type discovery.</summary>
/// <remarks>
///     Callers that know the concrete request type at compile time can invoke these overloads to bypass
///     polymorphic dispatch lookups while preserving the same lifetime and pipeline semantics as <see cref="ICqrsRuntime" />.
/// </remarks>
public interface ICqrsTypedRuntime : ICqrsRuntime
{
    /// <summary>Resolves and invokes one request handler using the statically known request type.</summary>
    /// <typeparam name="TRequest">The concrete request type.</typeparam>
    /// <typeparam name="TResponse">The response type.</typeparam>
    /// <param name="request">The request instance.</param>
    /// <param name="cancellationToken">The operation lifetime.</param>
    /// <returns>The handler response.</returns>
    ValueTask<TResponse> SendAsync<TRequest, TResponse>(
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : IRequest<TResponse>;

    /// <summary>Creates a response stream using the statically known stream request type.</summary>
    /// <typeparam name="TRequest">The concrete stream request type.</typeparam>
    /// <typeparam name="TResponse">The element type.</typeparam>
    /// <param name="request">The stream request instance.</param>
    /// <param name="cancellationToken">The enumeration lifetime.</param>
    /// <returns>The response sequence.</returns>
    IAsyncEnumerable<TResponse> CreateStream<TRequest, TResponse>(
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : IStreamRequest<TResponse>;
}
