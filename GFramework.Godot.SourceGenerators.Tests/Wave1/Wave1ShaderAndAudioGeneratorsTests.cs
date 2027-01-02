// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using System.IO;
using System.Text;
using GFramework.Godot.SourceGenerators.Audio;
using GFramework.Godot.SourceGenerators.Shaders;
using GFramework.Godot.SourceGenerators.Tests.Core;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Godot.SourceGenerators.Tests.Wave1;

/// <summary>
///     验证 Wave 1 新增的 <see cref="GodotShaderMetadataGenerator" /> 与 <see cref="AudioManifestGenerator" />
///     的解析过滤、冲突消歧、降级兼容、增量缓存与真实消费端编译契约。
/// </summary>
[TestFixture]
[Category("Generator")]
public sealed class Wave1ShaderAndAudioGeneratorsTests
{
    private const string SampleOutlineShader = """
        shader_type canvas_item;
        #include "res://shaders/common.gdshaderinc"

        // uniform float commented_out = 1.0;
        /*
         * uniform vec4 block_commented : source_color;
         */
        group_uniforms visual_settings;
        uniform vec4 outline_color : source_color = vec4(1.0, 0.8, 0.2, 1.0);
        uniform lowp float intensity : hint_range(0.0, 1.0) = 0.5;
        global uniform float global_time_scale = 1.0;
        instance uniform int[4] palette_indices;
        uniform sampler2D noise_tex : repeat_enable, filter_linear;

        void fragment() {
            // Local statements inside braces must not be mistaken for uniforms.
            float ignored = intensity;
            COLOR = outline_color * ignored;
        }

        uniform float post_func_fade :
            hint_range(0.0, 1.0) = 0.25;
        """;

    private const string SampleAudioManifestJson = """
        {
          "schemaVersion": 1,
          "sampleRate": 44100,
          "cues": [
            { "cueId": "ui.click", "variants": ["res://audio/ui_click.wav"] },
            { "id": "combat.hit_heavy", "variants": ["res://audio/hit_1.wav", "res://audio/hit_2.wav"] }
          ],
          "bgm": [
            { "trackId": "bgm.title_theme", "paths": ["res://audio/bgm_title.ogg"] },
            { "id": "bgm.boss_phase", "paths": ["res://audio/bgm_boss.ogg"] }
          ],
          "ambient": [
            { "trackId": "amb.wind_loop", "path": "res://audio/amb_wind.ogg" }
          ]
        }
        """;

    private static readonly Lazy<ImmutableArray<MetadataReference>> MinimalRuntimeReferences =
        new(BuildMinimalRuntimeReferences, LazyThreadSafetyMode.PublicationOnly);

