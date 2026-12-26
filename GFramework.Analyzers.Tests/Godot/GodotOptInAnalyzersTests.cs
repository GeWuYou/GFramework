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
                public void AddThemeFontSizeOverride(string name, int size) { }
                public void AddThemeStyleboxOverride(string name, object style) { }
                public void AddThemeConstantOverride(string name, int constant) { }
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
                        button.AddThemeFontSizeOverride("font_size", 16);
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
            Assert.That(enabledDiags, Has.Length.EqualTo(2));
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
}
