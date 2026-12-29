// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Internal;
using GFramework.Cqrs.Notification;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace GFramework.Cqrs.Tests.Cqrs;

/// <summary>
///     Verifies lifetime-aware handler/behavior caching, <see cref="ICqrsTypedRuntime" />,
///     <see cref="CqrsRuntimeExtensions" />, collectible unload safety, and notification invoker wiring.
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class CqrsLifetimeAndTypedRuntimeTests
{
    /// <summary>Singleton handlers and behaviors registered after AddCqrsRuntime are snapshotted and reused across dispatches.</summary>
    [Test]
    public async Task SingletonRuntime_CachesLateRegisteredSingletonHandlersAndBehaviors()
    {
        var requestInstances = 0;
        var behavior1Instances = 0;
        var behavior2Instances = 0;
        var notificationInstances = 0;
        var streamInstances = 0;
        var order = new List<string>();

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        // Register strictly AFTER AddCqrsRuntime to prove lazy post-build snapshotting.
        services.AddCqrsRequestHandler<CachedRequest, int>(
            _ =>
            {
                requestInstances++;
                return new CachedRequestHandler(order);
            },
            ServiceLifetime.Singleton);
        services.AddSingleton<IPipelineBehavior<CachedRequest, int>>(_ =>
        {
            behavior1Instances++;
            return new OrderBehavior("B1", order);
        });
        services.AddSingleton<IPipelineBehavior<CachedRequest, int>>(_ =>
        {
            behavior2Instances++;
            return new OrderBehavior("B2", order);
        });
        services.AddCqrsNotificationHandler<CachedNotification>(
            _ =>
            {
                notificationInstances++;
                return new CachedNotificationHandler(order);
            },
            ServiceLifetime.Singleton);
        services.AddCqrsStreamRequestHandler<CachedStreamRequest, int>(
            _ =>
            {
                streamInstances++;
                return new CachedStreamHandler();
            },
            ServiceLifetime.Singleton);

        await using var provider = services.BuildServiceProvider();
        await AssertSingletonDispatchReuseAsync(provider, order).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(requestInstances, Is.EqualTo(1));
            Assert.That(behavior1Instances, Is.EqualTo(1));
            Assert.That(behavior2Instances, Is.EqualTo(1));
            Assert.That(notificationInstances, Is.EqualTo(1));
            Assert.That(streamInstances, Is.EqualTo(1));
        });
    }

    private static async Task AssertSingletonDispatchReuseAsync(ServiceProvider provider, List<string> order)
    {
        var runtime = provider.GetRequiredService<ICqrsRuntime>();
        var typedRuntime = provider.GetRequiredService<ICqrsTypedRuntime>();
        Assert.That(typedRuntime, Is.SameAs(runtime));

        Assert.That(await runtime.SendAsync(new CachedRequest(5)).ConfigureAwait(false), Is.EqualTo(5));
        Assert.That(order, Is.EqualTo(["B1:before", "B2:before", "H:5", "B2:after", "B1:after"]));

        order.Clear();
        Assert.That(await typedRuntime.SendAsync<CachedRequest, int>(new CachedRequest(7)).ConfigureAwait(false), Is.EqualTo(7));
        Assert.That(order, Is.EqualTo(["B1:before", "B2:before", "H:7", "B2:after", "B1:after"]));

        order.Clear();
        Assert.That(await runtime.SendAsync<CachedRequest, int>(new CachedRequest(9)).ConfigureAwait(false), Is.EqualTo(9));
        Assert.That(order, Is.EqualTo(["B1:before", "B2:before", "H:9", "B2:after", "B1:after"]));

        order.Clear();
        await runtime.PublishAsync(new CachedNotification("n1")).ConfigureAwait(false);
        await runtime.PublishAsync(new CachedNotification("n2")).ConfigureAwait(false);
        Assert.That(order, Is.EqualTo(["N:n1", "N:n2"]));

        var firstStream = await DrainAsync(typedRuntime.CreateStream<CachedStreamRequest, int>(new CachedStreamRequest(2))).ConfigureAwait(false);
        var secondStream = await DrainAsync(runtime.CreateStream(new CachedStreamRequest(2))).ConfigureAwait(false);
        Assert.That(firstStream, Is.EqualTo([1, 2]));
        Assert.That(secondStream, Is.EqualTo([1, 2]));
    }

    /// <summary>Transient handlers and behaviors are always re-instantiated on every dispatch even with AddCqrsRuntime.</summary>
    [Test]
    public async Task SingletonRuntime_DoesNotCacheTransientHandlersOrBehaviors()
    {
        var handlerInstances = 0;
        var behaviorInstances = 0;
        var notificationInstances = 0;
        var streamInstances = 0;

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddCqrsRequestHandler<CachedRequest, int>(
            _ =>
            {
                handlerInstances++;
                return new CachedRequestHandler([]);
            },
            ServiceLifetime.Transient);
        services.AddTransient<IPipelineBehavior<CachedRequest, int>>(_ =>
        {
            behaviorInstances++;
            return new OrderBehavior("T", []);
        });
        services.AddCqrsNotificationHandler<CachedNotification>(
            _ =>
            {
                notificationInstances++;
                return new CachedNotificationHandler([]);
            },
            ServiceLifetime.Transient);
        services.AddCqrsStreamRequestHandler<CachedStreamRequest, int>(
            _ =>
            {
                streamInstances++;
                return new CachedStreamHandler();
            },
            ServiceLifetime.Transient);

        await using var provider = services.BuildServiceProvider();
        var runtime = provider.GetRequiredService<ICqrsTypedRuntime>();

        _ = await runtime.SendAsync(new CachedRequest(1)).ConfigureAwait(false);
        _ = await runtime.SendAsync<CachedRequest, int>(new CachedRequest(2)).ConfigureAwait(false);
        await runtime.PublishAsync(new CachedNotification("a")).ConfigureAwait(false);
        await runtime.PublishAsync(new CachedNotification("b")).ConfigureAwait(false);
        _ = await DrainAsync(runtime.CreateStream<CachedStreamRequest, int>(new CachedStreamRequest(1))).ConfigureAwait(false);
        _ = await DrainAsync(runtime.CreateStream(new CachedStreamRequest(1))).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(handlerInstances, Is.EqualTo(2));
            Assert.That(behaviorInstances, Is.EqualTo(2));
            Assert.That(notificationInstances, Is.EqualTo(2));
            Assert.That(streamInstances, Is.EqualTo(2));
        });
    }

    /// <summary>Manual CqrsRuntimeFactory.CreateRuntime without AddCqrsRuntime fails closed and never caches handler instances.</summary>
    [Test]
    public async Task ManualRuntimeWithoutLifetimeRegistry_NeverCachesHandlerInstances()
    {
        var handlerInstances = 0;
        var services = new ServiceCollection();
        services.AddCqrsRequestHandler<CachedRequest, int>(
            _ =>
            {
                handlerInstances++;
                return new CachedRequestHandler([]);
            },
            ServiceLifetime.Singleton);
        // Even if registered Singleton, override with Transient factory to verify CreateRuntime resolves each time.
        services.AddCqrsRequestHandler<CachedRequest, int>(
            _ =>
            {
                handlerInstances++;
                return new CachedRequestHandler([]);
            },
            ServiceLifetime.Transient);

        await using var provider = services.BuildServiceProvider();
        var runtime = CqrsRuntimeFactory.CreateRuntime(provider, NullLogger.Instance);

        _ = await runtime.SendAsync(new CachedRequest(1)).ConfigureAwait(false);
        _ = await runtime.SendAsync(new CachedRequest(2)).ConfigureAwait(false);

        Assert.That(handlerInstances, Is.EqualTo(2));
    }

    /// <summary>Scoped runtime caches scoped handlers within one scope and isolates instances across scopes.</summary>
    [Test]
    public async Task ScopedRuntime_CachesPerScopeAndIsolatesAcrossScopes()
    {
        var handlerInstances = 0;
        var services = new ServiceCollection();
        services.AddScopedCqrsRuntime();
        services.AddScoped<IRequestHandler<CachedRequest, int>>(_ =>
        {
            var id = ++handlerInstances;
            return new ConstantRequestHandler(id);
        });

        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        await using var scopeA = provider.CreateAsyncScope();
        await using var scopeB = provider.CreateAsyncScope();

        var runtimeA = scopeA.ServiceProvider.GetRequiredService<ICqrsTypedRuntime>();
        var runtimeB = scopeB.ServiceProvider.GetRequiredService<ICqrsTypedRuntime>();

        Assert.That(await runtimeA.SendAsync<CachedRequest, int>(new CachedRequest(0)).ConfigureAwait(false), Is.EqualTo(1));
        Assert.That(await runtimeA.SendAsync<CachedRequest, int>(new CachedRequest(0)).ConfigureAwait(false), Is.EqualTo(1));
        Assert.That(await runtimeB.SendAsync<CachedRequest, int>(new CachedRequest(0)).ConfigureAwait(false), Is.EqualTo(2));
        Assert.That(await runtimeB.SendAsync<CachedRequest, int>(new CachedRequest(0)).ConfigureAwait(false), Is.EqualTo(2));
        Assert.That(handlerInstances, Is.EqualTo(2));
    }

    /// <summary>CqrsRuntimeExtensions falls back gracefully to ICqrsRuntime when a runtime does not implement ICqrsTypedRuntime.</summary>
    [Test]
    public async Task RuntimeExtensions_FallsBackWhenRuntimeIsNotTyped()
    {
        var fallbackRuntime = new PolymorphicOnlyRuntime();
        Assert.That(await fallbackRuntime.SendAsync<CachedRequest, int>(new CachedRequest(42)).ConfigureAwait(false), Is.EqualTo(42));
        var items = await DrainAsync(fallbackRuntime.CreateStream<CachedStreamRequest, int>(new CachedStreamRequest(3))).ConfigureAwait(false);
        Assert.That(items, Is.EqualTo([1, 2, 3]));
    }

    /// <summary>Notification invoker provider descriptors are registered and used by the dispatcher.</summary>
    [Test]
    public async Task RegisterGeneratedRegistry_RegistersNotificationInvokerProvider()
    {
        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddCqrsHandlers(new TestNotificationInvokerRegistry());

        await using var provider = services.BuildServiceProvider();
        Assert.That(provider.GetServices<ICqrsNotificationInvokerProvider>().Count(), Is.EqualTo(1));

        TestNotificationInvokerRegistry.Invoked = 0;
        var runtime = provider.GetRequiredService<ICqrsRuntime>();
        await runtime.PublishAsync(new InvokerTestNotification("hello")).ConfigureAwait(false);
        Assert.That(TestNotificationInvokerRegistry.Invoked, Is.EqualTo(1));
    }

    /// <summary>Synchronous OperationCanceledException in SendAsync produces a canceled ValueTask rather than a faulted one.</summary>
    [Test]
    public async Task SendAsync_ReturnsCanceledValueTask_WhenHandlerThrowsOperationCanceledExceptionSynchronously()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync().ConfigureAwait(false);

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddCqrsRequestHandler<SyncCancelRequest, int, SyncCancelRequestHandler>(ServiceLifetime.Singleton);

        var provider = services.BuildServiceProvider();
        await using var providerLease = provider.ConfigureAwait(false);
        var runtime = provider.GetRequiredService<ICqrsTypedRuntime>();

        var polymorphicTask = runtime.SendAsync<int>(new SyncCancelRequest(), cts.Token);
        var typedTask = runtime.SendAsync<SyncCancelRequest, int>(new SyncCancelRequest(), cts.Token);

        Assert.Multiple(() =>
        {
            Assert.That(polymorphicTask.IsCanceled, Is.True);
            Assert.That(polymorphicTask.IsFaulted, Is.False);
            Assert.That(typedTask.IsCanceled, Is.True);
            Assert.That(typedTask.IsFaulted, Is.False);
        });
    }

    /// <summary>Dual-interface requests cache separate polymorphic slots per (requestType, responseType) pair.</summary>
    [Test]
    public async Task PolymorphicRequestSlots_CacheSeparatelyForDualResponseRequest()
    {
        var intInstances = 0;
        var stringInstances = 0;

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddCqrsRequestHandler<DualResponseRequest, int>(
            _ =>
            {
                intInstances++;
                return new DualResponseIntHandler();
            },
            ServiceLifetime.Singleton);
        services.AddCqrsRequestHandler<DualResponseRequest, string>(
            _ =>
            {
                stringInstances++;
                return new DualResponseStringHandler();
            },
            ServiceLifetime.Singleton);

        await using var provider = services.BuildServiceProvider();
        var runtime = provider.GetRequiredService<ICqrsRuntime>();
        var request = new DualResponseRequest(21);

        Assert.That(await runtime.SendAsync<int>(request).ConfigureAwait(false), Is.EqualTo(42));
        Assert.That(await runtime.SendAsync<string>(request).ConfigureAwait(false), Is.EqualTo("v:21"));
        Assert.That(await runtime.SendAsync<int>(request).ConfigureAwait(false), Is.EqualTo(42));
        Assert.That(await runtime.SendAsync<string>(request).ConfigureAwait(false), Is.EqualTo("v:21"));

        Assert.Multiple(() =>
        {
            Assert.That(intInstances, Is.EqualTo(1));
            Assert.That(stringInstances, Is.EqualTo(1));
        });
    }

    /// <summary>Collectible assembly types dispatched through a singleton runtime remain unloadable.</summary>
    [Test]
    [NonParallelizable]
    public void SingletonRuntime_ReleasesCollectibleAssemblyAfterDispatch()
    {
        var probe = DispatchCollectibleAndUnload();
        for (var i = 0; i < 20 && probe.IsAlive; i++)
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
        }

        Assert.That(probe.IsAlive, Is.False);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference DispatchCollectibleAndUnload()
    {
        var context = new AssemblyLoadContext("cqrs-slot-unload-test", isCollectible: true);
        var assembly = context.LoadFromAssemblyPath(typeof(CachedRequest).Assembly.Location);
        var requestType = assembly.GetType(typeof(CollectibleProbeRequest).FullName!, throwOnError: true)!;
        var requestHandlerType = assembly.GetType(typeof(CollectibleProbeRequestHandler).FullName!, throwOnError: true)!;
        var notificationType = assembly.GetType(typeof(CollectibleProbeNotification).FullName!, throwOnError: true)!;
        var notificationHandlerType = assembly.GetType(typeof(CollectibleProbeNotificationHandler).FullName!, throwOnError: true)!;
        var streamType = assembly.GetType(typeof(CollectibleProbeStreamRequest).FullName!, throwOnError: true)!;
        var streamHandlerType = assembly.GetType(typeof(CollectibleProbeStreamHandler).FullName!, throwOnError: true)!;

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddSingleton(typeof(IRequestHandler<,>).MakeGenericType(requestType, typeof(int)), requestHandlerType);
        services.AddSingleton(typeof(INotificationHandler<>).MakeGenericType(notificationType), notificationHandlerType);
        services.AddSingleton(typeof(IStreamRequestHandler<,>).MakeGenericType(streamType, typeof(int)), streamHandlerType);

        using (var provider = services.BuildServiceProvider())
        {
            var runtime = provider.GetRequiredService<ICqrsTypedRuntime>();
            DispatchCollectibleMessagesAsync(runtime, requestType, notificationType, streamType).GetAwaiter().GetResult();
        }

        var reference = new WeakReference(context);
        context.Unload();
        return reference;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task DispatchCollectibleMessagesAsync(
        ICqrsTypedRuntime runtime,
        Type requestType,
        Type notificationType,
        Type streamType)
    {
        var request = Activator.CreateInstance(requestType, 19)!;
        var sendMethod = typeof(ICqrsTypedRuntime)
            .GetMethod(nameof(ICqrsTypedRuntime.SendAsync))!
            .MakeGenericMethod(requestType, typeof(int));
        var result = await ((ValueTask<int>)sendMethod.Invoke(runtime, [request, CancellationToken.None])!).ConfigureAwait(false);
        Assert.That(result, Is.EqualTo(19));

        var notification = Activator.CreateInstance(notificationType, "ping")!;
        var publishMethod = typeof(ICqrsRuntime)
            .GetMethod(nameof(ICqrsRuntime.PublishAsync))!
            .MakeGenericMethod(notificationType);
        await ((ValueTask)publishMethod.Invoke(runtime, [notification, CancellationToken.None])!).ConfigureAwait(false);

        var streamRequest = Activator.CreateInstance(streamType, 2)!;
        var streamMethod = typeof(ICqrsTypedRuntime)
            .GetMethod(nameof(ICqrsTypedRuntime.CreateStream))!
            .MakeGenericMethod(streamType, typeof(int));
        var items = await DrainAsync((IAsyncEnumerable<int>)streamMethod.Invoke(runtime, [streamRequest, CancellationToken.None])!).ConfigureAwait(false);
        Assert.That(items, Is.EqualTo([1, 2]));
    }

    /// <summary>
    ///     Collectible assembly handlers registered via explicit typed helpers dispatch polymorphically
    ///     (requests, notifications via <see cref="INotification" />, and streams) and still unload cleanly.
    /// </summary>
    [Test]
    [NonParallelizable]
    public void TypedRegistrationHelpers_CollectibleAssembly_DispatchesPolymorphicallyAndUnloadsCleanly()
    {
        var observed = new List<string>();
        var probe = RegisterTypedCollectibleAndDispatchPolymorphically(observed);
        Assert.That(observed, Is.EqualTo(["poly-ping"]));

        for (var i = 0; i < 20 && probe.IsAlive; i++)
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
        }

        Assert.That(probe.IsAlive, Is.False);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference RegisterTypedCollectibleAndDispatchPolymorphically(List<string> observed)
    {
        var context = new AssemblyLoadContext("cqrs-typed-collectible-test", isCollectible: true);
        var assembly = context.LoadFromAssemblyPath(typeof(CachedRequest).Assembly.Location);
        var requestType = assembly.GetType(typeof(CollectibleProbeRequest).FullName!, throwOnError: true)!;
        var requestHandlerType = assembly.GetType(typeof(CollectibleProbeRequestHandler).FullName!, throwOnError: true)!;
        var notificationType = assembly.GetType(typeof(CollectibleObservedNotification).FullName!, throwOnError: true)!;
        var notificationHandlerType =
            assembly.GetType(typeof(CollectibleObservedNotificationHandler).FullName!, throwOnError: true)!;
        var streamType = assembly.GetType(typeof(CollectibleProbeStreamRequest).FullName!, throwOnError: true)!;
        var streamHandlerType = assembly.GetType(typeof(CollectibleProbeStreamHandler).FullName!, throwOnError: true)!;

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        InvokeAddCqrsRequestHandler(services, requestType, typeof(int), requestHandlerType);
        InvokeAddCqrsNotificationHandler(services, notificationType, notificationHandlerType);
        InvokeAddCqrsStreamRequestHandler(services, streamType, typeof(int), streamHandlerType);

        using (var provider = services.BuildServiceProvider())
        {
            var runtime = provider.GetRequiredService<ICqrsRuntime>();
            var request = (IRequest<int>)Activator.CreateInstance(requestType, 23)!;
            var result = runtime.SendAsync(request, CancellationToken.None).AsTask().GetAwaiter().GetResult();
            Assert.That(result, Is.EqualTo(23));

            Action<string> callback = observed.Add;
            var notification = (INotification)Activator.CreateInstance(notificationType, "poly-ping", callback)!;
            runtime.PublishAsync(notification, CancellationToken.None).AsTask().GetAwaiter().GetResult();

            var streamRequest = (IStreamRequest<int>)Activator.CreateInstance(streamType, 3)!;
            var items = DrainAsync(runtime.CreateStream(streamRequest, CancellationToken.None)).GetAwaiter().GetResult();
            Assert.That(items, Is.EqualTo([1, 2, 3]));
        }

        var reference = new WeakReference(context);
        context.Unload();
        return reference;
    }

    private static void InvokeAddCqrsRequestHandler(
        IServiceCollection services,
        Type requestType,
        Type responseType,
        Type handlerType)
    {
        var method = typeof(CqrsServiceCollectionExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(static m => string.Equals(m.Name, nameof(CqrsServiceCollectionExtensions.AddCqrsRequestHandler), StringComparison.Ordinal) &&
                                m.GetGenericArguments().Length == 3);
        _ = method.MakeGenericMethod(requestType, responseType, handlerType)
            .Invoke(null, [services, ServiceLifetime.Singleton]);
    }

    private static void InvokeAddCqrsNotificationHandler(
        IServiceCollection services,
        Type notificationType,
        Type handlerType)
    {
        var method = typeof(CqrsServiceCollectionExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(static m => string.Equals(m.Name, nameof(CqrsServiceCollectionExtensions.AddCqrsNotificationHandler), StringComparison.Ordinal) &&
                                m.GetGenericArguments().Length == 2);
        _ = method.MakeGenericMethod(notificationType, handlerType)
            .Invoke(null, [services, ServiceLifetime.Singleton]);
    }

    private static void InvokeAddCqrsStreamRequestHandler(
        IServiceCollection services,
        Type requestType,
        Type responseType,
        Type handlerType)
    {
        var method = typeof(CqrsServiceCollectionExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(static m => string.Equals(m.Name, nameof(CqrsServiceCollectionExtensions.AddCqrsStreamRequestHandler), StringComparison.Ordinal) &&
                                m.GetGenericArguments().Length == 3);
        _ = method.MakeGenericMethod(requestType, responseType, handlerType)
            .Invoke(null, [services, ServiceLifetime.Singleton]);
    }

    /// <summary>Collectible plugin registering a notification invoker for a shared non-collectible notification unloads cleanly.</summary>
    [Test]
    [NonParallelizable]
    public void GeneratedNotificationInvoker_CollectiblePluginForSharedNotification_UnloadsCleanly()
    {
        var observed = new List<string>();
        var probe = RegisterCollectibleNotificationInvokerAndUnload(observed);
        Assert.That(observed, Is.EqualTo(["plugin"]));

        for (var i = 0; i < 20 && probe.IsAlive; i++)
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
        }

        Assert.That(probe.IsAlive, Is.False);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference RegisterCollectibleNotificationInvokerAndUnload(List<string> observed)
    {
        var dynamicAssembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName("CqrsCollectiblePluginProbe"),
            AssemblyBuilderAccess.RunAndCollect);
        var module = dynamicAssembly.DefineDynamicModule("CqrsCollectiblePluginProbe");
        var (handlerType, invokerMethod) = EmitCollectibleNotificationPlugin(module);

        Assert.That(dynamicAssembly.IsCollectible, Is.True);
        Assert.That(typeof(SharedCrossAlcNotification).Assembly.IsCollectible, Is.False);

        var invokerDelegate = invokerMethod.CreateDelegate<Func<object, object, CancellationToken, ValueTask>>();
        var descriptor = CqrsNotificationInvokerDescriptor.Create<SharedCrossAlcNotification>(
            typeof(INotificationHandler<SharedCrossAlcNotification>),
            invokerDelegate);
        var registry = new CollectibleSharedNotificationRegistry(handlerType, descriptor);

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddCqrsHandlers(registry);
        using (var provider = services.BuildServiceProvider())
        {
            var runtime = provider.GetRequiredService<ICqrsRuntime>();
            runtime.PublishAsync(new SharedCrossAlcNotification(observed)).AsTask().GetAwaiter().GetResult();
        }

        return new WeakReference(dynamicAssembly);
    }

    private static (Type HandlerType, MethodInfo InvokerMethod) EmitCollectibleNotificationPlugin(ModuleBuilder module)
    {
        var notificationType = typeof(SharedCrossAlcNotification);
        var handlerInterface = typeof(INotificationHandler<SharedCrossAlcNotification>);
        var handleInterfaceMethod = handlerInterface.GetMethod(nameof(INotificationHandler<>.Handle))!;
        var observedGetter = notificationType.GetProperty(nameof(SharedCrossAlcNotification.Observed))!.GetMethod!;
        var collectionAddMethod = typeof(ICollection<string>).GetMethod(nameof(ICollection<>.Add))!;
        var completedTaskGetter = typeof(ValueTask).GetProperty(nameof(ValueTask.CompletedTask))!.GetMethod!;

        var typeBuilder = module.DefineType(
            "CollectiblePlugin.SharedNotificationHandler",
            TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.Class);
        typeBuilder.AddInterfaceImplementation(handlerInterface);

        var handleMethod = typeBuilder.DefineMethod(
            nameof(INotificationHandler<>.Handle),
            MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.Final | MethodAttributes.HideBySig | MethodAttributes.NewSlot,
            typeof(ValueTask),
            [notificationType, typeof(CancellationToken)]);
        var handleIl = handleMethod.GetILGenerator();
        handleIl.Emit(OpCodes.Ldarg_1);
        handleIl.Emit(OpCodes.Callvirt, observedGetter);
        handleIl.Emit(OpCodes.Ldstr, "plugin");
        handleIl.Emit(OpCodes.Callvirt, collectionAddMethod);
        handleIl.Emit(OpCodes.Call, completedTaskGetter);
        handleIl.Emit(OpCodes.Ret);
        typeBuilder.DefineMethodOverride(handleMethod, handleInterfaceMethod);

        var invokeMethod = typeBuilder.DefineMethod(
            "InvokeShared",
            MethodAttributes.Public | MethodAttributes.Static,
            typeof(ValueTask),
            [typeof(object), typeof(object), typeof(CancellationToken)]);
        var invokeIl = invokeMethod.GetILGenerator();
        invokeIl.Emit(OpCodes.Ldarg_0);
        invokeIl.Emit(OpCodes.Castclass, handlerInterface);
        invokeIl.Emit(OpCodes.Ldarg_1);
        invokeIl.Emit(OpCodes.Castclass, notificationType);
        invokeIl.Emit(OpCodes.Ldarg_2);
        invokeIl.Emit(OpCodes.Callvirt, handleInterfaceMethod);
        invokeIl.Emit(OpCodes.Ret);

        var createdType = typeBuilder.CreateType()!;
        return (createdType, createdType.GetMethod("InvokeShared", BindingFlags.Public | BindingFlags.Static)!);
    }

    /// <summary>Explicit IEnumerable&lt;INotificationHandler&lt;T&gt;&gt; registrations are invoked rather than skipped as empty.</summary>
    [Test]
    public async Task ExplicitEnumerableNotificationHandlerRegistration_IsNotSkipped()
    {
        var calls = 0;
        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddSingleton<IEnumerable<INotificationHandler<ExplicitEnumerableNotice>>>(
            _ => [new CountingNoticeHandler(() => calls++)]);

        var provider = services.BuildServiceProvider();
        await using var providerLease = provider.ConfigureAwait(false);
        var runtime = provider.GetRequiredService<ICqrsRuntime>();

        await runtime.PublishAsync(new ExplicitEnumerableNotice()).ConfigureAwait(false);
        await runtime.PublishAsync(new ExplicitEnumerableNotice()).ConfigureAwait(false);

        Assert.That(calls, Is.EqualTo(2));
    }

    /// <summary>Rebuilding a second ServiceProvider after replacing a Singleton with a Transient uses a fresh lifetime snapshot.</summary>
    [Test]
    public async Task RebuiltServiceProvider_UsesFreshLifetimeSnapshot()
    {
        var firstInstances = 0;
        var secondInstances = 0;

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddCqrsRequestHandler<CachedRequest, int>(
            _ =>
            {
                firstInstances++;
                return new ConstantRequestHandler(1);
            },
            ServiceLifetime.Singleton);

        var firstProvider = services.BuildServiceProvider();
        await using (firstProvider.ConfigureAwait(false))
        {
            var firstRuntime = firstProvider.GetRequiredService<ICqrsTypedRuntime>();
            Assert.That(await firstRuntime.SendAsync<CachedRequest, int>(new CachedRequest(0)).ConfigureAwait(false), Is.EqualTo(1));
            Assert.That(await firstRuntime.SendAsync<CachedRequest, int>(new CachedRequest(0)).ConfigureAwait(false), Is.EqualTo(1));
            Assert.That(firstInstances, Is.EqualTo(1));
        }

        // Replace Singleton descriptor with Transient and build a second provider from the same collection.
        for (var i = services.Count - 1; i >= 0; i--)
        {
            if (services[i].ServiceType == typeof(IRequestHandler<CachedRequest, int>))
                services.RemoveAt(i);
        }

        services.AddCqrsRequestHandler<CachedRequest, int>(
            _ =>
            {
                secondInstances++;
                return new ConstantRequestHandler(2);
            },
            ServiceLifetime.Transient);

        var secondProvider = services.BuildServiceProvider();
        await using (secondProvider.ConfigureAwait(false))
        {
            var secondRuntime = secondProvider.GetRequiredService<ICqrsTypedRuntime>();
            Assert.That(await secondRuntime.SendAsync<CachedRequest, int>(new CachedRequest(0)).ConfigureAwait(false), Is.EqualTo(2));
            Assert.That(await secondRuntime.SendAsync<CachedRequest, int>(new CachedRequest(0)).ConfigureAwait(false), Is.EqualTo(2));
            Assert.That(secondInstances, Is.EqualTo(2));
        }
    }

    /// <summary>Polymorphic SendAsync unwraps TargetInvocationException when a cached singleton factory throws OperationCanceledException.</summary>
    [Test]
    public async Task PolymorphicSendAsync_UnwrapsTargetInvocationExceptionWhenSingletonFactoryCancels()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync().ConfigureAwait(false);

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddCqrsRequestHandler<FactoryCancelRequest, int>(
            _ =>
            {
                cts.Token.ThrowIfCancellationRequested();
                return new FactoryCancelRequestHandler();
            },
            ServiceLifetime.Singleton);

        var provider = services.BuildServiceProvider();
        await using var providerLease = provider.ConfigureAwait(false);
        var runtime = provider.GetRequiredService<ICqrsRuntime>();

        var task = runtime.SendAsync<int>(new FactoryCancelRequest(), cts.Token);
        Assert.Multiple(() =>
        {
            Assert.That(task.IsCanceled, Is.True);
            Assert.That(task.IsFaulted, Is.False);
        });
    }

    /// <summary>
    ///     Cached singleton fast paths preserve registered custom request, stream, and notification invokers
    ///     both with and without pipelines rather than bypassing directly to handler methods.
    /// </summary>
    [Test]
    public async Task CachedSingletonSlots_PreserveRegisteredCustomInvokers()
    {
        CustomInvokerProbeRegistry.Reset();

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddCqrsHandlers(new CustomInvokerProbeRegistry());
        services.AddSingleton<IPipelineBehavior<CustomInvokerPipelineRequest, string>, PrefixPipelineBehavior>();
        services.AddSingleton<IStreamPipelineBehavior<CustomInvokerPipelineStreamRequest, string>, PrefixStreamPipelineBehavior>();

        var provider = services.BuildServiceProvider();
        await using var providerLease = provider.ConfigureAwait(false);
        var typedRuntime = provider.GetRequiredService<ICqrsTypedRuntime>();

        Assert.That(await typedRuntime.SendAsync<CustomInvokerRequest, string>(new CustomInvokerRequest("a")).ConfigureAwait(false), Is.EqualTo("invoker:a"));
        Assert.That(await typedRuntime.SendAsync<string>(new CustomInvokerRequest("b")).ConfigureAwait(false), Is.EqualTo("invoker:b"));
        Assert.That(await typedRuntime.SendAsync<CustomInvokerPipelineRequest, string>(new CustomInvokerPipelineRequest("c")).ConfigureAwait(false), Is.EqualTo("pipe:invoker:c"));
        Assert.That(await typedRuntime.SendAsync<string>(new CustomInvokerPipelineRequest("d")).ConfigureAwait(false), Is.EqualTo("pipe:invoker:d"));

        Assert.That(await DrainAsync(typedRuntime.CreateStream<CustomInvokerStreamRequest, string>(new CustomInvokerStreamRequest("s1"))).ConfigureAwait(false), Is.EqualTo(["invoker:s1"]));
        Assert.That(await DrainAsync(typedRuntime.CreateStream<string>(new CustomInvokerStreamRequest("s2"))).ConfigureAwait(false), Is.EqualTo(["invoker:s2"]));
        Assert.That(await DrainAsync(typedRuntime.CreateStream<CustomInvokerPipelineStreamRequest, string>(new CustomInvokerPipelineStreamRequest("s3"))).ConfigureAwait(false), Is.EqualTo(["pipe:invoker:s3"]));
        Assert.That(await DrainAsync(typedRuntime.CreateStream<string>(new CustomInvokerPipelineStreamRequest("s4"))).ConfigureAwait(false), Is.EqualTo(["pipe:invoker:s4"]));

        await typedRuntime.PublishAsync(new CustomInvokerNotification("n1")).ConfigureAwait(false);
        await typedRuntime.PublishAsync(new CustomInvokerNotification("n2")).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(CustomInvokerProbeRegistry.RequestInvokerCalls, Is.EqualTo(2));
            Assert.That(CustomInvokerProbeRegistry.PipelineRequestInvokerCalls, Is.EqualTo(2));
            Assert.That(CustomInvokerProbeRegistry.StreamInvokerCalls, Is.EqualTo(2));
            Assert.That(CustomInvokerProbeRegistry.PipelineStreamInvokerCalls, Is.EqualTo(2));
            Assert.That(CustomInvokerProbeRegistry.NotificationInvokerCalls, Is.EqualTo(2));
        });
    }

    /// <summary>
    ///     Verifies <see cref="INotificationPublisher" /> respects its DI lifetime: Singleton publishers are cached,
    ///     while Transient and Scoped publishers are resolved fresh per call from the active provider.
    /// </summary>
    [Test]
    public async Task NotificationPublisher_RespectsDiLifetime_CachesSingletonAndResolvesTransientAndScopedFresh()
    {
        var singletonInstances = await PublishTwiceWithLifetimeAsync(ServiceLifetime.Singleton, observedIds: null)
            .ConfigureAwait(false);

        var transientObservedIds = new List<int>();
        var transientInstances = await PublishTwiceWithLifetimeAsync(ServiceLifetime.Transient, transientObservedIds)
            .ConfigureAwait(false);

        var (scopedInstances, scopedObservedIds) = await PublishAcrossTwoScopesAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(singletonInstances, Is.EqualTo(1));
            Assert.That(transientInstances, Is.EqualTo(2));
            Assert.That(transientObservedIds, Is.EqualTo([1, 2]));
            Assert.That(scopedInstances, Is.EqualTo(2));
            Assert.That(scopedObservedIds, Is.EqualTo([1, 1, 2, 2]));
        });
    }

    /// <summary>
    ///     Verifies <see cref="CqrsRuntimeFactory.CreateRuntime(IServiceProvider)" /> without <c>AddCqrsRuntime</c>
    ///     (where no <see cref="CqrsLifetimeRegistry" /> is registered) does not cache a Transient
    ///     <see cref="INotificationPublisher" /> across publishes.
    /// </summary>
    [Test]
    public async Task NotificationPublisher_WithoutLifetimeRegistry_ResolvesTransientFreshPerPublish()
    {
        var instances = 0;
        var observedIds = new List<int>();
        var services = new ServiceCollection();
        services.AddSingleton<INotificationHandler<CachedNotification>>(_ => new CachedNotificationHandler([]));
        services.AddTransient<INotificationPublisher>(_ =>
            new CountingNotificationPublisher(Interlocked.Increment(ref instances), observedIds));

        var provider = services.BuildServiceProvider();
        await using (provider.ConfigureAwait(false))
        {
            var runtime = CqrsRuntimeFactory.CreateRuntime(provider);
            await runtime.PublishAsync(new CachedNotification("d1")).ConfigureAwait(false);
            await runtime.PublishAsync(new CachedNotification("d2")).ConfigureAwait(false);
        }

        Assert.Multiple(() =>
        {
            Assert.That(instances, Is.EqualTo(2));
            Assert.That(observedIds, Is.EqualTo([1, 2]));
        });
    }

    private static async Task<int> PublishTwiceWithLifetimeAsync(
        ServiceLifetime publisherLifetime,
        List<int>? observedIds)
    {
        var instances = 0;
        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddSingleton<INotificationHandler<CachedNotification>>(_ => new CachedNotificationHandler([]));
        ((ICollection<ServiceDescriptor>)services).Add(new ServiceDescriptor(
            typeof(INotificationPublisher),
            _ => new CountingNotificationPublisher(Interlocked.Increment(ref instances), observedIds),
            publisherLifetime));

        var provider = services.BuildServiceProvider();
        await using (provider.ConfigureAwait(false))
        {
            var runtime = provider.GetRequiredService<ICqrsRuntime>();
            await runtime.PublishAsync(new CachedNotification("n1")).ConfigureAwait(false);
            await runtime.PublishAsync(new CachedNotification("n2")).ConfigureAwait(false);
        }

        return instances;
    }

    private static async Task<(int Instances, List<int> ObservedIds)> PublishAcrossTwoScopesAsync()
    {
        var instances = 0;
        var observedIds = new List<int>();
        var services = new ServiceCollection();
        services.AddScopedCqrsRuntime();
        services.AddScoped<INotificationHandler<CachedNotification>>(_ => new CachedNotificationHandler([]));
        services.AddScoped<INotificationPublisher>(_ =>
            new CountingNotificationPublisher(Interlocked.Increment(ref instances), observedIds));

        var rootProvider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        await using (rootProvider.ConfigureAwait(false))
        {
            var scopeA = rootProvider.CreateAsyncScope();
            await using (scopeA.ConfigureAwait(false))
            {
                var runtimeA = scopeA.ServiceProvider.GetRequiredService<ICqrsRuntime>();
                await runtimeA.PublishAsync(new CachedNotification("a1")).ConfigureAwait(false);
                await runtimeA.PublishAsync(new CachedNotification("a2")).ConfigureAwait(false);
            }

            var scopeB = rootProvider.CreateAsyncScope();
            await using (scopeB.ConfigureAwait(false))
            {
                var runtimeB = scopeB.ServiceProvider.GetRequiredService<ICqrsRuntime>();
                await runtimeB.PublishAsync(new CachedNotification("b1")).ConfigureAwait(false);
                await runtimeB.PublishAsync(new CachedNotification("b2")).ConfigureAwait(false);
            }
        }

        return (instances, observedIds);
    }

    /// <summary>
    ///     Verifies <see cref="CqrsDispatcher.Dispose" /> clears dense slot arrays, behavior presence caches,
    ///     and the cached resolved notification publisher.
    /// </summary>
    [Test]
    public async Task CqrsDispatcher_Dispose_ClearsInstanceCachesAndResolvedNotificationPublisher()
    {
        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddCqrsRequestHandler<CachedRequest, int>(_ => new CachedRequestHandler([]), ServiceLifetime.Singleton);
        services.AddCqrsStreamRequestHandler<CachedStreamRequest, int>(_ => new CachedStreamHandler(), ServiceLifetime.Singleton);
        services.AddCqrsNotificationHandler<CachedNotification>(_ => new CachedNotificationHandler([]), ServiceLifetime.Singleton);
        services.AddSingleton<INotificationPublisher>(_ => new CountingNotificationPublisher(1));

        var provider = services.BuildServiceProvider();
        var runtime = provider.GetRequiredService<ICqrsTypedRuntime>();

        _ = await runtime.SendAsync<CachedRequest, int>(new CachedRequest(3)).ConfigureAwait(false);
        _ = await DrainAsync(runtime.CreateStream<CachedStreamRequest, int>(new CachedStreamRequest(1))).ConfigureAwait(false);
        await runtime.PublishAsync(new CachedNotification("n")).ConfigureAwait(false);

        var dispatcherType = runtime.GetType();
        var requestPresenceCache = (IDictionary)dispatcherType
            .GetField("_requestBehaviorPresenceCache", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(runtime)!;
        var streamPresenceCache = (IDictionary)dispatcherType
            .GetField("_streamBehaviorPresenceCache", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(runtime)!;
        var resolvedPublisherField = dispatcherType
            .GetField("_resolvedNotificationPublisher", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var requestSlotsField = dispatcherType
            .GetField("_requestSlots", BindingFlags.Instance | BindingFlags.NonPublic)!;

        Assert.Multiple(() =>
        {
            Assert.That(((Array)requestSlotsField.GetValue(runtime)!).Length, Is.GreaterThan(0));
            Assert.That(requestPresenceCache.Count, Is.GreaterThan(0));
            Assert.That(streamPresenceCache.Count, Is.GreaterThan(0));
            Assert.That(resolvedPublisherField.GetValue(runtime), Is.Not.Null);
        });

        await provider.DisposeAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(((Array)requestSlotsField.GetValue(runtime)!).Length, Is.Zero);
            Assert.That(requestPresenceCache.Count, Is.Zero);
            Assert.That(streamPresenceCache.Count, Is.Zero);
            Assert.That(resolvedPublisherField.GetValue(runtime), Is.Null);
        });
    }

    /// <summary>
    ///     Verifies <see cref="CqrsLifetimeRegistry" /> fails closed without throwing when the underlying
    ///     <see cref="IServiceCollection" /> mutates concurrently during snapshot copy.
    /// </summary>
    [Test]
    public void CqrsLifetimeRegistry_WhenServiceCollectionMutatesConcurrently_ShouldFailClosed()
    {
        var mutatingServices = new ThrowingCopyServiceCollection();
        var registry = new CqrsLifetimeRegistry(mutatingServices, ServiceLifetime.Singleton);

        Assert.Multiple(() =>
        {
            Assert.That(
                registry.CanCacheSingleService(
                    typeof(IRequestHandler<CachedRequest, int>),
                    typeof(IRequestHandler<,>),
                    ServiceLifetime.Singleton),
                Is.False);
            Assert.That(
                registry.CanCacheEnumerableService(
                    typeof(INotificationHandler<CachedNotification>),
                    typeof(INotificationHandler<>),
                    ServiceLifetime.Singleton),
                Is.False);
            Assert.That(
                registry.HasAnyRegistration(
                    typeof(IPipelineBehavior<CachedRequest, int>),
                    typeof(IPipelineBehavior<,>)),
                Is.True);
        });
    }

    private static async Task<List<T>> DrainAsync<T>(IAsyncEnumerable<T> source)
    {
        var results = new List<T>();
        await foreach (var item in source.ConfigureAwait(false))
        {
            results.Add(item);
        }

        return results;
    }

    private sealed record CachedRequest(int Value) : IRequest<int>;

    private sealed record CachedNotification(string Tag) : INotification;

    private sealed record CachedStreamRequest(int Count) : IStreamRequest<int>;

    private sealed record InvokerTestNotification(string Message) : INotification;

    private sealed record SyncCancelRequest : IRequest<int>;

    private sealed record DualResponseRequest(int Value) : IRequest<int>, IRequest<string>;

    private sealed record ExplicitEnumerableNotice : INotification;

    private sealed record FactoryCancelRequest : IRequest<int>;

    private sealed record CustomInvokerRequest(string Value) : IRequest<string>;

    private sealed record CustomInvokerPipelineRequest(string Value) : IRequest<string>;

    private sealed record CustomInvokerStreamRequest(string Value) : IStreamRequest<string>;

    private sealed record CustomInvokerPipelineStreamRequest(string Value) : IStreamRequest<string>;

    private sealed record CustomInvokerNotification(string Value) : INotification;

    private sealed class CustomInvokerRequestHandler : IRequestHandler<CustomInvokerRequest, string>
    {
        /// <inheritdoc />
        public ValueTask<string> Handle(CustomInvokerRequest request, CancellationToken cancellationToken) =>
            ValueTask.FromResult("handler:" + request.Value);
    }

    private sealed class CustomInvokerPipelineRequestHandler : IRequestHandler<CustomInvokerPipelineRequest, string>
    {
        /// <inheritdoc />
        public ValueTask<string> Handle(CustomInvokerPipelineRequest request, CancellationToken cancellationToken) =>
            ValueTask.FromResult("handler:" + request.Value);
    }

    private sealed class CustomInvokerStreamHandler : IStreamRequestHandler<CustomInvokerStreamRequest, string>
    {
        /// <inheritdoc />
        public async IAsyncEnumerable<string> Handle(
            CustomInvokerStreamRequest request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            yield return "handler:" + request.Value;
        }
    }

    private sealed class CustomInvokerPipelineStreamHandler : IStreamRequestHandler<CustomInvokerPipelineStreamRequest, string>
    {
        /// <inheritdoc />
        public async IAsyncEnumerable<string> Handle(
            CustomInvokerPipelineStreamRequest request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            yield return "handler:" + request.Value;
        }
    }

    private sealed class CustomInvokerNotificationHandler : INotificationHandler<CustomInvokerNotification>
    {
        /// <inheritdoc />
        public ValueTask Handle(CustomInvokerNotification notification, CancellationToken cancellationToken) =>
            ValueTask.CompletedTask;
    }

    private sealed class PrefixPipelineBehavior : IPipelineBehavior<CustomInvokerPipelineRequest, string>
    {
        /// <inheritdoc />
        public async ValueTask<string> Handle(
            CustomInvokerPipelineRequest message,
            MessageHandlerDelegate<CustomInvokerPipelineRequest, string> next,
            CancellationToken cancellationToken)
        {
            return "pipe:" + await next(message, cancellationToken).ConfigureAwait(false);
        }
    }

    private sealed class PrefixStreamPipelineBehavior : IStreamPipelineBehavior<CustomInvokerPipelineStreamRequest, string>
    {
        /// <inheritdoc />
        public async IAsyncEnumerable<string> Handle(
            CustomInvokerPipelineStreamRequest message,
            StreamMessageHandlerDelegate<CustomInvokerPipelineStreamRequest, string> next,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await foreach (var item in next(message, cancellationToken).WithCancellation(cancellationToken).ConfigureAwait(false))
            {
                yield return "pipe:" + item;
            }
        }
    }

    /// <summary>Test registry providing custom invokers for request, stream, and notification fast-path checks.</summary>
    private sealed class CustomInvokerProbeRegistry :
        ICqrsHandlerRegistry,
        ICqrsRequestInvokerProvider,
        IEnumeratesCqrsRequestInvokerDescriptors,
        ICqrsStreamInvokerProvider,
        IEnumeratesCqrsStreamInvokerDescriptors,
        ICqrsNotificationInvokerProvider,
        IEnumeratesCqrsNotificationInvokerDescriptors
    {
        /// <summary>Gets the number of direct request custom invoker calls.</summary>
        public static int RequestInvokerCalls
        {
            get; private set;
        }

        /// <summary>Gets the number of pipelined request custom invoker calls.</summary>
        public static int PipelineRequestInvokerCalls
        {
            get; private set;
        }

        /// <summary>Gets the number of direct stream custom invoker calls.</summary>
        public static int StreamInvokerCalls
        {
            get; private set;
        }

        /// <summary>Gets the number of pipelined stream custom invoker calls.</summary>
        public static int PipelineStreamInvokerCalls
        {
            get; private set;
        }

        /// <summary>Gets the number of notification custom invoker calls.</summary>
        public static int NotificationInvokerCalls
        {
            get; private set;
        }

        /// <summary>Resets all custom invoker call counters.</summary>
        public static void Reset()
        {
            RequestInvokerCalls = 0;
            PipelineRequestInvokerCalls = 0;
            StreamInvokerCalls = 0;
            PipelineStreamInvokerCalls = 0;
            NotificationInvokerCalls = 0;
        }

        private static readonly CqrsRequestInvokerDescriptor RequestDescriptor =
            CqrsRequestInvokerDescriptor.Create<CustomInvokerRequest, string>(typeof(IRequestHandler<CustomInvokerRequest, string>), InvokeRequest);

        private static readonly CqrsRequestInvokerDescriptor PipelineRequestDescriptor =
            CqrsRequestInvokerDescriptor.Create<CustomInvokerPipelineRequest, string>(typeof(IRequestHandler<CustomInvokerPipelineRequest, string>), InvokePipelineRequest);

        private static readonly CqrsStreamInvokerDescriptor StreamDescriptor =
            CqrsStreamInvokerDescriptor.Create<CustomInvokerStreamRequest, string>(typeof(IStreamRequestHandler<CustomInvokerStreamRequest, string>), InvokeStream);

        private static readonly CqrsStreamInvokerDescriptor PipelineStreamDescriptor =
            CqrsStreamInvokerDescriptor.Create<CustomInvokerPipelineStreamRequest, string>(typeof(IStreamRequestHandler<CustomInvokerPipelineStreamRequest, string>), InvokePipelineStream);

        private static readonly CqrsNotificationInvokerDescriptor NotificationDescriptor =
            CqrsNotificationInvokerDescriptor.Create<CustomInvokerNotification>(typeof(INotificationHandler<CustomInvokerNotification>), InvokeNotification);

        private static readonly CqrsRequestInvokerDescriptorEntry[] RequestEntries =
        [
            new(typeof(CustomInvokerRequest), typeof(string), RequestDescriptor),
            new(typeof(CustomInvokerPipelineRequest), typeof(string), PipelineRequestDescriptor),
        ];

        private static readonly CqrsStreamInvokerDescriptorEntry[] StreamEntries =
        [
            new(typeof(CustomInvokerStreamRequest), typeof(string), StreamDescriptor),
            new(typeof(CustomInvokerPipelineStreamRequest), typeof(string), PipelineStreamDescriptor),
        ];

        private static readonly CqrsNotificationInvokerDescriptorEntry[] NotificationEntries =
        [
            new(typeof(CustomInvokerNotification), NotificationDescriptor),
        ];

        /// <inheritdoc />
        public void Register(IServiceCollection services, ILogger logger)
        {
            services.AddSingleton<IRequestHandler<CustomInvokerRequest, string>, CustomInvokerRequestHandler>();
            services.AddSingleton<IRequestHandler<CustomInvokerPipelineRequest, string>, CustomInvokerPipelineRequestHandler>();
            services.AddSingleton<IStreamRequestHandler<CustomInvokerStreamRequest, string>, CustomInvokerStreamHandler>();
            services.AddSingleton<IStreamRequestHandler<CustomInvokerPipelineStreamRequest, string>, CustomInvokerPipelineStreamHandler>();
            services.AddSingleton<INotificationHandler<CustomInvokerNotification>, CustomInvokerNotificationHandler>();
        }

        /// <inheritdoc />
        IReadOnlyList<CqrsRequestInvokerDescriptorEntry> IEnumeratesCqrsRequestInvokerDescriptors.GetDescriptors() => RequestEntries;

        /// <inheritdoc />
        IReadOnlyList<CqrsStreamInvokerDescriptorEntry> IEnumeratesCqrsStreamInvokerDescriptors.GetDescriptors() => StreamEntries;

        /// <inheritdoc />
        IReadOnlyList<CqrsNotificationInvokerDescriptorEntry> IEnumeratesCqrsNotificationInvokerDescriptors.GetDescriptors() => NotificationEntries;

        /// <inheritdoc />
        public bool TryGetDescriptor(Type requestType, Type responseType, out CqrsRequestInvokerDescriptor? descriptor)
        {
            if (requestType == typeof(CustomInvokerRequest) && responseType == typeof(string))
            {
                descriptor = RequestDescriptor;
                return true;
            }

            if (requestType == typeof(CustomInvokerPipelineRequest) && responseType == typeof(string))
            {
                descriptor = PipelineRequestDescriptor;
                return true;
            }

            descriptor = null;
            return false;
        }

        /// <inheritdoc />
        public bool TryGetDescriptor(Type requestType, Type responseType, out CqrsStreamInvokerDescriptor? descriptor)
        {
            if (requestType == typeof(CustomInvokerStreamRequest) && responseType == typeof(string))
            {
                descriptor = StreamDescriptor;
                return true;
            }

            if (requestType == typeof(CustomInvokerPipelineStreamRequest) && responseType == typeof(string))
            {
                descriptor = PipelineStreamDescriptor;
                return true;
            }

            descriptor = null;
            return false;
        }

        /// <inheritdoc />
        public bool TryGetDescriptor(Type notificationType, out CqrsNotificationInvokerDescriptor? descriptor)
        {
            if (notificationType == typeof(CustomInvokerNotification))
            {
                descriptor = NotificationDescriptor;
                return true;
            }

            descriptor = null;
            return false;
        }

        private static ValueTask<string> InvokeRequest(object handler, object request, CancellationToken cancellationToken)
        {
            RequestInvokerCalls++;
            return ValueTask.FromResult("invoker:" + ((CustomInvokerRequest)request).Value);
        }

        private static ValueTask<string> InvokePipelineRequest(object handler, object request, CancellationToken cancellationToken)
        {
            PipelineRequestInvokerCalls++;
            return ValueTask.FromResult("invoker:" + ((CustomInvokerPipelineRequest)request).Value);
        }

        private static async IAsyncEnumerable<string> InvokeStream(object handler, object request, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            StreamInvokerCalls++;
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            yield return "invoker:" + ((CustomInvokerStreamRequest)request).Value;
        }

        private static async IAsyncEnumerable<string> InvokePipelineStream(object handler, object request, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            PipelineStreamInvokerCalls++;
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            yield return "invoker:" + ((CustomInvokerPipelineStreamRequest)request).Value;
        }

        private static ValueTask InvokeNotification(object handler, object notification, CancellationToken cancellationToken)
        {
            NotificationInvokerCalls++;
            return ((INotificationHandler<CustomInvokerNotification>)handler).Handle(
                (CustomInvokerNotification)notification,
                cancellationToken);
        }
    }

    /// <summary>Shared notification used to verify collectible plugin invokers never pin their dynamic assembly.</summary>
    public sealed record SharedCrossAlcNotification(ICollection<string> Observed) : INotification;

    private sealed class CollectibleSharedNotificationRegistry(
        Type handlerType,
        CqrsNotificationInvokerDescriptor descriptor) :
        ICqrsHandlerRegistry,
        ICqrsNotificationInvokerProvider,
        IEnumeratesCqrsNotificationInvokerDescriptors
    {
        private readonly CqrsNotificationInvokerDescriptorEntry[] _entries =
        [
            new(typeof(SharedCrossAlcNotification), descriptor),
        ];

        /// <inheritdoc />
        public void Register(IServiceCollection services, ILogger logger)
        {
            services.AddTransient(typeof(INotificationHandler<SharedCrossAlcNotification>), handlerType);
        }

        /// <inheritdoc />
        public IReadOnlyList<CqrsNotificationInvokerDescriptorEntry> GetDescriptors() => _entries;

        /// <inheritdoc />
        public bool TryGetDescriptor(Type notificationType, out CqrsNotificationInvokerDescriptor? result)
        {
            if (notificationType == typeof(SharedCrossAlcNotification))
            {
                result = descriptor;
                return true;
            }

            result = null;
            return false;
        }
    }

    private sealed class CountingNoticeHandler(Action onHandle) : INotificationHandler<ExplicitEnumerableNotice>
    {
        public ValueTask Handle(ExplicitEnumerableNotice notification, CancellationToken cancellationToken)
        {
            onHandle();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class FactoryCancelRequestHandler : IRequestHandler<FactoryCancelRequest, int>
    {
        public ValueTask<int> Handle(FactoryCancelRequest request, CancellationToken cancellationToken) =>
            ValueTask.FromResult(0);
    }

    /// <summary>Public request used to exercise collectible ALC dispatch and unload safety.</summary>
    public sealed record CollectibleProbeRequest(int Value) : IRequest<int>;

    /// <summary>Public notification used to exercise collectible ALC dispatch and unload safety.</summary>
    public sealed record CollectibleProbeNotification(string Tag) : INotification;

    /// <summary>Public notification with observation callback used to verify polymorphic collectible ALC delivery.</summary>
    public sealed record CollectibleObservedNotification(string Tag, Action<string> OnHandled) : INotification;

    /// <summary>Public stream request used to exercise collectible ALC dispatch and unload safety.</summary>
    public sealed record CollectibleProbeStreamRequest(int Count) : IStreamRequest<int>;

    /// <summary>Public request handler used to exercise collectible ALC dispatch and unload safety.</summary>
    [CqrsHandlerLifetime(CqrsHandlerLifetime.Singleton)]
    public sealed class CollectibleProbeRequestHandler : IRequestHandler<CollectibleProbeRequest, int>
    {
        /// <inheritdoc />
        public ValueTask<int> Handle(CollectibleProbeRequest request, CancellationToken cancellationToken) =>
            ValueTask.FromResult(request.Value);
    }

    /// <summary>Public notification handler used to exercise collectible ALC dispatch and unload safety.</summary>
    [CqrsHandlerLifetime(CqrsHandlerLifetime.Singleton)]
    public sealed class CollectibleProbeNotificationHandler : INotificationHandler<CollectibleProbeNotification>
    {
        /// <inheritdoc />
        public ValueTask Handle(CollectibleProbeNotification notification, CancellationToken cancellationToken) =>
            ValueTask.CompletedTask;
    }

    /// <summary>Public notification handler that records handled tags to verify polymorphic collectible delivery.</summary>
    [CqrsHandlerLifetime(CqrsHandlerLifetime.Singleton)]
    public sealed class CollectibleObservedNotificationHandler : INotificationHandler<CollectibleObservedNotification>
    {
        /// <inheritdoc />
        public ValueTask Handle(CollectibleObservedNotification notification, CancellationToken cancellationToken)
        {
            notification.OnHandled(notification.Tag);
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>Public stream handler used to exercise collectible ALC dispatch and unload safety.</summary>
    [CqrsHandlerLifetime(CqrsHandlerLifetime.Singleton)]
    public sealed class CollectibleProbeStreamHandler : IStreamRequestHandler<CollectibleProbeStreamRequest, int>
    {
        /// <inheritdoc />
        public async IAsyncEnumerable<int> Handle(
            CollectibleProbeStreamRequest request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            for (var i = 1; i <= request.Count; i++)
            {
                await Task.Yield();
                cancellationToken.ThrowIfCancellationRequested();
                yield return i;
            }
        }
    }

    private sealed class SyncCancelRequestHandler : IRequestHandler<SyncCancelRequest, int>
    {
        public ValueTask<int> Handle(SyncCancelRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.FromResult(0);
        }
    }

    private sealed class DualResponseIntHandler : IRequestHandler<DualResponseRequest, int>
    {
        public ValueTask<int> Handle(DualResponseRequest request, CancellationToken cancellationToken) =>
            ValueTask.FromResult(request.Value * 2);
    }

    private sealed class DualResponseStringHandler : IRequestHandler<DualResponseRequest, string>
    {
        public ValueTask<string> Handle(DualResponseRequest request, CancellationToken cancellationToken) =>
            ValueTask.FromResult(string.Create(CultureInfo.InvariantCulture, $"v:{request.Value}"));
    }

    private sealed class ConstantRequestHandler(int result) : IRequestHandler<CachedRequest, int>
    {
        public ValueTask<int> Handle(CachedRequest request, CancellationToken cancellationToken) =>
            ValueTask.FromResult(result);
    }

    private sealed class CachedRequestHandler(List<string> order) : IRequestHandler<CachedRequest, int>
    {
        public ValueTask<int> Handle(CachedRequest request, CancellationToken cancellationToken)
        {
            order.Add(string.Create(CultureInfo.InvariantCulture, $"H:{request.Value}"));
            return ValueTask.FromResult(request.Value);
        }
    }

    private sealed class OrderBehavior(string name, List<string> order) : IPipelineBehavior<CachedRequest, int>
    {
        public async ValueTask<int> Handle(
            CachedRequest message,
            MessageHandlerDelegate<CachedRequest, int> next,
            CancellationToken cancellationToken)
        {
            order.Add($"{name}:before");
            var result = await next(message, cancellationToken).ConfigureAwait(false);
            order.Add($"{name}:after");
            return result;
        }
    }

    private sealed class CachedNotificationHandler(List<string> order) : INotificationHandler<CachedNotification>
    {
        public ValueTask Handle(CachedNotification notification, CancellationToken cancellationToken)
        {
            order.Add($"N:{notification.Tag}");
            return ValueTask.CompletedTask;
        }
    }

    private sealed class CachedStreamHandler : IStreamRequestHandler<CachedStreamRequest, int>
    {
        public async IAsyncEnumerable<int> Handle(
            CachedStreamRequest request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            for (var i = 1; i <= request.Count; i++)
            {
                await Task.Yield();
                cancellationToken.ThrowIfCancellationRequested();
                yield return i;
            }
        }
    }

    private sealed class PolymorphicOnlyRuntime : ICqrsRuntime
    {
        public ValueTask<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            if (request is CachedRequest cached && typeof(TResponse) == typeof(int))
                return new ValueTask<TResponse>((TResponse)(object)cached.Value);

            throw new NotSupportedException();
        }

        public ValueTask PublishAsync<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
            where TNotification : INotification => ValueTask.CompletedTask;

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            if (request is CachedStreamRequest cached && typeof(TResponse) == typeof(int))
                return (IAsyncEnumerable<TResponse>)(object)YieldRange(cached.Count);

            throw new NotSupportedException();
        }

        private static async IAsyncEnumerable<int> YieldRange(int count)
        {
            for (var i = 1; i <= count; i++)
            {
                await Task.Yield();
                yield return i;
            }
        }
    }

    private sealed class InvokerTestNotificationHandler : INotificationHandler<InvokerTestNotification>
    {
        public ValueTask Handle(InvokerTestNotification notification, CancellationToken cancellationToken) =>
            ValueTask.CompletedTask;
    }

    private sealed class TestNotificationInvokerRegistry :
        ICqrsHandlerRegistry,
        ICqrsNotificationInvokerProvider,
        IEnumeratesCqrsNotificationInvokerDescriptors
    {
        public static int Invoked
        {
            get; set;
        }

        private static readonly CqrsNotificationInvokerDescriptor Descriptor =
            CqrsNotificationInvokerDescriptor.Create<InvokerTestNotification>(
                typeof(INotificationHandler<InvokerTestNotification>),
                InvokeNotification);

        private static readonly CqrsNotificationInvokerDescriptorEntry[] Entries =
        [
            new(typeof(InvokerTestNotification), Descriptor),
        ];

        public void Register(IServiceCollection services, ILogger logger)
        {
            services.AddTransient<INotificationHandler<InvokerTestNotification>, InvokerTestNotificationHandler>();
        }

        public IReadOnlyList<CqrsNotificationInvokerDescriptorEntry> GetDescriptors() => Entries;

        public bool TryGetDescriptor(Type notificationType, out CqrsNotificationInvokerDescriptor? descriptor)
        {
            if (notificationType == typeof(InvokerTestNotification))
            {
                descriptor = Descriptor;
                return true;
            }

            descriptor = null;
            return false;
        }

        private static ValueTask InvokeNotification(object handler, object notification, CancellationToken cancellationToken)
        {
            Invoked++;
            return ((INotificationHandler<InvokerTestNotification>)handler).Handle(
                (InvokerTestNotification)notification,
                cancellationToken);
        }
    }

    /// <summary>Notification publisher double recording which instance handled each publish call.</summary>
    private sealed class CountingNotificationPublisher(int instanceId, List<int>? observedIds = null)
        : INotificationPublisher
    {
        /// <inheritdoc />
        public async ValueTask PublishAsync<TNotification>(
            NotificationPublishContext<TNotification> context,
            CancellationToken cancellationToken = default)
            where TNotification : INotification
        {
            observedIds?.Add(instanceId);
            foreach (var handler in context.Handlers)
            {
                await context.InvokeHandlerAsync(handler, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>Service collection stub simulating sustained concurrent modification during snapshot copy.</summary>
    private sealed class ThrowingCopyServiceCollection : List<ServiceDescriptor>, IServiceCollection
    {
        /// <summary>Initializes the stub with a single handler descriptor so snapshot copy is exercised.</summary>
        public ThrowingCopyServiceCollection()
        {
            Add(ServiceDescriptor.Singleton<IRequestHandler<CachedRequest, int>, CachedRequestHandler>());
        }

        /// <inheritdoc />
        void ICollection<ServiceDescriptor>.CopyTo(ServiceDescriptor[] array, int arrayIndex)
        {
            throw new InvalidOperationException("Simulated concurrent modification of IServiceCollection.");
        }
    }
}
