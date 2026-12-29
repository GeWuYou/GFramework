// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.SourceGenerators.Tests.Cqrs;

/// <summary>
///     Verifies notification invoker emission, <c>[CqrsHandlerLifetime]</c>, and opt-in <c>[GenerateCqrsMediator]</c>.
/// </summary>
public partial class CqrsHandlerRegistryGeneratorTests
{
    private const string FullContractsUsings = """
        using System;
        using System.Collections.Generic;
        using System.Threading;
        using System.Threading.Tasks;
        """;

    private const string FullContractsPrefix = """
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

    /// <summary>Verifies notification invoker provider emission when the runtime exposes notification invoker contracts.</summary>
    [Test]
    public void GeneratesNotificationInvokerProviderWhenSupportedByRuntime()
    {
        var source = FullContractsUsings + "\n\n" + FullContractsPrefix + """

            namespace TestApp
            {
                using System.Threading;
                using System.Threading.Tasks;
                using GFramework.Cqrs.Abstractions.Cqrs;

                public sealed record PingNotification() : INotification;
                public sealed class FirstHandler : INotificationHandler<PingNotification>
                {
                    public ValueTask Handle(PingNotification notification, CancellationToken cancellationToken) => ValueTask.CompletedTask;
                }
                public sealed class SecondHandler : INotificationHandler<PingNotification>
                {
                    public ValueTask Handle(PingNotification notification, CancellationToken cancellationToken) => ValueTask.CompletedTask;
                }
            }
            """;

        var execution = ExecuteGenerator(source);
        Assert.Multiple(() =>
        {
            Assert.That(execution.GeneratorDiagnostics, Is.Empty);
            Assert.That(execution.CompilationDiagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(execution.GeneratedSources.Select(static s => s.filename), Is.EqualTo(["CqrsHandlerRegistry.g.cs"]));
            var generated = execution.GeneratedSources[0].content;
            Assert.That(generated, Does.Contain("ICqrsNotificationInvokerProvider"));
            Assert.That(generated, Does.Contain("IEnumeratesCqrsNotificationInvokerDescriptors"));
            Assert.That(generated, Does.Contain("CqrsNotificationInvokerDescriptor.Create<global::TestApp.PingNotification>("));
            Assert.That(generated, Does.Contain("InvokeNotificationHandler0"));
            Assert.That(generated, Does.Not.Contain("InvokeNotificationHandler1"));
        });
    }

    /// <summary>Verifies class-level [CqrsHandlerLifetime] overrides assembly-level lifetime and emits matching DI methods.</summary>
    [Test]
    public void GeneratesConfiguredHandlerLifetimesWithClassOverride()
    {
        var source = FullContractsUsings + "\n\n" + """
            [assembly: GFramework.Cqrs.Abstractions.Cqrs.CqrsHandlerLifetime(GFramework.Cqrs.Abstractions.Cqrs.CqrsHandlerLifetime.Scoped)]
            """ + "\n\n" + FullContractsPrefix + """

            namespace TestApp
            {
                using System.Threading;
                using System.Threading.Tasks;
                using GFramework.Cqrs.Abstractions.Cqrs;

                public sealed record ScopedReq() : IRequest<int>;
                public sealed record SingletonReq() : IRequest<int>;
                public sealed record TransientReq() : IRequest<int>;

                public sealed class ScopedHandler : IRequestHandler<ScopedReq, int>
                {
                    public ValueTask<int> Handle(ScopedReq request, CancellationToken cancellationToken) => ValueTask.FromResult(1);
                }

                [CqrsHandlerLifetime(CqrsHandlerLifetime.Singleton)]
                public sealed class SingletonHandler : IRequestHandler<SingletonReq, int>
                {
                    public ValueTask<int> Handle(SingletonReq request, CancellationToken cancellationToken) => ValueTask.FromResult(2);
                }

