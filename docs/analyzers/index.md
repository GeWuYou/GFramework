---
title: "Roslyn analyzers"
description: "Configure compile-time Roslyn rules for file and partial-type size budgets, architectural layer boundaries, composition-root discipline, and lifecycle safety via .editorconfig."
doc_type: "reference"
packages:
  - "GeWuYou.GFramework.Analyzers"
host: "any-dotnet-or-godot"
key_apis:
  - "GF_Size_001"
  - "GF_Arch_001"
  - "GF_Arch_002"
  - "GF_Life_001"
  - "GF_Life_002"
  - "GF_Life_003"
  - "GF_Life_004"
  - "GF_Life_005"
  - "GF_Reflect_001"
  - "GF_Godot_003"
  - "GF_Godot_004"
  - "GF_Godot_005"
  - "GF_Godot_006"
  - "GF_Godot_007"
  - "GF_Godot_008"
  - "GF_Godot_009"
  - "GF_Det_001"
difficulty: "intermediate"
---

# Roslyn analyzers {#overview}

Most painful bugs in shipping games are not syntax mistakes—they are quiet lifecycle and boundary bugs that survive playtesting until a specific scene transition or release build: a forgotten event subscription firing on a freed `Control`, a `.ConfigureAwait(false)` jumping off Godot's main thread right before updating a `Label`, a bare `SetAnchorsPreset` collapsing a modal overlay at a different resolution, a hardcoded `InputMap` action literal left behind when actions are renamed (caught by `GF_Godot_002` whenever the literal matches a generated `InputActions` constant rather than an unknown misspelled string), or a LINQ allocation inside `_Process` causing periodic GC stutters.

`GeWuYou.GFramework.Analyzers` catches these failure modes **before you even press F5**. Opt into the `GodotStrict` preset for Godot 4.8 projects, `CoreAot` for pure-C# / NativeAOT simulation libraries, or `GodotGameStrict` for full Godot + NativeAOT game repositories—with one-click CodeFixes for the 8 most frequent mistakes.

The package is pure build-time tooling (`PrivateAssets="all"`): it ships zero runtime assemblies and introduces zero transitive dependencies. Framework and engine symbols are discovered dynamically from the active compilation, so it works across GFramework versions or standalone C# projects.

```mermaid
flowchart TD
    EC[".editorconfig Rules & Layer Scopes"] --> ANA["GeWuYou.GFramework.Analyzers (Build-Time Roslyn)"]
    SRC["C# Compilation Units"] --> ANA
    ANA --> SZ["Size Discipline (GF_Size_001..004)"]
    ANA --> AR["Layer & DI Boundaries (GF_Arch_001..002)"]
    ANA --> LF["Resource, Event & Context Safety (GF_Life_001..005)"]
    ANA --> GD["GFramework.Godot Guards (GF_Godot_001..009)"]
    ANA --> RF["Reflection Gate (GF_Reflect_001)"]
    ANA --> DT["GFramework.Determinism Guard (GF_Det_001)"]
    ANA --> CF["Config Validation (GF_Config_001)"]
```

## Install {#install}

Install the analyzer in a consumer project or solution-wide `Directory.Build.props`:

```bash
dotnet add package GeWuYou.GFramework.Analyzers
```

With Central Package Management (`Directory.Packages.props`), reference it in `Directory.Build.props` without duplicating versions:

```xml
<ItemGroup>
  <PackageReference Include="GeWuYou.GFramework.Analyzers">
    <PrivateAssets>all</PrivateAssets>
    <IncludeAssets>runtime; build; native; contentfiles; analyzers</IncludeAssets>
  </PackageReference>
</ItemGroup>
```

## Diagnostic rules {#rules}

