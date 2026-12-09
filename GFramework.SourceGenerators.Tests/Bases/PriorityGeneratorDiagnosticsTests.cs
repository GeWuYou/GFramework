// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.SourceGenerators.Bases;
using GFramework.SourceGenerators.Tests.Core;

namespace GFramework.SourceGenerators.Tests.Bases;

/// <summary>
///     验证 <see cref="PriorityGenerator" /> 的全部诊断分支、全局命名空间输出与增量缓存复用行为。
/// </summary>
[TestFixture]
public sealed class PriorityGeneratorDiagnosticsTests
{
    private const string ContractsHeader = """
        using System;

        namespace GFramework.Core.SourceGenerators.Abstractions.Bases
        {
            [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
            public sealed class PriorityAttribute : Attribute
            {
                public int Value { get; }
                public PriorityAttribute(int value) { Value = value; }
                public PriorityAttribute() { Value = 0; }
            }
        }

        namespace GFramework.Core.Abstractions.Bases
        {
            public interface IPrioritized
            {
                int Priority { get; }
            }
        }
        """;

    /// <summary>验证非 partial 类标记 Priority 时触发必须为分部类的编译错误且不生成代码。</summary>
    [Test]
    public void NonPartialClass_ReportsMustBePartialDiagnostic()
    {
        const string source = ContractsHeader + """

            namespace TestApp
            {
                using GFramework.Core.SourceGenerators.Abstractions.Bases;

                [Priority(10)]
                public class NotPartialSystem
                {
                }
            }
            """;

        var result = RunGenerator(source);

        Assert.That(result.GeneratedTrees, Is.Empty);
        var diagnostic = result.Diagnostics.Single(static d => string.Equals(d.Id, "GF_Common_Class_001", StringComparison.Ordinal));
        Assert.That(diagnostic.Severity, Is.EqualTo(DiagnosticSeverity.Error));
        Assert.That(diagnostic.GetMessage(), Does.Contain("NotPartialSystem"));
    }

    /// <summary>验证嵌套类标记 Priority 时触发 GF_Priority_005 错误且不生成代码。</summary>
    [Test]
    public void NestedClass_ReportsNestedClassNotSupportedDiagnostic()
    {
        const string source = ContractsHeader + """

            namespace TestApp
            {
                using GFramework.Core.SourceGenerators.Abstractions.Bases;

                public partial class OuterContainer
                {
                    [Priority(10)]
                    public partial class InnerSystem
                    {
                    }
                }
            }
            """;

        var result = RunGenerator(source);

        Assert.That(result.GeneratedTrees, Is.Empty);
        var diagnostic = result.Diagnostics.Single(static d => string.Equals(d.Id, "GF_Priority_005", StringComparison.Ordinal));
        Assert.That(diagnostic.Severity, Is.EqualTo(DiagnosticSeverity.Error));
        Assert.That(diagnostic.GetMessage(), Does.Contain("InnerSystem"));
    }

    /// <summary>验证已手动实现 IPrioritized 的类触发 GF_Priority_002 警告并跳过生成。</summary>
    [Test]
    public void AlreadyImplementedClass_ReportsWarningAndSkipsGeneration()
    {
        const string source = ContractsHeader + """

            namespace TestApp
            {
                using GFramework.Core.Abstractions.Bases;
                using GFramework.Core.SourceGenerators.Abstractions.Bases;

                [Priority(10)]
                public partial class ManualPrioritySystem : IPrioritized
                {
                    public int Priority => 99;
                }
            }
            """;

        var result = RunGenerator(source);

        Assert.That(result.GeneratedTrees, Is.Empty);
        var diagnostic = result.Diagnostics.Single(static d => string.Equals(d.Id, "GF_Priority_002", StringComparison.Ordinal));
        Assert.That(diagnostic.Severity, Is.EqualTo(DiagnosticSeverity.Warning));
        Assert.That(diagnostic.GetMessage(), Does.Contain("ManualPrioritySystem"));
    }

