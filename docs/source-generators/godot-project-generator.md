---
title: "Godot project metadata generator"
description: "Generate strongly typed C# AutoLoads accessors and InputActions constants from project.godot."
doc_type: "reference"
packages:
  - "GeWuYou.GFramework.Godot.SourceGenerators"
  - "GeWuYou.GFramework.Godot"
host: "godot-4.8"
key_apis:
  - "AutoLoadAttribute"
  - "GFramework.Godot.Generated.AutoLoads"
  - "GFramework.Godot.Generated.InputActions"
difficulty: "beginner"
---

# Godot project metadata generator {#overview}

The Godot project metadata generator parses your Godot project's `project.godot` file (and optional `AudioBusLayout` `.tres` files) at compile time and emits strongly typed C# entry points for `[autoload]` singletons, `[input]` action names, `[layer_names]` indices/bitmasks, and audio bus names. This eliminates string typos across AutoLoads, physics layers, audio buses, and `InputMap` bindings.

## Installation and MSBuild configuration {#install}

Install the generator package in your Godot C# project (`net10.0`):

```bash
dotnet add package GeWuYou.GFramework.Godot.SourceGenerators
```

By default, the package's `.targets` file automatically registers the project-root `project.godot` as an `AdditionalFiles` item and deduplicates it if you already declared one.

| MSBuild property | Default | Purpose |
| --- | --- | --- |
| `GFrameworkAutoIncludeGodotProjectFile` | `true` | Set to `false` to manage `project.godot` `AdditionalFiles` manually. |
| `GFrameworkGodotProjectFile` | `project.godot` | Relative path from the `.csproj` directory to `project.godot`. The file name must remain `project.godot`. |
| `GFrameworkPrimaryThemeFile` | *(unset)* | Explicitly selects the primary `Theme` `.tres` resource (`res://...`, project-relative, or absolute path). Takes precedence over `project.godot` `[gui] theme/custom` and suppresses `GF_GodotTheme_004` when multiple themes exist. |
| `GFrameworkAutoIncludeGodotShaders` | `false` | Opt-in collection of `**/*.gdshader` files (customizable via `GFrameworkGodotShadersGlob`) for `ShaderParams` generation. Explicit `<AdditionalFiles Include="**/*.gdshader" />` always works regardless of this toggle. |
| `GFrameworkAutoIncludeGodotAudioManifests` | `false` | Opt-in collection of `**/*audio_manifest*.json` files (customizable via `GFrameworkGodotAudioManifestsGlob`) for `AudioCues` generation. Explicit `<AdditionalFiles>` entries always work regardless of this toggle. |

Example for a `.csproj` located in a subfolder (or when using a project reference instead of NuGet):

```xml
<PropertyGroup>
  <GFrameworkGodotProjectFile>..\project.godot</GFrameworkGodotProjectFile>
</PropertyGroup>
```

Or manual `AdditionalFiles` registration:

```xml
<PropertyGroup>
  <GFrameworkAutoIncludeGodotProjectFile>false</GFrameworkAutoIncludeGodotProjectFile>
</PropertyGroup>
<ItemGroup>
  <AdditionalFiles Include="project.godot" />
</ItemGroup>
```

## Before and after {#before-after}

**Before** (hand-typed input action strings silently fail after a rename in Project Settings and trigger `GF_Godot_002` under `GodotStrict`):

```csharp
using Godot;

namespace MyGame.Gameplay;

public partial class ManualInputWorld : Node2D
{
    public override void _Process(double delta)
    {
        var direction = Input.GetVector("demo_left", "demo_right", "demo_up", "demo_down");
        Position += direction * (float)(200.0 * delta);
    }
}
```

**After** (strongly typed `InputActions` generated directly from `Samples/GodotIntegration/project.godot`, used in `Samples/GodotIntegration/DemoWorld.cs`):

<<< ../../Samples/GodotIntegration/DemoWorld.cs#dogfood-input-actions{csharp}

## Input `project.godot` and `[AutoLoad]` mapping {#usage}

Given a `project.godot` with `[autoload]` and `[input]` sections:

```ini
[autoload]
GameRoot="*res://scripts/GameRoot.cs"
AudioHub="*res://scenes/AudioHub.tscn"

[input]
move_left={ "deadzone": 0.5, "events": [] }
jump={ "deadzone": 0.5, "events": [] }
```

When an AutoLoad points to a `.tscn` scene or a script whose C# type name differs from the AutoLoad key, annotate the `Godot.Node` class with `[AutoLoad("AudioHub")]` so the generated accessor resolves to the exact C# type instead of `Godot.Node`:

```csharp
using GFramework.Godot.SourceGenerators.Abstractions;
using Godot;

namespace MyGame.Audio;

[AutoLoad("AudioHub")]
public partial class AudioHubNode : Node
{
    public void PlayClick() { /* ... */ }
}
```

