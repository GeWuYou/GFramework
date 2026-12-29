// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Threading;
using GFramework.Core.Architectures;
using GFramework.Ecs.Arch.Extensions;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Runtime;
using GFramework.Game.UI;
using GFramework.Godot.UI;
using Microsoft.Extensions.DependencyInjection;

namespace GodotIntegration;

/// <summary>
/// Installs ordinary game services into the sample <see cref="Architecture" />.
/// GameRuntimeModule joins UI, scene and pause shutdown before native host detachment.
/// </summary>
internal sealed class DemoArchitecture(
    DemoRoot root, UiRegistry routes, GodotUiRoot uiRoot, IGameDispatcher dispatcher) : Architecture
{
    /// <summary>Describes registrations without creating or attaching native nodes.</summary>
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddArch(options => options.EnableStatistics = true,
            hostContext: SynchronizationContext.Current ?? throw new InvalidOperationException("Godot requires its owning context."));
        services.AddSingleton<global::Arch.System.ISystem<float>, DemoEcsSystem>();
        services.AddModule(new GameRuntimeModule(dispatcher, runtime =>
        {
            runtime.AddGamePause();
            runtime.AddGameUi(routes, uiRoot, dispatcher);
            runtime.AddGameScenes(new DemoSceneFactory(root), root, dispatcher);
        }));
    }
}
