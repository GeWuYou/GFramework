// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Exporters.Json;
using BenchmarkDotNet.Order;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.SourceGenerators.Benchmarks;

/// <summary>
///     提供 Roslyn 源生成器基准测试共享的元数据引用缓存、内存 <see cref="AdditionalText" /> 与统一 BenchmarkDotNet 配置。
/// </summary>
internal static class GeneratorBenchmarkHelper
{
    private static readonly Lazy<ImmutableArray<MetadataReference>> CachedRuntimeReferences =
        new(BuildRuntimeReferences, LazyThreadSafetyMode.PublicationOnly);

    /// <summary>
    ///     创建源生成器基准测试使用的统一 BenchmarkDotNet 配置。
    /// </summary>
    /// <returns>包含内存诊断器与 Full JSON 导出器的 <see cref="IConfig" /> 实例。</returns>
    public static IConfig CreateConfig()
    {
        return DefaultConfig.Instance
            .AddDiagnoser(MemoryDiagnoser.Default)
            .AddExporter(JsonExporter.Full)
            .WithOrderer(new DefaultOrderer(SummaryOrderPolicy.FastestToSlowest, MethodOrderPolicy.Declared));
    }

    /// <summary>
    ///     获取缓存的最小托管运行时元数据引用集合，避免在基准热路径中重复扫描磁盘程序集。
    /// </summary>
    /// <returns>不可变元数据引用集合。</returns>
    public static ImmutableArray<MetadataReference> GetRuntimeReferences()
    {
        return CachedRuntimeReferences.Value;
    }

    /// <summary>
    ///     基于共享运行时元数据引用与给定源码树创建 <see cref="CSharpCompilation" />。
    /// </summary>
    /// <param name="assemblyName">目标程序集名称。</param>
    /// <param name="syntaxTrees">参与编译的语法树。</param>
    /// <returns>初始化完成的 <see cref="CSharpCompilation" /> 实例。</returns>
    public static CSharpCompilation CreateCompilation(string assemblyName, params SyntaxTree[] syntaxTrees)
    {
        return CSharpCompilation.Create(
            assemblyName,
            syntaxTrees,
            GetRuntimeReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    /// <summary>
    ///     创建指向内存文本内容的 <see cref="AdditionalText" /> 实例，用于 Schema 配置生成器基准。
    /// </summary>
    /// <param name="path">虚拟文件路径。</param>
    /// <param name="content">文本内容。</param>
    /// <returns>内存 <see cref="AdditionalText" /> 实例。</returns>
    public static AdditionalText CreateAdditionalText(string path, string content)
    {
        return new InMemoryAdditionalText(path, content);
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
            "System.Console.dll",
            "netstandard.dll",
        };

        var references = trustedAssemblies
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(path => requiredNames.Contains(Path.GetFileName(path)))
            .Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToImmutableArray();

        return references.Length > 0
            ? references
            : [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)];
    }

    /// <summary>
    ///     仅用于源生成器基准测试的内存 <see cref="AdditionalText" /> 实现。
    /// </summary>
    /// <param name="path">虚拟文件路径。</param>
    /// <param name="content">文件内容。</param>
    private sealed class InMemoryAdditionalText(string path, string content) : AdditionalText
    {
        private readonly SourceText _text = SourceText.From(content, Encoding.UTF8);

        /// <inheritdoc />
        public override string Path { get; } = path;

        /// <inheritdoc />
        public override SourceText GetText(CancellationToken cancellationToken = default)
        {
            return _text;
        }
    }
}
