// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using GFramework.Cqrs.Abstractions.Cqrs;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Cqrs.Benchmarks.Messaging;

/// <summary>Measure cancellation including disposal of the active iterator.</summary>
[MemoryDiagnoser]
[BenchmarkCategory("Macro", "Allocation")]
public class StreamCancellationBenchmarks
{
    private ServiceProvider _provider = null!;
    private ICqrsRuntime _runtime = null!;

    /// <summary>Create a single dispatcher for steady-state calls.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddCqrsStreamRequestHandler<Read, int, Reader>(ServiceLifetime.Singleton);
        _provider = services.BuildServiceProvider();
        _runtime = _provider.GetRequiredService<ICqrsRuntime>();
    }

    /// <summary>Cancel only after the first item has reached the consumer.</summary>
    [Benchmark]
    public async Task CancelAfterFirst()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new Read();
        try
        {
            await foreach (var _ in _runtime.CreateStream(request, cancellation.Token).ConfigureAwait(false))
                await cancellation.CancelAsync().ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested && request.Released)
        {
            return;
        }
        throw new InvalidOperationException("Stream was not cancelled and disposed.");
    }

    /// <summary>Release the provider after the last enumeration.</summary>
    [GlobalCleanup]
    public void Cleanup() => _provider.Dispose();

    private sealed class Read : IStreamRequest<int>
    {
        /// <summary>Set by the iterator finally block before cancellation reaches the consumer.</summary>
        internal bool Released
        {
            get; set;
        }
    }

    private sealed class Reader : IStreamRequestHandler<Read, int>
    {
        /// <inheritdoc />
        public async IAsyncEnumerable<int> Handle(Read request, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            try
            {
                yield return 1;
                await Task.CompletedTask.ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
            }
            finally
            {
                request.Released = true;
            }
        }
    }
}
