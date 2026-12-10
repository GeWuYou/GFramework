// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Xml.Linq;

namespace GFramework.Analyzers.Tests.Packaging;

/// <summary>
///     Verifies packaging metadata invariants for <c>GeWuYou.GFramework.Analyzers</c> so it stays a pure
///     compile-time analyzer package with zero runtime payload or transitive framework dependencies.
/// </summary>
[TestFixture]
[Category("Contract")]
public sealed class AnalyzerPackagingContractTests
{
    /// <summary>
    ///     Verifies that <c>GFramework.Analyzers.csproj</c> declares pure analyzer packaging flags, targets
    ///     <c>netstandard2.0</c>, packs only into <c>analyzers/dotnet/cs</c>, and references no runtime
    ///     <c>GFramework.*</c> project.
    /// </summary>
    [Test]
    public void AnalyzerProject_DeclaresPureCompileTimePackagingContract()
    {
        var repoRoot = ResolveRepositoryRoot();
        var csprojPath = Path.Combine(repoRoot, "GFramework.Analyzers", "GFramework.Analyzers.csproj");
        Assert.That(File.Exists(csprojPath), Is.True, $"Expected analyzer project file at: {csprojPath}");

        var doc = XDocument.Load(csprojPath);
        var properties = doc.Descendants()
            .Where(element => string.Equals(element.Parent?.Name.LocalName, "PropertyGroup", StringComparison.Ordinal))
            .ToDictionary(e => e.Name.LocalName, e => e.Value.Trim(), StringComparer.Ordinal);

        Assert.That(properties["PackageId"], Is.EqualTo("GeWuYou.$(AssemblyName)"));
        Assert.That(properties["TargetFramework"], Is.EqualTo("netstandard2.0"));
        Assert.That(properties["IsRoslynAnalyzer"], Is.EqualTo("true"));
        Assert.That(properties["IncludeBuildOutput"], Is.EqualTo("false"));
        Assert.That(properties["DevelopmentDependency"], Is.EqualTo("true"));
        Assert.That(properties["EnforceExtendedAnalyzerRules"], Is.EqualTo("true"));

        var projectReferences = doc.Descendants()
            .Where(e => string.Equals(e.Name.LocalName, "ProjectReference", StringComparison.Ordinal))
            .ToList();
        Assert.That(projectReferences, Is.Empty, "GFramework.Analyzers must not reference runtime or common projects.");

        var packedPaths = doc.Descendants()
            .Where(e => string.Equals(e.Name.LocalName, "None", StringComparison.Ordinal)
                        && string.Equals((string?)e.Attribute("Pack"), "true", StringComparison.OrdinalIgnoreCase))
            .Select(e => ((string?)e.Attribute("PackagePath") ?? string.Empty).Replace('\\', '/'))
            .ToList();

        Assert.That(packedPaths, Does.Contain("analyzers/dotnet/cs"));
        Assert.That(packedPaths.Exists(path => path.StartsWith("lib/", StringComparison.OrdinalIgnoreCase)), Is.False);
    }

    private static string ResolveRepositoryRoot([CallerFilePath] string sourceFilePath = "")
    {
        var directory = Path.GetDirectoryName(sourceFilePath)
                        ?? throw new DirectoryNotFoundException($"Unable to resolve directory for {sourceFilePath}");
        return Path.GetFullPath(Path.Combine(directory, "..", ".."));
    }
}
