// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Cqrs.Behaviors;
using GFramework.Cqrs.Internal;
using GFramework.Cqrs.Notification;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Cqrs;

/// <summary>
///     提供 CQRS runtime 的标准 <see cref="IServiceCollection" /> 组合根注册入口。
///     这些扩展不依赖 Architecture：任意使用标准 DI 的应用都可以独立安装并使用
///     request、notification、stream 与 pipeline 能力。
/// </summary>
/// <remarks>
///     <para>推荐接入顺序：先 <c>AddCqrsRuntime</c>，再按需
///     <c>AddCqrsPipelineBehavior</c> / <c>AddCqrsStreamPipelineBehavior</c> /
///     <c>AddCqrsHandlers(ICqrsHandlerRegistry)</c> 或显式强类型 handler 注册入口。
///     所有注册都发生在 provider 构建之前；生命周期快照会在已构建的 <see cref="IServiceProvider" /> 首次解析运行时
///     生成不可变副本且不再持有 <see cref="IServiceCollection" />，请勿在解析已构建 provider 的同时并发修改原服务集合。</para>
///     <para>Architecture 用户可直接在 <c>ConfigureServices</c> 中使用这些扩展，
///     或通过显式配置模块安装 <see cref="CqrsRuntimeModule" />。</para>
/// </remarks>
public static class CqrsServiceCollectionExtensions
{
    /// <summary>Registers a generated handler registry instance without assembly scanning or reflective activation.</summary>
    /// <param name="services">The composition root.</param>
    /// <param name="registry">The result of the consumer-generated CqrsRegistration.CreateRegistry entrypoint.</param>
    /// <param name="logger">Optional registration diagnostics.</param>
    /// <returns>The same service collection; repeating the same registry type is idempotent.</returns>
    public static IServiceCollection AddCqrsHandlers(this IServiceCollection services, ICqrsHandlerRegistry registry,
        ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(registry);
        CqrsHandlerRegistrar.RegisterGeneratedRegistry(services, registry, logger ?? NullLogger.Instance);
        return services;
    }

