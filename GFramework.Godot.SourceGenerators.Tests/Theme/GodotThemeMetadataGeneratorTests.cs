// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.SourceGenerators.Tests.Core;
using GFramework.Godot.SourceGenerators.Theme;

namespace GFramework.Godot.SourceGenerators.Tests.Theme;

/// <summary>
///     验证 <see cref="GodotThemeMetadataGenerator" /> 从 Godot <c>Theme</c> <c>.tres</c> 资源生成强类型主题变体与设计令牌常量的行为。
/// </summary>
[TestFixture]
[Category("Generator")]
public sealed class GodotThemeMetadataGeneratorTests
{
    private const string SampleThemeTres = """
        [gd_resource type="Theme" format=3]

        [resource]
        PrimaryButton/base_type = &"Button"
        PanelElevated/base_type = &"PanelContainer"
        SettingsPageMargin/base_type = &"MarginContainer"
        ThemeTokens/colors/surface = Color(0.1, 0.12, 0.16, 1)
        ThemeTokens/colors/border_focused = Color(0.8, 0.85, 0.95, 1)
        ThemeTokens/constants/padding_md = 14
        ThemeTokens/constants/border_width = 2
        ThemeTokens/font_sizes/font_size_body = 16
        ThemeTokens/font_sizes/font_size_title = 26
        """;

    /// <summary>
    ///     验证生成器为包含 <c>Godot.StringName</c> 的项目发射强类型 <c>StringName</c> 变体、颜色、常量与字号令牌。
    /// </summary>
    [Test]
    public void Run_Should_Generate_ThemeVariations_And_Tokens_With_StringName()
    {
        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<GodotThemeMetadataGenerator>(
            [("Stubs.cs", CreateGodotStubs(includeStringName: true))],
            [("presentation/game_theme.tres", SampleThemeTres)],
            out var outputCompilation);

        var compileErrors = outputCompilation.GetDiagnostics()
            .Where(static d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)["GFramework_Godot_Generated_ThemeMetadata.g.cs"];

        Assert.Multiple(() =>
        {
            Assert.That(result.Results.Single().Diagnostics, Is.Empty);
            Assert.That(compileErrors, Is.Empty);
            Assert.That(generated, Does.Contain("public static partial class ThemeVariations"));
            Assert.That(generated, Does.Contain("public const string PrimaryButtonName = \"PrimaryButton\";"));
            Assert.That(generated, Does.Contain("public static readonly global::Godot.StringName PrimaryButton = new(PrimaryButtonName);"));
            Assert.That(generated, Does.Contain("public static readonly global::Godot.StringName PanelElevated = new(PanelElevatedName);"));
            Assert.That(generated, Does.Contain("public static partial class ThemeColors"));
            Assert.That(generated, Does.Contain("public static readonly global::Godot.StringName BorderFocused = new(BorderFocusedName);"));
            Assert.That(generated, Does.Contain("public static partial class ThemeConstants"));
            Assert.That(generated, Does.Contain("public static readonly global::Godot.StringName PaddingMd = new(PaddingMdName);"));
            Assert.That(generated, Does.Contain("public static partial class ThemeFontSizes"));
            Assert.That(generated, Does.Contain("public static readonly global::Godot.StringName FontSizeBody = new(FontSizeBodyName);"));
        });
    }

