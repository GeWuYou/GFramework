// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using GFramework.Cqrs.SourceGenerators.Cqrs;
using GFramework.SourceGenerators.Tests.Core;

namespace GFramework.SourceGenerators.Tests.Cqrs;

/// <summary>
///     Verifies end-to-end compilation and runtime behavior of the direct-dispatch monomorphized <c>CqrsMediator.g.cs</c>.
/// </summary>
public partial class CqrsHandlerRegistryGeneratorTests
{
    private const string DirectContractsPrefix = """
        #nullable enable
        namespace Microsoft.Extensions.DependencyInjection
        {
            public interface IServiceCollection { }
            public static class ServiceCollectionServiceExtensions
            {
                public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                public static void AddScoped(IServiceCollection services, Type serviceType, Type implementationType) { }
                public static void AddSingleton(IServiceCollection services, Type serviceType, Type implementationType) { }
            }
        }

        namespace Microsoft.Extensions.Logging
        {
            public interface ILogger { }
            public static class LoggerExtensions
            {
                public static void LogDebug(ILogger logger, string message, params object[] args) { }
            }
        }

        namespace GFramework.Cqrs.Abstractions.Cqrs
        {
            public interface IRequest<TResponse> { }
            public interface INotification { }
            public interface IStreamRequest<TResponse> { }
            public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse>
            {
                ValueTask<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
            }
            public interface INotificationHandler<in TNotification> where TNotification : INotification
            {
                ValueTask Handle(TNotification notification, CancellationToken cancellationToken);
            }
            public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse>
            {
                IAsyncEnumerable<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
            }
            public enum CqrsDirectNotificationMode { None = 0, Sequential = 1, TaskWhenAll = 2 }
            public interface ICqrsRuntime
            {
                ValueTask<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);
                ValueTask PublishAsync<TNotification>(TNotification notification, CancellationToken cancellationToken = default) where TNotification : INotification;
                IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default);
            }
            public interface ICqrsTypedRuntime : ICqrsRuntime
            {
                ValueTask<TResponse> SendAsync<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest<TResponse>;
                IAsyncEnumerable<TResponse> CreateStream<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IStreamRequest<TResponse>;
            }
            public interface ICqrsDirectDispatchRuntime : ICqrsTypedRuntime
            {
                bool IsDisposed { get; }
                bool TryGetDirectRequestDelegate<TRequest, TResponse>(out Func<TRequest, CancellationToken, ValueTask<TResponse>>? invoker) where TRequest : IRequest<TResponse>;
                bool TryGetDirectNotificationHandlers<TNotification>(out INotificationHandler<TNotification>[]? handlers, out CqrsDirectNotificationMode mode) where TNotification : INotification;
                bool TryGetDirectStreamDelegate<TRequest, TResponse>(out Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>>? invoker) where TRequest : IStreamRequest<TResponse>;
            }
            public enum CqrsHandlerLifetime { Transient = 0, Scoped = 1, Singleton = 2 }
            [AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
            public sealed class CqrsHandlerLifetimeAttribute : Attribute
            {
                public CqrsHandlerLifetimeAttribute(CqrsHandlerLifetime lifetime) { Lifetime = lifetime; }
                public CqrsHandlerLifetime Lifetime { get; }
            }
            [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
            public sealed class GenerateCqrsMediatorAttribute : Attribute
            {
                public string? TypeName { get; set; }
                public string? Namespace { get; set; }
            }
        }

        namespace GFramework.Cqrs
        {
            public interface ICqrsHandlerRegistry
            {
                void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
            }
            public sealed class CqrsNotificationInvokerDescriptor
            {
                public static CqrsNotificationInvokerDescriptor Create<TNotification>(Type handlerType, Func<object, object, CancellationToken, ValueTask> invoker) where TNotification : GFramework.Cqrs.Abstractions.Cqrs.INotification => new();
                public static CqrsNotificationInvokerDescriptor CreateDirect<TNotification>(Type handlerType, Func<object, object, CancellationToken, ValueTask> invoker) where TNotification : GFramework.Cqrs.Abstractions.Cqrs.INotification => new();
            }
            public sealed record CqrsNotificationInvokerDescriptorEntry(Type NotificationType, CqrsNotificationInvokerDescriptor Descriptor);
            public interface ICqrsNotificationInvokerProvider
            {
                bool TryGetDescriptor(Type notificationType, out CqrsNotificationInvokerDescriptor? descriptor);
            }
            public interface IEnumeratesCqrsNotificationInvokerDescriptors
            {
                IReadOnlyList<CqrsNotificationInvokerDescriptorEntry> GetDescriptors();
            }
            [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
            public sealed class CqrsHandlerRegistryAttribute : Attribute
            {
                public CqrsHandlerRegistryAttribute(Type registryType) { }
            }
        }
        """;

