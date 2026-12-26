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
    ///     Runs <typeparamref name="TAnalyzer" /> to obtain diagnostics on <paramref name="targetFilePath" />,
    ///     applies <typeparamref name="TCodeFix" /> to the first matching diagnostic, and returns the rewritten source.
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

        return await ApplyFixToDiagnosticAsync(sources, targetFilePath, provider, matching[0], actionIndex)
            .ConfigureAwait(false);
    }

    /// <summary>
    ///     Applies <typeparamref name="TCodeFix" /> to a synthetic diagnostic at <paramref name="diagnosticSpan" />
    ///     (used when the diagnostic descriptor lives in a separate generator assembly such as <c>GF_Common_Class_001</c>).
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

        return await ExecuteProviderAsync(document, provider, diagnostic, actionIndex).ConfigureAwait(false);
    }

    private static async Task<string> ApplyFixToDiagnosticAsync(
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

    private static async Task<string> ExecuteProviderAsync(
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
        var updatedDocument = applyChanges.ChangedSolution.GetDocument(document.Id);
        Assert.That(updatedDocument, Is.Not.Null);

        var text = await updatedDocument!.GetTextAsync(CancellationToken.None).ConfigureAwait(false);
        return text.ToString();
    }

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

    private static Document FindDocument(Project project, string targetFilePath)
    {
        return project.Documents.Single(d => string.Equals(d.FilePath, targetFilePath, StringComparison.Ordinal));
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
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                builder.Add(MetadataReference.CreateFromFile(path));
            }
        }

        return builder.ToImmutable();
    }
}
