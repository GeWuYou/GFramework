// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using System.IO;
using System.Linq;
using GFramework.Analyzers.Tests.Helpers;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Analyzers.Tests.CodeFixes;

/// <summary>
///     Executes Roslyn <see cref="CodeFixProvider" /> instances in memory against an <see cref="AdhocWorkspace" />
///     so every shipped code fix can be verified end-to-end without touching the filesystem.
/// </summary>
internal static class CodeFixTestRunner
{
    private static readonly Lazy<ImmutableArray<MetadataReference>> TrustedReferences = new(LoadTrustedReferences);

    /// <summary>
    ///     Runs <typeparamref name="TAnalyzer" /> on <paramref name="sources" /> and returns the titles of all
    ///     code actions registered by <typeparamref name="TCodeFix" /> for the first matching diagnostic in
    ///     <paramref name="targetFilePath" />.
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer producing the diagnostic.</typeparam>
    /// <typeparam name="TCodeFix">The code fix provider under test.</typeparam>
    /// <param name="sources">Virtual source files for the test project.</param>
    /// <param name="targetFilePath">Virtual path of the file receiving the diagnostic.</param>
    /// <param name="editorConfig">Optional <c>.editorconfig</c> text.</param>
    /// <returns>Registered code action titles (empty when the provider declines the diagnostic).</returns>
    public static async Task<IReadOnlyList<string>> GetRegisteredCodeActionTitlesAsync<TAnalyzer, TCodeFix>(
        IReadOnlyList<(string FilePath, string Source)> sources,
        string targetFilePath,
        string? editorConfig = null)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
    {
        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<TAnalyzer>(sources, editorConfig).ConfigureAwait(false);
        var provider = new TCodeFix();
        var matching = diagnostics
            .Where(d => provider.FixableDiagnosticIds.Contains(d.Id, StringComparer.Ordinal)
                        && string.Equals(d.Location.SourceTree?.FilePath, targetFilePath, StringComparison.Ordinal))
            .ToArray();

        Assert.That(matching, Is.Not.Empty, $"Expected at least one fixable diagnostic in '{targetFilePath}'.");

        using var workspace = new AdhocWorkspace();
        var project = CreateProject(workspace, sources);
        var document = FindDocument(project, targetFilePath);
        var tree = await document.GetSyntaxTreeAsync(CancellationToken.None).ConfigureAwait(false);
        Assert.That(tree, Is.Not.Null);

        var reboundDiagnostic = Diagnostic.Create(
            matching[0].Descriptor,
            Location.Create(tree!, matching[0].Location.SourceSpan),
            additionalLocations: null,
            properties: matching[0].Properties);

        var actions = new List<CodeAction>();
        var context = new CodeFixContext(
            document,
            reboundDiagnostic,
            (action, _) => actions.Add(action),
            CancellationToken.None);

        await provider.RegisterCodeFixesAsync(context).ConfigureAwait(false);
        return [.. actions.Select(static action => action.Title)];
    }

    /// <summary>
    ///     Runs <typeparamref name="TAnalyzer" /> to obtain diagnostics on <paramref name="targetFilePath" />,
    ///     applies <typeparamref name="TCodeFix" /> to the first matching diagnostic, verifies the fixed project compiles
    ///     without C# errors and no longer reports the fixed diagnostic ID, and returns the rewritten source.
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer producing the diagnostic.</typeparam>
    /// <typeparam name="TCodeFix">The code fix provider under test.</typeparam>
    /// <param name="sources">Virtual source files for the test project.</param>
    /// <param name="targetFilePath">Virtual path of the file receiving the code fix.</param>
    /// <param name="editorConfig">Optional <c>.editorconfig</c> text.</param>
    /// <param name="actionIndex">Zero-based index of the registered code action to apply.</param>
    /// <returns>The rewritten source text of <paramref name="targetFilePath" />.</returns>
    public static async Task<string> ApplyAnalyzerFixAsync<TAnalyzer, TCodeFix>(
        IReadOnlyList<(string FilePath, string Source)> sources,
        string targetFilePath,
        string? editorConfig = null,
        int actionIndex = 0)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
    {
        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<TAnalyzer>(sources, editorConfig).ConfigureAwait(false);
        var provider = new TCodeFix();
        var matching = diagnostics
            .Where(d => provider.FixableDiagnosticIds.Contains(d.Id, StringComparer.Ordinal)
                        && string.Equals(d.Location.SourceTree?.FilePath, targetFilePath, StringComparison.Ordinal))
            .ToArray();

        Assert.That(matching, Is.Not.Empty, $"Expected at least one fixable diagnostic in '{targetFilePath}'.");

        var fixedDiagnosticId = matching[0].Id;
        var updatedSources = await ApplyFixToDiagnosticAsync(sources, targetFilePath, provider, matching[0], actionIndex)
            .ConfigureAwait(false);

        await AssertNoRemainingDiagnosticsAsync<TAnalyzer>(
            updatedSources,
            editorConfig,
            fixedDiagnosticId,
            typeof(TCodeFix).Name).ConfigureAwait(false);

        return updatedSources
            .Single(item => string.Equals(item.FilePath, targetFilePath, StringComparison.Ordinal))
            .Source;
    }