    /// <summary>Verifies generated direct mediator emits zero warnings and handles caching, fallback, disposal, value types, polymorphism, and cancellation.</summary>
    [Test]
    public void GeneratedDirectMediator_CompilesCleanlyAndPassesRuntimeScenarios()
    {
        var execution = ExecuteGeneratorWithEmit(DirectMediatorScenarioSource, out var assemblyBytes);
        Assert.Multiple(() =>
        {
            Assert.That(execution.GeneratorDiagnostics, Is.Empty);
            Assert.That(
                execution.CompilationDiagnostics.Where(static d => d.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning),
                Is.Empty);
            Assert.That(execution.GeneratedSources.Select(static s => s.filename),
                Is.EqualTo(["CqrsHandlerRegistry.g.cs", "CqrsMediator.g.cs"]));

            var registrySource = execution.GeneratedSources[0].content;
            var mediatorSource = execution.GeneratedSources[1].content;
            Assert.That(registrySource, Does.Contain("CqrsNotificationInvokerDescriptor.CreateDirect<global::TestApp.MultiNotice>("));
            Assert.That(mediatorSource, Does.Contain("ICqrsDirectDispatchRuntime"));
            Assert.That(mediatorSource, Does.Contain("SendDirectSlow"));
            Assert.That(mediatorSource, Does.Contain("PublishDirectSlow"));
            Assert.That(mediatorSource, Does.Contain("request.GetType() != typeof(global::TestApp.BaseReq)"));
            Assert.That(mediatorSource, Does.Not.Contain("request.GetType() != typeof(global::TestApp.SealedReq)"));
            Assert.That(mediatorSource, Does.Not.Contain("request.GetType() != typeof(global::TestApp.ValueReq)"));
            Assert.That(assemblyBytes, Is.Not.Null);
        });

        var context = new AssemblyLoadContext("direct-mediator-verify", isCollectible: true);
        try
        {
            using var stream = new MemoryStream(assemblyBytes!);
            var assembly = context.LoadFromStream(stream);
            var runnerType = assembly.GetType("TestApp.Runner", throwOnError: true)!;
            var verifyMethod = runnerType.GetMethod("VerifyAll", BindingFlags.Public | BindingFlags.Static)!;
            verifyMethod.Invoke(obj: null, parameters: null);
        }
        finally
        {
            context.Unload();
        }
    }

