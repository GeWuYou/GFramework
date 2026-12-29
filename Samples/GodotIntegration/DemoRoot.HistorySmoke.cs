// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Architectures;
using GFramework.Core.Architectures;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.Runtime;
using GFramework.Godot.UI;
using Godot;
using Microsoft.Extensions.DependencyInjection;

namespace GodotIntegration;

public partial class DemoRoot
{
    /// <summary>Checks async architecture host startup hooks and native pause inheritance through the actual Godot host.</summary>
    private async Task VerifyHistoricalHostContractsAsync()
    {
        var context = SynchronizationContext.Current
            ?? throw new InvalidOperationException("Godot startup requires the native synchronization context.");
        var architecture = new StartupHookArchitecture(this, new SynchronizationContextGameDispatcher(context));
        await using (architecture.ConfigureAwait(true))
        {
            await architecture.InitializeAsync(cancellationToken: CancellationToken.None).ConfigureAwait(true);
            Require(architecture.StartCount == 1 && architecture.HostReady,
                "Godot async host startup skipped the startup hook or ran it off the main thread");
        }
        var mount = new Control { Name = "PausedUiMountProbe", ProcessMode = ProcessModeEnum.Always };
        var control = new Control();
        var view = new GodotUiView(control, new UiRouteOptions { ContinueProcessingWhenPaused = false });
        AddChild(mount);
        mount.AddChild(control);
        var wasPaused = GetTree().Paused;
        try
        {
            await view.OpenAsync(cancellationToken: CancellationToken.None).ConfigureAwait(true);
            GetTree().Paused = true;
            Require(!control.CanProcess(), "A normal inherited UI view continued processing below an Always mount");
        }
        finally
        {
            GetTree().Paused = wasPaused;
            await view.DisposeAsync().ConfigureAwait(true);
            mount.QueueFree();
        }
        GD.Print("GFRAMEWORK_SMOKE_CHECKS history-startup-hook,ui-pause-policy: PASS");
    }

    /// <summary>Observes main-thread host startup through <see cref="Architecture" /> and <see cref="IAsyncArchitectureHost" />.</summary>
    private sealed class StartupHookArchitecture(Node hostRoot, IGameDispatcher dispatcher) : Architecture, IAsyncArchitectureHost
    {
        private readonly int _hostThread = System.Environment.CurrentManagedThreadId;

        /// <summary>Number of startup hook calls.</summary>
        public int StartCount
        {
            get; private set;
        }

        /// <summary>Whether the hook observed the live host node on the original Godot thread.</summary>
        public bool HostReady
        {
            get; private set;
        }

        /// <inheritdoc />
        protected override void ConfigureServices(IServiceCollection services)
        {
        }

        /// <inheritdoc />
        ValueTask IAsyncArchitectureHost.StartHostAsync(CancellationToken cancellationToken) =>
            new(dispatcher.InvokeAsync(() =>
            {
                OnStarted();
                return Task.CompletedTask;
            }, cancellationToken));

        /// <inheritdoc />
        protected override void OnStarted()
        {
            StartCount++;
            HostReady = hostRoot.IsInsideTree() && System.Environment.CurrentManagedThreadId == _hostThread;
        }
    }
}
