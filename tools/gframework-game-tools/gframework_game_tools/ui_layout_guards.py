# Copyright (c) 2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Static Godot .tscn and C# UI layout safety guards (UIL001..UIL004, stdlib-only)."""
from __future__ import annotations

import argparse
from collections.abc import Callable, Iterable, Mapping, Sequence
from dataclasses import dataclass
import json
from pathlib import Path
import re
import sys

from .localization_ref_check import DEFAULT_SKIP_DIR_SEGMENTS, strip_cs_comments

NODE_HEADER_RE = re.compile(
    r'^\[node\s+name="(?P<name>[^"]+)"(?:\s+type="(?P<type>[^"]+)")?(?:\s+parent="(?P<parent>[^"]+)")?'
)
MIN_SIZE_RE = re.compile(
    r"^custom_minimum_size\s*=\s*Vector2\(\s*(?P<w>-?\d+(?:\.\d+)?)\s*,\s*(?P<h>-?\d+(?:\.\d+)?)\s*\)\s*$"
)
AUTOWRAP_RE = re.compile(r"^autowrap_mode\s*=\s*(?P<mode>\d+)\s*$")
TEXT_PROP_RE = re.compile(r'^text\s*=\s*"(?P<text>(?:[^"\\]|\\.)*)"\s*$')
CLIP_TEXT_RE = re.compile(r"^clip_text\s*=\s*(?P<val>true|false)\s*$")
ZERO_HEIGHT_SIZE_RE = re.compile(r"\.Size\s*=\s*new\s+Vector2\s*\([^,\n]+,\s*0(?:f|F|\.0f?)?\s*\)")
EMPTY_TEXT_THRASH_RE = re.compile(r'\.Text\s*=\s*(?:""|string\.Empty)\s*;\s*(?:[^\n]*\.Text\s*=)')
IGNORE_MARKER = "ui-layout:ignore"


@dataclass(frozen=True)
class UiLayoutDiagnostic:
    """Single static UI layout safety diagnostic."""

    path: str
    line: int
    code: str
    message: str


@dataclass(frozen=True)
class UiLayoutGuardConfig:
    """Configuration for UIL001..UIL004 Godot layout safety checks."""

    scene_dirs: tuple[str, ...] = ("game",)
    source_dirs: tuple[str, ...] = ("game",)
    max_custom_min_width: float = 1280.0
    max_custom_min_height: float = 720.0
    max_unwrapped_label_chars: int = 48
    skip_dir_segments: tuple[str, ...] = DEFAULT_SKIP_DIR_SEGMENTS


UiLayoutRuleFn = Callable[[Path, UiLayoutGuardConfig], Iterable[UiLayoutDiagnostic]]
_REGISTERED_RULES: dict[str, UiLayoutRuleFn] = {}


def register_rule(rule_id: str, fn: UiLayoutRuleFn) -> UiLayoutRuleFn:
    """Register a custom UI layout guard rule under ``rule_id``."""
    if not isinstance(rule_id, str) or not rule_id.strip():
        raise ValueError("rule_id must be a non-empty string.")
    if not callable(fn):
        raise TypeError("Rule callback must be callable.")
    _REGISTERED_RULES[rule_id.strip()] = fn
    return fn


def unregister_rule(rule_id: str) -> bool:
    """Unregister a previously registered UI layout guard rule."""
    return _REGISTERED_RULES.pop(rule_id.strip(), None) is not None


def get_registered_rules() -> dict[str, UiLayoutRuleFn]:
    """Return a copy of all globally registered UI layout guard rules."""
    return dict(_REGISTERED_RULES)


def _iter_custom_rules(
    extra_rules: Mapping[str, UiLayoutRuleFn] | Sequence[UiLayoutRuleFn] | None,
) -> list[UiLayoutRuleFn]:
    rules: list[UiLayoutRuleFn] = [fn for _, fn in sorted(_REGISTERED_RULES.items())]
    if extra_rules is None:
        return rules
    if isinstance(extra_rules, Mapping):
        for _, fn in sorted(extra_rules.items()):
            rules.append(fn)
    else:
        rules.extend(extra_rules)
    return rules


