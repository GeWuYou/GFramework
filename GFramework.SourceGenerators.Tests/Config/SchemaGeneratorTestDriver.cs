// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.SourceGenerators.Config;
using GFramework.SourceGenerators.Tests.Core;

namespace GFramework.SourceGenerators.Tests.Config;

/// <summary>
///     为 schema 配置生成器提供测试驱动。
///     该驱动直接使用 Roslyn GeneratorDriver 运行 AdditionalFiles 场景，
///     以便测试基于 schema 文件的代码生成行为。
/// </summary>
public static class SchemaGeneratorTestDriver
{
    /// <summary>
    ///     运行 schema 配置生成器，并返回生成结果。
    /// </summary>
    /// <param name="source">测试用源码。</param>
    /// <param name="additionalFiles">AdditionalFiles 集合。</param>
    /// <returns>生成器运行结果。</returns>
    public static GeneratorDriverRunResult Run(
        string source,
        params (string path, string content)[] additionalFiles)
    {
        return Run(
            source,
            additionalFiles
                .Select(static item => (AdditionalText)new InMemoryAdditionalText(item.path, item.content))
                .ToArray());
    }

    /// <summary>
    ///     运行 schema 配置生成器，并允许测试自定义 AdditionalText 行为。
    /// </summary>
    /// <param name="source">测试用源码。</param>
    /// <param name="additionalTexts">自定义 AdditionalText 集合。</param>
    /// <returns>生成器运行结果。</returns>
    public static GeneratorDriverRunResult Run(
        string source,
        params AdditionalText[] additionalTexts)
    {
        return Run(source, globalOptions: null, additionalTexts);
    }

    /// <summary>
    ///     运行 schema 配置生成器，并允许测试传入全局 MSBuild 分析器配置选项。
    /// </summary>
    /// <param name="source">测试用源码。</param>
    /// <param name="globalOptions">全局分析器配置键值对。</param>
    /// <param name="additionalFiles">AdditionalFiles 集合。</param>
    /// <returns>生成器运行结果。</returns>
    public static GeneratorDriverRunResult RunWithOptions(
        string source,
        IReadOnlyDictionary<string, string>? globalOptions,
        params (string path, string content)[] additionalFiles)
    {
        return Run(
            source,
            globalOptions,
            additionalFiles
                .Select(static item => (AdditionalText)new InMemoryAdditionalText(item.path, item.content))
                .ToArray());
    }

    /// <summary>
    ///     运行 schema 配置生成器，并返回更新后的编译结果与运行结果。
    /// </summary>
    /// <param name="source">测试用源码。</param>
    /// <param name="globalOptions">全局分析器配置键值对。</param>
    /// <param name="additionalTexts">自定义 AdditionalText 集合。</param>
    /// <returns>生成器运行结果。</returns>
    public static GeneratorDriverRunResult Run(
        string source,
        IReadOnlyDictionary<string, string>? globalOptions,
        params AdditionalText[] additionalTexts)
    {
        return RunWithCompilation(source, globalOptions, additionalTexts).RunResult;
    }

    /// <summary>
    ///     运行 schema 配置生成器并返回更新后的编译与生成结果，供测试验证生成源码可无错编译与执行。
    /// </summary>
    /// <param name="source">测试用源码。</param>
    /// <param name="globalOptions">全局分析器配置键值对。</param>
    /// <param name="additionalTexts">自定义 AdditionalText 集合。</param>
    /// <returns>更新后的编译与生成器运行结果。</returns>
    public static (Compilation OutputCompilation, GeneratorDriverRunResult RunResult) RunWithCompilation(
        string source,
        IReadOnlyDictionary<string, string>? globalOptions = null,
        params AdditionalText[] additionalTexts)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var compilation = CSharpCompilation.Create(
            "SchemaConfigGeneratorTests",
            [syntaxTree],
            MetadataReferenceTestBuilder.GetRuntimeMetadataReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new SchemaConfigGenerator().AsSourceGenerator()],
            additionalTexts: [.. additionalTexts],
            parseOptions: (CSharpParseOptions)syntaxTree.Options,
            optionsProvider: globalOptions is null ? null : new InMemoryAnalyzerConfigOptionsProvider(globalOptions));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);
        return (outputCompilation, driver.GetRunResult());
    }

    /// <summary>
    ///     内存实现的全局分析器配置选项，用于测试 MSBuild <c>build_property.*</c> 透传。
    /// </summary>
    private sealed class InMemoryAnalyzerConfigOptionsProvider(IReadOnlyDictionary<string, string> globalOptions)
        : global::Microsoft.CodeAnalysis.Diagnostics.AnalyzerConfigOptionsProvider
    {
        private readonly global::Microsoft.CodeAnalysis.Diagnostics.AnalyzerConfigOptions _globalOptions =
            new InMemoryAnalyzerConfigOptions(globalOptions);

        private readonly global::Microsoft.CodeAnalysis.Diagnostics.AnalyzerConfigOptions _emptyOptions =
            new InMemoryAnalyzerConfigOptions(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));

        /// <inheritdoc />
        public override global::Microsoft.CodeAnalysis.Diagnostics.AnalyzerConfigOptions GlobalOptions => _globalOptions;

        /// <inheritdoc />
        public override global::Microsoft.CodeAnalysis.Diagnostics.AnalyzerConfigOptions GetOptions(SyntaxTree tree) =>
            _emptyOptions;

        /// <inheritdoc />
        public override global::Microsoft.CodeAnalysis.Diagnostics.AnalyzerConfigOptions GetOptions(AdditionalText textFile) =>
            _emptyOptions;
    }

    private sealed class InMemoryAnalyzerConfigOptions(IReadOnlyDictionary<string, string> values)
        : global::Microsoft.CodeAnalysis.Diagnostics.AnalyzerConfigOptions
    {
        /// <inheritdoc />
        public override bool TryGetValue(string key, [global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? value)
        {
            return values.TryGetValue(key, out value);
        }
    }

    /// <summary>
    ///     用于测试 AdditionalFiles 的内存实现。
    /// </summary>
    /// <remarks>
    ///     创建内存 AdditionalText。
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
