---
title: "PO localization generator"
description: "Generate strongly typed LocalizationKeys constants and arity-checked TypedLocalizationAccessor from gettext .po catalogs at compile time."
packages:
  - "GeWuYou.GFramework.Godot.SourceGenerators"
  - "GeWuYou.GFramework.Godot"
host: "godot-4.8"
key_apis:
  - "GFramework.Godot.Generated.LocalizationKeys"
  - "GFramework.Godot.Generated.TypedLocalizationAccessor"
  - "GodotLocalizationServiceGeneratedExtensions.Typed"
difficulty: "beginner"
---

# PO localization generator {#overview}

The PO localization generator parses gettext `.po` catalogs passed through MSBuild `AdditionalFiles` and emits dot-grouped `LocalizationKeys` constants. When `GeWuYou.GFramework.Godot` is referenced, it also emits `TypedLocalizationAccessor` bound to `GodotLocalizationService`, moving key spelling and composite format placeholder arity (`{0}`, `{1:F1}`) checks to compile time.

## Installation and configuration {#install}

Install `GeWuYou.GFramework.Godot.SourceGenerators` in your Godot C# project and include your `.po` files as `AdditionalFiles`:

```xml
<ItemGroup>
  <AdditionalFiles Include="localization\**\*.po" />
</ItemGroup>
```

Optional MSBuild properties (automatically exposed via `CompilerVisibleProperty` in the package `.targets`):

| MSBuild property | Default | Purpose |
| --- | --- | --- |
| `GFrameworkLocalizationNamespace` | `GFramework.Godot.Generated` | Namespace for emitted localization types. |
| `GFrameworkLocalizationDefaultLocale` | `locale/fallback` from `project.godot`, or first locale alphabetically | Baseline locale used to validate placeholder arity across locales. |

## Usage {#usage}

Given `localization/en/ui.po`:

```po
msgid ""
msgstr ""
"Language: en\n"

msgid "menu.play"
msgstr "Play"

msgid "hud.wave_status"
msgstr "Wave {0} · {1} remaining"
```

Call through `LocalizationKeys` or `service.Typed()`:

```csharp
using GFramework.Godot.Generated;
using GFramework.Godot.Localization;

var service = new GodotLocalizationService();
var typed = service.Typed();

string playLabel = typed.Menu.Play();
string waveText = typed.Hud.WaveStatus(3, 12);
string rawKey = LocalizationKeys.Hud.WaveStatus;
```

## Generated output {#generated-output}

- `LocalizationArityAttribute.g.cs` (via `RegisterPostInitializationOutput`): emits the zero-runtime-dependency `internal sealed class LocalizationArityAttribute(int arity)` in `GFramework.Godot.Generated`.
- `GFramework_Godot_Generated_LocalizationKeys.g.cs`: emits `LocalizationKeys.<Group>.<Key>` constants grouped by the first dot segment (unprefixed keys are placed under `General`), each annotated with `[LocalizationArity(N)]` reflecting the reference locale's required composite format argument count (`0` when no positional placeholders exist, honoring `{0:N1}`, `{1,-5}`, and ignoring escaped braces <code v-pre>{{</code> / <code v-pre>}}</code>) for compile-time arity validation by `GF_Godot_008`.
- `GFramework_Godot_Generated_LocalizationAccessor.g.cs` (when `ILocalizationService` is in compilation): emits the `service.Typed()` extension method and zero-allocation `readonly struct` group accessors. Arities `0..8` emit fixed-parameter overloads; higher arities fall back to `params object?[] args`.

## Diagnostics {#diagnostics}

| Diagnostic ID | Severity | Cause | Fix |
| --- | --- | --- | --- |
| `GF_GodotL10n_001` | Warning | Duplicate `msgid` declared in the same locale | Remove the duplicate entry |
| `GF_GodotL10n_002` | Warning | A key is missing from one or more locales | Add the missing `msgid` entry to the affected `.po` file |
| `GF_GodotL10n_003` | Warning | Placeholder arity differs between locales for the same key | Align `{0}`..`{N}` placeholder counts across all locales |
| `GF_GodotL10n_004` | Warning | Multiple keys normalized to the same C# identifier; numeric suffix appended | Rename one of the keys for cleaner identifiers |
| `GF_GodotL10n_005` | Warning | Malformed composite format placeholder (e.g. `{0`, `{0,abc}`, `{0foo}`) | Fix braces or escape literal braces with doubled braces (<code v-pre>{{</code> / <code v-pre>}}</code>) |

## Related pages {#related}

- [Apply Godot Settings & Localization](../godot/setting.md)
- [Godot project metadata generator](./godot-project-generator.md)
- [Source generators overview](./index.md)