    private const string DirectMediatorScenarioSource = FullContractsUsings + "\n\n" + """
        [assembly: GFramework.Cqrs.Abstractions.Cqrs.GenerateCqrsMediator(Namespace = "TestApp.Dispatch", TypeName = "DirectMediator")]
        """ + "\n\n" + DirectContractsPrefix + """

            namespace TestApp
            {
                using System;
                using System.Collections.Generic;
                using System.Runtime.CompilerServices;
                using System.Threading;
                using System.Threading.Tasks;
                using GFramework.Cqrs.Abstractions.Cqrs;

                public sealed record SealedReq(int Value) : IRequest<int>;
                public readonly record struct ValueReq(int Value) : IRequest<int>;
                public class BaseReq : IRequest<int> { public int Value { get; init; } }
                public sealed class DerivedReq : BaseReq { }
                public sealed record SingleNotice() : INotification;
                public sealed record MultiNotice() : INotification;
                public sealed record SealedStream(int Count) : IStreamRequest<int>;

                public sealed class SealedReqHandler : IRequestHandler<SealedReq, int>
                {
                    public ValueTask<int> Handle(SealedReq request, CancellationToken cancellationToken) => ValueTask.FromResult(request.Value);
                }
                public sealed class ValueReqHandler : IRequestHandler<ValueReq, int>
                {
                    public ValueTask<int> Handle(ValueReq request, CancellationToken cancellationToken) => ValueTask.FromResult(request.Value);
                }
                public sealed class BaseReqHandler : IRequestHandler<BaseReq, int>
                {
                    public ValueTask<int> Handle(BaseReq request, CancellationToken cancellationToken) => ValueTask.FromResult(request.Value);
                }
                public sealed class SingleNoticeHandler : INotificationHandler<SingleNotice>
                {
                    public ValueTask Handle(SingleNotice notification, CancellationToken cancellationToken) => ValueTask.CompletedTask;
                }
                public sealed class MultiNoticeHandlerA : INotificationHandler<MultiNotice>
                {
                    public ValueTask Handle(MultiNotice notification, CancellationToken cancellationToken) => ValueTask.CompletedTask;
                }
                public sealed class MultiNoticeHandlerB : INotificationHandler<MultiNotice>
                {
                    public ValueTask Handle(MultiNotice notification, CancellationToken cancellationToken) => ValueTask.CompletedTask;
                }
                public sealed class SealedStreamHandler : IStreamRequestHandler<SealedStream, int>
                {
                    public async IAsyncEnumerable<int> Handle(SealedStream request, [EnumeratorCancellation] CancellationToken cancellationToken)
                    {
                        await Task.CompletedTask;
                        yield return request.Count;
                    }
                }

                public sealed class StubRuntime : ICqrsDirectDispatchRuntime
                {
                    public bool IsDisposed { get; set; }
                    public bool AllowDirect { get; set; } = true;
                    public CqrsDirectNotificationMode NoticeMode { get; set; } = CqrsDirectNotificationMode.Sequential;
                    public int RequestProbeCount { get; private set; }
                    public int NoticeProbeCount { get; private set; }
                    public int StreamProbeCount { get; private set; }
                    public int FallbackRequestCalls { get; private set; }
                    public int FallbackNoticeCalls { get; private set; }
                    public int FallbackStreamCalls { get; private set; }
                    public int DirectRequestCalls { get; private set; }
                    public int DirectStreamCalls { get; private set; }
                    public bool ThrowSyncCancel { get; set; }
                    public List<string> NoticeLog { get; } = new();
                    public bool ThrowMultiErrors { get; set; }
                    public bool ThrowSingleErrorAndCancel { get; set; }

                    public bool TryGetDirectRequestDelegate<TRequest, TResponse>(out Func<TRequest, CancellationToken, ValueTask<TResponse>>? invoker)
                        where TRequest : IRequest<TResponse>
                    {
                        RequestProbeCount++;
                        if (!AllowDirect || IsDisposed)
                        {
                            invoker = null;
                            return false;
                        }

                        invoker = (req, ct) =>
                        {
                            DirectRequestCalls++;
                            if (ThrowSyncCancel)
                                throw new OperationCanceledException(ct);
                            if (req is SealedReq sr)
                                return ValueTask.FromResult((TResponse)(object)(sr.Value + 10));
                            if (req is ValueReq vr)
                                return ValueTask.FromResult((TResponse)(object)(vr.Value + 20));
                            if (req is BaseReq br)
                                return ValueTask.FromResult((TResponse)(object)(br.Value + 30));
                            throw new InvalidOperationException("Unexpected request");
                        };
                        return true;
                    }

                    public bool TryGetDirectNotificationHandlers<TNotification>(out INotificationHandler<TNotification>[]? handlers, out CqrsDirectNotificationMode mode)
                        where TNotification : INotification
                    {
                        NoticeProbeCount++;
                        if (!AllowDirect || IsDisposed)
                        {
                            handlers = null;
                            mode = CqrsDirectNotificationMode.None;
                            return false;
                        }

                        mode = NoticeMode;
                        if (typeof(TNotification) == typeof(SingleNotice))
                        {
                            handlers = new INotificationHandler<TNotification>[] { new StubNoticeHandler<TNotification>("single", this) };
                            return true;
                        }

                        handlers = new INotificationHandler<TNotification>[]
                        {
                            new StubNoticeHandler<TNotification>("h1", this),
                            new StubNoticeHandler<TNotification>("h2", this),
                        };
                        return true;
                    }

                    public bool TryGetDirectStreamDelegate<TRequest, TResponse>(out Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>>? invoker)
                        where TRequest : IStreamRequest<TResponse>
                    {
                        StreamProbeCount++;
                        if (!AllowDirect || IsDisposed)
                        {
                            invoker = null;
                            return false;
                        }

                        invoker = (req, ct) =>
                        {
                            DirectStreamCalls++;
                            var count = req is SealedStream ss ? ss.Count : 0;
                            return (IAsyncEnumerable<TResponse>)(object)YieldInts(count);
                        };
                        return true;
                    }

                    private static async IAsyncEnumerable<int> YieldInts(int count)
                    {
                        await Task.CompletedTask;
                        yield return count * 10;
                    }

                    public ValueTask<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
                    {
                        FallbackRequestCalls++;
                        if (request is DerivedReq dr)
                            return ValueTask.FromResult((TResponse)(object)(dr.Value + 999));
                        if (request is SealedReq sr)
                            return ValueTask.FromResult((TResponse)(object)(sr.Value + 100));
                        return ValueTask.FromResult(default(TResponse)!);
                    }

                    public ValueTask<TResponse> SendAsync<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken = default)
                        where TRequest : IRequest<TResponse> => SendAsync<TResponse>(request, cancellationToken);

                    public ValueTask PublishAsync<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
                        where TNotification : INotification
                    {
                        FallbackNoticeCalls++;
                        return ValueTask.CompletedTask;
                    }

                    public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default)
                    {
                        FallbackStreamCalls++;
                        return (IAsyncEnumerable<TResponse>)(object)YieldInts(77);
                    }

                    public IAsyncEnumerable<TResponse> CreateStream<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken = default)
                        where TRequest : IStreamRequest<TResponse> => CreateStream<TResponse>(request, cancellationToken);

                    private sealed class StubNoticeHandler<TNotification>(string name, StubRuntime owner) : INotificationHandler<TNotification>
                        where TNotification : INotification
                    {
                        public ValueTask Handle(TNotification notification, CancellationToken cancellationToken)
                        {
                            owner.NoticeLog.Add(name);
                            if (owner.ThrowSingleErrorAndCancel)
                                throw name == "h1" ? new OperationCanceledException(cancellationToken) : new InvalidOperationException("err:" + name);
                            if (owner.ThrowMultiErrors)
                                throw new InvalidOperationException("err:" + name);
                            if (owner.ThrowSyncCancel)
                                throw new OperationCanceledException(cancellationToken);
                            return ValueTask.CompletedTask;
                        }
                    }
                }

                public static class Runner
                {
                    public static void VerifyAll()
                    {
                        // 1. Direct caching + value type + polymorphism + disposal + sync cancel
                        var runtime = new StubRuntime();
                        var mediator = new TestApp.Dispatch.DirectMediator(runtime);

                        if (mediator.SendAsync(new SealedReq(5)).Result != 15) throw new Exception("sealed req 1");
                        if (mediator.SendAsync(new SealedReq(6)).Result != 16) throw new Exception("sealed req 2");
                        if (runtime.RequestProbeCount != 1) throw new Exception("sealed req probe count");
                        if (runtime.DirectRequestCalls != 2) throw new Exception("direct req calls");

                        if (mediator.SendAsync(new ValueReq(3)).Result != 23) throw new Exception("value req");
                        if (mediator.SendAsync(new BaseReq { Value = 4 }).Result != 34) throw new Exception("base req");
                        if (mediator.SendAsync(new DerivedReq { Value = 4 }).Result != 1003) throw new Exception("derived req");
                        if (runtime.FallbackRequestCalls != 1) throw new Exception("derived fallback count");

                        // Single notification direct hit + sync cancel
                        mediator.PublishAsync(new SingleNotice()).AsTask().GetAwaiter().GetResult();
                        mediator.PublishAsync(new SingleNotice()).AsTask().GetAwaiter().GetResult();
                        if (runtime.NoticeProbeCount != 1) throw new Exception("single notice probe count");
                        if (runtime.NoticeLog.Count != 2 || runtime.NoticeLog[0] != "single") throw new Exception("single notice log");

                        using var cts = new CancellationTokenSource();
                        cts.Cancel();
                        runtime.ThrowSyncCancel = true;
                        var canceledReq = mediator.SendAsync(new SealedReq(1), cts.Token);
                        if (!canceledReq.IsCanceled || canceledReq.IsFaulted) throw new Exception("sync cancel req");
                        var canceledNotif = mediator.PublishAsync(new SingleNotice(), cts.Token);
                        if (!canceledNotif.IsCanceled || canceledNotif.IsFaulted) throw new Exception("sync cancel notif");
                        runtime.ThrowSyncCancel = false;

                        // Stream direct hit
                        var stream1 = mediator.CreateStream(new SealedStream(2));
                        var stream2 = mediator.CreateStream(new SealedStream(3));
                        var e1 = stream1.GetAsyncEnumerator();
                        e1.MoveNextAsync().AsTask().GetAwaiter().GetResult();
                        if (e1.Current != 20) throw new Exception("stream1");
                        var e2 = stream2.GetAsyncEnumerator();
                        e2.MoveNextAsync().AsTask().GetAwaiter().GetResult();
                        if (e2.Current != 30) throw new Exception("stream2");
                        if (runtime.StreamProbeCount != 1) throw new Exception("stream probe count");
                        if (runtime.DirectStreamCalls != 2) throw new Exception("direct stream calls");

                        // Dispose invalidates cached handles and takes precedence over null argument checks
                        runtime.IsDisposed = true;
                        _ = mediator.SendAsync(new SealedReq(1)).Result;
                        _ = mediator.SendAsync((SealedReq)null!).Result;
                        mediator.PublishAsync(new SingleNotice()).AsTask().GetAwaiter().GetResult();
                        mediator.PublishAsync((SingleNotice)null!).AsTask().GetAwaiter().GetResult();
                        _ = mediator.CreateStream(new SealedStream(1));
                        _ = mediator.CreateStream((SealedStream)null!);
                        if (runtime.FallbackRequestCalls != 3) throw new Exception("disposed req fallback");
                        if (runtime.FallbackNoticeCalls != 2) throw new Exception("disposed notif fallback");
                        if (runtime.FallbackStreamCalls != 2) throw new Exception("disposed stream fallback");

                        // 2. Transient fallback
                        var transientRuntime = new StubRuntime { AllowDirect = false };
                        var transientMediator = new TestApp.Dispatch.DirectMediator(transientRuntime);
                        if (transientMediator.SendAsync(new SealedReq(5)).Result != 105) throw new Exception("transient req");
                        if (transientMediator.SendAsync(new SealedReq(6)).Result != 106) throw new Exception("transient req 2");
                        if (transientRuntime.FallbackRequestCalls != 2) throw new Exception("transient fallback count");

                        // 3. Invalid mode (None) falls back to _runtime.PublishAsync
                        var invalidModeRuntime = new StubRuntime { NoticeMode = CqrsDirectNotificationMode.None };
                        var invalidModeMediator = new TestApp.Dispatch.DirectMediator(invalidModeRuntime);
                        invalidModeMediator.PublishAsync(new MultiNotice()).AsTask().GetAwaiter().GetResult();
                        if (invalidModeRuntime.FallbackNoticeCalls != 1) throw new Exception("invalid mode fallback");

                        // 4. Multi-handler TaskWhenAll exception aggregation & cancellation precedence
                        var whenAllRuntime = new StubRuntime { NoticeMode = CqrsDirectNotificationMode.TaskWhenAll, ThrowMultiErrors = true };
                        var whenAllMediator = new TestApp.Dispatch.DirectMediator(whenAllRuntime);
                        var multiTask = whenAllMediator.PublishAsync(new MultiNotice());
                        if (!multiTask.IsFaulted) throw new Exception("whenAll expected faulted");
                        try
                        {
                            multiTask.AsTask().GetAwaiter().GetResult();
                            throw new Exception("whenAll should have thrown");
                        }
                        catch (AggregateException aggregate)
                        {
                            if (aggregate.InnerExceptions.Count != 2) throw new Exception("whenAll aggregate count");
                        }
                        if (whenAllRuntime.NoticeLog.Count != 2) throw new Exception("whenAll all handlers invoked");

                        var multiCancelRuntime = new StubRuntime { NoticeMode = CqrsDirectNotificationMode.TaskWhenAll, ThrowSyncCancel = true };
                        var multiCancelMediator = new TestApp.Dispatch.DirectMediator(multiCancelRuntime);
                        var multiCancelTask = multiCancelMediator.PublishAsync(new MultiNotice(), cts.Token);
                        if (!multiCancelTask.IsCanceled || multiCancelTask.IsFaulted) throw new Exception("whenAll multi cancel should be canceled");

                        var faultAndCancelRuntime = new StubRuntime { NoticeMode = CqrsDirectNotificationMode.TaskWhenAll, ThrowSingleErrorAndCancel = true };
                        var faultAndCancelMediator = new TestApp.Dispatch.DirectMediator(faultAndCancelRuntime);
                        var faultAndCancelTask = faultAndCancelMediator.PublishAsync(new MultiNotice(), cts.Token);
                        if (!faultAndCancelTask.IsFaulted || faultAndCancelTask.IsCanceled) throw new Exception("whenAll fault+cancel should be faulted");
                        try
                        {
                            faultAndCancelTask.AsTask().GetAwaiter().GetResult();
                            throw new Exception("whenAll fault+cancel should have thrown");
                        }
                        catch (InvalidOperationException)
                        {
                        }
                    }
                }
            }
            """;