| Rule ID | Category | Default severity | Activation | Summary |
| --- | --- | --- | --- | --- |
| <a id="gf-size-001"></a>`GF_Size_001` | `GFramework.Size` | `Warning` | Active when `gframework_size.max_file_lines > 0` | Enforces per-file line count ceilings for non-generated C# files (physical lines matching `wc -l` by default) |
| <a id="gf-size-002"></a>`GF_Size_002` | `GFramework.Size` | `Warning` | Explicit aggregate limits or inherited file ceiling | Aggregates symbol-level lines and file count across multi-file `partial` types |
| <a id="gf-size-003"></a>`GF_Size_003` | `GFramework.Size` | `Warning` | Enabled by default | Rejects mechanical numbered split filenames such as `Foo.Part1.cs` or `Foo_part2.cs` |
| <a id="gf-size-004"></a>`GF_Size_004` | `GFramework.Size` | `Warning` | Add `<AdditionalFiles Include="GFramework.Partials.txt" />` to an ItemGroup | List one metadata name and relative source path per line, e.g. `Demo.Run\|Logic/Run.cs`. The analyzer checks exact non-generated declaration paths relative to the manifest. |
| <a id="gf-arch-001"></a>`GF_Arch_001` | `GFramework.Architecture` | `Error` | Active when `gframework_arch.forbidden_namespaces` is non-empty | Checks `using` directives, signatures, generic type arguments, and operations against forbidden namespace patterns |
| <a id="gf-arch-002"></a>`GF_Arch_002` | `GFramework.Architecture` | `Warning` | Enabled automatically when `GFramework.Core.Abstractions` is referenced | Forbids accessing `IArchitecture.Services` or injecting/resolving container interfaces outside composition roots |
| <a id="gf-life-001"></a>`GF_Life_001` | `GFramework.Lifecycle` | `Error` | Active when `IResourceManager` / `IResourceHandle<T>` exist in compilation | Rejects discarded `Acquire`/`AcquireAsync`/`Retain` leases and inline `.Resource` dereferences |
| <a id="gf-life-002"></a>`GF_Life_002` | `GFramework.Lifecycle` | `Warning` | Active when tracked lifecycle types exist in compilation | Flags discarded `IEventBus.Subscribe*`, `IEvent.Register`, `IReadonlyBindableProperty<T>.Register*`, `IReadonlyStore<T>.Subscribe*`, `IPauseStackManager.PauseScope`/`Push`, `GodotPauseHandler.BindGroup`, `SignalBuilder.ToDisposable` handles, and unbound/undisposed `UiSubscriptionScope` instances (explicit `_ =` discards are allowed) |
| <a id="gf-life-003"></a>`GF_Life_003` | `GFramework.Lifecycle` | `Warning` | Inside `Godot.Node`, `SceneBehaviorBase<T>`, `IGodotUiLifecycle`, `GodotUiView`, `IAsyncArchitectureHost`, or configured files | Flags `ConfigureAwait(false)` where continuations must preserve the host `SynchronizationContext` |
| <a id="gf-life-004"></a>`GF_Life_004` | `GFramework.Lifecycle` | `Warning` | Active in non-test compilations referencing `Godot.Node` | Forbids `async void` methods, local functions, and lambdas in Godot production code (`GodotAsyncVoidAnalyzer`), guiding toward `async Task` + safe host exception observation; automatically exempts test assemblies, `[Test]`/`[TestCase]`/test fixtures, and generated code |
| <a id="gf-life-005"></a>`GF_Life_005` | `GFramework.Lifecycle` | `Disabled` (opt-in) | Enable via `.editorconfig` or `GodotStrict`/`GodotGameStrict` preset | Inside `Godot.Node` subclasses, flags unsubscribed `+=` on three high-signal long-lived sources only: static events, `GetViewport()`/`GetTree()` signals, and injected non-`GodotObject` external service events (`GodotExternalEventSubscriptionLeakAnalyzer`). Exempts paired `-=` in `_ExitTree()`/`Dispose()` and `UiSubscriptionScope.AddRebindable*` callbacks; never flags owned child control signals |
| <a id="gf-godot-001"></a>`GF_Godot_001` | `GFramework.Godot` | `Warning` | Active when `Godot.Control` exists in compilation | Flags bare `Control.SetAnchorsPreset` and `SetAnchorsAndOffsetsPreset(..., Control.LayoutPresetMode.KeepSize)` calls to prevent stale offsets and anchor clipping, recommending `SetAnchorsAndOffsetsPreset` (`Minsize`) or `GodotControlAnchors.Pin*` |
| <a id="gf-godot-002"></a>`GF_Godot_002` | `GFramework.Godot` | `Warning` | Active when generated `GFramework.Godot.Generated.InputActions` exists in compilation | Flags hardcoded input action string literals in Godot `Input`/`InputEvent`/`InputMap` APIs (including `GetAxis`/`GetVector`) and configured helper methods |
| <a id="gf-godot-003"></a>`GF_Godot_003` | `GFramework.Godot` | `Disabled` (opt-in) | Enable via `dotnet_diagnostic.GF_Godot_003.severity = warning\|error` or `GodotStrict` preset | Flags inline `Godot.Control.AddTheme*Override` and `Godot.Window.AddTheme*Override` calls so UI stays aligned with shared `Theme` / `theme_type_variation` tokens (`GodotInlineThemeOverrideAnalyzer`); exempt centralized theme facades via `gframework_theme_facade_types` and `gframework_theme_facade_paths` |
| <a id="gf-godot-004"></a>`GF_Godot_004` | `GFramework.Godot` | `Disabled` (opt-in) | Enable via `dotnet_diagnostic.GF_Godot_004.severity = warning\|error` or `GodotStrict` preset | Flags `List`/`Dictionary`/`HashSet`, `Godot.Collections.*`, `StringBuilder`, `StringName`, `NodePath`, array, LINQ allocations, and direct `GD.Load`/`ResourceLoader.Load` calls inside `Godot.Node._Process` / `_PhysicsProcess` / `_Input` / `_UnhandledInput` / `_UnhandledKeyInput` / `_ShortcutInput`, `Godot.Control._GuiInput`, and `Godot.CanvasItem._Draw` overrides (`GodotProcessAllocationAnalyzer`); set `gframework_hotpath_check_input_methods = false` to exclude input callbacks |
| <a id="gf-godot-005"></a>`GF_Godot_005` | `GFramework.Godot` | `Warning` | Active when generated `LocalizationKeys` exists in compilation (honors `GFrameworkLocalizationNamespace`) | Flags hardcoded localization key string literals in `ILocalizationService`, `TranslationServer`, `GodotObject.Tr`/`TrN`, and configured `gframework_godot.localization_methods` helpers (`GodotHardcodedLocalizationKeyAnalyzer`) |
| <a id="gf-godot-006"></a>`GF_Godot_006` | `GFramework.Godot` | `Disabled` (opt-in) | Enable via `dotnet_diagnostic.GF_Godot_006.severity = warning\|error` or `GodotStrict`/`GodotGameStrict` preset | Flags direct `System.IO.File` write/mutation calls, writable `System.IO.FileStream` constructions, path-taking `new System.IO.StreamWriter(path)`, `System.IO.FileInfo` / `System.IO.Directory` / `Godot.DirAccess` write/mutation calls, writable or non-constant `Godot.FileAccess.Open*`, and `Godot.ResourceSaver.Save` calls so game persistence routes through `IStorage`, `GodotFileStorage`, or `VersionedDocumentStore<T>` (`GodotRawFileWriteAnalyzer`); exempt storage, acceptance, and tool paths via `gframework_raw_file_write_allowed_paths` or `<GFrameworkAnalyzerPreset>CoreAot</GFrameworkAnalyzerPreset>` |
| <a id="gf-godot-007"></a>`GF_Godot_007` | `GFramework.Godot` | `Warning` | Active when generated `ThemeVariations`/`ThemeColors`/`ThemeConstants`/`ThemeFontSizes`/`ThemeFonts` exist in compilation | Flags raw string literals matching generated theme token tables on `ThemeTypeVariation = "..."` assignments and `GetThemeColor`/`Constant`/`Font`/`FontSize`/`Stylebox`/`Icon` lookups (`GodotHardcodedThemeTokenAnalyzer`); unknown strings outside generated tables produce zero diagnostics |
| <a id="gf-godot-008"></a>`GF_Godot_008` | `GFramework.Godot` | `Warning` | Active when generated `LocalizationKeys` constants carry `[LocalizationArity(N)]` metadata | Validates static format argument counts against `[LocalizationArity(N)]` on `ILocalizationService.Get`/`Format`/`GetPlural` and configured `gframework_godot.localization_methods` / `gframework_godot.localization_plural_methods` helpers (`GodotLocalizationArityAnalyzer`); dynamic `object[]` array variables are silently allowed |
| <a id="gf-godot-009"></a>`GF_Godot_009` | `GFramework.Godot` | `Disabled` (opt-in) | Enable via `.editorconfig` or `GodotStrict`/`GodotGameStrict` preset | Flags raw string literals in `ShaderMaterial.SetShaderParameter` / `GetShaderParameter` (`GodotShaderParameterLiteralAnalyzer`), recommending generated `ShaderParams` cached `StringName` constants and reporting typo hints for close uniform misspellings |
| <a id="gf-reflect-001"></a>`GF_Reflect_001` | `GFramework.Reflection` | `Warning` | Active when `gframework_reflection.forbid_reflection = true` or `CoreAot` preset | Forbids runtime reflection (`System.Reflection`, `System.Reflection.Emit`, `Type.Get*`, `Activator.CreateInstance`, `Delegate.DynamicInvoke`/`CreateDelegate`, `LambdaExpression.Compile`), C# `dynamic`, and reflection-based `System.Text.Json` while allowing basic type identity checks and optional embedded manifest resources |
| <a id="gf-det-001"></a>`GF_Det_001` | `GFramework.Determinism` | `Disabled` (opt-in) | Enable under simulation path sections via `.editorconfig` or `CoreAot` preset | Flags `System.Random`, `DateTime.Now`/`UtcNow`/`Today`, `DateTimeOffset.Now`/`UtcNow`, `TimeProvider.System`, `Guid.NewGuid`/`CreateVersion7`, `RandomNumberGenerator`, `Environment.TickCount`/`TickCount64`, `Stopwatch` creation/`StartNew`/`GetTimestamp`/`GetElapsedTime`, and Godot `GD.Rand*` / `Godot.RandomNumberGenerator` / `Godot.Time` (`DeterminismAnalyzer`); scope via `gframework_determinism_include_namespaces`, `gframework_determinism_exclude_namespaces`, and `gframework_determinism_exclude_paths` |
| <a id="gf-config-001"></a>`GF_Config_001` | `GFramework.Configuration` | `Warning` | Triggered on unparseable option values | Reports invalid `gframework_size.*`, `gframework_arch.*`, `gframework_godot.*`, `gframework_reflection.*`, or `gframework_*` `.editorconfig` values |