    /// <summary>
    ///     验证存在多份 <c>Theme</c> 资源时优先匹配 <c>project.godot</c> 的 <c>[gui] theme/custom</c> 路径并忽略非 Theme 的 <c>.tres</c> 文件。
    /// </summary>
    [Test]
    public void Run_Should_Select_Project_CustomTheme_And_Ignore_NonTheme_Tres()
    {
        const string projectFile = """
            [gui]
            theme/custom="res://presentation/z_primary_theme.tres"
            """;

        const string audioBusTres = """
            [gd_resource type="AudioBusLayout" format=3]

            [resource]
            bus/1/name = &"Bgm"
            """;

        const string decoyTheme = """
            [gd_resource type="Theme" format=3]

            [resource]
            DecoyButton/base_type = &"Button"
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<GodotThemeMetadataGenerator>(
            [("Stubs.cs", CreateGodotStubs(includeStringName: true))],
            [
                ("project.godot", projectFile),
                ("default_bus_layout.tres", audioBusTres),
                ("presentation/a_decoy_theme.tres", decoyTheme),
                ("presentation/z_primary_theme.tres", SampleThemeTres),
            ],
            out var outputCompilation);

        var compileErrors = outputCompilation.GetDiagnostics()
            .Where(static d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)["GFramework_Godot_Generated_ThemeMetadata.g.cs"];

        Assert.Multiple(() =>
        {
            Assert.That(result.Results.Single().Diagnostics, Is.Empty);
            Assert.That(compileErrors, Is.Empty);
            Assert.That(generated, Does.Contain("PrimaryButton"));
            Assert.That(generated, Does.Not.Contain("DecoyButton"));
        });
    }

    /// <summary>
    ///     验证不同原始名称规范化到同一标识符时报告 <c>GF_GodotTheme_001</c> 并追加稳定数字后缀。
    /// </summary>
    [Test]
    public void Run_Should_Report_Diagnostic_On_Identifier_Collision()
    {
        const string collidingTheme = """
            [gd_resource type="Theme" format=3]

            [resource]
            primary_btn/base_type = &"Button"
            primary-btn/base_type = &"Button"
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<GodotThemeMetadataGenerator>(
            [("Stubs.cs", CreateGodotStubs(includeStringName: true))],
            [("presentation/theme.tres", collidingTheme)],
            out var outputCompilation);

        var compileErrors = outputCompilation.GetDiagnostics()
            .Where(static d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var diagnostics = result.Results.Single().Diagnostics;
        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)["GFramework_Godot_Generated_ThemeMetadata.g.cs"];

        Assert.Multiple(() =>
        {
            Assert.That(compileErrors, Is.Empty);
            Assert.That(diagnostics.Any(static d => string.Equals(d.Id, "GF_GodotTheme_001", StringComparison.Ordinal)), Is.True);
            Assert.That(generated, Does.Contain("PrimaryBtn"));
            Assert.That(generated, Does.Contain("PrimaryBtn_2"));
        });
    }

    /// <summary>
    ///     验证 <c>project.godot</c> 显式配置了不存在于 <c>AdditionalFiles</c> 的主题时报告 <c>GF_GodotTheme_003</c> 且不静默回退至无关主题。
    /// </summary>
    [Test]
    public void Run_Should_Report_Diagnostic_When_Configured_Theme_Not_Found()
    {
        const string projectFile = """
            [gui]
            theme/custom="res://addons/custom/missing_theme.tres"
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<GodotThemeMetadataGenerator>(
            [("Stubs.cs", CreateGodotStubs(includeStringName: true))],
            [
                ("project.godot", projectFile),
                ("presentation/unrelated_theme.tres", SampleThemeTres),
            ],
            out var outputCompilation);

        var compileErrors = outputCompilation.GetDiagnostics()
            .Where(static d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var diagnostics = result.Results.Single().Diagnostics;
        var generatedMap = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result);

        Assert.Multiple(() =>
        {
            Assert.That(compileErrors, Is.Empty);
            Assert.That(diagnostics.Any(static d => string.Equals(d.Id, "GF_GodotTheme_003", StringComparison.Ordinal)), Is.True);
            Assert.That(generatedMap.ContainsKey("GFramework_Godot_Generated_ThemeMetadata.g.cs"), Is.False);
        });
    }

    /// <summary>
    ///     验证按 <c>project.godot</c> 所在目录精确解析 <c>res://</c> 路径、忽略字符串外行尾注释并支持带引号的 <c>.tres</c> 属性键。
    /// </summary>
    [Test]
    public void Run_Should_Match_ProjectDir_Exact_Path_Strip_Trailing_Comment_And_Decode_Quoted_Keys()
    {
        const string projectFile = """
            [gui]
            theme/custom="res://theme.tres" ; primary theme
            """;

        const string quotedTheme = """
            [gd_resource type="Theme" format=3]

            [resource]
            "PrimaryButton/base_type" = &"Button"
            "ThemeTokens/colors/surface" = Color(0.1, 0.12, 0.16, 1)
            """;

        const string archiveDecoy = """
            [gd_resource type="Theme" format=3]

            [resource]
            ArchiveDecoy/base_type = &"Button"
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<GodotThemeMetadataGenerator>(
            [("Stubs.cs", CreateGodotStubs(includeStringName: true))],
            [
                ("/game/project.godot", projectFile),
                ("/game/archive/theme.tres", archiveDecoy),
                ("/game/theme.tres", quotedTheme),
            ],
            out var outputCompilation);

        var compileErrors = outputCompilation.GetDiagnostics()
            .Where(static d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)["GFramework_Godot_Generated_ThemeMetadata.g.cs"];

        Assert.Multiple(() =>
        {
            Assert.That(result.Results.Single().Diagnostics, Is.Empty);
            Assert.That(compileErrors, Is.Empty);
            Assert.That(generated, Does.Contain("PrimaryButton"));
            Assert.That(generated, Does.Contain("Surface"));
            Assert.That(generated, Does.Not.Contain("ArchiveDecoy"));
        });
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
}
