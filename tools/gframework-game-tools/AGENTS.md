# AGENTS.md — `tools/gframework-game-tools/`

Scoped rules for the standalone Python `3.11+` CLI toolkit (`gft`) and reusable quality-gate library (`gframework_game_tools/*`). Read root [AGENTS.md](../../AGENTS.md) and [README.md](README.md).

## Runtime & Packaging Contracts

- **Stdlib-only core (`dependencies = []`)**: Keep `gframework_game_tools` free of mandatory third-party dependencies (`pyproject.toml`). Optional imaging helpers (`[imaging]` / Pillow) must load lazily and degrade cleanly when absent.
- **Cross-platform hygiene**: Support Linux, WSL, Windows, and macOS. Use `pathlib.Path`, explicit UTF-8 I/O, and argument-list `subprocess` calls (never `shell=True`); keep paths repo-relative in diagnostics.
- **Strict TOML schema parity**: Whenever adding or changing config keys in any gate dataclass (such as `DocsGateConfig`), update `gframework_game_tools/config_models.py`, `gframework_game_tools/config.py` (`_reject_unknown_keys`), `gframework_game_tools/gate_cli.py`, and unit tests together.
- **CLI & vendoring compatibility**: Preserve existing `gft` subcommands, `--json` diagnostic contracts (`DOC*`, `UIB*`, `UIT*`, `UIL*`, `UIM*`, `L10N*`, `EXP*`, `AUD*`), and `vendor.py` compatibility for offline consumers.

## Version SSoT & Release Boundary

- **Independent release cadence**: Tooling wheels release independently of NuGet framework tags; keep framework-neutral behavior with zero game-specific hardcoding.
- **Version synchronization**: Whenever bumping `version` in `tools/gframework-game-tools/pyproject.toml`, update `tools/gframework-game-tools/README.md`, root `README.md`, `README.zh-CN.md`, and `docs/.vitepress/theme/DocsHome.vue` in the same change (`scripts/validate-repo-docs.py` enforces parity).

## Verification

```bash
python3 -m unittest discover -s tools/gframework-game-tools -p 'test_*.py' -v
python3 scripts/license-header.py --check
```