## Built-in Roslyn code fixes {#codefixes}

`GeWuYou.GFramework.Analyzers` ships 8 built-in `CodeFixProvider` implementations in `analyzers/dotnet/cs` alongside the analyzers with zero runtime dependencies. Every fix supports IDE lightbulb actions and Solution/Project **Fix All**.

| Diagnostic ID | Automated fix |
| --- | --- |
| `GF_Godot_001` | Rewrites bare `SetAnchorsPreset(...)` and `SetAnchorsAndOffsetsPreset(..., Control.LayoutPresetMode.KeepSize)` calls to safe `SetAnchorsAndOffsetsPreset(...)` (`Minsize`), preserving any explicit `margin` argument |
| `GF_Godot_002` | Replaces hardcoded input action string literals with `InputActions.<Constant>` (or `global::GFramework.Godot.Generated.InputActions.<Constant>` when the namespace is not imported) |
| `GF_Godot_005` | Replaces hardcoded localization key string literals with `LocalizationKeys.<Member>` and inserts the `using` directive for the resolved `LocalizationKeys` namespace when missing |
| `GF_Life_001` | Captures discarded `IResourceHandle<T>` leases into `using var lease = ...;` or extracts inline `.Resource` dereferences onto a scoped `using var` lease before accessing `.Resource` |
| `GF_Life_002` | Offers explicit discard (`_ = ...;`) and unique local variable capture (`var handle = ...;`) |
| `GF_Life_003` | Removes `.ConfigureAwait(false)` / `.ConfigureAwait(ConfigureAwaitOptions.None)` or adds `ConfigureAwaitOptions.ContinueOnCapturedContext` when other flags such as `SuppressThrowing` are set |
| `GF_Det_001` | Rewrites non-deterministic clock calls to an in-scope `TimeProvider` (or injects a `TimeProvider` parameter), maps `Random.Shared` to an in-scope `DeterministicRandom`, or inserts an auditable `#pragma warning disable/restore GF_Det_001` pair for non-simulation boundaries |
| `GF_Common_001` | Inserts the missing `partial` modifier on source-generator target classes, `record`s, and `record struct`s |

