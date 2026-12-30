// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Linq;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Godot;
using GFramework.Analyzers.Tests.Helpers;

namespace GFramework.Analyzers.Tests.Godot;

/// <summary>
///     Verifies opt-in analyzers <see cref="GodotInlineThemeOverrideAnalyzer" /> (<c>GF_Godot_003</c>),
///     <see cref="GodotProcessAllocationAnalyzer" /> (<c>GF_Godot_004</c>), and
///     <see cref="GodotRawFileWriteAnalyzer" /> (<c>GF_Godot_006</c>).
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotOptInAnalyzersTests
{
    private const string GodotStubs = """
        namespace Godot
        {
            public class Node
            {
                public virtual void _Process(double delta) { }
                public virtual void _PhysicsProcess(double delta) { }
            }

            public class Control : Node
            {
                public void AddThemeColorOverride(string name, object color) { }
                public void AddThemeConstantOverride(string name, int constant) { }
                public void AddThemeFontOverride(string name, object font) { }
                public void AddThemeFontSizeOverride(string name, int size) { }
                public void AddThemeIconOverride(string name, object icon) { }
                public void AddThemeStyleboxOverride(string name, object style) { }
                public string ThemeTypeVariation { get; set; } = string.Empty;
            }

            public class Button : Control { }
        }
        """;

    /// <summary>Verifies GF_Godot_003 is disabled by default and flags AddTheme*Override calls when opted in.</summary>
    [Test]
    public async Task InlineThemeOverrideAnalyzer_IsDisabledByDefaultAndFlagsWhenEnabled()
    {
        const string source = """
            using Godot;

            namespace SampleUi
            {
                public sealed class HudPanel
                {
                    public void Style(Button button)
                    {
                        button.AddThemeColorOverride("font_color", new object());
                        button.AddThemeConstantOverride("separation", 4);
                        button.AddThemeFontOverride("font", new object());
                        button.AddThemeFontSizeOverride("font_size", 16);
                        button.AddThemeIconOverride("icon", new object());
                        button.AddThemeStyleboxOverride("normal", new object());
                        button.ThemeTypeVariation = "PrimaryButton";
                    }
                }
            }
            """;

        var defaultDiags = await AnalyzerTestRunner.AnalyzeAsync<GodotInlineThemeOverrideAnalyzer>(
            [("GodotStubs.cs", GodotStubs), ("HudPanel.cs", source)]);

        const string editorConfig = """
            root = true

            [*.cs]
            dotnet_diagnostic.GF_Godot_003.severity = warning
            """;

        var enabledDiags = await AnalyzerTestRunner.AnalyzeAsync<GodotInlineThemeOverrideAnalyzer>(
            [("GodotStubs.cs", GodotStubs), ("HudPanel.cs", source)],
            editorConfig);

        Assert.Multiple(() =>
        {
            Assert.That(defaultDiags, Is.Empty);
            Assert.That(enabledDiags, Has.Length.EqualTo(6));
            Assert.That(enabledDiags.Select(static d => d.Id), Has.All.EqualTo(AnalyzerDiagnosticIds.InlineThemeOverride));
        });
    }

    /// <summary>Verifies GF_Godot_004 is disabled by default and flags allocations inside _Process/_PhysicsProcess only when opted in.</summary>
    [Test]
    public async Task ProcessAllocationAnalyzer_IsDisabledByDefaultAndFlagsHotPathAllocationsWhenEnabled()
    {
        const string source = """
            using System.Collections.Generic;
            using System.Linq;
            using Godot;

            namespace SampleGame
            {
                public sealed class EnemyNode : Node
                {
                    private readonly List<int> _reusable = new();

                    public override void _Process(double delta)
                    {
                        var list = new List<int>();
                        var arr = new int[4];
                        var count = _reusable.Count(static x => x > 0);
                        if (list.Count + arr.Length + count < 0)
                        {
                            _reusable.Clear();
                        }
                    }

                    public void SetupOnce()
                    {
                        var okList = new List<int>();
                        _reusable.AddRange(okList);
                    }
                }
            }
            """;

        var defaultDiags = await AnalyzerTestRunner.AnalyzeAsync<GodotProcessAllocationAnalyzer>(
            [("GodotStubs.cs", GodotStubs), ("EnemyNode.cs", source)]);

        const string editorConfig = """
            root = true

            [*.cs]
            dotnet_diagnostic.GF_Godot_004.severity = warning
            """;

        var enabledDiags = await AnalyzerTestRunner.AnalyzeAsync<GodotProcessAllocationAnalyzer>(
            [("GodotStubs.cs", GodotStubs), ("EnemyNode.cs", source)],
            editorConfig);

        Assert.Multiple(() =>
        {
            Assert.That(defaultDiags, Is.Empty);
            Assert.That(enabledDiags, Has.Length.EqualTo(3));
            Assert.That(enabledDiags.Select(static d => d.Id), Has.All.EqualTo(AnalyzerDiagnosticIds.ProcessHotPathAllocation));
        });
    }

    private const string MultiLevelProcessSource = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using Godot;

        namespace SampleGame
        {
            public class BaseActor : Node
            {
                public virtual void _Process(int customCount) { }
            }

            public sealed class MultiLevelEnemy : BaseActor
            {
                private readonly List<int> _reusable = new();
                private Func<List<int>>? _factory;

                public override void _Process(double delta)
                {
                    int[] initArr = { 1, 2 };
                    int[] colArr = [1, 2];
                    var query = from x in _reusable where x > 0 select x + 1;

                    // Non-allocating paths must NOT trigger GF_Godot_004:
                    var emptySeq = Enumerable.Empty<int>();
                    var asEnum = _reusable.AsEnumerable();
                    ReadOnlySpan<int> span = [1, 2];
                    int[] emptyArr = [];
                    _factory ??= static () => new List<int>();

                    if (initArr.Length + colArr.Length + span.Length + emptyArr.Length < 0
                        && query is not null && emptySeq is not null && asEnum is not null)
                    {
                        _reusable.Clear();
                    }
                }

                public override void _Process(int customCount)
                {
                    var okList = new List<int>();
                    _reusable.AddRange(okList);
                }
            }
        }
        """;

    /// <summary>Verifies GF_Godot_004 catches array initializers, collection expressions, and query syntax while skipping allocation-free and nested-lambda paths.</summary>
    [Test]
    public async Task ProcessAllocationAnalyzer_HandlesInitializersCollectionExpressionsQuerySyntaxAndNonAllocatingPaths()
    {
        const string editorConfig = """
            root = true

            [*.cs]
            dotnet_diagnostic.GF_Godot_004.severity = warning
            """;

        var enabledDiags = await AnalyzerTestRunner.AnalyzeAsync<GodotProcessAllocationAnalyzer>(
            [("GodotStubs.cs", GodotStubs), ("MultiLevelEnemy.cs", MultiLevelProcessSource)],
            editorConfig);

        Assert.Multiple(() =>
        {
            // initArr (1) + colArr (1) + query Where (1) + query Select (1) = 4
            Assert.That(enabledDiags, Has.Length.EqualTo(4));
            Assert.That(enabledDiags.Select(static d => d.Id), Has.All.EqualTo(AnalyzerDiagnosticIds.ProcessHotPathAllocation));
        });
    }

    private const string ExtendedHotPathStubs = """
        // <auto-generated />
        namespace Godot
        {
            public class InputEvent { }

            public class Node
            {
                public virtual void _Process(double delta) { }
                public virtual void _PhysicsProcess(double delta) { }
                public virtual void _Input(InputEvent @event) { }
                public virtual void _UnhandledInput(InputEvent @event) { }
            }

            public class CanvasItem : Node
            {
                public virtual void _Draw() { }
            }
        }

        namespace Godot.Collections
        {
            public class Array { }
            public class Dictionary<TKey, TValue> { }
        }
        """;

    private const string ExtendedHotPathSource = """
        using System.Text;
        using Godot;

        namespace SampleGame
        {
            public sealed class HudCanvas : CanvasItem
            {
                public override void _Input(InputEvent @event)
                {
                    var sb = new StringBuilder();
                    _ = sb;
                }

                public override void _UnhandledInput(InputEvent @event)
                {
                    var arr = new Godot.Collections.Array();
                    _ = arr;
                }

                public override void _Draw()
                {
                    var dict = new Godot.Collections.Dictionary<string, int>();
                    _ = dict;
                }
            }
        }
        """;

    /// <summary>
    ///     Verifies <c>GF_Godot_004</c> also flags <c>Godot.Collections.*</c> and <c>StringBuilder</c> allocations
    ///     inside <c>_Input</c>, <c>_UnhandledInput</c>, and <c>CanvasItem._Draw</c> hot-path callbacks.
    /// </summary>
    [Test]
    public async Task ProcessAllocationAnalyzer_FlagsGodotCollectionsStringBuilderAndInputDrawCallbacks()
    {
        const string editorConfig = """
            root = true

            [*.cs]
            dotnet_diagnostic.GF_Godot_004.severity = warning
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<GodotProcessAllocationAnalyzer>(
            [("stubs/Godot.g.cs", ExtendedHotPathStubs), ("HudCanvas.cs", ExtendedHotPathSource)],
            editorConfig).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(diagnostics, Has.Length.EqualTo(3));
            Assert.That(diagnostics.Select(static d => d.Id), Has.All.EqualTo(AnalyzerDiagnosticIds.ProcessHotPathAllocation));
        });
    }

    private const string HotPathAssetStubs = """
        // <auto-generated />
        namespace Godot
        {
            public class Node
            {
                public virtual void _Ready() { }
                public virtual void _Process(double delta) { }
            }

            public class CanvasItem : Node
            {
                public virtual void _Draw() { }
            }

            public static class GD
            {
                public static object? Load(string path) => null;
                public static T? Load<T>(string path) where T : class => null;
            }

            public static class ResourceLoader
            {
                public static object? Load(string path, string typeHint = "") => null;
                public static T? Load<T>(string path, string typeHint = "") where T : class => null;
            }
        }
        """;

    private const string HotPathAssetLoaderSource = """
        using System;
        using Godot;

        namespace SampleGame
        {
            public sealed class SpriteLoader : CanvasItem
            {
                private Func<object?>? _deferred;

                public override void _Ready()
                {
                    _ = GD.Load("res://ok_ready.tres");
                    _ = ResourceLoader.Load<object>("res://ok_ready_2.tres");
                }

                public override void _Process(double delta)
                {
                    _ = GD.Load("res://bad_a.tres");
                    _ = GD.Load<object>("res://bad_b.tres");
                    _deferred ??= static () => GD.Load("res://ok_lambda.tres");
                }

                public override void _Draw()
                {
                    _ = ResourceLoader.Load("res://bad_c.tres");
                    _ = ResourceLoader.Load<object>("res://bad_d.tres");

                    static object? LoadLater() => ResourceLoader.Load("res://ok_local.tres");
                    _ = LoadLater;
                }
            }
        }
        """;

    private const string RawFileWriteSource = """
        using System.IO;
        using System.Threading.Tasks;

        namespace SampleGame
        {
            public sealed class SaveWriter
            {
                public async Task SaveAllAsync()
                {
                    File.WriteAllText("a.txt", "hi");
                    await File.WriteAllTextAsync("a.txt", "hi");
                    File.WriteAllBytes("a.bin", new byte[1]);
                    await File.WriteAllBytesAsync("a.bin", new byte[1]);
                    File.WriteAllLines("a.txt", new[] { "hi" });
                    await File.WriteAllLinesAsync("a.txt", new[] { "hi" });
                    File.AppendAllText("a.txt", "hi");
                    await File.AppendAllTextAsync("a.txt", "hi");
                    File.AppendAllLines("a.txt", new[] { "hi" });
                    await File.AppendAllLinesAsync("a.txt", new[] { "hi" });
                    using (var sw = File.AppendText("a.txt")) { _ = sw; }
                    using (var fs = File.Create("a.bin")) { _ = fs; }
                    using (var sw = File.CreateText("a.txt")) { _ = sw; }
                    using (var fs = File.OpenWrite("a.bin")) { _ = fs; }
                    File.Copy("a.txt", "b.txt");
                    File.Delete("b.txt");
                    File.Move("a.txt", "b.txt");
                    File.Replace("a.txt", "b.txt", "c.txt");
                    using (var fs = File.Open("a.bin", FileMode.Create, FileAccess.Write)) { _ = fs; }
                    using (var fs = File.Open("a.bin", FileMode.Open)) { _ = fs; }

                    // Read-only calls must NOT trigger GF_Godot_006:
                    _ = File.ReadAllText("a.txt");
                    _ = await File.ReadAllTextAsync("a.txt");
                    _ = File.ReadAllBytes("a.bin");
                    _ = await File.ReadAllBytesAsync("a.bin");
                    _ = File.ReadAllLines("a.txt");
                    _ = await File.ReadAllLinesAsync("a.txt");
                    _ = File.Exists("a.txt");
                    using (var fs = File.Open("a.bin", FileMode.Open, FileAccess.Read)) { _ = fs; }
                    using (var fs = File.Open("a.bin", FileMode.Open, FileAccess.Read, FileShare.Read)) { _ = fs; }
                    using (var fs = File.OpenRead("a.bin")) { _ = fs; }
                    using (var sr = File.OpenText("a.txt")) { _ = sr; }
                }
            }
        }
        """;

    private const string GeneratedRawFileWriteSource = """
        // <auto-generated />
        using System.IO;

        namespace SampleGame
        {
            public sealed class GeneratedSaveWriter
            {
                public void Save() => File.WriteAllText("a.txt", "hi");
            }
        }
        """;

    /// <summary>
    ///     Verifies <c>GF_Godot_004</c> flags direct <c>GD.Load</c> and <c>ResourceLoader.Load</c> calls inside
    ///     hot-path callbacks (<c>_Process</c> / <c>_Draw</c>) while ignoring <c>_Ready</c> and nested functions.
    /// </summary>
    [Test]
    public async Task ProcessAllocationAnalyzer_FlagsDirectGdLoadAndResourceLoaderLoadInHotPathsOnly()
    {
        const string editorConfig = """
            root = true

            [*.cs]
            dotnet_diagnostic.GF_Godot_004.severity = warning
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<GodotProcessAllocationAnalyzer>(
            [("stubs/Godot.g.cs", HotPathAssetStubs), ("SpriteLoader.cs", HotPathAssetLoaderSource)],
            editorConfig).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(diagnostics, Has.Length.EqualTo(4));
            Assert.That(diagnostics.Select(static d => d.Id), Has.All.EqualTo(AnalyzerDiagnosticIds.ProcessHotPathAllocation));
            Assert.That(
                diagnostics.Count(static d =>
                    d.GetMessage().Contains("GD.Load (use GodotAssetCache or GodotThreadedResourceLoader)", StringComparison.Ordinal)),
                Is.EqualTo(2));
            Assert.That(
                diagnostics.Count(static d =>
                    d.GetMessage().Contains("ResourceLoader.Load (use GodotAssetCache or GodotThreadedResourceLoader)", StringComparison.Ordinal)),
                Is.EqualTo(2));
        });
    }

    /// <summary>
    ///     Verifies <c>GF_Godot_006</c> is disabled by default, flags all <c>System.IO.File</c> write/mutation APIs
    ///     when enabled, ignores read-only <c>System.IO.File</c> calls, and skips generated files.
    /// </summary>
    [Test]
    public async Task RawFileWriteAnalyzer_IsDisabledByDefaultAndFlagsWriteMethodsOnlyWhenEnabled()
    {
        var defaultDiags = await AnalyzerTestRunner.AnalyzeAsync<GodotRawFileWriteAnalyzer>(
            [("SaveWriter.cs", RawFileWriteSource)]).ConfigureAwait(false);

        const string editorConfig = """
            root = true

            [*.cs]
            dotnet_diagnostic.GF_Godot_006.severity = warning
            """;

        var enabledDiags = await AnalyzerTestRunner.AnalyzeAsync<GodotRawFileWriteAnalyzer>(
            [("SaveWriter.cs", RawFileWriteSource), ("GeneratedSaveWriter.cs", GeneratedRawFileWriteSource)],
            editorConfig).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(defaultDiags, Is.Empty);
            Assert.That(enabledDiags, Has.Length.EqualTo(20));
            Assert.That(enabledDiags.Select(static d => d.Id), Has.All.EqualTo(AnalyzerDiagnosticIds.RawFileWriteInGameCode));
            Assert.That(enabledDiags.Select(static d => d.GetMessage()), Has.All.Contains("IStorage"));
            Assert.That(enabledDiags.Select(static d => d.GetMessage()), Has.All.Contains("GodotFileStorage"));
            Assert.That(enabledDiags.Select(static d => d.GetMessage()), Has.All.Contains("VersionedDocumentStore<T>"));
            Assert.That(enabledDiags.Select(static d => d.GetMessage()), Has.All.Contains("gft api show IStorage"));
        });
    }
}
