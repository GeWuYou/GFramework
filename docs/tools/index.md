---
title: "Developer tools"
description: "Use gframework-game-tools 1.7.0 (Python 3.11+ stdlib CLI toolkit), MSBuild build-version injection, and the VS Code configuration extension."
packages:
  - "gframework-game-tools"
  - "gframework-config-tool"
  - "GeWuYou.GFramework.Godot"
host: "VS Code & Python 3.11+"
key_apis:
  - "vendor.py"
  - "gframework_game_tools.toolchain"
  - "gframework_game_tools.audit"
  - "gframework_game_tools.localization"
  - "gframework_game_tools.snapshot"
  - "gframework_game_tools.bake_ui_chrome"
  - "gframework_game_tools.audio_gate"
  - "gframework_game_tools.edition_strip"
  - "GameVersionFormatter"
difficulty: "intermediate"
---

# Developer tools {#overview}

GFramework provides two companion developer tools that remain completely decoupled from your runtime C# dependencies:

1. **`tools/gframework-game-tools` (`1.7.0`)** — A Python 3.11+ standard-library-only toolkit vendored into game repositories (with Apache-2.0 `LICENSE` and `SHA256SUMS`) to automate toolchain pinning, parallel check steps, isolated Linux Xvfb UI audits, dev probes, export stamping and layout checks, multi-domain gettext `.po` / font / reference / hygiene checks, stdlib PNG I/O, 4× supersampled 9-slice chrome baking, UI theme/chrome/layout gates, audio quality gates, and policy-free edition stripping.
2. **`tools/gframework-config-tool`** — A VS Code extension for browsing, validating, and visually editing YAML + JSON Schema game configuration files.

## GFramework Game Tools (`1.7.0`) {#game-tools}

`tools/gframework-game-tools` uses **Python 3.11+ with the standard library only**—no `pip`, virtual environments, or runtime network access required. Your game repository retains ownership of its `dev.py` entrypoint, export presets, smoke scenarios, success markers, and pinned lockfiles, while sharing battle-tested operational modules via explicit versioned vendoring.

### Vendoring and integrity verification {#vendoring}

```mermaid
flowchart LR
    UP["tools/gframework-game-tools (v1.7.0)"] -->|"vendor.py /path/to/game/scripts --version 1.7.0"| GAME["Game Repo scripts/gframework_game_tools"]
    GAME -->|"SHA-256 Manifest + LICENSE"| CHK["vendor.py ... --check (Drift Verification)"]
    GAME --> DEV["Game-Owned dev.py Entrypoint"]
```

Run from `tools/gframework-game-tools` inside a clean game task branch:

```bash
# Install or update the vendored snapshot
python3 vendor.py /path/to/game/scripts --version 1.7.0

# Verify vendored files, LICENSE, against the versioned source and SHA-256 manifest
python3 vendor.py /path/to/game/scripts --version 1.7.0 --check
```

Review the generated diff before committing to your game repository. When modifying shared code inside `tools/gframework-game-tools`, run its unit test suite before bumping the version:

```bash
cd tools/gframework-game-tools
python3 -m unittest discover
```

::: warning Keep shared edits upstream
Never patch vendored files directly in a game repository without mirroring the change upstream; `--check` computes SHA-256 checksums across every vendored module and fails on local drift.
:::

### Included modules (`1.7.0`) {#modules}

