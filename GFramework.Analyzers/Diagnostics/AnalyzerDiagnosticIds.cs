// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Analyzers.Diagnostics;

/// <summary>
///     Defines stable diagnostic identifiers and category names emitted by <c>GFramework.Analyzers</c>.
/// </summary>
public static class AnalyzerDiagnosticIds
{
    /// <summary>
    ///     Diagnostic category for file and partial-type size rules.
    /// </summary>
    public const string SizeCategory = "GFramework.Size";

    /// <summary>
    ///     Diagnostic category for namespace layer and composition-root rules.
    /// </summary>
    public const string ArchitectureCategory = "GFramework.Architecture";

    /// <summary>
    ///     Diagnostic category for resource lease, subscription, pause, and synchronization-context rules.
    /// </summary>
    public const string LifecycleCategory = "GFramework.Lifecycle";

    /// <summary>
    ///     Diagnostic category for invalid <c>.editorconfig</c> analyzer options.
    /// </summary>
    public const string ConfigurationCategory = "GFramework.Configuration";

    /// <summary>
    ///     Diagnostic category for Godot-specific API safety and generated-constant usage rules.
    /// </summary>
    public const string GodotCategory = "GFramework.Godot";

    /// <summary>
    ///     Diagnostic category for compile-time reflection and dynamic-code restriction rules.
    /// </summary>
    public const string ReflectionCategory = "GFramework.Reflection";

    /// <summary>
    ///     Diagnostic category for opt-in simulation determinism guard rules.
    /// </summary>
    public const string DeterminismCategory = "GFramework.Determinism";

    /// <summary>
    ///     Single source file exceeds the configured maximum line count.
    /// </summary>
    public const string FileExceedsMaxLines = "GF_Size_001";

    /// <summary>
    ///     Multi-file partial type exceeds the configured aggregate line or file count.
    /// </summary>
    public const string PartialTypeExceedsLimit = "GF_Size_002";

    /// <summary>Exact per-type source file inventory.</summary>
    public const string PartialFileBaseline = "GF_Size_004";

    /// <summary>
    ///     Source file uses a mechanical numbered split suffix such as <c>.Part1.cs</c> or <c>_part2.cs</c>.
    /// </summary>
    public const string MechanicalSplitFileName = "GF_Size_003";

    /// <summary>
    ///     Source file references a namespace forbidden for its configured architectural layer.
    /// </summary>
    public const string ForbiddenNamespaceDependency = "GF_Arch_001";

    /// <summary>
    ///     Non-composition-root code accesses <c>IArchitecture.Services</c> or injects/resolves a service container.
    /// </summary>
    public const string ServiceLocatorOutsideCompositionRoot = "GF_Arch_002";

    /// <summary>
    ///     Resource lease returned by <c>IResourceManager</c> or <c>IResourceHandle&lt;T&gt;.Retain</c> is not captured.
    /// </summary>
    public const string UncapturedResourceLease = "GF_Life_001";

    /// <summary>
    ///     Disposable handle or token returned by <c>IEventBus</c> or <c>IPauseStackManager</c> is discarded.
    /// </summary>
    public const string DiscardedLifecycleHandle = "GF_Life_002";

    /// <summary>
    ///     <c>ConfigureAwait(false)</c> is called inside a synchronization-context-bound type or file.
    /// </summary>
    public const string ConfigureAwaitFalseInHostContext = "GF_Life_003";

    /// <summary>
    ///     Production Godot code declares an <c>async void</c> method, local function, or lambda.
    /// </summary>
    public const string AsyncVoidInGodotCode = "GF_Life_004";

    /// <summary>
    ///     A <c>Godot.Node</c> subclass subscribes to a long-lived static, viewport/tree, or external service event
    ///     without matching unsubscription or <c>UiSubscriptionScope</c> management (opt-in).
    /// </summary>
    public const string ExternalEventSubscriptionLeak = "GF_Life_005";

    /// <summary>
    ///     An <c>.editorconfig</c> option for <c>GFramework.Analyzers</c> has an invalid value.
    /// </summary>
    public const string InvalidConfigurationOption = "GF_Config_001";

    /// <summary>
    ///     Code calls bare <c>Control.SetAnchorsPreset</c> or <c>SetAnchorsAndOffsetsPreset(..., LayoutPresetMode.KeepSize)</c>.
    /// </summary>
    public const string BareSetAnchorsPreset = "GF_Godot_001";

    /// <summary>
    ///     Code passes a hardcoded input action string literal instead of generated <c>InputActions</c>.
    /// </summary>
    public const string HardcodedInputAction = "GF_Godot_002";

    /// <summary>
    ///     Code uses forbidden runtime reflection, dynamic dispatch, expression compilation, or reflection-based JSON APIs.
    /// </summary>
    public const string ForbiddenReflectionUsage = "GF_Reflect_001";

    /// <summary>
    ///     Code calls inline <c>Godot.Control</c> or <c>Godot.Window</c> <c>AddTheme*Override</c> APIs instead of shared
    ///     theme tokens or variations (opt-in).
    /// </summary>
    public const string InlineThemeOverride = "GF_Godot_003";

    /// <summary>
    ///     Code allocates collections, arrays, <c>StringName</c>/<c>NodePath</c>, or LINQ enumerators inside Godot hot-path
    ///     callbacks (opt-in).
    /// </summary>
    public const string ProcessHotPathAllocation = "GF_Godot_004";

    /// <summary>
    ///     Code passes a hardcoded localization key string literal instead of generated <c>LocalizationKeys</c>.
    /// </summary>
    public const string HardcodedLocalizationKey = "GF_Godot_005";

    /// <summary>
    ///     Code calls direct filesystem write/mutation or <c>ResourceSaver.Save</c> APIs instead of <c>IStorage</c>,
    ///     <c>GodotFileStorage</c>, or <c>VersionedDocumentStore&lt;T&gt;</c> (opt-in).
    /// </summary>
    public const string RawFileWriteInGameCode = "GF_Godot_006";

    /// <summary>
    ///     Code uses a hardcoded theme token string literal matching generated <c>ThemeVariations</c>/<c>ThemeColors</c>/
    ///     <c>ThemeConstants</c>/<c>ThemeFontSizes</c>/<c>ThemeFonts</c>.
    /// </summary>
    public const string HardcodedThemeToken = "GF_Godot_007";

    /// <summary>
    ///     Localization formatting call passes a format argument count that mismatches <c>[LocalizationArity(N)]</c>.
    /// </summary>
    public const string LocalizationFormatArityMismatch = "GF_Godot_008";

    /// <summary>
    ///     Code passes a raw string literal to <c>ShaderMaterial.SetShaderParameter</c> or
    ///     <c>GetShaderParameter</c> instead of a cached <c>StringName</c> or generated <c>ShaderParams</c> constant (opt-in).
    /// </summary>
    public const string HardcodedShaderParameter = "GF_Godot_009";

    /// <summary>
    ///     Code calls non-deterministic wall-clock, random, or GUID runtime APIs in a determinism-guarded layer (opt-in).
    /// </summary>
    public const string NonDeterministicApiUsage = "GF_Det_001";
}