    /// <summary>Verifies unused direct mediator helpers are omitted when an assembly only declares stream handlers.</summary>
    [Test]
    public void GeneratedDirectMediator_StreamOnlyAssemblyOmitsUnusedRequestAndNotificationHelpers()
    {
        var source = FullContractsUsings + "\n\n" + """
            [assembly: GFramework.Cqrs.Abstractions.Cqrs.GenerateCqrsMediator]
            """ + "\n\n" + DirectContractsPrefix + """

            namespace TestApp
            {
                using System.Collections.Generic;
                using System.Runtime.CompilerServices;
                using System.Threading;
                using System.Threading.Tasks;
                using GFramework.Cqrs.Abstractions.Cqrs;

                public sealed record OnlyStream() : IStreamRequest<int>;
                public sealed class OnlyStreamHandler : IStreamRequestHandler<OnlyStream, int>
                {
                    public async IAsyncEnumerable<int> Handle(OnlyStream request, [EnumeratorCancellation] CancellationToken cancellationToken)
                    {
                        await Task.CompletedTask;
                        yield return 1;
                    }
                }
            }
            """;

        var execution = ExecuteGenerator(source);
        Assert.Multiple(() =>
        {
            Assert.That(execution.GeneratorDiagnostics, Is.Empty);
            Assert.That(
                execution.CompilationDiagnostics.Where(static d => d.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning),
                Is.Empty);
            var mediatorSource = execution.GeneratedSources[1].content;
            Assert.That(mediatorSource, Does.Contain("TryGetDirectStreamDelegate"));
            Assert.That(mediatorSource, Does.Not.Contain("SendDirectSlow"));
            Assert.That(mediatorSource, Does.Not.Contain("PublishDirectSlow"));
            Assert.That(mediatorSource, Does.Not.Contain("ResolveCanceledToken"));
        });
    }

