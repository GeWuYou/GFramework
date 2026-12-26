// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Architectures;
using GFramework.Cqrs;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Cqrs;
using GFramework.Cqrs.Notification;
using GFramework.Cqrs.Tests.Logging;
using Microsoft.Extensions.Logging;

namespace GFramework.Cqrs.Tests.Cqrs;

/// <summary>
///     验证默认 CQRS runtime 的通知发布策略接缝。
/// </summary>
[TestFixture]
[Category("Integration")]
internal sealed class CqrsNotificationPublisherTests
{
    /// <summary>Cancellation raised by a handler remains observable through either dispatch mode.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task NotificationCancellationFlowsThroughPublisher(bool parallel)
    {
        using var source = new CancellationTokenSource();
        var runtime = CreateRuntime(provider => provider.Register(
            typeof(INotificationHandler<PublisherNotification>),
            new CancellingHandler(source), new RecordingNotificationHandler<PublisherNotification>("after", [])),
            parallel ? new TaskWhenAllNotificationPublisher() : new SequentialNotificationPublisher());
        try
        {
            await runtime.PublishAsync(new PublisherNotification(), source.Token).ConfigureAwait(false);
            Assert.Fail("Expected cancellation.");
        }
        catch (OperationCanceledException error)
        {
            Assert.That(error.CancellationToken, Is.EqualTo(source.Token));
        }
    }

    private sealed class CancellingHandler(CancellationTokenSource source) : INotificationHandler<PublisherNotification>
    {
        /// <inheritdoc />
        public async ValueTask Handle(PublisherNotification notification, CancellationToken cancellationToken)
        {
            await source.CancelAsync().ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
        }
    }

    /// <summary>
    ///     验证当调用方显式提供自定义通知发布器时，dispatcher 会按该发布器定义的顺序执行处理器。
    /// </summary>
    [Test]
    public async Task PublishAsync_Should_Use_Custom_NotificationPublisher_When_Runtime_Is_Created_With_It()
    {
        var invocationOrder = new List<string>();
        var runtime = CreateRuntime(
            provider =>
            {
                provider.Register(
                    typeof(INotificationHandler<PublisherNotification>),
                    new RecordingNotificationHandler<PublisherNotification>("first", invocationOrder),
                    new RecordingNotificationHandler<PublisherNotification>("second", invocationOrder));
            },
            new ReverseOrderNotificationPublisher());

        await runtime.PublishAsync(new PublisherNotification()).ConfigureAwait(false);

        Assert.That(invocationOrder, Is.EqualTo(["second", "first"]));
    }

    /// <summary>
    ///     验证当容器在 runtime 创建前已显式注册自定义通知发布器时，
    ///     `RegisterInfrastructure` 这条默认接线会复用该策略。
    /// </summary>
    [Test]
    public async Task RegisterInfrastructure_Should_Use_PreRegistered_NotificationPublisher()
    {
        var container = new ServiceTestHost();
        var publisher = new TrackingNotificationPublisher();
        container.Register<INotificationPublisher>(publisher);
        container.Register<INotificationHandler<PublisherNotification>>(new RecordingNotificationHandler<PublisherNotification>("only", []));
        CqrsTestRuntime.RegisterInfrastructure(container);
        container.Freeze();

        var context = new CqrsTestHost(container);

        await context.PublishAsync(new PublisherNotification()).ConfigureAwait(false);

        Assert.That(publisher.WasCalled, Is.True);
    }



    /// <summary>
    ///     验证当容器里可见多个通知发布策略时，dispatcher 会拒绝在歧义状态下继续发布。
    /// </summary>
    [Test]
    public void PublishAsync_Should_Throw_When_Multiple_NotificationPublishers_Are_Registered()
    {
        var runtime = CreateRuntime(
            provider =>
            {
                provider.Register(
                    typeof(INotificationHandler<PublisherNotification>),
                    new RecordingNotificationHandler<PublisherNotification>("only", []));
                provider.Register(
                    typeof(INotificationPublisher),
                    new TrackingNotificationPublisher(),
                    new TrackingNotificationPublisher());
            });

        Assert.That(
            async () => await runtime.PublishAsync(new PublisherNotification()).ConfigureAwait(false),
            Throws.InvalidOperationException.With.Message.EqualTo(
                $"Multiple {typeof(INotificationPublisher).FullName} instances are registered. Remove duplicate notification publisher strategies before publishing notifications."));
    }

