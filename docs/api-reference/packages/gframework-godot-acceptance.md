---
title: "GFramework.Godot.Acceptance API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Godot.Acceptance."
packages:
  - "GeWuYou.GFramework.Godot.Acceptance"
doc_type: "reference"
generated: true
---

# GFramework.Godot.Acceptance {#overview}

Runtime acceptance harness, dev script runner, UI readability probe, and debug console overlay for Godot 4.8 .NET projects using GFramework.

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Godot.Acceptance` |
| Assembly | `GFramework.Godot.Acceptance` |
| Target Frameworks | `net10.0` |
| Namespaces | 1 |
| Documented Types | 27 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-godot-acceptance) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Godot.Acceptance`](#ns-gframework-godot-acceptance) | 27 |

## `GFramework.Godot.Acceptance` {#ns-gframework-godot-acceptance}

### `AcceptanceFlagSpec` {#type-gframework-godot-acceptance-acceptanceflagspec}

`public sealed class AcceptanceFlagSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AcceptanceFlagSpec(string Flag, bool RequiresValue, bool TriggersIsolation)` | — |
| Property | `bool RequiresValue { get; init; }` | — |
| Property | `bool TriggersIsolation { get; init; }` | — |
| Property | `string Flag { get; init; }` | — |

### `AcceptanceValidationResult` {#type-gframework-godot-acceptance-acceptancevalidationresult}

`public sealed class AcceptanceValidationResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AcceptanceValidationResult(bool IsValid, IReadOnlyList<string> Errors)` | — |
| Property | `bool IsValid { get; init; }` | — |
| Property | `IReadOnlyList<string> Errors { get; init; }` | — |

### `GodotAcceptance` {#type-gframework-godot-acceptance-godotacceptance}

`public sealed class GodotAcceptance`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotAcceptance(string[] arguments, IEnumerable<AcceptanceFlagSpec> flagSpecs)` | — |
| Constructor | `GodotAcceptance(string[] arguments, params string[] additionalFlags)` | — |
| Property | `bool IsIsolated { get; }` | — |
| Property | `IReadOnlyList<string> Arguments { get; }` | Inherited documentation. |
| Method | `AcceptanceValidationResult ValidateArguments(IEnumerable<AcceptanceFlagSpec>? specs)` | Inherited documentation. |
| Method | `bool Has(string flag)` | — |
| Method | `IStorage CreateStorage()` | — |
| Method | `IStorage CreateStorage(ISerializer? serializer)` | — |
| Method | `string? Value(string flag)` | — |
| Method | `Task CaptureAsync(Viewport viewport, string path, CancellationToken cancellationToken)` | — |
| Method | `Task WaitFramesAsync(Node node, int count, CancellationToken cancellationToken)` | — |
| Method | `Task<int> RunAsync(GodotHostLifecycle lifecycle, Func<CancellationToken, Task> test, TimeSpan timeout)` | — |
| Method | `void ConfigureAudio(GodotAudioService audio)` | — |

### `GodotAcceptanceExtensions` {#type-gframework-godot-acceptance-godotacceptanceextensions}

`public static class GodotAcceptanceExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IServiceCollection AddGodotAcceptance(IServiceCollection services, GodotAcceptance acceptance)` | — |
| Method | `IServiceCollection AddGodotAcceptance(IServiceCollection services, string[] arguments, IEnumerable<AcceptanceFlagSpec> flagSpecs)` | — |
| Method | `IServiceCollection AddGodotAcceptance(IServiceCollection services, string[] arguments, params string[] additionalFlags)` | — |

### `GodotDebugConsoleLabels` {#type-gframework-godot-acceptance-godotdebugconsolelabels}

`public sealed class GodotDebugConsoleLabels`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDebugConsoleLabels()` | — |
| Property | `string ClearButton { get; init; }` | — |
| Property | `string CloseButton { get; init; }` | — |
| Property | `string CopiedMessage { get; init; }` | — |
| Property | `string CopyButton { get; init; }` | — |
| Property | `string ExportButton { get; init; }` | — |
| Property | `string InputPlaceholder { get; init; }` | — |
| Property | `string Title { get; init; }` | — |
| Property | `string WelcomeMessage { get; init; }` | — |

### `GodotDebugConsoleOptions` {#type-gframework-godot-acceptance-godotdebugconsoleoptions}

`public sealed class GodotDebugConsoleOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDebugConsoleOptions()` | — |
| Property | `Control? QuickDockSlot { get; set; }` | — |
| Property | `Func<SlashCommandDefinition, bool>? CommandVisibilityFilter { get; set; }` | — |
| Property | `Func<string, IReadOnlyList<GodotDebugConsoleSuggestion>>? CompletionProvider { get; set; }` | — |
| Property | `Func<string, string?>? ExportLogHandler { get; set; }` | — |
| Property | `Func<string, Task<SlashCommandResult>>? AsyncCommandExecutor { get; set; }` | — |
| Property | `GodotDebugConsoleLabels Labels { get; set; }` | — |
| Property | `int Layer { get; set; }` | — |
| Property | `int MaxHistoryEntries { get; set; }` | — |
| Property | `int MaxLogLines { get; set; }` | — |
| Property | `SlashCommandRegistry? Registry { get; set; }` | — |
| Property | `string? ToggleActionName { get; set; }` | — |
| Property | `StyleBox? PanelStyle { get; set; }` | — |

### `GodotDebugConsoleOverlay` {#type-gframework-godot-acceptance-godotdebugconsoleoverlay}

`public class GodotDebugConsoleOverlay`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDebugConsoleOverlay()` | — |
| Property | `bool IsOpen { get; }` | — |
| Property | `IReadOnlyList<string> CommandHistory { get; }` | — |
| Property | `IReadOnlyList<string> LogLines { get; }` | — |
| Method | `string GetPlainTextLog()` | — |
| Method | `Task<SlashCommandResult> SubmitCommandAsync(string rawInput)` | — |
| Method | `void _Input(InputEvent event)` | Inherited documentation. |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void _UnhandledInput(InputEvent event)` | Inherited documentation. |
| Method | `void AppendLine(string message, string hexColor)` | — |
| Method | `void ApplyLabels(GodotDebugConsoleLabels labels)` | — |
| Method | `void ClearOutput()` | — |
| Method | `void Close()` | — |
| Method | `void Configure(GodotDebugConsoleOptions options)` | — |
| Method | `void Open()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void Toggle()` | — |
| Event | `event EventHandler? OpenStateChanged` | — |

### `GodotDebugConsoleOverlay.GodotInternal` {#type-gframework-godot-acceptance-godotdebugconsoleoverlay-godotinternal}

`protected static class GodotDebugConsoleOverlay.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotDebugConsoleOverlay.MethodName` {#type-gframework-godot-acceptance-godotdebugconsoleoverlay-methodname}

`public class GodotDebugConsoleOverlay.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _Input` | Cached name for the '_Input' method. |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName _UnhandledInput` | Cached name for the '_UnhandledInput' method. |
| Field | `static readonly StringName AcceptSelectedSuggestion` | Cached name for the 'AcceptSelectedSuggestion' method. |
| Field | `static readonly StringName AppendLine` | Cached name for the 'AppendLine' method. |
| Field | `static readonly StringName ApplyIncrementalOutputUpdate` | Cached name for the 'ApplyIncrementalOutputUpdate' method. |
| Field | `static readonly StringName ApplyPanelStyle` | Cached name for the 'ApplyPanelStyle' method. |
| Field | `static readonly StringName ApplyQuickDockSlot` | Cached name for the 'ApplyQuickDockSlot' method. |
| Field | `static readonly StringName BuildHeaderRow` | Cached name for the 'BuildHeaderRow' method. |
| Field | `static readonly StringName BuildInputEdit` | Cached name for the 'BuildInputEdit' method. |
| Field | `static readonly StringName BuildOutputView` | Cached name for the 'BuildOutputView' method. |
| Field | `static readonly StringName BuildSuggestionList` | Cached name for the 'BuildSuggestionList' method. |
| Field | `static readonly StringName BuildVisualTree` | Cached name for the 'BuildVisualTree' method. |
| Field | `static readonly StringName ClearOutput` | Cached name for the 'ClearOutput' method. |
| Field | `static readonly StringName Close` | Cached name for the 'Close' method. |
| Field | `static readonly StringName CreateDefaultPanelStyle` | Cached name for the 'CreateDefaultPanelStyle' method. |
| Field | `static readonly StringName FlushBufferedLinesToOutputView` | Cached name for the 'FlushBufferedLinesToOutputView' method. |
| Field | `static readonly StringName FocusInputLine` | Cached name for the 'FocusInputLine' method. |
| Field | `static readonly StringName GetPlainTextLog` | Cached name for the 'GetPlainTextLog' method. |
| Field | `static readonly StringName HandleOpenKeyInput` | Cached name for the 'HandleOpenKeyInput' method. |
| Field | `static readonly StringName HasActiveOutputSelection` | Cached name for the 'HasActiveOutputSelection' method. |
| Field | `static readonly StringName HideSuggestions` | Cached name for the 'HideSuggestions' method. |
| Field | `static readonly StringName IsDefaultToggleKey` | Cached name for the 'IsDefaultToggleKey' method. |
| Field | `static readonly StringName IsPointInsideConsolePanel` | Cached name for the 'IsPointInsideConsolePanel' method. |
| Field | `static readonly StringName IsToggleTriggered` | Cached name for the 'IsToggleTriggered' method. |
| Field | `static readonly StringName MoveSuggestionSelection` | Cached name for the 'MoveSuggestionSelection' method. |
| Field | `static readonly StringName NavigateHistory` | Cached name for the 'NavigateHistory' method. |
| Field | `static readonly StringName OnCopyPressed` | Cached name for the 'OnCopyPressed' method. |
| Field | `static readonly StringName OnExportPressed` | Cached name for the 'OnExportPressed' method. |
| Field | `static readonly StringName OnInputSubmitted` | Cached name for the 'OnInputSubmitted' method. |
| Field | `static readonly StringName OnSuggestionActivated` | Cached name for the 'OnSuggestionActivated' method. |
| Field | `static readonly StringName Open` | Cached name for the 'Open' method. |
| Field | `static readonly StringName RecordHistory` | Cached name for the 'RecordHistory' method. |
| Field | `static readonly StringName RefreshSuggestions` | Cached name for the 'RefreshSuggestions' method. |
| Field | `static readonly StringName ResolveToggleActionName` | Cached name for the 'ResolveToggleActionName' method. |
| Field | `static readonly StringName SetButtonText` | Cached name for the 'SetButtonText' method. |
| Field | `static readonly StringName ShouldConsumeMouseInInput` | Cached name for the 'ShouldConsumeMouseInInput' method. |
| Field | `static readonly StringName Toggle` | Cached name for the 'Toggle' method. |

### `GodotDebugConsoleOverlay.PropertyName` {#type-gframework-godot-acceptance-godotdebugconsoleoverlay-propertyname}

`public class GodotDebugConsoleOverlay.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _cachedToggleAction` | Cached name for the '_cachedToggleAction' field. |
| Field | `static readonly StringName _cachedToggleActionName` | Cached name for the '_cachedToggleActionName' field. |
| Field | `static readonly StringName _clearButton` | Cached name for the '_clearButton' field. |
| Field | `static readonly StringName _closeButton` | Cached name for the '_closeButton' field. |
| Field | `static readonly StringName _copyButton` | Cached name for the '_copyButton' field. |
| Field | `static readonly StringName _exportButton` | Cached name for the '_exportButton' field. |
| Field | `static readonly StringName _historyCursor` | Cached name for the '_historyCursor' field. |
| Field | `static readonly StringName _historyDraft` | Cached name for the '_historyDraft' field. |
| Field | `static readonly StringName _inputEdit` | Cached name for the '_inputEdit' field. |
| Field | `static readonly StringName _mountedQuickDock` | Cached name for the '_mountedQuickDock' field. |
| Field | `static readonly StringName _outputView` | Cached name for the '_outputView' field. |
| Field | `static readonly StringName _outputViewDirty` | Cached name for the '_outputViewDirty' field. |
| Field | `static readonly StringName _panel` | Cached name for the '_panel' field. |
| Field | `static readonly StringName _previousFocusOwner` | Cached name for the '_previousFocusOwner' field. |
| Field | `static readonly StringName _quickDockHost` | Cached name for the '_quickDockHost' field. |
| Field | `static readonly StringName _suggestionList` | Cached name for the '_suggestionList' field. |
| Field | `static readonly StringName _titleLabel` | Cached name for the '_titleLabel' field. |
| Field | `static readonly StringName IsOpen` | Cached name for the 'IsOpen' property. |

### `GodotDebugConsoleOverlay.SignalName` {#type-gframework-godot-acceptance-godotdebugconsoleoverlay-signalname}

`public class GodotDebugConsoleOverlay.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotDebugConsoleSuggestion` {#type-gframework-godot-acceptance-godotdebugconsolesuggestion}

`public sealed class GodotDebugConsoleSuggestion`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDebugConsoleSuggestion(string InsertText, string? DisplayText, string? Description, bool AppendSpaceOnAccept)` | — |
| Property | `bool AppendSpaceOnAccept { get; init; }` | — |
| Property | `string InsertText { get; init; }` | — |
| Property | `string? Description { get; init; }` | — |
| Property | `string? DisplayText { get; init; }` | — |

### `GodotDevCommandResult` {#type-gframework-godot-acceptance-godotdevcommandresult}

`public sealed class GodotDevCommandResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDevCommandResult(bool Succeeded, string? Message, string? ArtifactPath)` | — |
| Property | `bool Succeeded { get; init; }` | — |
| Property | `string? ArtifactPath { get; init; }` | — |
| Property | `string? Message { get; init; }` | — |
| Method | `GodotDevCommandResult Fail(string message)` | — |
| Method | `GodotDevCommandResult Ok(string? message, string? artifactPath)` | — |

### `GodotDevScriptCommand` {#type-gframework-godot-acceptance-godotdevscriptcommand}

`public sealed class GodotDevScriptCommand`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDevScriptCommand(int Index, string RawLine, string Verb, IReadOnlyList<string> Arguments)` | — |
| Property | `int Index { get; init; }` | — |
| Property | `IReadOnlyList<string> Arguments { get; init; }` | — |
| Property | `string RawLine { get; init; }` | — |
| Property | `string Verb { get; init; }` | — |

### `GodotDevScriptOptions` {#type-gframework-godot-acceptance-godotdevscriptoptions}

`public sealed class GodotDevScriptOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDevScriptOptions()` | — |
| Property | `bool StopOnError { get; set; }` | — |
| Property | `Func<CancellationToken, Task<string>>? DumpStateJsonAsync { get; set; }` | — |
| Property | `Func<Node>? ResolveAuditRoot { get; set; }` | — |
| Property | `Func<string, IReadOnlyList<string>, CancellationToken, Task<GodotDevCommandResult>>? ExecuteCommandAsync { get; set; }` | — |
| Property | `Func<UiReadabilityOptions>? ResolveUiReadabilityOptions { get; set; }` | — |
| Property | `string? ReportOutputPath { get; set; }` | — |
| Property | `TimeSpan StepTimeout { get; set; }` | — |

### `GodotDevScriptParser` {#type-gframework-godot-acceptance-godotdevscriptparser}

`public static class GodotDevScriptParser`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool TryParseWaitDuration(string? token, out int frames, out int milliseconds)` | — |
| Method | `IReadOnlyList<GodotDevScriptCommand> Parse(string? script)` | — |

### `GodotDevScriptReport` {#type-gframework-godot-acceptance-godotdevscriptreport}

`public sealed class GodotDevScriptReport`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDevScriptReport(int SchemaVersion, bool Ok, string GeneratedAtUtc, double TotalDurationMs, int PassedSteps, int FailedSteps, IReadOnlyList<GodotDevScriptStepResult> Steps)` | — |
| Property | `bool Ok { get; init; }` | — |
| Property | `double TotalDurationMs { get; init; }` | — |
| Property | `int FailedSteps { get; init; }` | — |
| Property | `int PassedSteps { get; init; }` | — |
| Property | `int SchemaVersion { get; init; }` | — |
| Property | `IReadOnlyList<GodotDevScriptStepResult> Steps { get; init; }` | — |
| Property | `string GeneratedAtUtc { get; init; }` | — |
| Method | `string ToJson()` | — |

### `GodotDevScriptRunner` {#type-gframework-godot-acceptance-godotdevscriptrunner}

`public static class GodotDevScriptRunner`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task<GodotDevScriptReport> RunAsync(Node host, Viewport viewport, string script, GodotDevScriptOptions? options, CancellationToken cancellationToken)` | — |

### `GodotDevScriptStepResult` {#type-gframework-godot-acceptance-godotdevscriptstepresult}

`public sealed class GodotDevScriptStepResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDevScriptStepResult(int Index, string Command, bool Succeeded, double DurationMs, string? Message, string? ArtifactPath)` | — |
| Property | `bool Succeeded { get; init; }` | — |
| Property | `double DurationMs { get; init; }` | — |
| Property | `int Index { get; init; }` | — |
| Property | `string Command { get; init; }` | — |
| Property | `string? ArtifactPath { get; init; }` | — |
| Property | `string? Message { get; init; }` | — |

### `GodotUiReadabilityProbe` {#type-gframework-godot-acceptance-godotuireadabilityprobe}

`public static class GodotUiReadabilityProbe`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string WriteManifest(string outputDirectory, Vector2I resolution, IReadOnlyList<UiAuditScreenEntry> screens)` | — |
| Method | `UiAuditScreenEntry InspectScreen(Node auditRoot, Viewport viewport, string screenId, string? imagePath, UiReadabilityOptions? options, string? title, Image? capturedImage, IReadOnlyDictionary<string, string>? metadata)` | — |

### `IAcceptanceContext` {#type-gframework-godot-acceptance-iacceptancecontext}

`public interface IAcceptanceContext`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsIsolated { get; }` | — |
| Property | `IReadOnlyList<string> Arguments { get; }` | — |
| Method | `AcceptanceValidationResult ValidateArguments(IEnumerable<AcceptanceFlagSpec>? specs)` | — |
| Method | `bool Has(string flag)` | — |
| Method | `string? Value(string flag)` | — |

### `UiAuditManifest` {#type-gframework-godot-acceptance-uiauditmanifest}

`public sealed class UiAuditManifest`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiAuditManifest(int SchemaVersion, string Resolution, int ViewportWidth, int ViewportHeight, string GeneratedAtUtc, bool OverallPass, int TotalErrors, int TotalWarnings, IReadOnlyList<UiAuditScreenEntry> Screens)` | — |
| Property | `bool OverallPass { get; init; }` | — |
| Property | `int SchemaVersion { get; init; }` | — |
| Property | `int TotalErrors { get; init; }` | — |
| Property | `int TotalWarnings { get; init; }` | — |
| Property | `int ViewportHeight { get; init; }` | — |
| Property | `int ViewportWidth { get; init; }` | — |
| Property | `IReadOnlyList<UiAuditScreenEntry> Screens { get; init; }` | — |
| Property | `string GeneratedAtUtc { get; init; }` | — |
| Property | `string Resolution { get; init; }` | — |

### `UiAuditScreenEntry` {#type-gframework-godot-acceptance-uiauditscreenentry}

`public sealed class UiAuditScreenEntry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiAuditScreenEntry(string ScreenId, string FileName, string Title, int Width, int Height, long FileSizeBytes, bool IsNonBlank, double LumaStdDev, double NonBlackRatio, int DistinctSampledColors, double HudCoveragePercent, int VisibleControls, int VisibleLabels, int VisibleButtons, int OverlapCount, int ViewportClipCount, int LabelTruncationCount, int UnlocalizedKeyCount, int SmallButtonCount, UiContrastSummary Contrast, IReadOnlyList<UiReadabilityIssue> Issues, IReadOnlyDictionary<string, string>? Metadata)` | — |
| Property | `bool IsNonBlank { get; init; }` | — |
| Property | `double HudCoveragePercent { get; init; }` | — |
| Property | `double LumaStdDev { get; init; }` | — |
| Property | `double NonBlackRatio { get; init; }` | — |
| Property | `int DistinctSampledColors { get; init; }` | — |
| Property | `int Height { get; init; }` | — |
| Property | `int LabelTruncationCount { get; init; }` | — |
| Property | `int OverlapCount { get; init; }` | — |
| Property | `int SmallButtonCount { get; init; }` | — |
| Property | `int UnlocalizedKeyCount { get; init; }` | — |
| Property | `int ViewportClipCount { get; init; }` | — |
| Property | `int VisibleButtons { get; init; }` | — |
| Property | `int VisibleControls { get; init; }` | — |
| Property | `int VisibleLabels { get; init; }` | — |
| Property | `int Width { get; init; }` | — |
| Property | `IReadOnlyDictionary<string, string>? Metadata { get; init; }` | — |
| Property | `IReadOnlyList<UiReadabilityIssue> Issues { get; init; }` | — |
| Property | `long FileSizeBytes { get; init; }` | — |
| Property | `string FileName { get; init; }` | — |
| Property | `string ScreenId { get; init; }` | — |
| Property | `string Title { get; init; }` | — |
| Property | `UiContrastSummary Contrast { get; init; }` | — |

### `UiContrastSummary` {#type-gframework-godot-acceptance-uicontrastsummary}

`public sealed class UiContrastSummary`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiContrastSummary(int EvaluatedLabels, double MinContrastRatio, double MeanContrastRatio, int LowContrastCount, int CriticalContrastCount)` | — |
| Property | `double MeanContrastRatio { get; init; }` | — |
| Property | `double MinContrastRatio { get; init; }` | — |
| Property | `int CriticalContrastCount { get; init; }` | — |
| Property | `int EvaluatedLabels { get; init; }` | — |
| Property | `int LowContrastCount { get; init; }` | — |

### `UiReadabilityAnalyzer` {#type-gframework-godot-acceptance-uireadabilityanalyzer}

`public static class UiReadabilityAnalyzer`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool IsFontSizeTooSmall(int effectiveFontSizePx, int? minFontSizePx)` | — |
| Method | `bool IsHudCoverageExceeded(double coveragePercent, double? maxCoveragePercent)` | — |
| Method | `bool IsLineLengthExceeded(string? text, int? maxLineLengthChars)` | — |
| Method | `bool IsOutsideViewport(Rect2 controlRect, Rect2 viewportRect, float tolerancePx)` | — |
| Method | `double ComputeContrastRatio(double luminanceA, double luminanceB)` | — |
| Method | `double ComputeHudCoveragePercent(IReadOnlyList<Rect2> hudRects, Rect2 viewportRect)` | — |
| Method | `double ComputeRelativeLuminance(Color color)` | — |
| Method | `float ComputeOverlapRatio(Rect2 first, Rect2 second)` | — |
| Method | `string? FindForbiddenTextToken(string? text, IReadOnlyList<Regex> rawKeyRegexes, IReadOnlyList<string> forbiddenSubstrings)` | — |
| Method | `ValueTuple<bool, double, double, int> AnalyzePixelBlankness(ReadOnlySpan<Color> sampledPixels, double minLumaStdDev, double minNonBlackRatio)` | — |

### `UiReadabilityIssue` {#type-gframework-godot-acceptance-uireadabilityissue}

`public sealed class UiReadabilityIssue`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiReadabilityIssue(string Severity, string Category, string NodePath, string Message)` | — |
| Property | `string Category { get; init; }` | — |
| Property | `string Message { get; init; }` | — |
| Property | `string NodePath { get; init; }` | — |
| Property | `string Severity { get; init; }` | — |

### `UiReadabilityOptions` {#type-gframework-godot-acceptance-uireadabilityoptions}

`public sealed class UiReadabilityOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiReadabilityOptions()` | — |
| Property | `bool DisallowEmptyInteractiveLabels { get; set; }` | — |
| Property | `bool RequireFocusVisibleOnInteractive { get; set; }` | — |
| Property | `bool SkipScrollClippedControls { get; set; }` | — |
| Property | `double CriticalWcagContrast { get; set; }` | — |
| Property | `double MinBlankLumaStdDev { get; set; }` | — |
| Property | `double MinNonBlackRatio { get; set; }` | — |
| Property | `double MinWcagContrast { get; set; }` | — |
| Property | `double? MaxHudCoveragePercent { get; set; }` | — |
| Property | `float MinButtonHeight { get; set; }` | — |
| Property | `float MinButtonWidth { get; set; }` | — |
| Property | `float OverlapThreshold { get; set; }` | — |
| Property | `float TruncationTolerancePx { get; set; }` | — |
| Property | `float ViewportClipTolerancePx { get; set; }` | — |
| Property | `Func<Control, bool>? OverlapCandidateFilter { get; set; }` | — |
| Property | `Func<Control, Control, bool>? OverlapExemption { get; set; }` | — |
| Property | `int? MaxTextLineLengthChars { get; set; }` | — |
| Property | `int? MinFontSizePx { get; set; }` | — |
| Property | `IReadOnlyCollection<string> HudRegionNames { get; set; }` | — |
| Property | `IReadOnlyCollection<string> IgnoredControlNames { get; set; }` | — |
| Property | `IReadOnlyCollection<string> IgnoredSubtreeNames { get; set; }` | — |
| Property | `IReadOnlyCollection<string> ModalScopeNames { get; set; }` | — |
| Property | `IReadOnlyList<string> ForbiddenSubstrings { get; set; }` | — |
| Property | `IReadOnlyList<string> RawKeyRegexPatterns { get; set; }` | — |