    /// <summary>Verifies an assembly with only non-public messages omits the unused _direct field.</summary>
    [Test]
    public void GeneratedDirectMediator_NonPublicOnlyAssemblyOmitsDirectField()
    {
        var source = FullContractsUsings + "\n\n" + """
            [assembly: GFramework.Cqrs.Abstractions.Cqrs.GenerateCqrsMediator]
            """ + "\n\n" + DirectContractsPrefix + """

            namespace TestApp
            {
                using System.Threading;
                using System.Threading.Tasks;
                using GFramework.Cqrs.Abstractions.Cqrs;

                internal sealed record HiddenReq() : IRequest<int>;
                internal sealed class HiddenReqHandler : IRequestHandler<HiddenReq, int>
                {
                    public ValueTask<int> Handle(HiddenReq request, CancellationToken cancellationToken) => ValueTask.FromResult(1);
                }
            }
            """;

        var execution = ExecuteGenerator(source);
        Assert.Multiple(() =>
        {
            Assert.That(execution.GeneratorDiagnostics, Is.Empty);
            Assert.That(
                execution.CompilationDiagnostics.Where(static d => d.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning),
                Is.Empty);
            var mediatorSource = execution.GeneratedSources[1].content;
            Assert.That(mediatorSource, Does.Not.Contain("_direct"));
            Assert.That(mediatorSource, Does.Not.Contain("SendDirectSlow"));
            Assert.That(mediatorSource, Does.Not.Contain("PublishDirectSlow"));
        });
    }

