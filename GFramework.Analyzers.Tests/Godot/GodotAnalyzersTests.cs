// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Linq;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Godot;
using GFramework.Analyzers.Tests.Helpers;

namespace GFramework.Analyzers.Tests.Godot;

/// <summary>
///     Verifies <see cref="GodotControlAnchorAnalyzer" /> (<c>GF_Godot_001</c>) and
///     <see cref="GodotHardcodedInputActionAnalyzer" /> (<c>GF_Godot_002</c>).
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotAnalyzersTests
{
    private const string GodotStubs = """
        namespace Godot
        {
            public sealed class StringName
            {
                public StringName(string value) => Value = value;
                public string Value { get; }
                public static implicit operator StringName(string value) => new(value);
            }

            public class Control
            {
                public enum LayoutPreset { FullRect = 15 }
                public void SetAnchorsPreset(LayoutPreset preset) { }
                public void SetAnchorsAndOffsetsPreset(LayoutPreset preset) { }
            }

            public class PanelContainer : Control { }

            public static class Input
            {
                public static bool IsActionPressed(StringName action) => false;
                public static float GetAxis(StringName negativeAction, StringName positiveAction) => 0f;
            }

            public class InputEvent
            {
                public bool IsActionPressed(StringName action) => false;
            }
        }

        namespace GFramework.Godot.Generated
        {
            public static partial class InputActions
            {
                public const string BattlePause = "battle_pause";
                public const string GlobalMute = "global_mute";
            }
        }
        """;

    /// <summary>
    ///     Verifies bare <c>SetAnchorsPreset</c> triggers <c>GF_Godot_001</c> while <c>SetAnchorsAndOffsetsPreset</c> does not.
    /// </summary>
    [Test]
    public async Task ControlAnchorAnalyzer_FlagsBareSetAnchorsPresetOnly()
    {
        const string source = """
            using Godot;

            namespace SampleUi
            {
                public sealed class SampleOverlay
                {
                    public void Setup(PanelContainer panel)
                    {
                        panel.SetAnchorsPreset(Control.LayoutPreset.FullRect);
                        panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
                    }
                }
            }
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<GodotControlAnchorAnalyzer>(
            [("GodotStubs.cs", GodotStubs), ("SampleOverlay.cs", source)]);

        Assert.Multiple(() =>
        {
            Assert.That(diagnostics.Select(static d => d.Id), Is.EqualTo((string[])[AnalyzerDiagnosticIds.BareSetAnchorsPreset]));
            Assert.That(diagnostics[0].GetMessage(), Does.Contain("GodotControlAnchors.Pin*"));
        });
    }

    /// <summary>
    ///     Verifies hardcoded input action literals trigger <c>GF_Godot_002</c> in Godot input APIs and configured helpers,
    ///     while references to <c>InputActions.*</c> and unknown strings are accepted.
    /// </summary>
    [Test]
    public async Task HardcodedInputActionAnalyzer_FlagsLiteralsAndConfiguredHelpers()
    {
        const string source = """
            using GFramework.Godot.Generated;
            using Godot;

            namespace SampleUi
            {
                public sealed class KeyHints
                {
                    public string GetActionKeyLabel(string action) => action;

                    public bool Check(InputEvent ev)
                    {
                        var a = ev.IsActionPressed("battle_pause");
                        var b = Input.IsActionPressed(InputActions.BattlePause);
                        var c = Input.IsActionPressed("unrelated_action");
                        var d = GetActionKeyLabel("global_mute");
                        var e = GetActionKeyLabel(InputActions.GlobalMute);
                        var f = Input.GetAxis("battle_pause", InputActions.GlobalMute);
                        return a && b && c && d.Length > 0 && e.Length > 0 && f >= 0f;
                    }
                }
            }
            """;

        const string editorConfig = """
            root = true

            [*.cs]
            gframework_godot.input_action_methods = GetActionKeyLabel
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<GodotHardcodedInputActionAnalyzer>(
            [("GodotStubs.cs", GodotStubs), ("KeyHints.cs", source)],
            editorConfig);

        Assert.Multiple(() =>
        {
            Assert.That(diagnostics.Length, Is.EqualTo(3));
            Assert.That(diagnostics.Select(static d => d.Id), Has.All.EqualTo(AnalyzerDiagnosticIds.HardcodedInputAction));
            Assert.That(diagnostics.Select(static d => d.GetMessage()), Has.Some.Contains("InputActions.BattlePause"));
            Assert.That(diagnostics.Select(static d => d.GetMessage()), Has.Some.Contains("InputActions.GlobalMute"));
        });
    }
}