| Module | Responsibility | Key usage notes |
| --- | --- | --- |
| `toolchain` | Pinned .NET / Godot binary and export template resolution with SHA-512 verification | Set `toolchain.CACHE_NAMESPACE` in your game entrypoint before resolving binaries so caches stay isolated per project. |
| `development` | `run_godot_import`, `isolated_xvfb_env`, `verify_invalid_launch`, `run_parallel_tasks`, `execute_check_steps` · Locked NuGet restore profiles, build/test commands, concurrent static checks, and isolated Linux Xvfb capture | Use `run_isolated_capture` for reproducible headless captures and `execute_check_steps(..., parallel=True)` to run independent check steps concurrently. |
| `runtime` | Checkout-scoped native process receipt, explicit task binding (`bind`), subreaper supervision, status inspection, and safe stop/destroy | Prevents orphaned game processes and fails fast when a task-managed checkout is accessed with a missing or mismatched `PREVIEW_TASK_ID`. |
| `export` | Temporary PE version stamping for `export_presets.cfg`, extensible `run_export_command` (`extra_env`, `extra_export_args`, `skip_import`), `verify_export_layout`, and export opening smoke runner | Stamps release/snapshot versions cleanly during export and validates `.pck` plus required runtime sibling files. |
| `quality` | File-size governance scanning (including `--no-baseline` strict mode), baseline monotonicity checks, and exemption parsing | Complements `GeWuYou.GFramework.Analyzers`; new repositories or templates can pass `--no-baseline` to enforce default ceilings with zero baseline file. |
| `release` | Pre-1.0 / SemVer stable release tag and deterministic development snapshot version calculator | Produces reproducible version strings for CI tags and export stamping. |
| `snapshot`, `snapshot_gitea`, `snapshot_release` | Windows x64 bundle verification, zip packaging, Gitea V4 Actions Artifact upload/pruning, and immutable tag/release publishing | Expose the shared `snapshot_cli_main` entrypoint from your game's release script. |
| `ai_editor` | Optional pinned Godot AI add-on setup, checkout-local editor settings, and verified MCP bridge | Keeps AI editor tooling isolated per worktree instead of mutating global user editor settings. |
| `audit` | Isolated Xvfb UI readability audit runner, `UiAuditManifest` v1 verification, and Markdown report generation | Validates UI readability, clipping, and layout captures automatically during headless runs. |
| `test_runners` | NUnit `Category=` suite runner (balance-sim / fuzz) and dual-process headless networking smoke helper | Coordinates server + client headless processes for automated multiplayer smoke verification. |
| `po_codec` | Pure-Python GNU gettext `.po` parser, canonical UTF-8 serializer, `.NET` composite format validator, and Han character detector | Validates `{0}` / `{1:N0}` placeholder integrity across translations without external gettext binaries. |
| `localization` | Multi-domain `.po` catalog manifest loader, cross-file deduplication, locale/domain/placeholder parity checks, canonical `Ordinal` sorting, flat-to-split migration, and `project.godot` `locale/translations` sync | Keeps Godot `.po` localization catalogs deterministic and free of merge conflicts or missing keys. |
| `font_glyph_check` | Pure-Python TrueType/OpenType `cmap` (Format 4 & 12) reader, emoji guard, and bundled font stack glyph coverage checker | Catches missing glyphs and disallowed emoji across `.po` files and extra rule strings in CI without native font libraries. |
| `dev_probe` | Isolated Linux Xvfb scripted development probe runner (`--dev-script` / `--dev-script-file`) and `GodotDevScriptReport` v1 verification | Executes non-interactive scripted debug commands, captures, and state dumps deterministically. |
| `localization_ref_check` | Config-driven static C#/JSON localization key reference, format-arity, interpolated-template, enum-family, opt-in unused-key (`L10N106`), UI probe prefix-sync gate, and `cli_main` | Detects unresolved keys, placeholder count mismatches, and stale raw-key probe regexes before runtime. |
| `localization_hygiene` | Static C# UI hardcoded text literal (`L10N201`) and `.po` leading/trailing whitespace parity (`L10N202`) gate | Supports `l10n-hygiene:ignore` exemptions, `register_rule` / `extra_rules` custom rule plug-ins, and `cli_main`. |
| `png_io` | Stdlib-only 8-bit PNG reader (`read_png`) and writer (`write_png`, `PngImage`) | Decodes RGB/RGBA/Grayscale/Grayscale+Alpha/Indexed (with `PLTE`/`tRNS`) PNGs with zero external packages. |
| `ui_theme_gate` | Static `.tscn`/`.tres` theme discipline gate (`THEME001` inline overrides, `THEME002` unknown `theme_type_variation`, `THEME003` min font size) | Supports `register_rule` / `extra_rules` custom rule plug-ins alongside `check_ui_theme_gate` and `cli_main`. |
| `ui_chrome_gate` | Static and `png_io`-backed UI border/chrome safety gate (`UIB001`–`UIB005`) | Supports `register_rule` / `extra_rules` custom rule plug-ins and verifies 9-slice margins, transparent outer borders, and ScrollContainer clipping. |
| `bake_ui_chrome` | Deterministic 4× supersampled procedural 9-slice UI chrome baker | Generates anti-aliased rounded 9-slice PNGs and margin manifests with stdlib only, passing `ui_chrome_gate` out of the box. |
| `ui_layout_guards` | Static `.tscn`/C# UI layout regression guards (`UIL001`–`UIL004`) | Flags oversized fixed minimum sizes, unwrapped long labels, nested `ScrollContainer`s, and C# layout thrash with `ui-layout:ignore` exemptions. |
| `audio_gate` | Pure-stdlib WAV/OGG/MP3 acoustic and cue-manifest quality gate (`AUD001`–`AUD006`) | Validates sample rate, channels, duration, clipping, silence floor, DC offset, size budgets (skipping full decode on oversized files), and manifest integrity; supports `register_rule`. |
| `edition_strip` | Policy-free build-time allowlist stripper for JSON, plain `msgid`/`msgstr` `.po`, and Godot 4 GDPC v2/v3/v4 `.pck` archives | Enforces contained relative paths so outputs never overwrite sources, and rejects unsupported `msgctxt`/`msgid_plural` or kept `fuzzy` `.po` entries rather than silently dropping markers or translations. |

