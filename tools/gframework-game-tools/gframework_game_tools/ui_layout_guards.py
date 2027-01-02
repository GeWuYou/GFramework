# Copyright (c) 2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Static Godot .tscn and C# UI layout safety guards (UIL001..UIL007, UIM001..UIM003, stdlib-only)."""
from __future__ import annotations

import argparse
from collections.abc import Callable, Iterable, Mapping, Sequence
from dataclasses import dataclass
import json
from pathlib import Path
import re
import sys

from .localization_ref_check import (
    DEFAULT_SKIP_DIR_SEGMENTS,
    _strip_cs_string_literals,
    split_call_args,
    strip_cs_comments,
)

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

_SIG_ASSIGN_RE = re.compile(r"\bvar\s+sig\s*=")
_INTERP_HOLE_RE = re.compile(r"\{([^{}]+)\}")
_ESC_TRIGGER_RE = re.compile(r'\bKey\.Escape\b|"ui_cancel"')
_DISPLAY_SWITCH_ARM_RE = re.compile(r'Key\.Escape\s*=>\s*"')
_METHOD_HEADER_RE = re.compile(
    r"\b(?:public|internal|private|protected|override|static|virtual|async|sealed)"
    r"(?:\s+(?:public|internal|private|protected|override|static|virtual|async|sealed))*\s+"
    r"[A-Za-z_][\w<>,.\[\]?]*\s+([A-Za-z_]\w*)\s*\("
)
_CONTROL_KEYWORDS = frozenset({"if", "for", "foreach", "while", "switch", "catch", "using", "lock"})
_SCROLL_CLASS_RE = re.compile(r"\bScrollContainer\b")
_MARGIN_CLASS_RE = re.compile(r"\bMarginContainer\b")
_SCROLL_INHERIT_RE = re.compile(r"\bclass\s+[A-Za-z_]\w*\s*:\s*ScrollContainer\b")
_SCROLL_DECL_RE = re.compile(
    r"(?:\bScrollContainer\??\s+([A-Za-z_]\w*)\b|\bvar\s+([A-Za-z_]\w*)\s*=\s*new\s+ScrollContainer\b)"
)
_MARGIN_DECL_RE = re.compile(
    r"(?:\bMarginContainer\??\s+([A-Za-z_]\w*)\b|\bvar\s+([A-Za-z_]\w*)\s*=\s*new\s+MarginContainer\b)"
)
_ADD_CHILD_CALL_RE = re.compile(
    r"(?:(?P<parent>(?:[A-Za-z_]\w*\.)*[A-Za-z_]\w*)\s*\.\s*)?AddChild\s*\(\s*(?P<child>(?:[A-Za-z_]\w*\.)*[A-Za-z_]\w*)\s*[,)]"
)
_MARGIN_RIGHT_RECV_CALL_RE = re.compile(
    r'\b(?P<recv>(?:[A-Za-z_]\w*\.)*[A-Za-z_]\w*)\s*\.\s*AddThemeConstantOverride\s*\(\s*"margin_right"\s*,\s*(-?\d+)\s*\)'
)
_RAW_CREATE_TWEEN_RE = re.compile(r"\bCreateTween\s*\(")
_QUALIFIED_COLLAPSIBLE_CALL_RE = re.compile(r"\bGodotUiMotion\s*\.\s*AnimateCollapsible\s*\(")
_USING_STATIC_UI_MOTION_RE = re.compile(
    r"\busing\s+static\s+(?:global::)?(?:[A-Za-z_]\w*\s*\.\s*)*GodotUiMotion\s*;"
)
_UNQUALIFIED_COLLAPSIBLE_CALL_RE = re.compile(r"\bAnimateCollapsible\s*\(")
_CALL_SITE_PREFIX_RE = re.compile(r"(?:^|[=;,({\[:?&|!+*/%-]|=>|\b(?:return|yield|await))\s*$")
_CLIP_CONTENTS_TRUE_RE = re.compile(r"\bClipContents\s*=\s*true\b")


@dataclass(frozen=True)
class UiLayoutDiagnostic:
    """Single static UI layout safety diagnostic."""

    path: str
    line: int
    code: str
    message: str


