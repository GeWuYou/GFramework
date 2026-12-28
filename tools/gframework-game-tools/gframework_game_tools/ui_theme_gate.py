# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Static Godot .tscn / .tres UI theme discipline gate (THEME001..THEME003)."""
from __future__ import annotations

import argparse
from collections.abc import Callable, Iterable, Mapping, Sequence
from dataclasses import dataclass
import json
from pathlib import Path
import re
import sys

THEME_OVERRIDE_RE = re.compile(
    r"^(?P<key>theme_override_(?:colors|constants|fonts|font_sizes|icons|styles)/[A-Za-z0-9_]+)\s*=\s*(?P<val>.+)$"
)
VARIATION_ASSIGN_RE = re.compile(r'^theme_type_variation\s*=\s*&?"(?P<name>[^"]+)"\s*$')
TRES_VARIATION_DECL_RE = re.compile(r'^(?P<name>[A-Za-z0-9_]+)/base_type\s*=\s*&?"[^"]+"\s*$')
TRES_FONT_SIZE_RE = re.compile(r"^(?:[A-Za-z0-9_]+/)?(?:font_sizes/[A-Za-z0-9_]+|default_font_size)\s*=\s*(?P<size>\d+)\s*$")
TSCN_FONT_SIZE_RE = re.compile(r"^theme_override_font_sizes/[A-Za-z0-9_]+\s*=\s*(?P<size>\d+)\s*$")


@dataclass(frozen=True)
class UiThemeDiagnostic:
    """Single theme-gate diagnostic."""

    path: str
    line: int
    code: str
    message: str


@dataclass(frozen=True)
class UiThemeGateConfig:
    """Configuration for static Godot scene/theme consistency validation."""

    scene_dirs: tuple[str, ...] = ("game",)
    theme_files: tuple[str, ...] = ()
    max_inline_overrides_per_scene: int = 0
    min_font_size_px: int = 12
    skip_dir_segments: tuple[str, ...] = ("/.godot/", "/addons/", "/bin/", "/obj/")


UiThemeRuleFn = Callable[[Path, UiThemeGateConfig], Iterable[UiThemeDiagnostic]]
_REGISTERED_RULES: dict[str, UiThemeRuleFn] = {}


def register_rule(rule_id: str, fn: UiThemeRuleFn) -> UiThemeRuleFn:
    """Register a custom UI theme rule callback under ``rule_id``."""
    if not isinstance(rule_id, str) or not rule_id.strip():
        raise ValueError("rule_id must be a non-empty string.")
    if not callable(fn):
        raise TypeError("Rule callback must be callable.")
    _REGISTERED_RULES[rule_id.strip()] = fn
    return fn


def unregister_rule(rule_id: str) -> bool:
    """Remove a previously registered UI theme rule callback."""
    return _REGISTERED_RULES.pop(rule_id.strip(), None) is not None


def get_registered_rules() -> dict[str, UiThemeRuleFn]:
    """Return a shallow copy of globally registered UI theme rule callbacks."""
    return dict(_REGISTERED_RULES)


def _iter_custom_rules(
    extra_rules: Mapping[str, UiThemeRuleFn] | Sequence[UiThemeRuleFn] | None,
) -> list[UiThemeRuleFn]:
    rules: list[UiThemeRuleFn] = [fn for _, fn in sorted(_REGISTERED_RULES.items())]
    if extra_rules is None:
        return rules
    if isinstance(extra_rules, Mapping):
        for _, fn in sorted(extra_rules.items()):
            rules.append(fn)
    else:
        rules.extend(extra_rules)
    return rules


def _parse_theme_files(
    root: Path,
    cfg: UiThemeGateConfig,
) -> tuple[set[str], list[UiThemeDiagnostic], int]:
    variations: set[str] = set()
    diags: list[UiThemeDiagnostic] = []
    scanned = 0
    for rel in cfg.theme_files:
        path = root / rel
        if not path.is_file():
            raise FileNotFoundError(f"Configured theme file does not exist: {rel}")
        scanned += 1
        for line_no, raw in enumerate(path.read_text(encoding="utf-8", errors="replace").splitlines(), start=1):
            stripped = raw.strip()
            var_match = TRES_VARIATION_DECL_RE.match(stripped)
            if var_match:
                variations.add(var_match.group("name"))
            size_match = TRES_FONT_SIZE_RE.match(stripped)
            if size_match:
                px = int(size_match.group("size"))
                if px < cfg.min_font_size_px:
                    diags.append(UiThemeDiagnostic(
                        rel,
                        line_no,
                        "THEME003",
                        f"Theme font size {px}px is below configured minimum {cfg.min_font_size_px}px.",
                    ))
    return variations, diags, scanned