    /// <summary>
    ///     Registers a request handler and pre-registers its AOT-safe dispatch binding without reflection.
    /// </summary>
    /// <typeparam name="TRequest">The concrete request type.</typeparam>
    /// <typeparam name="TResponse">The response type.</typeparam>
    /// <typeparam name="THandler">The concrete request handler implementation type.</typeparam>
    /// <param name="services">The composition root.</param>
    /// <param name="lifetime">The handler DI lifetime; defaults to <see cref="ServiceLifetime.Transient" />.</param>
    /// <returns>The same <paramref name="services" /> for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lifetime" /> is not a defined enum value.</exception>
    public static IServiceCollection AddCqrsRequestHandler<
        TRequest,
        TResponse,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] THandler>(
        this IServiceCollection services,
        ServiceLifetime lifetime = ServiceLifetime.Transient)
        where TRequest : IRequest<TResponse>
        where THandler : class, IRequestHandler<TRequest, TResponse>
    {
        ArgumentNullException.ThrowIfNull(services);
        if (!Enum.IsDefined(lifetime))
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime));
        }

        services.Add(ServiceDescriptor.Describe(typeof(IRequestHandler<TRequest, TResponse>), typeof(THandler), lifetime));
        CqrsDispatcher.RegisterTypedRequestDispatchBinding<TRequest, TResponse>();
        return services;
    }

    /// <summary>
    ///     Registers a request handler factory and pre-registers its AOT-safe dispatch binding without reflection.
    /// </summary>
    /// <typeparam name="TRequest">The concrete request type.</typeparam>
    /// <typeparam name="TResponse">The response type.</typeparam>
    /// <param name="services">The composition root.</param>
    /// <param name="implementationFactory">The DI factory creating the handler instance.</param>
    /// <param name="lifetime">The handler DI lifetime; defaults to <see cref="ServiceLifetime.Transient" />.</param>
    /// <returns>The same <paramref name="services" /> for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="services" /> or <paramref name="implementationFactory" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lifetime" /> is not a defined enum value.</exception>
    public static IServiceCollection AddCqrsRequestHandler<TRequest, TResponse>(
        this IServiceCollection services,
        Func<IServiceProvider, IRequestHandler<TRequest, TResponse>> implementationFactory,
        ServiceLifetime lifetime = ServiceLifetime.Transient)
        where TRequest : IRequest<TResponse>
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(implementationFactory);
        if (!Enum.IsDefined(lifetime))
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime));
        }

        services.Add(ServiceDescriptor.Describe(typeof(IRequestHandler<TRequest, TResponse>), implementationFactory, lifetime));
        CqrsDispatcher.RegisterTypedRequestDispatchBinding<TRequest, TResponse>();
        return services;
    }

    /// <summary>
    ///     Registers a notification handler and pre-registers its AOT-safe dispatch binding without reflection.
    /// </summary>
    /// <typeparam name="TNotification">The concrete notification type.</typeparam>
    /// <typeparam name="THandler">The concrete notification handler implementation type.</typeparam>
    /// <param name="services">The composition root.</param>
    /// <param name="lifetime">The handler DI lifetime; defaults to <see cref="ServiceLifetime.Transient" />.</param>
    /// <returns>The same <paramref name="services" /> for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lifetime" /> is not a defined enum value.</exception>
    public static IServiceCollection AddCqrsNotificationHandler<
        TNotification,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] THandler>(
        this IServiceCollection services,
        ServiceLifetime lifetime = ServiceLifetime.Transient)
        where TNotification : INotification
        where THandler : class, INotificationHandler<TNotification>
    {
        ArgumentNullException.ThrowIfNull(services);
        if (!Enum.IsDefined(lifetime))
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime));
        }

        services.Add(ServiceDescriptor.Describe(typeof(INotificationHandler<TNotification>), typeof(THandler), lifetime));
        CqrsDispatcher.RegisterTypedNotificationDispatchBinding<TNotification>();
        return services;
    }

    /// <summary>
    ///     Registers a notification handler factory and pre-registers its AOT-safe dispatch binding without reflection.
    /// </summary>
    /// <typeparam name="TNotification">The concrete notification type.</typeparam>
    /// <param name="services">The composition root.</param>
    /// <param name="implementationFactory">The DI factory creating the handler instance.</param>
    /// <param name="lifetime">The handler DI lifetime; defaults to <see cref="ServiceLifetime.Transient" />.</param>
    /// <returns>The same <paramref name="services" /> for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="services" /> or <paramref name="implementationFactory" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lifetime" /> is not a defined enum value.</exception>
    public static IServiceCollection AddCqrsNotificationHandler<TNotification>(
        this IServiceCollection services,
        Func<IServiceProvider, INotificationHandler<TNotification>> implementationFactory,
        ServiceLifetime lifetime = ServiceLifetime.Transient)
        where TNotification : INotification
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(implementationFactory);
        if (!Enum.IsDefined(lifetime))
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime));
        }

        services.Add(ServiceDescriptor.Describe(typeof(INotificationHandler<TNotification>), implementationFactory, lifetime));
        CqrsDispatcher.RegisterTypedNotificationDispatchBinding<TNotification>();
        return services;
    }

    /// <summary>
    ///     Registers a stream request handler and pre-registers its AOT-safe dispatch binding without reflection.
    /// </summary>
    /// <typeparam name="TRequest">The concrete stream request type.</typeparam>
    /// <typeparam name="TResponse">The streamed response element type.</typeparam>
    /// <typeparam name="THandler">The concrete stream request handler implementation type.</typeparam>
    /// <param name="services">The composition root.</param>
    /// <param name="lifetime">The handler DI lifetime; defaults to <see cref="ServiceLifetime.Transient" />.</param>
    /// <returns>The same <paramref name="services" /> for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lifetime" /> is not a defined enum value.</exception>
    public static IServiceCollection AddCqrsStreamRequestHandler<
        TRequest,
        TResponse,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] THandler>(
        this IServiceCollection services,
        ServiceLifetime lifetime = ServiceLifetime.Transient)
        where TRequest : IStreamRequest<TResponse>
        where THandler : class, IStreamRequestHandler<TRequest, TResponse>
    {
        ArgumentNullException.ThrowIfNull(services);
        if (!Enum.IsDefined(lifetime))
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime));
        }

        services.Add(ServiceDescriptor.Describe(typeof(IStreamRequestHandler<TRequest, TResponse>), typeof(THandler), lifetime));
        CqrsDispatcher.RegisterTypedStreamDispatchBinding<TRequest, TResponse>();
        return services;
    }

    /// <summary>
    ///     Registers a stream request handler factory and pre-registers its AOT-safe dispatch binding without reflection.
    /// </summary>
    /// <typeparam name="TRequest">The concrete stream request type.</typeparam>
    /// <typeparam name="TResponse">The streamed response element type.</typeparam>
    /// <param name="services">The composition root.</param>
    /// <param name="implementationFactory">The DI factory creating the handler instance.</param>
    /// <param name="lifetime">The handler DI lifetime; defaults to <see cref="ServiceLifetime.Transient" />.</param>
    /// <returns>The same <paramref name="services" /> for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="services" /> or <paramref name="implementationFactory" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lifetime" /> is not a defined enum value.</exception>
    public static IServiceCollection AddCqrsStreamRequestHandler<TRequest, TResponse>(
        this IServiceCollection services,
        Func<IServiceProvider, IStreamRequestHandler<TRequest, TResponse>> implementationFactory,
        ServiceLifetime lifetime = ServiceLifetime.Transient)
        where TRequest : IStreamRequest<TResponse>
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(implementationFactory);
        if (!Enum.IsDefined(lifetime))
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime));
        }

        services.Add(ServiceDescriptor.Describe(typeof(IStreamRequestHandler<TRequest, TResponse>), implementationFactory, lifetime));
        CqrsDispatcher.RegisterTypedStreamDispatchBinding<TRequest, TResponse>();
        return services;
    }

    /// <summary>
    ///     安装默认 CQRS runtime。
    ///     日志由宿主决定：CQRS 不创建也不拥有进程级日志工厂，
    ///     runtime 会在首次解析时从容器解析 <see cref="Microsoft.Extensions.Logging.ILogger{TCategoryName}" />，
    ///     未注册日志基础设施时回退到空实现。
    /// </summary>
    /// <param name="services">目标服务集合。</param>
    /// <returns>同一个 <paramref name="services" />，便于链式配置。</returns>
    public static IServiceCollection AddCqrsRuntime(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddCqrsRuntime(loggerFactory: null);
    }

    /// <summary>
    ///     安装默认 CQRS runtime，并可选地把调用方提供的标准日志工厂登记到容器。
    /// </summary>
    /// <param name="services">目标服务集合。</param>
    /// <param name="loggerFactory">
    ///     可选的标准 <see cref="Microsoft.Extensions.Logging.ILoggerFactory" />；
    ///     提供时会以 <c>TryAddSingleton</c> 登记该实例并补充开放泛型
    ///     <c>ILogger&lt;&gt;</c> → <c>Logger&lt;&gt;</c> 映射（已注册时保持现状），
    ///     使 DI 激活的服务与行为可以通过构造函数注入 <see cref="Microsoft.Extensions.Logging.ILogger{TCategoryName}" />；
    ///     为 <see langword="null" /> 时不登记任何日志基础设施，由宿主或 Architecture 负责注册。
    ///     CQRS 本身不创建、不拥有进程级日志工厂。
    /// </param>
    /// <returns>同一个 <paramref name="services" />，便于链式配置。</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="services" /> 为 <see langword="null" />。
    /// </exception>
    public static IServiceCollection AddCqrsRuntime(
        this IServiceCollection services,
        ILoggerFactory? loggerFactory)
    {
        ArgumentNullException.ThrowIfNull(services);

        // 仅登记调用方显式提供的工厂；TryAdd 语义保证不覆盖宿主已注册的日志配置。
        if (loggerFactory is not null)
        {
            services.TryAddSingleton(loggerFactory);
            services.TryAddSingleton(typeof(ILogger<>), typeof(Logger<>));
        }

        return RegisterRuntime(services, ServiceLifetime.Singleton);
    }

    /// <summary>
    ///     安装默认 CQRS runtime 单例，并显式指定 runtime 诊断日志器。
    /// </summary>
    /// <param name="services">目标服务集合。</param>
    /// <param name="dispatcherLogger">用于 runtime 诊断的日志器。</param>
    /// <returns>同一个 <paramref name="services" />，便于链式配置。</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="services" /> 或 <paramref name="dispatcherLogger" /> 为 <see langword="null" />。
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///     当前服务集合已存在 <see cref="ICqrsRuntime" /> 注册；同一容器只允许安装一个 runtime。
    /// </exception>
    /// <remarks>
    ///     <see cref="ICqrsRuntime" /> 以标准单例工厂注册：provider 构建后首次解析时创建，
    ///     与容器内其他单例遵循同一构建与释放责任。
    /// </remarks>
    public static IServiceCollection AddCqrsRuntime(this IServiceCollection services, ILogger dispatcherLogger)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(dispatcherLogger);

        return RegisterRuntime(services, ServiceLifetime.Singleton, dispatcherLogger);
    }

    /// <summary>
    ///     安装绑定到调用方 DI 作用域的 CQRS runtime，适用于具有 Scoped handler 或依赖的请求宿主。
    /// </summary>
    /// <param name="services">目标服务集合；handler 与依赖的生命周期仍由调用方明确登记。</param>
    /// <param name="loggerFactory">可选的宿主日志工厂；不覆盖已存在的日志配置。</param>
    /// <returns>同一服务集合。</returns>
    /// <exception cref="ArgumentNullException">服务集合为空。</exception>
    /// <exception cref="InvalidOperationException">已经登记单例或作用域 CQRS runtime。</exception>
    /// <remarks>
    ///     从每个作用域的 ServiceProvider 解析 ICqrsRuntime；不能从根 provider 解析 Scoped runtime。
    ///     同一作用域内复用 runtime，跨作用域隔离 handler 解析，依赖由各自作用域释放。
    ///     Architecture 的根单例默认仍使用 AddCqrsRuntime，不与此注册混用。
    /// </remarks>
    public static IServiceCollection AddScopedCqrsRuntime(this IServiceCollection services, ILoggerFactory? loggerFactory = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (loggerFactory != null)
        {
            services.TryAddSingleton(loggerFactory);
            services.TryAddSingleton(typeof(ILogger<>), typeof(Logger<>));
        }
        return RegisterRuntime(services, ServiceLifetime.Scoped);
    }

    private static IServiceCollection RegisterRuntime(IServiceCollection services, ServiceLifetime lifetime,
        ILogger? dispatcherLogger = null)
    {
        // 单例与作用域模式共享重复检查，避免同一容器出现两个相互覆盖的 runtime 配置。
        if (services.Any(static descriptor => descriptor.ServiceType == typeof(ICqrsRuntime)))
        {
            throw new InvalidOperationException(
                $"An {typeof(ICqrsRuntime).FullName} registration already exists. Remove the duplicate " +
                $"{nameof(AddCqrsRuntime)} call before building the provider.");
        }

        // Register as a factory so each ServiceProvider built from the same IServiceCollection
        // snapshots late-registered handlers/behaviors into its own immutable CqrsLifetimeRegistry
        // without retaining the IServiceCollection inside the registry instance.
        services.AddSingleton(_ => new CqrsLifetimeRegistry(services, lifetime));
        Func<IServiceProvider, object> create = dispatcherLogger == null
            ? static provider => CqrsRuntimeFactory.CreateRuntime(provider, notificationPublisher: null)
            : provider => CqrsRuntimeFactory.CreateRuntime(provider, dispatcherLogger);
        services.Add(ServiceDescriptor.Describe(typeof(ICqrsRuntime), create, lifetime));
        services.Add(ServiceDescriptor.Describe(
            typeof(ICqrsTypedRuntime),
            static provider => (ICqrsTypedRuntime)provider.GetRequiredService<ICqrsRuntime>(),
            lifetime));
        return services;
    }

    /// <summary>Registers a closed request behavior with an explicit DI lifetime.</summary>
    /// <typeparam name="TBehavior">A concrete implementation of IPipelineBehavior.</typeparam>
    /// <param name="services">The composition root.</param>
    /// <param name="lifetime">Transient by default; scoped dependencies require a scoped runtime.</param>
    /// <returns>The original collection.</returns>
    public static IServiceCollection AddCqrsPipelineBehavior<
        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicConstructors)]
    TBehavior>(
        this IServiceCollection services, ServiceLifetime lifetime = ServiceLifetime.Transient)
        where TBehavior : class => services.AddCqrsPipelineBehavior(typeof(TBehavior), lifetime);

    /// <summary>Registers a closed or open generic request behavior before building the provider.</summary>
    /// <param name="services">The composition root.</param>
    /// <param name="behaviorType">A concrete behavior; open generic arguments must map in declaration order.</param>
    /// <param name="lifetime">The DI lifetime; no scope is implicitly created.</param>
    /// <returns>The original collection.</returns>
    /// <exception cref="ArgumentException">The type, mapping or lifetime is invalid.</exception>
    public static IServiceCollection AddCqrsPipelineBehavior(
        this IServiceCollection services,
        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicConstructors)]
        Type behaviorType,
        ServiceLifetime lifetime = ServiceLifetime.Transient) =>
        RegisterPipelineBehavior(services, behaviorType, typeof(IPipelineBehavior<,>), lifetime);

    /// <summary>Registers a closed stream behavior with an explicit DI lifetime.</summary>
    /// <typeparam name="TBehavior">A concrete implementation of IStreamPipelineBehavior.</typeparam>
    /// <param name="services">The composition root.</param>
    /// <param name="lifetime">Transient by default; the caller scope must cover the complete enumeration.</param>
    /// <returns>The original collection.</returns>
    public static IServiceCollection AddCqrsStreamPipelineBehavior<
        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicConstructors)]
    TBehavior>(
        this IServiceCollection services, ServiceLifetime lifetime = ServiceLifetime.Transient)
        where TBehavior : class => services.AddCqrsStreamPipelineBehavior(typeof(TBehavior), lifetime);

    /// <summary>Registers a closed or open generic stream behavior before building the provider.</summary>
    /// <param name="services">The composition root.</param>
    /// <param name="behaviorType">A concrete behavior; open generic arguments must map in declaration order.</param>
    /// <param name="lifetime">The explicit DI lifetime.</param>
    /// <returns>The original collection.</returns>
    /// <exception cref="ArgumentException">The type, mapping or lifetime is invalid.</exception>
    public static IServiceCollection AddCqrsStreamPipelineBehavior(
        this IServiceCollection services,
        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicConstructors)]
        Type behaviorType,
        ServiceLifetime lifetime = ServiceLifetime.Transient) =>
        RegisterPipelineBehavior(services, behaviorType, typeof(IStreamPipelineBehavior<,>), lifetime);

    /// <summary>
    ///     注册内置 <see cref="PerformanceBehavior{TRequest, TResponse}" /> 及其 <see cref="PerformanceBehaviorOptions" /> 配置。
    /// </summary>
    /// <param name="services">目标服务集合。</param>
    /// <param name="configure">
    ///     可选的性能监控配置委托；提供时会创建并登记新的 <see cref="PerformanceBehaviorOptions" /> 单例，
    ///     为 <see langword="null" /> 时保留已有注册或补充默认单例配置。
    /// </param>
    /// <param name="lifetime">管道行为的 DI 生命周期；默认为 <see cref="ServiceLifetime.Transient" />。</param>
    /// <returns>同一个 <paramref name="services" />，便于链式配置。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services" /> 为 <see langword="null" />。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lifetime" /> 不是有效的枚举值。</exception>
    public static IServiceCollection AddCqrsPerformanceBehavior(
        this IServiceCollection services,
        Action<PerformanceBehaviorOptions>? configure = null,
        ServiceLifetime lifetime = ServiceLifetime.Transient)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (!Enum.IsDefined(lifetime))
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime));
        }

        if (configure is not null)
        {
            var options = new PerformanceBehaviorOptions();
            configure(options);
            services.AddSingleton(options);
        }
        else
        {
            services.TryAddSingleton<PerformanceBehaviorOptions>();
        }

        return services.AddCqrsPipelineBehavior(typeof(PerformanceBehavior<,>), lifetime);
    }

    /// <summary>
    ///     注册内置 <see cref="ObservabilityBehavior{TRequest, TResponse}" />，启用零外部依赖的追踪、指标与
    ///     <see cref="ICqrsObserver" /> 回调管线。
    /// </summary>
    /// <param name="services">目标服务集合。</param>
    /// <param name="lifetime">管道行为的 DI 生命周期；默认为 <see cref="ServiceLifetime.Transient" />。</param>
    /// <returns>同一个 <paramref name="services" />，便于链式配置。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services" /> 为 <see langword="null" />。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lifetime" /> 不是有效的枚举值。</exception>
    public static IServiceCollection AddCqrsObservability(
        this IServiceCollection services,
        ServiceLifetime lifetime = ServiceLifetime.Transient)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (!Enum.IsDefined(lifetime))
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime));
        }

        return services.AddCqrsPipelineBehavior(typeof(ObservabilityBehavior<,>), lifetime);
    }

    /// <summary>
    ///     向容器追加一个基于类型激活的 <see cref="ICqrsObserver" /> 观察者实现。
    /// </summary>
    /// <typeparam name="TObserver">观察者实现类型。</typeparam>
    /// <param name="services">目标服务集合。</param>
    /// <param name="lifetime">观察者的 DI 生命周期；默认为 <see cref="ServiceLifetime.Singleton" />。</param>
    /// <returns>同一个 <paramref name="services" />，便于链式配置。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services" /> 为 <see langword="null" />。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lifetime" /> 不是有效的枚举值。</exception>
    public static IServiceCollection AddCqrsObserver<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TObserver>(
        this IServiceCollection services,
        ServiceLifetime lifetime = ServiceLifetime.Singleton)
        where TObserver : class, ICqrsObserver
    {
        ArgumentNullException.ThrowIfNull(services);
        if (!Enum.IsDefined(lifetime))
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime));
        }

        services.Add(ServiceDescriptor.Describe(typeof(ICqrsObserver), typeof(TObserver), lifetime));
        return services;
    }

    /// <summary>
    ///     向容器追加一个预先构造的 <see cref="ICqrsObserver" /> 单例观察者实例。
    /// </summary>
    /// <param name="services">目标服务集合。</param>
    /// <param name="observer">要注册的观察者实例。</param>
    /// <returns>同一个 <paramref name="services" />，便于链式配置。</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="services" /> 或 <paramref name="observer" /> 为 <see langword="null" />。
    /// </exception>
    public static IServiceCollection AddCqrsObserver(
        this IServiceCollection services,
        ICqrsObserver observer)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(observer);

        services.AddSingleton(observer);
        return services;
    }

    /// <summary>Validates the complete mapping before adding any descriptors to the collection.</summary>
    private static IServiceCollection RegisterPipelineBehavior(
        IServiceCollection services,
        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicConstructors)]
        Type behaviorType,
        Type contract,
        ServiceLifetime lifetime)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(behaviorType);
        if (!Enum.IsDefined(lifetime))
            throw new ArgumentOutOfRangeException(nameof(lifetime));
        if (!behaviorType.IsClass || behaviorType.IsAbstract ||
            (behaviorType.ContainsGenericParameters && !behaviorType.IsGenericTypeDefinition))
            throw new ArgumentException("A concrete closed type or generic type definition is required.", nameof(behaviorType));

        var mappings = behaviorType.GetInterfaces()
            .Where(type => type.IsGenericType && type.GetGenericTypeDefinition() == contract).ToArray();
        if (mappings.Length == 0)
            throw new ArgumentException($"The behavior must implement {contract}.", nameof(behaviorType));

        if (behaviorType.IsGenericTypeDefinition)
        {
            // Standard DI closes implementation parameters in service argument order; reordered or fixed
            // arguments would produce a different closed interface and must not be silently registered.
            var arguments = behaviorType.GetGenericArguments();
            if (arguments.Length != 2 || mappings.Length != 1 ||
                !mappings[0].GetGenericArguments().SequenceEqual(arguments))
                throw new ArgumentException("Open behaviors must map both generic parameters in declaration order.", nameof(behaviorType));
            services.Add(ServiceDescriptor.Describe(contract, behaviorType, lifetime));
        }
        else
        {
            foreach (var mapping in mappings)
                services.Add(ServiceDescriptor.Describe(mapping, behaviorType, lifetime));
        }
        return services;
    }
}
