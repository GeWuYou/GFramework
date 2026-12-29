// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using System.IO;
using GFramework.Game.SourceGenerators.Config;
using Microsoft.CodeAnalysis.Text;
using GFramework.Core.SourceGenerators.Bases;
using GFramework.Core.SourceGenerators.Enums;
using GFramework.Cqrs.SourceGenerators.Cqrs;

namespace GFramework.SourceGenerators.Tests.Incremental;

/// <summary>
///     验证 Core 与 CQRS 增量源生成器在无关文件修改时稳定命中 Roslyn 增量缓存。
/// </summary>
[TestFixture]
public sealed class GeneratorIncrementalCachingTests
{
    private const string CoreContractsSource = """
        using System;

        namespace GFramework.Core.SourceGenerators.Abstractions.Bases
        {
            [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
            public sealed class PriorityAttribute : Attribute
            {
                public int Value { get; }
                public PriorityAttribute(int value) { Value = value; }
            }
        }

        namespace GFramework.Core.Abstractions.Bases
        {
            public interface IPrioritized
            {
                int Priority { get; }
            }
        }

        namespace GFramework.Core.SourceGenerators.Abstractions.Enums
        {
            [AttributeUsage(AttributeTargets.Enum, Inherited = false, AllowMultiple = false)]
            public sealed class GenerateEnumExtensionsAttribute : Attribute
            {
                public bool GenerateIsMethods { get; set; } = true;
                public bool GenerateIsInMethod { get; set; } = true;
            }
        }
        """;

    private const string CqrsContractsSource = """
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
                public static CqrsRequestInvokerDescriptor Create<TRequest, TResponse>(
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

    /// <summary>
    ///     验证 <see cref="PriorityGenerator" /> 在无关文件编辑时全部输出步骤命中缓存，在目标特性值修改时重新生成。
    /// </summary>
    [Test]
    public void PriorityGenerator_Should_Cache_Output_On_Unrelated_Edit_And_Recompute_On_Target_Edit()
    {
        var contractsTree = CSharpSyntaxTree.ParseText(CoreContractsSource, path: "Contracts.cs");
        var targetTree = CSharpSyntaxTree.ParseText(
            """
            using GFramework.Core.SourceGenerators.Abstractions.Bases;
            namespace TestApp
            {
                [Priority(10)]
                public partial class OrderedSystem { }
            }
            """,
            path: "OrderedSystem.cs");
        var helperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 1; } }", path: "Helper.cs");
        var editedHelperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 2; } }", path: "Helper.cs");
        var editedTargetTree = CSharpSyntaxTree.ParseText(
            """
            using GFramework.Core.SourceGenerators.Abstractions.Bases;
            namespace TestApp
            {
                [Priority(42)]
                public partial class OrderedSystem { }
            }
            """,
            path: "OrderedSystem.cs");

        var baseCompilation = CreateCompilation("PriorityCachingTest", contractsTree, targetTree, helperTree);
        GeneratorDriver driver = CreateTrackedDriver(new PriorityGenerator());

        driver = driver.RunGenerators(baseCompilation);
        var unrelatedRun = driver.RunGenerators(baseCompilation.ReplaceSyntaxTree(helperTree, editedHelperTree));
        AssertAllOutputStepsCached(unrelatedRun.GetRunResult());

        var targetChangedRun = unrelatedRun.RunGenerators(
            baseCompilation.ReplaceSyntaxTree(targetTree, editedTargetTree));
        var generated = targetChangedRun.GetRunResult().GeneratedTrees.Single().ToString();
        Assert.That(generated, Does.Contain("Priority => 42;"));
    }

    /// <summary>
    ///     验证 <see cref="EnumExtensionsGenerator" /> 在无关文件编辑时稳定命中增量输出缓存。
    /// </summary>
    [Test]
    public void EnumExtensionsGenerator_Should_Cache_Output_On_Unrelated_Edit()
    {
        var contractsTree = CSharpSyntaxTree.ParseText(CoreContractsSource, path: "Contracts.cs");
        var enumTree = CSharpSyntaxTree.ParseText(
            """
            using GFramework.Core.SourceGenerators.Abstractions.Enums;
            namespace TestApp
            {
                [GenerateEnumExtensions]
                public enum SampleState { Idle, Running, Completed }
            }
            """,
            path: "SampleState.cs");
        var helperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 1; } }", path: "Helper.cs");
        var editedHelperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 2; } }", path: "Helper.cs");

        var baseCompilation = CreateCompilation("EnumCachingTest", contractsTree, enumTree, helperTree);
        GeneratorDriver driver = CreateTrackedDriver(new EnumExtensionsGenerator());

        driver = driver.RunGenerators(baseCompilation);
        var secondRun = driver.RunGenerators(baseCompilation.ReplaceSyntaxTree(helperTree, editedHelperTree));
        AssertAllOutputStepsCached(secondRun.GetRunResult());
    }

    /// <summary>
    ///     验证 <see cref="CqrsHandlerRegistryGenerator" /> 在包含直接注册与精确反射泛型注册时仍能于无关编辑后命中增量缓存。
    /// </summary>
    [Test]
    public void CqrsHandlerRegistryGenerator_Should_Cache_Output_On_Unrelated_Edit_Including_PreciseReflectedRegistration()
    {
        var contractsTree = CSharpSyntaxTree.ParseText(CqrsContractsSource, path: "Contracts.cs");
        var handlersTree = CSharpSyntaxTree.ParseText(
            """
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;
            using GFramework.Cqrs.Abstractions.Cqrs;

