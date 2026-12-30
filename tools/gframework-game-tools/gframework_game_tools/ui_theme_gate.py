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

from .localization_hygiene import _collect_cs_literal_spans
from .localization_ref_check import strip_cs_comments

THEME_OVERRIDE_RE = re.compile(
    r"^(?P<key>theme_override_(?:colors|constants|fonts|font_sizes|icons|styles)/[A-Za-z0-9_]+)\s*=\s*(?P<val>.+)$"
)
VARIATION_ASSIGN_RE = re.compile(r'^theme_type_variation\s*=\s*&?"(?P<name>[^"]+)"\s*$')
TRES_VARIATION_DECL_RE = re.compile(r'^(?P<name>[A-Za-z0-9_]+)/base_type\s*=\s*&?"[^"]+"\s*$')
TRES_FONT_SIZE_RE = re.compile(r"^(?:[A-Za-z0-9_]+/)?(?:font_sizes/[A-Za-z0-9_]+|default_font_size)\s*=\s*(?P<size>\d+)\s*$")
TSCN_FONT_SIZE_RE = re.compile(r"^theme_override_font_sizes/[A-Za-z0-9_]+\s*=\s*(?P<size>\d+)\s*$")
TRES_COLOR_KEY_RE = re.compile(r"^[A-Za-z0-9_]+/colors/(?P<key>[a-zA-Z0-9_]+)\s*=")
TRES_FONT_SIZE_KEY_RE = re.compile(r"^[A-Za-z0-9_]+/font_sizes/(?P<key>[a-zA-Z0-9_]+)\s*=")
TRES_CONST_KEY_RE = re.compile(r"^[A-Za-z0-9_]+/constants/(?P<key>[a-zA-Z0-9_]+)\s*=")

_TOKEN_DECL_RE = re.compile(
    r'\b(UiColorToken|UiFontSizeToken|UiSpacingToken)\s+([A-Za-z0-9_]+)\s*=\s*new\s*\(\s*"([^"]+)"\s*\)'
)
_CS_FONT_SIZE_OV_RE = re.compile(r"\bAddThemeFontSizeOverride\s*\(")
_CS_FONT_OV_RE = re.compile(r"\bAddThemeFontOverride\s*\(")
_CS_CONST_LIT_OV_RE = re.compile(r'\bAddThemeConstantOverride\s*\(\s*"[^"]+"\s*,\s*-?\d+')
_CS_NEW_STYLEBOX_RE = re.compile(r"\bnew\s+StyleBox(?:Flat|Texture|Empty|Line)\b")
_CS_TARGET_STYLEBOX_RE = re.compile(
    r"\bStyleBox[A-Za-z0-9_]*\??\s+[A-Za-z0-9_]+\s*(?:\([^)]*\)\s*=>|(?:=|=>))\s*new\s*\("
)
_CS_COLOR_OV_NEW_RE = re.compile(r"\bAddThemeColorOverride\s*\([^;]*\bnew\s+(?:Color\s*)?\(")
_CS_COLOR_FACTORY_RE = re.compile(r"\bColor\.(?:FromHtml|Color8|FromHsv|FromRgba|FromOkHsl|FromString)\s*\(")
_CS_NEW_COLOR_RE = re.compile(r"\bnew\s+Color\s*\(")
_CS_HEX_RE = re.compile(r"#[0-9A-Fa-f]{6}(?:[0-9A-Fa-f]{2})?(?![0-9A-Fa-f])")
_CS_VARIATION_ASSIGN_RE = re.compile(r"\bThemeTypeVariation\s*=\s*([^,;}\r\n]+)")
_CS_QUOTED_IDENT_RE = re.compile(r'"([A-Za-z0-9_]+)"')
_CS_REDUCED_MOTION_FALSE_RE = re.compile(r"\breducedMotion\s*[:=]\s*false\b")
_UI_THEME_IGNORE_MARKER = "ui-theme:ignore"


@dataclass(frozen=True)
class UiThemeDiagnostic:
    """Single theme-gate diagnostic."""

    path: str
    line: int
    code: str
    message: str