    /// <summary>
    ///     验证缺少 <see cref="CqrsLifetimeRegistry" /> 生命周期元数据时（直接通过 <see cref="CqrsRuntimeFactory.CreateRuntime(IServiceProvider, INotificationPublisher?)" /> 构造），
    ///     dispatcher 不会盲目缓存未知生命周期的通知发布器，而是每次发布按容器解析，防止错误复用 Transient 实例。
    /// </summary>
    [Test]
    public async Task PublishAsync_Should_Not_Cache_NotificationPublisher_When_LifetimeRegistry_Is_Missing()
    {
        var firstPublisher = new TrackingNotificationPublisher();
        var secondPublisher = new TrackingNotificationPublisher();
        var runtime = CreateRuntime(
            provider =>
            {
                provider.Register(
                    typeof(INotificationHandler<PublisherNotification>),
                    new RecordingNotificationHandler<PublisherNotification>("only", []));
                provider.RegisterPublisherSequence(firstPublisher, secondPublisher);
            });

        await runtime.PublishAsync(new PublisherNotification()).ConfigureAwait(false);
        await runtime.PublishAsync(new PublisherNotification()).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(firstPublisher.PublishCallCount, Is.EqualTo(1));
            Assert.That(secondPublisher.PublishCallCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证当容器里没有任何通知发布器时，dispatcher 会回退到内置顺序发布器，
    ///     并在首次解析后缓存该 fallback 结果而不是在后续发布时重新查询容器。
    /// </summary>
    [Test]
    public async Task PublishAsync_Should_Fallback_To_SequentialNotificationPublisher_And_Cache_It_When_None_Is_Registered()
    {
        var invocationOrder = new List<string>();
        var publisherLookupCount = 0;
        var runtime = CreateRuntime(
            provider =>
            {
                provider.Register(
                    typeof(INotificationHandler<PublisherNotification>),
                    new RecordingNotificationHandler<PublisherNotification>("first", invocationOrder),
                    new RecordingNotificationHandler<PublisherNotification>("second", invocationOrder));
                provider.OnPublisherResolved = () => publisherLookupCount++;
            });

        await runtime.PublishAsync(new PublisherNotification()).ConfigureAwait(false);
        await runtime.PublishAsync(new PublisherNotification()).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(publisherLookupCount, Is.EqualTo(1));
            Assert.That(invocationOrder, Is.EqualTo(["first", "second", "first", "second"]));
        });
    }

    /// <summary>
    ///     验证内置 `TaskWhenAll` 发布器会继续调度所有处理器，而不是沿用默认顺序发布器的失败即停语义。
    /// </summary>
    [Test]
    public async Task PublishAsync_Should_Invoke_All_Handlers_When_Using_TaskWhenAll_NotificationPublisher()
    {
        var trailingHandler = new RecordingNotificationHandler<PublisherNotification>("second", []);
        var runtime = CreateRuntime(
            provider =>
            {
                provider.Register(
                    typeof(INotificationHandler<PublisherNotification>),
                    new ThrowingNotificationHandler(),
                    trailingHandler);
            },
            new TaskWhenAllNotificationPublisher());

        var publishTask = runtime.PublishAsync(new PublisherNotification()).AsTask();

        try
        {
            await publishTask.ConfigureAwait(false);
        }
        catch (Exception)
        {
            // 并行发布会把处理器失败收敛到返回任务；这里仅消费异常并继续验证所有处理器都已被触发。
        }

        Assert.Multiple(() =>
        {
            Assert.That(trailingHandler.Invoked, Is.True);
            Assert.That(publishTask.Exception, Is.Not.Null);
        });
    }