    /// <summary>
    ///     Runs <typeparamref name="TAnalyzer" /> with one or more <c>.globalconfig</c> files (for example
    ///     <c>build_property.*</c> options), applies <typeparamref name="TCodeFix" /> to the first matching diagnostic
    ///     in <paramref name="targetFilePath" />, verifies the fixed project compiles cleanly and reports zero
    ///     remaining diagnostics of that ID, and returns the rewritten source.
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer producing the diagnostic.</typeparam>
    /// <typeparam name="TCodeFix">The code fix provider under test.</typeparam>
    /// <param name="sources">Virtual source files for the test project.</param>
    /// <param name="targetFilePath">Virtual path of the file receiving the code fix.</param>
    /// <param name="globalConfigs">Virtual globalconfig file paths and contents.</param>
    /// <param name="editorConfig">Optional root <c>.editorconfig</c> text.</param>
    /// <param name="actionIndex">Zero-based index of the registered code action to apply.</param>
    /// <returns>The rewritten source text of <paramref name="targetFilePath" />.</returns>
    public static async Task<string> ApplyAnalyzerFixWithGlobalConfigsAsync<TAnalyzer, TCodeFix>(
        IReadOnlyList<(string FilePath, string Source)> sources,
        string targetFilePath,
        IReadOnlyList<(string FilePath, string Content)> globalConfigs,
        string? editorConfig = null,
        int actionIndex = 0)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
    {
        var diagnostics = await AnalyzerTestRunner
            .AnalyzeWithGlobalConfigsAsync<TAnalyzer>(sources, globalConfigs, editorConfig)
            .ConfigureAwait(false);
        var provider = new TCodeFix();
        var matching = diagnostics
            .Where(d => provider.FixableDiagnosticIds.Contains(d.Id, StringComparer.Ordinal)
                        && string.Equals(d.Location.SourceTree?.FilePath, targetFilePath, StringComparison.Ordinal))
            .ToArray();

        Assert.That(matching, Is.Not.Empty, $"Expected at least one fixable diagnostic in '{targetFilePath}'.");

        var fixedDiagnosticId = matching[0].Id;
        var updatedSources = await ApplyFixToDiagnosticAsync(sources, targetFilePath, provider, matching[0], actionIndex)
            .ConfigureAwait(false);

        var remaining = await AnalyzerTestRunner
            .AnalyzeWithGlobalConfigsAsync<TAnalyzer>(updatedSources, globalConfigs, editorConfig)
            .ConfigureAwait(false);
        var remainingMatching = remaining
            .Where(d => string.Equals(d.Id, fixedDiagnosticId, StringComparison.Ordinal))
            .ToArray();

        Assert.That(
            remainingMatching,
            Is.Empty,
            remainingMatching.Length == 0
                ? string.Empty
                : string.Concat(
                    $"Expected zero '{fixedDiagnosticId}' diagnostics after applying '{typeof(TCodeFix).Name}', but found:",
                    Environment.NewLine,
                    string.Join(Environment.NewLine, remainingMatching.Select(static d => d.ToString()))));

        return updatedSources
            .Single(item => string.Equals(item.FilePath, targetFilePath, StringComparison.Ordinal))
            .Source;
    }

