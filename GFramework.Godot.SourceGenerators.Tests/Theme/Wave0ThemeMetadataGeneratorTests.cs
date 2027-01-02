// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using System.IO;
using System.Text;
using GFramework.Godot.SourceGenerators.Tests.Core;
using GFramework.Godot.SourceGenerators.Theme;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Godot.SourceGenerators.Tests.Theme;

/// <summary>
///     验证 <see cref="GodotThemeMetadataGenerator" /> 在空主题列表诊断、多主题未配置歧义告警以及
///     <c>UiTypography</c>/<c>UiFonts</c> 与 <c>ThemeFonts</c> 代码生成场景下的回归与扩展契约。
/// </summary>
[TestFixture]
[Category("Generator")]
public sealed class Wave0ThemeMetadataGeneratorTests
{
    private const string PrimaryThemeTres = """
        [gd_resource type="Theme" format=3]

        [resource]
        PrimaryButton/base_type = &"Button"
        ThemeTokens/colors/surface = Color(0.1, 0.12, 0.16, 1)
        """;

    private const string SecondaryThemeTres = """
        [gd_resource type="Theme" format=3]

        [resource]
        SecondaryBadge/base_type = &"PanelContainer"
        ThemeTokens/colors/accent = Color(0.9, 0.6, 0.2, 1)
        """;

    private const string TypographyAndFontsThemeTres = """
        [gd_resource type="Theme" format=3]

        [resource]
        UiTypography/colors/ink_primary = Color(0.95, 0.96, 0.98, 1)
        UiTypography/constants/line_spacing = 4
        UiTypography/font_sizes/body = 16
        UiTypography/font_sizes/hero_title = 42
        UiFonts/fonts/body = ExtResource("1_font_body")
        UiFonts/fonts/display = ExtResource("2_font_display")
        UiFonts/fonts/numeric_mono = ExtResource("3_font_numeric")
        Button/fonts/font = ExtResource("1_font_body")
        """;

    private const string TypographyConsumerSource = """
        using GFramework.Godot.Generated;

        namespace SampleConsumer
        {
            public static class TypographyUsage
            {
                public static string ReadDisplayFontName() => ThemeFonts.DisplayName;
                public static Godot.StringName ReadDisplayFont() => ThemeFonts.Display;
                public static Godot.StringName ReadHeroSize() => ThemeFontSizes.HeroTitle;
                public static int CountFonts() => ThemeFonts.All.Count;
            }
        }
        """;

    private static readonly Lazy<ImmutableArray<MetadataReference>> MinimalRuntimeReferences =
        new(BuildMinimalRuntimeReferences, LazyThreadSafetyMode.PublicationOnly);

    /// <summary>
    ///     验证 <c>project.godot</c> 配置了 <c>[gui] theme/custom</c> 但 <c>AdditionalFiles</c> 中不存在任何
    ///     <c>.tres</c> 资源时，仍会发射 <c>GF_GodotTheme_003</c> 诊断且不生成源码。
    /// </summary>
    [Test]
    public void Run_Should_Report_GF_GodotTheme_003_When_Configured_Theme_Has_No_Tres_Files()
    {
        const string projectFile = """
            [gui]
            theme/custom="res://presentation/missing_theme.tres"
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<GodotThemeMetadataGenerator>(
            [("Stubs.cs", CreateGodotStubs(includeStringName: true))],
            [("project.godot", projectFile)],
            out var outputCompilation);

        var compileErrors = outputCompilation.GetDiagnostics()
            .Where(static d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var diagnostics = result.Results.Single().Diagnostics;
        var generatedMap = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result);

        Assert.Multiple(() =>
        {
            Assert.That(compileErrors, Is.Empty);
            Assert.That(diagnostics.Length, Is.EqualTo(1));
            Assert.That(diagnostics[0].Id, Is.EqualTo("GF_GodotTheme_003"));
            Assert.That(diagnostics[0].Severity, Is.EqualTo(DiagnosticSeverity.Warning));
            Assert.That(diagnostics[0].GetMessage(), Does.Contain("res://presentation/missing_theme.tres"));
            Assert.That(generatedMap, Is.Empty);
        });
    }

    /// <summary>
    ///     验证 <c>AdditionalFiles</c> 仅包含非 <c>Theme</c> 的 <c>.tres</c> 资源且配置了 <c>theme/custom</c> 时，
    ///     发射 <c>GF_GodotTheme_003</c> 诊断而不静默跳过。
    /// </summary>
    [Test]
    public void Run_Should_Report_GF_GodotTheme_003_When_Only_NonTheme_Tres_Exists()
    {
        const string projectFile = """
            [gui]
            theme/custom="res://presentation/missing_theme.tres"
            """;

        const string audioBusTres = """
            [gd_resource type="AudioBusLayout" format=3]

            [resource]
            bus/1/name = &"Music"
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<GodotThemeMetadataGenerator>(
            [("Stubs.cs", CreateGodotStubs(includeStringName: true))],
            [
                ("project.godot", projectFile),
                ("default_bus_layout.tres", audioBusTres),
            ],
            out var outputCompilation);

        var diagnostics = result.Results.Single().Diagnostics;
        var generatedMap = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result);

