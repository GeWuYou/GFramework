// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using System.IO;
using System.Text;
using GFramework.Godot.SourceGenerators;
using GFramework.Godot.SourceGenerators.Behavior;
using GFramework.Godot.SourceGenerators.Registration;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Godot.SourceGenerators.Tests.Incremental;

/// <summary>
///     验证全部 5 个 Godot 增量源生成器在无关编辑与有效声明行号变动时稳定命中 Roslyn 增量缓存。
/// </summary>
[TestFixture]
public sealed class GodotGeneratorIncrementalCachingTests
{
    private const string GodotStubsSource = """
        using System;
        using System.Collections.Generic;

        namespace GFramework.Game.Abstractions.Scene
        {
            public interface ISceneBehavior { }
        }

        namespace GFramework.Godot.Scene
        {
            using GFramework.Game.Abstractions.Scene;
            public static class SceneBehaviorFactory
            {
                public static ISceneBehavior Create(Godot.Node node, string key) => throw new NotImplementedException();
            }
        }

        namespace GFramework.Godot.SourceGenerators.Abstractions
        {
            [AttributeUsage(AttributeTargets.Field, Inherited = false, AllowMultiple = false)]
            public sealed class GetNodeAttribute : Attribute
            {
                public GetNodeAttribute() { }
                public GetNodeAttribute(string path) { Path = path; }
                public string? Path { get; set; }
                public bool Required { get; set; } = true;
                public NodeLookupMode Lookup { get; set; } = NodeLookupMode.Auto;
            }

            public enum NodeLookupMode
            {
                Auto = 0,
                UniqueName = 1,
                RelativePath = 2,
                AbsolutePath = 3
            }

            [AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = true)]
            public sealed class BindNodeSignalAttribute : Attribute
            {
                public BindNodeSignalAttribute(string nodeFieldName, string signalName) { }
            }

            [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
            public sealed class AutoLoadAttribute : Attribute
            {
                public AutoLoadAttribute(string name) { }
            }
        }

        namespace GFramework.Godot.SourceGenerators.Abstractions.UI
        {
            [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
            public sealed class AutoSceneAttribute : Attribute
            {
                public AutoSceneAttribute(string key) { }
            }

            [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
            public sealed class AutoRegisterExportedCollectionsAttribute : Attribute { }

            [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = false, AllowMultiple = false)]
            public sealed class RegisterExportedCollectionAttribute : Attribute
            {
                public RegisterExportedCollectionAttribute(string registryMemberName, string registerMethodName) { }
            }
        }

        namespace Godot
        {
            public class Node
            {
                public virtual void _Ready() { }
                public virtual void _ExitTree() { }
                public T GetNode<T>(string path) where T : Node => throw new InvalidOperationException(path);
                public T? GetNodeOrNull<T>(string path) where T : Node => default;
            }

            public class Control : Node { }

            public class Button : Control
            {
                public event Action? Pressed
                {
                    add { }
                    remove { }
                }
            }
        }
        """;