    /// <summary>验证 Priority 特性缺少整数参数时触发 GF_Priority_004 错误且不生成代码。</summary>
    [Test]
    public void MissingConstructorArgument_ReportsInvalidValueDiagnostic()
    {
        const string source = ContractsHeader + """

            namespace TestApp
            {
                using GFramework.Core.SourceGenerators.Abstractions.Bases;

                [Priority]
                public partial class MissingArgSystem
                {
                }
            }
            """;

        var result = RunGenerator(source);

        Assert.That(result.GeneratedTrees, Is.Empty);
        var diagnostic = result.Diagnostics.Single(static d => string.Equals(d.Id, "GF_Priority_004", StringComparison.Ordinal));
        Assert.That(diagnostic.Severity, Is.EqualTo(DiagnosticSeverity.Error));
    }

    /// <summary>验证全局命名空间中的分部类可正常生成无 namespace 声明的实现代码。</summary>
    [Test]
    public void GlobalNamespaceClass_GeneratesImplementationWithoutNamespaceDeclaration()
    {
        const string source = ContractsHeader + """

            [GFramework.Core.SourceGenerators.Abstractions.Bases.Priority(7)]
            public partial class GlobalNamespaceSystem
            {
            }
            """;

        var result = RunGenerator(source);

        Assert.That(result.Diagnostics.Where(static d => d.Severity >= DiagnosticSeverity.Warning), Is.Empty);
        Assert.That(result.GeneratedTrees, Has.Length.EqualTo(1));
        var generated = result.GeneratedTrees[0].GetText().ToString();
        Assert.That(generated, Does.Not.Contain("namespace "));
        Assert.That(generated, Does.Contain("partial class GlobalNamespaceSystem : global::GFramework.Core.Abstractions.Bases.IPrioritized"));
        Assert.That(generated, Does.Contain("public int Priority => 7;"));
    }

    /// <summary>验证相同编译二次运行命中增量缓存且新增无关语法树后输出保持确定性一致。</summary>
    [Test]
    public void IncrementalRuns_HitCacheOnUnchangedCompilationAndStayDeterministic()
    {
        const string source = ContractsHeader + """

            namespace TestApp
            {
                using GFramework.Core.SourceGenerators.Abstractions.Bases;

                [Priority(42)]
                public partial class CachedSystem
                {
                }
            }
            """;

        var tree = CSharpSyntaxTree.ParseText(source);
        var compilation = CSharpCompilation.Create(
            "PriorityIncrementalTests",
            [tree],
            MetadataReferenceTestBuilder.GetRuntimeMetadataReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [((IIncrementalGenerator)(object)new PriorityGenerator()).AsSourceGenerator()],
            parseOptions: (CSharpParseOptions)tree.Options,
            driverOptions: new GeneratorDriverOptions(
                disabledOutputs: IncrementalGeneratorOutputKind.None,
                trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(compilation);
        var firstSource = driver.GetRunResult().Results.Single().GeneratedSources.Single().SourceText.ToString();

        // 相同编译再次运行应完全命中 Roslyn 增量缓存
        driver = driver.RunGenerators(compilation);
        var cachedResult = driver.GetRunResult().Results.Single();
        var cachedReasons = cachedResult.TrackedOutputSteps
            .SelectMany(static pair => pair.Value)
            .SelectMany(static step => step.Outputs)
            .Select(static output => output.Reason)
            .ToArray();

        Assert.That(cachedReasons, Is.Not.Empty);
        Assert.That(cachedReasons, Has.All.EqualTo(IncrementalStepRunReason.Cached));

        // 新增无关语法树后仍产出字节一致的生成源码
        var secondCompilation = compilation.AddSyntaxTrees(
            CSharpSyntaxTree.ParseText("namespace Unrelated { public sealed class Helper {} }"));
        driver = driver.RunGenerators(secondCompilation);
        var secondResult = driver.GetRunResult().Results.Single();
        Assert.That(secondResult.GeneratedSources, Has.Length.EqualTo(1));
        Assert.That(secondResult.GeneratedSources[0].SourceText.ToString(), Is.EqualTo(firstSource));
    }

    private static GeneratorDriverRunResult RunGenerator(string source)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var compilation = CSharpCompilation.Create(
            "PriorityGeneratorDiagnosticsTests",
            [syntaxTree],
            MetadataReferenceTestBuilder.GetRuntimeMetadataReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [((IIncrementalGenerator)(object)new PriorityGenerator()).AsSourceGenerator()],
            parseOptions: (CSharpParseOptions)syntaxTree.Options);

        driver = driver.RunGenerators(compilation);
        return driver.GetRunResult();
    }
}