    private static GeneratorExecutionResult ExecuteGeneratorWithEmit(string source, out byte[]? emittedBytes)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var compilation = CSharpCompilation.Create(
            "DirectMediatorTestProject",
            [syntaxTree],
            MetadataReferenceTestBuilder.GetRuntimeMetadataReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new CqrsHandlerRegistryGenerator().AsSourceGenerator()],
            parseOptions: (CSharpParseOptions)syntaxTree.Options);
        driver = driver.RunGeneratorsAndUpdateCompilation(
            compilation,
            out var updatedCompilation,
            out var generatorDiagnostics);

        var runResult = driver.GetRunResult();
        var generatedSyntaxTrees = runResult.Results[0].GeneratedSources
            .Select(static s => s.SyntaxTree)
            .ToHashSet();
        var generatedSources = runResult.Results[0].GeneratedSources
            .Select(static s => (filename: s.HintName, content: s.SourceText.ToString()))
            .ToArray();
        var compilationDiagnostics = updatedCompilation.GetDiagnostics().ToArray();

        using var ms = new MemoryStream();
        var emitResult = updatedCompilation.Emit(ms);
        emittedBytes = emitResult.Success ? ms.ToArray() : null;

        return new GeneratorExecutionResult(
            generatedSources,
            [.. generatorDiagnostics],
            compilationDiagnostics,
            [.. compilationDiagnostics.Where(d => d.Location.SourceTree is null || !generatedSyntaxTrees.Contains(d.Location.SourceTree))],
            [.. compilationDiagnostics.Where(d => d.Location.SourceTree is not null && generatedSyntaxTrees.Contains(d.Location.SourceTree))]);
    }
}
