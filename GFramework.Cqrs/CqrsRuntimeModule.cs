// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Architectures;

namespace GFramework.Cqrs;

/// <summary>Explicit configuration-only CQRS module; the runtime remains usable without Architecture.</summary>
public sealed class CqrsRuntimeModule : IArchitectureModule
{
    private readonly ICqrsHandlerRegistry[] _handlerRegistries;

    /// <summary>Creates a configuration-only CQRS module that registers the runtime without adding handler registries.</summary>
    public CqrsRuntimeModule()
    {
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

        _handlerRegistries = [.. handlerRegistries];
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
    }
}
