// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Linq;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Godot;
using GFramework.Analyzers.Tests.Helpers;

namespace GFramework.Analyzers.Tests.Godot;

/// <summary>
///     Verifies <see cref="GodotControlAnchorAnalyzer" /> (<c>GF_Godot_001</c>),
///     <see cref="GodotHardcodedInputActionAnalyzer" /> (<c>GF_Godot_002</c>), and
///     <see cref="GodotHardcodedLocalizationKeyAnalyzer" /> (<c>GF_Godot_005</c>).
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

    private const string LocalizationKeysStub = """
        // <auto-generated />
        namespace GFramework.Godot.Generated
        {
            public static partial class LocalizationKeys
            {
                public const string RawKeyPattern = @"\b(?:menu|items)\.[A-Za-z0-9_]+\b";
                public const string FlatKey = "flat_key";

                public static partial class L10n
                {
                    public const string MenuPlay = "menu.play";
                    public const string MenuQuit = "menu.quit";
                }

                public static partial class Items
                {
                    public const string One = "items.one";
                    public const string Many = "items.many";
                }
            }
        }
        """;

    private const string HardcodedLocalizationBuiltInSource = """
        using GFramework.Core.Abstractions.Localization;
        using GFramework.Godot.Generated;
        using Godot;

        namespace SampleUi
        {
            public sealed class MenuLabels
            {
                public string ResolveLabel(string key) => key;
                public string LookupText(string key) => key;
                public string UnrelatedMethod(string value) => value;

                public void Render(ILocalizationService loc, Node node)
                {
                    _ = loc.Get("menu.play");
                    _ = loc.TryGet("menu.quit", out _);
                    _ = loc.HasKey("menu.play");
                    _ = TranslationServer.Translate("menu.play");
                    _ = TranslationServer.Translate(new StringName("menu.quit"));
                    _ = TranslationServer.TranslatePlural("items.one", "items.many", 2);
                    _ = node.Tr("menu.play");
                    _ = node.TrN("items.one", "items.many", 2);
                    _ = ResolveLabel("flat_key");
                    _ = LookupText("menu.play");

                    // Allowed paths that must NOT trigger GF_Godot_005 (including Godot translation contexts):
                    _ = loc.Get(LocalizationKeys.L10n.MenuPlay);
                    _ = loc.Get(LocalizationKeys.L10n.MenuPlay, "menu.play");
                    _ = node.Tr(LocalizationKeys.L10n.MenuPlay, "menu.play");
                    _ = node.TrN(LocalizationKeys.Items.One, LocalizationKeys.Items.Many, 2, "menu.play");
                    _ = TranslationServer.Translate(LocalizationKeys.L10n.MenuPlay, "menu.play");
                    _ = TranslationServer.TranslatePlural(LocalizationKeys.Items.One, LocalizationKeys.Items.Many, 2, "menu.play");
                    _ = loc.Get("unrelated.key");
                    _ = loc.Get("");
                    _ = loc.Get(@"\b(?:menu|items)\.[A-Za-z0-9_]+\b");
                    _ = UnrelatedMethod("menu.play");
                }
            }
        }
        """;

    /// <summary>
    ///     Verifies <see cref="GodotHardcodedLocalizationKeyAnalyzer" /> flags matching literals (including
    ///     <c>new StringName(...)</c>) in key parameters of <c>ILocalizationService</c>, <c>Godot.TranslationServer</c>,
    ///     <c>Godot.GodotObject</c>, and configured <c>gframework_godot.localization_methods</c> helpers while
    ///     ignoring translation context arguments, format arguments, unknown keys, <c>RawKeyPattern</c>, empty literals,
    ///     and generated constant references.
    /// </summary>
    [Test]
    public async Task HardcodedLocalizationKeyAnalyzer_FlagsBuiltInMethodsStringNameAndConfiguredHelpers()
    {
        const string editorConfig = """
            root = true

            [*.cs]
            gframework_godot.localization_methods = ResolveLabel, LookupText
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<GodotHardcodedLocalizationKeyAnalyzer>(
            [
                ("stubs/Godot.g.cs", GFrameworkTestStubs.GodotStubs),
                ("stubs/Localization.g.cs", GFrameworkTestStubs.LocalizationStubs),
                ("stubs/LocalizationKeys.g.cs", LocalizationKeysStub),
                ("MenuLabels.cs", HardcodedLocalizationBuiltInSource),
            ],
            editorConfig).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(diagnostics, Has.Length.EqualTo(12));
            Assert.That(diagnostics.Select(static d => d.Id), Has.All.EqualTo(AnalyzerDiagnosticIds.HardcodedLocalizationKey));
            Assert.That(diagnostics.Select(static d => d.GetMessage()), Has.Some.Contains("LocalizationKeys.L10n.MenuPlay"));
            Assert.That(diagnostics.Select(static d => d.GetMessage()), Has.Some.Contains("LocalizationKeys.FlatKey"));
            Assert.That(diagnostics.Select(static d => d.GetMessage()), Has.All.Contains("gft api show ILocalizationService"));
            Assert.That(diagnostics[0].Properties["LocalizationNamespace"], Is.EqualTo("GFramework.Godot.Generated"));
            Assert.That(diagnostics[0].Properties["LocalizationMemberAccess"], Is.EqualTo("L10n.MenuPlay"));
        });
    }

    /// <summary>
    ///     Verifies <see cref="GodotHardcodedLocalizationKeyAnalyzer" /> resolves <c>LocalizationKeys</c> from a
    ///     custom <c>build_property.GFrameworkLocalizationNamespace</c> global option.
    /// </summary>
    [Test]
    public async Task HardcodedLocalizationKeyAnalyzer_HonorsCustomLocalizationNamespace()
    {
        const string customKeysStub = """
            // <auto-generated />
            namespace CustomGame.L10n
            {
                public static partial class LocalizationKeys
                {
                    public static partial class Hud
                    {
                        public const string Score = "hud.score";
                    }
                }
            }
            """;

        const string source = """
            using GFramework.Core.Abstractions.Localization;

            namespace SampleUi
            {
                public sealed class HudScore
                {
                    public string Format(ILocalizationService loc) => loc.Get("hud.score");
                }
            }
            """;

        const string globalConfig = """
            is_global = true
            build_property.GFrameworkLocalizationNamespace = CustomGame.L10n
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeWithGlobalConfigsAsync<GodotHardcodedLocalizationKeyAnalyzer>(
            [
                ("stubs/Localization.g.cs", GFrameworkTestStubs.LocalizationStubs),
                ("stubs/CustomKeys.g.cs", customKeysStub),
                ("HudScore.cs", source),
            ],
            [("/build.globalconfig", globalConfig)]).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(diagnostics, Has.Length.EqualTo(1));
            Assert.That(diagnostics[0].Id, Is.EqualTo(AnalyzerDiagnosticIds.HardcodedLocalizationKey));
            Assert.That(diagnostics[0].GetMessage(), Does.Contain("LocalizationKeys.Hud.Score"));
            Assert.That(diagnostics[0].Properties["LocalizationNamespace"], Is.EqualTo("CustomGame.L10n"));
            Assert.That(diagnostics[0].Properties["LocalizationMemberAccess"], Is.EqualTo("Hud.Score"));
        });
    }

    /// <summary>
    ///     Verifies <see cref="GodotHardcodedLocalizationKeyAnalyzer" /> stays silent when <c>LocalizationKeys</c>
    ///     is absent from the compilation and skips generated source files.
    /// </summary>
    [Test]
    public async Task HardcodedLocalizationKeyAnalyzer_IsSilentWhenTypeMissingAndSkipsGeneratedCode()
    {
        const string sourceWithoutGeneratedHeader = """
            using GFramework.Core.Abstractions.Localization;

            namespace SampleUi
            {
                public sealed class PlainCaller
                {
                    public string Read(ILocalizationService loc) => loc.Get("menu.play");
                }
            }
            """;

        const string generatedCaller = """
            // <auto-generated />
            using GFramework.Core.Abstractions.Localization;

            namespace SampleUi
            {
                public sealed class GeneratedCaller
                {
                    public string Read(ILocalizationService loc) => loc.Get("menu.play");
                }
            }
            """;

        var missingTypeDiags = await AnalyzerTestRunner.AnalyzeAsync<GodotHardcodedLocalizationKeyAnalyzer>(
            [
                ("stubs/Localization.g.cs", GFrameworkTestStubs.LocalizationStubs),
                ("PlainCaller.cs", sourceWithoutGeneratedHeader),
            ]).ConfigureAwait(false);

        var generatedCodeDiags = await AnalyzerTestRunner.AnalyzeAsync<GodotHardcodedLocalizationKeyAnalyzer>(
            [
                ("stubs/Localization.g.cs", GFrameworkTestStubs.LocalizationStubs),
                ("stubs/LocalizationKeys.g.cs", LocalizationKeysStub),
                ("GeneratedCaller.cs", generatedCaller),
            ]).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(missingTypeDiags, Is.Empty);
            Assert.That(generatedCodeDiags, Is.Empty);
        });
    }
}
