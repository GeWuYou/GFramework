// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Linq;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Godot;
using GFramework.Analyzers.Tests.Helpers;

namespace GFramework.Analyzers.Tests.Godot;

/// <summary>
///     Verifies opt-in analyzers <see cref="GodotInlineThemeOverrideAnalyzer" /> (<c>GF_Godot_003</c>) and
///     <see cref="GodotProcessAllocationAnalyzer" /> (<c>GF_Godot_004</c>).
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
}
