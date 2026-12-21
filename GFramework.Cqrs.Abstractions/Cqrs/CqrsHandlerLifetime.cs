// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Cqrs.Abstractions.Cqrs;

/// <summary>Specifies the dependency injection lifetime used when registering a CQRS handler.</summary>
/// <remarks>Unannotated handlers default to <see cref="Transient" /> for backward compatibility.</remarks>
public enum CqrsHandlerLifetime
{
    /// <summary>Creates a new handler instance for every dispatch resolution (default).</summary>
    Transient = 0,

    /// <summary>Reuses a single handler instance within one DI scope.</summary>
    Scoped = 1,

    /// <summary>Reuses a single handler instance for the lifetime of the root service provider.</summary>
    Singleton = 2,
}
