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

    private const string ThemeFacadeUiThemeSource = """
        using Godot;

        namespace SampleUi.Theme
        {
            public static class UiTheme
            {
                public static void ApplyPrimary(Button button)
                {
                    button.AddThemeColorOverride("font_color", new object());
                }

                public static class NestedStyler
                {
                    public static void ApplyFont(Button button)
                    {
                        button.AddThemeFontSizeOverride("font_size", 18);
                    }
                }
            }
        }
        """;

    private const string ThemeFacadePathAllowedSource = """
        using Godot;

        namespace SampleUi.Styling
        {
            public sealed class PaletteBinder
            {
                public void Apply(Button button) => button.AddThemeConstantOverride("separation", 8);
            }
        }
        """;

    private const string ThemeFacadeDisallowedHudSource = """
        using Godot;

        namespace SampleUi.Hud
        {
            public sealed class HudPanel
            {
                public void Style(Button button) => button.AddThemeColorOverride("font_color", new object());
            }
        }
        """;

    /// <summary>
    ///     Verifies <c>gframework_theme_facade_types</c> and <c>gframework_theme_facade_paths</c> exempt centralized
    ///     UI theme facades from <c>GF_Godot_003</c> while continuing to flag scattered inline overrides.
    /// </summary>
    [Test]
    public async Task InlineThemeOverrideAnalyzer_RespectsFacadeTypesAndPathsAllowlist()
    {
        const string editorConfig = """
            root = true

            [*.cs]
            dotnet_diagnostic.GF_Godot_003.severity = error
            gframework_theme_facade_types = UiTheme, *StyleFacade
            gframework_theme_facade_paths = game/UI/Theme/**
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<GodotInlineThemeOverrideAnalyzer>(
            [
                ("stubs/Godot.g.cs", GodotStubs),
                ("game/UI/UiTheme.cs", ThemeFacadeUiThemeSource),
                ("game/UI/Theme/PaletteBinder.cs", ThemeFacadePathAllowedSource),
                ("game/UI/HudPanel.cs", ThemeFacadeDisallowedHudSource),
            ],
            editorConfig).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(diagnostics, Has.Length.EqualTo(1));
            Assert.That(diagnostics[0].Id, Is.EqualTo(AnalyzerDiagnosticIds.InlineThemeOverride));
            Assert.That(diagnostics[0].Location.SourceTree?.FilePath, Is.EqualTo("game/UI/HudPanel.cs"));
        });
    }

    private const string GodotFileAccessStubs = """
        // <auto-generated />
        namespace Godot
        {
            public sealed class FileAccess
            {
                public enum ModeFlags : long
                {
                    Read = 1,
                    Write = 2,
                    ReadWrite = 3,
                    WriteRead = 7,
                }

                public static FileAccess? Open(string path, ModeFlags flags) => null;
                public static FileAccess? OpenEncrypted(string path, ModeFlags flags, byte[] key) => null;
                public static FileAccess? OpenEncryptedWithPass(string path, ModeFlags flags, string pass) => null;
                public static FileAccess? OpenCompressed(string path, ModeFlags flags, int compressionMode = 0) => null;
            }
        }
        """;

    private const string RawFileWriteBlindSpotSource = """
        using System.IO;
        using Godot;

        namespace SampleGame.Gameplay
        {
            public sealed class SneakyPersistence
            {
                public void Run()
                {
                    // Godot.FileAccess write/read-write modes must be flagged (6 calls):
                    _ = Godot.FileAccess.Open("user://a.json", Godot.FileAccess.ModeFlags.Write);
                    _ = Godot.FileAccess.Open("user://a.json", Godot.FileAccess.ModeFlags.ReadWrite);
                    _ = Godot.FileAccess.Open("user://a.json", Godot.FileAccess.ModeFlags.WriteRead);
                    _ = Godot.FileAccess.OpenEncrypted("user://a.bin", Godot.FileAccess.ModeFlags.Write, new byte[16]);
                    _ = Godot.FileAccess.OpenEncryptedWithPass("user://a.bin", Godot.FileAccess.ModeFlags.WriteRead, "pw");
                    _ = Godot.FileAccess.OpenCompressed("user://a.bin", Godot.FileAccess.ModeFlags.Write);

                    // System.IO.FileStream write/create/append/default-readwrite must be flagged (9 calls):
                    using (var s1 = new FileStream("a.bin", FileMode.Create)) { _ = s1; }
                    using (var s2 = new FileStream("a.bin", FileMode.CreateNew)) { _ = s2; }
                    using (var s3 = new FileStream("a.bin", FileMode.OpenOrCreate)) { _ = s3; }
                    using (var s4 = new FileStream("a.bin", FileMode.Truncate)) { _ = s4; }
                    using (var s5 = new FileStream("a.bin", FileMode.Append)) { _ = s5; }
                    using (var s6 = new FileStream("a.bin", FileMode.Open)) { _ = s6; }
                    using (var s7 = new FileStream("a.bin", FileMode.Open, System.IO.FileAccess.Write)) { _ = s7; }
                    using (var s8 = new FileStream("a.bin", FileMode.Open, System.IO.FileAccess.ReadWrite)) { _ = s8; }
                    using (var s9 = new FileStream("a.bin", new FileStreamOptions { Mode = FileMode.Create, Access = System.IO.FileAccess.Write })) { _ = s9; }

                    // Read-only calls must NOT be flagged:
                    _ = Godot.FileAccess.Open("user://a.json", Godot.FileAccess.ModeFlags.Read);
                    _ = Godot.FileAccess.OpenEncryptedWithPass("user://a.bin", Godot.FileAccess.ModeFlags.Read, "pw");
                    using (var r1 = new FileStream("a.bin", FileMode.Open, System.IO.FileAccess.Read)) { _ = r1; }
                    using (var r2 = new FileStream("a.bin", FileMode.Open, System.IO.FileAccess.Read, FileShare.Read)) { _ = r2; }
                    using (var r3 = new FileStream("a.bin", new FileStreamOptions { Mode = FileMode.Open, Access = System.IO.FileAccess.Read })) { _ = r3; }
                }
            }
        }
        """;

    /// <summary>
    ///     Verifies <c>GF_Godot_006</c> flags <c>Godot.FileAccess.Open*</c> write modes and writable
    ///     <c>System.IO.FileStream</c> constructions, ignores read-only usages, and honors
    ///     <c>gframework_raw_file_write_allowed_paths</c>.
    /// </summary>
    [Test]
    public async Task RawFileWriteAnalyzer_FlagsGodotFileAccessAndFileStreamAndHonorsAllowedPaths()
    {
        const string editorConfig = """
            root = true

            [*.cs]
            dotnet_diagnostic.GF_Godot_006.severity = error
            gframework_raw_file_write_allowed_paths = game/Storage/**, tests/Acceptance/**, tools/
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<GodotRawFileWriteAnalyzer>(
            [
                ("stubs/GodotFileAccess.g.cs", GodotFileAccessStubs),
                ("game/Gameplay/SneakyPersistence.cs", RawFileWriteBlindSpotSource),
                ("game/Storage/GodotSaveDriver.cs", RawFileWriteBlindSpotSource),
                ("tests/Acceptance/HarnessWriter.cs", RawFileWriteBlindSpotSource),
                ("tools/PackTool.cs", RawFileWriteBlindSpotSource),
            ],
            editorConfig).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(diagnostics, Has.Length.EqualTo(15));
            Assert.That(diagnostics.Select(static d => d.Id), Has.All.EqualTo(AnalyzerDiagnosticIds.RawFileWriteInGameCode));
            Assert.That(
                diagnostics.Select(static d => d.Location.SourceTree?.FilePath),
                Has.All.EqualTo("game/Gameplay/SneakyPersistence.cs"));
            Assert.That(diagnostics.Count(static d => d.GetMessage().Contains("Godot.FileAccess.", StringComparison.Ordinal)), Is.EqualTo(6));
            Assert.That(diagnostics.Count(static d => d.GetMessage().Contains("new System.IO.FileStream", StringComparison.Ordinal)), Is.EqualTo(9));
        });
    }

    private const string InputAndFrameHotPathSource = """
        using System.Collections.Generic;
        using System.Text;
        using Godot;

        namespace SampleGame
        {
            public sealed class InputAndFrameNode : CanvasItem
            {
                public override void _Process(double delta)
                {
                    var list = new List<int>();
                    _ = list;
                }

                public override void _PhysicsProcess(double delta)
                {
                    var arr = new int[2];
                    _ = arr;
                }

                public override void _Draw()
                {
                    var dict = new Godot.Collections.Dictionary<string, int>();
                    _ = dict;
                }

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
            }
        }
        """;

    /// <summary>
    ///     Verifies <c>gframework_hotpath_check_input_methods = false</c> excludes <c>_Input</c> and
    ///     <c>_UnhandledInput</c> from <c>GF_Godot_004</c> while continuing to flag <c>_Process</c>,
    ///     <c>_PhysicsProcess</c>, and <c>_Draw</c>.
    /// </summary>
    [Test]
    public async Task ProcessAllocationAnalyzer_RespectsHotPathCheckInputMethodsOption()
    {
        const string defaultConfig = """
            root = true

            [*.cs]
            dotnet_diagnostic.GF_Godot_004.severity = warning
            """;

        const string optOutInputConfig = """
            root = true

            [*.cs]
            dotnet_diagnostic.GF_Godot_004.severity = warning
            gframework_hotpath_check_input_methods = false
            """;

        var defaultDiags = await AnalyzerTestRunner.AnalyzeAsync<GodotProcessAllocationAnalyzer>(
            [("stubs/Godot.g.cs", ExtendedHotPathStubs), ("InputAndFrameNode.cs", InputAndFrameHotPathSource)],
            defaultConfig).ConfigureAwait(false);

        var optOutDiags = await AnalyzerTestRunner.AnalyzeAsync<GodotProcessAllocationAnalyzer>(
            [("stubs/Godot.g.cs", ExtendedHotPathStubs), ("InputAndFrameNode.cs", InputAndFrameHotPathSource)],
            optOutInputConfig).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(defaultDiags, Has.Length.EqualTo(5));
            Assert.That(optOutDiags, Has.Length.EqualTo(3));
            Assert.That(optOutDiags.Select(static d => d.GetMessage()), Has.None.Contains("'_Input'"));
            Assert.That(optOutDiags.Select(static d => d.GetMessage()), Has.None.Contains("'_UnhandledInput'"));
        });
    }

    private const string GenericNestedThemeFacadeSource = """
        using Godot;

        namespace Demo
        {
            public static class Styles<T>
            {
                public sealed class ThemeFacade
                {
                    public void Apply(Button button) => button.AddThemeColorOverride("font_color", new object());
                }

                public sealed class OtherPanel
                {
                    public void Apply(Button button) => button.AddThemeColorOverride("font_color", new object());
                }
            }
        }
        """;

    /// <summary>
    ///     Verifies <c>gframework_theme_facade_types</c> strips generic type parameter lists without truncating
    ///     nested types such as <c>Demo.Styles&lt;T&gt;.ThemeFacade</c>.
    /// </summary>
    [Test]
    public async Task InlineThemeOverrideAnalyzer_MatchesNestedFacadeInsideGenericType()
    {
        const string editorConfig = """
            root = true

            [*.cs]
            dotnet_diagnostic.GF_Godot_003.severity = error
            gframework_theme_facade_types = Demo.Styles.ThemeFacade
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<GodotInlineThemeOverrideAnalyzer>(
            [
                ("stubs/Godot.g.cs", GodotStubs),
                ("game/UI/GenericStyles.cs", GenericNestedThemeFacadeSource),
            ],
            editorConfig).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(diagnostics, Has.Length.EqualTo(1));
            Assert.That(diagnostics[0].Id, Is.EqualTo(AnalyzerDiagnosticIds.InlineThemeOverride));
            Assert.That(diagnostics[0].Location.GetLineSpan().StartLinePosition.Line, Is.GreaterThan(10));
        });
    }

    private const string NonConstantFileWriteSource = """
        using System.IO;
        using Godot;

        namespace SampleGame.Gameplay
        {
            public sealed class DynamicFileWriter
            {
                public void Run(
                    FileStreamOptions externalOptions,
                    FileMode dynamicMode,
                    System.IO.FileAccess dynamicAccess,
                    Godot.FileAccess.ModeFlags dynamicFlags)
                {
                    // Non-constant options/flags cannot be proven read-only and must be flagged (4 calls):
                    using (var s1 = new FileStream("a.bin", externalOptions)) { _ = s1; }
                    using (var s2 = new FileStream("a.bin", new FileStreamOptions { Mode = dynamicMode, Access = System.IO.FileAccess.Read })) { _ = s2; }
                    using (var s3 = new FileStream("a.bin", new FileStreamOptions { Mode = FileMode.Open, Access = dynamicAccess })) { _ = s3; }
                    _ = Godot.FileAccess.Open("user://a.bin", dynamicFlags);

                    // Proven read-only calls must remain exempt:
                    const Godot.FileAccess.ModeFlags readOnlyMode = Godot.FileAccess.ModeFlags.Read;
                    _ = Godot.FileAccess.Open("user://a.bin", readOnlyMode);
                    using (var r1 = new FileStream("a.bin", new FileStreamOptions())) { _ = r1; }
                }
            }
        }
        """;

    /// <summary>
    ///     Verifies <c>GF_Godot_006</c> reports non-constant <c>FileStreamOptions</c>, non-constant
    ///     <c>Mode</c>/<c>Access</c> initializers, and non-constant <c>Godot.FileAccess.ModeFlags</c> while
    ///     exempting proven read-only defaults and constants.
    /// </summary>
    [Test]
    public async Task RawFileWriteAnalyzer_FlagsNonConstantFileStreamOptionsAndGodotModeFlags()
    {
        const string editorConfig = """
            root = true

            [*.cs]
            dotnet_diagnostic.GF_Godot_006.severity = error
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<GodotRawFileWriteAnalyzer>(
            [
                ("stubs/GodotFileAccess.g.cs", GodotFileAccessStubs),
                ("game/Gameplay/DynamicFileWriter.cs", NonConstantFileWriteSource),
            ],
            editorConfig).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(diagnostics, Has.Length.EqualTo(4));
            Assert.That(diagnostics.Select(static d => d.Id), Has.All.EqualTo(AnalyzerDiagnosticIds.RawFileWriteInGameCode));
            Assert.That(diagnostics.Count(static d => d.GetMessage().Contains("new System.IO.FileStream", StringComparison.Ordinal)), Is.EqualTo(3));
            Assert.That(diagnostics.Count(static d => d.GetMessage().Contains("Godot.FileAccess.Open", StringComparison.Ordinal)), Is.EqualTo(1));
        });
    }
}
