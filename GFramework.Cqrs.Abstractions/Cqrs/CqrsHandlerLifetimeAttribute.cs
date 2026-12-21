// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Cqrs.Abstractions.Cqrs;

/// <summary>Declares the DI lifetime used to register CQRS handlers at assembly or class level.</summary>
/// <remarks>
///     Class-level declarations override assembly-level declarations.
///     Handlers without an annotation default to <see cref="CqrsHandlerLifetime.Transient" />.
///     Use <see cref="CqrsHandlerLifetime.Singleton" /> or <see cref="CqrsHandlerLifetime.Scoped" /> only for handlers
///     whose dependencies and thread-safety guarantees match that lifetime.
/// </remarks>
[AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class CqrsHandlerLifetimeAttribute : Attribute
{
    /// <summary>Initializes a new instance specifying the target handler lifetime.</summary>
    /// <param name="lifetime">The DI lifetime to use when registering annotated handler(s).</param>
    public CqrsHandlerLifetimeAttribute(CqrsHandlerLifetime lifetime)
    {
        Lifetime = lifetime;
    }

    /// <summary>Gets the configured handler DI lifetime.</summary>
    public CqrsHandlerLifetime Lifetime { get; }
}
