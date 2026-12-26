// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using GFramework.Analyzers.Determinism;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Godot;
using GFramework.Analyzers.Reflection;
using GFramework.Analyzers.Tests.Helpers;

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
        Assert.That(packedPaths, Does.Contain("build"));
        Assert.That(packedPaths, Does.Contain("buildTransitive"));
        Assert.That(packedPaths, Does.Contain("presets"));
        Assert.That(packedPaths.Exists(path => path.StartsWith("lib/", StringComparison.OrdinalIgnoreCase)), Is.False);
    }

    /// <summary>
    ///     Verifies every <see cref="DiagnosticDescriptor" /> in <see cref="AnalyzerDiagnostics" /> declares a
    ///     per-rule documentation <see cref="DiagnosticDescriptor.HelpLinkUri" /> anchor.
    /// </summary>
    [Test]
    public void AnalyzerDiagnostics_AllDescriptorsHaveUniquePerRuleHelpLinkAnchors()
    {
        var descriptors = typeof(AnalyzerDiagnostics)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(static field => field.FieldType == typeof(DiagnosticDescriptor))
            .Select(static field => (DiagnosticDescriptor)field.GetValue(obj: null)!)
            .ToArray();

        Assert.That(descriptors, Is.Not.Empty);
        var seenLinks = new HashSet<string>(StringComparer.Ordinal);
        Assert.Multiple(() =>
        {
            foreach (var descriptor in descriptors)
            {
                var expectedAnchor = "#" + descriptor.Id.ToLowerInvariant().Replace('_', '-');
                Assert.That(descriptor.HelpLinkUri, Does.EndWith(expectedAnchor));
                Assert.That(seenLinks.Add(descriptor.HelpLinkUri), Is.True, $"Duplicate HelpLinkUri for {descriptor.Id}");
            }
        });
    }

    /// <summary>
    ///     Verifies <c>GeWuYou.GFramework.Analyzers.targets</c> and both <c>.globalconfig</c> presets
    ///     (<c>GodotStrict</c> and <c>CoreAot</c>) remain opt-in via <c>GFrameworkAnalyzerPreset</c> and activate
    ///     the expected diagnostic policies when parsed by Roslyn.
    /// </summary>
    [Test]
    public async Task GlobalConfigPresets_AreOptInAndActivateExpectedRules()
    {
        var repoRoot = ResolveRepositoryRoot();
        var targetsPath = Path.Combine(repoRoot, "GFramework.Analyzers", "GeWuYou.GFramework.Analyzers.targets");
        var godotPresetPath = Path.Combine(repoRoot, "GFramework.Analyzers", "Presets", "GodotStrict.globalconfig");
        var coreAotPresetPath = Path.Combine(repoRoot, "GFramework.Analyzers", "Presets", "CoreAot.globalconfig");

        var targetsDoc = XDocument.Load(targetsPath);
        var ns = targetsDoc.Root!.Name.Namespace;
        var editorConfigItems = targetsDoc.Descendants(ns + "EditorConfigFiles").ToArray();
        var godotPresetText = await File.ReadAllTextAsync(godotPresetPath).ConfigureAwait(false);
        var coreAotPresetText = await File.ReadAllTextAsync(coreAotPresetPath).ConfigureAwait(false);

        var godotConfig = AnalyzerConfig.Parse(godotPresetText, "/GodotStrict.globalconfig");
        var coreAotConfig = AnalyzerConfig.Parse(coreAotPresetText, "/CoreAot.globalconfig");

        Assert.Multiple(() =>
        {
            Assert.That(editorConfigItems, Has.Length.EqualTo(2));
            Assert.That(editorConfigItems.Select(static e => e.Attribute("Include")?.Value), Has.Some.Contains("GodotStrict.globalconfig"));
            Assert.That(editorConfigItems.Select(static e => e.Attribute("Include")?.Value), Has.Some.Contains("CoreAot.globalconfig"));
            Assert.That(godotConfig, Is.Not.Null);
            Assert.That(coreAotConfig, Is.Not.Null);
            Assert.That(godotPresetText, Does.Contain("is_global = true"));
            Assert.That(coreAotPresetText, Does.Contain("is_global = true"));
            Assert.That(godotPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_003.severity = warning"));
            Assert.That(godotPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_004.severity = warning"));
            Assert.That(coreAotPresetText, Does.Contain("gframework_reflection.forbid_reflection = true"));
            Assert.That(coreAotPresetText, Does.Contain("dotnet_diagnostic.GF_Det_001.severity = warning"));
        });

        await AssertPresetsActivateOptInRulesAsync(godotPresetText, coreAotPresetText).ConfigureAwait(false);
    }

    private static async Task AssertPresetsActivateOptInRulesAsync(string godotPresetText, string coreAotPresetText)
    {
        var coreAotEditorConfig = ConvertGlobalConfigToRootEditorConfig(coreAotPresetText);
        var reflectionDiags = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [("CoreAotProbe.cs", "using System; public sealed class Probe { public object Create() => Activator.CreateInstance(typeof(object))!; }")],
            coreAotEditorConfig).ConfigureAwait(false);
        var determinismDiags = await AnalyzerTestRunner.AnalyzeAsync<DeterminismAnalyzer>(
            [("CoreAotDetProbe.cs", "using System; public sealed class Probe { public Guid Next() => Guid.NewGuid(); }")],
            coreAotEditorConfig).ConfigureAwait(false);

        var godotStrictEditorConfig = ConvertGlobalConfigToRootEditorConfig(godotPresetText);
        const string godotStub = "namespace Godot { public class Control { public void AddThemeColorOverride(string name, object c) { } } }";
        var godotDiags = await AnalyzerTestRunner.AnalyzeAsync<GodotInlineThemeOverrideAnalyzer>(
            [("stubs/Godot.g.cs", godotStub), ("UiProbe.cs", "using Godot; public sealed class Probe { public void Style(Control c) => c.AddThemeColorOverride(\"a\", c); }")],
            godotStrictEditorConfig).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(reflectionDiags.Select(static d => d.Id), Does.Contain(AnalyzerDiagnosticIds.ForbiddenReflectionUsage));
            Assert.That(determinismDiags.Select(static d => d.Id), Does.Contain(AnalyzerDiagnosticIds.NonDeterministicApiUsage));
            Assert.That(godotDiags.Select(static d => d.Id), Does.Contain(AnalyzerDiagnosticIds.InlineThemeOverride));
        });
    }

    private static string ConvertGlobalConfigToRootEditorConfig(string globalConfigText)
    {
        var lines = globalConfigText
            .Split('\n')
            .Select(static line => line.TrimEnd('\r'))
            .Where(static line =>
                !line.StartsWith("is_global", StringComparison.OrdinalIgnoreCase)
                && !line.StartsWith("global_level", StringComparison.OrdinalIgnoreCase));
        return "root = true\n\n[*.cs]\n" + string.Join('\n', lines);
    }

    private static string ResolveRepositoryRoot([CallerFilePath] string sourceFilePath = "")
    {
        var directory = Path.GetDirectoryName(sourceFilePath)
                        ?? throw new DirectoryNotFoundException($"Unable to resolve directory for {sourceFilePath}");
        return Path.GetFullPath(Path.Combine(directory, "..", ".."));
    }
}
