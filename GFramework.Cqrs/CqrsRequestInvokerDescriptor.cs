// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Internal;

namespace GFramework.Cqrs;

/// <summary>Describes an AOT-safe request handler invocation without runtime reflection or generic instantiation.</summary>
public sealed class CqrsRequestInvokerDescriptor
{
    /// <summary>Captures a single stateless delegate and its compile-time closed dispatch binding factory.</summary>
    private CqrsRequestInvokerDescriptor(
        Type handlerType,
        Delegate invoker,
        Type interfaceHandlerType,
        Func<Type, Delegate, object> bindingBoxFactory,
        Action registerTypedBinding)
    {
        ArgumentNullException.ThrowIfNull(handlerType);
        ArgumentNullException.ThrowIfNull(invoker);
        if (invoker.Target is not null || invoker.GetInvocationList().Length != 1)
            throw new ArgumentException("CQRS generated invokers require a single static method group.", nameof(invoker));
        HandlerType = handlerType;
        Invoker = invoker;
        InvokerMethod = invoker.Method;
        InterfaceHandlerType = interfaceHandlerType;
        BindingBoxFactory = bindingBoxFactory;
        RegisterTypedBinding = registerTypedBinding;
    }

    /// <summary>The handler service type resolved from the current provider for every invocation.</summary>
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

    /// <summary>The closed <see cref="IRequestHandler{TRequest, TResponse}" /> service interface type.</summary>
    internal Type InterfaceHandlerType
    {
        get;
    }

    /// <summary>Compile-time closed factory that materializes an AOT-safe request dispatch binding box without reflection.</summary>
    internal Func<Type, Delegate, object> BindingBoxFactory
    {
        get;
    }

    /// <summary>
    ///     Registers the pure <c>(TRequest, TResponse)</c> typed binding factory in the unload-safe weak cache without
    ///     referencing the generated registry or handler type.
    /// </summary>
    internal Action RegisterTypedBinding
    {
        get;
    }

    /// <summary>Creates AOT-safe generated metadata from a typed static method group without reflective binding.</summary>
    /// <typeparam name="TRequest">The concrete request type.</typeparam>
    /// <typeparam name="TResponse">The response type.</typeparam>
    /// <param name="handlerType">The canonical handler service type.</param>
    /// <param name="invoker">A static method group; it must not capture application services.</param>
    /// <returns>Immutable invocation metadata.</returns>
    public static CqrsRequestInvokerDescriptor Create<TRequest, TResponse>(
        Type handlerType,
        Func<object, object, CancellationToken, ValueTask<TResponse>> invoker)
        where TRequest : IRequest<TResponse> =>
        new(
            handlerType,
            invoker,
            typeof(IRequestHandler<TRequest, TResponse>),
            CqrsDispatcher.CreateGeneratedRequestDispatchBindingBox<TRequest, TResponse>,
            CqrsDispatcher.RegisterTypedRequestDispatchBinding<TRequest, TResponse>);
}
