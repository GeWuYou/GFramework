// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Threading;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using GFramework.Cqrs.Abstractions.Cqrs;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Cqrs.Benchmarks.Messaging;

/// <summary>Measure per-dispatch pipeline composition and sequential notification fan-out.</summary>
[MemoryDiagnoser]
[BenchmarkCategory("Macro", "Allocation")]
public class DispatchScaleBenchmarks
{
    private ServiceProvider _root = null!;
    private ICqrsRuntime _runtime = null!;
    private readonly Notice _notice = new();

    /// <summary>Number of distinct registrations.</summary>
    [Params(1, 10, 100)]
    public int Subscribers
    {
        get; set;
    }

    /// <summary>Register handler instances to avoid measuring construction on each publish.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        for (var i = 0; i < Subscribers; i++)
            services.AddSingleton<INotificationHandler<Notice>>(new Listener());
        _root = services.BuildServiceProvider();
        _runtime = _root.GetRequiredService<ICqrsRuntime>();
    }

    /// <summary>Assert all registrations were actually called.</summary>
    [Benchmark]
    public async Task Publish()
    {
        _notice.Count = 0;
        await _runtime.PublishAsync(_notice).ConfigureAwait(false);
        if (_notice.Count != Subscribers)
            throw new InvalidOperationException("Incorrect delivery count.");
    }

    /// <summary>Dispose the owning container only after dispatch has completed.</summary>
    [GlobalCleanup]
    public void Cleanup() => _root.Dispose();

    private sealed class Notice : INotification
    {
        /// <summary>Calls observed during the current dispatch, reset before each invocation.</summary>
        internal int Count
        {
            get; set;
        }
    }

    private sealed class Listener : INotificationHandler<Notice>
    {
        /// <inheritdoc />
        public ValueTask Handle(Notice notification, CancellationToken cancellationToken)
        {
            notification.Count++;
            return ValueTask.CompletedTask;
        }
    }
}