    /// <summary>
    ///     验证 <see cref="GodotShaderMetadataGenerator" /> 解析多种 GLSL uniform 声明、忽略注释与函数体，
    ///     生成强类型 <c>ShaderParams</c>（含 <c>ResourcePath</c>、<c>StringName</c>、<c>*Name</c> 与 <c>AllUniforms</c>）并编译通过。
    /// </summary>
    [Test]
    public void ShaderGenerator_ShouldEmitTypedShaderParamsAndCompileConsumer()
    {
        const string consumerSource = """
            using GFramework.Godot.Generated;

            namespace SampleConsumer
            {
                public static class ShaderUsage
                {
                    public static string GetPath() => ShaderParams.Outline.ResourcePath;
                    public static Godot.StringName GetColorParam() => ShaderParams.Outline.OutlineColor;
                    public static string GetNoiseName() => ShaderParams.Outline.NoiseTexName;
                    public static int GetUniformCount() => ShaderParams.Outline.AllUniforms.Count;
                }
            }
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<GodotShaderMetadataGenerator>(
            [
                ("Stubs.cs", CreateGodotStubs(includeStringName: true)),
                ("Consumer.cs", consumerSource),
            ],
            [
                ("/game/project.godot", "[application]\nconfig/name=\"Sample\"\n"),
                ("/game/shaders/outline.gdshader", SampleOutlineShader),
            ],
            out var outputCompilation);

        var compileErrors = GetCompileErrors(outputCompilation);
        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)["GFramework_Godot_Generated_ShaderParams.g.cs"];

        Assert.Multiple(() =>
        {
            Assert.That(result.Results.Single().Diagnostics, Is.Empty);
            Assert.That(compileErrors, Is.Empty);
            Assert.That(generated, Does.Contain("public static partial class ShaderParams"));
            Assert.That(generated, Does.Contain("public static partial class Outline"));
            Assert.That(generated, Does.Contain("public const string ResourcePath = \"res://shaders/outline.gdshader\";"));
            Assert.That(generated, Does.Contain("public const string OutlineColorName = \"outline_color\";"));
            Assert.That(generated, Does.Contain("public static readonly global::Godot.StringName OutlineColor = new(OutlineColorName);"));
            Assert.That(generated, Does.Contain("public static readonly global::Godot.StringName Intensity = new(IntensityName);"));
            Assert.That(generated, Does.Contain("public static readonly global::Godot.StringName GlobalTimeScale = new(GlobalTimeScaleName);"));
            Assert.That(generated, Does.Contain("public static readonly global::Godot.StringName PaletteIndices = new(PaletteIndicesName);"));
            Assert.That(generated, Does.Contain("public static readonly global::Godot.StringName NoiseTex = new(NoiseTexName);"));
            Assert.That(generated, Does.Contain("public static readonly global::Godot.StringName PostFuncFade = new(PostFuncFadeName);"));
            Assert.That(generated, Does.Not.Contain("CommentedOut"));
            Assert.That(generated, Does.Not.Contain("BlockCommented"));
            Assert.That(generated, Does.Not.Contain("VisualSettings"));
            Assert.That(generated, Does.Not.Contain("FilterLinear"));
        });
    }

    /// <summary>
    ///     验证无 <c>Godot.StringName</c> 时 uniform 常量安全降级为 <c>const string</c>，
    ///     且单个着色器内 uniform 标识符冲突会追加稳定数字后缀并发射 <c>GF_GodotShader_002</c>。
    /// </summary>
    [Test]
    public void ShaderGenerator_ShouldFallbackToConstStringAndDisambiguateUniformCollisions()
    {
        const string collidingUniformShader = """
            shader_type canvas_item;
            uniform float tint_color = 1.0;
            uniform float tintColor = 0.5;
            """;

        var result = RunWithMinimalReferences<GodotShaderMetadataGenerator>(
            [("Stubs.cs", CreateGodotStubs(includeStringName: false))],
            [("shaders/flash.gdshader", collidingUniformShader)],
            out var outputCompilation);

        var diagnostics = result.Results.Single().Diagnostics;
        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)["GFramework_Godot_Generated_ShaderParams.g.cs"];

        Assert.Multiple(() =>
        {
            Assert.That(GetCompileErrors(outputCompilation), Is.Empty);
            Assert.That(diagnostics.Any(static d => string.Equals(d.Id, "GF_GodotShader_002", StringComparison.Ordinal)), Is.True);
            Assert.That(generated, Does.Contain("public const string TintColor = TintColorName;"));
            Assert.That(generated, Does.Contain("public const string TintColor_2 = TintColor_2Name;"));
        });
    }

    /// <summary>
    ///     验证跨目录同名 <c>.gdshader</c> 按相对路径前缀消歧并发射 <c>GF_GodotShader_001</c>，
    ///     同时消费端可以无歧义引用消歧后的类与各自 <c>ResourcePath</c>。
    /// </summary>
    [Test]
    public void ShaderGenerator_ShouldDisambiguateCrossDirectorySameNameShadersAndEmitGF_GodotShader_001()
    {
        const string uiBlur = "shader_type canvas_item;\nuniform float blur_radius = 4.0;\n";
        const string vfxBlur = "shader_type canvas_item;\nuniform float blur_strength = 2.0;\n";
        const string consumerSource = """
            using GFramework.Godot.Generated;

            namespace SampleConsumer
            {
                public static class BlurConsumer
                {
                    public static string ReadPaths() =>
                        ShaderParams.ShadersUiBlur.ResourcePath + "|" + ShaderParams.ShadersVfxBlur.ResourcePath;
                }
            }
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<GodotShaderMetadataGenerator>(
            [
                ("Stubs.cs", CreateGodotStubs(includeStringName: true)),
                ("Consumer.cs", consumerSource),
            ],
            [
                ("/game/project.godot", "[application]\nconfig/name=\"Sample\"\n"),
                ("/game/shaders/ui/blur.gdshader", uiBlur),
                ("/game/shaders/vfx/blur.gdshader", vfxBlur),
            ],
            out var outputCompilation);

        var diagnostics = result.Results.Single().Diagnostics;
        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)["GFramework_Godot_Generated_ShaderParams.g.cs"];