@dataclass(frozen=True)
class UiThemeGateConfig:
    """Configuration for static Godot scene/theme/C# consistency validation."""

    scene_dirs: tuple[str, ...] = ("game",)
    theme_files: tuple[str, ...] = ()
    max_inline_overrides_per_scene: int = 0
    min_font_size_px: int = 12
    skip_dir_segments: tuple[str, ...] = ("/.godot/", "/addons/", "/bin/", "/obj/")
    source_dirs: tuple[str, ...] = ()
    tokens_file: str | None = None
    theme_facade_files: tuple[str, ...] = ()
    style_facade_files: tuple[str, ...] = ()
    forbid_inline_colors: bool = False
    color_allowlist: tuple[str, ...] = ()
    check_cs_variations: bool = False
    forbid_reduced_motion_false: bool = False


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
) -> tuple[set[str], dict[str, set[str]], list[UiThemeDiagnostic], int]:
    variations: set[str] = set()
    token_sets: dict[str, set[str]] = {"colors": set(), "font_sizes": set(), "constants": set()}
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
            if cm := TRES_COLOR_KEY_RE.match(stripped):
                token_sets["colors"].add(cm.group("key"))
            if fm := TRES_FONT_SIZE_KEY_RE.match(stripped):
                token_sets["font_sizes"].add(fm.group("key"))
            if km := TRES_CONST_KEY_RE.match(stripped):
                token_sets["constants"].add(km.group("key"))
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
    return variations, token_sets, diags, scanned