                [CqrsHandlerLifetime(CqrsHandlerLifetime.Transient)]
                public sealed class TransientHandler : IRequestHandler<TransientReq, int>
                {
                    public ValueTask<int> Handle(TransientReq request, CancellationToken cancellationToken) => ValueTask.FromResult(3);
                }
            }
            """;

        var execution = ExecuteGenerator(source);
        Assert.Multiple(() =>
        {
            Assert.That(execution.GeneratorDiagnostics, Is.Empty);
            Assert.That(execution.CompilationDiagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);
            var generated = execution.GeneratedSources[0].content;
            Assert.That(generated, Does.Contain("AddScoped("));
            Assert.That(generated, Does.Contain("AddSingleton("));
            Assert.That(generated, Does.Contain("AddTransient("));
        });
    }

    /// <summary>Verifies opt-in [GenerateCqrsMediator] emits a public monomorphized mediator skipping non-public messages.</summary>
    [Test]
    public void GeneratesOptInMonomorphizedMediatorWithCustomNameAndNamespace()
    {
        var source = FullContractsUsings + "\n\n" + """
            [assembly: GFramework.Cqrs.Abstractions.Cqrs.GenerateCqrsMediator(Namespace = "TestApp.Dispatch", TypeName = "AppMediator")]
            """ + "\n\n" + FullContractsPrefix + """

            namespace TestApp
            {
                using System.Collections.Generic;
                using System.Threading;
                using System.Threading.Tasks;
                using GFramework.Cqrs.Abstractions.Cqrs;

                public sealed record PublicReq(int Id) : IRequest<int>;
                public sealed record PublicNotice() : INotification;
                public sealed record PublicStream() : IStreamRequest<int>;
                internal sealed record InternalReq() : IRequest<int>;

                public sealed class PublicReqHandler : IRequestHandler<PublicReq, int>
                {
                    public ValueTask<int> Handle(PublicReq request, CancellationToken cancellationToken) => ValueTask.FromResult(request.Id);
                }
                public sealed class PublicNoticeHandlerA : INotificationHandler<PublicNotice>
                {
                    public ValueTask Handle(PublicNotice notification, CancellationToken cancellationToken) => ValueTask.CompletedTask;
                }
                public sealed class PublicNoticeHandlerB : INotificationHandler<PublicNotice>
                {
                    public ValueTask Handle(PublicNotice notification, CancellationToken cancellationToken) => ValueTask.CompletedTask;
                }
                public sealed class PublicStreamHandler : IStreamRequestHandler<PublicStream, int>
                {
                    public async IAsyncEnumerable<int> Handle(PublicStream request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
                    {
                        await Task.CompletedTask;
                        yield return 1;
                    }
                }
                internal sealed class InternalReqHandler : IRequestHandler<InternalReq, int>
                {
                    public ValueTask<int> Handle(InternalReq request, CancellationToken cancellationToken) => ValueTask.FromResult(0);
                }
            }
            """;

        var execution = ExecuteGenerator(source);
        Assert.Multiple(() =>
        {
            Assert.That(execution.GeneratorDiagnostics, Is.Empty);
            Assert.That(execution.CompilationDiagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(execution.GeneratedSources.Select(static s => s.filename),
                Is.EqualTo(["CqrsHandlerRegistry.g.cs", "CqrsMediator.g.cs"]));

            var mediator = execution.GeneratedSources[1].content;
            Assert.That(mediator, Does.Contain("namespace TestApp.Dispatch;"));
            Assert.That(mediator, Does.Contain("public sealed class AppMediator : global::GFramework.Cqrs.Abstractions.Cqrs.ICqrsTypedRuntime"));
            Assert.That(mediator, Does.Contain("SendAsync(global::TestApp.PublicReq request"));
            Assert.That(mediator, Does.Contain("PublishAsync(global::TestApp.PublicNotice notification"));
            Assert.That(mediator, Does.Contain("CreateStream(global::TestApp.PublicStream request"));
            Assert.That(mediator, Does.Not.Contain("InternalReq"));
        });
    }

    /// <summary>Verifies an invalid class-level [CqrsHandlerLifetime] enum cast falls back to Transient, matching runtime reflection.</summary>
    [Test]
    public void InvalidLifetimeEnumCastFallsBackToTransientOverridingAssemblySingleton()
    {
        var source = FullContractsUsings + "\n\n" + """
            [assembly: GFramework.Cqrs.Abstractions.Cqrs.CqrsHandlerLifetime(GFramework.Cqrs.Abstractions.Cqrs.CqrsHandlerLifetime.Singleton)]
            """ + "\n\n" + FullContractsPrefix + """