### `GF_Godot_001`: Bare `SetAnchorsPreset` {#codefix-gf-godot-001}

**Before** (`SetAnchorsPreset` keeps stale offsets on programmatic controls):

```csharp
using Godot;

namespace MyGame.UI;

public sealed partial class PauseOverlay : ColorRect
{
    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
    }
}
```

**After** (CodeFix: *Use SetAnchorsAndOffsetsPreset*):

```csharp
using Godot;

namespace MyGame.UI;

public sealed partial class PauseOverlay : ColorRect
{
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }
}
```

### `GF_Godot_002`: Hardcoded input action literal {#codefix-gf-godot-002}

**Before** (string literals silently break when an action is renamed in `project.godot`):

```csharp
using Godot;

namespace MyGame.Gameplay;

public sealed partial class PlayerMovement : CharacterBody2D
{
    public override void _PhysicsProcess(double delta)
    {
        var direction = Input.GetVector("move_left", "move_right", "move_up", "move_down");
        Velocity = direction * 240f;
        MoveAndSlide();
    }
}
```

**After** (CodeFix: *Replace with InputActions.\<Constant\>*):

```csharp
using GFramework.Godot.Generated;
using Godot;

namespace MyGame.Gameplay;

public sealed partial class PlayerMovement : CharacterBody2D
{
    public override void _PhysicsProcess(double delta)
    {
        var direction = Input.GetVector(
            InputActions.MoveLeft,
            InputActions.MoveRight,
            InputActions.MoveUp,
            InputActions.MoveDown);
        Velocity = direction * 240f;
        MoveAndSlide();
    }
}
```

### `GF_Godot_005`: Hardcoded localization key literal {#codefix-gf-godot-005}

**Before** (raw string keys silently drift when `.po` entries are renamed):

```csharp
using GFramework.Core.Abstractions.Localization;

namespace MyGame.UI;

public sealed class MenuBanner
{
    public string ReadPlay(ILocalizationService loc) => loc.Get("menu.play");
}
```

**After** (CodeFix: *Replace with LocalizationKeys.\<Member\>*):

```csharp
using GFramework.Core.Abstractions.Localization;
using GFramework.Godot.Generated;

namespace MyGame.UI;

public sealed class MenuBanner
{
    public string ReadPlay(ILocalizationService loc) => loc.Get(LocalizationKeys.Menu.Play);
}
```

### `GF_Life_001`: Uncaptured resource lease {#codefix-gf-life-001}

**Before** (inline `.Resource` dereference drops the returned `IResourceHandle<T>` without releasing the lease):

```csharp
using GFramework.Core.Abstractions.Resource;

namespace MyGame.UI;

public sealed class PortraitLoader
{
    public string ReadTitle(IResourceManager resources)
    {
        return resources.Acquire<string>("ui/title").Resource;
    }
}
```

**After** (CodeFix: *Extract resource lease into 'using' variable*):

```csharp
using GFramework.Core.Abstractions.Resource;

namespace MyGame.UI;

public sealed class PortraitLoader
{
    public string ReadTitle(IResourceManager resources)
    {
        using var lease = resources.Acquire<string>("ui/title");
        return lease.Resource;
    }
}
```

### `GF_Life_002`: Discarded subscription or pause handle {#codefix-gf-life-002}

**Before** (dropping the returned `IDisposable` leaks the subscription until the bus is destroyed):

```csharp
using GFramework.Core.Abstractions.Events;

namespace MyGame.UI;

public sealed record ScoreChanged(int Value);

public sealed class ScoreListener
{
    public void Bind(IEventBus bus)
    {
        bus.Subscribe<ScoreChanged>(OnScoreChanged);
    }

    private void OnScoreChanged(ScoreChanged evt)
    {
    }
}
```

