// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Cqrs.Abstractions.Cqrs;

namespace GFramework.Cqrs.Benchmarks.Messaging;

/// <summary>
///     Mirrors the monomorphized request path emitted by <c>CqrsHandlerRegistryGenerator</c> over
///     <see cref="ICqrsDirectDispatchRuntime" /> without attaching the source generator analyzer to the
///     benchmark project (which already declares explicit <c>CqrsHandlerRegistryAttribute</c> entries).
/// </summary>
/// <typeparam name="TRequest">The concrete sealed request type.</typeparam>
/// <typeparam name="TResponse">The response type.</typeparam>
/// <param name="runtime">The configured CQRS runtime.</param>
internal sealed class DirectRequestMediatorBenchHelper<TRequest, TResponse>(ICqrsRuntime runtime)
    where TRequest : class, IRequest<TResponse>
{
    private readonly ICqrsRuntime _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
    private readonly ICqrsTypedRuntime? _typedRuntime = runtime as ICqrsTypedRuntime;
    private readonly ICqrsDirectDispatchRuntime? _direct = runtime as ICqrsDirectDispatchRuntime;
    private Func<TRequest, CancellationToken, ValueTask<TResponse>>? _cachedInvoker;

    /// <summary>
    ///     Dispatches a concrete request through the cached direct delegate fast path when available.
    /// </summary>
    /// <param name="request">The concrete request instance.</param>
    /// <param name="cancellationToken">The operation cancellation token.</param>
    /// <returns>The request response.</returns>
    public ValueTask<TResponse> SendAsync(TRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var direct = _direct;
        if (direct is not null && !direct.IsDisposed)
        {
            var invoker = _cachedInvoker;
            if (invoker is not null)
            {
                return InvokeCached(invoker, request, cancellationToken);
            }

            try
            {
                if (direct.TryGetDirectRequestDelegate<TRequest, TResponse>(out invoker) && invoker is not null && !direct.IsDisposed)
                {
                    Volatile.Write(ref _cachedInvoker, invoker);
                    return invoker(request, cancellationToken);
                }
            }
            catch (OperationCanceledException exception)
            {
                return ValueTask.FromCanceled<TResponse>(DirectCqrsMediatorBenchSupport.ResolveCanceledToken(exception, cancellationToken));
            }
            catch (Exception exception)
            {
                return ValueTask.FromException<TResponse>(exception);
            }
        }

        return _typedRuntime is not null
            ? _typedRuntime.SendAsync<TRequest, TResponse>(request, cancellationToken)
            : _runtime.SendAsync<TResponse>(request, cancellationToken);
    }

    private static ValueTask<TResponse> InvokeCached(
        Func<TRequest, CancellationToken, ValueTask<TResponse>> invoker,
        TRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return invoker(request, cancellationToken);
        }
        catch (OperationCanceledException exception)
        {
            return ValueTask.FromCanceled<TResponse>(DirectCqrsMediatorBenchSupport.ResolveCanceledToken(exception, cancellationToken));
        }
        catch (Exception exception)
        {
            return ValueTask.FromException<TResponse>(exception);
        }
    }
}
