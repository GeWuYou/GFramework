// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using GFramework.Core.Abstractions.Architectures;

namespace GFramework.Cqrs;

/// <summary>Explicit configuration-only CQRS module; the runtime remains usable without Architecture.</summary>
public sealed class CqrsRuntimeModule : IArchitectureModule
{
    private readonly Assembly[] _handlerAssemblies;
    private readonly ICqrsHandlerRegistry[] _handlerRegistries;

    /// <summary>Creates a configuration-only CQRS module that registers the runtime without scanning assemblies.</summary>
    public CqrsRuntimeModule()
    {
        _handlerAssemblies = [];
        _handlerRegistries = [];
    }

    /// <summary>
    ///     Creates an AOT-compatible CQRS module that registers the runtime and one or more source-generated
    ///     handler registries without reflective assembly scanning.
    /// </summary>
    /// <param name="handlerRegistries">Generated handler registries explicitly selected by the composition root.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="handlerRegistries" /> is <see langword="null" /> or contains a <see langword="null" /> entry.
    /// </exception>
    public CqrsRuntimeModule(params ICqrsHandlerRegistry[] handlerRegistries)
    {
        ArgumentNullException.ThrowIfNull(handlerRegistries);
        foreach (var registry in handlerRegistries)
        {
            ArgumentNullException.ThrowIfNull(registry, nameof(handlerRegistries));
        }

        _handlerAssemblies = [];
        _handlerRegistries = [.. handlerRegistries];
    }

    /// <summary>
    ///     Creates a CQRS module that registers the runtime and discovers handlers from the specified assemblies.
    /// </summary>
    /// <param name="handlerAssemblies">Assemblies explicitly selected by the composition root.</param>
    /// <exception cref="ArgumentNullException"><paramref name="handlerAssemblies" /> is <see langword="null" />.</exception>
    [RequiresUnreferencedCode(
        "Assembly-based CQRS handler discovery scans types reflectively. Prefer CqrsRuntimeModule(params ICqrsHandlerRegistry[]) for trimmed and NativeAOT applications.")]
    public CqrsRuntimeModule(params Assembly[] handlerAssemblies)
    {
        ArgumentNullException.ThrowIfNull(handlerAssemblies);
        _handlerAssemblies = [.. handlerAssemblies];
        _handlerRegistries = [];
    }

    /// <inheritdoc />
    public void ConfigureServices(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddCqrsRuntime();
        foreach (var registry in _handlerRegistries)
        {
            services.AddCqrsHandlers(registry);
        }

        if (_handlerAssemblies.Length > 0)
        {
            RegisterHandlerAssemblies(services);
        }
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026:RequiresUnreferencedCode",
        Justification = "Only reachable when constructed through CqrsRuntimeModule(params Assembly[]), which is annotated with RequiresUnreferencedCode.")]
    private void RegisterHandlerAssemblies(IServiceCollection services)
    {
        services.AddCqrsHandlersFromAssemblies(_handlerAssemblies);
    }
}
