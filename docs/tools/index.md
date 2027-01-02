---
title: "Developer tools"
description: "Use gframework-game-tools 2.5.1 (zero-dependency Python 3.11+ installable wheel, declarative gft CLI, audio onset/variant gates, UIL007 collapsible host guard, net-smoke --steam-mock, run --coop, Windows PE icon stamping, parallel DAG check, offline NuGet AI discovery & skill sync) and MSBuild build-version injection."
packages:
  - "gframework-game-tools"
  - "GeWuYou.GFramework.Godot"
host: "Python 3.11+ & .NET 10"
key_apis:
  - "gft"
  - "game_tools.toml"
  - "gframework_game_tools.config"
  - "gframework_game_tools.cli"
  - "gframework_game_tools.ai_discovery"
  - "gframework_game_tools.ai_query"
  - "gframework_game_tools.ai_sync"
  - "gframework_game_tools.auto_tag_cli"
  - "gframework_game_tools.toolchain"
  - "gframework_game_tools.audit"
  - "gframework_game_tools.localization"
  - "gframework_game_tools.snapshot"
  - "gframework_game_tools.bake_ui_chrome"
  - "gframework_game_tools.audio_gate"
  - "gframework_game_tools.audio_analysis"
  - "gframework_game_tools.windows_pe_icon"
  - "gframework_game_tools.docs_gate"
  - "gframework_game_tools.export_hygiene_gate"
  - "gframework_game_tools.edition_strip"
  - "GameVersionFormatter"
difficulty: "intermediate"
---

# Developer tools {#overview}

GFramework provides companion developer tooling that remains completely decoupled from your runtime C# dependencies:

- **`tools/gframework-game-tools` (`2.5.1`)** — A zero-dependency Python 3.11+ installable wheel package with declarative `game_tools.toml` configuration and a unified `gft` CLI (while preserving all importable Python modules) covering cgroup-aware 3-phase parallel DAG `gft check --parallel` (`--fast`, `--only`, `--skip`), declarative `[suites.<name>]` test/simulation runners (`gft run-suite`), declarative TOML `extra_rules` hooks, pure-stdlib documentation hygiene (`gft check-docs`, `DOC001`–`DOC006`), export & GDPC `.pck` / Windows `.ico` brand-icon hygiene (`gft check-export-hygiene`, `EXP001`–`EXP004`), product-neutral Windows PE `.exe` icon stamping (`[export].windows_pe_icon` & `gft stamp-pe-icon`), offline NuGet API discovery (`gft api search/show`) and lockfile-offline AI sync (`gft ai sync --check --offline`), toolchain pinning, isolated Linux Xvfb UI audits (`gft audit`), dev probes (`gft dev-probe`), networking smoke (`gft net-smoke --steam-mock`), dual-window local co-op preview (`gft run --coop`), NUnit category runs (`gft test --category`), snapshot packaging (`gft snapshot`), AI editor bridge (`gft editor --ai`), font glyph checks (`gft check-font-glyphs`), multi-domain `.po` & UI/audio unified gates (`AUD001`–`AUD011`, `UIT001`–`UIT012`, `UIB001`–`UIB011`, `UIL001`–`UIL007`, `UIM001`–`UIM003`, `L10N201`–`L10N204`), and Conventional Commits auto-tagging.

## GFramework Game Tools (`2.5.1`) {#game-tools}

`tools/gframework-game-tools` requires only the **Python 3.11+ standard library** at runtime (zero mandatory third-party packages). Starting in `2.0.0` (and expanded through `2.5.1` with `UIL007` raw collapsible clip-host guard, WAV attack onset latency & multi-variant spectral consistency gates, `gft net-smoke --steam-mock`, `gft run --coop`, product-neutral Windows PE `.exe` icon stamping, cgroup-aware parallel DAG checks, declarative `[suites.<name>]` / `gft run-suite`, unified audio/UI/l10n/brand-icon QA gates, declarative `extra_rules`, `check-docs`, `check-export-hygiene`, and full CLI command exposure), it ships as a standard wheel (`gframework_game_tools-2.5.1-py3-none-any.whl`) attached to every GFramework GitHub Release and drives routine game workflows from a repository-root `game_tools.toml` via the `gft` command—eliminating copy-pasted `dev.py` and `auto_tag.py` boilerplate across game repositories.