## MSBuild Build Version Injection (`BuildVersionInfo`) {#build-version-info}

`GeWuYou.GFramework.Godot` ships a transitive MSBuild target (`GeWuYou.GFramework.Godot.targets`) that can generate `BuildVersionInfo` (`Version`, `GitCommitShort`, `InformationalVersion`) at build time. Generation defaults to `false` so existing projects that already define their own `BuildVersionInfo` never encounter `CS0101` duplicate-type errors until they opt in:

```xml
<PropertyGroup>
  <GFrameworkGenerateBuildVersionInfo>true</GFrameworkGenerateBuildVersionInfo>
</PropertyGroup>
```

```csharp
using GFramework.Godot.Versioning;

var label = GameVersionFormatter.FormatDisplay(BuildVersionInfo.Version, BuildVersionInfo.GitCommitShort);
```

## VS Code Configuration Tool (`gframework-config-tool`) {#config-tool}

`tools/gframework-config-tool` is a VS Code extension for browsing, validating, and visually editing YAML game configuration backed by GFramework's JSON Schema subset.

### Setup and workflow {#config-tool-setup}

1. Install from the Visual Studio Marketplace: [GFramework Config Tool](https://marketplace.visualstudio.com/items?itemName=GeWuYou.gframework-config-tool).
2. Open your game project root in VS Code with both `config/` (YAML data) and `schemas/` (`*.schema.json` definitions) present.
3. Use the **GFramework Config** tree view to inspect domains, records, and schema definitions:
   - Edit individual records through the generated form UI or open the underlying YAML directly.
   - Use **batch scalar editing** to update top-level scalar or scalar-array fields across multiple records in the same config domain.
   - Catch constraint, format, enum, and `x-gframework-ref-table` cross-reference issues before running `dotnet build`.

For the full schema contract, YAML layout, and hot-reload workflow, see [VS Code Configuration Tool](../game/config-tool.md) and [Schema Config Generator](../source-generators/schema-config-generator.md).

## Related pages {#related}

<NextStepCards :columns="2" :items='[
  {"title":"VS Code Configuration Tool","description":"Detailed guide to form editing, schema validation, and batch operations.","href":"/game/config-tool","badge":"Game"},
  {"title":"Schema Config Generator","description":"Compile JSON schemas into strongly typed C# config tables and catalogs.","href":"/source-generators/schema-config-generator","badge":"Generator"},
  {"title":"Roslyn Analyzers","description":"Enforce file sizes, layer boundaries, and lifecycle safety at compile time.","href":"/analyzers/","badge":"Analyzers"},
  {"title":"Development Environment","description":"Set up .NET 10, Godot 4.8, Python 3.11+, and Bun locally.","href":"/contributor/development-environment","badge":"Contributor"}
]' />
