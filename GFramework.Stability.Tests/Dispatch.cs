// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;
using GFramework.Cqrs;
using GFramework.Cqrs.Abstractions.Cqrs;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Stability.Tests;

/// <summary>Check resource release on completion, early exit, cancellation and handler failure.</summary>
internal sealed class Dispatch : IDisposable
{
    private readonly ServiceProvider _provider;

    internal long ScopesCreated
    {
        get; private set;
    }
    internal long ScopesReleased
    {
        get; private set;
    }

    internal Dispatch()
    {
        var services = new ServiceCollection();
        services.AddScopedCqrsRuntime();
        services.AddScoped<State>();
        services.AddScoped<IStreamRequestHandler<Read, int>, Reader>();
        _provider = services.BuildServiceProvider(validateScopes: true);
    }

    internal async Task RunAsync()
    {
        for (var mode = 0; mode < 4; mode++)
        {
            var scope = _provider.CreateAsyncScope();
            ScopesCreated++;
            var state = scope.ServiceProvider.GetRequiredService<State>();
            await using (scope.ConfigureAwait(false))
            {
                var runtime = scope.ServiceProvider.GetRequiredService<ICqrsRuntime>();
                using var cancellation = new CancellationTokenSource();
                var received = 0;
                var interrupted = false;
                try
                {
                    await foreach (var item in runtime.CreateStream(new Read(mode), cancellation.Token).ConfigureAwait(false))
                    {
                        Scenarios.Require(item == ++received, "Stream order");
                        if (mode == 1)
                            break;
                        if (mode == 2)
                            await cancellation.CancelAsync().ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException) when (mode == 2 && cancellation.IsCancellationRequested)
                {
                    interrupted = true;
                }
                catch (ArithmeticException) when (mode == 3)
                {
                    interrupted = true;
                }
                Scenarios.Require(received == (mode == 0 ? 2 : 1) && interrupted == (mode >= 2) &&
                    state.Releases == 1 && state.Disposals == 0, "Stream cleanup");
            }
            Scenarios.Require(state.Disposals == 1, "Scope cleanup");
            ScopesReleased++;
        }
    }

    /// <inheritdoc />
    public void Dispose() => _provider.Dispose();

    private sealed record Read(int Mode) : IStreamRequest<int>;

    private sealed class State : IDisposable
    {
        internal int Releases
        {
            get; set;
        }
        internal int Disposals
        {
            get; private set;
        }
        /// <inheritdoc />
        public void Dispose() => Disposals++;
    }

    private sealed class Reader(State state) : IStreamRequestHandler<Read, int>
    {
        /// <inheritdoc />
        public async IAsyncEnumerable<int> Handle(Read request, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            try
            {
                yield return 1;
                await Task.Yield();
                cancellationToken.ThrowIfCancellationRequested();
                if (request.Mode == 3)
                    throw new ArithmeticException();
                yield return 2;
            }
            finally
            {
                state.Releases++;
            }
        }
    }
}