### Installation and quick start {#installation}

```mermaid
flowchart LR
    REL["GitHub Release (gframework_game_tools-2.5.1-py3-none-any.whl)"] -->|"pip install --no-deps"| CLI["gft CLI + gframework_game_tools Package"]
    TOML["Game Repo game_tools.toml"] --> CLI
    CLI --> WORKFLOW["api / ai sync / check --parallel / run --coop / net-smoke --steam-mock / export / stamp-pe-icon"]
```

Download the wheel and checksum file from a GFramework GitHub Release, or install directly from a local checkout:

```bash
# Verify the wheel digest and install offline
sha256sum -c gframework_game_tools.sha256
python3 -m pip install --no-deps gframework_game_tools-2.5.1-py3-none-any.whl

# Or install in editable mode from this repository
python3 -m pip install -e tools/gframework-game-tools

# Verify CLI installation
gft --version
gft version --json
```

Optional image helpers (Pillow) can be requested via `gframework-game-tools[imaging]`.

### Declarative configuration (`game_tools.toml`) {#configuration}

Place `game_tools.toml` at your game repository root. `gft` auto-discovers it upward to the Git root (or pass `--config <path>` explicitly):

```toml
[project]
name = "MyGame"
solution = "MyGame.sln"
game_csproj = "game/MyGame.csproj"
core_csproj = "src/MyGame.Core/MyGame.Core.csproj"
tests_csproj = ["tests/*/*.csproj"]
godot_project_dir = "game"
smoke_marker = "MY_GAME_SMOKE_PASS"
godot_version = "4.8"

[paths]
artifacts_dir = "artifacts"
logs_dir = "artifacts/logs"
locale_dir = "game/localization"
localization_manifest = "scripts/localization/domains.json"
ui_theme_path = "game/presentation/theme.tres"
ui_scenes = ["game"]
audio_dir = "game/assets/audio"
python_tests_dir = "scripts/tests"

[check]
parallel = true

[gates]
python_tests = true

[gates.file_size]
enabled = true
no_baseline = true
excluded_prefixes = ["game/addons/"]

[gates.localization]
enabled = true
check_unused_keys = true

[gates.ui_theme]
enabled = true
min_font_size = 12
max_inline_overrides = 0
extra_rules = ["scripts/custom_theme_rules.py:check_brand"]

[gates.docs]
enabled = true
max_total_bytes = 12288
max_handwritten_bytes = 8192
max_lines = 120
max_nested_agents_bytes = 3500
max_nested_agents_lines = 50
companion_files = { "CLAUDE.md" = 500 }
# Optional: setting skip_dir_segments replaces the default list (/.git/, /node_modules/,
# /.vitepress/, /obj/, /bin/, /.godot/, /artifacts/, /.local/); retain needed defaults alongside custom segments.
skip_dir_segments = ["/.git/", "/node_modules/", "/.vitepress/", "/obj/", "/bin/", "/.godot/", "/artifacts/", "/.local/", "/.generated/"]

[[gates.extra]]
name = "custom-audit"
command = ["{python}", "scripts/custom_audit.py", "--check"]
release_only = false
timeout = 120

[[gates.extra]]
name = "ai-sync-check"
command = ["gft", "ai", "sync", "--check"]
after_restore = true
timeout = 60
```