**After** (CodeFix: *Capture handle in local variable*, then retain and dispose on teardown):

```csharp
using System;
using GFramework.Core.Abstractions.Events;

namespace MyGame.UI;

public sealed record ScoreChanged(int Value);

public sealed class ScoreListener : IDisposable
{
    private IDisposable? _subscription;

    public void Bind(IEventBus bus)
    {
        var handle = bus.Subscribe<ScoreChanged>(OnScoreChanged);
        _subscription?.Dispose();
        _subscription = handle;
    }

    public void Dispose()
    {
        _subscription?.Dispose();
        _subscription = null;
    }

    private void OnScoreChanged(ScoreChanged evt)
    {
    }
}
```

### `GF_Life_003`: `ConfigureAwait(false)` on a Godot host {#codefix-gf-life-003}

**Before** (continuations resume on a thread-pool thread before touching `Godot.Control`):

```csharp
using System.Threading.Tasks;
using Godot;

namespace MyGame.UI;

public sealed partial class SaveBanner : Control
{
    private Label _status = null!;

    public override void _Ready() => _status = GetNode<Label>("Status");

    public async Task RefreshAsync(Task<string> loadTitleTask)
    {
        var title = await loadTitleTask.ConfigureAwait(false);
        _status.Text = title;
    }
}
```

**After** (CodeFix: *Preserve SynchronizationContext*):

```csharp
using System.Threading.Tasks;
using Godot;

namespace MyGame.UI;

public sealed partial class SaveBanner : Control
{
    private Label _status = null!;

    public override void _Ready() => _status = GetNode<Label>("Status");

    public async Task RefreshAsync(Task<string> loadTitleTask)
    {
        var title = await loadTitleTask;
        _status.Text = title;
    }
}
```

### `GF_Det_001`: Non-deterministic clock or RNG call {#codefix-gf-det-001}

**Before** (reading wall-clock `DateTime.UtcNow` inside deterministic simulation breaks replay):

```csharp
using System;

namespace MyGame.Sim;

public sealed class TurnClock(TimeProvider clock)
{
    public DateTime ReadUtc() => DateTime.UtcNow;
}
```

**After** (CodeFix: *Use deterministic TimeProvider 'clock'* — or *Inject 'TimeProvider' parameter* when none is in scope, or *Suppress GF_Det_001 for non-simulation boundary* for telemetry/logging boundaries):

```csharp
using System;

namespace MyGame.Sim;

public sealed class TurnClock(TimeProvider clock)
{
    public DateTime ReadUtc() => clock.GetUtcNow().UtcDateTime;
}
```

### `GF_Common_001`: Missing `partial` modifier {#codefix-gf-common-001}

**Before** (source generators cannot emit `__InjectGetNodes_Generated()` into a non-`partial` class):

```csharp
using GFramework.Godot.SourceGenerators.Abstractions;
using Godot;

namespace MyGame.UI;

public sealed class HudBar : HBoxContainer
{
    [GetNode]
    private Label _scoreLabel = null!;
}
```

**After** (CodeFix: *Add 'partial' modifier*):

```csharp
using GFramework.Godot.SourceGenerators.Abstractions;
using Godot;

namespace MyGame.UI;

public sealed partial class HudBar : HBoxContainer
{
    [GetNode]
    private Label _scoreLabel = null!;
}
```

## `.editorconfig` options {#options}

