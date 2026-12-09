// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using BenchmarkDotNet.Attributes;
using GFramework.Godot.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace GFramework.SourceGenerators.Benchmarks.Generators;

/// <summary>
///     测量 <see cref="GetNodeGenerator" /> 与 <see cref="BindNodeSignalGenerator" /> 在冷运行、热缓存与无关文件编辑下的 Roslyn 管道开销。
/// </summary>
[BenchmarkCategory("Generator", "Startup")]
public class GodotSourceGeneratorBenchmarks
{
    private const string GodotStubsSource = """
        using System;

        namespace GFramework.Godot.SourceGenerators.Abstractions
        {
            [AttributeUsage(AttributeTargets.Field, Inherited = false, AllowMultiple = false)]
            public sealed class GetNodeAttribute : Attribute
            {
                public GetNodeAttribute() { }
                public GetNodeAttribute(string path) { Path = path; }
                public string? Path { get; set; }
                public bool Required { get; set; } = true;
                public NodeLookupMode Lookup { get; set; } = NodeLookupMode.Auto;
            }

            public enum NodeLookupMode
            {
                Auto = 0,
                UniqueName = 1,
                RelativePath = 2,
                AbsolutePath = 3
            }

            [AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = true)]
            public sealed class BindNodeSignalAttribute : Attribute
            {
                public BindNodeSignalAttribute(string nodeFieldName, string signalName)
                {
                    NodeFieldName = nodeFieldName;
                    SignalName = signalName;
                }

                public string NodeFieldName { get; }
                public string SignalName { get; }
            }
        }

        namespace Godot
        {
            public class Node
            {
                public virtual void _Ready() { }
                public virtual void _ExitTree() { }
                public T GetNode<T>(string path) where T : Node => throw new InvalidOperationException(path);
                public T? GetNodeOrNull<T>(string path) where T : Node => default;
            }

            public class Control : Node { }

            public class Button : Control
            {
                public event Action? Pressed
                {
                    add { }
                    remove { }
                }
            }
        }
        """;

    private ISourceGenerator[] _generators = null!;
    private CSharpCompilation _baseCompilation = null!;
    private CSharpCompilation _editedCompilation = null!;
    private GeneratorDriver _warmDriver = null!;

    /// <summary>
    ///     构造包含 10 个带节点注入与信号绑定特性的合成 Godot UI 节点编译，并预热增量驱动。
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        _generators =
        [
            new GetNodeGenerator().AsSourceGenerator(),
            new BindNodeSignalGenerator().AsSourceGenerator(),
        ];

        var stubsTree = CSharpSyntaxTree.ParseText(GodotStubsSource, path: "GodotStubs.cs");
        var viewsTree = CSharpSyntaxTree.ParseText(BuildViewsSource(10), path: "Views.cs");
        var helperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int Version => 1; } }", path: "Helper.cs");
        var editedHelperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int Version => 2; } }", path: "Helper.cs");

        _baseCompilation = GeneratorBenchmarkHelper.CreateCompilation(
            "GodotGeneratorBenchmarks",
            stubsTree,
            viewsTree,
            helperTree);
        _editedCompilation = _baseCompilation.ReplaceSyntaxTree(helperTree, editedHelperTree);

        _warmDriver = GeneratorBenchmarkHelper.RunAndVerifyWarmSetup(
            CSharpGeneratorDriver.Create(_generators, parseOptions: (CSharpParseOptions)viewsTree.Options),
            _baseCompilation,
            nameof(GodotSourceGeneratorBenchmarks),
            "_confirmButton");
    }

    /// <summary>
    ///     测量 Godot 源生成器的冷运行开销。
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
    ///     测量无变化时的热缓存命中开销。
    /// </summary>
    /// <returns>生成的语法树数量。</returns>
    [Benchmark]
    public int WarmCachedRun()
    {
        var updated = _warmDriver.RunGenerators(_baseCompilation);
        return updated.GetRunResult().GeneratedTrees.Length;
    }

    /// <summary>
    ///     测量修改无关辅助类时的增量复用开销。
    /// </summary>
    /// <returns>生成的语法树数量。</returns>
    [Benchmark]
    public int IncrementalUnrelatedEdit()
    {
        var updated = _warmDriver.RunGenerators(_editedCompilation);
        return updated.GetRunResult().GeneratedTrees.Length;
    }

    private static string BuildViewsSource(int count)
    {
        var builder = new StringBuilder();
        builder.AppendLine("using Godot;");
        builder.AppendLine("using GFramework.Godot.SourceGenerators.Abstractions;");
        builder.AppendLine("namespace TestApp");
        builder.AppendLine("{");

        for (var i = 0; i < count; i++)
        {
            builder.AppendLine(string.Create(CultureInfo.InvariantCulture, $"    public partial class HudPanel{i} : Control"));
            builder.AppendLine("    {");
            builder.AppendLine("        [GetNode]");
            builder.AppendLine("        private Button _confirmButton = null!;");
            builder.AppendLine("        [BindNodeSignal(nameof(_confirmButton), nameof(Button.Pressed))]");
            builder.AppendLine("        private void OnConfirmPressed() { }");
            builder.AppendLine("    }");
        }

        builder.AppendLine("}");
        return builder.ToString();
    }
}