def _resolve_node_path(parent: str | None, name: str) -> str:
    if parent is None:
        return "."
    if parent == ".":
        return name
    return f"{parent}/{name}"


def _scan_tscn_file(
    rel: str,
    text: str,
    cfg: UiLayoutGuardConfig,
    diags: list[UiLayoutDiagnostic],
) -> None:
    scroll_paths: set[str] = set()
    current_node: tuple[int, str, str | None, str] | None = None
    node_text: str | None = None
    node_autowrap: int | None = None
    node_clip_text: bool = False

    def flush_node() -> None:
        nonlocal current_node, node_text, node_autowrap, node_clip_text
        if current_node is None:
            return
        line_no, node_name, node_type, _ = current_node
        if (
            node_type == "Label"
            and node_text is not None
            and len(node_text) > cfg.max_unwrapped_label_chars
            and (node_autowrap is None or node_autowrap == 0)
            and not node_clip_text
        ):
            diags.append(UiLayoutDiagnostic(
                rel,
                line_no,
                "UIL002",
                f"Label '{node_name}' has {len(node_text)} chars (> {cfg.max_unwrapped_label_chars}) without autowrap_mode or clip_text.",
            ))
        current_node = None
        node_text = None
        node_autowrap = None
        node_clip_text = False

    for line_no, raw in enumerate(text.splitlines(), start=1):
        stripped = raw.strip()
        if stripped.startswith("["):
            flush_node()
            nm = NODE_HEADER_RE.match(stripped)
            if nm:
                name = nm.group("name")
                ntype = nm.group("type")
                parent = nm.group("parent")
                full_path = _resolve_node_path(parent, name)
                current_node = (line_no, name, ntype, full_path)
                if ntype == "ScrollContainer":
                    if parent is not None and any(
                        parent == sp or parent.startswith(sp + "/") or (sp == "." and parent == ".")
                        for sp in scroll_paths
                    ):
                        diags.append(UiLayoutDiagnostic(
                            rel,
                            line_no,
                            "UIL004",
                            f"Nested ScrollContainer '{name}' under ScrollContainer ancestor '{parent}' can trap wheel/focus scrolling.",
                        ))
                    scroll_paths.add(full_path)
            continue

        if current_node is None:
            continue

        ms = MIN_SIZE_RE.match(stripped)
        if ms:
            w = float(ms.group("w"))
            h = float(ms.group("h"))
            if w < 0.0 or h < 0.0 or w > cfg.max_custom_min_width or h > cfg.max_custom_min_height:
                diags.append(UiLayoutDiagnostic(
                    rel,
                    line_no,
                    "UIL001",
                    f"Control '{current_node[1]}' custom_minimum_size ({w:g}x{h:g}) exceeds safe viewport bounds (0..{cfg.max_custom_min_width:g}x{cfg.max_custom_min_height:g}).",
                ))
            continue

        aw = AUTOWRAP_RE.match(stripped)
        if aw:
            node_autowrap = int(aw.group("mode"))
            continue

        ct = CLIP_TEXT_RE.match(stripped)
        if ct:
            node_clip_text = ct.group("val") == "true"
            continue

        tm = TEXT_PROP_RE.match(stripped)
        if tm:
            node_text = tm.group("text")

    flush_node()


