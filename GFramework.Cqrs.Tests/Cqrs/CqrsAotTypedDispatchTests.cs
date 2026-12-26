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
[Category("Unit")]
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

    private readonly record struct StructPingRequest(int Value) : IRequest<int>;

    private readonly record struct StructRangeStream(int Count) : IStreamRequest<int>;

    private readonly record struct StructPingNotification(int Delta) : INotification;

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