    /// <summary>
    ///     验证内置 `TaskWhenAll` 发布器在多个处理器同时失败时保留全部异常，而不是仅抛出首个异常。
    /// </summary>
    [Test]
    public async Task PublishAsync_Should_Aggregate_All_Handler_Exceptions_When_Multiple_Handlers_Fail_In_TaskWhenAll()
    {
        var succeedingHandler = new RecordingNotificationHandler<PublisherNotification>("ok", []);
        var runtime = CreateRuntime(
            provider =>
            {
                provider.Register(
                    typeof(INotificationHandler<PublisherNotification>),
                    new CustomThrowingNotificationHandler("first-boom"),
                    succeedingHandler,
                    new CustomThrowingNotificationHandler("second-boom"));
            },
            new TaskWhenAllNotificationPublisher());

        AggregateException? captured = null;
        try
        {
            await runtime.PublishAsync(new PublisherNotification()).ConfigureAwait(false);
        }
        catch (AggregateException ex)
        {
            captured = ex;
        }

        Assert.Multiple(() =>
        {
            Assert.That(succeedingHandler.Invoked, Is.True);
            Assert.That(captured, Is.Not.Null);
            Assert.That(captured!.InnerExceptions, Has.Count.EqualTo(2));
            Assert.That(
                captured.InnerExceptions.Select(static e => e.Message),
                Is.EquivalentTo(["first-boom", "second-boom"]));
        });
    }

    /// <summary>
    ///     验证默认通知发布器在零处理器场景下会保持静默完成。
    /// </summary>
    [Test]
    public void PublishAsync_Should_Complete_When_No_Handlers_Are_Registered()
    {
        var runtime = CreateRuntime(_ => { });

        Assert.That(
            async () => await runtime.PublishAsync(new PublisherNotification()).ConfigureAwait(false),
            Throws.Nothing);
    }

    /// <summary>
    ///     验证默认通知发布器会保持“首个异常立即中断后续处理器”的既有语义。
    /// </summary>
    [Test]
    public void PublishAsync_Should_Stop_After_First_Handler_Exception_When_Using_Default_Publisher()
    {
        var trailingHandler = new RecordingNotificationHandler<PublisherNotification>("second", []);
        var runtime = CreateRuntime(
            provider =>
            {
                provider.Register(
                    typeof(INotificationHandler<PublisherNotification>),
                    new ThrowingNotificationHandler(),
                    trailingHandler);
            });

        Assert.That(
            async () => await runtime.PublishAsync(new PublisherNotification()).ConfigureAwait(false),
            Throws.InvalidOperationException.With.Message.EqualTo("boom"));
        Assert.That(trailingHandler.Invoked, Is.False);
    }

    /// <summary>
    ///     创建一个只满足当前测试最小依赖面的 dispatcher runtime。
    /// </summary>
    /// <param name="configureProvider">对测试用服务提供者的额外注册。</param>
    /// <param name="notificationPublisher">要注入的自定义通知发布器；若为 <see langword="null" /> 则按容器注册解析。</param>
    /// <returns>默认 CQRS runtime。</returns>
    private static GFramework.Cqrs.Abstractions.Cqrs.ICqrsRuntime CreateRuntime(
        Action<FakeDispatchServiceProvider> configureProvider,
        INotificationPublisher? notificationPublisher = null)
    {
        var provider = new FakeDispatchServiceProvider();
        configureProvider(provider);
        var logger = new TestLogger(nameof(CqrsNotificationPublisherTests), LogLevel.Debug);
        return CqrsRuntimeFactory.CreateRuntime(provider, logger, notificationPublisher);
    }

    /// <summary>
    ///     记录通知调用顺序的显式装配处理器；名称和共享列表属于具体测试用例。
    /// </summary>
    /// <typeparam name="TNotification">当前用例的通知类型。</typeparam>
    /// <summary>发布场景使用的最小通知载体。</summary>
    private sealed record PublisherNotification : INotification;

