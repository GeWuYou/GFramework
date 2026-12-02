// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Architectures;
using Microsoft.Extensions.DependencyInjection;

namespace MinimalApp;

/// <summary>Runs the lifecycle using only the Core package and its dependencies.</summary>
internal static class CoreOnlyLifecycle
{
    /// <summary>Starts the architecture, runs one operation and joins business stop and disposal.</summary>
    internal static async Task RunAsync()
    {
        var app = new ConsoleArchitecture();
        await app.InitializeAsync().ConfigureAwait(false);
        try
        {
            Console.WriteLine("Application work");
        }
        finally
        {
            await app.DestroyAsync().ConfigureAwait(false);
        }
    }

    /// <summary>Composition root for the console host.</summary>
    private sealed class ConsoleArchitecture : Architecture
    {
        /// <inheritdoc />
        protected override void ConfigureServices(IServiceCollection services)
        {
            services.AddComponent<Worker>();
        }
    }

    /// <summary>Receives startup and shutdown callbacks from Architecture.</summary>
    private sealed class Worker : IInitializable, IDestroyable, IDisposable
    {
        /// <inheritdoc />
        public void Initialize() => Console.WriteLine("Started");

        /// <inheritdoc />
        public void Destroy() => Console.WriteLine("Stopped");

        /// <inheritdoc />
        public void Dispose() => Console.WriteLine("Disposed");
    }
}