    /// <summary>
    ///     Applies <typeparamref name="TCodeFix" /> to a synthetic diagnostic at <paramref name="diagnosticSpan" />
    ///     (used when the diagnostic descriptor lives in a separate generator assembly such as <c>GF_Common_001</c>),
    ///     verifies the fixed project compiles without C# errors, and returns the rewritten target document source.
    /// </summary>
    /// <typeparam name="TCodeFix">The code fix provider under test.</typeparam>
    /// <param name="sources">Virtual source files for the test project.</param>
    /// <param name="targetFilePath">Virtual path of the file receiving the code fix.</param>
    /// <param name="diagnosticId">The diagnostic identifier to emit.</param>
    /// <param name="diagnosticSpan">The source span in <paramref name="targetFilePath" /> where the diagnostic is anchored.</param>
    /// <param name="actionIndex">Zero-based index of the registered code action to apply.</param>
    /// <returns>The rewritten source text of <paramref name="targetFilePath" />.</returns>
    public static async Task<string> ApplySyntheticDiagnosticFixAsync<TCodeFix>(
        IReadOnlyList<(string FilePath, string Source)> sources,
        string targetFilePath,
        string diagnosticId,
        TextSpan diagnosticSpan,
        int actionIndex = 0)
        where TCodeFix : CodeFixProvider, new()
    {
        var updatedFiles = await ApplySyntheticDiagnosticFixToSolutionAsync<TCodeFix>(
                sources,
                targetFilePath,
                diagnosticId,
                diagnosticSpan,
                actionIndex)
            .ConfigureAwait(false);

        return updatedFiles[targetFilePath];
    }

    /// <summary>
    ///     Applies <typeparamref name="TCodeFix" /> to a synthetic diagnostic at <paramref name="diagnosticSpan" />,
    ///     verifies the resulting solution compiles without C# errors, and returns every document's updated source text
    ///     keyed by virtual file path so multi-document fixes can be asserted end-to-end.
    /// </summary>
    /// <typeparam name="TCodeFix">The code fix provider under test.</typeparam>
    /// <param name="sources">Virtual source files for the test project.</param>
    /// <param name="targetFilePath">Virtual path of the file where the synthetic diagnostic is reported.</param>
    /// <param name="diagnosticId">The diagnostic identifier to emit.</param>
    /// <param name="diagnosticSpan">The source span in <paramref name="targetFilePath" /> where the diagnostic is anchored.</param>
    /// <param name="actionIndex">Zero-based index of the registered code action to apply.</param>
    /// <returns>Map from virtual file path to updated source text across the project.</returns>
    public static async Task<IReadOnlyDictionary<string, string>> ApplySyntheticDiagnosticFixToSolutionAsync<TCodeFix>(
        IReadOnlyList<(string FilePath, string Source)> sources,
        string targetFilePath,
        string diagnosticId,
        TextSpan diagnosticSpan,
        int actionIndex = 0)
        where TCodeFix : CodeFixProvider, new()
    {
        using var workspace = new AdhocWorkspace();
        var project = CreateProject(workspace, sources);
        var document = FindDocument(project, targetFilePath);
        var tree = await document.GetSyntaxTreeAsync(CancellationToken.None).ConfigureAwait(false);
        Assert.That(tree, Is.Not.Null);

        var descriptor = new DiagnosticDescriptor(
            diagnosticId,
            "Synthetic diagnostic",
            "Synthetic diagnostic message",
            "GFramework.Test",
            DiagnosticSeverity.Error,
            isEnabledByDefault: true);
        var diagnostic = Diagnostic.Create(descriptor, Location.Create(tree!, diagnosticSpan));
        var provider = new TCodeFix();

        var updatedSources = await ExecuteProviderAsync(document, provider, diagnostic, actionIndex)
            .ConfigureAwait(false);

        return updatedSources.ToDictionary(
            static item => item.FilePath,
            static item => item.Source,
            StringComparer.Ordinal);
    }