def check_ui_theme_gate(
    root: Path,
    config: UiThemeGateConfig | None = None,
    *,
    extra_rules: Mapping[str, UiThemeRuleFn] | Sequence[UiThemeRuleFn] | None = None,
) -> tuple[list[UiThemeDiagnostic], dict[str, int]]:
    """Validate THEME001..THEME003 plus any registered or per-call custom rules."""
    cfg = config or UiThemeGateConfig()
    declared_variations, diags, theme_count = _parse_theme_files(root, cfg)
    has_theme_registry = theme_count > 0
    scenes_scanned = 0

    for base in cfg.scene_dirs:
        base_dir = root / base
        if not base_dir.is_dir():
            continue
        for scene_path in sorted(base_dir.rglob("*.tscn")):
            rel_slash = "/" + scene_path.relative_to(root).as_posix()
            if any(seg in rel_slash for seg in cfg.skip_dir_segments):
                continue
            scenes_scanned += 1
            rel = scene_path.relative_to(root).as_posix()
            overrides: list[tuple[int, str]] = []
            for line_no, raw in enumerate(scene_path.read_text(encoding="utf-8", errors="replace").splitlines(), start=1):
                stripped = raw.strip()
                ov_match = THEME_OVERRIDE_RE.match(stripped)
                if ov_match:
                    overrides.append((line_no, ov_match.group("key")))
                size_match = TSCN_FONT_SIZE_RE.match(stripped)
                if size_match:
                    px = int(size_match.group("size"))
                    if px < cfg.min_font_size_px:
                        diags.append(UiThemeDiagnostic(
                            rel,
                            line_no,
                            "THEME003",
                            f"Inline font size {px}px is below configured minimum {cfg.min_font_size_px}px.",
                        ))
                if has_theme_registry:
                    var_match = VARIATION_ASSIGN_RE.match(stripped)
                    if var_match:
                        name = var_match.group("name")
                        if name not in declared_variations:
                            diags.append(UiThemeDiagnostic(
                                rel,
                                line_no,
                                "THEME002",
                                f"Unknown theme_type_variation '{name}' not declared in configured theme resource(s).",
                            ))
            if cfg.max_inline_overrides_per_scene >= 0 and len(overrides) > cfg.max_inline_overrides_per_scene:
                first_line, first_key = overrides[0]
                diags.append(UiThemeDiagnostic(
                    rel,
                    first_line,
                    "THEME001",
                    f"Scene has {len(overrides)} inline theme_override_* entries (limit {cfg.max_inline_overrides_per_scene}, first: {first_key}); prefer shared theme tokens/variations.",
                ))

    custom_rules = _iter_custom_rules(extra_rules)
    for rule_fn in custom_rules:
        diags.extend(rule_fn(root, cfg))

    diags = sorted(set(diags), key=lambda d: (d.path, d.line, d.code, d.message))
    stats = {
        "scenesScanned": scenes_scanned,
        "themeFilesScanned": theme_count,
        "declaredVariations": len(declared_variations),
        "customRulesExecuted": len(custom_rules),
    }
    return diags, stats


def cli_main(argv: list[str] | None = None) -> int:
    """CLI entrypoint for Godot UI theme discipline checks."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path.cwd(), help="Repository root directory.")
    parser.add_argument("--scene-dir", action="append", dest="scene_dirs", default=None, help="Scene directory to scan (repeatable).")
    parser.add_argument("--theme", action="append", dest="theme_files", default=None, help="Theme .tres file path relative to root (repeatable).")
    parser.add_argument("--max-inline-overrides", type=int, default=0, help="Max allowed inline theme_override_* entries per .tscn (-1 to disable).")
    parser.add_argument("--min-font-size", type=int, default=12, help="Minimum allowed font size in px.")
    parser.add_argument("--json", action="store_true", help="Emit JSON output.")
    args = parser.parse_args(argv)

    cfg = UiThemeGateConfig(
        scene_dirs=tuple(args.scene_dirs) if args.scene_dirs else ("game",),
        theme_files=tuple(args.theme_files) if args.theme_files else (),
        max_inline_overrides_per_scene=args.max_inline_overrides,
        min_font_size_px=args.min_font_size,
    )
    try:
        diags, stats = check_ui_theme_gate(args.root.resolve(), cfg)
    except (FileNotFoundError, OSError) as exc:
        if args.json:
            print(json.dumps({"verdict": "fail", "error": str(exc), "stats": {}, "diagnostics": []}, indent=2, ensure_ascii=False))
        else:
            print(f"UiThemeGate error: {exc}", file=sys.stderr)
        return 1
    if args.json:
        payload = {
            "verdict": "pass" if not diags else "fail",
            "stats": stats,
            "diagnostics": [
                {"path": d.path, "line": d.line, "code": d.code, "message": d.message}
                for d in diags
            ],
        }
        print(json.dumps(payload, indent=2, ensure_ascii=False))
    else:
        for d in diags:
            print(f"{d.path}:{d.line}:1: {d.code} {d.message}", file=sys.stderr)
        print(f"UiThemeGate: {stats['scenesScanned']} scenes, {stats['themeFilesScanned']} theme(s), {len(diags)} violation(s).")
    return 0 if not diags else 1
