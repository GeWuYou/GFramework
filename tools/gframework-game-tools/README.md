# GFramework game tools

Python 3.11+, standard library only. The game owns `dev.py`, export presets, process permissions,
smoke scenarios, success markers, and pinned lockfiles. Use the standalone snapshot without a network
or source checkout at run time. From this directory, install in a clean game task branch with
`python3 vendor.py /path/to/game/scripts --version 1.2.0` and repeat with `--check` to compare the
versioned source and SHA-256 manifest. Review the diff before committing. Change shared code here
and update the version for subsequent distributions.

## Included Modules (`1.2.0`)

- `toolchain`: Pinned .NET/Godot binary & export template resolution with SHA-512 verification. Set
  `toolchain.CACHE_NAMESPACE` at the game entrypoint before resolving tools.
- `development`: Locked NuGet restore profiles, build/test commands, marker checks, and isolated Linux
  Xvfb capture (`run_isolated_capture`).
- `runtime`: Checkout-scoped native process receipt, subreaper supervision, status, and safe stop/destroy.
- `export`: Temporary PE version stamping for `export_presets.cfg` and export opening smoke runner.
- `quality`: File-size governance scanning, baseline monotonicity checks, and exemption parsing.
- `release`: Pre-1.0 / SemVer stable release tag and deterministic development snapshot version calculator.
- `snapshot`, `snapshot_gitea`, `snapshot_release`: Windows x64 bundle verification, zip packaging,
  Gitea V4 Actions Artifact upload/retention pruning, immutable tag & Gitea Release publishing, and
  shared `snapshot_cli_main`.
- `ai_editor`: Optional pinned Godot AI add-on setup, checkout-local editor settings, and verified MCP bridge.
- `audit`: Isolated Xvfb UI readability audit runner, `UiAuditManifest` v1 verification, and Markdown reporting.
- `test_runners`: NUnit `Category=` suite runner (balance-sim/fuzz) and dual-process headless networking smoke helper.
- `po_codec`: Pure-Python GNU gettext `.po` parser, canonical UTF-8 serializer, `.NET` composite format validator, and Han character detector.
- `localization`: Multi-domain `.po` catalog manifest loader, cross-file deduplication, locale/domain/placeholder parity checks, canonical `Ordinal` sorting, flat-to-split migration, and `project.godot` `locale/translations` synchronization.

Run `python3 -m unittest discover` locally to verify all modules and vendoring integrity.