            namespace TestApp
            {
                public sealed record PublicQuery() : IRequest<int>;

                public sealed class PublicQueryHandler : IRequestHandler<PublicQuery, int>
                {
                    public ValueTask<int> Handle(PublicQuery request, CancellationToken cancellationToken) => ValueTask.FromResult(1);
                }

                public sealed class PrivateContainer
                {
                    private sealed record SecretPayload<T>(T Value);
                    private sealed record SecretQuery() : IRequest<List<SecretPayload<int>>>;

                    private sealed class SecretQueryHandler : IRequestHandler<SecretQuery, List<SecretPayload<int>>>
                    {
                        public ValueTask<List<SecretPayload<int>>> Handle(SecretQuery request, CancellationToken cancellationToken) =>
                            ValueTask.FromResult(new List<SecretPayload<int>>());
                    }
                }
            }
            """,
            path: "Handlers.cs");
        var helperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 1; } }", path: "Helper.cs");
        var editedHelperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 2; } }", path: "Helper.cs");

        var baseCompilation = CreateCompilation("CqrsCachingTest", contractsTree, handlersTree, helperTree);
        GeneratorDriver driver = CreateTrackedDriver(new CqrsHandlerRegistryGenerator());

        driver = driver.RunGenerators(baseCompilation);
        Assert.That(driver.GetRunResult().GeneratedTrees, Has.Length.EqualTo(1));

        var secondRun = driver.RunGenerators(baseCompilation.ReplaceSyntaxTree(helperTree, editedHelperTree));
        AssertAllOutputStepsCached(secondRun.GetRunResult());
    }

    /// <summary>Unrelated syntax edits reuse schema output. Removing a file must also invalidate its aggregate registration.</summary>
    [Test]
    public void SchemaEditsInvalidateOnlyCurrentInputs()
    {
        var input = new SchemaInput("schemas/sample.schema.json");
        var compilation = CreateCompilation("SchemaInputs");
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new SchemaConfigGenerator().AsSourceGenerator()], additionalTexts: [input],
            driverOptions: new GeneratorDriverOptions(default, trackIncrementalGeneratorSteps: true));
        driver = driver.RunGenerators(compilation);
        Assert.That(driver.GetRunResult().GeneratedTrees, Is.Not.Empty);
        var edited = compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("class Other {}"));
        driver = driver.RunGenerators(edited);
        AssertAllOutputStepsCached(driver.GetRunResult());
        var removed = driver.RemoveAdditionalTexts([input]).RunGenerators(edited).GetRunResult();
        Assert.That(removed.GeneratedTrees.Any(tree => tree.ToString().Contains("SampleConfig", StringComparison.Ordinal)), Is.False);
        Assert.That(removed.Diagnostics, Is.Empty);
    }

    /// <summary>Same symbols in different source orders and folders must emit identical sources.</summary>
    [Test]
    public void PriorityOutputsAreDeterministicAndRemovedOnDeletion()
    {
        const string code = "using GFramework.Core.SourceGenerators.Abstractions.Bases; namespace Demo { [Priority(42)] public partial class Sample {} }";
        var contracts = CSharpSyntaxTree.ParseText(CoreContractsSource);
        var target = CSharpSyntaxTree.ParseText(code, path: "First/A.cs");
        var input = CreateCompilation("Determinism", contracts, target);
        GeneratorDriver driver = CreateTrackedDriver(new PriorityGenerator());
        var first = driver.RunGeneratorsAndUpdateCompilation(input, out var result, out _);
        Assert.That(result.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);
        var other = driver.RunGenerators(CreateCompilation("Determinism",
            CSharpSyntaxTree.ParseText(code, path: "Other/Z.cs"), contracts));
        Assert.That(first.GetRunResult().GeneratedTrees.Single().ToString(),
            Is.EqualTo(other.GetRunResult().GeneratedTrees.Single().ToString()));
        Assert.That(first.RunGenerators(input.RemoveSyntaxTrees(target)).GetRunResult().GeneratedTrees, Is.Empty);
        using var cancelled = new System.Threading.CancellationTokenSource();
        cancelled.Cancel();
        Assert.Catch<OperationCanceledException>(() => driver.RunGenerators(input, cancelled.Token));
    }

    private sealed class SchemaInput(string path) : AdditionalText
    {
        /// <inheritdoc />
        public override string Path => path;

        /// <inheritdoc />
        public override SourceText GetText(System.Threading.CancellationToken cancellationToken = default) =>
            SourceText.From("""{"type":"object","required":["id"],"properties":{"id":{"type":"integer"}}}""");
    }

    private static CSharpGeneratorDriver CreateTrackedDriver(IIncrementalGenerator generator)
    {
        return CSharpGeneratorDriver.Create(
            [generator.AsSourceGenerator()],
            driverOptions: new GeneratorDriverOptions(default, trackIncrementalGeneratorSteps: true));
    }

    private static CSharpCompilation CreateCompilation(string assemblyName, params SyntaxTree[] syntaxTrees)
    {
        return CSharpCompilation.Create(
            assemblyName,
            syntaxTrees,
            BuildRuntimeReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    private static ImmutableArray<MetadataReference> BuildRuntimeReferences()
    {
        var trustedAssemblies = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
        if (string.IsNullOrWhiteSpace(trustedAssemblies))
        {
            return [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)];
        }

        var requiredNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "System.Private.CoreLib.dll",
            "System.Runtime.dll",
            "System.Collections.dll",
            "System.Linq.dll",
            "netstandard.dll",
        };

        return [.. trustedAssemblies
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(path => requiredNames.Contains(Path.GetFileName(path)))
            .Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path))];
    }

    private static void AssertAllOutputStepsCached(GeneratorDriverRunResult runResult)
    {
        Assert.That(runResult.Results, Has.Length.EqualTo(1));
        var trackedOutputSteps = runResult.Results[0].TrackedOutputSteps;
        Assert.That(trackedOutputSteps, Is.Not.Empty);

        var outputReasons = trackedOutputSteps
            .SelectMany(static pair => pair.Value)
            .SelectMany(static step => step.Outputs)
            .Select(static output => output.Reason)
            .ToArray();

        Assert.That(outputReasons, Is.Not.Empty);
        Assert.That(outputReasons, Has.All.EqualTo(IncrementalStepRunReason.Cached));
    }
}