@dataclass(frozen=True)
class UiLayoutGuardConfig:
    """Configuration for UIL001..UIL006 layout and optional UIM001..UIM003 modal/input guards."""

    scene_dirs: tuple[str, ...] = ("game",)
    source_dirs: tuple[str, ...] = ("game",)
    max_custom_min_width: float = 1280.0
    max_custom_min_height: float = 720.0
    max_unwrapped_label_chars: int = 48
    skip_dir_segments: tuple[str, ...] = DEFAULT_SKIP_DIR_SEGMENTS
    check_modal_input_guards: bool = False
    modal_show_methods: tuple[str, ...] = ("ShowModalAnimated",)
    modal_signature_files: tuple[str, ...] = ()
    modal_ticking_tokens: tuple[str, ...] = ("elapsed", "Elapsed", "Seconds", "Tick", "Rtt", "Ping")
    escape_handler_excluded_prefixes: tuple[str, ...] = ()
    escape_handler_allowlist: tuple[str, ...] = ()
    escape_consumed_patterns: tuple[str, ...] = ("SetInputAsHandled", "AcceptEvent")
    # Optional additive UIL005..UIL007 guards (all disabled by default)
    min_cs_scroll_inner_right_padding: int | None = None
    forbid_raw_create_tween: bool = False
    tween_facade_files: tuple[str, ...] = ()
    forbid_raw_collapsible_clip_host: bool = False
    collapsible_host_allowlist: tuple[str, ...] = ()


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
                        sp == "." or parent == sp or parent.startswith(sp + "/")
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


def _find_enclosing_method(cleaned: str, pos: int) -> tuple[str, int, int] | None:
    candidates: list[tuple[str, int, int]] = []
    n = len(cleaned)
    for match in _METHOD_HEADER_RE.finditer(cleaned):
        name = match.group(1)
        if name in _CONTROL_KEYWORDS:
            continue
        open_paren = match.end() - 1
        # Find matching close paren
        depth = 0
        in_str = False
        i = open_paren
        close_paren = -1
        while i < n:
            ch = cleaned[i]
            if in_str:
                if ch == "\\" and i + 1 < n:
                    i += 2
                    continue
                if ch == '"':
                    in_str = False
            elif ch == '"':
                in_str = True
            elif ch == "(":
                depth += 1
            elif ch == ")":
                depth -= 1
                if depth == 0:
                    close_paren = i
                    break
            i += 1
        if close_paren == -1:
            continue
        after_paren = close_paren + 1
        while after_paren < n and cleaned[after_paren].isspace():
            after_paren += 1
        if after_paren >= n:
            continue
        if cleaned.startswith("=>", after_paren):
            semi = cleaned.find(";", after_paren + 2)
            if semi != -1 and match.start() <= pos <= semi:
                candidates.append((name, match.start(), semi))
            continue
        if cleaned[after_paren] != "{" or after_paren > pos:
            continue
        brace_depth = 0
        j = after_paren
        end_idx = n
        while j < n:
            ch = cleaned[j]
            if ch == "{":
                brace_depth += 1
            elif ch == "}":
                brace_depth -= 1
                if brace_depth == 0:
                    end_idx = j
                    break
            j += 1
        if after_paren <= pos <= end_idx:
            candidates.append((name, match.start(), end_idx))
    if not candidates:
        return None
    return max(candidates, key=lambda item: item[1])


