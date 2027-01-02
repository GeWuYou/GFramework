// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Xml.Linq;
using GFramework.Godot.SourceGenerators.Localization;
using GFramework.Godot.SourceGenerators.Tests.Core;
using GFramework.Godot.SourceGenerators.Theme;

namespace GFramework.Godot.SourceGenerators.Tests.Wave1;

/// <summary>
///     验证 Wave 1 扩展能力：<see cref="PoLocalizationGenerator" /> 发射 <c>[LocalizationArity(N)]</c> 元数据、
///     <see cref="GodotThemeMetadataGenerator" /> 支持 <c>GFrameworkPrimaryThemeFile</c> 优先级覆盖，
///     以及 <c>GeWuYou.GFramework.Godot.SourceGenerators.targets</c> 新增 MSBuild 契约。
/// </summary>
[TestFixture]
[Category("Generator")]
public sealed class Wave1LocalizationAndThemeGeneratorsTests
{
    private const string PrimaryThemeTres = """
        [gd_resource type="Theme" format=3]

        [resource]
        PrimaryCard/base_type = &"PanelContainer"
        ThemeTokens/colors/ink_primary = Color(0.95, 0.96, 0.98, 1)
        """;

    private const string SecondaryThemeTres = """
        [gd_resource type="Theme" format=3]

        [resource]
        SecondaryCard/base_type = &"PanelContainer"
        ThemeTokens/colors/ink_secondary = Color(0.7, 0.72, 0.78, 1)
        """;

