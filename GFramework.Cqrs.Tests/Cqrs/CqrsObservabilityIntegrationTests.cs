// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Cqrs;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Cqrs.Behaviors;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace GFramework.Cqrs.Tests.Cqrs;

/// <summary>
///     验证 <see cref="CqrsServiceCollectionExtensions.AddCqrsPerformanceBehavior" />、
///     <see cref="CqrsServiceCollectionExtensions.AddCqrsObservability" /> 与
///     <see cref="CqrsServiceCollectionExtensions.AddCqrsObserver{TObserver}" /> 在标准 DI 与 CQRS 运行时中的端到端接线。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class CqrsObservabilityIntegrationTests
{
    /// <summary>验证 AddCqrsPerformanceBehavior 与 AddCqrsObservability 在开启严格容器校验时可正常解析并协同执行。</summary>
    [Test]
    public async Task AddCqrsPerformanceAndObservability_WorkEndToEndWithStrictValidation()
    {
        var slowContexts = new List<PerformanceBehaviorSlowRequestContext>();
        var instanceObserver = new CollectingObserver("instance");
        var typedObserverState = new TypedObserverState();

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddSingleton(typedObserverState);
        services.AddTransient<IRequestHandler<EchoRequest, string>, EchoRequestHandler>();
        services.AddCqrsPerformanceBehavior(options =>
        {
            options.WarningThreshold = TimeSpan.Zero;
            options.OnSlowRequest = slowContexts.Add;
        });
        services.AddCqrsObservability();
        services.AddCqrsObserver(instanceObserver);
        services.AddCqrsObserver<TypedObserver>();

        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true,
        });

        var runtime = provider.GetRequiredService<ICqrsRuntime>();
        var response = await runtime.SendAsync(new EchoRequest("hello")).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(response, Is.EqualTo("echo:hello"));
            Assert.That(slowContexts, Has.Count.EqualTo(1));
            Assert.That(slowContexts[0].RequestType, Is.EqualTo(typeof(EchoRequest)));
            Assert.That(instanceObserver.Events, Is.EqualTo(["instance:start:EchoRequest", "instance:complete:EchoRequest"]));
            Assert.That(typedObserverState.Events, Is.EqualTo(["typed:start:EchoRequest", "typed:complete:EchoRequest"]));
        });
    }

    /// <summary>验证 AddCqrsPerformanceBehavior 不传配置委托时会保留预先注册的 PerformanceBehaviorOptions 实例。</summary>
    [Test]
    public async Task AddCqrsPerformanceBehavior_WithoutConfigure_PreservesExistingOptions()
    {
        var slowContexts = new List<PerformanceBehaviorSlowRequestContext>();
        var existingOptions = new PerformanceBehaviorOptions
        {
            WarningThreshold = TimeSpan.Zero,
            OnSlowRequest = slowContexts.Add,
        };

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddSingleton(existingOptions);
        services.AddTransient<IRequestHandler<EchoRequest, string>, EchoRequestHandler>();
        services.AddCqrsPerformanceBehavior();

        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true,
        });

        var runtime = provider.GetRequiredService<ICqrsRuntime>();
        _ = await runtime.SendAsync(new EchoRequest("existing")).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(provider.GetRequiredService<PerformanceBehaviorOptions>(), Is.SameAs(existingOptions));
            Assert.That(slowContexts, Has.Count.EqualTo(1));
        });
    }

    /// <summary>验证 Scoped 运行时下 AddCqrsObservability 与 Scoped 观察者正确绑定调用方作用域。</summary>
    [Test]
    public async Task AddCqrsObservability_WithScopedRuntimeAndScopedObserver_IsolatesScopes()
    {
        var services = new ServiceCollection();
        services.AddScopedCqrsRuntime();
        services.AddScoped<ScopedObserverRecorder>();
        services.AddTransient<IRequestHandler<EchoRequest, string>, EchoRequestHandler>();
        services.AddCqrsObservability(ServiceLifetime.Scoped);
        services.AddCqrsObserver<ScopedObserver>(ServiceLifetime.Scoped);

        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true,
        });

        await using var scope1 = provider.CreateAsyncScope();
        await using var scope2 = provider.CreateAsyncScope();

        var runtime1 = scope1.ServiceProvider.GetRequiredService<ICqrsRuntime>();
        var recorder1 = scope1.ServiceProvider.GetRequiredService<ScopedObserverRecorder>();
        var recorder2 = scope2.ServiceProvider.GetRequiredService<ScopedObserverRecorder>();

        _ = await runtime1.SendAsync(new EchoRequest("scoped")).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(recorder1.CompletedCount, Is.EqualTo(1));
            Assert.That(recorder2.CompletedCount, Is.EqualTo(0));
        });
    }

    /// <summary>验证注册扩展对空服务集合、空观察者与非法生命周期抛出参数异常。</summary>
    [Test]
    public void RegistrationExtensions_ValidateArguments()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentNullException>(() => ((IServiceCollection)null!).AddCqrsPerformanceBehavior());
        Assert.Throws<ArgumentNullException>(() => ((IServiceCollection)null!).AddCqrsObservability());
        Assert.Throws<ArgumentNullException>(() => ((IServiceCollection)null!).AddCqrsObserver<TypedObserver>());
        Assert.Throws<ArgumentNullException>(() => ((IServiceCollection)null!).AddCqrsObserver(new CollectingObserver("x")));
        Assert.Throws<ArgumentNullException>(() => services.AddCqrsObserver((ICqrsObserver)null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => services.AddCqrsPerformanceBehavior(lifetime: (ServiceLifetime)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => services.AddCqrsObservability((ServiceLifetime)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => services.AddCqrsObserver<TypedObserver>((ServiceLifetime)99));
    }

    /// <summary>集成测试使用的简单请求。</summary>
    /// <param name="Value">请求载荷。</param>
    private sealed record EchoRequest(string Value) : IRequest<string>;

    /// <summary>集成测试使用的请求处理器。</summary>
    private sealed class EchoRequestHandler : IRequestHandler<EchoRequest, string>
    {
        /// <inheritdoc />
        public ValueTask<string> Handle(EchoRequest request, CancellationToken cancellationToken) =>
            ValueTask.FromResult($"echo:{request.Value}");
    }

    /// <summary>直接注册的实例观察者。</summary>
    /// <param name="prefix">事件前缀。</param>
    private sealed class CollectingObserver(string prefix) : ICqrsObserver
    {
        /// <summary>获取记录的事件序列。</summary>
        public List<string> Events { get; } = [];

        /// <inheritdoc />
        public void OnRequestStarted(CqrsExecutionContext context) => Events.Add($"{prefix}:start:{context.RequestName}");

        /// <inheritdoc />
        public void OnRequestCompleted(CqrsExecutionContext context, TimeSpan elapsed) => Events.Add($"{prefix}:complete:{context.RequestName}");

        /// <inheritdoc />
        public void OnRequestFailed(CqrsExecutionContext context, TimeSpan elapsed, Exception exception) => Events.Add($"{prefix}:fail:{context.RequestName}");
    }

    /// <summary>用于类型激活观察者的共享记录状态。</summary>
    private sealed class TypedObserverState
    {
        /// <summary>获取记录的事件序列。</summary>
        public List<string> Events { get; } = [];
    }

    /// <summary>依赖容器状态的 DI 激活观察者。</summary>
    /// <param name="state">共享状态容器。</param>
    private sealed class TypedObserver(TypedObserverState state) : ICqrsObserver
    {
        /// <inheritdoc />
        public void OnRequestStarted(CqrsExecutionContext context) => state.Events.Add($"typed:start:{context.RequestName}");

        /// <inheritdoc />
        public void OnRequestCompleted(CqrsExecutionContext context, TimeSpan elapsed) => state.Events.Add($"typed:complete:{context.RequestName}");

        /// <inheritdoc />
        public void OnRequestFailed(CqrsExecutionContext context, TimeSpan elapsed, Exception exception) => state.Events.Add($"typed:fail:{context.RequestName}");
    }

    /// <summary>作用域级别的观察计数状态。</summary>
    private sealed class ScopedObserverRecorder
    {
        /// <summary>获取当前作用域内完成的请求次数。</summary>
        public int CompletedCount
        {
            get; set;
        }
    }

    /// <summary>绑定作用域状态的观察者实现。</summary>
    /// <param name="recorder">作用域计数器。</param>
    private sealed class ScopedObserver(ScopedObserverRecorder recorder) : ICqrsObserver
    {
        /// <inheritdoc />
        public void OnRequestStarted(CqrsExecutionContext context)
        {
        }

        /// <inheritdoc />
        public void OnRequestCompleted(CqrsExecutionContext context, TimeSpan elapsed) => recorder.CompletedCount++;

        /// <inheritdoc />
        public void OnRequestFailed(CqrsExecutionContext context, TimeSpan elapsed, Exception exception)
        {
        }
    }
}
