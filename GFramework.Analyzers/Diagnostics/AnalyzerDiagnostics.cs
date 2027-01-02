// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Microsoft.CodeAnalysis;

namespace GFramework.Analyzers.Diagnostics;

/// <summary>
///     Central registry of all <see cref="DiagnosticDescriptor" /> instances produced by <c>GFramework.Analyzers</c>.
/// </summary>
public static class AnalyzerDiagnostics
{
    private const string HelpLinkBase = "https://gewuyou.github.io/GFramework/analyzers/";

    /// <summary>
    ///     Builds the official documentation anchor URI for a specific analyzer rule identifier.
    /// </summary>
    /// <param name="ruleId">The diagnostic identifier (for example <c>GF_Life_002</c>).</param>
    /// <returns>The documentation URL with its lowercase hyphenated rule anchor.</returns>
    public static string BuildHelpLinkUri(string ruleId)
    {
        return string.Concat(HelpLinkBase, "#", ruleId.ToLowerInvariant().Replace('_', '-'));
    }

    /// <summary>Reports a malformed or outdated opt-in source inventory.</summary>
    public static readonly DiagnosticDescriptor PartialFileBaseline = new(
        AnalyzerDiagnosticIds.PartialFileBaseline, "Check partial type file inventory",
        "Partial file baseline: {0}", AnalyzerDiagnosticIds.SizeCategory,
        DiagnosticSeverity.Warning, isEnabledByDefault: true,
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.PartialFileBaseline),
        customTags: [WellKnownDiagnosticTags.CompilationEnd]);

    /// <summary>
    ///     Diagnostic reported when a non-generated C# source file exceeds <c>gframework_size.max_file_lines</c>.
    /// </summary>
    public static readonly DiagnosticDescriptor FileExceedsMaxLines = new(
        id: AnalyzerDiagnosticIds.FileExceedsMaxLines,
        title: "Source file exceeds configured maximum line count",
        messageFormat: "File '{0}' has {1} {2} lines, exceeding the configured limit of {3}",
        category: AnalyzerDiagnosticIds.SizeCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Keep individual C# source files focused and below the configured layer line ceiling.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.FileExceedsMaxLines));

    /// <summary>
    ///     Diagnostic reported when a multi-file partial type exceeds configured aggregate line or file limits.
    /// </summary>
    public static readonly DiagnosticDescriptor PartialTypeExceedsLimit = new(
        id: AnalyzerDiagnosticIds.PartialTypeExceedsLimit,
        title: "Partial type exceeds configured aggregate size limit",
        messageFormat: "Partial type '{0}' spans {1} files with {2} {3} lines, exceeding the configured limit ({4})",
        category: AnalyzerDiagnosticIds.SizeCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Split overly large multi-file partial types into collaborating domain types rather than hiding growth across partial files.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.PartialTypeExceedsLimit));

    /// <summary>
    ///     Diagnostic reported when a C# file uses a mechanical numbered split filename.
    /// </summary>
    public static readonly DiagnosticDescriptor MechanicalSplitFileName = new(
        id: AnalyzerDiagnosticIds.MechanicalSplitFileName,
        title: "Avoid mechanical numbered split filenames",
        messageFormat: "File '{0}' uses a mechanical numbered split suffix; name files by semantic domain or responsibility instead",
        category: AnalyzerDiagnosticIds.SizeCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Split large files along semantic domain or responsibility boundaries instead of numbered parts.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.MechanicalSplitFileName));

    /// <summary>
    ///     Diagnostic reported when code references a namespace forbidden by <c>gframework_arch.forbidden_namespaces</c>.
    /// </summary>
    public static readonly DiagnosticDescriptor ForbiddenNamespaceDependency = new(
        id: AnalyzerDiagnosticIds.ForbiddenNamespaceDependency,
        title: "Type references a forbidden namespace for this architectural layer",
        messageFormat: "Reference to namespace '{0}' is forbidden by layer rule '{1}'",
        category: AnalyzerDiagnosticIds.ArchitectureCategory,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Preserve architectural layer boundaries configured via gframework_arch.forbidden_namespaces in .editorconfig.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.ForbiddenNamespaceDependency));

    /// <summary>
    ///     Diagnostic reported when code outside a composition root resolves from or injects a DI container.
    /// </summary>
    public static readonly DiagnosticDescriptor ServiceLocatorOutsideCompositionRoot = new(
        id: AnalyzerDiagnosticIds.ServiceLocatorOutsideCompositionRoot,
        title: "Do not resolve or inject service container outside composition root",
        messageFormat: "Avoid {0} outside a composition root; inject concrete dependencies via constructors instead",
        category: AnalyzerDiagnosticIds.ArchitectureCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Business and presentation types should receive dependencies explicitly rather than resolving services through IArchitecture.Services or IServiceProvider.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.ServiceLocatorOutsideCompositionRoot));

    /// <summary>
    ///     Diagnostic reported when a resource lease handle is discarded or dereferenced without capture.
    /// </summary>
    public static readonly DiagnosticDescriptor UncapturedResourceLease = new(
        id: AnalyzerDiagnosticIds.UncapturedResourceLease,
        title: "Resource lease must be captured and disposed",
        messageFormat: "Capture and dispose the resource lease returned by '{0}' instead of discarding or dereferencing it inline",
        category: AnalyzerDiagnosticIds.LifecycleCategory,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Resource handles hold manager reference counts until disposed; failing to capture the handle permanently leaks the lease.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.UncapturedResourceLease));

    /// <summary>
    ///     Diagnostic reported when an event subscription, bindable-property registration, store subscription, signal
    ///     disposable, pause handle, or <c>UiSubscriptionScope</c> is discarded or left unbound/undisposed.
    /// </summary>
    public static readonly DiagnosticDescriptor DiscardedLifecycleHandle = new(
        id: AnalyzerDiagnosticIds.DiscardedLifecycleHandle,
        title: "Event subscription or pause handle must be captured",
        messageFormat: "Capture the handle returned by '{0}' so it can be disposed or popped, or assign to '_' to discard explicitly",
        category: AnalyzerDiagnosticIds.LifecycleCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Ignoring IEventBus, IEvent, IReadonlyBindableProperty, IReadonlyStore, IPauseStackManager, GodotPauseHandler.BindGroup, SignalBuilder.ToDisposable handles, or leaving UiSubscriptionScope unbound/undisposed leaks subscriptions or holds pause stack frames.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.DiscardedLifecycleHandle));

    /// <summary>
    ///     Diagnostic reported when <c>ConfigureAwait(false)</c> is called inside a synchronization-context-bound type.
    /// </summary>
    public static readonly DiagnosticDescriptor ConfigureAwaitFalseInHostContext = new(
        id: AnalyzerDiagnosticIds.ConfigureAwaitFalseInHostContext,
        title: "Do not use ConfigureAwait(false) in synchronization-context-bound types",
        messageFormat: "Avoid ConfigureAwait(false) in '{0}' because continuations must preserve the host SynchronizationContext",
        category: AnalyzerDiagnosticIds.LifecycleCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Godot.Node subclasses, SceneBehaviorBase<T> subclasses, IGodotUiLifecycle implementations, GodotUiView, IAsyncArchitectureHost implementations, and files marked require_synchronization_context must not drop the host synchronization context.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.ConfigureAwaitFalseInHostContext));

    /// <summary>
    ///     Diagnostic reported when production Godot code declares an <c>async void</c> method, local function, or lambda.
    /// </summary>
    public static readonly DiagnosticDescriptor AsyncVoidInGodotCode = new(
        id: AnalyzerDiagnosticIds.AsyncVoidInGodotCode,
        title: "Avoid async void in Godot production code",
        messageFormat: "Avoid 'async void' in '{0}'; return 'Task' and observe exceptions through a safe host boundary instead",
        category: AnalyzerDiagnosticIds.LifecycleCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "In Godot C# production code, async void methods, local functions, and lambdas bypass Task exception observation and cannot be awaited during scene shutdown. Return Task and invoke through a safe host observation boundary.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.AsyncVoidInGodotCode));

    /// <summary>
    ///     Opt-in diagnostic reported when a <c>Godot.Node</c> subclass subscribes to a long-lived static,
    ///     viewport/tree, or injected non-Node external service event without matching unsubscription or
    ///     <c>UiSubscriptionScope</c> management.
    /// </summary>
    public static readonly DiagnosticDescriptor ExternalEventSubscriptionLeak = new(
        id: AnalyzerDiagnosticIds.ExternalEventSubscriptionLeak,
        title: "Unsubscribe external or static events in Godot.Node subclasses",
        messageFormat: "External event subscription '{0}' in Godot.Node '{1}' outlives the node; unsubscribe in _ExitTree()/Dispose() or manage it with UiSubscriptionScope",
        category: AnalyzerDiagnosticIds.LifecycleCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: false,
        description: "Opt-in rule: inside Godot.Node subclasses, subscribing with '+=' to static events, GetViewport()/GetTree() signals, or injected non-Node external service events retains strong references after the node exits the tree unless paired with '-=' in _ExitTree()/Dispose() or wrapped in UiSubscriptionScope.AddRebindable*.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.ExternalEventSubscriptionLeak));

    /// <summary>
    ///     Diagnostic reported when an <c>.editorconfig</c> option for <c>GFramework.Analyzers</c> cannot be parsed.
    /// </summary>
    public static readonly DiagnosticDescriptor InvalidConfigurationOption = new(
        id: AnalyzerDiagnosticIds.InvalidConfigurationOption,
        title: "Invalid GFramework analyzer option value",
        messageFormat: "Option '{0}' has invalid value '{1}'; expected {2}",
        category: AnalyzerDiagnosticIds.ConfigurationCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Fix invalid gframework_size.*, gframework_arch.*, gframework_godot.*, gframework_reflection.*, or gframework_* .editorconfig option values so rules do not silently fail to apply.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.InvalidConfigurationOption));

    /// <summary>
    ///     Diagnostic reported when code calls <c>Godot.Control.SetAnchorsPreset</c> or
    ///     <c>SetAnchorsAndOffsetsPreset(..., Control.LayoutPresetMode.KeepSize)</c> instead of
    ///     <c>SetAnchorsAndOffsetsPreset</c> (with <c>Minsize</c>) or <c>GodotControlAnchors.Pin*</c>.
    /// </summary>
    public static readonly DiagnosticDescriptor BareSetAnchorsPreset = new(
        id: AnalyzerDiagnosticIds.BareSetAnchorsPreset,
        title: "Prefer SetAnchorsAndOffsetsPreset or GodotControlAnchors.Pin* over SetAnchorsPreset/KeepSize",
        messageFormat: "Avoid {0} on '{1}'; call SetAnchorsAndOffsetsPreset (with Minsize) or GodotControlAnchors.Pin* instead so offsets are synchronized without anchor clipping",
        category: AnalyzerDiagnosticIds.GodotCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "SetAnchorsPreset retains stale offsets and SetAnchorsAndOffsetsPreset(..., LayoutPresetMode.KeepSize) can clip or collapse controls against stale sizes. Prefer SetAnchorsAndOffsetsPreset (Minsize) or GodotControlAnchors.Pin*.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.BareSetAnchorsPreset));

    /// <summary>
    ///     Diagnostic reported when a hardcoded string literal matches a generated <c>InputActions</c> constant.
    /// </summary>
    public static readonly DiagnosticDescriptor HardcodedInputAction = new(
        id: AnalyzerDiagnosticIds.HardcodedInputAction,
        title: "Use generated InputActions constant instead of hardcoded string",
        messageFormat: "Replace hardcoded input action literal \"{0}\" with InputActions.{1}",
        category: AnalyzerDiagnosticIds.GodotCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "When GFramework.Godot.Generated.InputActions is available, reference its compile-time constants to prevent typo drift.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.HardcodedInputAction));

    /// <summary>
    ///     Diagnostic reported when code uses runtime reflection, dynamic dispatch, expression compilation,
    ///     or reflection-based JSON serialization in a file governed by <c>gframework_reflection.forbid_reflection</c>.
    /// </summary>
    public static readonly DiagnosticDescriptor ForbiddenReflectionUsage = new(
        id: AnalyzerDiagnosticIds.ForbiddenReflectionUsage,
        title: "Avoid runtime reflection and dynamic code generation",
        messageFormat: "Avoid runtime reflection via '{0}'; {1}",
        category: AnalyzerDiagnosticIds.ReflectionCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Runtime reflection, dynamic dispatch, expression compilation, and reflection-based JSON serialization harm startup performance, refactor safety, and AOT compatibility. Prefer compile-time source generation, generic contracts, or explicit typed alternatives; exempt specific files via .editorconfig only when strictly necessary.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.ForbiddenReflectionUsage));

    /// <summary>
    ///     Opt-in diagnostic reported when UI code applies inline <c>Control.AddTheme*Override</c> or
    ///     <c>Window.AddTheme*Override</c> calls instead of theme tokens/variations.
    /// </summary>
    public static readonly DiagnosticDescriptor InlineThemeOverride = new(
        id: AnalyzerDiagnosticIds.InlineThemeOverride,
        title: "Prefer shared Theme tokens over inline Control/Window AddTheme*Override calls",
        messageFormat: "Avoid inline theme override '{0}'; prefer shared Theme resources, theme_type_variation, or centralized theme builders",
        category: AnalyzerDiagnosticIds.GodotCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: false,
        description: "Opt-in rule: inline Control.AddTheme*Override and Window.AddTheme*Override calls scatter visual styling across scripts and bypass global theme/high-contrast updates. Exempt centralized facade types or paths via gframework_theme_facade_types and gframework_theme_facade_paths.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.InlineThemeOverride));

    /// <summary>
    ///     Opt-in diagnostic reported when Godot per-frame or input/draw hot-path callbacks perform obvious heap allocations.
    /// </summary>
    public static readonly DiagnosticDescriptor ProcessHotPathAllocation = new(
        id: AnalyzerDiagnosticIds.ProcessHotPathAllocation,
        title: "Avoid per-frame heap allocations inside Godot hot-path callbacks",
        messageFormat: "Avoid allocating '{0}' inside '{1}'; reuse preallocated fields or stack/span buffers on per-frame hot paths",
        category: AnalyzerDiagnosticIds.GodotCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: false,
        description: "Opt-in rule: allocating collections, Godot.Collections.*, StringBuilder, StringName, NodePath, arrays, LINQ enumerators, or calling GD.Load/ResourceLoader.Load inside _Process/_PhysicsProcess/_Input/_UnhandledInput/_UnhandledKeyInput/_ShortcutInput/_GuiInput/_Draw causes avoidable GC pauses and frame hitches. Set gframework_hotpath_check_input_methods = false to exclude input callbacks.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.ProcessHotPathAllocation));

    /// <summary>
    ///     Diagnostic reported when a hardcoded string literal matches a generated <c>LocalizationKeys</c> constant.
    /// </summary>
    public static readonly DiagnosticDescriptor HardcodedLocalizationKey = new(
        id: AnalyzerDiagnosticIds.HardcodedLocalizationKey,
        title: "Use generated LocalizationKeys constant instead of hardcoded string",
        messageFormat: "Replace hardcoded localization key literal \"{0}\" with LocalizationKeys.{1}; run 'gft api show ILocalizationService' for typed localization APIs",
        category: AnalyzerDiagnosticIds.GodotCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "When generated LocalizationKeys constants are available, reference them instead of raw string literals to prevent key typo drift.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.HardcodedLocalizationKey));

    /// <summary>
    ///     Opt-in diagnostic reported when game code performs direct <c>System.IO.File</c>, <c>System.IO.FileStream</c>,
    ///     <c>System.IO.StreamWriter</c>, <c>System.IO.FileInfo</c>, <c>System.IO.Directory</c>,
    ///     <c>Godot.FileAccess</c>, <c>Godot.DirAccess</c>, or <c>Godot.ResourceSaver.Save</c> write or mutation calls.
    /// </summary>
    public static readonly DiagnosticDescriptor RawFileWriteInGameCode = new(
        id: AnalyzerDiagnosticIds.RawFileWriteInGameCode,
        title: "Avoid raw file writes in game code",
        messageFormat: "Avoid direct '{0}' in game code; use IStorage, GodotFileStorage, or VersionedDocumentStore<T> instead (run 'gft api show IStorage')",
        category: AnalyzerDiagnosticIds.GodotCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: false,
        description: "Opt-in rule: direct System.IO.File, FileStream, StreamWriter(path), FileInfo, Directory, Godot.FileAccess, Godot.DirAccess, and Godot.ResourceSaver.Save write/mutation calls bypass atomic saves, schema migration, backup/recovery, and Godot user:// path handling provided by IStorage, GodotFileStorage, and VersionedDocumentStore<T>. Exempt storage or tooling paths via gframework_raw_file_write_allowed_paths.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.RawFileWriteInGameCode));

    /// <summary>
    ///     Diagnostic reported when a hardcoded string literal matches a generated theme token constant.
    /// </summary>
    public static readonly DiagnosticDescriptor HardcodedThemeToken = new(
        id: AnalyzerDiagnosticIds.HardcodedThemeToken,
        title: "Use generated theme token constant instead of hardcoded string",
        messageFormat: "Replace hardcoded theme token literal \"{0}\" with {1}.{2}",
        category: AnalyzerDiagnosticIds.GodotCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "When generated ThemeVariations, ThemeColors, ThemeConstants, ThemeFontSizes, or ThemeFonts constants are available, reference them instead of raw string literals to prevent theme token drift.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.HardcodedThemeToken));

    /// <summary>
    ///     Diagnostic reported when a localization formatting call passes a format argument count that does not match
    ///     the <c>[LocalizationArity(N)]</c> metadata declared on the referenced <c>LocalizationKeys</c> constant.
    /// </summary>
    public static readonly DiagnosticDescriptor LocalizationFormatArityMismatch = new(
        id: AnalyzerDiagnosticIds.LocalizationFormatArityMismatch,
        title: "Localization format argument count does not match template arity",
        messageFormat: "Localization key '{0}' expects {1} format argument(s), but {2} supplied",
        category: AnalyzerDiagnosticIds.GodotCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "When generated LocalizationKeys constants carry [LocalizationArity(N)] metadata, verify that ILocalizationService.Get/Format/GetPlural and configured localization_methods pass the matching number of format arguments.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.LocalizationFormatArityMismatch));

    /// <summary>
    ///     Opt-in diagnostic reported when code passes a raw string literal to
    ///     <c>ShaderMaterial.SetShaderParameter</c> or <c>GetShaderParameter</c>.
    /// </summary>
    public static readonly DiagnosticDescriptor HardcodedShaderParameter = new(
        id: AnalyzerDiagnosticIds.HardcodedShaderParameter,
        title: "Avoid raw string literals in ShaderMaterial parameter calls",
        messageFormat: "Avoid hardcoded shader parameter literal \"{0}\" in '{1}'; {2}",
        category: AnalyzerDiagnosticIds.GodotCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: false,
        description: "Opt-in rule: passing raw string literals to ShaderMaterial.SetShaderParameter or GetShaderParameter allocates StringName instances and risks silent uniform typos. Prefer generated ShaderParams constants or cached static readonly StringName fields.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.HardcodedShaderParameter));

    /// <summary>
    ///     Opt-in diagnostic reported when code calls non-deterministic wall-clock, random, or GUID APIs.
    /// </summary>
    public static readonly DiagnosticDescriptor NonDeterministicApiUsage = new(
        id: AnalyzerDiagnosticIds.NonDeterministicApiUsage,
        title: "Avoid non-deterministic runtime APIs in simulation code",
        messageFormat: "Avoid non-deterministic API '{0}'; inject a deterministic clock, DeterministicRandom, or deterministic ID generator instead",
        category: AnalyzerDiagnosticIds.DeterminismCategory,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: false,
        description: "Opt-in rule: wall-clock timestamps, TimeProvider.System, Stopwatch, System.Random, RandomNumberGenerator, Guid.NewGuid/CreateVersion7, and Godot GD.Rand*/RandomNumberGenerator/Time break replayability, lockstep simulation, and deterministic tests. Scope enforcement via gframework_determinism_include_namespaces, gframework_determinism_exclude_namespaces, and gframework_determinism_exclude_paths.",
        helpLinkUri: BuildHelpLinkUri(AnalyzerDiagnosticIds.NonDeterministicApiUsage));
}
