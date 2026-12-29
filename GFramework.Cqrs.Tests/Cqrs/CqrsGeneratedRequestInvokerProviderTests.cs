// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using System.Threading;
using GFramework.Cqrs;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Internal;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Cqrs.Tests.Cqrs;

/// <summary>
///     验证 generated request/stream invoker provider 在纯 AOT 注册与分发路径下的接线、缓存与契约校验语义。
/// </summary>
[TestFixture]
[Category("Integration")]
[NonParallelizable]
internal sealed class CqrsGeneratedRequestInvokerProviderTests
{
    /// <summary>
    ///     在每个用例前重置 dispatcher 的静态缓存，避免跨用例共享状态影响断言。
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        GeneratedRequestPipelineTrackingBehavior.InvocationCount = 0;
        GeneratedStreamPipelineTrackingBehavior.InvocationCount = 0;
        ClearDispatcherCaches();
    }

    /// <summary>
    ///     在每个用例后清理静态缓存。
    /// </summary>
    [TearDown]
    public void TearDown()
    {
        GeneratedRequestPipelineTrackingBehavior.InvocationCount = 0;
        GeneratedStreamPipelineTrackingBehavior.InvocationCount = 0;
        ClearDispatcherCaches();
    }

    /// <summary>
    ///     验证注册 generated registry 后，会把 request invoker provider 注册到容器中。
    /// </summary>
    [Test]
    public void RegisterRegistry_Should_Register_Generated_Request_Invoker_Provider()
    {
        var container = new ServiceTestHost();
        CqrsTestRuntime.RegisterRegistry(container, new GeneratedRequestInvokerProviderRegistry());

        container.Freeze();
        var providers = container.GetAll<ICqrsRequestInvokerProvider>();

        Assert.That(
            providers.Select(static provider => provider.GetType()),
            Is.EqualTo([typeof(GeneratedRequestInvokerProviderRegistry)]));
    }

    /// <summary>
    ///     验证当实现类型隐藏、但 request handler interface 仍可直接表达时，
    ///     registrar 仍会把 generated request invoker provider 注册到容器中。
    /// </summary>
    [Test]
    public void RegisterRegistry_Should_Register_Generated_Request_Invoker_Provider_For_Hidden_Implementation()
    {
        var container = new ServiceTestHost();
        CqrsTestRuntime.RegisterRegistry(container, new HiddenImplementationGeneratedRequestInvokerProviderRegistry());

        container.Freeze();
        var providers = container.GetAll<ICqrsRequestInvokerProvider>();

        Assert.That(
            providers.Select(static provider => provider.GetType()),
            Is.EqualTo([typeof(HiddenImplementationGeneratedRequestInvokerProviderRegistry)]));
    }

    /// <summary>
    ///     验证注册 generated registry 后，会把 stream invoker provider 注册到容器中。
    /// </summary>
    [Test]
    public void RegisterRegistry_Should_Register_Generated_Stream_Invoker_Provider()
    {
        var container = new ServiceTestHost();
        CqrsTestRuntime.RegisterRegistry(container, new GeneratedStreamInvokerProviderRegistry());

        container.Freeze();
        var providers = container.GetAll<ICqrsStreamInvokerProvider>();

        Assert.That(
            providers.Select(static provider => provider.GetType()),
            Is.EqualTo([typeof(GeneratedStreamInvokerProviderRegistry)]));
    }

    /// <summary>
    ///     验证 direct generated-registry 注册入口只会接入指定 registry，而不会顺手把同一测试程序集里的其他 registry 一并注册。
    /// </summary>
    [Test]
    public void RegisterGeneratedRegistry_Should_Register_Only_The_Selected_Provider()
    {
        var container = new ServiceTestHost();
        var logger = NullLogger<CqrsGeneratedRequestInvokerProviderTests>.Instance;

        CqrsHandlerRegistrar.RegisterGeneratedRegistry(
            container.Services,
            new GeneratedRequestInvokerProviderRegistry(),
            logger);

        container.Freeze();
        var requestProviders = container.GetAll<ICqrsRequestInvokerProvider>();
        var streamProviders = container.GetAll<ICqrsStreamInvokerProvider>();

        Assert.Multiple(() =>
        {
            Assert.That(
                requestProviders.Select(static provider => provider.GetType()),
                Is.EqualTo([typeof(GeneratedRequestInvokerProviderRegistry)]));
            Assert.That(streamProviders, Is.Empty);
        });
    }

    /// <summary>
    ///     验证当实现类型隐藏、但 stream handler interface 仍可直接表达时，
    ///     registrar 仍会把 generated stream invoker provider 注册到容器中。
    /// </summary>
    [Test]
    public void RegisterRegistry_Should_Register_Generated_Stream_Invoker_Provider_For_Hidden_Implementation()
    {
        var container = new ServiceTestHost();
        CqrsTestRuntime.RegisterRegistry(container, new HiddenImplementationGeneratedStreamInvokerProviderRegistry());

        container.Freeze();
        var providers = container.GetAll<ICqrsStreamInvokerProvider>();

        Assert.That(
            providers.Select(static provider => provider.GetType()),
            Is.EqualTo([typeof(HiddenImplementationGeneratedStreamInvokerProviderRegistry)]));
    }

    /// <summary>
    ///     验证 dispatcher 在首次创建 request binding 时，会消费 generated request invoker provider。
    /// </summary>
    [Test]
    public async Task SendAsync_Should_Use_Generated_Request_Invoker_When_Provider_Is_Registered()
    {
        var container = new ServiceTestHost();
        CqrsTestRuntime.RegisterRegistry(container, new GeneratedRequestInvokerProviderRegistry());
        container.Freeze();

        var context = new CqrsTestHost(container);
        var response = await context.SendRequestAsync(new GeneratedRequestInvokerRequest("payload")).ConfigureAwait(false);
        Assert.That(response, Is.EqualTo("generated:payload"));
    }

    /// <summary>
    ///     验证当实现类型隐藏、但 request handler interface 仍可直接表达时，
    ///     dispatcher 仍会消费 generated request invoker descriptor。
    /// </summary>
    [Test]
    public async Task SendAsync_Should_Use_Generated_Request_Invoker_For_Hidden_Implementation_When_Provider_Is_Registered()
    {
        var container = new ServiceTestHost();
        CqrsTestRuntime.RegisterRegistry(container, new HiddenImplementationGeneratedRequestInvokerProviderRegistry());
        container.Freeze();

        var context = new CqrsTestHost(container);
        var response = await context.SendRequestAsync(
            new HiddenImplementationRequestInvokerContainer.VisibleRequest("payload")).ConfigureAwait(false);
        Assert.That(response, Is.EqualTo("generated-hidden:payload"));
    }

    /// <summary>
    ///     验证 generated request invoker 与 request pipeline 行为同时存在时，
    ///     dispatcher 仍会保持 generated invoker 优先，并正确复用现有 request 执行链。
    /// </summary>
    [Test]
    public async Task SendAsync_Should_Use_Generated_Request_Invoker_Inside_Request_Pipeline()
    {
        var container = new ServiceTestHost();
        container.Services.AddCqrsPipelineBehavior<GeneratedRequestPipelineTrackingBehavior>();
        CqrsTestRuntime.RegisterRegistry(container, new GeneratedRequestInvokerProviderRegistry());
        container.Freeze();

        var context = new CqrsTestHost(container);
        var response = await context.SendRequestAsync(new GeneratedRequestInvokerRequest("payload")).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(response, Is.EqualTo("generated:payload"));
            Assert.That(GeneratedRequestPipelineTrackingBehavior.InvocationCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证 dispatcher 在首次创建 stream binding 时，会消费 generated stream invoker provider。
    /// </summary>
    [Test]
    public async Task CreateStream_Should_Use_Generated_Stream_Invoker_When_Provider_Is_Registered()
    {
        var container = new ServiceTestHost();
        CqrsTestRuntime.RegisterRegistry(container, new GeneratedStreamInvokerProviderRegistry());
        container.Freeze();

        var context = new CqrsTestHost(container);
        var results = await DrainAsync(context.CreateStream(new GeneratedStreamInvokerRequest(3))).ConfigureAwait(false);
        Assert.That(results, Is.EqualTo([30, 31]));
    }

    /// <summary>
    ///     验证 generated stream invoker 与 stream pipeline 行为同时存在时，
    ///     dispatcher 仍会保持 generated invoker 优先，并正确包裹到行为链内。
    /// </summary>
    [Test]
    public async Task CreateStream_Should_Use_Generated_Stream_Invoker_Inside_Stream_Pipeline()
    {
        var container = new ServiceTestHost();
        container.Services.AddCqrsStreamPipelineBehavior<GeneratedStreamPipelineTrackingBehavior>();
        CqrsTestRuntime.RegisterRegistry(container, new GeneratedStreamInvokerProviderRegistry());
        container.Freeze();

        var context = new CqrsTestHost(container);
        var results = await DrainAsync(context.CreateStream(new GeneratedStreamInvokerRequest(3))).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(results, Is.EqualTo([30, 31]));
            Assert.That(GeneratedStreamPipelineTrackingBehavior.InvocationCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证 generated stream binding 与对应的 pipeline executor 在首次建流后会被缓存并复用，
    ///     同时保持 generated invoker 的结果与行为执行语义不变。
    /// </summary>
    [Test]
    public async Task CreateStream_Should_Reuse_Cached_Generated_Stream_Binding_And_Pipeline_Executor()
    {
        var container = new ServiceTestHost();
        container.Services.AddCqrsStreamPipelineBehavior<GeneratedStreamPipelineTrackingBehavior>();
        CqrsTestRuntime.RegisterRegistry(container, new GeneratedStreamInvokerProviderRegistry());
        container.Freeze();

        var streamBindings = GetDispatcherCacheField("StreamDispatchBindings");
        var requestType = typeof(GeneratedStreamInvokerRequest);
        var responseType = typeof(int);

        Assert.That(
            GetStreamPipelineExecutorValue(streamBindings, requestType, responseType, 1),
            Is.Null);

        var context = new CqrsTestHost(container);
        var firstResults = await DrainAsync(context.CreateStream(new GeneratedStreamInvokerRequest(3))).ConfigureAwait(false);
        var bindingAfterFirstDispatch = GetPairCacheValue(streamBindings, requestType, responseType);
        var executorAfterFirstDispatch = GetStreamPipelineExecutorValue(streamBindings, requestType, responseType, 1);

        var secondResults = await DrainAsync(context.CreateStream(new GeneratedStreamInvokerRequest(3))).ConfigureAwait(false);
        var bindingAfterSecondDispatch = GetPairCacheValue(streamBindings, requestType, responseType);
        var executorAfterSecondDispatch = GetStreamPipelineExecutorValue(streamBindings, requestType, responseType, 1);

        Assert.Multiple(() =>
        {
            Assert.That(firstResults, Is.EqualTo([30, 31]));
            Assert.That(secondResults, Is.EqualTo([30, 31]));
            Assert.That(bindingAfterFirstDispatch, Is.Not.Null);
            Assert.That(bindingAfterSecondDispatch, Is.SameAs(bindingAfterFirstDispatch));
            Assert.That(executorAfterFirstDispatch, Is.Not.Null);
            Assert.That(executorAfterSecondDispatch, Is.SameAs(executorAfterFirstDispatch));
            Assert.That(GeneratedStreamPipelineTrackingBehavior.InvocationCount, Is.EqualTo(2));
        });
    }

    /// <summary>
    ///     验证当实现类型隐藏、但 stream handler interface 仍可直接表达时，
    ///     dispatcher 仍会消费 generated stream invoker descriptor。
    /// </summary>
    [Test]
    public async Task CreateStream_Should_Use_Generated_Stream_Invoker_For_Hidden_Implementation_When_Provider_Is_Registered()
    {
        var container = new ServiceTestHost();
        CqrsTestRuntime.RegisterRegistry(container, new HiddenImplementationGeneratedStreamInvokerProviderRegistry());
        container.Freeze();

        var context = new CqrsTestHost(container);
        var results = await DrainAsync(
            context.CreateStream(new HiddenImplementationStreamInvokerContainer.VisibleStreamRequest(3))).ConfigureAwait(false);
        Assert.That(results, Is.EqualTo([300, 301]));
    }

    /// <summary>
    ///     验证当 request descriptor 枚举返回重复 request-response pair 时，
    ///     registrar 会稳定保留首个有效描述符，并忽略后续重复项。
    /// </summary>
    [Test]
    public async Task SendAsync_Should_Use_First_Generated_Request_Descriptor_When_Duplicates_Are_Enumerated()
    {
        var container = new ServiceTestHost();
        CqrsTestRuntime.RegisterRegistry(container, new DuplicateEnumeratingRequestInvokerProviderRegistry());
        container.Freeze();

        var context = new CqrsTestHost(container);
        var response = await context.SendRequestAsync(new GeneratedRequestInvokerRequest("payload")).ConfigureAwait(false);
        Assert.That(response, Is.EqualTo("generated:payload"));
    }

    /// <summary>
    ///     验证当 stream descriptor 枚举返回重复 request-response pair 时，
    ///     registrar 会稳定保留首个有效描述符，并忽略后续重复项。
    /// </summary>
    [Test]
    public async Task CreateStream_Should_Use_First_Generated_Stream_Descriptor_When_Duplicates_Are_Enumerated()
    {
        var container = new ServiceTestHost();
        CqrsTestRuntime.RegisterRegistry(container, new DuplicateEnumeratingStreamInvokerProviderRegistry());
        container.Freeze();

        var context = new CqrsTestHost(container);
        var results = await DrainAsync(context.CreateStream(new GeneratedStreamInvokerRequest(3))).ConfigureAwait(false);
        Assert.That(results, Is.EqualTo([30, 31]));
    }

    /// <summary>
    ///     验证当首个 request descriptor 无效、后续同键 descriptor 有效时，
    ///     registrar 不会因为过早去重而丢掉本可注册的 generated descriptor。
    /// </summary>
    [Test]
    public async Task SendAsync_Should_Use_Later_Valid_Generated_Request_Descriptor_When_First_Duplicate_Is_Invalid()
    {
        var container = new ServiceTestHost();
        CqrsTestRuntime.RegisterRegistry(container, new InvalidThenValidDuplicateRequestInvokerProviderRegistry());
        container.Freeze();

        var context = new CqrsTestHost(container);
        var response = await context.SendRequestAsync(new GeneratedRequestInvokerRequest("payload")).ConfigureAwait(false);
        Assert.That(response, Is.EqualTo("generated:payload"));
    }

    /// <summary>
    ///     验证当首个 stream descriptor 无效、后续同键 descriptor 有效时，
    ///     registrar 不会因为过早去重而丢掉本可注册的 generated descriptor。
    /// </summary>
    [Test]
    public async Task CreateStream_Should_Use_Later_Valid_Generated_Stream_Descriptor_When_First_Duplicate_Is_Invalid()
    {
        var container = new ServiceTestHost();
        CqrsTestRuntime.RegisterRegistry(container, new InvalidThenValidDuplicateStreamInvokerProviderRegistry());
        container.Freeze();

        var context = new CqrsTestHost(container);
        var results = await DrainAsync(context.CreateStream(new GeneratedStreamInvokerRequest(3))).ConfigureAwait(false);
        Assert.That(results, Is.EqualTo([30, 31]));
    }

    /// <summary>
    ///     验证当 provider 未提供可枚举描述符或返回空集合时，强类型 <see cref="ICqrsTypedRuntime" /> 路径仍可直接执行处理器。
    /// </summary>
    [Test]
    public async Task TypedRuntime_Should_Still_Dispatch_When_Provider_Enumerates_No_Descriptors()
    {
        var container = new ServiceTestHost();
        CqrsTestRuntime.RegisterRegistry(container, new EmptyEnumeratingRequestInvokerProviderRegistry());
        container.Freeze();

        var typedRuntime = container.GetRequiredService<ICqrsTypedRuntime>();
        var response = await typedRuntime
            .SendAsync<GeneratedRequestInvokerRequest, string>(new GeneratedRequestInvokerRequest("payload"))
            .ConfigureAwait(false);
        Assert.That(response, Is.EqualTo("runtime:payload"));
    }

    private sealed class GeneratedRequestPipelineTrackingBehavior
        : IPipelineBehavior<GeneratedRequestInvokerRequest, string>
    {
        private static int _invocationCount;

        /// <summary>获取或设置管道行为被调用的次数。</summary>
        public static int InvocationCount
        {
            get => Volatile.Read(ref _invocationCount);
            set => Volatile.Write(ref _invocationCount, value);
        }

        /// <inheritdoc />
        public ValueTask<string> Handle(
            GeneratedRequestInvokerRequest message,
            MessageHandlerDelegate<GeneratedRequestInvokerRequest, string> next,
            CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _invocationCount);
            return next(message, cancellationToken);
        }
    }

    private sealed class EmptyEnumeratingRequestInvokerProviderRegistry :
        ICqrsHandlerRegistry,
        ICqrsRequestInvokerProvider,
        IEnumeratesCqrsRequestInvokerDescriptors
    {
        /// <inheritdoc />
        public void Register(IServiceCollection services, ILogger logger)
        {
            services.AddTransient<IRequestHandler<GeneratedRequestInvokerRequest, string>, GeneratedRequestInvokerRequestHandler>();
        }

        /// <inheritdoc />
        public bool TryGetDescriptor(Type requestType, Type responseType, out CqrsRequestInvokerDescriptor? descriptor)
        {
            descriptor = null;
            return false;
        }

        /// <inheritdoc />
        public IReadOnlyList<CqrsRequestInvokerDescriptorEntry> GetDescriptors() => [];
    }

    private sealed class DuplicateEnumeratingRequestInvokerProviderRegistry :
        ICqrsHandlerRegistry,
        ICqrsRequestInvokerProvider,
        IEnumeratesCqrsRequestInvokerDescriptors
    {
        private static readonly CqrsRequestInvokerDescriptor FirstDescriptor =
            CqrsRequestInvokerDescriptor.Create<GeneratedRequestInvokerRequest, string>(
                typeof(IRequestHandler<GeneratedRequestInvokerRequest, string>),
                InvokeFirst);

        private static readonly CqrsRequestInvokerDescriptor SecondDescriptor =
            CqrsRequestInvokerDescriptor.Create<GeneratedRequestInvokerRequest, string>(
                typeof(IRequestHandler<GeneratedRequestInvokerRequest, string>),
                InvokeSecond);

        /// <inheritdoc />
        public void Register(IServiceCollection services, ILogger logger)
        {
            services.AddTransient<IRequestHandler<GeneratedRequestInvokerRequest, string>, GeneratedRequestInvokerRequestHandler>();
        }

        /// <inheritdoc />
        public bool TryGetDescriptor(Type requestType, Type responseType, out CqrsRequestInvokerDescriptor? descriptor)
        {
            if (requestType == typeof(GeneratedRequestInvokerRequest) && responseType == typeof(string))
            {
                descriptor = FirstDescriptor;
                return true;
            }

            descriptor = null;
            return false;
        }

        /// <inheritdoc />
        public IReadOnlyList<CqrsRequestInvokerDescriptorEntry> GetDescriptors() =>
        [
            new(typeof(GeneratedRequestInvokerRequest), typeof(string), FirstDescriptor),
            new(typeof(GeneratedRequestInvokerRequest), typeof(string), SecondDescriptor),
        ];

        private static ValueTask<string> InvokeFirst(object handler, object request, CancellationToken cancellationToken) =>
            ValueTask.FromResult($"generated:{((GeneratedRequestInvokerRequest)request).Value}");

        private static ValueTask<string> InvokeSecond(object handler, object request, CancellationToken cancellationToken) =>
            ValueTask.FromResult($"duplicate:{((GeneratedRequestInvokerRequest)request).Value}");
    }

    private sealed class DuplicateEnumeratingStreamInvokerProviderRegistry :
        ICqrsHandlerRegistry,
        ICqrsStreamInvokerProvider,
        IEnumeratesCqrsStreamInvokerDescriptors
    {
        private static readonly CqrsStreamInvokerDescriptor FirstDescriptor =
            CqrsStreamInvokerDescriptor.Create<GeneratedStreamInvokerRequest, int>(
                typeof(IStreamRequestHandler<GeneratedStreamInvokerRequest, int>),
                InvokeFirst);

        private static readonly CqrsStreamInvokerDescriptor SecondDescriptor =
            CqrsStreamInvokerDescriptor.Create<GeneratedStreamInvokerRequest, int>(
                typeof(IStreamRequestHandler<GeneratedStreamInvokerRequest, int>),
                InvokeSecond);

        /// <inheritdoc />
        public void Register(IServiceCollection services, ILogger logger)
        {
            services.AddTransient<IStreamRequestHandler<GeneratedStreamInvokerRequest, int>, GeneratedStreamInvokerRequestHandler>();
        }

        /// <inheritdoc />
        public bool TryGetDescriptor(Type requestType, Type responseType, out CqrsStreamInvokerDescriptor? descriptor)
        {
            if (requestType == typeof(GeneratedStreamInvokerRequest) && responseType == typeof(int))
            {
                descriptor = FirstDescriptor;
                return true;
            }

            descriptor = null;
            return false;
        }

        /// <inheritdoc />
        public IReadOnlyList<CqrsStreamInvokerDescriptorEntry> GetDescriptors() =>
        [
            new(typeof(GeneratedStreamInvokerRequest), typeof(int), FirstDescriptor),
            new(typeof(GeneratedStreamInvokerRequest), typeof(int), SecondDescriptor),
        ];

        private static async IAsyncEnumerable<int> InvokeFirst(
            object handler,
            object request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var start = ((GeneratedStreamInvokerRequest)request).Start;
            yield return start * 10;
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            yield return start * 10 + 1;
        }

        private static async IAsyncEnumerable<int> InvokeSecond(
            object handler,
            object request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            yield return 999;
        }
    }

    private sealed class InvalidThenValidDuplicateRequestInvokerProviderRegistry :
        ICqrsHandlerRegistry,
        ICqrsRequestInvokerProvider,
        IEnumeratesCqrsRequestInvokerDescriptors
    {
        private static readonly CqrsRequestInvokerDescriptor MismatchedDescriptor =
            CqrsRequestInvokerDescriptor.Create<GeneratedRequestInvokerRequest, string>(
                typeof(IRequestHandler<GeneratedRequestInvokerRequest, string>),
                InvokeMismatched);

        private static readonly CqrsRequestInvokerDescriptor ValidDescriptor =
            CqrsRequestInvokerDescriptor.Create<GeneratedRequestInvokerRequest, string>(
                typeof(IRequestHandler<GeneratedRequestInvokerRequest, string>),
                InvokeValid);

        /// <inheritdoc />
        public void Register(IServiceCollection services, ILogger logger)
        {
            services.AddTransient<IRequestHandler<GeneratedRequestInvokerRequest, string>, GeneratedRequestInvokerRequestHandler>();
        }

        /// <inheritdoc />
        public bool TryGetDescriptor(Type requestType, Type responseType, out CqrsRequestInvokerDescriptor? descriptor)
        {
            if (requestType == typeof(GeneratedRequestInvokerRequest) && responseType == typeof(string))
            {
                descriptor = ValidDescriptor;
                return true;
            }

            descriptor = null;
            return false;
        }

        /// <inheritdoc />
        public IReadOnlyList<CqrsRequestInvokerDescriptorEntry> GetDescriptors() =>
        [
            new(typeof(GeneratedRequestInvokerRequest), typeof(string), MismatchedDescriptor),
            new(typeof(GeneratedRequestInvokerRequest), typeof(string), ValidDescriptor),
        ];

        private static ValueTask<string> InvokeMismatched(object handler, object request, CancellationToken cancellationToken) =>
            ValueTask.FromResult("mismatched");

        private static ValueTask<string> InvokeValid(object handler, object request, CancellationToken cancellationToken) =>
            ValueTask.FromResult($"generated:{((GeneratedRequestInvokerRequest)request).Value}");
    }

    private sealed class InvalidThenValidDuplicateStreamInvokerProviderRegistry :
        ICqrsHandlerRegistry,
        ICqrsStreamInvokerProvider,
        IEnumeratesCqrsStreamInvokerDescriptors
    {
        private static readonly CqrsStreamInvokerDescriptor MismatchedDescriptor =
            CqrsStreamInvokerDescriptor.Create<GeneratedStreamInvokerRequest, int>(
                typeof(IStreamRequestHandler<GeneratedStreamInvokerRequest, int>),
                InvokeMismatched);

        private static readonly CqrsStreamInvokerDescriptor ValidDescriptor =
            CqrsStreamInvokerDescriptor.Create<GeneratedStreamInvokerRequest, int>(
                typeof(IStreamRequestHandler<GeneratedStreamInvokerRequest, int>),
                InvokeValid);

        /// <inheritdoc />
        public void Register(IServiceCollection services, ILogger logger)
        {
            services.AddTransient<IStreamRequestHandler<GeneratedStreamInvokerRequest, int>, GeneratedStreamInvokerRequestHandler>();
        }

        /// <inheritdoc />
        public bool TryGetDescriptor(Type requestType, Type responseType, out CqrsStreamInvokerDescriptor? descriptor)
        {
            if (requestType == typeof(GeneratedStreamInvokerRequest) && responseType == typeof(int))
            {
                descriptor = ValidDescriptor;
                return true;
            }

            descriptor = null;
            return false;
        }

        /// <inheritdoc />
        public IReadOnlyList<CqrsStreamInvokerDescriptorEntry> GetDescriptors() =>
        [
            new(typeof(GeneratedStreamInvokerRequest), typeof(int), MismatchedDescriptor),
            new(typeof(GeneratedStreamInvokerRequest), typeof(int), ValidDescriptor),
        ];

        private static async IAsyncEnumerable<int> InvokeMismatched(
            object handler,
            object request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            yield return -1;
        }

        private static async IAsyncEnumerable<int> InvokeValid(
            object handler,
            object request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var start = ((GeneratedStreamInvokerRequest)request).Start;
            yield return start * 10;
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            yield return start * 10 + 1;
        }
    }

    private static async Task<List<T>> DrainAsync<T>(IAsyncEnumerable<T> stream)
    {
        var results = new List<T>();
        await foreach (var item in stream.ConfigureAwait(false))
        {
            results.Add(item);
        }

        return results;
    }

    private static void ClearDispatcherCaches()
    {
        ClearCache(GetDispatcherCacheField("NotificationDispatchBindings"));
        ClearCache(GetDispatcherCacheField("RequestDispatchBindings"));
        ClearCache(GetDispatcherCacheField("StreamDispatchBindings"));
        ClearCache(GetDispatcherCacheField("GeneratedRequestInvokers"));
        ClearCache(GetDispatcherCacheField("GeneratedStreamInvokers"));
        ClearCache(GetDispatcherCacheField("GeneratedNotificationInvokers"));
    }

    private static object GetDispatcherCacheField(string fieldName)
    {
        var dispatcherType = typeof(CqrsRuntimeFactory).Assembly
            .GetType("GFramework.Cqrs.Internal.CqrsDispatcher", throwOnError: true)!;
        var field = dispatcherType.GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Static);
        Assert.That(field, Is.Not.Null, $"Missing dispatcher cache field {fieldName}.");
        return field!.GetValue(null)!;
    }

    private static void ClearCache(object cache)
    {
        var method = cache.GetType().GetMethod("Clear", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null);
        _ = method!.Invoke(cache, parameters: null);
    }

    private static object? GetPairCacheValue(object cache, Type primaryType, Type secondaryType)
    {
        var method = cache.GetType().GetMethod("GetValueOrDefaultForTesting", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null);
        return method!.Invoke(cache, [primaryType, secondaryType]);
    }

    private static object? GetStreamPipelineExecutorValue(object streamBindings, Type requestType, Type responseType, int behaviorCount)
    {
        var bindingBox = GetPairCacheValue(streamBindings, requestType, responseType);
        if (bindingBox is null)
            return null;

        var getMethod = bindingBox.GetType().GetMethod("Get", BindingFlags.Instance | BindingFlags.Public)!
            .MakeGenericMethod(responseType);
        var binding = getMethod.Invoke(bindingBox, parameters: null)!;
        var executorMethod = binding.GetType().GetMethod("GetPipelineExecutorForTesting", BindingFlags.Instance | BindingFlags.Public)!;
        return executorMethod.Invoke(binding, [behaviorCount]);
    }
}
