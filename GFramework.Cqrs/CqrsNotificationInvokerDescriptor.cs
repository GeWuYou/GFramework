// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.ComponentModel;
using System.Reflection;

namespace GFramework.Cqrs;

/// <summary>Describes a notification handler invocation without requiring generated method lookup.</summary>
/// <remarks>
///     Generated consumers use <see cref="Create" /> with a typed static delegate.
///     The <see cref="MethodInfo" /> constructor is reserved for explicitly discovered runtime metadata.
/// </remarks>
public sealed class CqrsNotificationInvokerDescriptor
{
    /// <summary>Describes a runtime-discovered static method for the explicit reflection path.</summary>
    /// <param name="handlerType">The canonical notification handler service type.</param>
    /// <param name="invokerMethod">The runtime-discovered open static method.</param>
    /// <exception cref="ArgumentNullException">A required argument is null.</exception>
    /// <exception cref="ArgumentException">The method is not static.</exception>
    public CqrsNotificationInvokerDescriptor(Type handlerType, MethodInfo invokerMethod)
    {
        ArgumentNullException.ThrowIfNull(handlerType);
        ArgumentNullException.ThrowIfNull(invokerMethod);
        if (!invokerMethod.IsStatic)
            throw new ArgumentException("CQRS invoker metadata requires an open static method.", nameof(invokerMethod));
        HandlerType = handlerType;
        InvokerMethod = invokerMethod;
    }

    /// <summary>Captures a single stateless delegate; process-wide metadata must never retain scoped services.</summary>
    private CqrsNotificationInvokerDescriptor(
        Type handlerType,
        Delegate invoker,
        bool isDirectHandlerInvocation = false)
    {
        ArgumentNullException.ThrowIfNull(handlerType);
        ArgumentNullException.ThrowIfNull(invoker);
        if (invoker.Target is not null || invoker.GetInvocationList().Length != 1)
            throw new ArgumentException("CQRS generated invokers require a single static method group.", nameof(invoker));
        HandlerType = handlerType;
        Invoker = invoker;
        IsDirectHandlerInvocation = isDirectHandlerInvocation;
        // Retain the delegate's existing metadata without performing reflective lookup or dynamic activation.
        InvokerMethod = invoker.Method;
    }

    /// <summary>The notification handler service type resolved from the current provider.</summary>
    public Type HandlerType
    {
        get;
    }

    /// <summary>The original static method metadata, retained for explicit dynamic consumers and diagnostics.</summary>
    public MethodInfo InvokerMethod
    {
        get;
    }

    /// <summary>The compiled invocation delegate, or null for explicitly reflected metadata.</summary>
    public Delegate? Invoker
    {
        get;
    }

    /// <summary>
    ///     Gets a value indicating whether <see cref="Invoker" /> is a generated pass-through forwarding directly to
    ///     <c>INotificationHandler&lt;TNotification&gt;.Handle</c> without custom behavior.
    /// </summary>
    internal bool IsDirectHandlerInvocation
    {
        get;
    }

    /// <summary>Creates generated metadata from a typed static method group without reflective binding.</summary>
    /// <param name="handlerType">The canonical notification handler service type.</param>
    /// <param name="invoker">A static method group; it must not capture application services.</param>
    /// <returns>Immutable invocation metadata.</returns>
    public static CqrsNotificationInvokerDescriptor Create(
        Type handlerType,
        Func<object, object, CancellationToken, ValueTask> invoker) => new(handlerType, invoker);

    /// <summary>
    ///     Creates generated metadata marked as a pure direct <c>INotificationHandler&lt;TNotification&gt;.Handle</c>
    ///     forwarding stub so runtime and mediator fast paths can bypass delegate indirection without bypassing custom invokers.
    /// </summary>
    /// <param name="handlerType">The canonical notification handler service type.</param>
    /// <param name="invoker">A static method group that directly invokes <c>Handle</c> without side effects.</param>
    /// <returns>Immutable invocation metadata flagged for direct handler invocation.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static CqrsNotificationInvokerDescriptor CreateDirect(
        Type handlerType,
        Func<object, object, CancellationToken, ValueTask> invoker) =>
        new(handlerType, invoker, isDirectHandlerInvocation: true);
}
