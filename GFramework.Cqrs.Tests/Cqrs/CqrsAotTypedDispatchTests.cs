// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Architectures;
using GFramework.Cqrs;
using GFramework.Cqrs.Abstractions.Cqrs;

namespace GFramework.Cqrs.Tests.Cqrs;

/// <summary>
///     验证 CQRS 强类型分发路径、值类型消息、显式 <see cref="IEnumerable{T}" /> 生命周期检测与
///     <see cref="CqrsRuntimeModule" /> 的无反射 AOT 友好重载。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class CqrsAotTypedDispatchTests
{
    /// <summary>
    ///     验证 <see cref="ICqrsTypedRuntime.SendAsync{TRequest, TResponse}" /> 在 Singleton、Transient、
    ///     无生命周期快照以及值类型请求场景下均可正确分发。
    /// </summary>
    [Test]
    public async Task TypedRuntime_SendAsync_StructAndTransientHandlers_ShouldDispatchWithoutReflection()
    {
        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddTransient<IRequestHandler<StructPingRequest, int>, StructPingHandler>();
        services.AddCqrsPipelineBehavior<StructPingIncrementBehavior>(ServiceLifetime.Transient);

        await using var provider = services.BuildServiceProvider();
        var typedRuntime = provider.GetRequiredService<ICqrsTypedRuntime>();

        var first = await typedRuntime.SendAsync<StructPingRequest, int>(new StructPingRequest(10)).ConfigureAwait(false);
        var second = await typedRuntime.SendAsync<StructPingRequest, int>(new StructPingRequest(20)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(11));
            Assert.That(second, Is.EqualTo(21));
        });
    }

    /// <summary>
    ///     验证通过 <see cref="CqrsRuntimeFactory.CreateRuntime(IServiceProvider, GFramework.Cqrs.Notification.INotificationPublisher?)" />
    ///     创建的无快照 runtime 在强类型请求、流与通知路径下保持按次解析与正确行为。
    /// </summary>
    [Test]
    public async Task DirectFactoryRuntime_TypedPaths_ShouldSupportRequestsStreamsAndNotifications()
    {
        var services = new ServiceCollection();
        services.AddTransient<IRequestHandler<StructPingRequest, int>, StructPingHandler>();
        services.AddTransient<IStreamRequestHandler<StructRangeStream, int>, StructRangeStreamHandler>();
        services.AddCqrsStreamPipelineBehavior<StructRangeDoubleBehavior>(ServiceLifetime.Transient);
        var counter = new NotificationCounter();
        services.AddSingleton(counter);
        services.AddTransient<INotificationHandler<StructPingNotification>, StructPingNotificationHandler>();

        await using var provider = services.BuildServiceProvider();
        var typedRuntime = (ICqrsTypedRuntime)CqrsRuntimeFactory.CreateRuntime(provider);

        var response = await typedRuntime.SendAsync<StructPingRequest, int>(new StructPingRequest(5)).ConfigureAwait(false);
        var items = new List<int>();
        await foreach (var item in typedRuntime.CreateStream<StructRangeStream, int>(new StructRangeStream(3)).ConfigureAwait(false))
        {
            items.Add(item);
        }

        await typedRuntime.PublishAsync(new StructPingNotification(4)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(response, Is.EqualTo(5));
            Assert.That(items, Is.EqualTo([0, 2, 4]));
            Assert.That(counter.Total, Is.EqualTo(4));
        });
    }

    /// <summary>
    ///     验证容器显式注册 <see cref="IEnumerable{T}" /> 行为工厂时，生命周期快照无需 <c>MakeGenericType</c>
    ///     也能正确识别并禁止错误缓存瞬态行为序列。
    /// </summary>
    [Test]
    public async Task ExplicitEnumerableBehaviorRegistration_ShouldNotBeCachedAsSingleton()
    {
        var invocationCount = 0;
        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddSingleton<IRequestHandler<StructPingRequest, int>, StructPingHandler>();
        services.AddTransient<IEnumerable<IPipelineBehavior<StructPingRequest, int>>>(_ =>
        {
            invocationCount++;
            return [new StructPingIncrementBehavior()];
        });

        await using var provider = services.BuildServiceProvider();
        var typedRuntime = provider.GetRequiredService<ICqrsTypedRuntime>();

        var first = await typedRuntime.SendAsync<StructPingRequest, int>(new StructPingRequest(1)).ConfigureAwait(false);
        var second = await typedRuntime.SendAsync<StructPingRequest, int>(new StructPingRequest(2)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(2));
            Assert.That(second, Is.EqualTo(3));
            Assert.That(invocationCount, Is.GreaterThanOrEqualTo(2));
        });
    }

    /// <summary>
    ///     验证 <see cref="CqrsRuntimeModule" /> 的无参构造函数与 <see cref="ICqrsHandlerRegistry" /> 构造函数
    ///     可在不触发程序集反射扫描的情况下完成组合根注册。
    /// </summary>
    [Test]
    public async Task CqrsRuntimeModule_WithExplicitRegistry_ShouldRegisterWithoutAssemblyScanning()
    {
        var services = new ServiceCollection();
        services.AddModule(new CqrsRuntimeModule(new AotManualRegistry()));

        await using var provider = services.BuildServiceProvider();
        var typedRuntime = provider.GetRequiredService<ICqrsTypedRuntime>();
        var result = await typedRuntime.SendAsync<StructPingRequest, int>(new StructPingRequest(41)).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo(41));
    }

    /// <summary>
    ///     验证 <see cref="CqrsRuntimeModule()" /> 无参构造函数可仅安装运行时。
    /// </summary>
    [Test]
    public async Task CqrsRuntimeModule_Parameterless_ShouldRegisterRuntimeOnly()
    {
        var services = new ServiceCollection();
        services.AddModule(new CqrsRuntimeModule());
        services.AddSingleton<IRequestHandler<StructPingRequest, int>, StructPingHandler>();

        await using var provider = services.BuildServiceProvider();
        var runtime = provider.GetRequiredService<ICqrsTypedRuntime>();
        var result = await runtime.SendAsync<StructPingRequest, int>(new StructPingRequest(7)).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo(7));
    }

    /// <summary>
    ///     验证显式强类型注册 API（<c>AddCqrsRequestHandler</c> / <c>AddCqrsStreamRequestHandler</c> /
    ///     <c>AddCqrsNotificationHandler</c>）在多态 <see cref="ICqrsRuntime" /> 与强类型
    ///     <see cref="ICqrsTypedRuntime" /> 两条分发路径下均无需反射即可正确工作。
    /// </summary>
    [Test]
    public async Task ExplicitTypedHandlerRegistration_ShouldSupportBothPolymorphicAndTypedDispatchWithoutReflection()
    {
        var counter = new NotificationCounter();
        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddSingleton(counter);
        services.AddCqrsRequestHandler<StructPingRequest, int, StructPingHandler>(ServiceLifetime.Singleton);
        services.AddCqrsStreamRequestHandler<StructRangeStream, int, StructRangeStreamHandler>(ServiceLifetime.Singleton);
        services.AddCqrsNotificationHandler<StructPingNotification, StructPingNotificationHandler>(ServiceLifetime.Singleton);

        await using var provider = services.BuildServiceProvider();
        var runtime = provider.GetRequiredService<ICqrsRuntime>();

        IRequest<int> polymorphicRequest = new StructPingRequest(21);
        IStreamRequest<int> polymorphicStream = new StructRangeStream(3);
        INotification polymorphicNotification = new StructPingNotification(9);

        var response = await runtime.SendAsync(polymorphicRequest).ConfigureAwait(false);
        var streamItems = await CollectStreamAsync(runtime.CreateStream(polymorphicStream)).ConfigureAwait(false);
        await runtime.PublishAsync(polymorphicNotification).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(response, Is.EqualTo(21));
            Assert.That(streamItems, Is.EqualTo([0, 1, 2]));
            Assert.That(counter.Total, Is.EqualTo(9));
        });
    }

    /// <summary>
    ///     验证未通过 AOT 安全注册入口登记的请求/流类型在多态分发时显式抛出诊断异常，不再静默回退到运行时反射。
    /// </summary>
    [Test]
    public async Task PolymorphicDispatch_WithoutAotRegistrationBinding_ShouldThrowClearInvalidOperationException()
    {
        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddTransient<IRequestHandler<UnregisteredBindingRequest, int>, UnregisteredBindingRequestHandler>();
        services.AddTransient<IStreamRequestHandler<UnregisteredBindingStream, int>, UnregisteredBindingStreamHandler>();

        await using var provider = services.BuildServiceProvider();
        var runtime = provider.GetRequiredService<ICqrsRuntime>();

        var requestEx = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await runtime.SendAsync<int>(new UnregisteredBindingRequest()).ConfigureAwait(false)).ConfigureAwait(false);
        var streamEx = Assert.Throws<InvalidOperationException>(() =>
            _ = runtime.CreateStream<int>(new UnregisteredBindingStream()));

        Assert.Multiple(() =>
        {
            Assert.That(requestEx!.Message, Does.Contain("No AOT-safe CQRS request dispatch binding"));
            Assert.That(streamEx!.Message, Does.Contain("No AOT-safe CQRS stream dispatch binding"));
        });
    }

    /// <summary>
    ///     验证当仅注册具体 handler 类型并配套自定义 <see cref="CqrsRequestInvokerDescriptor" /> /
    ///     <see cref="CqrsStreamInvokerDescriptor" /> 时，缓存的 Singleton 强类型槽位可以正确解析、缓存并分发请求与流。
    /// </summary>
    [Test]
    public async Task TypedRuntime_ConcreteOnlyHandlersWithCustomInvokers_CachedSingleton_ShouldDispatchRequestsAndStreams()
    {
        ConcreteSingletonInvokerRegistry.Reset();

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddCqrsHandlers(new ConcreteSingletonInvokerRegistry());

        var provider = services.BuildServiceProvider();
        await using var providerLease = provider.ConfigureAwait(false);
        var typedRuntime = provider.GetRequiredService<ICqrsTypedRuntime>();
        var directRuntime = (ICqrsDirectDispatchRuntime)typedRuntime;

        var firstResponse = await typedRuntime
            .SendAsync<ConcreteSingletonRequest, string>(new ConcreteSingletonRequest("alpha"))
            .ConfigureAwait(false);
        var secondResponse = await typedRuntime
            .SendAsync<ConcreteSingletonRequest, string>(new ConcreteSingletonRequest("beta"))
            .ConfigureAwait(false);

        var firstStream = await CollectStreamAsync(
            typedRuntime.CreateStream<ConcreteSingletonStream, int>(new ConcreteSingletonStream(2)))
            .ConfigureAwait(false);
        var secondStream = await CollectStreamAsync(
            typedRuntime.CreateStream<ConcreteSingletonStream, int>(new ConcreteSingletonStream(3)))
            .ConfigureAwait(false);

        var hasCachedRequestSlot = directRuntime.TryGetDirectRequestDelegate<ConcreteSingletonRequest, string>(out _);
        var hasCachedStreamSlot = directRuntime.TryGetDirectStreamDelegate<ConcreteSingletonStream, int>(out _);
        var requestHandler = provider.GetRequiredService<ConcreteSingletonRequestHandler>();
        var streamHandler = provider.GetRequiredService<ConcreteSingletonStreamHandler>();

        Assert.Multiple(() =>
        {
            Assert.That(provider.GetService<IRequestHandler<ConcreteSingletonRequest, string>>(), Is.Null);
            Assert.That(provider.GetService<IStreamRequestHandler<ConcreteSingletonStream, int>>(), Is.Null);
            Assert.That(firstResponse, Is.EqualTo("concrete-singleton:alpha"));
            Assert.That(secondResponse, Is.EqualTo("concrete-singleton:beta"));
            Assert.That(firstStream, Is.EqualTo([10, 11]));
            Assert.That(secondStream, Is.EqualTo([10, 11, 12]));
            Assert.That(hasCachedRequestSlot, Is.True);
            Assert.That(hasCachedStreamSlot, Is.True);
            Assert.That(requestHandler.CallCount, Is.EqualTo(2));
            Assert.That(streamHandler.CallCount, Is.EqualTo(2));
            Assert.That(ConcreteSingletonInvokerRegistry.RequestInvokerCalls, Is.EqualTo(2));
            Assert.That(ConcreteSingletonInvokerRegistry.StreamInvokerCalls, Is.EqualTo(2));
        });
    }

    /// <summary>
    ///     验证当仅注册 Transient 具体 handler 类型并配套自定义 invoker 描述符时，未缓存的强类型路径（含 Transient 槽位与
    ///     <see cref="CqrsRuntimeFactory.CreateRuntime(IServiceProvider, GFramework.Cqrs.Notification.INotificationPublisher?)" />
    ///     无快照运行时）均可按 <c>binding.HandlerType</c> 正确解析并保留每次调用独立实例语义。
    /// </summary>
    [Test]
    public async Task TypedRuntime_ConcreteOnlyHandlersWithCustomInvokers_UncachedTransientAndFactory_ShouldDispatchRequestsAndStreams()
    {
        ConcreteTransientInvokerRegistry.Reset();

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddCqrsHandlers(new ConcreteTransientInvokerRegistry());
        services.AddCqrsPipelineBehavior<ConcreteTransientRequestBehavior>(ServiceLifetime.Transient);
        services.AddCqrsStreamPipelineBehavior<ConcreteTransientStreamBehavior>(ServiceLifetime.Transient);

        var provider = services.BuildServiceProvider();
        await using var providerLease = provider.ConfigureAwait(false);
        var typedRuntime = provider.GetRequiredService<ICqrsTypedRuntime>();
        var factoryRuntime = (ICqrsTypedRuntime)CqrsRuntimeFactory.CreateRuntime(provider);

        var firstResponse = await typedRuntime
            .SendAsync<ConcreteTransientRequest, string>(new ConcreteTransientRequest("one"))
            .ConfigureAwait(false);
        var secondResponse = await typedRuntime
            .SendAsync<ConcreteTransientRequest, string>(new ConcreteTransientRequest("two"))
            .ConfigureAwait(false);
        var factoryResponse = await factoryRuntime
            .SendAsync<ConcreteTransientRequest, string>(new ConcreteTransientRequest("three"))
            .ConfigureAwait(false);

        var firstStream = await CollectStreamAsync(
            typedRuntime.CreateStream<ConcreteTransientStream, int>(new ConcreteTransientStream(2)))
            .ConfigureAwait(false);
        var secondStream = await CollectStreamAsync(
            typedRuntime.CreateStream<ConcreteTransientStream, int>(new ConcreteTransientStream(2)))
            .ConfigureAwait(false);
        var factoryStream = await CollectStreamAsync(
            factoryRuntime.CreateStream<ConcreteTransientStream, int>(new ConcreteTransientStream(2)))
            .ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(provider.GetService<IRequestHandler<ConcreteTransientRequest, string>>(), Is.Null);
            Assert.That(provider.GetService<IStreamRequestHandler<ConcreteTransientStream, int>>(), Is.Null);
            Assert.That(firstResponse, Is.EqualTo("pipe:concrete-transient#1:one"));
            Assert.That(secondResponse, Is.EqualTo("pipe:concrete-transient#2:two"));
            Assert.That(factoryResponse, Is.EqualTo("pipe:concrete-transient#3:three"));
            Assert.That(firstStream, Is.EqualTo([200, 202]));
            Assert.That(secondStream, Is.EqualTo([400, 402]));
            Assert.That(factoryStream, Is.EqualTo([600, 602]));
            Assert.That(ConcreteTransientInvokerRegistry.RequestInvokerCalls, Is.EqualTo(3));
            Assert.That(ConcreteTransientInvokerRegistry.StreamInvokerCalls, Is.EqualTo(3));
        });
    }

    /// <summary>
    ///     验证当自定义 invoker 描述符声明了具体 handler 类型但容器仅注册接口服务时，缓存与未缓存强类型路径均可安全回退到接口解析。
    /// </summary>
    [Test]
    public async Task TypedRuntime_CustomInvokerWithConcreteHandlerType_WhenOnlyInterfaceRegistered_ShouldFallbackToInterface()
    {
        ConcreteFallbackInvokerRegistry.Reset();

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddCqrsHandlers(new ConcreteFallbackInvokerRegistry());

        var provider = services.BuildServiceProvider();
        await using var providerLease = provider.ConfigureAwait(false);
        var typedRuntime = provider.GetRequiredService<ICqrsTypedRuntime>();
        var factoryRuntime = (ICqrsTypedRuntime)CqrsRuntimeFactory.CreateRuntime(provider);

        var cachedResponse = await typedRuntime
            .SendAsync<ConcreteFallbackRequest, string>(new ConcreteFallbackRequest("cached"))
            .ConfigureAwait(false);
        var uncachedResponse = await factoryRuntime
            .SendAsync<ConcreteFallbackRequest, string>(new ConcreteFallbackRequest("uncached"))
            .ConfigureAwait(false);

        var cachedStream = await CollectStreamAsync(
            typedRuntime.CreateStream<ConcreteFallbackStream, int>(new ConcreteFallbackStream(2)))
            .ConfigureAwait(false);
        var uncachedStream = await CollectStreamAsync(
            factoryRuntime.CreateStream<ConcreteFallbackStream, int>(new ConcreteFallbackStream(2)))
            .ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(provider.GetService<ConcreteFallbackRequestHandler>(), Is.Null);
            Assert.That(provider.GetService<ConcreteFallbackStreamHandler>(), Is.Null);
            Assert.That(cachedResponse, Is.EqualTo("fallback:cached"));
            Assert.That(uncachedResponse, Is.EqualTo("fallback:uncached"));
            Assert.That(cachedStream, Is.EqualTo([1, 2]));
            Assert.That(uncachedStream, Is.EqualTo([1, 2]));
            Assert.That(ConcreteFallbackInvokerRegistry.RequestInvokerCalls, Is.EqualTo(2));
            Assert.That(ConcreteFallbackInvokerRegistry.StreamInvokerCalls, Is.EqualTo(2));
        });
    }

    /// <summary>Enumerates an asynchronous stream into a list without capturing the synchronization context.</summary>
    /// <typeparam name="T">The stream element type.</typeparam>
    /// <param name="stream">The stream sequence to drain.</param>
    /// <returns>All items yielded by <paramref name="stream" /> in order.</returns>
    private static async Task<List<T>> CollectStreamAsync<T>(IAsyncEnumerable<T> stream)
    {
        var items = new List<T>();
        await foreach (var item in stream.ConfigureAwait(false))
        {
            items.Add(item);
        }

        return items;
    }

    private readonly record struct StructPingRequest(int Value) : IRequest<int>;

    private readonly record struct StructRangeStream(int Count) : IStreamRequest<int>;

    private readonly record struct StructPingNotification(int Delta) : INotification;

    private sealed record UnregisteredBindingRequest : IRequest<int>;

    private sealed record UnregisteredBindingStream : IStreamRequest<int>;

    private sealed class UnregisteredBindingRequestHandler : IRequestHandler<UnregisteredBindingRequest, int>
    {
        /// <inheritdoc />
        public ValueTask<int> Handle(UnregisteredBindingRequest request, CancellationToken cancellationToken) =>
            ValueTask.FromResult(1);
    }

    private sealed class UnregisteredBindingStreamHandler : IStreamRequestHandler<UnregisteredBindingStream, int>
    {
        /// <inheritdoc />
        public async IAsyncEnumerable<int> Handle(
            UnregisteredBindingStream request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.CompletedTask.ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            yield return 1;
        }
    }

    /// <summary>Request payload used to verify cached concrete-only handler dispatch with a custom invoker.</summary>
    private sealed record ConcreteSingletonRequest(string Payload) : IRequest<string>;

    /// <summary>Stream payload used to verify cached concrete-only stream handler dispatch with a custom invoker.</summary>
    private sealed record ConcreteSingletonStream(int Count) : IStreamRequest<int>;

    /// <summary>Request payload used to verify uncached concrete-only handler dispatch with a custom invoker.</summary>
    private sealed record ConcreteTransientRequest(string Payload) : IRequest<string>;

    /// <summary>Stream payload used to verify uncached concrete-only stream handler dispatch with a custom invoker.</summary>
    private sealed record ConcreteTransientStream(int Count) : IStreamRequest<int>;

    /// <summary>Request payload used to verify interface fallback when a custom invoker specifies a concrete handler type.</summary>
    private sealed record ConcreteFallbackRequest(string Payload) : IRequest<string>;

    /// <summary>Stream payload used to verify interface fallback when a custom invoker specifies a concrete handler type.</summary>
    private sealed record ConcreteFallbackStream(int Count) : IStreamRequest<int>;

    /// <summary>Singleton concrete request handler registered only under its concrete type.</summary>
    private sealed class ConcreteSingletonRequestHandler : IRequestHandler<ConcreteSingletonRequest, string>
    {
        /// <summary>Gets the number of invocations processed by this handler instance.</summary>
        public int CallCount
        {
            get; private set;
        }

        /// <inheritdoc />
        public ValueTask<string> Handle(ConcreteSingletonRequest request, CancellationToken cancellationToken)
        {
            CallCount++;
            return ValueTask.FromResult($"concrete-singleton:{request.Payload}");
        }
    }

    /// <summary>Singleton concrete stream handler registered only under its concrete type.</summary>
    private sealed class ConcreteSingletonStreamHandler : IStreamRequestHandler<ConcreteSingletonStream, int>
    {
        /// <summary>Gets the number of streams created by this handler instance.</summary>
        public int CallCount
        {
            get; private set;
        }

        /// <inheritdoc />
        public async IAsyncEnumerable<int> Handle(
            ConcreteSingletonStream request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            CallCount++;
            for (var i = 0; i < request.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Task.Yield();
                yield return 10 + i;
            }
        }
    }

    /// <summary>Transient concrete request handler that records a monotonically increasing instance identifier.</summary>
    private sealed class ConcreteTransientRequestHandler : IRequestHandler<ConcreteTransientRequest, string>
    {
        private static int _nextId;
        private readonly int _instanceId = Interlocked.Increment(ref _nextId);

        /// <summary>Resets the instance sequence counter between test runs.</summary>
        public static void ResetCounter() => Volatile.Write(ref _nextId, 0);

        /// <inheritdoc />
        public ValueTask<string> Handle(ConcreteTransientRequest request, CancellationToken cancellationToken) =>
            ValueTask.FromResult(
                $"concrete-transient#{_instanceId.ToString(System.Globalization.CultureInfo.InvariantCulture)}:{request.Payload}");
    }

    /// <summary>Transient concrete stream handler that offsets yielded values by its unique instance identifier.</summary>
    private sealed class ConcreteTransientStreamHandler : IStreamRequestHandler<ConcreteTransientStream, int>
    {
        private static int _nextId;
        private readonly int _instanceId = Interlocked.Increment(ref _nextId);

        /// <summary>Resets the instance sequence counter between test runs.</summary>
        public static void ResetCounter() => Volatile.Write(ref _nextId, 0);

        /// <inheritdoc />
        public async IAsyncEnumerable<int> Handle(
            ConcreteTransientStream request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var baseOffset = _instanceId * 100;
            for (var i = 0; i < request.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Task.Yield();
                yield return baseOffset + i;
            }
        }
    }

    /// <summary>Transient pipeline behavior verifying uncached concrete handler dispatch composes with behaviors.</summary>
    private sealed class ConcreteTransientRequestBehavior : IPipelineBehavior<ConcreteTransientRequest, string>
    {
        /// <inheritdoc />
        public async ValueTask<string> Handle(
            ConcreteTransientRequest message,
            MessageHandlerDelegate<ConcreteTransientRequest, string> next,
            CancellationToken cancellationToken)
        {
            var response = await next(message, cancellationToken).ConfigureAwait(false);
            return "pipe:" + response;
        }
    }

    /// <summary>Transient stream pipeline behavior doubling streamed items from uncached concrete handlers.</summary>
    private sealed class ConcreteTransientStreamBehavior : IStreamPipelineBehavior<ConcreteTransientStream, int>
    {
        /// <inheritdoc />
        public async IAsyncEnumerable<int> Handle(
            ConcreteTransientStream message,
            StreamMessageHandlerDelegate<ConcreteTransientStream, int> next,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await foreach (var item in next(message, cancellationToken).WithCancellation(cancellationToken).ConfigureAwait(false))
            {
                yield return item * 2;
            }
        }
    }

    /// <summary>Request handler registered only by its interface while targeted by a concrete-typed descriptor.</summary>
    private sealed class ConcreteFallbackRequestHandler : IRequestHandler<ConcreteFallbackRequest, string>
    {
        /// <inheritdoc />
        public ValueTask<string> Handle(ConcreteFallbackRequest request, CancellationToken cancellationToken) =>
            ValueTask.FromResult($"fallback:{request.Payload}");
    }

    /// <summary>Stream handler registered only by its interface while targeted by a concrete-typed descriptor.</summary>
    private sealed class ConcreteFallbackStreamHandler : IStreamRequestHandler<ConcreteFallbackStream, int>
    {
        /// <inheritdoc />
        public async IAsyncEnumerable<int> Handle(
            ConcreteFallbackStream request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            for (var i = 1; i <= request.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Task.Yield();
                yield return i;
            }
        }
    }

    /// <summary>Test registry registering singleton concrete handlers without interface registrations.</summary>
    private sealed class ConcreteSingletonInvokerRegistry :
        ICqrsHandlerRegistry,
        ICqrsRequestInvokerProvider,
        IEnumeratesCqrsRequestInvokerDescriptors,
        ICqrsStreamInvokerProvider,
        IEnumeratesCqrsStreamInvokerDescriptors
    {
        private static readonly CqrsRequestInvokerDescriptor RequestDescriptor =
            CqrsRequestInvokerDescriptor.Create<ConcreteSingletonRequest, string>(typeof(ConcreteSingletonRequestHandler), InvokeRequest);

        private static readonly CqrsStreamInvokerDescriptor StreamDescriptor =
            CqrsStreamInvokerDescriptor.Create<ConcreteSingletonStream, int>(typeof(ConcreteSingletonStreamHandler), InvokeStream);

        private static readonly CqrsRequestInvokerDescriptorEntry[] RequestEntries =
        [
            new(typeof(ConcreteSingletonRequest), typeof(string), RequestDescriptor),
        ];

        private static readonly CqrsStreamInvokerDescriptorEntry[] StreamEntries =
        [
            new(typeof(ConcreteSingletonStream), typeof(int), StreamDescriptor),
        ];

        /// <summary>Gets the number of custom request invoker executions.</summary>
        public static int RequestInvokerCalls
        {
            get; private set;
        }

        /// <summary>Gets the number of custom stream invoker executions.</summary>
        public static int StreamInvokerCalls
        {
            get; private set;
        }

        /// <summary>Resets all invocation counters for this registry.</summary>
        public static void Reset()
        {
            RequestInvokerCalls = 0;
            StreamInvokerCalls = 0;
        }

        /// <inheritdoc />
        public void Register(IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger)
        {
            services.AddSingleton<ConcreteSingletonRequestHandler>();
            services.AddSingleton<ConcreteSingletonStreamHandler>();
        }

        /// <inheritdoc />
        IReadOnlyList<CqrsRequestInvokerDescriptorEntry> IEnumeratesCqrsRequestInvokerDescriptors.GetDescriptors() => RequestEntries;

        /// <inheritdoc />
        IReadOnlyList<CqrsStreamInvokerDescriptorEntry> IEnumeratesCqrsStreamInvokerDescriptors.GetDescriptors() => StreamEntries;

        /// <inheritdoc />
        public bool TryGetDescriptor(Type requestType, Type responseType, out CqrsRequestInvokerDescriptor? descriptor)
        {
            if (requestType == typeof(ConcreteSingletonRequest) && responseType == typeof(string))
            {
                descriptor = RequestDescriptor;
                return true;
            }

            descriptor = null;
            return false;
        }

        /// <inheritdoc />
        public bool TryGetDescriptor(Type requestType, Type responseType, out CqrsStreamInvokerDescriptor? descriptor)
        {
            if (requestType == typeof(ConcreteSingletonStream) && responseType == typeof(int))
            {
                descriptor = StreamDescriptor;
                return true;
            }

            descriptor = null;
            return false;
        }

        /// <summary>Invokes the concrete singleton request handler and increments the probe counter.</summary>
        private static ValueTask<string> InvokeRequest(object handler, object request, CancellationToken cancellationToken)
        {
            RequestInvokerCalls++;
            return ((ConcreteSingletonRequestHandler)handler).Handle((ConcreteSingletonRequest)request, cancellationToken);
        }

        /// <summary>Invokes the concrete singleton stream handler and increments the probe counter.</summary>
        private static IAsyncEnumerable<int> InvokeStream(object handler, object request, CancellationToken cancellationToken)
        {
            StreamInvokerCalls++;
            return ((ConcreteSingletonStreamHandler)handler).Handle((ConcreteSingletonStream)request, cancellationToken);
        }
    }

    /// <summary>Test registry registering transient concrete handlers without interface registrations.</summary>
    private sealed class ConcreteTransientInvokerRegistry :
        ICqrsHandlerRegistry,
        ICqrsRequestInvokerProvider,
        IEnumeratesCqrsRequestInvokerDescriptors,
        ICqrsStreamInvokerProvider,
        IEnumeratesCqrsStreamInvokerDescriptors
    {
        private static readonly CqrsRequestInvokerDescriptor RequestDescriptor =
            CqrsRequestInvokerDescriptor.Create<ConcreteTransientRequest, string>(typeof(ConcreteTransientRequestHandler), InvokeRequest);

        private static readonly CqrsStreamInvokerDescriptor StreamDescriptor =
            CqrsStreamInvokerDescriptor.Create<ConcreteTransientStream, int>(typeof(ConcreteTransientStreamHandler), InvokeStream);

        private static readonly CqrsRequestInvokerDescriptorEntry[] RequestEntries =
        [
            new(typeof(ConcreteTransientRequest), typeof(string), RequestDescriptor),
        ];

        private static readonly CqrsStreamInvokerDescriptorEntry[] StreamEntries =
        [
            new(typeof(ConcreteTransientStream), typeof(int), StreamDescriptor),
        ];

        /// <summary>Gets the number of custom request invoker executions.</summary>
        public static int RequestInvokerCalls
        {
            get; private set;
        }

        /// <summary>Gets the number of custom stream invoker executions.</summary>
        public static int StreamInvokerCalls
        {
            get; private set;
        }

        /// <summary>Resets all invocation and instance counters for this registry.</summary>
        public static void Reset()
        {
            RequestInvokerCalls = 0;
            StreamInvokerCalls = 0;
            ConcreteTransientRequestHandler.ResetCounter();
            ConcreteTransientStreamHandler.ResetCounter();
        }

        /// <inheritdoc />
        public void Register(IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger)
        {
            services.AddTransient<ConcreteTransientRequestHandler>();
            services.AddTransient<ConcreteTransientStreamHandler>();
        }

        /// <inheritdoc />
        IReadOnlyList<CqrsRequestInvokerDescriptorEntry> IEnumeratesCqrsRequestInvokerDescriptors.GetDescriptors() => RequestEntries;

        /// <inheritdoc />
        IReadOnlyList<CqrsStreamInvokerDescriptorEntry> IEnumeratesCqrsStreamInvokerDescriptors.GetDescriptors() => StreamEntries;

        /// <inheritdoc />
        public bool TryGetDescriptor(Type requestType, Type responseType, out CqrsRequestInvokerDescriptor? descriptor)
        {
            if (requestType == typeof(ConcreteTransientRequest) && responseType == typeof(string))
            {
                descriptor = RequestDescriptor;
                return true;
            }

            descriptor = null;
            return false;
        }

        /// <inheritdoc />
        public bool TryGetDescriptor(Type requestType, Type responseType, out CqrsStreamInvokerDescriptor? descriptor)
        {
            if (requestType == typeof(ConcreteTransientStream) && responseType == typeof(int))
            {
                descriptor = StreamDescriptor;
                return true;
            }

            descriptor = null;
            return false;
        }

        /// <summary>Invokes the concrete transient request handler and increments the probe counter.</summary>
        private static ValueTask<string> InvokeRequest(object handler, object request, CancellationToken cancellationToken)
        {
            RequestInvokerCalls++;
            return ((ConcreteTransientRequestHandler)handler).Handle((ConcreteTransientRequest)request, cancellationToken);
        }

        /// <summary>Invokes the concrete transient stream handler and increments the probe counter.</summary>
        private static IAsyncEnumerable<int> InvokeStream(object handler, object request, CancellationToken cancellationToken)
        {
            StreamInvokerCalls++;
            return ((ConcreteTransientStreamHandler)handler).Handle((ConcreteTransientStream)request, cancellationToken);
        }
    }

    /// <summary>Test registry providing concrete-typed descriptors while registering only the handler interfaces in DI.</summary>
    private sealed class ConcreteFallbackInvokerRegistry :
        ICqrsHandlerRegistry,
        ICqrsRequestInvokerProvider,
        IEnumeratesCqrsRequestInvokerDescriptors,
        ICqrsStreamInvokerProvider,
        IEnumeratesCqrsStreamInvokerDescriptors
    {
        private static readonly CqrsRequestInvokerDescriptor RequestDescriptor =
            CqrsRequestInvokerDescriptor.Create<ConcreteFallbackRequest, string>(typeof(ConcreteFallbackRequestHandler), InvokeRequest);

        private static readonly CqrsStreamInvokerDescriptor StreamDescriptor =
            CqrsStreamInvokerDescriptor.Create<ConcreteFallbackStream, int>(typeof(ConcreteFallbackStreamHandler), InvokeStream);

        private static readonly CqrsRequestInvokerDescriptorEntry[] RequestEntries =
        [
            new(typeof(ConcreteFallbackRequest), typeof(string), RequestDescriptor),
        ];

        private static readonly CqrsStreamInvokerDescriptorEntry[] StreamEntries =
        [
            new(typeof(ConcreteFallbackStream), typeof(int), StreamDescriptor),
        ];

        /// <summary>Gets the number of custom request invoker executions.</summary>
        public static int RequestInvokerCalls
        {
            get; private set;
        }

        /// <summary>Gets the number of custom stream invoker executions.</summary>
        public static int StreamInvokerCalls
        {
            get; private set;
        }

        /// <summary>Resets all invocation counters for this registry.</summary>
        public static void Reset()
        {
            RequestInvokerCalls = 0;
            StreamInvokerCalls = 0;
        }

        /// <inheritdoc />
        public void Register(IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger)
        {
            services.AddSingleton<IRequestHandler<ConcreteFallbackRequest, string>, ConcreteFallbackRequestHandler>();
            services.AddSingleton<IStreamRequestHandler<ConcreteFallbackStream, int>, ConcreteFallbackStreamHandler>();
        }

        /// <inheritdoc />
        IReadOnlyList<CqrsRequestInvokerDescriptorEntry> IEnumeratesCqrsRequestInvokerDescriptors.GetDescriptors() => RequestEntries;

        /// <inheritdoc />
        IReadOnlyList<CqrsStreamInvokerDescriptorEntry> IEnumeratesCqrsStreamInvokerDescriptors.GetDescriptors() => StreamEntries;

        /// <inheritdoc />
        public bool TryGetDescriptor(Type requestType, Type responseType, out CqrsRequestInvokerDescriptor? descriptor)
        {
            if (requestType == typeof(ConcreteFallbackRequest) && responseType == typeof(string))
            {
                descriptor = RequestDescriptor;
                return true;
            }

            descriptor = null;
            return false;
        }

        /// <inheritdoc />
        public bool TryGetDescriptor(Type requestType, Type responseType, out CqrsStreamInvokerDescriptor? descriptor)
        {
            if (requestType == typeof(ConcreteFallbackStream) && responseType == typeof(int))
            {
                descriptor = StreamDescriptor;
                return true;
            }

            descriptor = null;
            return false;
        }

        /// <summary>Invokes the interface-fallback request handler and increments the probe counter.</summary>
        private static ValueTask<string> InvokeRequest(object handler, object request, CancellationToken cancellationToken)
        {
            RequestInvokerCalls++;
            return ((ConcreteFallbackRequestHandler)handler).Handle((ConcreteFallbackRequest)request, cancellationToken);
        }

        /// <summary>Invokes the interface-fallback stream handler and increments the probe counter.</summary>
        private static IAsyncEnumerable<int> InvokeStream(object handler, object request, CancellationToken cancellationToken)
        {
            StreamInvokerCalls++;
            return ((ConcreteFallbackStreamHandler)handler).Handle((ConcreteFallbackStream)request, cancellationToken);
        }
    }

    private sealed class NotificationCounter
    {
        /// <summary>Gets or sets the accumulated notification delta.</summary>
        public int Total
        {
            get; set;
        }
    }

    private sealed class StructPingHandler : IRequestHandler<StructPingRequest, int>
    {
        /// <inheritdoc />
        public ValueTask<int> Handle(StructPingRequest request, CancellationToken cancellationToken) =>
            ValueTask.FromResult(request.Value);
    }

    private sealed class StructPingIncrementBehavior : IPipelineBehavior<StructPingRequest, int>
    {
        /// <inheritdoc />
        public async ValueTask<int> Handle(
            StructPingRequest message,
            MessageHandlerDelegate<StructPingRequest, int> next,
            CancellationToken cancellationToken)
        {
            var value = await next(message, cancellationToken).ConfigureAwait(false);
            return value + 1;
        }
    }

    private sealed class StructRangeStreamHandler : IStreamRequestHandler<StructRangeStream, int>
    {
        /// <inheritdoc />
        public async IAsyncEnumerable<int> Handle(
            StructRangeStream request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            for (var i = 0; i < request.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Task.Yield();
                yield return i;
            }
        }
    }

    private sealed class StructRangeDoubleBehavior : IStreamPipelineBehavior<StructRangeStream, int>
    {
        /// <inheritdoc />
        public async IAsyncEnumerable<int> Handle(
            StructRangeStream message,
            StreamMessageHandlerDelegate<StructRangeStream, int> next,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await foreach (var value in next(message, cancellationToken).WithCancellation(cancellationToken).ConfigureAwait(false))
            {
                yield return value * 2;
            }
        }
    }

    private sealed class StructPingNotificationHandler(NotificationCounter counter)
        : INotificationHandler<StructPingNotification>
    {
        /// <inheritdoc />
        public ValueTask Handle(StructPingNotification notification, CancellationToken cancellationToken)
        {
            counter.Total += notification.Delta;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class AotManualRegistry : ICqrsHandlerRegistry
    {
        /// <inheritdoc />
        public void Register(IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger)
        {
            services.AddSingleton<IRequestHandler<StructPingRequest, int>, StructPingHandler>();
        }
    }
}
