---
name: gframework-sourcegen-analyzers
description: Use when configuring GFramework Roslyn source generators, analyzer presets (GodotGameStrict/GodotStrict/CoreAot), CodeFixes, schema-driven YAML configs, typed .po localization keys, or gft AI context sync.
---

# GFramework Source Generators, Analyzers & AI Tooling

## Mandatory Discovery First

Query installed APIs (including zero-DLL source-generated symbols like `AudioBuses`, `InputActions`, `LocalizationKeys.RawKeyPattern`, `[SceneTree]`, `[GetNode]`, and `[BindNodeSignal]`) and keep project AI instructions synchronized with the exact pinned NuGet version:

```bash
gft api search "<query>"
gft api show <TypeOrMember> --signatures   # Shorthand: gft api <TypeOrMember>
gft ai sync                  # Updates bounded AGENTS.md index + .agents/skills/gframework-*
gft ai sync --check          # Enforces zero drift in CI / [[gates.extra]]
gft ai sync --check --offline # Lockfile-only freshness check for docs-only CI (no NuGet restore)
```

## Zero-Runtime-DLL Source Generators

All `GeWuYou.GFramework.*.SourceGenerators` packages target `netstandard2.0` and emit `internal` attributes via `RegisterPostInitializationOutput` — zero generator DLLs leak into game runtime outputs. Install generators only in consumer projects (or transitively via `GeWuYou.GFramework.Godot.All`):

- **`GeWuYou.GFramework.Core.SourceGenerators`**: `[Priority]`, `[GenerateEnumExtensions]`.
- **`GeWuYou.GFramework.Cqrs.SourceGenerators`**: generates zero-reflection `CqrsRegistration.CreateRegistry()` for `services.AddCqrsHandlers(...)` (inaccessible handlers fail at compile time with `GF_Cqrs_001`).
- **`GeWuYou.GFramework.Game.SourceGenerators`**: `SchemaConfigGenerator` (JSON Schema -> typed YAML config tables & catalogs) and `SettingsDataGenerator` (`[GenerateSettingsData]`).
- **`GeWuYou.GFramework.Godot.SourceGenerators`**: `[SceneTree]` (resolves child scripts and `instance=ExtResource(...)` instanced sub-scene root scripts/types without manual casts), `[GetNode]`, `[BindNodeSignal]`, `[AutoScene]`, `AutoLoads`, `InputActions`, `AudioBuses`, `LayerNames`, and `PoLocalizationGenerator` (`LocalizationKeys` + `TypedLocalizationAccessor`). Note: `GFrameworkAutoIncludeGodotProjectFile` defaults to `true`, while `GFrameworkAutoIncludeGodotScenes`, `GFrameworkAutoIncludeGodotResources`, and `GFrameworkAutoIncludeGodotLocalization` default to `false` (opt-in via MSBuild properties or explicit `<AdditionalFiles>`).

### Edition-Stripped / Demo Builds with `partial LocalizationKeys`

Because `LocalizationKeys` and its nested domain classes are generated as `public static partial class`, builds that strip selected `.po` domains from `<AdditionalFiles>` (such as zero-spoiler Demo editions) can keep shared presentation code compiling without embedding stripped strings by adding a build-conditional stub file:

```csharp
#if MY_DEMO_BUILD
namespace GFramework.Godot.Generated;

public static partial class LocalizationKeys
{
    public static partial class EndGame
    {
        public const string FinalBossTitle = "";
    }
}
#endif
```

## Roslyn Analyzers & Presets (`GeWuYou.GFramework.Analyzers`)

Opt into a preset via MSBuild property (in `Directory.Build.props` or `.csproj`):

```xml
<PropertyGroup>
  <GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>
</PropertyGroup>
```

| Preset | Intended Target | Highlights |
| --- | --- | --- |
| `GodotGameStrict` | Full Godot 4.8 + NativeAOT games | Promotes `GF_Det_001`, `GF_Godot_001`–`006`, reflection guards, and lifecycle rules to `error` |
| `GodotStrict` | Godot presentation projects | Enforces anchor presets (`GF_Godot_001`) as `error` and warns on raw input (`GF_Godot_002`), inline themes (`GF_Godot_003`), hot-path allocations/loads (`GF_Godot_004`), hardcoded l10n keys (`GF_Godot_005`), and raw `File` writes (`GF_Godot_006`) |
| `CoreAot` | Pure C# / NativeAOT libraries | Enforces zero-reflection boundaries and `GF_Det_001` determinism |

### Scoped `.editorconfig` Allowlists (v5.3.0)

Instead of blanket `#pragma warning disable`, configure scoped allowlists in `.editorconfig`:
- `GF_Det_001`: `gframework_determinism_include_namespaces`, `gframework_determinism_exclude_namespaces`, `gframework_determinism_exclude_paths`.
- `GF_Godot_003`: `gframework_theme_facade_types`, `gframework_theme_facade_paths`.
- `GF_Godot_004`: `gframework_hotpath_check_input_methods` (default `true`; opt out `_Input`/`_UnhandledInput` while keeping `_Process`/`_PhysicsProcess`/`_Draw`).
- `GF_Godot_006`: `gframework_raw_file_write_allowed_paths` (guards `System.IO.File`, `new FileStream`, and writable `Godot.FileAccess.Open*`).

### Built-in CodeFixes (8)

Let IDE / `dotnet format analyzers` auto-fix common violations instead of suppressing rules:
- `GF_Life_001` (resource lease disposal) & `GF_Life_002` (discarded `IUnRegister`/`IDisposable` handles)
- `GF_Det_001` (non-deterministic clock/RNG)
- `GF_Godot_001` (anchor preset), `GF_Godot_002` (hardcoded `Input` action -> `InputActions.*`), `GF_Godot_005` (hardcoded localization key -> `LocalizationKeys.*`)
- `ConfigureAwait(false)` and missing `partial` modifier fixes.

### Keeping `gft` Gates Aligned (`2.4.0`)

Configure `game_tools.toml` with `[check] parallel = true` (cgroup-aware 3-phase DAG `gft check --parallel`, `--fast`, `--only`, `--skip`), declarative `[suites.<name>]` suites via `gft run-suite`, `gft check-localization --check-unused-keys`, `gft check-l10n-hygiene` (`L10N201`–`L10N204` incl. declarative `.po` `banned_patterns`), `gft check-ui-theme` (`THEME001`–`THEME003`, `UIT001`–`UIT012`), `gft check-ui-chrome` (`UIB001`–`UIB011` incl. 9-slice pixel craft, border floor, and `.png.import` mipmaps), `gft check-ui-layout` (`UIL001`–`UIL006`, `UIM001`–`UIM003`), `gft check-audio` (`AUD001`–`AUD009` incl. pure-Python Radix-2 FFT spectral checks, SHA-256 ledger, and opt-in `ffmpeg` EBU R128 LUFS), `gft check-docs` (`DOC001`–`DOC006`), `gft check-export-hygiene` (`EXP001`–`EXP004` incl. GDPC `.pck` forensics and Windows `.ico` / `project.godot` brand icons), `gft check-font-glyphs`, and declarative `extra_rules` hooks. Use `gft ai sync --check --offline` in docs-only CI. Never edit `.agents/skills/gframework-*` manually in downstream repos — update GFramework and re-run `gft ai sync`.