def _scan_cs_file(
    rel: str,
    raw: str,
    diags: list[UiLayoutDiagnostic],
) -> None:
    raw_lines = raw.splitlines()
    clean = strip_cs_comments(raw)
    for match in ZERO_HEIGHT_SIZE_RE.finditer(clean):
        line_no = clean.count("\n", 0, match.start()) + 1
        if 1 <= line_no <= len(raw_lines) and IGNORE_MARKER in raw_lines[line_no - 1]:
            continue
        diags.append(UiLayoutDiagnostic(
            rel,
            line_no,
            "UIL003",
            "Setting Control.Size = new Vector2(w, 0) causes Frame-0 Y collapse/thrash; update CustomMinimumSize and call UpdateMinimumSize() instead.",
        ))

    for match in EMPTY_TEXT_THRASH_RE.finditer(clean):
        line_no = clean.count("\n", 0, match.start()) + 1
        if 1 <= line_no <= len(raw_lines) and IGNORE_MARKER in raw_lines[line_no - 1]:
            continue
        diags.append(UiLayoutDiagnostic(
            rel,
            line_no,
            "UIL003",
            "Clearing and immediately reassigning Label.Text forces redundant layout/shaping thrash.",
        ))


def check_ui_layout_guards(
    root: Path,
    config: UiLayoutGuardConfig | None = None,
    *,
    extra_rules: Mapping[str, UiLayoutRuleFn] | Sequence[UiLayoutRuleFn] | None = None,
) -> tuple[list[UiLayoutDiagnostic], dict[str, int]]:
    """Run UIL001..UIL004 static Godot scene and C# UI layout safety guards plus custom rules."""
    cfg = config or UiLayoutGuardConfig()
    diags: list[UiLayoutDiagnostic] = []
    scenes_scanned = 0
    cs_scanned = 0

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
            _scan_tscn_file(rel, scene_path.read_text(encoding="utf-8", errors="replace"), cfg, diags)

    for base in cfg.source_dirs:
        base_dir = root / base
        if not base_dir.is_dir():
            continue
        for cs_path in sorted(base_dir.rglob("*.cs")):
            rel_slash = "/" + cs_path.relative_to(root).as_posix()
            if any(seg in rel_slash for seg in cfg.skip_dir_segments):
                continue
            cs_scanned += 1
            rel = cs_path.relative_to(root).as_posix()
            _scan_cs_file(rel, cs_path.read_text(encoding="utf-8", errors="replace"), diags)

    custom_rules = _iter_custom_rules(extra_rules)
    for rule_fn in custom_rules:
        diags.extend(rule_fn(root, cfg))

    diags = sorted(set(diags), key=lambda d: (d.path, d.line, d.code, d.message))
    stats = {
        "scenesScanned": scenes_scanned,
        "csFilesScanned": cs_scanned,
        "customRulesExecuted": len(custom_rules),
    }
    return diags, stats


def cli_main(argv: list[str] | None = None) -> int:
    """CLI entrypoint for static Godot UI layout safety guards."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path.cwd(), help="Repository root directory.")
    parser.add_argument("--scene-dir", action="append", dest="scene_dirs", default=None, help="Scene directory to scan.")
    parser.add_argument("--source-dir", action="append", dest="source_dirs", default=None, help="C# source directory to scan.")
    parser.add_argument("--max-min-width", type=float, default=1280.0, help="Max allowed custom_minimum_size width.")
    parser.add_argument("--max-min-height", type=float, default=720.0, help="Max allowed custom_minimum_size height.")
    parser.add_argument("--max-unwrapped-chars", type=int, default=48, help="Max label text length without wrap/clip.")
    parser.add_argument("--json", action="store_true", help="Emit JSON output.")
    args = parser.parse_args(argv)

    cfg = UiLayoutGuardConfig(
        scene_dirs=tuple(args.scene_dirs) if args.scene_dirs else ("game",),
        source_dirs=tuple(args.source_dirs) if args.source_dirs else ("game",),
        max_custom_min_width=args.max_min_width,
        max_custom_min_height=args.max_min_height,
        max_unwrapped_label_chars=args.max_unwrapped_chars,
    )
    diags, stats = check_ui_layout_guards(args.root.resolve(), cfg)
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
        print(f"UiLayoutGuards: {stats['scenesScanned']} scenes, {stats['csFilesScanned']} C# files, {len(diags)} violation(s).")
    return 0 if not diags else 1
