---
title: "Roslyn analyzers"
description: "Configure compile-time Roslyn rules for file and partial-type size budgets, architectural layer boundaries, composition-root discipline, and lifecycle safety via .editorconfig."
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
  - "GF_Reflect_001"
  - "GF_Godot_003"
  - "GF_Godot_004"
  - "GF_Det_001"
difficulty: "intermediate"
---

# Roslyn analyzers {#overview}

`GeWuYou.GFramework.Analyzers` is a pure build-time Roslyn analyzer package (`PrivateAssets="all"`). It ships no runtime assemblies and introduces no transitive runtime dependencies. Framework and engine symbols are discovered dynamically from the active compilation, so the package works independently across GFramework versions or standalone C# projects.

```mermaid
flowchart TD
    EC[".editorconfig Rules & Layer Scopes"] --> ANA["GeWuYou.GFramework.Analyzers (Build-Time Roslyn)"]
    SRC["C# Compilation Units"] --> ANA
    ANA --> SZ["Size Discipline (GF_Size_001..004)"]
    ANA --> AR["Layer & DI Boundaries (GF_Arch_001..002)"]
    ANA --> LF["Resource, Event & Context Safety (GF_Life_001..003)"]
    ANA --> GD["GFramework.Godot Guards (GF_Godot_001..004)"]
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
| `<a id="gf-size-001"></a>GF_Size_001` | `GFramework.Size` | `Warning` | Active when `gframework_size.max_file_lines > 0` | Enforces per-file line count ceilings for non-generated C# files (physical lines matching `wc -l` by default) |
| `<a id="gf-size-002"></a>GF_Size_002` | `GFramework.Size` | `Warning` | Explicit aggregate limits or inherited file ceiling | Aggregates symbol-level lines and file count across multi-file `partial` types |
| `<a id="gf-size-003"></a>GF_Size_003` | `GFramework.Size` | `Warning` | Enabled by default | Rejects mechanical numbered split filenames such as `Foo.Part1.cs` or `Foo_part2.cs` |
| `<a id="gf-size-004"></a>GF_Size_004` | `GFramework.Size` | `Warning` | Add `<AdditionalFiles Include="GFramework.Partials.txt" />` to an ItemGroup | List one metadata name and relative source path per line, e.g. `Demo.Run\|Logic/Run.cs`. The analyzer checks exact non-generated declaration paths relative to the manifest. |
| `<a id="gf-arch-001"></a>GF_Arch_001` | `GFramework.Architecture` | `Error` | Active when `gframework_arch.forbidden_namespaces` is non-empty | Checks `using` directives, signatures, generic type arguments, and operations against forbidden namespace patterns |
| `<a id="gf-arch-002"></a>GF_Arch_002` | `GFramework.Architecture` | `Warning` | Enabled automatically when `GFramework.Core.Abstractions` is referenced | Forbids accessing `IArchitecture.Services` or injecting/resolving container interfaces outside composition roots |
| `<a id="gf-life-001"></a>GF_Life_001` | `GFramework.Lifecycle` | `Error` | Active when `IResourceManager` / `IResourceHandle<T>` exist in compilation | Rejects discarded `Acquire`/`AcquireAsync`/`Retain` leases and inline `.Resource` dereferences |
| `<a id="gf-life-002"></a>GF_Life_002` | `GFramework.Lifecycle` | `Warning` | Active when `IEventBus` / `IEvent` / `IReadonlyBindableProperty<T>` / `IPauseStackManager` exist in compilation | Flags discarded `Subscribe`/`SubscribeWithContext`/`IEvent.Register`/`IReadonlyBindableProperty<T>.Register*`/`PauseScope`/`Push` handles (explicit `_ =` discards are allowed) |
| `<a id="gf-life-003"></a>GF_Life_003` | `GFramework.Lifecycle` | `Warning` | Inside `Godot.Node`, `SceneBehaviorBase<T>`, `IGodotUiLifecycle`, `GodotUiView`, `IAsyncArchitectureHost`, or configured files | Flags `ConfigureAwait(false)` where continuations must preserve the host `SynchronizationContext` |
| `<a id="gf-godot-001"></a>GF_Godot_001` | `GFramework.Godot` | `Warning` | Active when `Godot.Control` exists in compilation | Flags bare `Control.SetAnchorsPreset` calls and recommends `SetAnchorsAndOffsetsPreset` |
| `<a id="gf-godot-002"></a>GF_Godot_002` | `GFramework.Godot` | `Warning` | Active when generated `GFramework.Godot.Generated.InputActions` exists in compilation | Flags hardcoded input action string literals in Godot `Input`/`InputEvent`/`InputMap` APIs (including `GetAxis`/`GetVector`) and configured helper methods |
| `<a id="gf-godot-003"></a>GF_Godot_003` | `GFramework.Godot` | `Disabled` (opt-in) | Enable via `dotnet_diagnostic.GF_Godot_003.severity = warning\|error` or `GodotStrict` preset | Flags inline `Godot.Control.AddTheme*Override` calls so UI stays aligned with shared `Theme` / `theme_type_variation` tokens (`GodotInlineThemeOverrideAnalyzer`) |
| `<a id="gf-godot-004"></a>GF_Godot_004` | `GFramework.Godot` | `Disabled` (opt-in) | Enable via `dotnet_diagnostic.GF_Godot_004.severity = warning\|error` or `GodotStrict` preset | Flags `List`/`Dictionary`/`HashSet`, `Godot.Collections.*`, `StringBuilder`, array, and LINQ allocations inside `Godot.Node._Process` / `_PhysicsProcess` / `_Input` / `_UnhandledInput` and `Godot.CanvasItem._Draw` overrides (`GodotProcessAllocationAnalyzer`) |
| `<a id="gf-reflect-001"></a>GF_Reflect_001` | `GFramework.Reflection` | `Warning` | Active when `gframework_reflection.forbid_reflection = true` or `CoreAot` preset | Forbids runtime reflection (`System.Reflection`, `System.Reflection.Emit`, `Type.Get*`, `Activator.CreateInstance`, `Delegate.DynamicInvoke`/`CreateDelegate`, `LambdaExpression.Compile`), C# `dynamic`, and reflection-based `System.Text.Json` while allowing basic type identity checks and optional embedded manifest resources |
| `<a id="gf-det-001"></a>GF_Det_001` | `GFramework.Determinism` | `Disabled` (opt-in) | Enable under simulation path sections via `.editorconfig` or `CoreAot` preset | Flags `System.Random`, `DateTime.Now`/`UtcNow`/`Today`, `DateTimeOffset.Now`/`UtcNow`, `TimeProvider.System`, `Guid.NewGuid`/`CreateVersion7`, `RandomNumberGenerator`, `Environment.TickCount`/`TickCount64`, `Stopwatch` creation/`StartNew`/`GetTimestamp`/`GetElapsedTime`, and Godot `GD.Rand*` / `Godot.RandomNumberGenerator` / `Godot.Time` (`DeterminismAnalyzer`) |
| `<a id="gf-config-001"></a>GF_Config_001` | `GFramework.Configuration` | `Warning` | Triggered on unparseable option values | Reports invalid `gframework_size.*`, `gframework_arch.*`, `gframework_godot.*`, or `gframework_reflection.*` `.editorconfig` values |

## Built-in Roslyn code fixes {#codefixes}

`GeWuYou.GFramework.Analyzers` ships 5 built-in `CodeFixProvider` implementations in `analyzers/dotnet/cs` alongside the analyzers with zero runtime dependencies:

| Diagnostic ID | Automated fix |
| --- | --- |
| `GF_Godot_001` | Rewrites `SetAnchorsPreset(...)` to `SetAnchorsAndOffsetsPreset(...)` (dropping the incompatible legacy `keepOffsets` boolean argument when present) |
| `GF_Godot_002` | Replaces hardcoded input action string literals with `InputActions.<Constant>` (or `global::GFramework.Godot.Generated.InputActions.<Constant>` when the namespace is not imported) |
| `GF_Life_002` | Offers explicit discard (`_ = ...;`) and unique local variable capture (`var handle = ...;`) |
| `GF_Life_003` | Removes `.ConfigureAwait(false)` / `.ConfigureAwait(ConfigureAwaitOptions.None)` or adds `ConfigureAwaitOptions.ContinueOnCapturedContext` when other flags such as `SuppressThrowing` are set |
| `GF_Common_Class_001` | Inserts the missing `partial` modifier on source-generator target classes, `record`s, and `record struct`s |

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
| `gframework_godot.input_action_methods` | Comma- or semicolon-separated method names | Empty | Additional project helper method names accepting input action names checked by `GF_Godot_002` (for example `GetActionKeyLabel`) |
| `gframework_reflection.forbid_reflection` | `true` \| `false` | `false` | Opt-in master switch activating `GF_Reflect_001` for matching files |
| `gframework_reflection.allow_embedded_resources` | `true` \| `false` | `true` | Allows `Assembly.GetManifestResourceStream` / `GetManifestResourceNames` / `GetManifestResourceInfo` and `Type.Assembly` when `forbid_reflection = true` |
| `gframework_reflection.forbid_reflection_json` | `true` \| `false` | `true` | Flags reflection-based `System.Text.Json.JsonSerializer` overloads (without `JsonTypeInfo`/`JsonSerializerContext`), non-generic `JsonStringEnumConverter`, and `DefaultJsonTypeInfoResolver` when `forbid_reflection = true` |
| `gframework_reflection.forbid_dynamic` | `true` \| `false` | `true` | Flags C# `dynamic` declarations and dynamic operations when `forbid_reflection = true` |

`GF_Size_001` checks each file. `GF_Size_002` checks the combined handwritten declarations of a type. Set both severities to `error` to block builds. When only `max_file_lines` is configured, the aggregate line limit inherits that value. Existing multi-file types may therefore receive new diagnostics on upgrade. Setting either partial option selects the explicit aggregate policy. For example, setting only `max_partial_files = 1` allows one handwritten file plus generated code. An explicit `0` or `none` disables the corresponding limit.

Each directory's limits and counting mode apply to the whole type. A permissive primary file cannot hide violations in another directory. Generated code is excluded. Treat these limits as safeguards. When a feature owns separate state or has its own update or reset cycle, extract a focused type with explicit operations.

## Quick-adoption presets {#presets}

### Opt-in `.globalconfig` presets (`GodotStrict` and `CoreAot`) {#preset-globalconfig}

`GeWuYou.GFramework.Analyzers` ships two opt-in `.globalconfig` presets wired via `buildTransitive/GeWuYou.GFramework.Analyzers.targets`. Leaving `GFrameworkAnalyzerPreset` unset injects no preset files and preserves all default behaviors. Both presets set `global_level = -10` so project `.editorconfig` overrides always take precedence.

```xml
<PropertyGroup>
  <!-- Choose GodotStrict, CoreAot, or combine them with a semicolon: GodotStrict;CoreAot -->
  <GFrameworkAnalyzerPreset>GodotStrict</GFrameworkAnalyzerPreset>
