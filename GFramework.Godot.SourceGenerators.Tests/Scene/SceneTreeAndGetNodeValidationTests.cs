// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using GFramework.Godot.SourceGenerators.Scene;
using GFramework.Godot.SourceGenerators.Tests.Core;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace GFramework.Godot.SourceGenerators.Tests.Scene;

/// <summary>
///     验证 <see cref="SceneTreeGenerator" /> 与 <see cref="GetNodeGenerator" /> 的 <c>.tscn</c> 强类型访问器与校验能力。
/// </summary>
[TestFixture]
[Category("Generator")]
public sealed class SceneTreeAndGetNodeValidationTests
{
    private const string Stubs = """
        using System;

        namespace Godot
        {
            public class GodotObject
            {
                public static bool IsInstanceValid(GodotObject? instance) => instance is not null;
            }

            public class Node : GodotObject
            {
                public virtual void _Ready() { }
                public T GetNode<T>(string path) where T : Node => throw new InvalidOperationException(path);
                public T? GetNodeOrNull<T>(string path) where T : Node => default;
            }

            public class Control : Node { }
            public class Label : Control { }
            public class Button : Control { }
            public class PanelContainer : Control { }
        }

        namespace GFramework.Godot.SourceGenerators.Abstractions
        {
            [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
            public sealed class SceneTreeAttribute : Attribute
            {
                public SceneTreeAttribute() { }
                public SceneTreeAttribute(string scenePath) => ScenePath = scenePath;
                public string? ScenePath { get; }
                public bool UniqueNamesOnly { get; set; } = true;
            }

            [AttributeUsage(AttributeTargets.Field, Inherited = false, AllowMultiple = false)]
            public sealed class GetNodeAttribute : Attribute
            {
                public GetNodeAttribute() { }
                public GetNodeAttribute(string path) => Path = path;
                public string? Path { get; set; }
                public bool Required { get; set; } = true;
                public NodeLookupMode Lookup { get; set; } = NodeLookupMode.Auto;
            }

            public enum NodeLookupMode { Auto = 0, UniqueName = 1, RelativePath = 2, AbsolutePath = 3 }
        }
        """;

    private const string SampleScene = """
        [gd_scene load_steps=3 format=3]
        [ext_resource type="Script" path="res://ui/SampleMenu.cs" id="1"]
        [ext_resource type="Script" path="res://ui/CustomNavButton.cs" id="2"]

        [node name="SampleMenu" type="Control"]
        script = ExtResource("1")

        [node name="Card" type="PanelContainer" parent="."]
        unique_name_in_owner = true

        [node name="TitleLabel" type="Label" parent="Card"]
        unique_name_in_owner = true

        [node name="StartButton" type="Button" parent="Card"]
        unique_name_in_owner = true
        script = ExtResource("2")

        [node name="Owner" type="Label" parent="Card"]
        unique_name_in_owner = true

        [node name="SubPanel" parent="." instance=ExtResource("3")]

        [node name="DirectChild" type="Control" parent="."]
        """;