def _scan_cs_modal_input_guards(
    rel: str,
    raw: str,
    clean: str,
    cfg: UiLayoutGuardConfig,
    diags: list[UiLayoutDiagnostic],
) -> None:
    raw_lines = raw.splitlines()

    def is_ignored(ln: int) -> bool:
        return 1 <= ln <= len(raw_lines) and IGNORE_MARKER in raw_lines[ln - 1]

    # UIM001: modal show methods require explicit non-empty category argument
    for method_name in cfg.modal_show_methods:
        call_re = re.compile(rf"\b{re.escape(method_name)}\s*\(")
        decl_re = re.compile(rf"\b(?:public|internal|private|protected)\s+(?:static\s+)?void\s+{re.escape(method_name)}\s*\(")
        for m in call_re.finditer(clean):
            ln = clean.count("\n", 0, m.start()) + 1
            if is_ignored(ln):
                continue
            line_start = clean.rfind("\n", 0, m.start()) + 1
            line_end = clean.find("\n", m.end())
            line_text = clean[line_start : len(clean) if line_end == -1 else line_end]
            if decl_re.search(line_text):
                continue
            args = split_call_args(clean, m.end())
            if args is None:
                continue
            cat_expr: str | None = None
            for arg in args:
                if re.match(r"^modalCategory\s*:", arg):
                    cat_expr = arg.split(":", 1)[1].strip()
                    break
            if cat_expr is None and len(args) >= 2:
                cat_expr = args[1].strip()
            if cat_expr is None:
                diags.append(UiLayoutDiagnostic(rel, ln, "UIM001", f"{method_name}() call is missing explicit modalCategory argument."))
            elif cat_expr in ("null", "string.Empty") or re.fullmatch(r'"\s*"', cat_expr):
                diags.append(UiLayoutDiagnostic(rel, ln, "UIM001", f"{method_name}() modalCategory must be non-empty (got {cat_expr})."))

    # UIM002: modal rebuild signature stability (forbid ticking tokens in `var sig = ...;`)
    sig_files = set(cfg.modal_signature_files)
    if (not sig_files or rel in sig_files) and cfg.modal_ticking_tokens:
        tick_re = re.compile("(" + "|".join(re.escape(t) for t in cfg.modal_ticking_tokens) + ")")
        for m in _SIG_ASSIGN_RE.finditer(clean):
            semi = clean.find(";", m.end())
            if semi == -1:
                continue
            ln = clean.count("\n", 0, m.start()) + 1
            if is_ignored(ln):
                continue
            expr = clean[m.end() : semi]
            interp_tokens = [hole.group(1) for hole in _INTERP_HOLE_RE.finditer(expr)]
            non_str = re.sub(r'\$?"(?:\\.|[^"\\])*"', "", expr)
            hit = tick_re.search(" ".join([non_str, *interp_tokens]))
            if hit:
                diags.append(
                    UiLayoutDiagnostic(
                        rel,
                        ln,
                        "UIM002",
                        f"Modal rebuild signature references ticking token '{hit.group(1)}'; update ticking labels in-place instead.",
                    )
                )

    # UIM003: ESC / ui_cancel handlers must consume input
    if not any(rel.startswith(prefix) for prefix in cfg.escape_handler_excluded_prefixes) and cfg.escape_consumed_patterns:
        consumed_re = re.compile(
            r"\b(?:" + "|".join(re.escape(p) for p in cfg.escape_consumed_patterns) + r")\s*\("
        )
        allow = set(cfg.escape_handler_allowlist)
        brace_safe_clean = _strip_cs_string_literals(clean)
        for m in _ESC_TRIGGER_RE.finditer(clean):
            ln = clean.count("\n", 0, m.start()) + 1
            if is_ignored(ln):
                continue
            line_start = clean.rfind("\n", 0, m.start()) + 1
            line_end = clean.find("\n", m.end())
            line_text = clean[line_start : len(clean) if line_end == -1 else line_end]
            if _DISPLAY_SWITCH_ARM_RE.search(line_text):
                continue
            enclosing = _find_enclosing_method(brace_safe_clean, m.start())
            if enclosing is None:
                continue
            method_name, start_idx, end_idx = enclosing
            if rel in allow or f"{rel}:{method_name}" in allow:
                continue
            body = clean[start_idx : end_idx + 1]
            if not consumed_re.search(body):
                diags.append(
                    UiLayoutDiagnostic(
                        rel,
                        ln,
                        "UIM003",
                        f"Escape/cancel handler '{method_name}' does not call any configured input-consumption API ({', '.join(cfg.escape_consumed_patterns)}).",
                    )
                )