> **Note:** Extra gates marked `after_restore = true` execute immediately after `gft restore` during `gft check`
> (ensuring cold-cache CI has restored NuGet assets first) and are intentionally skipped by `gft check --gates-only`.
> In parallel mode, disk-backed built-in static gates run in isolated Python subprocesses (forwarding `--config` and `--root`),
> non-native `dotnet` commands preserve shared Roslyn compiler servers (`VBCSCompiler`), and Python callers can extend Phase 3
> via `dev_cli.run_check(..., test_filter=..., smoke_variants=..., smoke_engine_args=..., post_import_tasks=...)`
> (hooks share the Phase 3 session lock after `godot-import`, propagate exceptions as check failures, and honor `--only`/`--skip`).
> Run `gft ai sync --check` explicitly if you want to verify AI context sync outside a full `gft check`.

```toml

[export]
default_output_dir = "artifacts/exports"
presets = { win-x64 = "Windows Desktop", linux-x64 = "Linux" }
# Optional product-neutral Windows PE .exe icon stamping hook (runs after win-* export)
windows_pe_icon = "res://assets/brand/app.ico"
windows_pe_icon_rcedit = "rcedit"
windows_pe_icon_on_missing = "warn" # "warn" | "skip" | "error"
windows_pe_icon_required_sizes = [16, 32, 48, 256]

[suites.balance_soak]
description = "Headless NUnit balance simulation suite (writes summary.md into BALANCE_REPORT_DIR)"
project = "tests/MyGame.Balance.Tests/MyGame.Balance.Tests.csproj"
category = "BalanceSim"
out_dir = "artifacts/balance"
report_dir_env = "BALANCE_REPORT_DIR"
expected_files = ["summary.md"]

[release]
pre_1_0 = true
tag_prefix = "v"
provider = "github"
```

#### What's new in v2.5.x {#v250-features}

All `2.5.x` capabilities are pure Python 3.11+ stdlib, 100% opt-in, and preserve full backward compatibility with `2.4.x` configs and CLI commands:

| Feature | Config / CLI | Highlights |
| --- | --- | --- |
| Raw Collapsible Host Guard (`UIL007`, `2.5.1`) | `[gates.ui_layout]` `forbid_raw_collapsible_clip_host`, `collapsible_host_allowlist` | Flags direct `GodotUiMotion.AnimateCollapsible(...)` calls (distinguishing framework calls from declarations and other receivers) so collapsible UI mounts on `GodotCollapsibleContainer` / `CollapsibleSectionDrawer` instead of stale `ClipContents` hosts. |
| Audio Onset Latency (`AUD010`) | `[gates.audio]` `max_onset_ms`, `onset_threshold_ratio`, `onset_threshold_dbfs`, `onset_skip_patterns` | Detects sluggish leading silence before WAV attack onset in milliseconds (relative to peak or absolute dBFS floor) while skipping ambient/BGM globs cleanly. |
| Variant Spectral Consistency (`AUD011`) | `[gates.audio]` `check_variant_consistency`, `max_variant_centroid_ratio`, `max_variant_band_l1`, `max_variant_rms_spread_db` | Groups multi-variant WAVs via manifest cue `variants`/`paths` or numbered filename stems (`*_01`/`*_02`/`*_v1`) and flags spectral centroid, 3-band energy L1, or RMS loudness outliers against sibling medians/pairs. |
| Steam Loopback Mock Smoke | `gft net-smoke --steam-mock` (`--steam-mock-dir`, `--host-user`, `--client-user`, `--host-steam-id`, `--client-steam-id`) | Spawns paired headless host/client with canonical `SteamLaunchArguments` flags (`--steam-mock`, shared `--steam-mock-dir`, distinct Steam IDs & persona names) plus `GFRAMEWORK_STEAM_MOCK*` env vars—requiring zero live Steam client. |
| Local Dual-Window Co-op Launch | `gft run --coop` (`--port`, `--steam-mock`, `--host-position`, `--client-position`, `--client-delay`, `--host-arg`, `--client-arg`) | Launches paired side-by-side host & client windows with isolated `.local/user-data-coop/{host,client}` directories, optional Steam loopback mock wiring, and coordinated process-tree shutdown when either window closes or crashes. |
| Windows PE `.exe` Icon Stamping | `[export].windows_pe_icon*` & `gft stamp-pe-icon [--dry-run]` | Validates Windows PE (`MZ` + `PE\0\0`) binaries and multi-frame `.ico` assets, runs `rcedit` (auto-wrapping Windows `.exe` `rcedit` with `wine` on POSIX when present), and supports `--dry-run` plus `warn` / `skip` / `error` missing-tool policies. |