## Generated output {#generated-output}

All generated metadata classes are emitted in `namespace GFramework.Godot.Generated`:

```csharp
// AutoLoads (simplified)
namespace GFramework.Godot.Generated;

public static partial class AutoLoads
{
    public static global::MyGame.Audio.AudioHubNode AudioHub
        => GetRequiredNode<global::MyGame.Audio.AudioHubNode>("AudioHub");

    public static bool TryGetAudioHub(out global::MyGame.Audio.AudioHubNode? value)
        => TryGetNode("AudioHub", out value);
}

// InputActions (simplified)
namespace GFramework.Godot.Generated;

public static partial class InputActions
{
    public const string MoveLeft = "move_left";
    public const string Jump = "jump";
}

// LayerNames (emitted from [layer_names] in project.godot)
public static partial class LayerNames
{
    public static partial class Physics2D
    {
        public const string World = "World";
        public const int WorldLayer = 1;
        public const uint WorldMask = 1u;
    }
}

// AudioBuses (emitted when default_bus_layout.tres is added to AdditionalFiles)
public static partial class AudioBuses
{
    public const string Master = "Master";
    public const string Music = "Music";
    public static global::System.Collections.Generic.IReadOnlyList<string> All { get; } = [Master, Music];
}

// ThemeVariations / ThemeColors / ThemeConstants / ThemeFontSizes / ThemeFonts
// (emitted when a Theme .tres is in AdditionalFiles or GFrameworkAutoIncludeGodotResources=true;
//  token keys are extracted from ThemeTokens, UiPalette, UiSpacing, UiTypography, and UiFonts sections)
public static partial class ThemeVariations
{
    public const string PrimaryButtonName = "PrimaryButton";
    public static readonly global::Godot.StringName PrimaryButton = new(PrimaryButtonName);
}

public static partial class ThemeFonts
{
    public const string DisplayName = "display";
    public static readonly global::Godot.StringName Display = new(DisplayName);
}

// ShaderParams (emitted from .gdshader AdditionalFiles or GFrameworkAutoIncludeGodotShaders=true)
public static partial class ShaderParams
{
    public static partial class Outline
    {
        public const string ResourcePath = "res://shaders/outline.gdshader";
        public const string IntensityName = "intensity";
        public static readonly global::Godot.StringName Intensity = new(IntensityName);
        public static global::System.Collections.Generic.IReadOnlyList<string> AllUniforms { get; } = [IntensityName];
    }
}

// AudioCues (emitted from *audio_manifest*.json files containing schemaVersion + cues/bgm/ambient)
public static partial class AudioCues
{
    public const string ManifestResPath = "res://assets/audio/audio_manifest.json";
    public static global::System.Collections.Generic.IReadOnlyList<string> AllSfx { get; } = [Sfx.UiClick];
    public static global::System.Collections.Generic.IReadOnlyList<string> AllBgm { get; } = [Bgm.TitleTheme];
    public static global::System.Collections.Generic.IReadOnlyList<string> AllAmbient { get; } = [];

    public static partial class Sfx { public const string UiClick = "ui.click"; }
    public static partial class Bgm { public const string TitleTheme = "title_theme"; }
    public static partial class Ambient { }
}
```

To enable theme metadata generation, include your Theme `.tres` file in `<AdditionalFiles Include="presentation\game_theme.tres" />` or set `<GFrameworkAutoIncludeGodotResources>true</GFrameworkAutoIncludeGodotResources>`. The generator reads `colors`, `constants`, `font_sizes`, and `fonts` entries under `ThemeTokens`, `UiPalette`, `UiSpacing`, `UiTypography`, and `UiFonts` sections, emitting `ThemeFonts` only when font entries are declared. Set `<GFrameworkPrimaryThemeFile>` (highest precedence) or `[gui] theme/custom` in `project.godot` to pin the primary theme; when a configured theme does not match any `Theme` `.tres` in `AdditionalFiles`, the generator reports `GF_GodotTheme_003` instead of silently falling back, and when neither is configured and multiple themes exist, it reports `GF_GodotTheme_004` and deterministically selects the first file in path order.

For shader parameters (`ShaderParams`) and audio cue catalogs (`AudioCues`), add `.gdshader` / `*audio_manifest*.json` entries to `<AdditionalFiles>` or enable `<GFrameworkAutoIncludeGodotShaders>true</GFrameworkAutoIncludeGodotShaders>` / `<GFrameworkAutoIncludeGodotAudioManifests>true</GFrameworkAutoIncludeGodotAudioManifests>`. `AudioManifestGenerator` strictly filters JSON files whose file name matches `*audio_manifest*.json` and whose root object declares an integer `schemaVersion` plus at least one `cues`, `bgm`, or `ambient` array, so unrelated config or asset JSON files are never scanned. Cross-directory `.gdshader` files sharing the same base name are disambiguated by relative path prefix with `GF_GodotShader_001`.

