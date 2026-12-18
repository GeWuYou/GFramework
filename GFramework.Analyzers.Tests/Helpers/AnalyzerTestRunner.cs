// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using System.IO;
using System.Linq;

namespace GFramework.Analyzers.Tests.Helpers;

/// <summary>
///     Runs Roslyn <see cref="DiagnosticAnalyzer" /> instances in memory with named source files and virtual
///     <c>.editorconfig</c> configurations without touching the filesystem.
/// </summary>
internal static class AnalyzerTestRunner
{
    private static readonly Lazy<ImmutableArray<MetadataReference>> TrustedReferences = new(LoadTrustedReferences);

    /// <summary>
    ///     Executes <typeparamref name="TAnalyzer" /> against the supplied source files and optional
    ///     <c>.editorconfig</c> text, returning all diagnostics emitted by that analyzer.
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer type under test.</typeparam>
    /// <param name="sources">Pairs of virtual file path and C# source text.</param>
    /// <param name="editorConfig">Optional root <c>.editorconfig</c> content.</param>
    /// <param name="additionalFiles">Optional manifests passed to the analyzer.</param>
    /// <returns>All diagnostics reported by <typeparamref name="TAnalyzer" /> sorted deterministically.</returns>
    public static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync<TAnalyzer>(
        IReadOnlyList<(string FilePath, string Source)> sources,
        string? editorConfig = null, ImmutableArray<AdditionalText> additionalFiles = default)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);
        var syntaxTrees = sources
            .Select(item => CSharpSyntaxTree.ParseText(item.Source, parseOptions, item.FilePath))
            .ToArray();

        var configProvider = new InMemoryAnalyzerConfigOptionsProvider(editorConfig);
        var compilation = CSharpCompilation.Create(
            assemblyName: "AnalyzerTestAssembly",
            syntaxTrees: syntaxTrees,
            references: TrustedReferences.Value,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
                .WithSyntaxTreeOptionsProvider(configProvider.Severities));

        var analyzerOptions = new AnalyzerOptions(additionalFiles.IsDefault ? [] : additionalFiles, configProvider);
        var analyzer = new TAnalyzer();
        var compilationWithAnalyzers = compilation.WithAnalyzers(
            [analyzer],
            analyzerOptions);

        var diagnostics = await compilationWithAnalyzers
            .GetAnalyzerDiagnosticsAsync(CancellationToken.None)
            .ConfigureAwait(false);

        return [.. diagnostics
            .OrderBy(d => d.Location.SourceTree?.FilePath ?? string.Empty, StringComparer.Ordinal)
            .ThenBy(d => d.Location.SourceSpan.Start)
            .ThenBy(d => d.Id, StringComparer.Ordinal)];
    }

    private static ImmutableArray<MetadataReference> LoadTrustedReferences()
    {
        var trustedAssemblies = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
        if (string.IsNullOrEmpty(trustedAssemblies))
        {
            return [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)];
        }

        var builder = ImmutableArray.CreateBuilder<MetadataReference>();
        foreach (var path in trustedAssemblies.Split(Path.PathSeparator))
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                continue;
            }

            builder.Add(MetadataReference.CreateFromFile(path));
        }

        return builder.ToImmutable();
    }

    private sealed class InMemoryAnalyzerConfigOptionsProvider : AnalyzerConfigOptionsProvider
    {
        private readonly AnalyzerConfigSet? _configSet;

        public InMemoryAnalyzerConfigOptionsProvider(string? editorConfig)
        {
            if (!string.IsNullOrWhiteSpace(editorConfig))
            {
                var config = AnalyzerConfig.Parse(editorConfig, "/.editorconfig");
                _configSet = AnalyzerConfigSet.Create(ImmutableArray.Create(config));
            }
        }

        /// <summary>Expose per-file diagnostic severities through the compiler's separate options channel.</summary>
        public SyntaxTreeOptionsProvider? Severities =>
            _configSet is null ? null : new TreeSeverities(_configSet);

        /// <summary>Mirror compiler severity lookups using the same virtual paths as the analyzer options.</summary>
        private sealed class TreeSeverities(AnalyzerConfigSet config) : SyntaxTreeOptionsProvider
        {
            /// <inheritdoc />
            public override GeneratedKind IsGenerated(SyntaxTree tree, CancellationToken cancellationToken) =>
                GeneratedKind.Unknown;

            /// <inheritdoc />
            public override bool TryGetDiagnosticValue(SyntaxTree tree, string diagnosticId,
                CancellationToken cancellationToken, out ReportDiagnostic severity) =>
                config.GetOptionsForSourcePath(NormalizePath(tree.FilePath)).TreeOptions
                    .TryGetValue(diagnosticId, out severity);

            /// <inheritdoc />
            public override bool TryGetGlobalDiagnosticValue(string diagnosticId,
                CancellationToken cancellationToken, out ReportDiagnostic severity)
            {
                severity = ReportDiagnostic.Default;
                return false;
            }
        }

        public override AnalyzerConfigOptions GlobalOptions { get; } = EmptyAnalyzerConfigOptions.Instance;

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree)
        {
            if (_configSet is null)
            {
                return EmptyAnalyzerConfigOptions.Instance;
            }

            var path = NormalizePath(tree.FilePath);
            var result = _configSet.GetOptionsForSourcePath(path);
            return new DictionaryAnalyzerConfigOptions(result.AnalyzerOptions);
        }

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile)
        {
            return EmptyAnalyzerConfigOptions.Instance;
        }

        private static string NormalizePath(string? filePath)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                return "/Test.cs";
            }

            var normalized = filePath.Replace('\\', '/');
            return normalized.StartsWith('/') ? normalized : "/" + normalized;
        }
    }

    private sealed class EmptyAnalyzerConfigOptions : AnalyzerConfigOptions
    {
        public static EmptyAnalyzerConfigOptions Instance { get; } = new();

        public override bool TryGetValue(string key, out string value)
        {
            value = string.Empty;
            return false;
        }
    }

    private sealed class DictionaryAnalyzerConfigOptions(ImmutableDictionary<string, string> values) : AnalyzerConfigOptions
    {
        private readonly ImmutableDictionary<string, string> _values = values;

        public override bool TryGetValue(string key, out string value)
        {
            return _values.TryGetValue(key, out value!);
        }
    }
}
