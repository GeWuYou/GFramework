// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Globalization;
using System.Linq;
using System.Text;
using BenchmarkDotNet.Attributes;
using GFramework.Cqrs.SourceGenerators.Cqrs;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace GFramework.SourceGenerators.Benchmarks.Generators;

/// <summary>
///     测量 <see cref="CqrsHandlerRegistryGenerator" /> 在冷运行、热缓存命中与无关文件增量编辑下的 Roslyn 管道开销。
/// </summary>
[BenchmarkCategory("Generator", "Startup")]
public class CqrsSourceGeneratorBenchmarks
{
    private const string ContractsSource = """
        using System;

        namespace Microsoft.Extensions.DependencyInjection
        {
            public interface IServiceCollection { }

            public static class ServiceCollectionServiceExtensions
            {
                public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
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
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;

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
        }

        namespace GFramework.Cqrs
        {
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;

            public interface ICqrsHandlerRegistry
            {
                void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
            }

            public sealed class CqrsRequestInvokerDescriptor
            {
                public static CqrsRequestInvokerDescriptor Create<TResponse>(
                    Type handlerType,
                    Func<object, object, CancellationToken, ValueTask<TResponse>> invoker) => new();
            }

            public readonly struct CqrsRequestInvokerDescriptorEntry
            {
                public CqrsRequestInvokerDescriptorEntry(Type requestType, Type responseType, CqrsRequestInvokerDescriptor descriptor)
                {
                    RequestType = requestType;
                    ResponseType = responseType;
                    Descriptor = descriptor;
                }

                public Type RequestType { get; }
                public Type ResponseType { get; }
                public CqrsRequestInvokerDescriptor Descriptor { get; }
            }

            public interface ICqrsRequestInvokerProvider
            {
                bool TryGetDescriptor(Type requestType, Type responseType, out CqrsRequestInvokerDescriptor descriptor);
            }

            public interface IEnumeratesCqrsRequestInvokerDescriptors
            {
                IReadOnlyList<CqrsRequestInvokerDescriptorEntry> GetDescriptors();
            }

            [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
            public sealed class CqrsHandlerRegistryAttribute : Attribute
            {
                public CqrsHandlerRegistryAttribute(Type registryType) { }
            }

            [AttributeUsage(AttributeTargets.Assembly)]
            public sealed class CqrsReflectionFallbackAttribute : Attribute
            {
                public CqrsReflectionFallbackAttribute(params string[] fallbackHandlerTypeNames) { }
            }
        }
        """;

    private ISourceGenerator[] _generators = null!;
    private CSharpCompilation _baseCompilation = null!;
    private CSharpCompilation _editedCompilation = null!;
    private GeneratorDriver _warmDriver = null!;

    /// <summary>
    ///     构造包含 20 组请求与通知处理器的编译并预热 CQRS 增量驱动。
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        _generators = [new CqrsHandlerRegistryGenerator().AsSourceGenerator()];

        var contractsTree = CSharpSyntaxTree.ParseText(ContractsSource, path: "Contracts.cs");
        var handlersTree = CSharpSyntaxTree.ParseText(BuildHandlersSource(20), path: "Handlers.cs");
        var helperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int Version => 1; } }", path: "Helper.cs");
        var editedHelperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int Version => 2; } }", path: "Helper.cs");

        _baseCompilation = GeneratorBenchmarkHelper.CreateCompilation(
            "CqrsGeneratorBenchmarks",
            contractsTree,
            handlersTree,
            helperTree);
        _editedCompilation = _baseCompilation.ReplaceSyntaxTree(helperTree, editedHelperTree);

        _warmDriver = CSharpGeneratorDriver
            .Create(_generators, parseOptions: (CSharpParseOptions)handlersTree.Options)
            .RunGeneratorsAndUpdateCompilation(_baseCompilation, out var outputCompilation, out _);

        var runResult = _warmDriver.GetRunResult();
        if (runResult.Diagnostics.Any(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error))
        {
            throw new InvalidOperationException("CQRS generator benchmark setup produced error diagnostics.");
        }

        if (!runResult.GeneratedTrees.Any(static tree =>
                tree.ToString().Contains("ICqrsRequestInvokerProvider", StringComparison.Ordinal)))
        {
            throw new InvalidOperationException("CQRS generator benchmark setup did not emit request invoker metadata.");
        }

        var compileErrors = outputCompilation
            .GetDiagnostics()
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        if (compileErrors.Length > 0)
        {
            throw new InvalidOperationException(
                "CQRS generator benchmark output failed to compile: " + compileErrors[0].GetMessage(CultureInfo.InvariantCulture));
        }
    }

    /// <summary>
    ///     测量 CQRS 注册生成器的冷运行耗时与分配。
    /// </summary>
    /// <returns>生成的语法树数量。</returns>
    [Benchmark]
    public int ColdRun()
    {
        GeneratorDriver driver = CSharpGeneratorDriver.Create(_generators);
        driver = driver.RunGenerators(_baseCompilation);
        return driver.GetRunResult().GeneratedTrees.Length;
    }

    /// <summary>
    ///     测量编译无变化时 CQRS 增量缓存命中耗时。
    /// </summary>
    /// <returns>生成的语法树数量。</returns>
    [Benchmark]
    public int WarmCachedRun()
    {
        var updated = _warmDriver.RunGenerators(_baseCompilation);
        return updated.GetRunResult().GeneratedTrees.Length;
    }

    /// <summary>
    ///     测量仅修改无关类型时 CQRS 生成器的增量复用耗时。
    /// </summary>
    /// <returns>生成的语法树数量。</returns>
    [Benchmark]
    public int IncrementalUnrelatedEdit()
    {
        var updated = _warmDriver.RunGenerators(_editedCompilation);
        return updated.GetRunResult().GeneratedTrees.Length;
    }

    private static string BuildHandlersSource(int count)
    {
        var builder = new StringBuilder();
        builder.AppendLine("using System.Threading;");
        builder.AppendLine("using System.Threading.Tasks;");
        builder.AppendLine("using GFramework.Cqrs.Abstractions.Cqrs;");
        builder.AppendLine("namespace TestApp");
        builder.AppendLine("{");

        for (var i = 0; i < count; i++)
        {
            builder.AppendLine(string.Create(CultureInfo.InvariantCulture, $"    public sealed record SampleRequest{i}() : IRequest<int>;"));
            builder.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"    public sealed class SampleRequestHandler{i} : IRequestHandler<SampleRequest{i}, int> {{ public ValueTask<int> Handle(SampleRequest{i} request, CancellationToken cancellationToken) => ValueTask.FromResult({i}); }}"));
            builder.AppendLine(string.Create(CultureInfo.InvariantCulture, $"    public sealed record SampleNotification{i}() : INotification;"));
            builder.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"    public sealed class SampleNotificationHandler{i} : INotificationHandler<SampleNotification{i}> {{ public ValueTask Handle(SampleNotification{i} notification, CancellationToken cancellationToken) => ValueTask.CompletedTask; }}"));
        }

        builder.AppendLine("}");
        return builder.ToString();
    }
}
