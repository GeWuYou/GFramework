# GFramework Game Tools (`gframework-game-tools`)

Standard installable Python 3.11+ toolkit (`gft` CLI + reusable Python modules) with zero mandatory
third-party runtime dependencies for Godot/.NET game build, quality gates, localization, UI/audio
verification, export, and Conventional Commits release automation.

## Installation

Install the prebuilt wheel attached to a GFramework GitHub Release (or build locally from source):

```bash
# Install from a downloaded GitHub Release wheel
python3 -m pip install --no-deps gframework_game_tools-2.5.1-py3-none-any.whl

# Or install directly from this directory in editable mode
python3 -m pip install -e tools/gframework-game-tools

# Verify CLI installation
gft --version
gft version --json
```

Optional image helpers (such as Pillow-backed tooling) can be requested with `[imaging]`.

## Declarative `game_tools.toml`

Place `game_tools.toml` at your game repository root. `gft` auto-discovers it upward to the Git
root (or pass `--config <path>`):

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

[[gates.extra]]
name = "custom-audit"
command = ["{python}", "scripts/custom_audit.py", "--check"]
release_only = false
timeout = 120

[export]
default_output_dir = "artifacts/exports"
presets = { win-x64 = "Windows Desktop", linux-x64 = "Linux" }

[release]
pre_1_0 = true
tag_prefix = "v"
provider = "github"
```

## `gft` CLI Overview

- **Lifecycle & Native**: `gft doctor`, `gft bootstrap-tools`, `gft bootstrap-templates`, `gft restore`,
  `gft build`, `gft test [--category <Name>]`, `gft run-suite [<name> | --list]`, `gft import`, `gft smoke`, `gft audit`, `gft dev-probe`,
  `gft net-smoke [--steam-mock]`, `gft check [--release] [--parallel] [--fast] [--only ...] [--skip ...] [--gates-only] [--test-filter <Expr>]`,
  `gft run [--coop] [--steam-mock]`, `gft editor [--ai]`, `gft runtime-bind|runtime-status|runtime-stop|runtime-destroy`
- **Export & Release**: `gft export --preset <rid-or-name> [--pe-icon <ico>]`, `gft stamp-pe-icon --exe <exe> --ico <ico> [--dry-run]`,
  `gft export-smoke --artifact <path>`, `gft check-export-hygiene`, `gft edition-strip`, `gft snapshot`, `gft auto-tag [--dry-run]`
- **Quality & Docs Gates**: `gft check-file-size`, `gft check-localization`, `gft format-localization`,
  `gft check-l10n-hygiene`, `gft check-font-glyphs`, `gft check-ui-theme`, `gft check-ui-chrome`,
  `gft check-ui-layout`, `gft check-audio`, `gft check-docs`, `gft bake-ui-chrome`
- **AI Discovery & Editor Bridge**: `gft api search <query>`, `gft api show <TypeOrMember> [--signatures]` (shorthand: `gft api <TypeOrMember>`),
  `gft ai sync [--check] [--offline]`, `gft ai-editor {install,status,call}`

## Included Python Modules (`2.5.1`)

All Python modules under `gframework_game_tools` remain directly importable for custom project hooks:

- `config`, `cli`, `dev_cli`, `gate_cli`, `auto_tag_cli`, `ai_discovery`, `ai_query`, `ai_sync`:
  Declarative `game_tools.toml` schema (with `[check]` DAG config, `[suites.<name>]` suites, `[export].windows_pe_icon*`, and `extra_rules` hooks),
  unified `gft` CLI (`gft run-suite`, `gft check --test-filter`, `gft net-smoke --steam-mock`, `gft run --coop`, `gft stamp-pe-icon`),
  cgroup-aware 3-phase parallel orchestrator (preserves `.NET` compiler servers via `execute(..., preserve_build_servers=...)`,
  isolates disk-backed Phase 1 static gates into subprocesses with `--config`/`--root`, and exposes
  `run_check(..., test_filter=..., smoke_variants=..., smoke_engine_args=..., post_import_tasks=...)`),
  Conventional Commits GitHub auto-tagger, and offline NuGet API discovery / lockfile-offline `AGENTS.md` sync.
- `toolchain`, `development`, `runtime`, `export`, `windows_pe_icon`, `export_hygiene_gate`, `audit`, `dev_probe`, `test_runners`, `ai_editor`:
  Pinned .NET/Godot resolution, cgroup CPU budgeting, locked restores, isolated Xvfb capture, task-scoped runtime supervision,
  export version stamping/layout/Windows PE `.exe` icon stamping (`windows_pe_icon`, `--dry-run`, graceful missing `rcedit` policies),
  GDPC `.pck` forensics/Windows `.ico` & `project.godot` brand-icon hygiene (`EXP001`–`EXP004`),
  and NUnit/custom-command suite/probe/audit/net-smoke (`--steam-mock`)/dual-window co-op (`run --coop`) runners.
- `docs_gate`, `quality`, `release`, `snapshot`, `snapshot_gitea`, `snapshot_release`: Pure-stdlib `DOC001`–`DOC006` documentation hygiene gate, file-size governance, SemVer
  release/snapshot calculators, and release bundle publishing.
- `po_codec`, `localization`, `localization_ref_check`, `localization_hygiene`, `font_glyph_check`:
  Multi-domain `.po` management, static C# (including `$@"` verbatim interpolated)/JSON/scene/YAML key/arity verification, orphan `.po`, hardcoded CJK & declarative banned `.po` pattern hygiene (`L10N201`–`L10N204`), and font glyph checks.
- `png_io`, `ui_theme_gate`, `ui_chrome_gate`, `bake_ui_chrome`, `ui_layout_guards`, `audio_gate`, `audio_analysis`, `edition_strip`:
  Stdlib PNG codec, UI theme (`THEME001`–`THEME003`, `UIT001`–`UIT012`), chrome parity/pixel-craft/border-floor/mipmap (`UIB001`–`UIB011`), layout/scroll-padding/tween/collapsible-host/modal-input (`UIL001`–`UIL007`, `UIM001`–`UIM003`) gates, procedural 9-slice chrome baker, acoustic/FFT-spectral/onset-latency/variant-spectral-consistency/SHA-256-ledger/opt-in-LUFS audio gate (`AUD001`–`AUD011`),
  and JSON/`.po`/`.pck` allowlist stripping.

## Development & Legacy Vendoring

Run the full test suite locally:

```bash
python3 -m unittest discover -s tools/gframework-game-tools -p "test_*.py" -v
```

Legacy offline source vendoring via `python3 vendor.py /path/to/game/scripts --version 2.5.1` remains
available for repositories migrating from vendored copies to the standard wheel distribution.