    /// <summary>
    ///     Rebinds an analyzer diagnostic into a fresh <see cref="AdhocWorkspace" /> project and executes the fix provider.
    /// </summary>
    /// <param name="sources">Virtual source files for the test project.</param>
    /// <param name="targetFilePath">Virtual path of the file receiving the code fix.</param>
    /// <param name="provider">The code fix provider instance.</param>
    /// <param name="originalDiagnostic">The original diagnostic reported by the analyzer.</param>
    /// <param name="actionIndex">Zero-based index of the registered code action to apply.</param>
    /// <returns>Updated virtual file sources after applying the code action.</returns>
    private static async Task<IReadOnlyList<(string FilePath, string Source)>> ApplyFixToDiagnosticAsync(
        IReadOnlyList<(string FilePath, string Source)> sources,
        string targetFilePath,
        CodeFixProvider provider,
        Diagnostic originalDiagnostic,
        int actionIndex)
    {
        using var workspace = new AdhocWorkspace();
        var project = CreateProject(workspace, sources);
        var document = FindDocument(project, targetFilePath);
        var tree = await document.GetSyntaxTreeAsync(CancellationToken.None).ConfigureAwait(false);
        Assert.That(tree, Is.Not.Null);

        var reboundDiagnostic = Diagnostic.Create(
            originalDiagnostic.Descriptor,
            Location.Create(tree!, originalDiagnostic.Location.SourceSpan),
            additionalLocations: null,
            properties: originalDiagnostic.Properties);

        return await ExecuteProviderAsync(document, provider, reboundDiagnostic, actionIndex).ConfigureAwait(false);
    }

    /// <summary>
    ///     Executes <paramref name="provider" />, applies the selected <see cref="CodeAction" />, asserts the updated
    ///     project compiles with zero C# compiler errors, and returns all updated project sources.
    /// </summary>
    /// <param name="document">The document anchoring <paramref name="diagnostic" />.</param>
    /// <param name="provider">The code fix provider under test.</param>
    /// <param name="diagnostic">The diagnostic to fix.</param>
    /// <param name="actionIndex">Zero-based index of the registered code action to apply.</param>
    /// <returns>All project documents' file paths and updated source texts.</returns>
    private static async Task<IReadOnlyList<(string FilePath, string Source)>> ExecuteProviderAsync(
        Document document,
        CodeFixProvider provider,
        Diagnostic diagnostic,
        int actionIndex)
    {
        var actions = new List<CodeAction>();
        var context = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            CancellationToken.None);

        await provider.RegisterCodeFixesAsync(context).ConfigureAwait(false);
        Assert.That(actions.Count, Is.GreaterThan(actionIndex), $"Expected at least {actionIndex + 1} code action(s).");

        var operations = await actions[actionIndex].GetOperationsAsync(CancellationToken.None).ConfigureAwait(false);
        var applyChanges = operations.OfType<ApplyChangesOperation>().Single();
        var updatedProject = applyChanges.ChangedSolution.GetProject(document.Project.Id);
        Assert.That(updatedProject, Is.Not.Null);