def _check_cs_theme_rules(
    root: Path,
    cfg: UiThemeGateConfig,
    declared_variations: set[str],
    token_sets: dict[str, set[str]],
    diags: list[UiThemeDiagnostic],
) -> int:
    has_cs_checks = bool(
        cfg.tokens_file
        or cfg.theme_facade_files
        or cfg.style_facade_files
        or cfg.forbid_inline_colors
        or cfg.check_cs_variations
        or cfg.forbid_reduced_motion_false
    )
    if not has_cs_checks:
        return 0

    if cfg.tokens_file:
        tokens_path = root / cfg.tokens_file
        if not tokens_path.is_file():
            diags.append(UiThemeDiagnostic(cfg.tokens_file, 1, "UIT001", f"Configured theme tokens file not found: '{cfg.tokens_file}'."))
        else:
            tok_text = strip_cs_comments(tokens_path.read_text(encoding="utf-8", errors="replace"))
            for m in _TOKEN_DECL_RE.finditer(tok_text):
                kind, member, key = m.group(1), m.group(2), m.group(3)
                ln = tok_text.count("\n", 0, m.start()) + 1
                if kind == "UiColorToken" and key not in token_sets["colors"]:
                    diags.append(UiThemeDiagnostic(cfg.tokens_file, ln, "UIT001", f"Color token {member} ('{key}') missing from configured .tres theme."))
                elif kind == "UiFontSizeToken" and key not in token_sets["font_sizes"]:
                    diags.append(UiThemeDiagnostic(cfg.tokens_file, ln, "UIT001", f"Font-size token {member} ('{key}') missing from configured .tres theme."))
                elif kind == "UiSpacingToken" and key not in token_sets["constants"]:
                    diags.append(UiThemeDiagnostic(cfg.tokens_file, ln, "UIT001", f"Spacing token {member} ('{key}') missing from configured .tres theme."))

    source_dirs = cfg.source_dirs or cfg.scene_dirs
    theme_facades = set(cfg.theme_facade_files)
    style_facades = set(cfg.style_facade_files)
    color_allow = set(cfg.color_allowlist) | theme_facades | style_facades
    cs_scanned = 0

    for base in source_dirs:
        base_dir = root / base
        if not base_dir.is_dir():
            continue
        for cs_path in sorted(base_dir.rglob("*.cs")):
            rel = cs_path.relative_to(root).as_posix()
            rel_slash = "/" + rel
            if any(seg in rel_slash for seg in cfg.skip_dir_segments):
                continue
            cs_scanned += 1
            raw = cs_path.read_text(encoding="utf-8", errors="replace")
            raw_lines = raw.splitlines()
            code = strip_cs_comments(raw)

            def is_ignored(ln: int) -> bool:
                return 1 <= ln <= len(raw_lines) and _UI_THEME_IGNORE_MARKER in raw_lines[ln - 1]

            if theme_facades and rel not in theme_facades:
                for m in _CS_FONT_SIZE_OV_RE.finditer(code):
                    ln = code.count("\n", 0, m.start()) + 1
                    if not is_ignored(ln):
                        diags.append(UiThemeDiagnostic(rel, ln, "UIT002", "Raw AddThemeFontSizeOverride forbidden outside configured theme facade."))
                for m in _CS_FONT_OV_RE.finditer(code):
                    ln = code.count("\n", 0, m.start()) + 1
                    if not is_ignored(ln):
                        diags.append(UiThemeDiagnostic(rel, ln, "UIT002", "Raw AddThemeFontOverride forbidden outside configured theme facade."))
                for m in _CS_CONST_LIT_OV_RE.finditer(code):
                    ln = code.count("\n", 0, m.start()) + 1
                    if not is_ignored(ln):
                        diags.append(UiThemeDiagnostic(rel, ln, "UIT002", "Literal AddThemeConstantOverride forbidden outside configured theme facade."))

            if style_facades and rel not in style_facades:
                for pat in (_CS_NEW_STYLEBOX_RE, _CS_TARGET_STYLEBOX_RE):
                    for m in pat.finditer(code):
                        ln = code.count("\n", 0, m.start()) + 1
                        if not is_ignored(ln):
                            diags.append(UiThemeDiagnostic(rel, ln, "UIT003", "Direct StyleBox instantiation forbidden outside configured style facade."))

            if cfg.forbid_inline_colors and rel not in color_allow:
                for m in _CS_COLOR_OV_NEW_RE.finditer(code):
                    ln = code.count("\n", 0, m.start()) + 1
                    if not is_ignored(ln):
                        diags.append(UiThemeDiagnostic(rel, ln, "UIT004", "Inline color construction inside AddThemeColorOverride forbidden; use theme tokens."))
                for m in _CS_COLOR_FACTORY_RE.finditer(code):
                    ln = code.count("\n", 0, m.start()) + 1
                    if not is_ignored(ln):
                        diags.append(UiThemeDiagnostic(rel, ln, "UIT004", f"Direct {m.group(0).strip()} call forbidden in UI code; use theme tokens."))
                for m in _CS_NEW_COLOR_RE.finditer(code):
                    ln = code.count("\n", 0, m.start()) + 1
                    if not is_ignored(ln):
                        diags.append(UiThemeDiagnostic(rel, ln, "UIT004", "Direct new Color(...) forbidden in UI code; use theme tokens."))
                for span_start, span_end in _collect_cs_literal_spans(code):
                    if code[span_start] == "'":
                        continue
                    lit = code[span_start:span_end]
                    for hm in _CS_HEX_RE.finditer(lit):
                        ln = code.count("\n", 0, span_start + hm.start()) + 1
                        if not is_ignored(ln):
                            diags.append(UiThemeDiagnostic(rel, ln, "UIT004", f"Hardcoded hex color '{hm.group(0)}' forbidden in UI literal; use theme tokens."))

            if cfg.check_cs_variations and declared_variations:
                for m in _CS_VARIATION_ASSIGN_RE.finditer(code):
                    rhs = m.group(1)
                    rhs_offset = m.start(1)
                    for qm in _CS_QUOTED_IDENT_RE.finditer(rhs):
                        var_name = qm.group(1)
                        if var_name not in declared_variations:
                            ln = code.count("\n", 0, rhs_offset + qm.start()) + 1
                            if not is_ignored(ln):
                                diags.append(UiThemeDiagnostic(rel, ln, "UIT005", f"ThemeTypeVariation '{var_name}' is not declared in configured .tres theme(s)."))

            if cfg.forbid_reduced_motion_false:
                for m in _CS_REDUCED_MOTION_FALSE_RE.finditer(code):
                    ln = code.count("\n", 0, m.start()) + 1
                    if not is_ignored(ln):
                        diags.append(UiThemeDiagnostic(rel, ln, "UIT006", "Hardcoded 'reducedMotion: false' forbidden; bind to accessibility settings instead."))
    return cs_scanned


def check_ui_theme_gate(
    root: Path,
    config: UiThemeGateConfig | None = None,
    *,
    extra_rules: Mapping[str, UiThemeRuleFn] | Sequence[UiThemeRuleFn] | None = None,
) -> tuple[list[UiThemeDiagnostic], dict[str, int]]:
    """Validate THEME001..THEME003, optional UIT001..UIT006 C# rules, plus custom rules."""
    cfg = config or UiThemeGateConfig()
    declared_variations, token_sets, diags, theme_count = _parse_theme_files(root, cfg)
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

    cs_scanned = _check_cs_theme_rules(root, cfg, declared_variations, token_sets, diags)

    custom_rules = _iter_custom_rules(extra_rules)
    for rule_fn in custom_rules:
        diags.extend(rule_fn(root, cfg))

    diags = sorted(set(diags), key=lambda d: (d.path, d.line, d.code, d.message))
    stats = {
        "scenesScanned": scenes_scanned,
        "themeFilesScanned": theme_count,
        "declaredVariations": len(declared_variations),
        "csFilesScanned": cs_scanned,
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
