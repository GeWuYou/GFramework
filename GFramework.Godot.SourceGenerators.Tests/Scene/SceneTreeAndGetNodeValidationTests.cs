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
        var generated = map
            .Single(static kvp => !kvp.Key.EndsWith("Attribute.g.cs", StringComparison.Ordinal))
            .Value;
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
        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)
            .Single(static kvp =>
                !kvp.Key.EndsWith("Attribute.g.cs", StringComparison.Ordinal)
                && !kvp.Key.EndsWith("Attributes.g.cs", StringComparison.Ordinal))
            .Value;
        Assert.Multiple(() =>
        {
            Assert.That(compileIssues, Is.Empty);
            Assert.That(generated, Does.Contain("private SceneTreeNodes Nodes"));
            Assert.That(generated, Does.Contain("private sealed class SceneTreeNodes"));
            Assert.That(generated, Does.Not.Contain("protected sealed class SceneTreeNodes"));
        });
    }

    private const string InstancedHudSubScene = """
        [gd_scene load_steps=2 format=3]
        [ext_resource type="Script" path="res://ui/BattleHud.cs" id="1"]

        [node name="BattleHud" type="Control"]
        script = ExtResource("1")
        """;

    private const string UnscriptedPanelSubScene = """
        [gd_scene format=3]

        [node name="StatusCard" type="PanelContainer"]
        """;

    private const string BaseDialogSubScene = """
        [gd_scene load_steps=2 format=3]
        [ext_resource type="Script" path="res://ui/DialogRoot.cs" id="1"]

        [node name="DialogRoot" type="PanelContainer"]
        script = ExtResource("1")
        """;

    private const string DerivedDialogSubScene = """
        [gd_scene load_steps=2 format=3]
        [ext_resource type="PackedScene" path="res://ui/base_dialog.tscn" id="1"]

        [node name="DerivedDialog" instance=ExtResource("1")]
        """;

    private const string CyclicSubSceneA = """
        [gd_scene load_steps=2 format=3]
        [ext_resource type="PackedScene" path="res://ui/cyclic_b.tscn" id="1"]

        [node name="CyclicA" instance=ExtResource("1")]
        """;

    private const string CyclicSubSceneB = """
        [gd_scene load_steps=2 format=3]
        [ext_resource type="PackedScene" path="res://ui/cyclic_a.tscn" id="1"]

        [node name="CyclicB" instance=ExtResource("1")]
        """;

    private const string InstancedHostScene = """
        [gd_scene load_steps=7 format=3]
        [ext_resource type="Script" path="res://ui/GameplayHost.cs" id="1"]
        [ext_resource type="PackedScene" path="res://ui/battle_hud.tscn" id="2"]
        [ext_resource type="PackedScene" path="res://ui/status_card.tscn" id="3"]
        [ext_resource type="PackedScene" path="res://ui/derived_dialog.tscn" id="4"]
        [ext_resource type="Script" path="res://ui/OverrideHud.cs" id="5"]
        [ext_resource type="PackedScene" path="res://ui/cyclic_a.tscn" id="6"]
        [ext_resource type="PackedScene" path="res://ui/missing_panel.tscn" id="7"]

        [node name="GameplayHost" type="Control"]
        script = ExtResource("1")

        [node name="BattleHud" parent="." instance=ExtResource("2")]
        unique_name_in_owner = true

        [node name="StatusCard" parent="." instance=ExtResource("3")]
        unique_name_in_owner = true

        [node name="DerivedDialog" parent="." instance=ExtResource("4")]
        unique_name_in_owner = true

        [node name="OverriddenHud" parent="." instance=ExtResource("2")]
        unique_name_in_owner = true
        script = ExtResource("5")

        [node name="CyclicPanel" parent="." instance=ExtResource("6")]
        unique_name_in_owner = true

        [node name="MissingPanel" parent="." instance=ExtResource("7")]
        unique_name_in_owner = true
        """;

    /// <summary>
    ///     验证 <c>[SceneTree]</c> 对 <c>instance=ExtResource(...)</c> 外部子场景节点跟随目标 <c>.tscn</c> 推导强类型：
    ///     支持子场景根脚本、无脚本子场景内置 Godot 类型、父场景显式脚本覆盖、链式继承场景，以及循环/缺失场景安全回退至 <c>Godot.Node</c>。
    /// </summary>
    [Test]
    public void SceneTree_InstancedSubScenes_ShouldResolveScriptGodotTypeOverridesInheritanceAndCycles()
    {
        const string battleHudSource = "namespace SampleUi { using Godot; public partial class BattleHud : Control { } }";
        const string overrideHudSource = "namespace SampleUi { public partial class OverrideHud : BattleHud { } }";
        const string dialogRootSource = "namespace SampleUi { using Godot; public partial class DialogRoot : PanelContainer { } }";
        const string hostSource = """
            #nullable enable
            namespace SampleUi
            {
                using GFramework.Godot.SourceGenerators.Abstractions;
                using Godot;

                [SceneTree]
                public sealed partial class GameplayHost : Control
                {
                    public BattleHud GetHud() => Nodes.BattleHud;
                    public PanelContainer GetStatusCard() => Nodes.StatusCard;
                    public DialogRoot GetDerivedDialog() => Nodes.DerivedDialog;
                    public OverrideHud GetOverriddenHud() => Nodes.OverriddenHud;
                    public Node GetCyclicPanel() => Nodes.CyclicPanel;
                    public Node GetMissingPanel() => Nodes.MissingPanel;
                }
            }
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<SceneTreeGenerator>(
            [
                ("ui/BattleHud.cs", battleHudSource),
                ("ui/OverrideHud.cs", overrideHudSource),
                ("ui/DialogRoot.cs", dialogRootSource),
                ("ui/GameplayHost.cs", hostSource),
            ],
            [
                ("ui/gameplay_host.tscn", InstancedHostScene),
                ("ui/battle_hud.tscn", InstancedHudSubScene),
                ("ui/status_card.tscn", UnscriptedPanelSubScene),
                ("ui/base_dialog.tscn", BaseDialogSubScene),
                ("ui/derived_dialog.tscn", DerivedDialogSubScene),
                ("ui/cyclic_a.tscn", CyclicSubSceneA),
                ("ui/cyclic_b.tscn", CyclicSubSceneB),
            ],
            out var outputCompilation);

        Assert.That(result.Diagnostics, Is.Empty);
        var compileIssues = outputCompilation.GetDiagnostics().Where(static d => d.Severity >= DiagnosticSeverity.Warning).ToArray();
        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)
            .Single(static kvp => !kvp.Key.EndsWith("Attribute.g.cs", StringComparison.Ordinal))
            .Value;

        Assert.Multiple(() =>
        {
            Assert.That(compileIssues, Is.Empty);
            Assert.That(generated, Does.Contain("public global::SampleUi.BattleHud BattleHud"));
            Assert.That(generated, Does.Contain("public global::Godot.PanelContainer StatusCard"));
            Assert.That(generated, Does.Contain("public global::SampleUi.DialogRoot DerivedDialog"));
            Assert.That(generated, Does.Contain("public global::SampleUi.OverrideHud OverriddenHud"));
            Assert.That(generated, Does.Contain("public global::Godot.Node CyclicPanel"));
            Assert.That(generated, Does.Contain("public global::Godot.Node MissingPanel"));
        });
    }

    private const string ClearedInheritedDialogSubScene = """
        [gd_scene load_steps=2 format=3]
        [ext_resource type="PackedScene" path="res://ui/base_dialog.tscn" id="1"]

        [node name="ClearedDialog" instance=ExtResource("1")]
        script = null
        """;

    private const string GpuParticlesSubScene = """
        [gd_scene format=3]

        [node name="HitFx" type="GPUParticles2D"]
        """;

    private const string ScriptOverrideAndGodotClassNameHostScene = """
        [gd_scene load_steps=6 format=3]
        [ext_resource type="Script" path="res://ui/OverrideHost.cs" id="1"]
        [ext_resource type="PackedScene" path="res://ui/battle_hud.tscn" id="2"]
        [ext_resource type="Script" path="res://ui/legacy_hud.gd" id="3"]
        [ext_resource type="PackedScene" path="res://ui/cleared_dialog.tscn" id="4"]
        [ext_resource type="PackedScene" path="res://ui/hit_fx.tscn" id="5"]

        [node name="OverrideHost" type="Control"]
        script = ExtResource("1")

        [node name="ClearedHud" parent="." instance=ExtResource("2")]
        unique_name_in_owner = true
        script = null

        [node name="GdScriptHud" parent="." instance=ExtResource("2")]
        unique_name_in_owner = true
        script = ExtResource("3")

        [node name="ClearedDialog" parent="." instance=ExtResource("4")]
        unique_name_in_owner = true

        [node name="HitFx" parent="." instance=ExtResource("5")]
        unique_name_in_owner = true
        """;

    /// <summary>
    ///     验证子场景节点显式设置 <c>script = null</c>、替换为 <c>.gd</c> 脚本或继承场景清除基脚本时，
    ///     不会错误沿用原 C# 脚本类型，而是安全回退到底层 Godot 节点类型；同时验证 <c>[GodotClassName]</c> 映射（如 <c>GPUParticles2D</c> → <c>GpuParticles2D</c>）。
    /// </summary>
    [Test]
    public void SceneTree_ClearedOrNonCSharpScriptOverridesAndGodotClassName_ShouldResolveSafeTypes()
    {
        const string battleHudSource = "namespace SampleUi { using Godot; public partial class BattleHud : Control { } }";
        const string dialogRootSource = "namespace SampleUi { using Godot; public partial class DialogRoot : PanelContainer { } }";
        const string hostSource = """
            #nullable enable
            namespace SampleUi
            {
                using GFramework.Godot.SourceGenerators.Abstractions;
                using Godot;

                [SceneTree]
                public sealed partial class OverrideHost : Control
                {
                    public Control GetClearedHud() => Nodes.ClearedHud;
                    public Control GetGdScriptHud() => Nodes.GdScriptHud;
                    public PanelContainer GetClearedDialog() => Nodes.ClearedDialog;
                    public GpuParticles2D GetHitFx() => Nodes.HitFx;
                }
            }
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<SceneTreeGenerator>(
            [
                ("ui/BattleHud.cs", battleHudSource),
                ("ui/DialogRoot.cs", dialogRootSource),
                ("ui/OverrideHost.cs", hostSource),
            ],
            [
                ("ui/override_host.tscn", ScriptOverrideAndGodotClassNameHostScene),
                ("ui/battle_hud.tscn", InstancedHudSubScene),
                ("ui/base_dialog.tscn", BaseDialogSubScene),
                ("ui/cleared_dialog.tscn", ClearedInheritedDialogSubScene),
                ("ui/hit_fx.tscn", GpuParticlesSubScene),
            ],
            out var outputCompilation);

        Assert.That(result.Diagnostics, Is.Empty);
        var compileIssues = outputCompilation.GetDiagnostics().Where(static d => d.Severity >= DiagnosticSeverity.Warning).ToArray();
        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)
            .Single(static kvp => !kvp.Key.EndsWith("Attribute.g.cs", StringComparison.Ordinal))
            .Value;

        Assert.Multiple(() =>
        {
            Assert.That(compileIssues, Is.Empty);
            Assert.That(generated, Does.Contain("public global::Godot.Control ClearedHud"));
            Assert.That(generated, Does.Contain("public global::Godot.Control GdScriptHud"));
            Assert.That(generated, Does.Contain("public global::Godot.PanelContainer ClearedDialog"));
            Assert.That(generated, Does.Contain("public global::Godot.GpuParticles2D HitFx"));
            Assert.That(generated, Does.Not.Contain("BattleHud ClearedHud"));
            Assert.That(generated, Does.Not.Contain("BattleHud GdScriptHud"));
            Assert.That(generated, Does.Not.Contain("DialogRoot ClearedDialog"));
        });
    }

    /// <summary>
    ///     验证未找到匹配场景时报告 <c>GF_GodotSceneTree_003</c>。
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
        var missingDiag = result.Diagnostics.Single(static d => string.Equals(d.Id, "GF_GodotSceneTree_003", StringComparison.Ordinal));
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

        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)
            .Single(static kvp =>
                !kvp.Key.EndsWith("Attribute.g.cs", StringComparison.Ordinal)
                && !kvp.Key.EndsWith("Attributes.g.cs", StringComparison.Ordinal))
            .Value;
        var missingDiags = result.Diagnostics.Where(static d => string.Equals(d.Id, "GF_GodotGetNode_007", StringComparison.Ordinal)).ToArray();
        var mismatchDiags = result.Diagnostics.Where(static d => string.Equals(d.Id, "GF_GodotGetNode_008", StringComparison.Ordinal)).ToArray();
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

    private const string InheritedBaseScene = """
        [gd_scene load_steps=2 format=3]
        [ext_resource type="Script" path="res://ui/BasePanel.cs" id="1"]

        [node name="BasePanel" type="PanelContainer"]
        script = ExtResource("1")

        [node name="TitleLabel" type="Label" parent="."]
        unique_name_in_owner = true

        [node name="HiddenLabel" type="Label" parent="."]
        unique_name_in_owner = true

        [node name="Footer" type="Control" parent="."]

        [node name="ConfirmButton" type="Button" parent="Footer"]
        unique_name_in_owner = true
        """;

    private const string InheritedDerivedScene = """
        [gd_scene load_steps=4 format=3]
        [ext_resource type="PackedScene" path="res://ui/base_panel.tscn" id="1"]
        [ext_resource type="Script" path="res://ui/DerivedPanel.cs" id="2"]
        [ext_resource type="Script" path="res://ui/CustomConfirmButton.cs" id="3"]

        [node name="DerivedPanel" instance=ExtResource("1")]
        script = ExtResource("2")

        [node name="TitleLabel" parent="." index="0"]
        text = "Derived Title"

        [node name="HiddenLabel" parent="." index="1"]
        unique_name_in_owner = false

        [node name="ConfirmButton" parent="Footer" index="0"]
        script = ExtResource("3")

        [node name="ExtraBadge" type="Label" parent="."]
        unique_name_in_owner = true
        """;

    private const string InheritedCustomButtonSource = """
        #nullable enable
        namespace SampleUi
        {
            using Godot;
            public partial class CustomConfirmButton : Button { }
        }
        """;

    private const string InheritedDerivedPanelSource = """
        #nullable enable
        namespace SampleUi
        {
            using GFramework.Godot.SourceGenerators.Abstractions;
            using Godot;

            [SceneTree]
            public sealed partial class DerivedPanel : PanelContainer
            {
                public Label GetTitle() => Nodes.TitleLabel;
                public CustomConfirmButton GetConfirm() => Nodes.ConfirmButton;
                public Label GetExtraBadge() => Nodes.ExtraBadge;
            }
        }
        """;

    private const string InheritedGetNodeDerivedSource = """
        #nullable enable
        namespace SampleUi
        {
            using GFramework.Godot.SourceGenerators.Abstractions;
            using Godot;

            public partial class DerivedPanel : PanelContainer
            {
                [GetNode("%TitleLabel")]
                private Label _titleLabel = null!;

                [GetNode("%ExtraBadge")]
                private Label _extraBadge = null!;
            }
        }
        """;

    /// <summary>
    ///     验证继承场景（根节点含 <c>instance=ExtResource(...)</c>）会合并基场景节点与类型而不触发重复碰撞，
    ///     正确处理属性覆写、脚本覆写、显式关闭 <c>unique_name_in_owner</c> 以及派生新增节点，且兼容 <c>[GetNode]</c> 校验。
    /// </summary>
    [Test]
    public void SceneTreeAndGetNode_InheritedTscn_ShouldMergeBaseNodesWithoutCollision()
    {
        var sceneTreeResult = AdditionalTextGeneratorTestDriver.RunAndCompile<SceneTreeGenerator>(
            [("ui/CustomConfirmButton.cs", InheritedCustomButtonSource), ("ui/DerivedPanel.cs", InheritedDerivedPanelSource)],
            [("ui/base_panel.tscn", InheritedBaseScene), ("ui/derived_panel.tscn", InheritedDerivedScene)],
            out var outputCompilation);

        var compileIssues = outputCompilation.GetDiagnostics().Where(static d => d.Severity >= DiagnosticSeverity.Warning).ToArray();
        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(sceneTreeResult)
            .Single(static kvp => !kvp.Key.EndsWith("Attribute.g.cs", StringComparison.Ordinal))
            .Value;

        var getNodeResult = AdditionalTextGeneratorTestDriver.Run<GetNodeGenerator>(
            Stubs + "\n" + InheritedGetNodeDerivedSource,
            ("ui/base_panel.tscn", InheritedBaseScene),
            ("ui/derived_panel.tscn", InheritedDerivedScene));

        Assert.Multiple(() =>
        {
            Assert.That(sceneTreeResult.Diagnostics, Is.Empty);
            Assert.That(compileIssues, Is.Empty);
            Assert.That(generated, Does.Contain("public global::Godot.Label TitleLabel"));
            Assert.That(generated, Does.Contain("public global::SampleUi.CustomConfirmButton ConfirmButton"));
            Assert.That(generated, Does.Contain("public global::Godot.Label ExtraBadge"));
            Assert.That(generated, Does.Not.Contain("HiddenLabel"));
            Assert.That(generated, Does.Not.Contain("TitleLabel_2"));
            Assert.That(getNodeResult.Diagnostics, Is.Empty);
        });
    }

    private const string MultilinePropertyScene = """
        [gd_scene load_steps=3 format=3]
        [ext_resource type="Script" path="res://ui/MultilinePanel.cs" id="1"]
        [ext_resource type="Script" path="res://ui/CustomActionButton.cs" id="2"]

        [node name="MultilinePanel" type="Control" groups=["ui", "hud"]]
        metadata/config = [
        ["row_a", "row_b"],
        [1, 2, 3]
        ]
        script = ExtResource("1")

        [node name="ActionButton" type="Button" parent="." groups=["interactable", "focus"]]
        metadata/tags = [
        ["primary", "cta"],
        ["accent"]
        ]
        metadata/nested = {
        "items": [
        ["nested_bracket_line"]
        ]
        }
        unique_name_in_owner = true
        script = ExtResource("2")
        """;

    /// <summary>
    ///     验证 <c>.tscn</c> 中包含多行 <c>[...]</c> / <c>{...}</c> 属性块（含以 <c>[...]</c> 独立成行的嵌套数组）时，
    ///     解析器不会提前结束当前节点，且完整保留后续的 <c>unique_name_in_owner</c> 与 <c>script</c> 声明。
    /// </summary>
    [Test]
    public void SceneTree_MultilineBracketPropertyBlocks_ShouldPreserveUniqueNameAndScript()
    {
        const string buttonSource = """
            #nullable enable
            namespace SampleUi
            {
                using Godot;
                public partial class CustomActionButton : Button { }
            }
            """;

        const string panelSource = """
            #nullable enable
            namespace SampleUi
            {
                using GFramework.Godot.SourceGenerators.Abstractions;
                using Godot;

                [SceneTree]
                public sealed partial class MultilinePanel : Control
                {
                    public CustomActionButton GetAction() => Nodes.ActionButton;
                }
            }
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<SceneTreeGenerator>(
            [("ui/CustomActionButton.cs", buttonSource), ("ui/MultilinePanel.cs", panelSource)],
            [("ui/multiline_panel.tscn", MultilinePropertyScene)],
            out var outputCompilation);

        var compileIssues = outputCompilation.GetDiagnostics().Where(static d => d.Severity >= DiagnosticSeverity.Warning).ToArray();
        var generated = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)
            .Single(static kvp => !kvp.Key.EndsWith("Attribute.g.cs", StringComparison.Ordinal))
            .Value;

        Assert.Multiple(() =>
        {
            Assert.That(result.Diagnostics, Is.Empty);
            Assert.That(compileIssues, Is.Empty);
            Assert.That(generated, Does.Contain("public global::SampleUi.CustomActionButton ActionButton"));
            Assert.That(generated, Does.Contain("\"%ActionButton\""));
        });
    }

    private const string GpuParticlesGetNodeStubs = """
        using System;

        namespace Godot
        {
            [AttributeUsage(AttributeTargets.Class)]
            public sealed class GodotClassNameAttribute(string name) : Attribute
            {
                public string Name { get; } = name;
            }

            public class GodotObject { }

            public class Node : GodotObject
            {
                public virtual void _Ready() { }
                public T GetNode<T>(string path) where T : Node => throw new InvalidOperationException(path);
                public T? GetNodeOrNull<T>(string path) where T : Node => default;
            }

            public class Control : Node { }
            public class Label : Control { }

            [GodotClassName("GPUParticles2D")]
            public class GpuParticles2D : Node { }
        }
        """;

    private const string GpuParticlesGetNodeScene = """
        [gd_scene load_steps=3 format=3]
        [ext_resource type="Script" path="res://fx/ParticlesHost.cs" id="1"]
        [ext_resource type="Script" path="res://fx/MyParticles.cs" id="2"]

        [node name="ParticlesHost" type="Control"]
        script = ExtResource("1")

        [node name="HitFx" type="GPUParticles2D" parent="."]
        unique_name_in_owner = true
        script = ExtResource("2")
        """;

    private const string GpuParticlesGetNodeSource = """
        #nullable enable
        namespace SampleFx
        {
            using GFramework.Godot.SourceGenerators.Abstractions;
            using Godot;

            public partial class MyParticles : GpuParticles2D { }

            public partial class ParticlesHost : Control
            {
                [GetNode("%HitFx")]
                private MyParticles _hitFx = null!;

                [GetNode("%HitFx")]
                private Label _wrongType = null!;
            }
        }
        """;

    /// <summary>
    ///     验证 <c>[GetNode]</c> 校验对存在 <c>[GodotClassName]</c> 大小写差异的节点（例如 <c>GPUParticles2D</c> →
    ///     <c>GpuParticles2D</c>）及其自定义脚本派生类（<c>MyParticles : GpuParticles2D</c>）不产生
    ///     <c>GF_GodotGetNode_008</c> 误报，同时仍拦截不兼容类型绑定。
    /// </summary>
    [Test]
    public void GetNode_EngineClassNameWithDerivedCustomScript_ShouldNotFalseReportMismatch()
    {
        var result = AdditionalTextGeneratorTestDriver.Run<GetNodeGenerator>(
            GpuParticlesGetNodeStubs + "\n" + GpuParticlesGetNodeSource,
            ("fx/particles_host.tscn", GpuParticlesGetNodeScene));

        var mismatchDiags = result.Diagnostics
            .Where(static d => string.Equals(d.Id, "GF_GodotGetNode_008", StringComparison.Ordinal))
            .ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(mismatchDiags, Has.Length.EqualTo(1));
            Assert.That(mismatchDiags[0].GetMessage(), Does.Contain("_wrongType"));
            Assert.That(mismatchDiags[0].GetMessage(), Does.Not.Contain("_hitFx"));
        });
    }
}
