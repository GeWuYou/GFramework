// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using GFramework.Cqrs.Abstractions.Cqrs;

namespace GFramework.Cqrs.Benchmarks.Messaging;

/// <summary>
///     Mirrors the generated monomorphized stream path over <see cref="ICqrsDirectDispatchRuntime" />.
/// </summary>
/// <typeparam name="TRequest">The concrete sealed stream request type.</typeparam>
/// <typeparam name="TResponse">The response element type.</typeparam>
/// <param name="runtime">The configured CQRS runtime.</param>
internal sealed class DirectStreamMediatorBenchHelper<TRequest, TResponse>(ICqrsRuntime runtime)
    where TRequest : class, IStreamRequest<TResponse>
{
    private readonly ICqrsRuntime _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
    private readonly ICqrsTypedRuntime? _typedRuntime = runtime as ICqrsTypedRuntime;
    private readonly ICqrsDirectDispatchRuntime? _direct = runtime as ICqrsDirectDispatchRuntime;
    private Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>>? _cachedInvoker;

    /// <summary>
    ///     Creates a response stream through the cached direct delegate fast path when available.
    /// </summary>
    /// <param name="request">The concrete stream request instance.</param>
    /// <param name="cancellationToken">The enumeration cancellation token.</param>
    /// <returns>The response sequence.</returns>
    public IAsyncEnumerable<TResponse> CreateStream(TRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var direct = _direct;
        if (direct is not null && !direct.IsDisposed)
        {
            var invoker = _cachedInvoker;
            if (invoker is not null)
                return invoker(request, cancellationToken);

            if (direct.TryGetDirectStreamDelegate<TRequest, TResponse>(out invoker) && invoker is not null && !direct.IsDisposed)
            {
                Volatile.Write(ref _cachedInvoker, invoker);
                return invoker(request, cancellationToken);
            }
        }

        return _typedRuntime is not null
            ? _typedRuntime.CreateStream<TRequest, TResponse>(request, cancellationToken)
            : _runtime.CreateStream(request, cancellationToken);
    }
}