    /// <summary>
    ///     验证 <see cref="AutoSceneGenerator" /> 在无关文件编辑时命中增量输出缓存。
    /// </summary>
    [Test]
    public void AutoSceneGenerator_Should_Cache_Output_On_Unrelated_Edit()
    {
        var stubsTree = CSharpSyntaxTree.ParseText(GodotStubsSource, path: "GodotStubs.cs");
        var sceneTree = CSharpSyntaxTree.ParseText(
            """
            using Godot;
            using GFramework.Godot.SourceGenerators.Abstractions.UI;
            namespace TestApp
            {
                [AutoScene("main_menu")]
                public partial class MainMenuScene : Control { }
            }
            """,
            path: "MainMenuScene.cs");
        var helperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 1; } }", path: "Helper.cs");
        var editedHelperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 2; } }", path: "Helper.cs");

        var baseCompilation = CreateCompilation("AutoSceneCachingTest", stubsTree, sceneTree, helperTree);
        GeneratorDriver driver = CreateTrackedDriver(new AutoSceneGenerator());

        driver = driver.RunGenerators(baseCompilation);
        var secondRun = driver.RunGenerators(baseCompilation.ReplaceSyntaxTree(helperTree, editedHelperTree));
        AssertAllOutputStepsCached(secondRun.GetRunResult());
    }

    /// <summary>
    ///     验证 <see cref="AutoRegisterExportedCollectionsGenerator" /> 在无关文件编辑时命中增量输出缓存。
    /// </summary>
    [Test]
    public void AutoRegisterExportedCollectionsGenerator_Should_Cache_Output_On_Unrelated_Edit()
    {
        var stubsTree = CSharpSyntaxTree.ParseText(GodotStubsSource, path: "GodotStubs.cs");
        var catalogTree = CSharpSyntaxTree.ParseText(
            """
            using System.Collections.Generic;
            using GFramework.Godot.SourceGenerators.Abstractions.UI;
            namespace TestApp
            {
                public sealed class ItemRegistry
                {
                    public void Register(string item) { }
                }

                [AutoRegisterExportedCollections]
                public partial class ItemCatalog
                {
                    private readonly ItemRegistry _registry = new();

                    [RegisterExportedCollection(nameof(_registry), nameof(ItemRegistry.Register))]
                    private readonly List<string> _items = new();
                }
            }
            """,
            path: "ItemCatalog.cs");
        var helperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 1; } }", path: "Helper.cs");
        var editedHelperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 2; } }", path: "Helper.cs");

        var baseCompilation = CreateCompilation("AutoRegisterCachingTest", stubsTree, catalogTree, helperTree);
        GeneratorDriver driver = CreateTrackedDriver(new AutoRegisterExportedCollectionsGenerator());

        driver = driver.RunGenerators(baseCompilation);
        var secondRun = driver.RunGenerators(baseCompilation.ReplaceSyntaxTree(helperTree, editedHelperTree));
        AssertAllOutputStepsCached(secondRun.GetRunResult());
    }

    /// <summary>
    ///     验证 <see cref="GetNodeGenerator" /> 在无关文件编辑与有效节点文件注释/行号变动时均命中增量输出缓存。
    /// </summary>
    [Test]
    public void GetNodeGenerator_Should_Cache_Output_On_Unrelated_And_SameFile_Comment_Edit()
    {
        var stubsTree = CSharpSyntaxTree.ParseText(GodotStubsSource, path: "GodotStubs.cs");
        var viewTree = CSharpSyntaxTree.ParseText(
            """
            using Godot;
            using GFramework.Godot.SourceGenerators.Abstractions;
            namespace TestApp
            {
                public partial class HudPanel : Control
                {
                    [GetNode]
                    private Button _confirmButton = null!;
                }
            }
            """,
            path: "HudPanel.cs");
        var shiftedViewTree = CSharpSyntaxTree.ParseText(
            """
            // Added leading comment to shift line numbers without changing semantic model.

            using Godot;
            using GFramework.Godot.SourceGenerators.Abstractions;
            namespace TestApp
            {
                public partial class HudPanel : Control
                {
                    [GetNode]
                    private Button _confirmButton = null!;
                }
            }
            """,
            path: "HudPanel.cs");
        var helperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 1; } }", path: "Helper.cs");
        var editedHelperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 2; } }", path: "Helper.cs");

        var baseCompilation = CreateCompilation("GetNodeCachingTest", stubsTree, viewTree, helperTree);
        GeneratorDriver driver = CreateTrackedDriver(new GetNodeGenerator());

        driver = driver.RunGenerators(baseCompilation);
        var unrelatedRun = driver.RunGenerators(baseCompilation.ReplaceSyntaxTree(helperTree, editedHelperTree));
        AssertAllOutputStepsCached(unrelatedRun.GetRunResult());

        var shiftedRun = unrelatedRun.RunGenerators(
            baseCompilation.ReplaceSyntaxTree(viewTree, shiftedViewTree));
        AssertAllOutputStepsCached(shiftedRun.GetRunResult());
    }

    /// <summary>
    ///     验证 <see cref="BindNodeSignalGenerator" /> 在无关文件编辑时命中增量输出缓存。
    /// </summary>
    [Test]
    public void BindNodeSignalGenerator_Should_Cache_Output_On_Unrelated_Edit()
    {
        var stubsTree = CSharpSyntaxTree.ParseText(GodotStubsSource, path: "GodotStubs.cs");
        var viewTree = CSharpSyntaxTree.ParseText(
            """
            using Godot;
            using GFramework.Godot.SourceGenerators.Abstractions;
            namespace TestApp
            {
                public partial class HudPanel : Control
                {
                    private Button _confirmButton = null!;

                    [BindNodeSignal(nameof(_confirmButton), nameof(Button.Pressed))]
                    private void OnConfirmPressed() { }
                }
            }
            """,
            path: "HudPanel.cs");
        var helperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 1; } }", path: "Helper.cs");
        var editedHelperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 2; } }", path: "Helper.cs");

        var baseCompilation = CreateCompilation("BindNodeSignalCachingTest", stubsTree, viewTree, helperTree);
        GeneratorDriver driver = CreateTrackedDriver(new BindNodeSignalGenerator());

        driver = driver.RunGenerators(baseCompilation);
        var secondRun = driver.RunGenerators(baseCompilation.ReplaceSyntaxTree(helperTree, editedHelperTree));
        AssertAllOutputStepsCached(secondRun.GetRunResult());
    }

    /// <summary>
    ///     验证 <see cref="GodotProjectMetadataGenerator" /> 在无关 C# 文件编辑及有效 AutoLoad 节点行号变动时命中增量缓存。
    /// </summary>
    [Test]
    public void GodotProjectMetadataGenerator_Should_Cache_Output_On_Unrelated_And_ValidNode_LineShift_Edit()
    {
        var stubsTree = CSharpSyntaxTree.ParseText(GodotStubsSource, path: "GodotStubs.cs");
        var nodeTree = CSharpSyntaxTree.ParseText(
            """
            using Godot;
            using GFramework.Godot.SourceGenerators.Abstractions;
            namespace TestApp
            {
                [AutoLoad("AudioManager")]
                public sealed class AudioManagerNode : Node { }
            }
            """,
            path: "AudioManagerNode.cs");
        var shiftedNodeTree = CSharpSyntaxTree.ParseText(
            """
            // Shifted line numbers in a valid Godot.Node class.

            using Godot;
            using GFramework.Godot.SourceGenerators.Abstractions;
            namespace TestApp
            {
                [AutoLoad("AudioManager")]
                public sealed class AudioManagerNode : Node { }
            }
            """,
            path: "AudioManagerNode.cs");
        var helperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 1; } }", path: "Helper.cs");
        var editedHelperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 2; } }", path: "Helper.cs");

        var projectFile = new InMemoryAdditionalText(
            "project.godot",
            """
            [autoload]
            AudioManager="*res://AudioManager.tscn"

            [input]
            jump={ "deadzone": 0.5 }
            """);

        var baseCompilation = CreateCompilation("ProjectMetadataCachingTest", stubsTree, nodeTree, helperTree);
        GeneratorDriver driver = CreateTrackedDriver(new GodotProjectMetadataGenerator(), projectFile);

        driver = driver.RunGenerators(baseCompilation);
        Assert.That(driver.GetRunResult().GeneratedTrees, Has.Length.EqualTo(2));

        var unrelatedRun = driver.RunGenerators(baseCompilation.ReplaceSyntaxTree(helperTree, editedHelperTree));
        AssertAllOutputStepsCached(unrelatedRun.GetRunResult());

        var shiftedRun = unrelatedRun.RunGenerators(
            baseCompilation.ReplaceSyntaxTree(nodeTree, shiftedNodeTree));
        AssertAllOutputStepsCached(shiftedRun.GetRunResult());
    }

    private static CSharpGeneratorDriver CreateTrackedDriver(
        IIncrementalGenerator generator,
        params AdditionalText[] additionalTexts)
    {
        return CSharpGeneratorDriver.Create(
            [generator.AsSourceGenerator()],
            additionalTexts: additionalTexts,
            driverOptions: new GeneratorDriverOptions(default, trackIncrementalGeneratorSteps: true));
    }

    private static CSharpCompilation CreateCompilation(string assemblyName, params SyntaxTree[] syntaxTrees)
    {
        return CSharpCompilation.Create(
            assemblyName,
            syntaxTrees,
            BuildRuntimeReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    private static ImmutableArray<MetadataReference> BuildRuntimeReferences()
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

        return [.. trustedAssemblies
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(path => requiredNames.Contains(Path.GetFileName(path)))
            .Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path))];
    }

    private static void AssertAllOutputStepsCached(GeneratorDriverRunResult runResult)
    {
        Assert.That(runResult.Results, Has.Length.EqualTo(1));
        var trackedOutputSteps = runResult.Results[0].TrackedOutputSteps;
        Assert.That(trackedOutputSteps, Is.Not.Empty);

        var outputReasons = trackedOutputSteps
            .SelectMany(static pair => pair.Value)
            .SelectMany(static step => step.Outputs)
            .Select(static output => output.Reason)
            .ToArray();

        Assert.That(outputReasons, Is.Not.Empty);
        Assert.That(outputReasons, Has.All.EqualTo(IncrementalStepRunReason.Cached));
    }

    private sealed class InMemoryAdditionalText(string path, string content) : AdditionalText
    {
        private readonly SourceText _text = SourceText.From(content, Encoding.UTF8);

        public override string Path { get; } = path;

        public override SourceText GetText(CancellationToken cancellationToken = default) => _text;
    }
}