    /// <summary>
    ///     验证 <see cref="PoLocalizationGenerator" /> 通过 <c>RegisterPostInitializationOutput</c> 注入
    ///     <c>LocalizationArityAttribute</c>，并为 <c>LocalizationKeys</c> 中每个常量准确标注占位符参数个数
    ///     （含 <c>{0:N1}</c>、<c>{1,-5}</c> 与转义花括号 <c>{{0}}</c>）。
    /// </summary>
    [Test]
    public void PoLocalizationGenerator_ShouldEmitLocalizationArityAttributeAndAnnotateAllKeys()
    {
        const string enPo = """
            msgid ""
            msgstr ""
            "Language: en\n"

            msgid "hud.ready"
            msgstr "Ready {{0}}"

            msgid "hud.speed"
            msgstr "Speed: {0:N1} m/s"

            msgid "hud.score_row"
            msgstr "Rank {1,-5} pts"

            msgid "hud.empty_key"
            msgstr "Plain label"
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<PoLocalizationGenerator>(
            [("Dummy.cs", "namespace SampleConsumer { public sealed class Dummy { } }")],
            [("localization/en/hud.po", enPo)],
            out var outputCompilation);

        var compileErrors = outputCompilation.GetDiagnostics()
            .Where(static d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var sources = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result);
        var attrSymbol = outputCompilation.GetTypeByMetadataName("GFramework.Godot.Generated.LocalizationArityAttribute");
        var hudGroup = outputCompilation.GetTypeByMetadataName("GFramework.Godot.Generated.LocalizationKeys+Hud");

        Assert.Multiple(() =>
        {
            Assert.That(result.Diagnostics, Is.Empty);
            Assert.That(compileErrors, Is.Empty);
            Assert.That(sources.ContainsKey("LocalizationArityAttribute.g.cs"), Is.True);
            Assert.That(attrSymbol, Is.Not.Null);
            Assert.That(attrSymbol!.DeclaredAccessibility, Is.EqualTo(Accessibility.Internal));
            Assert.That(attrSymbol.IsSealed, Is.True);
            Assert.That(hudGroup, Is.Not.Null);
            Assert.That(ReadLocalizationArity(hudGroup!, "Ready"), Is.EqualTo(0));
            Assert.That(ReadLocalizationArity(hudGroup!, "Speed"), Is.EqualTo(1));
            Assert.That(ReadLocalizationArity(hudGroup!, "ScoreRow"), Is.EqualTo(2));
            Assert.That(ReadLocalizationArity(hudGroup!, "EmptyKey"), Is.EqualTo(0));
        });
    }

    /// <summary>
    ///     验证自定义 <c>GFrameworkLocalizationNamespace</c> 时，生成的 <c>LocalizationKeys</c> 仍通过全局限定名
    ///     正确引用 <c>GFramework.Godot.Generated.LocalizationArityAttribute</c> 且零编译错误。
    /// </summary>
    [Test]
    public void PoLocalizationGenerator_CustomNamespace_ShouldCompileWithLocalizationArityAttribute()
    {
        const string enPo = """
            msgid ""
            msgstr ""
            "Language: en\n"

            msgid "ui.greeting"
            msgstr "Hello {0}"
            """;

        var globalOptions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["build_property.GFrameworkLocalizationNamespace"] = "CustomApp.Localization",
        };

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<PoLocalizationGenerator>(
            [("Consumer.cs", "namespace SampleConsumer { public static class Probe { public static string K => CustomApp.Localization.LocalizationKeys.Ui.Greeting; } }")],
            [("localization/en/ui.po", enPo)],
            globalOptions,
            out var outputCompilation);

        var uiGroup = outputCompilation.GetTypeByMetadataName("CustomApp.Localization.LocalizationKeys+Ui");

        Assert.Multiple(() =>
        {
            Assert.That(result.Diagnostics, Is.Empty);
            Assert.That(outputCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(uiGroup, Is.Not.Null);
            Assert.That(ReadLocalizationArity(uiGroup!, "Greeting"), Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证配置 <c>GFrameworkPrimaryThemeFile</c> 且命中对应 <c>.tres</c> 时，
    ///     即使存在多份主题且未配置 <c>project.godot</c> <c>[gui] theme/custom</c>，也能消除 <c>GF_GodotTheme_004</c> 歧义告警。
    /// </summary>
    [Test]
    public void ThemeGenerator_PrimaryThemeProperty_ShouldEliminateGF_GodotTheme_004Ambiguity()
    {
        var globalOptions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["build_property.GFrameworkPrimaryThemeFile"] = "res://presentation/z_primary_theme.tres",
        };

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<GodotThemeMetadataGenerator>(
            [("Stubs.cs", CreateGodotStubs())],
            [
                ("/game/project.godot", "[application]\nconfig/name=\"Sample\"\n"),
                ("/game/presentation/a_secondary_theme.tres", SecondaryThemeTres),
                ("/game/presentation/z_primary_theme.tres", PrimaryThemeTres),
            ],
            globalOptions,
            out var outputCompilation);

        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)["GFramework_Godot_Generated_ThemeMetadata.g.cs"];

        Assert.Multiple(() =>
        {
            Assert.That(outputCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(result.Results.Single().Diagnostics, Is.Empty);
            Assert.That(generated, Does.Contain("PrimaryCard"));
            Assert.That(generated, Does.Not.Contain("SecondaryCard"));
        });
    }

    /// <summary>
    ///     验证 <c>GFrameworkPrimaryThemeFile</c> 优先级高于 <c>project.godot</c> 中的 <c>[gui] theme/custom</c>。
    /// </summary>
    [Test]
    public void ThemeGenerator_PrimaryThemeProperty_ShouldOverrideProjectGodotCustomTheme()
    {
        const string projectFile = """
            [gui]
            theme/custom="res://presentation/a_secondary_theme.tres"
            """;

        var globalOptions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["build_property.GFrameworkPrimaryThemeFile"] = "presentation/z_primary_theme.tres",
        };

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<GodotThemeMetadataGenerator>(
            [("Stubs.cs", CreateGodotStubs())],
            [
                ("/game/project.godot", projectFile),
                ("/game/presentation/a_secondary_theme.tres", SecondaryThemeTres),
                ("/game/presentation/z_primary_theme.tres", PrimaryThemeTres),
            ],
            globalOptions,
            out var outputCompilation);

        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)["GFramework_Godot_Generated_ThemeMetadata.g.cs"];

        Assert.Multiple(() =>
        {
            Assert.That(outputCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(result.Results.Single().Diagnostics, Is.Empty);
            Assert.That(generated, Does.Contain("PrimaryCard"));
            Assert.That(generated, Does.Not.Contain("SecondaryCard"));
        });
    }

    /// <summary>
    ///     验证显式配置的 <c>GFrameworkPrimaryThemeFile</c> 未命中任何 <c>.tres</c> 时发射 <c>GF_GodotTheme_003</c> 且不回退。
    /// </summary>
    [Test]
    public void ThemeGenerator_PrimaryThemeProperty_MissingFile_ShouldEmitGF_GodotTheme_003()
    {
        var globalOptions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["build_property.GFrameworkPrimaryThemeFile"] = "res://presentation/nonexistent.tres",
        };

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<GodotThemeMetadataGenerator>(
            [("Stubs.cs", CreateGodotStubs())],
            [
                ("/game/project.godot", "[application]\nconfig/name=\"Sample\"\n"),
                ("/game/presentation/a_secondary_theme.tres", SecondaryThemeTres),
            ],
            globalOptions,
            out var outputCompilation);

        var diagnostics = result.Results.Single().Diagnostics;
        var generatedMap = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result);

        Assert.Multiple(() =>
        {
            Assert.That(outputCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(diagnostics.Length, Is.EqualTo(1));
            Assert.That(diagnostics[0].Id, Is.EqualTo("GF_GodotTheme_003"));
            Assert.That(diagnostics[0].GetMessage(), Does.Contain("res://presentation/nonexistent.tres"));
            Assert.That(generatedMap, Is.Empty);
        });
    }

    /// <summary>
    ///     验证 <c>GeWuYou.GFramework.Godot.SourceGenerators.targets</c> 暴露 <c>GFrameworkPrimaryThemeFile</c>
    ///     以及默认关闭（opt-in）的 <c>GFrameworkAutoIncludeGodotShaders</c> / <c>GFrameworkAutoIncludeGodotAudioManifests</c>。
    /// </summary>
    [Test]
    public void Targets_ShouldExposePrimaryThemePropertyAndOptInShaderAndAudioManifestSwitches()
    {
        var document = LoadTargetsDocument();
        var ns = document.Root!.Name.Namespace;

        var compilerVisibleProperties = document.Descendants(ns + "CompilerVisibleProperty")
            .Select(static element => element.Attribute("Include")?.Value)
            .ToArray();
        var shadersToggle = document.Descendants(ns + "GFrameworkAutoIncludeGodotShaders").SingleOrDefault();
        var shadersGlob = document.Descendants(ns + "GFrameworkGodotShadersGlob").SingleOrDefault();
        var shadersTarget = FindTarget(document, ns, "GFrameworkEnsureGodotShaderAdditionalFiles");
        var audioToggle = document.Descendants(ns + "GFrameworkAutoIncludeGodotAudioManifests").SingleOrDefault();
        var audioGlob = document.Descendants(ns + "GFrameworkGodotAudioManifestsGlob").SingleOrDefault();
        var audioTarget = FindTarget(document, ns, "GFrameworkEnsureGodotAudioManifestAdditionalFiles");

        Assert.Multiple(() =>
        {
            Assert.That(compilerVisibleProperties, Does.Contain("GFrameworkPrimaryThemeFile"));
            Assert.That(shadersToggle?.Value, Is.EqualTo("false"));
            Assert.That(shadersGlob?.Value, Is.EqualTo("**/*.gdshader"));
            Assert.That(shadersTarget, Is.Not.Null);
            Assert.That(shadersTarget!.Attribute("Condition")?.Value, Does.Contain("GFrameworkAutoIncludeGodotShaders"));
            Assert.That(audioToggle?.Value, Is.EqualTo("false"));
            Assert.That(audioGlob?.Value, Is.EqualTo("**/*audio_manifest*.json"));
            Assert.That(audioTarget, Is.Not.Null);
            Assert.That(audioTarget!.Attribute("Condition")?.Value, Does.Contain("GFrameworkAutoIncludeGodotAudioManifests"));
        });
    }

    private static int ReadLocalizationArity(INamedTypeSymbol groupSymbol, string fieldName)
    {
        var field = groupSymbol.GetMembers(fieldName).OfType<IFieldSymbol>().Single();
        var attr = field.GetAttributes().Single(static a =>
            string.Equals(a.AttributeClass?.Name, "LocalizationArityAttribute", StringComparison.Ordinal));
        return (int)attr.ConstructorArguments[0].Value!;
    }

    private static XElement? FindTarget(XDocument document, XNamespace ns, string name) =>
        document.Descendants(ns + "Target")
            .SingleOrDefault(element => string.Equals(element.Attribute("Name")?.Value, name, StringComparison.Ordinal));

    private static XDocument LoadTargetsDocument()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "GFramework.Godot.SourceGenerators",
                "GeWuYou.GFramework.Godot.SourceGenerators.targets");
            if (File.Exists(candidate))
            {
                return XDocument.Load(candidate);
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("Could not locate GeWuYou.GFramework.Godot.SourceGenerators.targets.");
    }

    private static string CreateGodotStubs() => """
        namespace Godot
        {
            public class Node { }

            public sealed class StringName
            {
                public StringName(string value) => Value = value;
                public string Value { get; }
                public static implicit operator StringName(string value) => new(value);
            }
        }
        """;
}