    private sealed class RecordingNotificationHandler<TNotification> : INotificationHandler<TNotification>
        where TNotification : INotification
    {
        private readonly List<string> _invocationOrder;
        private readonly string _name;

        /// <summary>
        ///     初始化一个记录调用顺序的测试处理器。
        /// </summary>
        /// <param name="name">当前处理器对应的名称。</param>
        /// <param name="invocationOrder">承载调用顺序的列表。</param>
        public RecordingNotificationHandler(string name, List<string> invocationOrder)
        {
            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(invocationOrder);

            _name = name;
            _invocationOrder = invocationOrder;
        }

        /// <summary>
        ///     获取当前处理器是否已被调用。
        /// </summary>
        public bool Invoked
        {
            get; private set;
        }

        /// <summary>
        ///     把当前处理器名称追加到调用顺序列表。
        /// </summary>
        /// <param name="notification">当前通知。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        /// <returns>已完成的值任务。</returns>
        public ValueTask Handle(TNotification notification, CancellationToken cancellationToken)
        {
            Invoked = true;
            _invocationOrder.Add(_name);
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>
    ///     在被调用时主动抛出异常的测试处理器。
    /// </summary>
    private sealed class ThrowingNotificationHandler : INotificationHandler<PublisherNotification>
    {
        /// <summary>
        ///     抛出固定异常，验证默认发布器的失败即停语义。
        /// </summary>
        /// <param name="notification">当前通知。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        /// <returns>不会成功返回。</returns>
        /// <exception cref="InvalidOperationException">始终抛出，表示当前处理器失败。</exception>
        public ValueTask Handle(PublisherNotification notification, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("boom");
        }
    }

    /// <summary>
    ///     抛出自定义消息异常的测试处理器，用于验证多异常聚合场景。
    /// </summary>
    private sealed class CustomThrowingNotificationHandler(string message) : INotificationHandler<PublisherNotification>
    {
        public ValueTask Handle(PublisherNotification notification, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException(message);
        }
    }

    /// <summary>
    ///     按传入顺序直接执行处理器的测试发布器。
    /// </summary>
    [System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.All)]
    private sealed class PassthroughNotificationPublisher : INotificationPublisher
    {
        /// <summary>
        ///     按当前处理器集合顺序执行所有处理器。
        /// </summary>
        /// <typeparam name="TNotification">通知类型。</typeparam>
        /// <param name="context">当前发布上下文。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        /// <returns>表示通知发布完成的值任务。</returns>
        public async ValueTask PublishAsync<TNotification>(
            NotificationPublishContext<TNotification> context,
            CancellationToken cancellationToken = default)
            where TNotification : INotification
        {
            foreach (var handler in context.Handlers)
            {
                await context.InvokeHandlerAsync(handler, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    ///     按逆序执行处理器的测试发布器，用于证明 dispatcher 已真正委托给自定义策略。
    /// </summary>
    private sealed class ReverseOrderNotificationPublisher : INotificationPublisher
    {
        /// <summary>
        ///     按逆序执行当前发布上下文中的所有处理器。
        /// </summary>
        /// <typeparam name="TNotification">通知类型。</typeparam>
        /// <param name="context">当前发布上下文。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        /// <returns>表示通知发布完成的值任务。</returns>
        public async ValueTask PublishAsync<TNotification>(
            NotificationPublishContext<TNotification> context,
            CancellationToken cancellationToken = default)
            where TNotification : INotification
        {
            for (var index = context.Handlers.Count - 1; index >= 0; index--)
            {
                await context.InvokeHandlerAsync(context.Handlers[index], cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    ///     仅记录自身是否被调用的测试发布器，用于验证默认接线是否已接管到自定义策略。
    /// </summary>
    private sealed class TrackingNotificationPublisher : INotificationPublisher
    {
        /// <summary>
        ///     获取当前发布器是否至少执行过一次发布。
        /// </summary>
        public bool WasCalled
        {
            get; private set;
        }

        /// <summary>
        ///     获取当前发布器累计执行发布的次数。
        /// </summary>
        public int PublishCallCount
        {
            get; private set;
        }

        /// <summary>
        ///     记录当前发布器已被调用，并继续按当前顺序执行所有处理器。
        /// </summary>
        /// <typeparam name="TNotification">通知类型。</typeparam>
        /// <param name="context">当前发布上下文。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        /// <returns>表示通知发布完成的值任务。</returns>
        public async ValueTask PublishAsync<TNotification>(
            NotificationPublishContext<TNotification> context,
            CancellationToken cancellationToken = default)
            where TNotification : INotification
        {
            WasCalled = true;
            PublishCallCount++;

            foreach (var handler in context.Handlers)
            {
                await context.InvokeHandlerAsync(handler, cancellationToken).ConfigureAwait(false);
            }
        }
    }



    /// <summary>
    ///     最小化实现标准 <see cref="IServiceProvider" /> 解析契约的测试替身。
    ///     同时实现 <see cref="IServiceProviderIsService" />，覆盖 dispatcher 的行为注册探测路径。
    /// </summary>
    private sealed class FakeDispatchServiceProvider : IServiceProvider, IServiceProviderIsService
    {
        private readonly Dictionary<Type, List<object>> _registrations = [];
        private List<INotificationPublisher>.Enumerator _publisherSequence;
        private bool _hasPublisherSequence;

        /// <summary>
        ///     获取或设置每次解析 <see cref="INotificationPublisher" /> 注册集合时触发的回调。
        /// </summary>
        public Action? OnPublisherResolved
        {
            get; set;
        }

        /// <summary>
        ///     注册指定服务类型的一个或多个实例。
        /// </summary>
        /// <param name="serviceType">服务类型。</param>
        /// <param name="instances">要暴露的实例集合。</param>
        public void Register(Type serviceType, params object[] instances)
        {
            ArgumentNullException.ThrowIfNull(serviceType);
            ArgumentNullException.ThrowIfNull(instances);

            if (!_registrations.TryGetValue(serviceType, out var bucket))
            {
                bucket = [];
                _registrations[serviceType] = bucket;
            }

            bucket.AddRange(instances);
        }

        /// <summary>
        ///     注册一个按解析次数逐个返回 publisher 的序列，用于验证 dispatcher 只解析一次发布策略。
        /// </summary>
        /// <param name="firstPublisher">首次解析返回的发布器。</param>
        /// <param name="secondPublisher">第二次解析才会返回的发布器。</param>
        public void RegisterPublisherSequence(
            INotificationPublisher firstPublisher,
            INotificationPublisher secondPublisher)
        {
            ArgumentNullException.ThrowIfNull(firstPublisher);
            ArgumentNullException.ThrowIfNull(secondPublisher);

            _publisherSequence = new List<INotificationPublisher> { firstPublisher, secondPublisher }.GetEnumerator();
            _hasPublisherSequence = true;
        }

        /// <inheritdoc />
        public object? GetService(Type serviceType)
        {
            ArgumentNullException.ThrowIfNull(serviceType);

            // 标准 DI 的 GetServices(Type) 扩展会把多实例解析转换为 IEnumerable<serviceType> 的单例请求；
            // 这里按同样语义暴露注册集合，使 dispatcher 的多实例解析路径保持真实。
            if (serviceType.IsGenericType &&
                serviceType.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            {
                var elementType = serviceType.GetGenericArguments()[0];
                return ResolveSequence(elementType);
            }

            if (_registrations.TryGetValue(serviceType, out var instances) && instances.Count > 0)
            {
                return instances[0];
            }

            return null;
        }

        /// <inheritdoc />
        public bool IsService(Type serviceType)
        {
            ArgumentNullException.ThrowIfNull(serviceType);

            if (_registrations.ContainsKey(serviceType))
            {
                return true;
            }

            return serviceType.IsConstructedGenericType &&
                   _registrations.ContainsKey(serviceType.GetGenericTypeDefinition());
        }

        /// <summary>
        ///     按 <see cref="GetService" /> 的多实例语义返回注册序列，并触发 publisher 解析回调。
        /// </summary>
        /// <param name="elementType">序列元素服务类型。</param>
        /// <returns>注册实例的强类型序列；标准 DI 扩展随后会统一按 <c>IEnumerable&lt;object?&gt;</c> 消费。</returns>
        private IEnumerable<object?> ResolveSequence(Type elementType)
        {
            if (elementType == typeof(INotificationPublisher))
            {
                OnPublisherResolved?.Invoke();
                if (_hasPublisherSequence)
                {
                    var moved = _publisherSequence.MoveNext();
                    if (moved)
                    {
                        yield return _publisherSequence.Current;
                    }

                    yield break;
                }
            }

            if (_registrations.TryGetValue(elementType, out var instances))
            {
                foreach (var instance in instances)
                {
                    yield return instance;
                }
            }
        }
    }
}

