// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Cqrs.Abstractions.Cqrs;

/// <summary>
///     Opts the assembly into generating a concrete, monomorphized CQRS mediator implementing
///     <see cref="ICqrsTypedRuntime" /> with direct overloads for accessible requests, notifications, and streams.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
public sealed class GenerateCqrsMediatorAttribute : Attribute
{
    /// <summary>Gets or sets the generated mediator type name. Defaults to <c>CqrsMediator</c>.</summary>
    public string? TypeName
    {
        get; set;
    }

    /// <summary>Gets or sets the generated mediator namespace. Defaults to <c>GFramework.Generated.Cqrs</c>.</summary>
    public string? Namespace
    {
        get; set;
    }
}