#### Unified v2.4.x QA gate rules & declarative suites {#v240-gates}

All `2.4.x` additions remain opt-in and preserve existing rule IDs with zero mandatory external Python packages:

| Surface | New Rule IDs / Subcommand | Highlights |
| --- | --- | --- |
| Audio (`[gates.audio]`) | `AUD007`–`AUD009` | Pure-Python Radix-2 FFT spectral centroid, narrowband tonal spike, final-1ms tail click, and loop-seam RMS checks (`AUD007`); SHA-256 asset ledger parity (`AUD008`); strictly opt-in `ffmpeg` EBU R128 LUFS / True Peak (`AUD009`, `ffmpeg_missing_behavior = "skip" \| "error"`). |
| UI Theme (`[gates.ui_theme]`) | `UIT007`–`UIT012` | Upgraded multi-file `tokens_files`, multi-line `AddThemeConstantOverride`, target-typed `Color`, prefix allowlist + denylist; required `EmptyPanel` / `StyleBoxEmpty` & variations (`UIT007`), `SystemFont` ban (`UIT008`), nested `FontVariation` ban (`UIT009`), `.ttf.import`/`.otf.import` determinism (`UIT010`), BBCode `[font_size=N]` floor (`UIT011`), and `DrawString` / `DrawMultilineString` floor (`UIT012`). |
| UI Chrome (`[gates.ui_chrome]`) | `UIB009`–`UIB011` | `png_io` 9-slice 4-edge visibility delta, H/V symmetry diff, and interior ornament clearance (`UIB009`); `StyleBoxFlat` minimum border width floor (`UIB010`); `.png.import` `mipmaps/generate=false` guard (`UIB011`). |
| UI Layout (`[gates.ui_layout]`) | `UIL005`–`UIL006` | C# `ScrollContainer` inner `MarginContainer` `margin_right` floor (`UIL005`) and raw `CreateTween()` ban outside `tween_facade_files` (`UIL006`). |
| Localization Hygiene (`[gates.l10n_hygiene]`) | `L10N204` | Declarative `.po` `banned_patterns` (table or array-of-tables with `locales`, `domains`, `ignore_case`, `message`, and `# l10n-hygiene:ignore`). |
| Export Hygiene (`[gates.export_hygiene]`) | `EXP004` | Pure-stdlib Windows `.ico` multi-frame parser (`parse_ico_resolutions`, BMP + PNG-in-ICO, default `[16, 32, 48, 256]`) and `project.godot` brand-icon validation (enable via `check_brand_icons = true` or `require_project_godot_icons = true`; rejects `res://icon.svg` by default via `forbid_default_icon_svg = true`). |
| Declarative Suites (`[suites.<name>]`) | `gft run-suite` | Run NUnit `category` / custom `filter` suites (with TRX execution check) or custom `command` suites (`{python}`, `{dotnet}`, `{root}`, `{out_dir}`), `--list --json`, `--env KEY=VALUE`, and `expected_files` verification. |

#### Documentation budget options (`[gates.docs]`) {#docs-gate-budgets}

In addition to `max_total_bytes`, `max_handwritten_bytes`, and `max_line_chars`, `[gates.docs]` supports four optional `DOC002` budget controls for tiered `AGENTS.md` repositories:

| Option | Default | Semantics |
| --- | --- | --- |
| `max_lines` | `0` (disabled) | Maximum physical line count for the root `agents_file` (`AGENTS.md`); set to `0` to disable. |
| `max_nested_agents_bytes` | `0` (disabled) | Maximum UTF-8 byte budget enforced on every auto-discovered nested `**/AGENTS.md` outside `skip_dir_segments`; set to `0` to disable. |
| `max_nested_agents_lines` | `0` (disabled) | Maximum physical line count for every auto-discovered nested `**/AGENTS.md`; set to `0` to disable. Enabling either nested limit also scans discovered nested `AGENTS.md` files under `DOC001`/`DOC003`/`DOC004` without flagging them as `DOC005` orphans. |
| `companion_files` | `{}` | Mapping of repository-relative companion instruction file paths to maximum UTF-8 byte limits (for example `{ "CLAUDE.md" = 500 }`). Existing companion files are also validated by `DOC001`/`DOC003`/`DOC004`. |

### Unified `gft` CLI usage {#cli-usage}

```bash
# Toolchain diagnostics and pinned binary installation
gft doctor
gft bootstrap-tools
gft bootstrap-templates --platform windows

# Build, test, import, headless smoke, audit, probe, and parallel DAG acceptance checks
gft restore --configuration Release
gft build
gft test
gft test --category BalanceSim
gft run-suite --list --json
gft run-suite balance_soak --env SIM_SEED=42
gft import
gft smoke
gft audit --resolution 1280x720
gft dev-probe --script "wait 2; dump-state"
gft net-smoke
gft net-smoke --steam-mock
gft run --coop --resolution 960x540 --steam-mock
gft check --parallel
gft check --parallel --test-filter "TestCategory!=Slow"
gft check --fast --skip smoke
gft check --release

# Desktop export, Windows PE icon stamping, export hygiene, export smoke, edition stripping, snapshot, and auto-tagging
gft export --preset linux-x64
gft export --preset win-x64 --pe-icon res://assets/brand/app.ico
gft stamp-pe-icon --exe artifacts/exports/win-x64/MyGame.exe --ico res://assets/brand/app.ico --dry-run --json
gft check-export-hygiene --json
gft export-smoke --artifact artifacts/exports/linux-x64/MyGame.x86_64
gft edition-strip --out-dir artifacts/demo-stripped
gft snapshot version --json
gft auto-tag --dry-run

# Offline NuGet API discovery, AI index/skill sync, and isolated AI editor bridge
gft api search "storage"
gft api show GodotFileStorage --signatures   # Shorthand: gft api GodotFileStorage --signatures
gft api search "SceneTree"
gft ai sync
gft ai sync --check --offline
gft editor --ai
gft ai-editor status

# Individual quality/docs gates and procedural chrome baking
gft check-file-size --report
gft check-localization --json
gft format-localization --check
gft check-l10n-hygiene --json
gft check-font-glyphs --json
gft check-ui-theme --json
gft check-ui-chrome --json
gft check-ui-layout --json
gft check-audio --json
gft check-docs --json
gft bake-ui-chrome --spec scripts/ui_chrome_spec.json --out-dir game/assets/ui/chrome
```

### Migrating from `vendor.py` and legacy compatibility {#vendoring}

To migrate a repository from `1.7.0` or earlier vendored copies to `2.5.1`:

1. Install `gframework_game_tools-2.5.1-py3-none-any.whl` in local development and CI environments.
2. Add `game_tools.toml` at your game repository root, moving project paths, gate settings, export presets, and custom scripts into `[project]`, `[check]`, `[gates]`, `[[gates.extra]]`, `[suites.<name>]`, and `[export]`.
3. Remove the vendored `scripts/gframework_game_tools/` copy and duplicated wrapper scripts, then switch CI and local commands to `gft check --parallel`, `gft run-suite`, `gft export`, and `gft auto-tag`.

For offline repositories that have not yet switched to wheel installation, the legacy `vendor.py` helper remains available with `--version 2.5.1`:

```bash
# Legacy compatibility: sync or verify a vendored snapshot
python3 vendor.py /path/to/game/scripts --version 2.5.1
python3 vendor.py /path/to/game/scripts --version 2.5.1 --check
```

When modifying shared code inside `tools/gframework-game-tools`, run its full unit test suite before releasing:

```bash
cd tools/gframework-game-tools
python3 -m unittest discover -p "test_*.py" -v
```

::: warning Keep shared edits upstream
Do not patch toolkit source files directly inside downstream game repositories; if you still rely on `vendor.py`, `--check` computes SHA-256 checksums across every vendored module and fails on local drift.
:::

### Included modules (`2.5.1`) {#modules}

| Module | Responsibility | Key usage notes |
| --- | --- | --- |
| `docs_gate` | Pure-stdlib documentation hygiene gate (`DOC001`–`DOC006`) for Markdown relative links/anchors and inline backtick repo paths (`[gates.docs].skip_dir_segments` skips configured ephemeral directories such as `/.godot/`, `/bin/`, `/obj/` for inline backtick repo paths only; broken Markdown relative links pointing to missing files inside skipped directories still trigger `DOC001`), root/nested `AGENTS.md` and `companion_files` byte/line budgets (`max_lines`, `max_nested_agents_bytes`, `max_nested_agents_lines`, `companion_files`), declarative `[[gates.docs.ssot]]` parity, dual-CI wheel & `.editorconfig` parity, orphan/archive/wall-of-text topology, and offline AI index verification | Runs in `<1s` via `gft check-docs`; pair with `gft ai sync --check --offline` in docs-only CI without needing NuGet restore. |
| `export_hygiene_gate` | Static `export_presets.cfg` validation (`EXP001`), forbidden export artifact leak checks (`EXP002`), pure-Python GDPC v2/v3/v4 `.pck` forensic entry parser (`EXP003`, `parse_gdpc_entries`), and Windows `.ico` multi-frame + `project.godot` brand-icon validation (`EXP004`, `parse_ico_resolutions`) | Exposed as `gft check-export-hygiene` and `[gates.export_hygiene]` to catch debug symbols, internal docs, stripped-content leaks, placeholder icons, or incomplete `.ico` assets before shipping. |
| `ai_discovery`, `ai_query`, `ai_sync` | Offline NuGet package graph discovery (including Godot `.godot/mono/temp/obj/project.assets.json`), `ai/capability-map.json` + XML-doc search/show (`gft api`), optional `dnx dotnet-inspect --signatures`, and bounded `<= 4 KB` `AGENTS.md` + `.agents/skills/gframework-*` sync (`gft ai sync [--check]`) | Rejects mixed-version conflicts and symlinks; add `gft ai sync --check` to `[[gates.extra]]` so AI guidance never drifts from pinned NuGet packages. |
| `config`, `config_models` | Declarative `game_tools.toml` discovery, typed dataclasses, and strict schema validation | Walks upward to the Git root and rejects unknown keys, invalid types, or unpinned Godot versions at load time. |
| `cli`, `dev_cli`, `gate_cli` | Unified `gft` CLI entrypoint, build/test/import/smoke/export orchestration, and built-in gate runners | Holds a single checkout session lock across native preparation and launch, reaps owned process trees on interruption, and runs `[[gates.extra]]` hooks. |
| `auto_tag_cli` | Reusable Conventional Commits SemVer auto-tagging engine and stdlib GitHub REST client | Supports `--dry-run`, custom `tag_prefix`, `pre_1_0` policy, and both `github` and `local` immutable tag providers. |
| `toolchain` | Pinned .NET / Godot binary and export template resolution with SHA-512 verification | Applies `cache_namespace` from `game_tools.toml` automatically so caches stay isolated per project. |
| `development` | `run_godot_import`, `isolated_xvfb_env`, `verify_invalid_launch`, `run_parallel_tasks`, `execute_check_steps` · Locked NuGet restore profiles, build/test commands, concurrent static checks, and isolated Linux Xvfb capture | Use `run_isolated_capture` for reproducible headless captures and `execute_check_steps(..., parallel=True)` to run independent check steps concurrently. |
| `runtime` | Checkout-scoped native process receipt, explicit task binding (`bind`), subreaper supervision, status inspection, and safe stop/destroy | Prevents orphaned game processes and fails fast when a task-managed checkout is accessed with a missing or mismatched `PREVIEW_TASK_ID`. |
| `export` | Temporary PE version stamping for `export_presets.cfg`, custom preset name + separate `runtime_id` support, `verify_export_layout`, and export opening smoke runner | Stamps release/snapshot versions cleanly during export and validates `.pck` plus required runtime sibling files. |
| `windows_pe_icon` | Product-neutral Windows PE `.exe` header validation, multi-frame `.ico` validation, `rcedit` stamping (with POSIX `wine` wrapping), `--dry-run`, and `[export].windows_pe_icon*` post-export hook | Exposed as `gft stamp-pe-icon` and integrated into `gft export` for Windows `.exe` presets with `warn` / `skip` / `error` missing-tool behavior. |
| `quality` | File-size governance scanning (including `--no-baseline` strict mode, excluded prefixes, and allowlists), baseline monotonicity checks, and exemption parsing | Complements `GeWuYou.GFramework.Analyzers`; new repositories can enable `no_baseline = true` to enforce default ceilings with zero baseline file. |
| `release` | Pre-1.0 / SemVer stable release tag and deterministic development snapshot version calculator | Supports configurable `tag_prefix` and `pre_1_0` rules for CI tags and export stamping. |
| `snapshot`, `snapshot_gitea`, `snapshot_release` | Windows x64 bundle verification, zip packaging, Gitea V4 Actions Artifact upload/pruning, and immutable tag/release publishing | Expose the shared `snapshot_cli_main` entrypoint from your game's release script. |
| `ai_editor` | Optional pinned Godot AI add-on setup, checkout-local editor settings, and verified MCP bridge | Keeps AI editor tooling isolated per worktree instead of mutating global user editor settings. |
| `audit` | Isolated Xvfb UI readability audit runner, `UiAuditManifest` v1 verification, and Markdown report generation | Validates UI readability, clipping, and layout captures automatically during headless runs. |
| `test_runners` | NUnit `Category=` / custom `--filter` suite runner (`gft run-suite`), dual-process headless networking smoke (`gft net-smoke [--steam-mock]`), and interactive dual-window co-op session runner (`gft run --coop`) | Coordinates TRX-verified suites, Steam loopback mock headless smoke runs, and side-by-side local co-op previews with coordinated process-tree shutdown. |
| `po_codec` | Pure-Python GNU gettext `.po` parser, canonical UTF-8 serializer, `.NET` composite format validator, and Han character detector | Validates `{0}` / `{1:N0}` placeholder integrity across translations without external gettext binaries. |
| `localization` | Multi-domain `.po` catalog manifest loader, cross-file deduplication, locale/domain/placeholder parity checks, canonical `Ordinal` sorting, flat-to-split migration, and `project.godot` `locale/translations` sync | Keeps Godot `.po` localization catalogs deterministic and free of merge conflicts or missing keys. |
| `font_glyph_check` | Pure-Python TrueType/OpenType `cmap` (Format 4 & 12) reader, emoji guard, and bundled font stack glyph coverage checker | Catches missing glyphs and disallowed emoji across `.po` files and extra rule strings in CI without native font libraries. |
| `dev_probe` | Isolated Linux Xvfb scripted development probe runner (`--dev-script` / `--dev-script-file`) and `GodotDevScriptReport` v1 verification | Executes non-interactive scripted debug commands, captures, and state dumps deterministically. |
| `localization_ref_check` | Config-driven static C#/JSON localization key reference (including generated `LocalizationKeys.*` / `TypedLocalizationAccessor` usage), format-arity, interpolated-template, enum-family, opt-in unused-key (`L10N106`), UI probe prefix-sync gate, and `cli_main` | Detects unresolved keys, placeholder count mismatches, and stale raw-key probe regexes while treating generated typed key calls as first-class references. |
| `localization_hygiene` | Static C# UI hardcoded text (`L10N201`), `.po` whitespace parity (`L10N202`), hardcoded CJK (`L10N203`), and declarative `.po` `banned_patterns` (`L10N204`) gate | Supports `l10n-hygiene:ignore` exemptions, `register_rule` / `extra_rules` custom rule plug-ins, and `cli_main`. |
| `png_io` | Stdlib-only 8-bit PNG reader (`read_png`) and writer (`write_png`, `PngImage`) | Decodes RGB/RGBA/Grayscale/Grayscale+Alpha/Indexed (with `PLTE`/`tRNS`) PNGs with zero external packages. |
| `ui_theme_gate` | Static `.tscn`/`.tres`/`.import`/C# theme discipline gate (`THEME001`–`THEME003`, `UIT001`–`UIT012`) | Checks inline overrides, tokens, facades, inline colors, `EmptyPanel`, `SystemFont`, nested `FontVariation`, font import determinism, BBCode & `DrawString` font floors, plus `register_rule` / `extra_rules`. |
| `ui_chrome_gate` | Static and `png_io`-backed UI border/chrome craft gate (`UIB001`–`UIB011`) | Verifies 9-slice margins, transparent outer borders, button-state parity, 4-edge visibility/symmetry/ornament clearance, `StyleBoxFlat` border floor, `.png.import` mipmaps, and ScrollContainer clipping. |
| `bake_ui_chrome` | Deterministic 4× supersampled procedural 9-slice UI chrome baker | Generates anti-aliased rounded 9-slice PNGs and margin manifests with stdlib only, passing `ui_chrome_gate` out of the box. |
| `ui_layout_guards` | Static `.tscn`/C# UI layout & modal-input regression guards (`UIL001`–`UIL007`, `UIM001`–`UIM003`) | Flags oversized min sizes, unwrapped labels, nested `ScrollContainer`s, C# layout thrash, scroll inner right-padding, raw `CreateTween()`, raw `GodotUiMotion.AnimateCollapsible(...)` hosts, and modal/ESC input guards with `ui-layout:ignore`. |
| `audio_gate`, `audio_analysis` | Pure-stdlib WAV/OGG/MP3 acoustic, FFT spectral, onset latency (`AUD010`), multi-variant spectral/loudness consistency (`AUD011`), SHA-256 ledger, opt-in `ffmpeg` EBU R128 LUFS, and `AudioCueCatalog` manifest gate (`AUD001`–`AUD011`) | Validates sample rate, channels, duration, clipping, silence floor, DC offset, Radix-2 FFT spectral centroid/narrowband/tail-click/loop-seam, leading-silence onset latency, manifest/stem variant consistency, SHA-256 ledger, opt-in LUFS/True Peak, and cross-section manifest orphans. |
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

## Related pages {#related}

<NextStepCards :columns="2" :items='[
  {"title":"Typed Game Configuration","description":"Define YAML tables validated by JSON Schema with compile-time source generation.","href":"/game/config-system","badge":"Game"},
  {"title":"Schema Config Generator","description":"Compile JSON schemas into strongly typed C# config tables and catalogs.","href":"/source-generators/schema-config-generator","badge":"Generator"},
  {"title":"Roslyn Analyzers","description":"Enforce file sizes, layer boundaries, and lifecycle safety at compile time.","href":"/analyzers/","badge":"Analyzers"},
  {"title":"Development Environment","description":"Set up .NET 10, Godot 4.8, Python 3.11+, and Bun locally.","href":"/contributor/development-environment","badge":"Contributor"}
]' />