        await AssertCompilesWithoutErrorsAsync(updatedProject!).ConfigureAwait(false);
        return await ReadProjectSourcesAsync(updatedProject!).ConfigureAwait(false);
    }

    /// <summary>
    ///     Compiles <paramref name="updatedProject" /> and asserts zero C# compiler error diagnostics remain.
    /// </summary>
    /// <param name="updatedProject">The project produced after applying a code fix.</param>
    /// <returns>A task representing the asynchronous compilation check.</returns>
    private static async Task AssertCompilesWithoutErrorsAsync(Project updatedProject)
    {
        var compilation = await updatedProject.GetCompilationAsync(CancellationToken.None).ConfigureAwait(false);
        Assert.That(compilation, Is.Not.Null, "Expected updated project to produce a compilation.");

        var compilerErrors = compilation!
            .GetDiagnostics(CancellationToken.None)
            .Where(static d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();

        Assert.That(
            compilerErrors,
            Is.Empty,
            compilerErrors.Length == 0
                ? string.Empty
                : string.Concat(
                    "Expected fixed project to compile with zero C# errors, but found:",
                    Environment.NewLine,
                    string.Join(Environment.NewLine, compilerErrors.Select(static e => e.ToString()))));
    }

    /// <summary>
    ///     Re-runs <typeparamref name="TAnalyzer" /> on <paramref name="updatedSources" /> and asserts zero diagnostics
    ///     matching <paramref name="fixedDiagnosticId" /> remain.
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer to re-run.</typeparam>
    /// <param name="updatedSources">Rewritten project sources after applying the fix.</param>
    /// <param name="editorConfig">Optional <c>.editorconfig</c> text.</param>
    /// <param name="fixedDiagnosticId">The diagnostic identifier expected to be resolved.</param>
    /// <param name="providerName">The code fix provider name for assertion messages.</param>
    /// <returns>A task representing the asynchronous re-analysis check.</returns>
    private static async Task AssertNoRemainingDiagnosticsAsync<TAnalyzer>(
        IReadOnlyList<(string FilePath, string Source)> updatedSources,
        string? editorConfig,
        string fixedDiagnosticId,
        string providerName)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        var remaining = await AnalyzerTestRunner.AnalyzeAsync<TAnalyzer>(updatedSources, editorConfig)
            .ConfigureAwait(false);
        var remainingMatching = remaining
            .Where(d => string.Equals(d.Id, fixedDiagnosticId, StringComparison.Ordinal))
            .ToArray();

        Assert.That(
            remainingMatching,
            Is.Empty,
            remainingMatching.Length == 0
                ? string.Empty
                : string.Concat(
                    $"Expected zero '{fixedDiagnosticId}' diagnostics after applying '{providerName}', but found:",
                    Environment.NewLine,
                    string.Join(Environment.NewLine, remainingMatching.Select(static d => d.ToString()))));
    }

    /// <summary>
    ///     Reads all documents in <paramref name="project" /> as virtual file path and source text pairs.
    /// </summary>
    /// <param name="project">The workspace project to read.</param>
    /// <returns>List of virtual file paths and source texts.</returns>
    private static async Task<IReadOnlyList<(string FilePath, string Source)>> ReadProjectSourcesAsync(Project project)
    {
        var results = new List<(string FilePath, string Source)>();
        foreach (var doc in project.Documents)
        {
            var text = await doc.GetTextAsync(CancellationToken.None).ConfigureAwait(false);
            results.Add((doc.FilePath ?? doc.Name, text.ToString()));
        }

        return results;
    }

    /// <summary>
    ///     Creates an in-memory Roslyn project populated with <paramref name="sources" /> inside <paramref name="workspace" />.
    /// </summary>
    /// <param name="workspace">The host <see cref="AdhocWorkspace" />.</param>
    /// <param name="sources">Virtual source files to add to the project.</param>
    /// <returns>The created <see cref="Project" />.</returns>
    private static Project CreateProject(
        AdhocWorkspace workspace,
        IReadOnlyList<(string FilePath, string Source)> sources)
    {
        var projectId = ProjectId.CreateNewId();
        var projectInfo = ProjectInfo.Create(
            projectId,
            VersionStamp.Create(),
            "CodeFixTestProject",
            "CodeFixTestAssembly",
            LanguageNames.CSharp,
            compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary),
            parseOptions: new CSharpParseOptions(LanguageVersion.Preview),
            metadataReferences: TrustedReferences.Value);

        var solution = workspace.CurrentSolution.AddProject(projectInfo);
        foreach (var (filePath, source) in sources)
        {
            var documentId = DocumentId.CreateNewId(projectId);
            solution = solution.AddDocument(
                DocumentInfo.Create(
                    documentId,
                    Path.GetFileName(filePath),
                    loader: TextLoader.From(TextAndVersion.Create(SourceText.From(source), VersionStamp.Create())),
                    filePath: filePath));
        }

        Assert.That(workspace.TryApplyChanges(solution), Is.True);
        return workspace.CurrentSolution.GetProject(projectId)!;
    }

    /// <summary>
    ///     Locates the document matching <paramref name="targetFilePath" /> inside <paramref name="project" />.
    /// </summary>
    /// <param name="project">The project containing virtual documents.</param>
    /// <param name="targetFilePath">Virtual file path to match.</param>
    /// <returns>The matching <see cref="Document" />.</returns>
    private static Document FindDocument(Project project, string targetFilePath)
    {
        return project.Documents.Single(d => string.Equals(d.FilePath, targetFilePath, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Loads trusted platform assembly metadata references for in-memory compilation.
    /// </summary>
    /// <returns>Immutable array of metadata references.</returns>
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
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                builder.Add(MetadataReference.CreateFromFile(path));
            }
        }

        return builder.ToImmutable();
    }
}