            namespace TestApp
            {
                using System.Threading;
                using System.Threading.Tasks;
                using GFramework.Cqrs.Abstractions.Cqrs;

                public sealed record InheritedReq() : IRequest<int>;
                public sealed record InvalidOverrideReq() : IRequest<int>;

                public sealed class InheritedHandler : IRequestHandler<InheritedReq, int>
                {
                    public ValueTask<int> Handle(InheritedReq request, CancellationToken cancellationToken) => ValueTask.FromResult(1);
                }

                [CqrsHandlerLifetime((CqrsHandlerLifetime)99)]
                public sealed class InvalidOverrideHandler : IRequestHandler<InvalidOverrideReq, int>
                {
                    public ValueTask<int> Handle(InvalidOverrideReq request, CancellationToken cancellationToken) => ValueTask.FromResult(2);
                }
            }
            """;

        var execution = ExecuteGenerator(source);
        Assert.Multiple(() =>
        {
            Assert.That(execution.GeneratorDiagnostics, Is.Empty);
            Assert.That(execution.CompilationDiagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);
            var generated = execution.GeneratedSources[0].content;
            Assert.That(generated, Does.Contain("AddSingleton("));
            Assert.That(generated, Does.Contain("AddTransient("));
            Assert.That(generated.IndexOf("AddSingleton(", StringComparison.Ordinal),
                Is.LessThan(generated.IndexOf("AddTransient(", StringComparison.Ordinal)));
        });
    }

    /// <summary>Verifies nested types under a generic container with non-public type arguments are omitted from public mediator overloads.</summary>
    [Test]
    public void MediatorSkipsNestedNotificationWithNonPublicContainingTypeArgument()
    {
        var source = FullContractsUsings + "\n\n" + """
            [assembly: GFramework.Cqrs.Abstractions.Cqrs.GenerateCqrsMediator]
            """ + "\n\n" + FullContractsPrefix + """

            namespace TestApp
            {
                using System.Threading;
                using System.Threading.Tasks;
                using GFramework.Cqrs.Abstractions.Cqrs;

                public sealed class Outer<T>
                {
                    public sealed record Notice() : INotification;
                }

                internal sealed class HiddenArg { }

                public sealed record PublicReq() : IRequest<int>;

                public sealed class PublicReqHandler : IRequestHandler<PublicReq, int>
                {
                    public ValueTask<int> Handle(PublicReq request, CancellationToken cancellationToken) => ValueTask.FromResult(1);
                }

                internal sealed class HiddenArgNoticeHandler : INotificationHandler<Outer<HiddenArg>.Notice>
                {
                    public ValueTask Handle(Outer<HiddenArg>.Notice notification, CancellationToken cancellationToken) => ValueTask.CompletedTask;
                }
            }
            """;

        var execution = ExecuteGenerator(source);
        Assert.Multiple(() =>
        {
            Assert.That(execution.GeneratorDiagnostics, Is.Empty);
            Assert.That(execution.CompilationDiagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(execution.GeneratedSources.Select(static s => s.filename),
                Is.EqualTo(["CqrsHandlerRegistry.g.cs", "CqrsMediator.g.cs"]));

            var mediator = execution.GeneratedSources[1].content;
            Assert.That(mediator, Does.Contain("SendAsync(global::TestApp.PublicReq request"));
            Assert.That(mediator, Does.Not.Contain("HiddenArg"));
            Assert.That(mediator, Does.Not.Contain("Outer<"));
        });
    }
}