| Option key | Accepted values | Default | Purpose |
| --- | --- | --- | --- |
| `gframework_size.max_file_lines` | Non-negative integer or `none` | Disabled | Single-file line ceiling (`0` or `none` disables) |
| `gframework_size.count_mode` | `physical` \| `non_blank` | `physical` | Line counting mode for size rules |
| `gframework_size.max_partial_type_lines` | Non-negative integer or `none` | Inherits file ceiling if both partial options are absent | Aggregate line ceiling across multi-file `partial` types |
| `gframework_size.max_partial_files` | Non-negative integer or `none` | Disabled | Maximum non-generated files spanned by one `partial` type |
| `gframework_size.forbid_numbered_split_names` | `true` \| `false` | `true` | Enables or disables `GF_Size_003` |
| `gframework_arch.forbidden_namespaces` | Comma- or semicolon-separated patterns | Empty | Forbidden namespace patterns (`Godot`, `Godot.*`, `*.Net.*`) |
| `gframework_arch.allowed_namespaces` | Comma- or semicolon-separated patterns | Empty | Exception patterns that override `forbidden_namespaces` |
| `gframework_arch.composition_root` | `true` \| `false` | `false` | Marks composition-root or test files exempt from `GF_Arch_002` |
| `gframework_arch.enforce_composition_root` | `true` \| `false` | Auto | Explicitly enables or disables `GF_Arch_002` |
| `gframework_arch.require_synchronization_context` | `true` \| `false` | Auto | Explicitly enables or disables `GF_Life_003` |
| `gframework_godot.input_action_methods` | Comma-separated method names | Empty | Additional project helper method names accepting input action names checked by `GF_Godot_002` (for example `GetActionKeyLabel`) |
| `gframework_godot.localization_methods` | Comma-separated method names | Empty | Additional project helper method names accepting localization keys checked by `GF_Godot_005` and `GF_Godot_008` (for example `Tr, Fmt, GetPlural`; names containing `Plural` with `(key, key, integralCount, ...)` are classified as dual-key plural helpers; prefer commas because `;` starts `.editorconfig` comments) |
| `gframework_godot.localization_plural_methods` | Comma-separated method names | Empty | Explicit project plural helper method names (for example `TrN, Format`) whose `(singularKey, pluralKey, integralCount, ...)` overloads are classified as dual-key plural calls by `GF_Godot_008` (ahead of single-key `Format`/`Get` extension fallbacks) and checked for hardcoded keys by `GF_Godot_005` |
| `gframework_reflection.forbid_reflection` | `true` \| `false` | `false` | Opt-in master switch activating `GF_Reflect_001` for matching files |
| `gframework_reflection.allow_embedded_resources` | `true` \| `false` | `true` | Allows `Assembly.GetManifestResourceStream` / `GetManifestResourceNames` / `GetManifestResourceInfo` and `Type.Assembly` when `forbid_reflection = true` |
| `gframework_reflection.forbid_reflection_json` | `true` \| `false` | `true` | Flags reflection-based `System.Text.Json.JsonSerializer` overloads (without `JsonTypeInfo`/`JsonSerializerContext`), non-generic `JsonStringEnumConverter`, and `DefaultJsonTypeInfoResolver` when `forbid_reflection = true` |
| `gframework_reflection.forbid_dynamic` | `true` \| `false` | `true` | Flags C# `dynamic` declarations and dynamic operations when `forbid_reflection = true` |
| `gframework_determinism_include_namespaces` | Comma-separated namespace patterns | Empty (all namespaces) | Restricts `GF_Det_001` to matching simulation namespaces (for example `*.Core, *.Core.*`); invalid patterns emit `GF_Config_001` |
| `gframework_determinism_exclude_namespaces` | Comma-separated namespace patterns | Empty | Exempts matching namespaces from `GF_Det_001` (overrides `gframework_determinism_include_namespaces`); invalid patterns emit `GF_Config_001` |
| `gframework_determinism_exclude_paths` | Comma-separated path globs or prefixes | Empty | Exempts matching source paths from `GF_Det_001` (for example `game/Host/**, tools/`) |
| `gframework_theme_facade_types` | Comma-separated type names or wildcard patterns | Empty | Exempts centralized theme facade types and their nested helpers from `GF_Godot_003` (for example `UiTheme, UiStyle, Demo.Styles.ThemeFacade, *ThemeBuilder`) |
| `gframework_theme_facade_paths` | Comma-separated path globs or prefixes | Empty | Exempts matching source paths from `GF_Godot_003` (for example `game/UI/Theme/**, UiTheme.cs`) |
| `gframework_raw_file_write_allowed_paths` | Comma-separated path globs or prefixes | Empty | Exempts storage drivers, acceptance harnesses, and CLI tools from `GF_Godot_006` (for example `game/Storage/**, tests/Acceptance/**, tools/`) |
| `gframework_hotpath_check_input_methods` | `true` \| `false` | `true` | Controls whether `GF_Godot_004` also inspects `_Input`, `_UnhandledInput`, `_UnhandledKeyInput`, `_ShortcutInput`, and `_GuiInput` in addition to `_Process`, `_PhysicsProcess`, and `_Draw`; invalid values emit `GF_Config_001` |

**Allowlist & scoping matching rules**

