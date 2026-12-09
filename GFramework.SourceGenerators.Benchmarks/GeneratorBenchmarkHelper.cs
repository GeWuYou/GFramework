// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Exporters.Json;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Order;
using BenchmarkDotNet.Toolchains;
using BenchmarkDotNet.Toolchains.CsProj;
using BenchmarkDotNet.Toolchains.DotNetCli;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.SourceGenerators.Benchmarks;

/// <summary>
///     提供 Roslyn 源生成器基准测试共享的元数据引用缓存、内存 <see cref="AdditionalText" /> 与统一 BenchmarkDotNet 配置。
/// </summary>
internal static class GeneratorBenchmarkHelper
{
    private const string ProjectPathMetadataKey = "GFrameworkBenchmarkProjectPath";
    private const string BenchmarkTargetFrameworkMoniker = "net10.0";

    private static readonly Lazy<ImmutableArray<MetadataReference>> CachedRuntimeReferences =
        new(BuildRuntimeReferences, LazyThreadSafetyMode.PublicationOnly);

    /// <summary>
    ///     创建源生成器基准测试使用的统一 BenchmarkDotNet 配置。
    /// </summary>
    /// <param name="args">透传给 BenchmarkDotNet 的命令行参数，用于检测是否显式覆盖工具链。</param>
    /// <returns>包含内存诊断器、Full JSON 导出器与显式项目工具链的 <see cref="IConfig" /> 实例。</returns>
    public static IConfig CreateConfig(string[]? args = null)
    {
        var config = DefaultConfig.Instance
            .AddDiagnoser(MemoryDiagnoser.Default)
            .AddExporter(JsonExporter.Full)
            .WithOrderer(new DefaultOrderer(SummaryOrderPolicy.FastestToSlowest, MethodOrderPolicy.Declared));

        if (!HasExplicitToolchainOverride(args) &&
            TryCreateExplicitProjectToolchain(typeof(GeneratorBenchmarkHelper).Assembly, out var toolchain))
        {
            config = config.AddJob(Job.Default.WithToolchain(toolchain).AsMutator());
        }

        return config;
    }

    private static bool HasExplicitToolchainOverride(string[]? args)
    {
        if (args is null)
        {
            return false;
        }

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (arg.Equals("--inProcess", StringComparison.OrdinalIgnoreCase) ||
                arg.Equals("--inProcessEmit", StringComparison.OrdinalIgnoreCase) ||
                arg.StartsWith("--inProcess=", StringComparison.OrdinalIgnoreCase) ||
                arg.Equals("--toolchain", StringComparison.OrdinalIgnoreCase) ||
                arg.StartsWith("--toolchain=", StringComparison.OrdinalIgnoreCase) ||
                arg.Equals("--runtimes", StringComparison.OrdinalIgnoreCase) ||
                arg.StartsWith("--runtimes=", StringComparison.OrdinalIgnoreCase) ||
                arg.Equals("-r", StringComparison.OrdinalIgnoreCase) ||
                arg.Equals("--cli", StringComparison.OrdinalIgnoreCase) ||
                arg.StartsWith("--cli=", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if ((arg.Equals("--job", StringComparison.OrdinalIgnoreCase) ||
                 arg.Equals("-j", StringComparison.OrdinalIgnoreCase)) &&
                i + 1 < args.Length &&
                args[i + 1].Contains("inprocess", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (arg.StartsWith("--job=", StringComparison.OrdinalIgnoreCase) &&
                arg.Contains("inprocess", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryCreateExplicitProjectToolchain(Assembly assembly, out IToolchain toolchain)
    {
        foreach (var metadata in assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            if (string.Equals(metadata.Key, ProjectPathMetadataKey, StringComparison.Ordinal) &&
                !string.IsNullOrWhiteSpace(metadata.Value) &&
                File.Exists(metadata.Value))
            {
                var generator = new ExplicitProjectCsProjGenerator(metadata.Value);
                toolchain = new Toolchain(
                    $"{BenchmarkTargetFrameworkMoniker}-explicit",
                    generator,
                    new DotNetCliBuilder(BenchmarkTargetFrameworkMoniker, customDotNetCliPath: null!, logOutput: false),
                    new DotNetCliExecutor(customDotNetCliPath: null!));
                return true;
            }
        }

        toolchain = null!;
        return false;
    }

    /// <summary>
    ///     使用构建期嵌入的显式 <c>.csproj</c> 绝对路径定位源生成器基准工程，避免嵌套工作树触发重复项目扫描错误。
    /// </summary>
    /// <param name="projectFilePath">当前基准程序集对应的 <c>.csproj</c> 绝对路径。</param>
    private sealed class ExplicitProjectCsProjGenerator(string projectFilePath)
        : CsProjGenerator(
            BenchmarkTargetFrameworkMoniker,
            cliPath: null!,
            packagesPath: null!,
            runtimeFrameworkVersion: null!,
            isNetCore: true)
    {
        private readonly string _projectFilePath = projectFilePath;

        /// <inheritdoc />
        protected override FileInfo GetProjectFilePath(Type benchmarkTarget, ILogger logger)
        {
            return File.Exists(_projectFilePath)
                ? new FileInfo(_projectFilePath)
                : base.GetProjectFilePath(benchmarkTarget, logger);
        }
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

    /// <summary>
    ///     执行首次源生成器预热运行，并校验零生成器错误、包含预期生成片段且生成后的编译零错误诊断。
    /// </summary>
    /// <param name="driver">待预热的 Roslyn 生成器驱动。</param>
    /// <param name="compilation">输入编译上下文。</param>
    /// <param name="benchmarkName">用于错误消息的基准名称。</param>
    /// <param name="expectedGeneratedSnippet">生成源码中必须出现的特征片段。</param>
    /// <returns>预热完成、可用于后续热缓存与增量基准的 <see cref="GeneratorDriver" />。</returns>
    /// <exception cref="InvalidOperationException">当生成器报错、未产出预期源码或生成结果无法编译时抛出。</exception>
    public static GeneratorDriver RunAndVerifyWarmSetup(
        GeneratorDriver driver,
        CSharpCompilation compilation,
        string benchmarkName,
        string expectedGeneratedSnippet)
    {
        var updatedDriver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);
        var runResult = updatedDriver.GetRunResult();

        var generatorError = runResult.Diagnostics.FirstOrDefault(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        if (generatorError is not null)
        {
            throw new InvalidOperationException(
                $"{benchmarkName} setup produced generator error {generatorError.Id}: {generatorError.GetMessage(CultureInfo.InvariantCulture)}");
        }

        if (!runResult.GeneratedTrees.Any(tree =>
                tree.ToString().Contains(expectedGeneratedSnippet, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException(
                $"{benchmarkName} setup did not emit expected generated snippet '{expectedGeneratedSnippet}'.");
        }

        var compileError = outputCompilation
            .GetDiagnostics()
            .FirstOrDefault(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        if (compileError is not null)
        {
            throw new InvalidOperationException(
                $"{benchmarkName} generated output failed to compile ({compileError.Id}): {compileError.GetMessage(CultureInfo.InvariantCulture)}");
        }

        return updatedDriver;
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
