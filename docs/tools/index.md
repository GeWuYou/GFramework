---
title: "Developer tools"
description: "Use gframework-game-tools 1.5.0 (Python 3.11+ stdlib CLI toolkit) and the VS Code configuration extension."
packages:
  - "gframework-game-tools"
  - "gframework-config-tool"
host: "VS Code & Python 3.11+"
key_apis:
  - "vendor.py"
  - "gframework_game_tools.toolchain"
  - "gframework_game_tools.audit"
  - "gframework_game_tools.localization"
  - "gframework_game_tools.snapshot"
difficulty: "intermediate"
---

# Developer tools {#overview}

GFramework provides two companion developer tools that remain completely decoupled from your runtime C# dependencies:

1. **`tools/gframework-game-tools` (`1.5.0`)** — A Python 3.11+ standard-library-only toolkit vendored into game repositories to automate toolchain pinning, isolated Linux Xvfb UI audits, dev probes, export stamping, multi-domain gettext `.po` localization/font/reference checks, and snapshot releases.
2. **`tools/gframework-config-tool`** — A VS Code extension for browsing, validating, and visually editing YAML + JSON Schema game configuration files.

## GFramework Game Tools (`1.5.0`) {#game-tools}

`tools/gframework-game-tools` uses **Python 3.11+ with the standard library only**—no `pip`, virtual environments, or runtime network access required. Your game repository retains ownership of its `dev.py` entrypoint, export presets, smoke scenarios, success markers, and pinned lockfiles, while sharing battle-tested operational modules via explicit versioned vendoring.

### Vendoring and integrity verification {#vendoring}

```mermaid
flowchart LR
    UP["tools/gframework-game-tools (v1.5.0)"] -->|"vendor.py /path/to/game/scripts --version 1.5.0"| GAME["Game Repo scripts/gframework_game_tools"]
    GAME -->|"SHA-256 Manifest"| CHK["vendor.py ... --check (Drift Verification)"]
    GAME --> DEV["Game-Owned dev.py Entrypoint"]
```

Run from `tools/gframework-game-tools` inside a clean game task branch:

```bash
# Install or update the vendored snapshot
python3 vendor.py /path/to/game/scripts --version 1.5.0

# Verify vendored files against the versioned source and SHA-256 manifest
python3 vendor.py /path/to/game/scripts --version 1.5.0 --check
```

Review the generated diff before committing to your game repository. When modifying shared code inside `tools/gframework-game-tools`, run its unit test suite before bumping the version:

```bash
cd tools/gframework-game-tools
python3 -m unittest discover
```

::: warning Keep shared edits upstream
Never patch vendored files directly in a game repository without mirroring the change upstream; `--check` computes SHA-256 checksums across every vendored module and fails on local drift.
:::

### Included modules (`1.5.0`) {#modules}

| Module | Responsibility | Key usage notes |
| --- | --- | --- |
| `toolchain` | Pinned .NET / Godot binary and export template resolution with SHA-512 verification | Set `toolchain.CACHE_NAMESPACE` in your game entrypoint before resolving binaries so caches stay isolated per project. |
| `development` | `run_godot_import`, `isolated_xvfb_env`, `verify_invalid_launch` · Locked NuGet restore profiles, build/test commands, log marker checks, and isolated Linux Xvfb capture | Use `run_isolated_capture` for reproducible headless screenshot and verification runs on Linux CI. |
| `runtime` | Checkout-scoped native process receipt, explicit task binding (`bind`), subreaper supervision, status inspection, and safe stop/destroy | Prevents orphaned game processes and fails fast when a task-managed checkout is accessed with a missing or mismatched `PREVIEW_TASK_ID`. |
| `export` | Temporary PE version stamping for `export_presets.cfg` and export opening smoke runner | Stamps release/snapshot versions cleanly during export without leaving dirty tracked diffs in `export_presets.cfg`. |
| `quality` | File-size governance scanning, baseline monotonicity checks, and exemption parsing | Complements `GeWuYou.GFramework.Analyzers` for non-C# assets or repository-wide baseline tracking. |
| `release` | Pre-1.0 / SemVer stable release tag and deterministic development snapshot version calculator | Produces reproducible version strings for CI tags and export stamping. |
| `snapshot`, `snapshot_gitea`, `snapshot_release` | Windows x64 bundle verification, zip packaging, Gitea V4 Actions Artifact upload/pruning, and immutable tag/release publishing | Expose the shared `snapshot_cli_main` entrypoint from your game's release script. |
| `ai_editor` | Optional pinned Godot AI add-on setup, checkout-local editor settings, and verified MCP bridge | Keeps AI editor tooling isolated per worktree instead of mutating global user editor settings. |
| `audit` | Isolated Xvfb UI readability audit runner, `UiAuditManifest` v1 verification, and Markdown report generation | Validates UI readability, clipping, and layout captures automatically during headless runs. |
| `test_runners` | NUnit `Category=` suite runner (balance-sim / fuzz) and dual-process headless networking smoke helper | Coordinates server + client headless processes for automated multiplayer smoke verification. |
| `po_codec` | Pure-Python GNU gettext `.po` parser, canonical UTF-8 serializer, `.NET` composite format validator, and Han character detector | Validates `{0}` / `{1:N0}` placeholder integrity across translations without external gettext binaries. |
| `localization` | Multi-domain `.po` catalog manifest loader, cross-file deduplication, locale/domain/placeholder parity checks, canonical `Ordinal` sorting, flat-to-split migration, and `project.godot` `locale/translations` sync | Keeps Godot `.po` localization catalogs deterministic and free of merge conflicts or missing keys. |
| `font_glyph_check` | Pure-Python TrueType/OpenType `cmap` (Format 4 & 12) reader, emoji guard, and bundled font stack glyph coverage checker | Catches missing glyphs and disallowed emoji across `.po` files and extra rule strings in CI without native font libraries. |
| `dev_probe` | Isolated Linux Xvfb scripted development probe runner (`--dev-script` / `--dev-script-file`) and `GodotDevScriptReport` v1 verification | Executes non-interactive scripted debug commands, captures, and state dumps deterministically. |
| `localization_ref_check` | Config-driven static C#/JSON localization key reference, format-arity, interpolated-template, enum-family, and UI probe prefix-sync gate | Detects unresolved keys, placeholder count mismatches, and stale raw-key probe regexes before runtime. |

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
