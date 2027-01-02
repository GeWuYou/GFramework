// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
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
public sealed partial class AnalyzerPackagingContractTests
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
        Assert.That(packedPaths, Does.Contain("ai"));
        Assert.That(packedPaths.Exists(path => path.StartsWith("skills/", StringComparison.OrdinalIgnoreCase)), Is.True);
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
    ///     Verifies <c>GeWuYou.GFramework.Analyzers.targets</c> and all three <c>.globalconfig</c> presets
    ///     (<c>GodotStrict</c>, <c>CoreAot</c>, and <c>GodotGameStrict</c>) remain opt-in via
    ///     <c>GFrameworkAnalyzerPreset</c> and activate the expected diagnostic policies when parsed by Roslyn.
    /// </summary>
    [Test]
    public async Task GlobalConfigPresets_AreOptInAndActivateExpectedRules()
    {
        var repoRoot = ResolveRepositoryRoot();
        var targetsPath = Path.Combine(repoRoot, "GFramework.Analyzers", "GeWuYou.GFramework.Analyzers.targets");
        var godotPresetPath = Path.Combine(repoRoot, "GFramework.Analyzers", "Presets", "GodotStrict.globalconfig");
        var coreAotPresetPath = Path.Combine(repoRoot, "GFramework.Analyzers", "Presets", "CoreAot.globalconfig");
        var godotGameStrictPresetPath = Path.Combine(repoRoot, "GFramework.Analyzers", "Presets", "GodotGameStrict.globalconfig");

        var targetsDoc = XDocument.Load(targetsPath);
        var ns = targetsDoc.Root!.Name.Namespace;
        var editorConfigItems = targetsDoc.Descendants(ns + "EditorConfigFiles").ToArray();
        var godotPresetText = await File.ReadAllTextAsync(godotPresetPath).ConfigureAwait(false);
        var coreAotPresetText = await File.ReadAllTextAsync(coreAotPresetPath).ConfigureAwait(false);
        var godotGameStrictPresetText = await File.ReadAllTextAsync(godotGameStrictPresetPath).ConfigureAwait(false);

        var godotConfig = AnalyzerConfig.Parse(godotPresetText, "/GodotStrict.globalconfig");
        var coreAotConfig = AnalyzerConfig.Parse(coreAotPresetText, "/CoreAot.globalconfig");
        var godotGameStrictConfig = AnalyzerConfig.Parse(godotGameStrictPresetText, "/GodotGameStrict.globalconfig");

        Assert.Multiple(() =>
        {
            Assert.That(editorConfigItems, Has.Length.EqualTo(3));
            Assert.That(editorConfigItems.Select(static e => e.Attribute("Include")?.Value), Has.Some.Contains("GodotStrict.globalconfig"));
            Assert.That(editorConfigItems.Select(static e => e.Attribute("Include")?.Value), Has.Some.Contains("CoreAot.globalconfig"));
            Assert.That(editorConfigItems.Select(static e => e.Attribute("Include")?.Value), Has.Some.Contains("GodotGameStrict.globalconfig"));
            Assert.That(godotConfig, Is.Not.Null);
            Assert.That(coreAotConfig, Is.Not.Null);
            Assert.That(godotGameStrictConfig, Is.Not.Null);
            AssertPresetEntries(godotPresetText, coreAotPresetText, godotGameStrictPresetText);
        });

        await AssertPresetsActivateOptInRulesAsync(godotPresetText, coreAotPresetText, godotGameStrictPresetText).ConfigureAwait(false);
    }

    private static void AssertPresetEntries(
        string godotPresetText,
        string coreAotPresetText,
        string godotGameStrictPresetText)
    {
        Assert.That(godotPresetText, Does.Contain("is_global = true"));
        Assert.That(coreAotPresetText, Does.Contain("is_global = true"));
        Assert.That(godotGameStrictPresetText, Does.Contain("is_global = true"));
        Assert.That(godotPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_003.severity = warning"));
        Assert.That(godotPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_004.severity = warning"));
        Assert.That(godotPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_005.severity = warning"));
        Assert.That(godotPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_006.severity = warning"));
        Assert.That(godotPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_007.severity = warning"));
        Assert.That(godotPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_008.severity = warning"));
        Assert.That(godotPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_009.severity = warning"));
        Assert.That(godotPresetText, Does.Contain("dotnet_diagnostic.GF_Life_004.severity = warning"));
        Assert.That(godotPresetText, Does.Contain("dotnet_diagnostic.GF_Life_005.severity = warning"));
        Assert.That(coreAotPresetText, Does.Contain("gframework_reflection.forbid_reflection = true"));
        Assert.That(coreAotPresetText, Does.Contain("dotnet_diagnostic.GF_Det_001.severity = warning"));
        Assert.That(godotGameStrictPresetText, Does.Contain("gframework_reflection.forbid_reflection = true"));
        Assert.That(godotGameStrictPresetText, Does.Contain("dotnet_diagnostic.GF_Det_001.severity = error"));
        Assert.That(godotGameStrictPresetText, Does.Contain("dotnet_diagnostic.GF_Size_003.severity = error"));
        Assert.That(godotGameStrictPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_001.severity = error"));
        Assert.That(godotGameStrictPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_002.severity = error"));
        Assert.That(godotGameStrictPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_003.severity = error"));
        Assert.That(godotGameStrictPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_004.severity = error"));
        Assert.That(godotGameStrictPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_005.severity = error"));
        Assert.That(godotGameStrictPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_006.severity = error"));
        Assert.That(godotGameStrictPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_007.severity = warning"));
        Assert.That(godotGameStrictPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_008.severity = error"));
        Assert.That(godotGameStrictPresetText, Does.Contain("dotnet_diagnostic.GF_Godot_009.severity = warning"));
        Assert.That(godotGameStrictPresetText, Does.Contain("dotnet_diagnostic.GF_Life_004.severity = error"));
        Assert.That(godotGameStrictPresetText, Does.Contain("dotnet_diagnostic.GF_Life_005.severity = warning"));
    }

    /// <summary>
    ///     Verifies combining <c>GodotGameStrict</c> (<c>global_level = -5</c>) with <c>CoreAot</c> or
    ///     <c>GodotStrict</c> (<c>global_level = -10</c>) preserves strict <see cref="DiagnosticSeverity.Error" />
    ///     severities in Roslyn's <see cref="AnalyzerConfigSet" /> instead of dropping conflicting rules, while
    ///     project <c>.editorconfig</c> overrides still take precedence.
    /// </summary>
    [Test]
    public async Task CombinedGlobalConfigPresets_PreserveGodotGameStrictErrorSeverities()
    {
        var repoRoot = ResolveRepositoryRoot();
        var godotStrictText = await File.ReadAllTextAsync(Path.Combine(repoRoot, "GFramework.Analyzers", "Presets", "GodotStrict.globalconfig")).ConfigureAwait(false);
        var coreAotText = await File.ReadAllTextAsync(Path.Combine(repoRoot, "GFramework.Analyzers", "Presets", "CoreAot.globalconfig")).ConfigureAwait(false);
        var godotGameStrictText = await File.ReadAllTextAsync(Path.Combine(repoRoot, "GFramework.Analyzers", "Presets", "GodotGameStrict.globalconfig")).ConfigureAwait(false);

        const string detSource = "using System; public sealed class Probe { public Guid Next() => Guid.NewGuid(); }";
        const string godotStub = "namespace Godot { public class Control { public void AddThemeColorOverride(string name, object c) { } } }";
        const string godotSource = "using Godot; public sealed class Probe { public void Style(Control c) => c.AddThemeColorOverride(\"a\", c); }";

        var coreAndGameDet = await AnalyzerTestRunner.AnalyzeWithGlobalConfigsAsync<DeterminismAnalyzer>(
            [("Probe.cs", detSource)],
            [("/CoreAot.globalconfig", coreAotText), ("/GodotGameStrict.globalconfig", godotGameStrictText)]).ConfigureAwait(false);

        var godotAndGameTheme = await AnalyzerTestRunner.AnalyzeWithGlobalConfigsAsync<GodotInlineThemeOverrideAnalyzer>(
            [("stubs/Godot.g.cs", godotStub), ("UiProbe.cs", godotSource)],
            [("/GodotStrict.globalconfig", godotStrictText), ("/GodotGameStrict.globalconfig", godotGameStrictText)]).ConfigureAwait(false);

        var allThreeDet = await AnalyzerTestRunner.AnalyzeWithGlobalConfigsAsync<DeterminismAnalyzer>(
            [("Probe.cs", detSource)],
            [("/GodotStrict.globalconfig", godotStrictText), ("/CoreAot.globalconfig", coreAotText), ("/GodotGameStrict.globalconfig", godotGameStrictText)]).ConfigureAwait(false);

        var overriddenByEditorConfig = await AnalyzerTestRunner.AnalyzeWithGlobalConfigsAsync<DeterminismAnalyzer>(
            [("Probe.cs", detSource)],
            [("/CoreAot.globalconfig", coreAotText), ("/GodotGameStrict.globalconfig", godotGameStrictText)],
            editorConfig: "root = true\n\n[*.cs]\ndotnet_diagnostic.GF_Det_001.severity = none\n").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(coreAndGameDet.Select(static d => (d.Id, d.Severity)).Single(), Is.EqualTo((AnalyzerDiagnosticIds.NonDeterministicApiUsage, DiagnosticSeverity.Error)));
            Assert.That(godotAndGameTheme.Select(static d => (d.Id, d.Severity)).Single(), Is.EqualTo((AnalyzerDiagnosticIds.InlineThemeOverride, DiagnosticSeverity.Error)));
            Assert.That(allThreeDet.Select(static d => (d.Id, d.Severity)).Single(), Is.EqualTo((AnalyzerDiagnosticIds.NonDeterministicApiUsage, DiagnosticSeverity.Error)));
            Assert.That(overriddenByEditorConfig, Is.Empty);
        });
    }

    /// <summary>
    ///     Verifies all 111 active analyzer and source-generator diagnostic IDs across the repository strictly follow
    ///     <c>GF_&lt;Module&gt;_&lt;NNN&gt;</c> with unique identifiers and contiguous <c>001..N</c> numbering per module.
    /// </summary>
    [Test]
    public void AllRepositoryDiagnosticIds_FollowNormalizedModuleNumberContract()
    {
        var repoRoot = ResolveRepositoryRoot();
        string[] projects =
        [
            "GFramework.Analyzers",
            "GFramework.SourceGenerators.Common",
            "GFramework.Core.SourceGenerators",
            "GFramework.Cqrs.SourceGenerators",
            "GFramework.Game.SourceGenerators",
            "GFramework.Godot.SourceGenerators",
        ];

        var activeIds = new List<string>();
        foreach (var project in projects)
        {
            var shippedPath = Path.Combine(repoRoot, project, "AnalyzerReleases.Shipped.md");
            var unshippedPath = Path.Combine(repoRoot, project, "AnalyzerReleases.Unshipped.md");
            var projectRules = new HashSet<string>(StringComparer.Ordinal);
            ParseReleaseRules(shippedPath, projectRules);
            ParseReleaseRules(unshippedPath, projectRules);
            activeIds.AddRange(projectRules);
        }

        var pattern = NormalizedDiagnosticIdRegex;
        var duplicates = activeIds.GroupBy(static id => id, StringComparer.Ordinal).Where(static g => g.Skip(1).Any()).Select(static g => g.Key).ToArray();
        var nonConforming = activeIds.Where(id => !pattern.IsMatch(id)).ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(activeIds, Has.Count.EqualTo(111));
            Assert.That(duplicates, Is.Empty, $"Duplicate diagnostic IDs: {string.Join(", ", duplicates)}");
            Assert.That(nonConforming, Is.Empty, $"Non-conforming diagnostic IDs: {string.Join(", ", nonConforming)}");
        });

        var byModule = activeIds
            .Select(id => pattern.Match(id))
            .GroupBy(static m => m.Groups["module"].Value, StringComparer.Ordinal);
        Assert.Multiple(() =>
        {
            foreach (var group in byModule)
            {
                var numbers = group
                    .Select(static m => int.Parse(m.Groups["num"].Value, System.Globalization.CultureInfo.InvariantCulture))
                    .Order()
                    .ToArray();
                var expected = Enumerable.Range(1, numbers.Length).ToArray();
                Assert.That(numbers, Is.EqualTo(expected), $"Diagnostic numbering gap in module GF_{group.Key}_*");
            }
        });
    }

    [GeneratedRegex(@"^GF_(?<module>[A-Z][A-Za-z0-9]+)_(?<num>[0-9]{3})$", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex NormalizedDiagnosticIdRegex
    {
        get;
    }

    private static void ParseReleaseRules(string releaseFilePath, HashSet<string> activeRules)
    {
        if (!File.Exists(releaseFilePath))
        {
            return;
        }

        var inRemovedSection = false;
        foreach (var rawLine in File.ReadAllLines(releaseFilePath))
        {
            var line = rawLine.Trim();
            if (line.StartsWith("### Removed Rules", StringComparison.OrdinalIgnoreCase))
            {
                inRemovedSection = true;
                continue;
            }

            if (line.StartsWith("### ", StringComparison.Ordinal) || line.StartsWith("## ", StringComparison.Ordinal))
            {
                inRemovedSection = false;
                continue;
            }

            if (!line.StartsWith("GF_", StringComparison.Ordinal) || !line.Contains('|', StringComparison.Ordinal))
            {
                continue;
            }

            var ruleId = line.Split('|')[0].Trim();
            if (inRemovedSection)
            {
                activeRules.Remove(ruleId);
            }
            else
            {
                activeRules.Add(ruleId);
            }
        }
    }

    private static async Task AssertPresetsActivateOptInRulesAsync(
        string godotPresetText,
        string coreAotPresetText,
        string godotGameStrictPresetText)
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
        const string rawFileProbe = "using System.IO; public sealed class SaveProbe { public void Save() => File.WriteAllText(\"a.json\", \"{}\"); }";
        var godotDiags = await AnalyzerTestRunner.AnalyzeAsync<GodotInlineThemeOverrideAnalyzer>(
            [("stubs/Godot.g.cs", godotStub), ("UiProbe.cs", "using Godot; public sealed class Probe { public void Style(Control c) => c.AddThemeColorOverride(\"a\", c); }")],
            godotStrictEditorConfig).ConfigureAwait(false);
        var godotRawFileDiags = await AnalyzerTestRunner.AnalyzeAsync<GodotRawFileWriteAnalyzer>(
            [("SaveProbe.cs", rawFileProbe)],
            godotStrictEditorConfig).ConfigureAwait(false);

        var godotGameStrictEditorConfig = ConvertGlobalConfigToRootEditorConfig(godotGameStrictPresetText);
        var strictReflectionDiags = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [("StrictReflectProbe.cs", "using System; public sealed class Probe { public object Create() => Activator.CreateInstance(typeof(object))!; }")],
            godotGameStrictEditorConfig).ConfigureAwait(false);
        var strictDetDiags = await AnalyzerTestRunner.AnalyzeAsync<DeterminismAnalyzer>(
            [("StrictDetProbe.cs", "using System; public sealed class Probe { public Guid Next() => Guid.NewGuid(); }")],
            godotGameStrictEditorConfig).ConfigureAwait(false);
        var strictGodotDiags = await AnalyzerTestRunner.AnalyzeAsync<GodotInlineThemeOverrideAnalyzer>(
            [("stubs/Godot.g.cs", godotStub), ("StrictUiProbe.cs", "using Godot; public sealed class Probe { public void Style(Control c) => c.AddThemeColorOverride(\"a\", c); }")],
            godotGameStrictEditorConfig).ConfigureAwait(false);
        var strictRawFileDiags = await AnalyzerTestRunner.AnalyzeAsync<GodotRawFileWriteAnalyzer>(
            [("StrictSaveProbe.cs", rawFileProbe)],
            godotGameStrictEditorConfig).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(reflectionDiags.Select(static d => d.Id), Does.Contain(AnalyzerDiagnosticIds.ForbiddenReflectionUsage));
            Assert.That(determinismDiags.Select(static d => d.Id), Does.Contain(AnalyzerDiagnosticIds.NonDeterministicApiUsage));
            Assert.That(godotDiags.Select(static d => d.Id), Does.Contain(AnalyzerDiagnosticIds.InlineThemeOverride));
            Assert.That(godotRawFileDiags.Select(static d => d.Id), Does.Contain(AnalyzerDiagnosticIds.RawFileWriteInGameCode));
            Assert.That(strictReflectionDiags.Select(static d => d.Id), Does.Contain(AnalyzerDiagnosticIds.ForbiddenReflectionUsage));
            Assert.That(strictDetDiags.Select(static d => d.Id), Does.Contain(AnalyzerDiagnosticIds.NonDeterministicApiUsage));
            Assert.That(strictGodotDiags.Select(static d => d.Id), Does.Contain(AnalyzerDiagnosticIds.InlineThemeOverride));
            Assert.That(strictRawFileDiags.Select(static d => d.Id), Does.Contain(AnalyzerDiagnosticIds.RawFileWriteInGameCode));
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