        Assert.Multiple(() =>
        {
            Assert.That(GetCompileErrors(outputCompilation), Is.Empty);
            Assert.That(diagnostics.Count(static d => string.Equals(d.Id, "GF_GodotShader_001", StringComparison.Ordinal)), Is.EqualTo(2));
            Assert.That(diagnostics.All(static d => d.Severity == DiagnosticSeverity.Warning), Is.True);
            Assert.That(generated, Does.Contain("public static partial class ShadersUiBlur"));
            Assert.That(generated, Does.Contain("public static partial class ShadersVfxBlur"));
            Assert.That(generated, Does.Contain("\"res://shaders/ui/blur.gdshader\""));
            Assert.That(generated, Does.Contain("\"res://shaders/vfx/blur.gdshader\""));
        });
    }

    /// <summary>
    ///     验证 <see cref="AudioManifestGenerator" /> 解析标准音频清单并生成 <c>AudioCues</c> 全部常量与列表，
    ///     同时消费端能够直接编译引用。
    /// </summary>
    [Test]
    public void AudioManifestGenerator_ShouldEmitTypedAudioCuesAndCompileConsumer()
    {
        const string consumerSource = """
            using GFramework.Godot.Generated;

            namespace SampleConsumer
            {
                public static class AudioUsage
                {
                    public static string Summary() =>
                        $"{AudioCues.ManifestResPath}|{AudioCues.Sfx.UiClick}|{AudioCues.Bgm.BgmTitleTheme}|{AudioCues.Ambient.AmbWindLoop}|{AudioCues.AllSfx.Count}|{AudioCues.AllBgm.Count}|{AudioCues.AllAmbient.Count}";
                }
            }
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<AudioManifestGenerator>(
            [("Consumer.cs", consumerSource)],
            [
                ("/game/project.godot", "[application]\nconfig/name=\"Sample\"\n"),
                ("/game/assets/audio/audio_manifest.json", SampleAudioManifestJson),
            ],
            out var outputCompilation);

        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)["GFramework_Godot_Generated_AudioCues.g.cs"];

        Assert.Multiple(() =>
        {
            Assert.That(result.Results.Single().Diagnostics, Is.Empty);
            Assert.That(GetCompileErrors(outputCompilation), Is.Empty);
            Assert.That(generated, Does.Contain("public const string ManifestResPath = \"res://assets/audio/audio_manifest.json\";"));
            Assert.That(generated, Does.Contain("public const string UiClick = \"ui.click\";"));
            Assert.That(generated, Does.Contain("public const string CombatHitHeavy = \"combat.hit_heavy\";"));
            Assert.That(generated, Does.Contain("public const string BgmTitleTheme = \"bgm.title_theme\";"));
            Assert.That(generated, Does.Contain("public const string BgmBossPhase = \"bgm.boss_phase\";"));
            Assert.That(generated, Does.Contain("public const string AmbWindLoop = \"amb.wind_loop\";"));
            Assert.That(generated, Does.Contain("AllSfx"));
            Assert.That(generated, Does.Contain("AllBgm"));
            Assert.That(generated, Does.Contain("AllAmbient"));
        });
    }

    /// <summary>
    ///     验证含首尾空白的原始音频标识保留未裁剪常量值以与运行期 <c>AudioCueCatalog</c> 精确查找一致，
    ///     仅对生成的 C# 成员标识符执行归一化。
    /// </summary>
    [Test]
    public void AudioManifestGenerator_ShouldPreserveVerbatimRawCueIdWhileSanitizingIdentifier()
    {
        const string paddedManifest = """
            {
              "schemaVersion": 1,
              "cues": [
                { "cueId": " ui.click " }
              ],
              "bgm": [
                { "trackId": " bgm.menu " }
              ]
            }
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<AudioManifestGenerator>(
            [("Empty.cs", "namespace SampleConsumer { public sealed class Empty { } }")],
            [("audio/padded_audio_manifest.json", paddedManifest)],
            out var outputCompilation);

        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)["GFramework_Godot_Generated_AudioCues.g.cs"];

        Assert.Multiple(() =>
        {
            Assert.That(result.Results.Single().Diagnostics, Is.Empty);
            Assert.That(GetCompileErrors(outputCompilation), Is.Empty);
            Assert.That(generated, Does.Contain("public const string UiClick = \" ui.click \";"));
            Assert.That(generated, Does.Contain("public const string BgmMenu = \" bgm.menu \";"));
        });
    }

    /// <summary>
    ///     验证 <see cref="AudioManifestGenerator" /> 严格过滤非音频清单 JSON（规则表、美术清单及缺少
    ///     <c>schemaVersion</c> 或 <c>cues</c>/<c>bgm</c>/<c>ambient</c> 字段的文件），不产生任何误扫输出或诊断。
    /// </summary>
    [Test]
    public void AudioManifestGenerator_ShouldIgnoreNonAudioAndIncompleteJsonFiles()
    {
        const string rulesJson = """{ "schemaVersion": 1, "cues": [{ "id": "should_ignore" }] }""";
        const string artManifestJson = """{ "schemaVersion": 1, "assets": [{ "id": "hero" }] }""";
        const string missingSchemaAudioManifest = """{ "cues": [{ "cueId": "ui.click" }] }""";
        const string missingSectionsAudioManifest = """{ "schemaVersion": 1, "notes": "placeholder" }""";

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<AudioManifestGenerator>(
            [("Empty.cs", "namespace SampleConsumer { public sealed class Empty { } }")],
            [
                ("data/rules.json", rulesJson),
                ("art/art_manifest.json", artManifestJson),
                ("audio/bad_audio_manifest.json", missingSchemaAudioManifest),
                ("audio/empty_audio_manifest.json", missingSectionsAudioManifest),
            ],
            out var outputCompilation);

        Assert.Multiple(() =>
        {
            Assert.That(GetCompileErrors(outputCompilation), Is.Empty);
            Assert.That(result.Results.Single().Diagnostics, Is.Empty);
            Assert.That(AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result), Is.Empty);
        });
    }

    /// <summary>
    ///     验证同分区音效标识符冲突时按确定性数字后缀消歧并发射 <c>GF_GodotAudio_001</c>。
    /// </summary>
    [Test]
    public void AudioManifestGenerator_ShouldDisambiguateCollisionsAndEmitGF_GodotAudio_001()
    {
        const string collidingManifest = """
            {
              "schemaVersion": 1,
              "cues": [
                { "cueId": "ui.click" },
                { "cueId": "ui_click" }
              ]
            }
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<AudioManifestGenerator>(
            [("Empty.cs", "namespace SampleConsumer { public sealed class Empty { } }")],
            [("audio/sfx_audio_manifest.json", collidingManifest)],
            out var outputCompilation);

        var diagnostics = result.Results.Single().Diagnostics;
        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)["GFramework_Godot_Generated_AudioCues.g.cs"];

        Assert.Multiple(() =>
        {
            Assert.That(GetCompileErrors(outputCompilation), Is.Empty);
            Assert.That(diagnostics.Length, Is.EqualTo(1));
            Assert.That(diagnostics[0].Id, Is.EqualTo("GF_GodotAudio_001"));
            Assert.That(diagnostics[0].Severity, Is.EqualTo(DiagnosticSeverity.Warning));
            Assert.That(generated, Does.Contain("public const string UiClick = \"ui.click\";"));
            Assert.That(generated, Does.Contain("public const string UiClick_2 = \"ui_click\";"));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotShaderMetadataGenerator" /> 与 <see cref="AudioManifestGenerator" />
    ///     在无关 C# 文件编辑时稳定命中增量缓存。
    /// </summary>
    [Test]
    public void ShaderAndAudioGenerators_ShouldCacheOutputOnUnrelatedCSharpEdit()
    {
        var stubsTree = CSharpSyntaxTree.ParseText(CreateGodotStubs(includeStringName: true), path: "Stubs.cs");
        var helperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 1; } }", path: "Helper.cs");
        var editedHelperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 2; } }", path: "Helper.cs");
        var baseCompilation = CSharpCompilation.Create(
            "Wave1IncrementalCacheTest",
            [stubsTree, helperTree],
            MinimalRuntimeReferences.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var shaderFile = new TestAdditionalText("shaders/outline.gdshader", SampleOutlineShader);
        GeneratorDriver shaderDriver = CSharpGeneratorDriver.Create(
            [new GodotShaderMetadataGenerator().AsSourceGenerator()],
            additionalTexts: [shaderFile],
            driverOptions: new GeneratorDriverOptions(default, trackIncrementalGeneratorSteps: true));
        shaderDriver = shaderDriver.RunGenerators(baseCompilation);
        AssertAllOutputStepsCached(shaderDriver.RunGenerators(baseCompilation.ReplaceSyntaxTree(helperTree, editedHelperTree)).GetRunResult());

        var audioFile = new TestAdditionalText("audio/audio_manifest.json", SampleAudioManifestJson);
        GeneratorDriver audioDriver = CSharpGeneratorDriver.Create(
            [new AudioManifestGenerator().AsSourceGenerator()],
            additionalTexts: [audioFile],
            driverOptions: new GeneratorDriverOptions(default, trackIncrementalGeneratorSteps: true));
        audioDriver = audioDriver.RunGenerators(baseCompilation);
        AssertAllOutputStepsCached(audioDriver.RunGenerators(baseCompilation.ReplaceSyntaxTree(helperTree, editedHelperTree)).GetRunResult());
    }

    private static Diagnostic[] GetCompileErrors(Compilation compilation) =>
        [.. compilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error)];

    private static void AssertAllOutputStepsCached(GeneratorDriverRunResult runResult)
    {
        var reasons = runResult.Results.Single().TrackedOutputSteps
            .SelectMany(static pair => pair.Value)
            .SelectMany(static step => step.Outputs)
            .Select(static output => output.Reason)
            .ToArray();

        Assert.That(reasons, Is.Not.Empty);
        Assert.That(reasons, Has.All.EqualTo(IncrementalStepRunReason.Cached));
    }

    private static GeneratorDriverRunResult RunWithMinimalReferences<TGenerator>(
        IReadOnlyList<(string Path, string Source)> sources,
        IReadOnlyList<(string Path, string Content)> additionalFiles,
        out Compilation outputCompilation)
        where TGenerator : IIncrementalGenerator, new()
    {
        SyntaxTree[] trees =
        [
            .. sources.Select(static item => CSharpSyntaxTree.ParseText(item.Source, path: item.Path)),
        ];
        var compilation = CSharpCompilation.Create(
            typeof(TGenerator).Name + "MinimalTests",
            trees,
            MinimalRuntimeReferences.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        ImmutableArray<AdditionalText> additionalTexts =
        [
            .. additionalFiles.Select(static item => (AdditionalText)new TestAdditionalText(item.Path, item.Content)),
        ];

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new TGenerator().AsSourceGenerator()],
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

    private sealed class TestAdditionalText(string path, string content) : AdditionalText
    {
        private readonly SourceText _text = SourceText.From(content, Encoding.UTF8);

        public override string Path { get; } = path;

        public override SourceText GetText(CancellationToken cancellationToken = default) => _text;
    }
}
