// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Threading;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using GFramework.Cqrs.Abstractions.Cqrs;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Cqrs.Benchmarks.Messaging;

/// <summary>Validate pipeline depth while dispatching against an explicitly owned scope.</summary>
[MemoryDiagnoser]
[BenchmarkCategory("Macro", "Allocation")]
public class RequestDepthBenchmarks
{
    private ServiceProvider _provider = null!;
    private IServiceScope _scope = null!;
    private ICqrsRuntime _runtime = null!;
    private readonly Probe _message = new();

    /// <summary>Number of nested behaviors before the handler.</summary>
    [Params(0, 1, 5, 10)]
    public int Depth
    {
        get; set;
    }

    /// <summary>Use explicit registrations so each instance represents a real layer.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var services = new ServiceCollection();
        services.AddScopedCqrsRuntime();
        services.AddCqrsRequestHandler<Probe, int, Handler>(ServiceLifetime.Scoped);
        for (var i = 0; i < Depth; i++)
            services.AddSingleton<IPipelineBehavior<Probe, int>>(new Layer());
        _provider = services.BuildServiceProvider();
        _scope = _provider.CreateScope();
        _runtime = _scope.ServiceProvider.GetRequiredService<ICqrsRuntime>();
    }

    /// <summary>Reject paths that accidentally skipped layers.</summary>
    [Benchmark]
    public async ValueTask Send()
    {
        _message.Count = 0;
        if (await _runtime.SendAsync(_message).ConfigureAwait(false) != Depth)
            throw new InvalidOperationException("Unexpected pipeline depth.");
    }

    /// <summary>Release the scoped dispatcher before the root provider.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _scope.Dispose();
        _provider.Dispose();
    }

    private sealed class Probe : IRequest<int>
    {
        /// <summary>Calls observed during the current dispatch, reset before each invocation.</summary>
        internal int Count
        {
            get; set;
        }
    }

    private sealed class Handler : IRequestHandler<Probe, int>
    {
        /// <inheritdoc />
        public ValueTask<int> Handle(Probe request, CancellationToken cancellationToken) => new(request.Count);
    }

    private sealed class Layer : IPipelineBehavior<Probe, int>
    {
        /// <inheritdoc />
        public ValueTask<int> Handle(Probe message, MessageHandlerDelegate<Probe, int> next,
            CancellationToken cancellationToken)
        {
            message.Count++;
            return next(message, cancellationToken);
        }
    }
}