</PropertyGroup>
```

- **`GodotStrict`**: Promotes `GF_Arch_002`, `GF_Life_001..003`, `GF_Config_001`, and `GF_Godot_001` to `error`, and activates `GF_Godot_002`, `GF_Godot_003` (inline theme overrides), and `GF_Godot_004` (hot-path allocations) at `warning`.
- **`CoreAot`**: Enables `gframework_reflection.forbid_reflection = true` (`GF_Reflect_001` at `error`), activates `GF_Det_001` (`warning`), and enforces `GF_Arch_001..002`, `GF_Life_001..002`, and `GF_Config_001` at `error`.

### Minimal safety preset (zero-config defaults) {#preset-minimal}

Installing `GeWuYou.GFramework.Analyzers` with no `.editorconfig` changes immediately activates:
- `GF_Arch_002` (service-locator / composition-root guard)
- `GF_Life_001` (resource lease leak prevention — `Error`)
- `GF_Life_002` (untracked EventBus/PauseScope handle detection)
- `GF_Life_003` (`ConfigureAwait(false)` guard on Godot UI / lifecycle hosts)
- `GF_Godot_001` (bare `Control.SetAnchorsPreset` guard in Godot projects)
- `GF_Godot_002` (hardcoded Godot input action string literal guard when generated `InputActions` exists)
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

## Related pages {#related}

- [Organize project dependencies](../best-practices/architecture-patterns.md)
- [Resource leases](../core/resource.md)
- [Source generators](../source-generators/index.md)