    /// <summary>
    ///     验证 <c>[SceneTree]</c> 自动按根节点脚本匹配 <c>.tscn</c>，解析自定义脚本类型并生成零编译错误访问器。
    /// </summary>
    [Test]
    public void SceneTree_ShouldResolveUniqueNodesAndCustomScriptType()
    {
        const string customButtonSource = """
            #nullable enable
            namespace SampleUi
            {
                using Godot;
                public partial class CustomNavButton : Button { }
                public partial class HelperButton : Button { }
            }
            """;

        const string menuSource = """
            #nullable enable
            namespace SampleUi
            {
                using GFramework.Godot.SourceGenerators.Abstractions;
                using Godot;

                [SceneTree]
                public partial class SampleMenu : Control
                {
                    public Label GetTitle() => Nodes.TitleLabel;
                    public CustomNavButton GetStart() => Nodes.StartButton;
                    public PanelContainer GetCard() => Nodes.Card;
                    public Label GetOwnerLabel() => Nodes.Owner;
                }
            }
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<SceneTreeGenerator>(
            [("ui/CustomNavButton.cs", customButtonSource), ("ui/SampleMenu.cs", menuSource)],
            [("ui/sample_menu.tscn", SampleScene)],
            out var outputCompilation);

        Assert.That(result.Diagnostics, Is.Empty);
        var compileIssues = outputCompilation.GetDiagnostics().Where(static d => d.Severity >= DiagnosticSeverity.Warning).ToArray();
        var map = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result);
        var generated = map.Values.Single();
        Assert.Multiple(() =>
        {
            Assert.That(compileIssues, Is.Empty);
            Assert.That(generated, Does.Contain("public global::Godot.Label TitleLabel"));
            Assert.That(generated, Does.Contain("public global::SampleUi.CustomNavButton StartButton"));
            Assert.That(generated, Does.Contain("public global::Godot.Label Owner"));
            Assert.That(generated, Does.Contain("\"%TitleLabel\""));
            Assert.That(generated, Does.Not.Contain("DirectChild"));
        });
    }

    /// <summary>
    ///     验证 <see langword="sealed" /> 类上的 <c>[SceneTree]</c> 生成 <see langword="private" /> 成员（无 CS0628），并兼容子节点的 <see langword="internal" /> 脚本。
    /// </summary>
    [Test]
    public void SceneTree_SealedClassAndInternalChildScript_ShouldCompileCleanly()
    {
        const string source = """
            #nullable enable
            namespace SampleUi
            {
                using GFramework.Godot.SourceGenerators.Abstractions;
                using Godot;

                internal sealed partial class CustomNavButton : Button { }

                [SceneTree]
                public sealed partial class SampleMenu : Control
                {
                    internal CustomNavButton GetStart() => Nodes.StartButton;
                }
            }
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<SceneTreeGenerator>(
            [("ui/SampleMenu.cs", source)],
            [("ui/sample_menu.tscn", SampleScene)],
            out var outputCompilation);

        Assert.That(result.Diagnostics, Is.Empty);
        var compileIssues = outputCompilation.GetDiagnostics().Where(static d => d.Severity >= DiagnosticSeverity.Warning).ToArray();
        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result).Values.Single();
        Assert.Multiple(() =>
        {
            Assert.That(compileIssues, Is.Empty);
            Assert.That(generated, Does.Contain("private SceneTreeNodes Nodes"));
            Assert.That(generated, Does.Contain("private sealed class SceneTreeNodes"));
            Assert.That(generated, Does.Not.Contain("protected sealed class SceneTreeNodes"));
        });
    }

    /// <summary>
    ///     验证未找到匹配场景时报告 <c>GF_Godot_SceneTree_003</c>。
    /// </summary>
    [Test]
    public void SceneTree_MissingSceneFile_ShouldReportError()
    {
        const string source = """
            namespace SampleUi
            {
                using GFramework.Godot.SourceGenerators.Abstractions;
                using Godot;

                [SceneTree("missing.tscn")]
                public partial class MissingMenu : Control { }
            }
            """;

        var result = AdditionalTextGeneratorTestDriver.Run<SceneTreeGenerator>(Stubs + "\n" + source);
        var missingDiag = result.Diagnostics.Single(static d => string.Equals(d.Id, "GF_Godot_SceneTree_003", StringComparison.Ordinal));
        Assert.That(missingDiag.Location, Is.Not.EqualTo(Location.None));
    }

    /// <summary>
    ///     验证 <c>[GetNode]</c> 在可空字段上默认推断为 <c>GetNodeOrNull</c>，并对缺失必填节点和类型不匹配报告诊断。
    /// </summary>
    [Test]
    public void GetNode_ShouldInferNullableOptionalAndValidateAgainstScene()
    {
        const string source = """
            #nullable enable
            namespace SampleUi
            {
                using GFramework.Godot.SourceGenerators.Abstractions;
                using Godot;

                public partial class SampleMenu : Control
                {
                    [GetNode]
                    private Label _titleLabel = null!;

                    [GetNode]
                    private Button? _missingOptional;

                    [GetNode]
                    private Label _missingRequired = null!;

                    [GetNode("%TitleLabel")]
                    private Button _wrongType = null!;

                    [GetNode(".")]
                    private Control _selfRoot = null!;

                    [GetNode("SubPanel/InnerLabel")]
                    private Label _instancedChild = null!;
                }
            }
            """;

        var result = AdditionalTextGeneratorTestDriver.Run<GetNodeGenerator>(
            Stubs + "\n" + source,
            ("ui/sample_menu.tscn", SampleScene));

        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result).Values.Single();
        var missingDiags = result.Diagnostics.Where(static d => string.Equals(d.Id, "GF_Godot_GetNode_007", StringComparison.Ordinal)).ToArray();
        var mismatchDiags = result.Diagnostics.Where(static d => string.Equals(d.Id, "GF_Godot_GetNode_008", StringComparison.Ordinal)).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(generated, Does.Contain("_missingOptional = GetNodeOrNull<global::Godot.Button>(\"%MissingOptional\")"));
            Assert.That(missingDiags.Length, Is.EqualTo(1));
            Assert.That(missingDiags[0].GetMessage(), Does.Contain("_missingRequired"));
            Assert.That(missingDiags[0].Location.SourceTree, Is.Not.Null);
            Assert.That(mismatchDiags.Length, Is.EqualTo(1));
            Assert.That(mismatchDiags[0].Location.SourceTree, Is.Not.Null);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotProjectMetadataGenerator" /> 生成 <c>LayerNames</c> 与 <c>AudioBuses</c>，
    ///     并正确规避派生成员后缀及封闭类型名冲突。
    /// </summary>
    [Test]
    public void ProjectMetadata_ShouldEmitLayerNamesAndAudioBuses()
    {
        const string projectGodot = """
            [layer_names]
            2d_physics/layer_1="World"
            2d_physics/layer_2="WorldLayer"
            2d_physics/layer_3="Hazard"
            2d_physics/layer_4="Physics2D"
            """;

        const string busLayout = """
            [gd_resource type="AudioBusLayout" format=3]

            [resource]
            bus/1/name = &"Music"
            bus/2/name = &"SFX"
            bus/3/name = &"AudioBuses"
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<GodotProjectMetadataGenerator>(
            [("Dummy.cs", "namespace SampleUi { public sealed class Dummy { } }")],
            [("project.godot", projectGodot), ("default_bus_layout.tres", busLayout)],
            out var outputCompilation);

        var compileErrors = outputCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error).ToArray();
        var map = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result);
        Assert.Multiple(() =>
        {
            Assert.That(compileErrors, Is.Empty);
            Assert.That(map["GFramework_Godot_Generated_LayerNames.g.cs"], Does.Contain("public const string World = \"World\";"));
            Assert.That(map["GFramework_Godot_Generated_LayerNames.g.cs"], Does.Contain("public const uint HazardMask = 4u;"));
            Assert.That(map["GFramework_Godot_Generated_AudioBuses.g.cs"], Does.Contain("public const string Master = \"Master\";"));
            Assert.That(map["GFramework_Godot_Generated_AudioBuses.g.cs"], Does.Contain("public const string Music = \"Music\";"));
            Assert.That(map["GFramework_Godot_Generated_AudioBuses.g.cs"], Does.Contain("public const string SFX = \"SFX\";"));
        });
    }
}