- **Defaults preserve strictness**: When any allowlist or scoping key is omitted, the corresponding rule checks all non-generated files with zero implicit exemptions.
- **Determinism precedence (`GF_Det_001`)**: `gframework_determinism_exclude_paths` is evaluated first, then `gframework_determinism_exclude_namespaces`, and finally `gframework_determinism_include_namespaces` (when non-empty, only matching namespaces are checked). Namespace patterns follow the exact same dot-segment glob semantics as `gframework_arch.*`.
- **Path globs and prefixes**: `gframework_determinism_exclude_paths`, `gframework_theme_facade_paths`, and `gframework_raw_file_write_allowed_paths` normalize `\` to `/`, match case-insensitively, and support `**` (multi-segment), `*` (single-segment), `?` (single character), and segment-boundary directory/file prefixes (such as `game/Storage/` or `UiTheme.cs`) against both relative and absolute Roslyn source paths.
- **Theme facade types (`GF_Godot_003`)**: `gframework_theme_facade_types` matches simple names (`UiTheme`), namespace- and containing-type-qualified names stripped of generic type arguments (`Demo.Styles.ThemeFacade`), `*` wildcards (`*ThemeBuilder`), and any nested helper types inside a matched facade.
- **Custom plural localization wrappers (`GF_Godot_008`)**: A custom static, instance, or `ILocalizationService` extension method is classified as a dual-key plural call (`singularKey`, `pluralKey`, `count`, followed by format arguments) only when its parameter list begins with two `string`/`StringName` key parameters and an integral count parameter (`sbyte`, `byte`, `short`, `ushort`, `int`, `uint`, `long`, or `ulong`, with full-range compile-time constant `== 1` vs `!= 1` evaluation including `ulong.MaxValue`), AND either the method name contains `Plural` (case-insensitive) in `gframework_godot.localization_methods` or the method name is explicitly listed in `gframework_godot.localization_plural_methods`. Single-key helpers with fixed format arguments plus trailing `params` (such as `Fmt(string key, string name, int score, params object?[] rest)`) are never guessed as plural, while explicitly configured plural overloads (such as a dual-key `Format` extension on `ILocalizationService`) take precedence over single-key `Format` fallback without affecting single-key overloads.
- **Use commas in `.editorconfig`**: Prefer `,` over `;` when listing multiple entries, because `.editorconfig` parsers treat `;` as an inline comment delimiter.

```ini
[*.cs]
# Scope GodotGameStrict cleanly without disabling rules globally or sprinkling #pragma suppressions
gframework_determinism_include_namespaces = *.Core, *.Core.*
gframework_determinism_exclude_namespaces = *.Core.Diagnostics, *.Core.Diagnostics.*
gframework_determinism_exclude_paths = game/Host/**, tools/
gframework_theme_facade_types = UiTheme, UiStyle
gframework_theme_facade_paths = game/UI/Theme/**
gframework_raw_file_write_allowed_paths = game/Storage/**, tests/Acceptance/**, tools/
gframework_hotpath_check_input_methods = true
```

`GF_Size_001` checks each file. `GF_Size_002` checks the combined handwritten declarations of a type. Set both severities to `error` to block builds. When only `max_file_lines` is configured, the aggregate line limit inherits that value. Existing multi-file types may therefore receive new diagnostics on upgrade. Setting either partial option selects the explicit aggregate policy. For example, setting only `max_partial_files = 1` allows one handwritten file plus generated code. An explicit `0` or `none` disables the corresponding limit.

Each directory's limits and counting mode apply to the whole type. A permissive primary file cannot hide violations in another directory. Generated code is excluded. Treat these limits as safeguards. When a feature owns separate state or has its own update or reset cycle, extract a focused type with explicit operations.

## Quick-adoption presets {#presets}

### Opt-in `.globalconfig` presets (`GodotStrict`, `CoreAot`, and `GodotGameStrict`) {#preset-globalconfig}

`GeWuYou.GFramework.Analyzers` ships three opt-in `.globalconfig` presets wired via `buildTransitive/GeWuYou.GFramework.Analyzers.targets`. Leaving `GFrameworkAnalyzerPreset` unset injects no preset files and preserves all default behaviors. `GodotStrict` and `CoreAot` set `global_level = -10` while `GodotGameStrict` sets `global_level = -5` so combining presets preserves strict error severities without conflicts, and project `.editorconfig` overrides always take precedence.

```xml
<PropertyGroup>
  <!-- Choose GodotStrict, CoreAot, GodotGameStrict, or combine with a semicolon -->
  <GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>
</PropertyGroup>
```

- **`GodotStrict`**: Promotes `GF_Arch_002`, `GF_Life_001..003`, `GF_Config_001`, and `GF_Godot_001` to `error`, and activates `GF_Life_004..005` and `GF_Godot_002..009` at `warning`.
- **`CoreAot`**: Enables `gframework_reflection.forbid_reflection = true` (`GF_Reflect_001` at `error`), activates `GF_Det_001` (`warning`), and enforces `GF_Arch_001..002`, `GF_Life_001..002`, and `GF_Config_001` at `error`.
- **`GodotGameStrict`**: Strict Godot + NativeAOT production game baseline. Enables `gframework_reflection.forbid_reflection = true`, `allow_embedded_resources = true`, `forbid_reflection_json = true`, and `forbid_dynamic = true`; promotes `GF_Reflect_001`, `GF_Det_001`, `GF_Arch_001..002`, `GF_Life_001..004`, `GF_Config_001`, `GF_Size_003`, `GF_Godot_001..006`, and `GF_Godot_008` to `error`, and activates `GF_Godot_007`, `GF_Godot_009`, and `GF_Life_005` at `warning` for incremental Boy Scout migration. (Exempt `tests/**.cs` and `game/acceptance/**.cs` from `GF_Godot_006` in `.editorconfig` when tests write temp files.)

### Minimal safety preset (zero-config defaults) {#preset-minimal}

Installing `GeWuYou.GFramework.Analyzers` with no `.editorconfig` changes immediately activates:
- `GF_Arch_002` (service-locator / composition-root guard)
- `GF_Life_001` (resource lease leak prevention — `Error`)
- `GF_Life_002` (untracked EventBus/Store/Signal/PauseScope handles and unbound `UiSubscriptionScope` detection)
- `GF_Life_003` (`ConfigureAwait(false)` guard on Godot UI / lifecycle hosts)
- `GF_Life_004` (`async void` prevention in production Godot compilations)
- `GF_Godot_001` (bare `Control.SetAnchorsPreset` and `LayoutPresetMode.KeepSize` guard in Godot projects)
- `GF_Godot_002` (hardcoded Godot input action string literal guard when generated `InputActions` exists)
- `GF_Godot_005` / `GF_Godot_008` (hardcoded `LocalizationKeys` and `[LocalizationArity(N)]` format arity checks when generated `LocalizationKeys` exists)
- `GF_Godot_007` (hardcoded theme token literal guard when generated `Theme*` tables exist)
- `GF_Size_003` (numbered split filename prevention)

### Layered configuration example {#example}

Use this stricter preset in multi-project Godot + pure-C# repositories to enforce architectural boundaries and file-size budgets per layer:

```ini
root = true

[*.cs]
dotnet_diagnostic.GF_Size_001.severity = error
dotnet_diagnostic.GF_Size_002.severity = error
dotnet_diagnostic.GF_Size_003.severity = error
dotnet_diagnostic.GF_Arch_001.severity = error
dotnet_diagnostic.GF_Arch_002.severity = error
dotnet_diagnostic.GF_Life_001.severity = error
dotnet_diagnostic.GF_Life_002.severity = error
dotnet_diagnostic.GF_Life_003.severity = error
dotnet_diagnostic.GF_Reflect_001.severity = error
dotnet_diagnostic.GF_Config_001.severity = error

[src/**.cs]
gframework_size.max_file_lines = 500
gframework_size.max_partial_type_lines = 1500
gframework_size.max_partial_files = 8
gframework_arch.forbidden_namespaces = Godot.*, GFramework.Godot.*, Microsoft.Extensions.DependencyInjection.*
gframework_reflection.forbid_reflection = true

[game/**.cs]
gframework_size.max_file_lines = 500
gframework_size.max_partial_type_lines = 1500
gframework_size.max_partial_files = 8
gframework_reflection.forbid_reflection = true

[game/presentation/**.cs]
gframework_arch.forbidden_namespaces = System.IO.*, *.Net.*
gframework_arch.allowed_namespaces = *.Net.Contracts

[tests/**.cs]
gframework_size.max_file_lines = 800
gframework_arch.composition_root = true
gframework_reflection.forbid_reflection = false

[game/acceptance/**.cs]
gframework_size.max_file_lines = 800
gframework_arch.composition_root = true
```

## Namespace pattern semantics {#patterns}

- **Exact match** (`Godot`): matches only namespace `Godot`.
- **Subtree wildcard** (`Godot.*`): matches `Godot` and any descendant namespace such as `Godot.Collections`.
- **Segment wildcards** (`*.Net.*`, `*.Storage`): a standalone `*` segment matches zero or more namespace segments; intra-segment `*` (`*Storage`) matches any characters within that segment.
- **Namespace-level matching**: both `gframework_arch.forbidden_namespaces` and `gframework_arch.allowed_namespaces` match namespace names rather than individual type names, so an allowlist pattern exempts the entire matching namespace.
- **Allowlist precedence**: any namespace matching `gframework_arch.allowed_namespaces` overrides `forbidden_namespaces`.

## Composition roots and generated code {#exemptions}

- `GF_Arch_002` automatically exempts subclasses of `GFramework.Core.Architectures.Architecture`, implementations of `IArchitectureModule` and `IAsyncArchitectureHost`, static `this IServiceCollection` registration extension methods, and host root types that hold `IArchitecture` solely to invoke lifecycle methods such as `InitializeAsync` and `DisposeAsync`.
- Generated files (`*.g.cs`, `*.designer.cs`, `*.generated.cs`, `<auto-generated>` headers, and directories marked `generated_code = true` in `.editorconfig`) are skipped automatically.
- Narrow exceptions can use standard `#pragma warning disable <ID>` or path-scoped `dotnet_diagnostic.<ID>.severity = none`.

::: tip Validate `.editorconfig` typos early
Keep `GF_Config_001` enabled (or promoted to `error` in CI) so misspelled option values such as `gframework_size.count_mode = logical` fail immediately rather than silently disabling a rule.
:::

## Common pitfalls {#pitfalls}

1. **Forgetting to mark a Godot entry node as a composition root**: A `Godot.Node` bootstrapper (such as `MainRoot.cs`) that resolves initial services from `architecture.Services` triggers `GF_Arch_002` unless it either implements `IAsyncArchitectureHost` or opts in via `[MainRoot*.cs]` → `gframework_arch.composition_root = true` in `.editorconfig`.
2. **Expecting `GF_Godot_002` without `GeWuYou.GFramework.Godot.SourceGenerators`**: `GF_Godot_002` activates only when `GFramework.Godot.Generated.InputActions` exists in the compilation. Install `GeWuYou.GFramework.Godot.SourceGenerators` (or `GeWuYou.GFramework.Godot.All`) so `project.godot` generates `InputActions`.
3. **Suppressing `GF_Godot_003` instead of sharing a `Theme`**: Calling `AddThemeConstantOverride` or `AddThemeColorOverride` inside every panel builder bypasses theme switching and high-contrast palettes. Create one shared `Theme` resource (or `theme_type_variation`) and assign `panel.Theme` once.
4. **Silencing `GF_Life_002` with `_ =` on transient UI panels**: Explicit `_ =` discard is intended only for process-lifetime singletons. For scenes or UI panels that open and close repeatedly, capture the `IDisposable` handle and dispose it in `CloseAsync` / `_ExitTree`.

## Related pages {#related}

- [Organize project dependencies](../best-practices/architecture-patterns.md)
- [Resource leases](../core/resource.md)
- [Source generators](../source-generators/index.md)
