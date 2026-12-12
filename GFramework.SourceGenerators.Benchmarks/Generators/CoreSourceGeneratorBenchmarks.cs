// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using BenchmarkDotNet.Attributes;
using GFramework.Core.SourceGenerators.Bases;
using GFramework.Core.SourceGenerators.Enums;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace GFramework.SourceGenerators.Benchmarks.Generators;

/// <summary>
///     测量 <see cref="EnumExtensionsGenerator" /> 与 <see cref="PriorityGenerator" /> 在冷启动、热缓存与无关文件增量编辑下的 Roslyn 管道耗时。
/// </summary>
[BenchmarkCategory("Generator", "Startup")]
public class CoreSourceGeneratorBenchmarks
{
    private const string ContractsSource = """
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

    private ISourceGenerator[] _generators = null!;
    private CSharpCompilation _baseCompilation = null!;
    private CSharpCompilation _editedCompilation = null!;
    private CSharpCompilation _targetEdit = null!;
    private CSharpCompilation _removed = null!;

    /// <summary>Number of annotated declarations split equally across the two generators.</summary>
    [Params(100, 1000, 5000)]
    public int Candidates
    {
        get; set;
    }

    private GeneratorDriver _warmDriver = null!;

    /// <summary>
    ///     构造包含 枚举与优先级类的合成编译，并预热增量驱动。
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        _generators =
        [
            new EnumExtensionsGenerator().AsSourceGenerator(),
            new PriorityGenerator().AsSourceGenerator(),
        ];

        var appSource = BuildAnnotatedSource(Candidates / 2);
        var contractsTree = CSharpSyntaxTree.ParseText(ContractsSource, path: "Contracts.cs");
        var appTree = CSharpSyntaxTree.ParseText(appSource, path: "AppTypes.cs");
        var helperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int Value => 1; } }", path: "Helper.cs");
        var editedHelperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int Value => 2; } }", path: "Helper.cs");

        _baseCompilation = GeneratorBenchmarkHelper.CreateCompilation(
            "CoreGeneratorBenchmarks",
            contractsTree,
            appTree,
            helperTree);
        _targetEdit = _baseCompilation.ReplaceSyntaxTree(appTree, CSharpSyntaxTree.ParseText(
            appSource.Replace("OrderedSystem0 ", "RenamedSystem ", System.StringComparison.Ordinal), path: "AppTypes.cs"));
        _removed = _baseCompilation.RemoveSyntaxTrees(appTree);
        _editedCompilation = _baseCompilation.ReplaceSyntaxTree(helperTree, editedHelperTree);

        _warmDriver = GeneratorBenchmarkHelper.RunAndVerifyWarmSetup(
            CSharpGeneratorDriver.Create(_generators, parseOptions: (CSharpParseOptions)appTree.Options),
            _baseCompilation,
            nameof(CoreSourceGeneratorBenchmarks),
            "IsActive");
    }

    /// <summary>
    ///     测量新建 <see cref="CSharpGeneratorDriver" /> 的冷运行开销。
    /// </summary>
    /// <returns>本次生成的语法树数量。</returns>
    [Benchmark]
    public int ColdRun()
    {
        GeneratorDriver driver = CSharpGeneratorDriver.Create(_generators);
        driver = driver.RunGenerators(_baseCompilation);
        return driver.GetRunResult().GeneratedTrees.Length;
    }

    /// <summary>
    ///     测量编译无变化时复用已预热驱动的增量缓存命中开销。
    /// </summary>
    /// <returns>生成的语法树数量。</returns>
    [Benchmark]
    public int WarmCachedRun()
    {
        var updated = _warmDriver.RunGenerators(_baseCompilation);
        return updated.GetRunResult().GeneratedTrees.Length;
    }

    /// <summary>
    ///     测量仅修改无关辅助文件时的增量重新运行开销。
    /// </summary>
    /// <returns>生成的语法树数量。</returns>
    [Benchmark]
    public int IncrementalUnrelatedEdit()
    {
        var updated = _warmDriver.RunGenerators(_editedCompilation);
        return updated.GetRunResult().GeneratedTrees.Length;
    }

    /// <summary>Rename one target using the same warm baseline for each invocation.</summary>
    [Benchmark]
    public int TargetEdit() => _warmDriver.RunGenerators(_targetEdit).GetRunResult().GeneratedTrees.Length;

    /// <summary>Remove the annotated file and invalidate all previous outputs.</summary>
    [Benchmark]
    public int DeleteTargets() => _warmDriver.RunGenerators(_removed).GetRunResult().GeneratedTrees.Length;

    private static string BuildAnnotatedSource(int count)
    {
        var builder = new StringBuilder();
        builder.AppendLine("using GFramework.Core.SourceGenerators.Abstractions.Bases;");
        builder.AppendLine("using GFramework.Core.SourceGenerators.Abstractions.Enums;");
        builder.AppendLine("namespace TestApp");
        builder.AppendLine("{");

        for (var i = 0; i < count; i++)
        {
            builder.AppendLine("    [GenerateEnumExtensions]");
            builder.AppendLine(string.Create(CultureInfo.InvariantCulture, $"    public enum StateKind{i} {{ Idle, Active, Completed, Failed }}"));
            builder.AppendLine(string.Create(CultureInfo.InvariantCulture, $"    [Priority({i * 10})]"));
            builder.AppendLine(string.Create(CultureInfo.InvariantCulture, $"    public partial class OrderedSystem{i} {{ }}"));
        }

        builder.AppendLine("}");
        return builder.ToString();
    }
}
