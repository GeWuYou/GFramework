// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Godot.SourceGenerators.Tests.Core;

/// <summary>
///     提供基于 <see cref="AdditionalText" /> 的源生成器测试驱动。
/// </summary>
public static class AdditionalTextGeneratorTestDriver
{
    // PublicationOnly ensures thread-safe concurrent initialization without caching transient load failures;
    // the published ImmutableArray<MetadataReference> is immutable and safe to share across parallel compilations.
    private static readonly Lazy<ImmutableArray<MetadataReference>> CachedRuntimeReferences =
        new(CreateRuntimeMetadataReferences, LazyThreadSafetyMode.PublicationOnly);

    /// <summary>
    ///     运行指定的增量生成器，并返回生成结果。
    /// </summary>
    /// <typeparam name="TGenerator">要运行的生成器类型。</typeparam>
    /// <param name="source">输入源码。</param>
    /// <param name="additionalFiles">AdditionalFiles 集合。</param>
    /// <returns>生成器运行结果。</returns>
    public static GeneratorDriverRunResult Run<TGenerator>(
        string source,
        params (string path, string content)[] additionalFiles)
        where TGenerator : IIncrementalGenerator, new()
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var compilation = CSharpCompilation.Create(
            typeof(TGenerator).Name + "Tests",
            [syntaxTree],
            CachedRuntimeReferences.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var additionalTexts = additionalFiles
            .Select(static item => (AdditionalText)new InMemoryAdditionalText(item.path, item.content))
            .ToImmutableArray();

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new TGenerator().AsSourceGenerator()],
            additionalTexts: additionalTexts,
            parseOptions: (CSharpParseOptions)syntaxTree.Options);

        driver = driver.RunGenerators(compilation);
        return driver.GetRunResult();
    }

    /// <summary>
    ///     运行指定增量生成器并同时返回更新后的消费者编译对象，便于断言真实 C# 编译期错误与警告。
    /// </summary>
    /// <typeparam name="TGenerator">要运行的生成器类型。</typeparam>
    /// <param name="sources">带虚拟文件路径的 C# 源码集合。</param>
    /// <param name="additionalFiles">附加文件集合。</param>
    /// <param name="outputCompilation">合并生成源码后的编译对象。</param>
    /// <returns>生成器运行结果。</returns>
    public static GeneratorDriverRunResult RunAndCompile<TGenerator>(
        IReadOnlyList<(string Path, string Source)> sources,
        IReadOnlyList<(string Path, string Content)> additionalFiles,
        out Compilation outputCompilation)
        where TGenerator : IIncrementalGenerator, new()
    {
        return RunAndCompile<TGenerator>(sources, additionalFiles, globalOptions: null, out outputCompilation);
    }

    /// <summary>
    ///     运行指定增量生成器（支持透传 MSBuild 全局配置选项）并返回更新后的消费者编译对象。
    /// </summary>
    /// <typeparam name="TGenerator">要运行的生成器类型。</typeparam>
    /// <param name="sources">带虚拟文件路径的 C# 源码集合。</param>
    /// <param name="additionalFiles">附加文件集合。</param>
    /// <param name="globalOptions">可选全局 <c>build_property.*</c> 配置项字典。</param>
    /// <param name="outputCompilation">合并生成源码后的编译对象。</param>
    /// <returns>生成器运行结果。</returns>
    public static GeneratorDriverRunResult RunAndCompile<TGenerator>(
        IReadOnlyList<(string Path, string Source)> sources,
        IReadOnlyList<(string Path, string Content)> additionalFiles,
        IReadOnlyDictionary<string, string>? globalOptions,
        out Compilation outputCompilation)
        where TGenerator : IIncrementalGenerator, new()
    {
        var trees = sources
            .Select(static item => CSharpSyntaxTree.ParseText(item.Source, path: item.Path))
            .ToArray();
        var compilation = CSharpCompilation.Create(
            typeof(TGenerator).Name + "CompileTests",
            trees,
            CachedRuntimeReferences.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var additionalTexts = additionalFiles
            .Select(static item => (AdditionalText)new InMemoryAdditionalText(item.Path, item.Content))
            .ToImmutableArray();

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new TGenerator().AsSourceGenerator()],
            additionalTexts: additionalTexts,
            parseOptions: (CSharpParseOptions)trees[0].Options,
            optionsProvider: globalOptions is null ? null : new InMemoryAnalyzerConfigOptionsProvider(globalOptions));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out outputCompilation, out _);
        return driver.GetRunResult();
    }

    /// <summary>
    ///     将生成结果转换为文件名到文本的映射，便于断言。
    /// </summary>
    /// <param name="result">生成器运行结果。</param>
    /// <returns>按 HintName 索引的生成源码。</returns>
    public static IReadOnlyDictionary<string, string> ToGeneratedSourceMap(GeneratorDriverRunResult result)
    {
        return result.Results
            .Single()
            .GeneratedSources
            .ToDictionary(
                static item => item.HintName,
                static item => NormalizeLineEndings(item.SourceText.ToString()),
                StringComparer.Ordinal);
    }

    /// <summary>
    ///     规范化换行，避免测试在不同平台上产生伪差异。
    /// </summary>
    /// <param name="content">待规范化文本。</param>
    /// <returns>统一使用 LF (<c>\n</c>) 的内容。</returns>
    public static string NormalizeLineEndings(string content)
    {
        return content
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');
    }

    private static ImmutableArray<MetadataReference> CreateRuntimeMetadataReferences()
    {
        var trustedPlatformAssemblies = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))?
                                        .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                                        ?? [];

        return
        [
            .. trustedPlatformAssemblies.Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path)),
        ];
    }

    private sealed class InMemoryAnalyzerConfigOptionsProvider(IReadOnlyDictionary<string, string> globalOptions)
        : AnalyzerConfigOptionsProvider
    {
        private readonly AnalyzerConfigOptions _globalOptions = new InMemoryAnalyzerConfigOptions(globalOptions);
        private readonly AnalyzerConfigOptions _emptyOptions =
            new InMemoryAnalyzerConfigOptions(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));

        public override AnalyzerConfigOptions GlobalOptions => _globalOptions;

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => _emptyOptions;

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => _emptyOptions;
    }

    private sealed class InMemoryAnalyzerConfigOptions(IReadOnlyDictionary<string, string> values)
        : AnalyzerConfigOptions
    {
        private readonly Dictionary<string, string> _values =
            new(values, StringComparer.OrdinalIgnoreCase);

        public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value)
        {
            return _values.TryGetValue(key, out value);
        }
    }

    /// <summary>
    ///     用于测试 AdditionalFiles 的内存实现。
    /// </summary>
    /// <remarks>
    ///     初始化一个内存 AdditionalText。
    /// </remarks>
    /// <param name="path">虚拟文件路径。</param>
    /// <param name="content">文件内容。</param>
    private sealed class InMemoryAdditionalText(
        string path,
        string content) : AdditionalText
    {
        private readonly SourceText _text = SourceText.From(content);

        /// <inheritdoc />
        public override string Path { get; } = path;

        /// <inheritdoc />
        public override SourceText GetText(CancellationToken cancellationToken = default)
        {
            return _text;
        }
    }
}