Use the generated constants in [Godot InputMap integration](../godot/input.md) and call `AutoLoads.TryGetAudioHub(out var hub)` when code may execute outside an active `SceneTree` (such as unit tests or early tool scripts).

## Attribute options {#options}

Namespace: `GFramework.Godot.SourceGenerators.Abstractions`

| Member | Type | Required | Description |
| --- | --- | --- | --- |
| `AutoLoadAttribute(string name)` | `string` | Yes | Exact AutoLoad key declared under `[autoload]` in `project.godot`. Must be non-null and non-whitespace. |

## Constraints and pitfalls {#pitfalls}

::: warning Rebuild after editing `project.godot`
Godot's Project Settings editor writes changes to `project.godot` on disk. Rebuild the C# project (`dotnet build` or Godot's Build button) after adding, removing, or renaming AutoLoads or InputMap actions so IntelliSense picks up the regenerated members.
:::

::: warning File name must stay `project.godot`
`GFrameworkGodotProjectFile` can point to a different relative folder, but the file name itself must remain `project.godot` or the generator ignores the file and emits an MSBuild warning.
:::

## Diagnostics {#diagnostics}

| Diagnostic ID | Severity | Cause | Fix |
| --- | --- | --- | --- |
| `GF_GodotProject_001` | Error | Class marked with `[AutoLoad]` does not derive from `Godot.Node` | Inherit from `Godot.Node` (or a subtype) |
| `GF_GodotProject_002` | Warning | Multiple C# types map to the same AutoLoad name; generated accessor falls back to `Godot.Node` | Keep at most one `[AutoLoad("...")]` mapping per AutoLoad key |
| `GF_GodotProject_003` | Warning | Two AutoLoad keys normalize to the same C# identifier; a stable numeric suffix was appended | Rename one of the AutoLoad keys if you want cleaner identifiers |
| `GF_GodotProject_004` | Warning | Two InputMap action names normalize to the same C# identifier; a stable numeric suffix was appended | Rename one of the action keys to avoid ambiguity |
| `GF_GodotProject_005` | Warning | Duplicate `[autoload]` entry in `project.godot`; only the first entry is used | Remove the duplicate line in `project.godot` |
| `GF_GodotProject_006` | Warning | Duplicate `[input]` entry in `project.godot`; only the first entry is used | Remove the duplicate line in `project.godot` |
| `GF_GodotProject_007` | Warning | Multiple `[layer_names]` entries in the same category normalized to the same identifier; numeric suffix appended | Rename one of the layers to avoid ambiguity |
| `GF_GodotProject_008` | Warning | Multiple audio bus names normalized to the same identifier; numeric suffix appended | Rename one of the audio buses to avoid ambiguity |
| `GF_GodotTheme_001` | Warning | Multiple theme variation names normalized to the same identifier; numeric suffix appended | Rename one of the conflicting variations |
| `GF_GodotTheme_002` | Warning | Multiple theme token keys normalized to the same identifier; numeric suffix appended | Rename one of the conflicting token keys |
| `GF_GodotTheme_003` | Warning | Configured `GFrameworkPrimaryThemeFile` or `project.godot` `[gui] theme/custom` matched no `Theme` `.tres` in `AdditionalFiles` (including empty lists) | Include the configured `.tres` in `<AdditionalFiles>` or fix `GFrameworkPrimaryThemeFile` / `theme/custom` |
| `GF_GodotTheme_004` | Warning | Multiple `Theme` `.tres` resources found without `GFrameworkPrimaryThemeFile` or `[gui] theme/custom`; deterministically selected the first by path order | Set `<GFrameworkPrimaryThemeFile>`, set `[gui] theme/custom` in `project.godot`, or include only the primary theme in `<AdditionalFiles>` |
| `GF_GodotShader_001` | Warning | Multiple `.gdshader` files in different directories share the same base name; disambiguated by relative path prefix | Rename one of the shaders or reference the disambiguated class under `ShaderParams` |
| `GF_GodotShader_002` | Warning | Multiple uniforms in a `.gdshader` normalized to the same C# identifier; numeric suffix appended | Rename one of the conflicting uniforms for cleaner identifiers |
| `GF_GodotAudio_001` | Warning | Multiple audio cue or track IDs in the same section normalized to the same C# identifier; numeric suffix appended | Rename one of the conflicting IDs in `*audio_manifest*.json` |

## Related pages {#related}

- [Adapt Godot InputMap](../godot/input.md)
- [Node lookup generator](./get-node-generator.md)
- [Source generators overview](./index.md)