def _scan_cs_file(
    rel: str,
    raw: str,
    diags: list[UiLayoutDiagnostic],
    cfg: UiLayoutGuardConfig | None = None,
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

    if cfg is not None and cfg.check_modal_input_guards:
        _scan_cs_modal_input_guards(rel, raw, clean, cfg, diags)

    # UIL005: C# ScrollContainer inner MarginContainer right-padding scanner (receiver-scoped)
    if cfg is not None and cfg.min_cs_scroll_inner_right_padding is not None:
        if _SCROLL_CLASS_RE.search(clean) and _MARGIN_CLASS_RE.search(clean):
            scroll_vars = {
                m.group(1) or m.group(2)
                for m in _SCROLL_DECL_RE.finditer(clean)
                if (m.group(1) or m.group(2))
            }
            margin_vars = {
                m.group(1) or m.group(2)
                for m in _MARGIN_DECL_RE.finditer(clean)
                if (m.group(1) or m.group(2))
            }
            inherits_scroll = bool(_SCROLL_INHERIT_RE.search(clean))
            inner_margin_vars: set[str] = set()
            for am in _ADD_CHILD_CALL_RE.finditer(clean):
                raw_parent, raw_child = am.group("parent"), am.group("child")
                parent_leaf = raw_parent.rsplit(".", 1)[-1] if raw_parent else None
                child_leaf = raw_child.rsplit(".", 1)[-1]
                if child_leaf not in margin_vars:
                    continue
                if parent_leaf in scroll_vars or (inherits_scroll and raw_parent in (None, "this")):
                    inner_margin_vars.add(child_leaf)
            if inner_margin_vars:
                for match in _MARGIN_RIGHT_RECV_CALL_RE.finditer(clean):
                    recv = match.group("recv").rsplit(".", 1)[-1]
                    if recv not in inner_margin_vars:
                        continue
                    pad = int(match.group(2))
                    if pad < cfg.min_cs_scroll_inner_right_padding:
                        line_no = clean.count("\n", 0, match.start()) + 1
                        if 1 <= line_no <= len(raw_lines) and IGNORE_MARKER in raw_lines[line_no - 1]:
                            continue
                        diags.append(UiLayoutDiagnostic(
                            rel,
                            line_no,
                            "UIL005",
                            f"ScrollContainer inner MarginContainer '{recv}' margin_right ({pad}px) is below minimum {cfg.min_cs_scroll_inner_right_padding}px (scrollbar clearance).",
                        ))

    # UIL006: Raw CreateTween() guard outside configured UI motion facade files (ignoring string literals)
    if cfg is not None and cfg.forbid_raw_create_tween:
        if rel not in set(cfg.tween_facade_files):
            code_no_strings = _strip_cs_string_literals(clean)
            for match in _RAW_CREATE_TWEEN_RE.finditer(code_no_strings):
                line_no = code_no_strings.count("\n", 0, match.start()) + 1
                if 1 <= line_no <= len(raw_lines) and IGNORE_MARKER in raw_lines[line_no - 1]:
                    continue
                diags.append(UiLayoutDiagnostic(
                    rel,
                    line_no,
                    "UIL006",
                    "Raw CreateTween() forbidden outside configured UI motion facade; route through pause/reduced-motion facade.",
                ))

    # UIL007: Raw GodotUiMotion.AnimateCollapsible(...) on manual ClipContents hosts guard (ignoring string literals,
    # method declarations, and unrelated receivers)
    if cfg is not None and cfg.forbid_raw_collapsible_clip_host:
        if rel not in set(cfg.collapsible_host_allowlist):
            code_no_strings = _strip_cs_string_literals(clean)
            has_clip_true = bool(_CLIP_CONTENTS_TRUE_RE.search(code_no_strings))
            suffix = " paired with manual ClipContents = true" if has_clip_true else ""
            matched_spans: list[tuple[int, int]] = []
            for match in _QUALIFIED_COLLAPSIBLE_CALL_RE.finditer(code_no_strings):
                matched_spans.append(match.span())
                line_no = code_no_strings.count("\n", 0, match.start()) + 1
                if 1 <= line_no <= len(raw_lines) and IGNORE_MARKER in raw_lines[line_no - 1]:
                    continue
                diags.append(UiLayoutDiagnostic(
                    rel,
                    line_no,
                    "UIL007",
                    f"Direct '{match.group(0).rstrip('(').strip()}'{suffix} risks stale height clipping; mount collapsible content inside GodotCollapsibleContainer or CollapsibleSectionDrawer instead.",
                ))

            if _USING_STATIC_UI_MOTION_RE.search(code_no_strings):
                for match in _UNQUALIFIED_COLLAPSIBLE_CALL_RE.finditer(code_no_strings):
                    if any(start <= match.start() < end for start, end in matched_spans):
                        continue
                    line_start = code_no_strings.rfind("\n", 0, match.start()) + 1
                    prefix = code_no_strings[line_start : match.start()]
                    if not _CALL_SITE_PREFIX_RE.search(prefix):
                        continue
                    line_no = code_no_strings.count("\n", 0, match.start()) + 1
                    if 1 <= line_no <= len(raw_lines) and IGNORE_MARKER in raw_lines[line_no - 1]:
                        continue
                    diags.append(UiLayoutDiagnostic(
                        rel,
                        line_no,
                        "UIL007",
                        f"Direct '{match.group(0).rstrip('(').strip()}'{suffix} risks stale height clipping; mount collapsible content inside GodotCollapsibleContainer or CollapsibleSectionDrawer instead.",
                    ))


def check_ui_layout_guards(
    root: Path,
    config: UiLayoutGuardConfig | None = None,
    *,
    extra_rules: Mapping[str, UiLayoutRuleFn] | Sequence[UiLayoutRuleFn] | None = None,
) -> tuple[list[UiLayoutDiagnostic], dict[str, int]]:
    """Run UIL001..UIL006 static Godot scene and C# UI layout safety guards, optional UIM001..UIM003, plus custom rules."""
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
            _scan_cs_file(rel, cs_path.read_text(encoding="utf-8", errors="replace"), diags, cfg)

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