        Assert.Multiple(() =>
        {
            Assert.That(outputCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(diagnostics.Any(static d => string.Equals(d.Id, "GF_GodotTheme_003", StringComparison.Ordinal)), Is.True);
            Assert.That(generatedMap, Is.Empty);
        });
    }

    /// <summary>
    ///     验证非 Godot 编译上下文（缺少 <c>Godot.Node</c>）下即使存在 <c>theme/custom</c> 配置也不会误报 <c>GF_GodotTheme_003</c>。
    /// </summary>
    [Test]
    public void Run_Should_Not_Report_GF_GodotTheme_003_When_GodotNode_Is_Absent()
    {
        const string projectFile = """
            [gui]
            theme/custom="res://presentation/missing_theme.tres"
            """;

        var result = RunWithMinimalReferences(
            [("Empty.cs", "namespace Demo { public sealed class Placeholder { } }")],
            [("project.godot", projectFile)],
            out var outputCompilation);

        Assert.Multiple(() =>
        {
            Assert.That(outputCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(result.Results.Single().Diagnostics, Is.Empty);
            Assert.That(AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result), Is.Empty);
        });
    }

    /// <summary>
    ///     验证未配置 <c>[gui] theme/custom</c> 且存在多份 <c>Theme</c> <c>.tres</c> 资源时，
    ///     发射 <c>GF_GodotTheme_004</c> 歧义告警并仍按路径字典序确定性生成首个主题的常量。
    /// </summary>
    [Test]
    public void Run_Should_Report_GF_GodotTheme_004_When_Multiple_Themes_Exist_Without_Configuration()
    {
        const string projectWithoutTheme = """
            [application]
            config/name="SampleApp"
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<GodotThemeMetadataGenerator>(
            [("Stubs.cs", CreateGodotStubs(includeStringName: true))],
            [
                ("project.godot", projectWithoutTheme),
                ("presentation/z_secondary_theme.tres", SecondaryThemeTres),
                ("presentation/a_primary_theme.tres", PrimaryThemeTres),
            ],
            out var outputCompilation);

        var compileErrors = outputCompilation.GetDiagnostics()
            .Where(static d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var diagnostics = result.Results.Single().Diagnostics;
        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)["GFramework_Godot_Generated_ThemeMetadata.g.cs"];

        Assert.Multiple(() =>
        {
            Assert.That(compileErrors, Is.Empty);
            Assert.That(diagnostics.Length, Is.EqualTo(1));
            Assert.That(diagnostics[0].Id, Is.EqualTo("GF_GodotTheme_004"));
            Assert.That(diagnostics[0].Severity, Is.EqualTo(DiagnosticSeverity.Warning));
            Assert.That(diagnostics[0].GetMessage(), Does.Contain("presentation/a_primary_theme.tres"));
            Assert.That(diagnostics[0].GetMessage(), Does.Contain("presentation/z_secondary_theme.tres"));
            Assert.That(generated, Does.Contain("PrimaryButton"));
            Assert.That(generated, Does.Not.Contain("SecondaryBadge"));
        });
    }

    /// <summary>
    ///     验证 <c>UiTypography</c> 与 <c>UiFonts</c> 令牌命名空间被正确识别，并生成强类型 <c>ThemeFonts</c>、
    ///     <c>ThemeFontSizes</c>、<c>ThemeColors</c> 与 <c>ThemeConstants</c> 常量且忽略普通控件覆写。
    /// </summary>
    [Test]
    public void Run_Should_Generate_ThemeFonts_And_Extract_UiTypography_And_UiFonts_Tokens()
    {
        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<GodotThemeMetadataGenerator>(
            [
                ("Stubs.cs", CreateGodotStubs(includeStringName: true)),
                ("Consumer.cs", TypographyConsumerSource),
            ],
            [("presentation/ui_theme.tres", TypographyAndFontsThemeTres)],
            out var outputCompilation);

        var compileErrors = outputCompilation.GetDiagnostics()
            .Where(static d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)["GFramework_Godot_Generated_ThemeMetadata.g.cs"];

        Assert.Multiple(() =>
        {
            Assert.That(result.Results.Single().Diagnostics, Is.Empty);
            Assert.That(compileErrors, Is.Empty);
            Assert.That(generated, Does.Contain("public static partial class ThemeColors"));
            Assert.That(generated, Does.Contain("public static readonly global::Godot.StringName InkPrimary = new(InkPrimaryName);"));
            Assert.That(generated, Does.Contain("public static partial class ThemeConstants"));
            Assert.That(generated, Does.Contain("public static readonly global::Godot.StringName LineSpacing = new(LineSpacingName);"));
            Assert.That(generated, Does.Contain("public static partial class ThemeFontSizes"));
            Assert.That(generated, Does.Contain("public static readonly global::Godot.StringName Body = new(BodyName);"));
            Assert.That(generated, Does.Contain("public static readonly global::Godot.StringName HeroTitle = new(HeroTitleName);"));
            Assert.That(generated, Does.Contain("public static partial class ThemeFonts"));
            Assert.That(generated, Does.Contain("public const string DisplayName = \"display\";"));
            Assert.That(generated, Does.Contain("public static readonly global::Godot.StringName Display = new(DisplayName);"));
            Assert.That(generated, Does.Contain("public static readonly global::Godot.StringName NumericMono = new(NumericMonoName);"));
            Assert.That(generated, Does.Not.Contain("public const string FontName = \"font\";"));
        });
    }

    /// <summary>
    ///     验证仅包含字体令牌的 <c>Theme</c> 资源在无 <c>Godot.StringName</c> 时退化为 <c>const string</c> 并正确处理标识符冲突；
    ///     无字体条目时不生成空的 <c>ThemeFonts</c> 类型。
    /// </summary>
    [Test]
    public void Run_Should_Handle_FontOnly_Theme_Collisions_And_Omit_ThemeFonts_When_Empty()
    {
        const string fontOnlyTheme = """
            [gd_resource type="Theme" format=3]

            [resource]
            UiFonts/fonts/ui_body = ExtResource("1")
            UiFonts/fonts/ui-body = ExtResource("2")
            """;

        var fontOnlyResult = RunWithMinimalReferences(
            [("Stubs.cs", CreateGodotStubs(includeStringName: false))],
            [("presentation/fonts_only.tres", fontOnlyTheme)],
            out var fontOnlyCompilation);

        var fontOnlyGenerated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(fontOnlyResult)["GFramework_Godot_Generated_ThemeMetadata.g.cs"];
        var fontOnlyDiagnostics = fontOnlyResult.Results.Single().Diagnostics;

        const string fontSizeOnlyTheme = """
            [gd_resource type="Theme" format=3]

            [resource]
            UiTypography/font_sizes/caption = 14
            """;

        var noFontsResult = AdditionalTextGeneratorTestDriver.RunAndCompile<GodotThemeMetadataGenerator>(
            [("Stubs.cs", CreateGodotStubs(includeStringName: true))],
            [("presentation/typography_only.tres", fontSizeOnlyTheme)],
            out var noFontsCompilation);

        var noFontsGenerated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(noFontsResult)["GFramework_Godot_Generated_ThemeMetadata.g.cs"];

        Assert.Multiple(() =>
        {
            Assert.That(fontOnlyCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(fontOnlyDiagnostics.Any(static d => string.Equals(d.Id, "GF_GodotTheme_002", StringComparison.Ordinal)), Is.True);
            Assert.That(fontOnlyGenerated, Does.Contain("public static partial class ThemeFonts"));
            Assert.That(fontOnlyGenerated, Does.Contain("public const string UiBody = UiBodyName;"));
            Assert.That(fontOnlyGenerated, Does.Contain("public const string UiBody_2 = UiBody_2Name;"));
            Assert.That(noFontsCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(noFontsResult.Results.Single().Diagnostics, Is.Empty);
            Assert.That(noFontsGenerated, Does.Contain("public static partial class ThemeFontSizes"));
            Assert.That(noFontsGenerated, Does.Not.Contain("ThemeFonts"));
        });
    }

    private static GeneratorDriverRunResult RunWithMinimalReferences(
        IReadOnlyList<(string Path, string Source)> sources,
        IReadOnlyList<(string Path, string Content)> additionalFiles,
        out Compilation outputCompilation)
    {
        SyntaxTree[] trees =
        [
            .. sources.Select(static item => CSharpSyntaxTree.ParseText(item.Source, path: item.Path)),
        ];
        var compilation = CSharpCompilation.Create(
            "Wave0ThemeMetadataMinimalTests",
            trees,
            MinimalRuntimeReferences.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        ImmutableArray<AdditionalText> additionalTexts =
        [
            .. additionalFiles.Select(static item => (AdditionalText)new MinimalAdditionalText(item.Path, item.Content)),
        ];

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new GodotThemeMetadataGenerator().AsSourceGenerator()],
            additionalTexts: additionalTexts,
            parseOptions: (CSharpParseOptions)trees[0].Options);

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out outputCompilation, out _);
        return driver.GetRunResult();
    }

    private static ImmutableArray<MetadataReference> BuildMinimalRuntimeReferences()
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
            "netstandard.dll",
        };

        return
        [
            .. trustedAssemblies
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                .Where(path => requiredNames.Contains(Path.GetFileName(path)))
                .Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path)),
        ];
    }

    private static string CreateGodotStubs(bool includeStringName)
    {
        var stringNameStub = includeStringName
            ? """
              public sealed class StringName
              {
                  public StringName(string value) => Value = value;
                  public string Value { get; }
                  public static implicit operator StringName(string value) => new(value);
              }
              """
            : string.Empty;

        return $$"""
            namespace Godot
            {
                public class Node { }
                {{stringNameStub}}
            }
            """;
    }

    private sealed class MinimalAdditionalText(string path, string content) : AdditionalText
    {
        private readonly SourceText _text = SourceText.From(content, Encoding.UTF8);

        public override string Path { get; } = path;

        public override SourceText GetText(CancellationToken cancellationToken = default) => _text;
    }
}
