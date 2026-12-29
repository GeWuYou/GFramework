// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.ComponentModel;
using System.Reflection;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Internal;

namespace GFramework.Cqrs;

/// <summary>Describes an AOT-safe notification handler invocation without runtime reflection or generic instantiation.</summary>
public sealed class CqrsNotificationInvokerDescriptor
{
    /// <summary>Captures a single stateless delegate and its compile-time closed enumerable handler service type.</summary>
    private CqrsNotificationInvokerDescriptor(
        Type handlerType,
        Type enumerableHandlerType,
        Delegate invoker,
        Action registerTypedBinding,
        bool isDirectHandlerInvocation = false)
    {
        ArgumentNullException.ThrowIfNull(handlerType);
        ArgumentNullException.ThrowIfNull(invoker);
        if (invoker.Target is not null || invoker.GetInvocationList().Length != 1)
            throw new ArgumentException("CQRS generated invokers require a single static method group.", nameof(invoker));
        HandlerType = handlerType;
        EnumerableHandlerType = enumerableHandlerType;
        Invoker = invoker;
        RegisterTypedBinding = registerTypedBinding;
        IsDirectHandlerInvocation = isDirectHandlerInvocation;
        InvokerMethod = invoker.Method;
    }

    /// <summary>The notification handler service type resolved from the current provider.</summary>
    public Type HandlerType
    {
        get;
    }

    /// <summary>The static method metadata associated with <see cref="Invoker" />.</summary>
    public MethodInfo InvokerMethod
    {
        get;
    }

    /// <summary>The compiled stateless invocation delegate.</summary>
    public Delegate Invoker
    {
        get;
    }

    /// <summary>The compile-time closed <see cref="IEnumerable{T}" /> handler service type for AOT-safe resolution.</summary>
    internal Type EnumerableHandlerType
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

    /// <summary>
    ///     Registers the pure <c>TNotification</c> typed binding factory in the unload-safe weak cache without
    ///     referencing the generated registry or handler type.
    /// </summary>
    internal Action RegisterTypedBinding
    {
        get;
    }

    /// <summary>Creates AOT-safe generated metadata from a typed static method group without reflective binding.</summary>
    /// <typeparam name="TNotification">The concrete notification type.</typeparam>
    /// <param name="handlerType">The canonical notification handler service type.</param>
    /// <param name="invoker">A static method group; it must not capture application services.</param>
    /// <returns>Immutable invocation metadata.</returns>
    public static CqrsNotificationInvokerDescriptor Create<TNotification>(
        Type handlerType,
        Func<object, object, CancellationToken, ValueTask> invoker)
        where TNotification : INotification =>
        new(
            handlerType,
            typeof(IEnumerable<INotificationHandler<TNotification>>),
            invoker,
            CqrsDispatcher.RegisterTypedNotificationDispatchBinding<TNotification>);

    /// <summary>
    ///     Creates generated metadata marked as a pure direct <c>INotificationHandler&lt;TNotification&gt;.Handle</c>
    ///     forwarding stub so runtime and mediator fast paths can bypass delegate indirection without bypassing custom invokers.
    /// </summary>
    /// <typeparam name="TNotification">The concrete notification type.</typeparam>
    /// <param name="handlerType">The canonical notification handler service type.</param>
    /// <param name="invoker">A static method group that directly invokes <c>Handle</c> without side effects.</param>
    /// <returns>Immutable invocation metadata flagged for direct handler invocation.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static CqrsNotificationInvokerDescriptor CreateDirect<TNotification>(
        Type handlerType,
        Func<object, object, CancellationToken, ValueTask> invoker)
        where TNotification : INotification =>
        new(
            handlerType,
            typeof(IEnumerable<INotificationHandler<TNotification>>),
            invoker,
            CqrsDispatcher.RegisterTypedNotificationDispatchBinding<TNotification>,
            isDirectHandlerInvocation: true);
}
