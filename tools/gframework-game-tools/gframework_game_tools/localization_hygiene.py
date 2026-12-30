# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Static localization hygiene gate for hardcoded C# UI text literals and .po formatting drift."""
from __future__ import annotations

import argparse
from bisect import bisect_right
from collections.abc import Callable, Iterable, Mapping, Sequence
from dataclasses import dataclass
import json
from pathlib import Path
import re
import sys

from .localization import LocalizationConfigError, LocalizationManifest, load_manifest
from .localization_ref_check import (
    ANY_PREFIXED_LITERAL_RE,
    DEFAULT_SKIP_DIR_SEGMENTS,
    HOLE_RE,
    INTERP_KEY_RE,
    SINGLE_QUOTED_PREFIXED_LITERAL_RE,
    TYPED_REF_RE,
    YAML_UNQUOTED_KEY_RE,
    _strip_cs_string_literals,
    build_typed_localization_map,
    strip_cs_comments,
)
from .po_codec import LocalizationDiagnostic, parse_po_file
from .toolchain import ToolError

UI_TEXT_ASSIGN_HEAD_RE = re.compile(
    r"(?:(?:\.)|(?:[{,]\s*))(?P<prop>Text|TooltipText|Title|PlaceholderText|DialogText)\s*=\s*(?!=)"
)
HAN_RE = re.compile(r"[\u3400-\u4DBF\u4E00-\u9FFF\uF900-\uFAFF]")
ALPHA_WORD_RE = re.compile(r"[A-Za-z]{2,}")
IGNORE_MARKER = "l10n-hygiene:ignore"
_BRIDGE_MATCH_BEFORE_RE = re.compile(
    r"(?:\[\s*$|\bContains\s*\(\s*$|\bEndsWith\s*\(\s*$|\bStartsWith\s*\(\s*$|"
    r"==\s*$|!=\s*$|\bor\s+$|\bcase\s+$|\bsuffix\s*=\s*$)"
)
_BRIDGE_MATCH_AFTER_RE = re.compile(r"^\s*(?:\]\s*=|\s*=>|\s*\bor\b)")


@dataclass(frozen=True)
class BannedPatternRule:
    """Declarative regex rule banning stale or disallowed copy patterns inside .po translations."""

    name: str
    pattern: str
    locales: tuple[str, ...] = ()
    domains: tuple[str, ...] = ()
    ignore_case: bool = False
    message: str = ""


@dataclass(frozen=True)
class LocalizationHygieneConfig:
    """Configuration for C# UI hardcoded text, .po hygiene, orphan key, CJK literal, and banned-pattern checks."""

    source_dirs: tuple[str, ...] = ("game",)
    skip_dir_segments: tuple[str, ...] = DEFAULT_SKIP_DIR_SEGMENTS
    allow_key_prefixes: tuple[str, ...] = ("l10n.", "ui.", "common.", "settings.")
    check_ascii_words: bool = True
    check_po_whitespace_parity: bool = True
    check_orphan_po_keys: bool = False
    dynamic_key_patterns: tuple[str, ...] = ()
    check_hardcoded_cjk: bool = False
    allowed_cjk_literals: tuple[str, ...] = ()
    excluded_cjk_prefixes: tuple[str, ...] = ()
    cjk_bridge_files: tuple[str, ...] = ()
    scan_scene_and_yaml_for_orphans: bool = True
    banned_patterns: tuple[BannedPatternRule, ...] = ()


LocalizationHygieneRuleFn = Callable[
    [Path, Path | None, LocalizationHygieneConfig],
    Iterable[LocalizationDiagnostic],
]
_REGISTERED_RULES: dict[str, LocalizationHygieneRuleFn] = {}


def register_rule(rule_id: str, fn: LocalizationHygieneRuleFn) -> LocalizationHygieneRuleFn:
    """Register a custom localization hygiene rule callback under ``rule_id``."""
    if not isinstance(rule_id, str) or not rule_id.strip():
        raise ValueError("rule_id must be a non-empty string.")
    if not callable(fn):
        raise TypeError("Rule callback must be callable.")
    _REGISTERED_RULES[rule_id.strip()] = fn
    return fn


def unregister_rule(rule_id: str) -> bool:
    """Remove a previously registered localization hygiene rule callback."""
    return _REGISTERED_RULES.pop(rule_id.strip(), None) is not None


def get_registered_rules() -> dict[str, LocalizationHygieneRuleFn]:
    """Return a shallow copy of globally registered localization hygiene rule callbacks."""
    return dict(_REGISTERED_RULES)


def _iter_custom_rules(
    extra_rules: Mapping[str, LocalizationHygieneRuleFn] | Sequence[LocalizationHygieneRuleFn] | None,
) -> list[LocalizationHygieneRuleFn]:
    rules: list[LocalizationHygieneRuleFn] = [fn for _, fn in sorted(_REGISTERED_RULES.items())]
    if extra_rules is None:
        return rules
    if isinstance(extra_rules, Mapping):
        for _, fn in sorted(extra_rules.items()):
            rules.append(fn)
    else:
        rules.extend(extra_rules)
    return rules


def _is_ignored_literal(value: str, prefixes: tuple[str, ...]) -> bool:
    stripped = value.strip()
    if not stripped:
        return True
    if any(stripped.startswith(p) for p in prefixes):
        return True
    # Pure punctuation, numbers, version strings, or symbols (e.g. "0/10", "v1.0", "100%", "+5")
    if not HAN_RE.search(stripped) and not ALPHA_WORD_RE.search(stripped):
        return True
    return False


def _line_of(text: str, offset: int) -> int:
    return text.count("\n", 0, offset) + 1


def _parse_cs_string_literal(text: str, pos: int) -> tuple[str, int] | None:
    """Parse a C# regular, verbatim, or interpolated string literal starting at ``pos``.

    For interpolated strings, ``{...}`` expression holes are replaced by a space so only static
    display text is returned for hygiene inspection.
    """
    n = len(text)
    if pos >= n:
        return None
    verbatim = False
    interpolated = False
    if text.startswith('$@"', pos) or text.startswith('@$"', pos):
        verbatim = True
        interpolated = True
        i = pos + 3
    elif text.startswith('@"', pos):
        verbatim = True
        i = pos + 2
    elif text.startswith('$"', pos):
        interpolated = True
        i = pos + 2
    elif text[pos] == '"':
        i = pos + 1
    else:
        return None

    buf: list[str] = []
    while i < n:
        ch = text[i]
        if interpolated and ch == "{":
            if i + 1 < n and text[i + 1] == "{":
                buf.append("{")
                i += 2
                continue
            depth = 1
            i += 1
            while i < n and depth > 0:
                hc = text[i]
                if hc == '"':
                    i += 1
                    while i < n:
                        if text[i] == "\\" and i + 1 < n:
                            i += 2
                            continue
                        if text[i] == '"':
                            i += 1
                            break
                        i += 1
                    continue
                if hc == "'":
                    i += 1
                    while i < n and text[i] != "\n":
                        if text[i] == "\\" and i + 1 < n:
                            i += 2
                            continue
                        if text[i] == "'":
                            i += 1
                            break
                        i += 1
                    continue
                if hc == "{":
                    depth += 1
                elif hc == "}":
                    depth -= 1
                i += 1
            buf.append(" ")
            continue
        if interpolated and ch == "}" and i + 1 < n and text[i + 1] == "}":
            buf.append("}")
            i += 2
            continue
        if verbatim:
            if ch == '"':
                if i + 1 < n and text[i + 1] == '"':
                    buf.append('"')
                    i += 2
                    continue
                return "".join(buf), i + 1
            buf.append(ch)
            i += 1
        else:
            if ch == "\\" and i + 1 < n:
                buf.append(ch)
                buf.append(text[i + 1])
                i += 2
                continue
            if ch == '"':
                return "".join(buf), i + 1
            if ch in ("\r", "\n"):
                return None
            buf.append(ch)
            i += 1
    return None


def _collect_cs_literal_spans(text: str) -> list[tuple[int, int]]:
    """Return sorted ``(start, end)`` spans of C# string and char literals in comment-stripped code."""
    spans: list[tuple[int, int]] = []
    i, n = 0, len(text)
    while i < n:
        ch = text[i]
        if ch in ("$", '"'):
            j = i
            while j < n and text[j] == "$":
                j += 1
            if j + 2 < n and text[j:j + 3] == '"""':
                q_start = j
                while j < n and text[j] == '"':
                    j += 1
                q_count = j - q_start
                close_seq = '"' * q_count
                end_idx = text.find(close_seq, j)
                end = end_idx + q_count if end_idx != -1 else n
                spans.append((i, end))
                i = end
                continue
        if text.startswith('$@"', i) or text.startswith('@$"', i):
            start = i
            i += 3
            while i < n:
                if text[i] == '"':
                    if i + 1 < n and text[i + 1] == '"':
                        i += 2
                        continue
                    i += 1
                    break
                i += 1
            spans.append((start, i))
            continue
        if text.startswith('@"', i):
            start = i
            i += 2
            while i < n:
                if text[i] == '"':
                    if i + 1 < n and text[i + 1] == '"':
                        i += 2
                        continue
                    i += 1
                    break
                i += 1
            spans.append((start, i))
            continue
        if text.startswith('$"', i) or ch == '"':
            start = i
            interpolated = text.startswith('$"', i)
            i += 2 if interpolated else 1
            while i < n:
                c = text[i]
                if interpolated and c == "{":
                    if i + 1 < n and text[i + 1] == "{":
                        i += 2
                        continue
                    depth = 1
                    i += 1
                    while i < n and depth > 0:
                        hc = text[i]
                        if hc == '"':
                            i += 1
                            while i < n:
                                if text[i] == "\\" and i + 1 < n:
                                    i += 2
                                    continue
                                if text[i] == '"':
                                    i += 1
                                    break
                                i += 1
                            continue
                        if hc == "'":
                            i += 1
                            while i < n and text[i] != "\n":
                                if text[i] == "\\" and i + 1 < n:
                                    i += 2
                                    continue
                                if text[i] == "'":
                                    i += 1
                                    break
                                i += 1
                            continue
                        if hc == "{":
                            depth += 1
                        elif hc == "}":
                            depth -= 1
                        i += 1
                    continue
                if c == "\\" and i + 1 < n:
                    i += 2
                    continue
                if c == '"':
                    i += 1
                    break
                if c == "\n":
                    break
                i += 1
            spans.append((start, i))
            continue
        if ch == "'":
            start = i
            i += 1
            while i < n and text[i] != "\n":
                if text[i] == "\\" and i + 1 < n:
                    i += 2
                    continue
                if text[i] == "'":
                    i += 1
                    break
                i += 1
            spans.append((start, i))
            continue
        i += 1
    return spans


def _is_inside_spans(offset: int, starts: list[int], spans: list[tuple[int, int]]) -> bool:
    idx = bisect_right(starts, offset) - 1
    return idx >= 0 and spans[idx][0] <= offset < spans[idx][1]


def _check_cs_ui_literals(
    root: Path,
    cfg: LocalizationHygieneConfig,
    diags: list[LocalizationDiagnostic],
) -> int:
    scanned = 0
    for base in cfg.source_dirs:
        base_dir = root / base
        if not base_dir.is_dir():
            continue
        for cs_path in sorted(base_dir.rglob("*.cs")):
            rel_slash = "/" + cs_path.relative_to(root).as_posix()
            if any(seg in rel_slash for seg in cfg.skip_dir_segments):
                continue
            scanned += 1
            raw = cs_path.read_text(encoding="utf-8")
            raw_lines = raw.splitlines()
            clean = strip_cs_comments(raw)
            literal_spans = _collect_cs_literal_spans(clean)
            literal_starts = [s for s, _ in literal_spans]
            rel = cs_path.relative_to(root).as_posix()
            for match in UI_TEXT_ASSIGN_HEAD_RE.finditer(clean):
                if _is_inside_spans(match.start("prop"), literal_starts, literal_spans):
                    continue
                parsed = _parse_cs_string_literal(clean, match.end())
                if parsed is None:
                    continue
                val, _ = parsed
                line = _line_of(clean, match.start("prop"))
                if 1 <= line <= len(raw_lines) and IGNORE_MARKER in raw_lines[line - 1]:
                    continue
                if _is_ignored_literal(val, cfg.allow_key_prefixes):
                    continue
                has_han = bool(HAN_RE.search(val))
                if not has_han and not cfg.check_ascii_words:
                    continue
                prop = match.group("prop")
                diags.append(LocalizationDiagnostic(
                    rel,
                    line,
                    1,
                    "L10N201",
                    f"Hardcoded UI display text assigned to {prop} = \"{val.strip()}\"; use a localization key instead.",
                ))
    return scanned


def _check_po_hygiene(
    root: Path,
    manifest_path: Path | None,
    diags: list[LocalizationDiagnostic],
) -> int:
    if manifest_path is None:
        return 0
    manifest = load_manifest(manifest_path)
    by_locale: dict[str, dict[str, tuple[str, int, str]]] = {}
    checked = 0
    for loc in manifest.locales:
        locale_dir = root / manifest.localization_dir / loc.code
        entries: dict[str, tuple[str, int, str]] = {}
        if locale_dir.is_dir():
            for po_path in sorted(locale_dir.glob("*.po"), key=lambda p: p.name):
                rel = po_path.relative_to(root).as_posix()
                parsed = parse_po_file(po_path, rel, loc.code)
                for entry in parsed.entries:
                    entries[entry.key] = (rel, entry.line, entry.value)
                    checked += 1
        by_locale[loc.code] = entries

    default_entries = by_locale.get(manifest.default_locale, {})
    for loc_code, entries in sorted(by_locale.items()):
        if loc_code == manifest.default_locale:
            continue
        for key, (rel, line, val) in sorted(entries.items()):
            ref = default_entries.get(key)
            if ref is None:
                continue
            ref_val = ref[2]
            if not ref_val or not val:
                continue
            ref_lead = ref_val[0].isspace()
            val_lead = val[0].isspace()
            ref_trail = ref_val[-1].isspace()
            val_trail = val[-1].isspace()
            if ref_lead != val_lead or ref_trail != val_trail:
                diags.append(LocalizationDiagnostic(
                    rel,
                    line,
                    1,
                    "L10N202",
                    f"Leading/trailing whitespace mismatch for '{key}' ({loc_code} vs {manifest.default_locale}).",
                ))
    return checked


def _compile_interp_pattern(template: str) -> re.Pattern[str]:
    parts = HOLE_RE.split(template)
    regex_parts = [re.escape(parts[0])]
    for idx in range(1, len(parts), 2):
        regex_parts.append(r"([^.]+)")
        regex_parts.append(re.escape(parts[idx + 1]))
    return re.compile("^" + "".join(regex_parts) + "$")


def _find_debug_console_ranges(clean: str) -> list[tuple[int, int]]:
    spans: list[tuple[int, int]] = []
    for match in re.finditer(r"\bnew\s+GodotDebugConsoleLabels\s*\{", clean):
        depth = 1
        i = match.end()
        n = len(clean)
        while i < n and depth > 0:
            ch = clean[i]
            if ch == "{":
                depth += 1
            elif ch == "}":
                depth -= 1
            i += 1
        spans.append((match.start(), i))
    return spans


def check_orphan_po_keys(
    root: Path,
    manifest: LocalizationManifest,
    config: LocalizationHygieneConfig,
) -> tuple[list[LocalizationDiagnostic], dict[str, int]]:
    """Emit L10N201 for default-locale .po keys not referenced by C#, LocalizationKeys.*, templates, or scene/YAML."""
    locale_dir = root / manifest.localization_dir / manifest.default_locale
    entries: list[tuple[str, int, str]] = []
    if locale_dir.is_dir():
        for po_path in sorted(locale_dir.glob("*.po"), key=lambda p: p.name):
            rel = po_path.relative_to(root).as_posix()
            parsed = parse_po_file(po_path, rel, manifest.default_locale)
            for entry in parsed.entries:
                entries.append((rel, entry.line, entry.key))

    prefixes = frozenset(p.split(".", 1)[0] for d in manifest.domains for p in d.prefixes)
    typed_map = build_typed_localization_map([key for _, _, key in entries])
    direct_refs: set[str] = set()
    template_patterns: list[re.Pattern[str]] = [re.compile(pat) for pat in config.dynamic_key_patterns]

    for base in config.source_dirs:
        base_dir = root / base
        if not base_dir.is_dir():
            continue
        for cs_path in sorted(base_dir.rglob("*.cs")):
            rel = cs_path.relative_to(root).as_posix()
            rel_slash = "/" + rel
            if any(seg in rel_slash for seg in config.skip_dir_segments):
                continue
            if any(rel.startswith(prefix) for prefix in config.excluded_cjk_prefixes):
                continue
            clean = strip_cs_comments(cs_path.read_text(encoding="utf-8", errors="replace"))
            for match in ANY_PREFIXED_LITERAL_RE.finditer(clean):
                literal = match.group(1)
                if literal.split(".", 1)[0] in prefixes:
                    direct_refs.add(literal)
            code_only = _strip_cs_string_literals(clean)
            for match in TYPED_REF_RE.finditer(code_only):
                resolved = typed_map.get((match.group(1), match.group(2)))
                if resolved is not None:
                    direct_refs.add(resolved)
            for match in INTERP_KEY_RE.finditer(clean):
                template = match.group(1)
                if template.split(".", 1)[0] in prefixes:
                    template_patterns.append(_compile_interp_pattern(template))

        if config.scan_scene_and_yaml_for_orphans:
            for suffix in ("*.tscn", "*.tres", "*.yaml", "*.yml"):
                for asset_path in sorted(base_dir.rglob(suffix)):
                    rel_slash = "/" + asset_path.relative_to(root).as_posix()
                    if any(seg in rel_slash for seg in config.skip_dir_segments):
                        continue
                    text = asset_path.read_text(encoding="utf-8", errors="replace")
                    for match in ANY_PREFIXED_LITERAL_RE.finditer(text):
                        lit = match.group(1)
                        if lit.split(".", 1)[0] in prefixes:
                            direct_refs.add(lit)
                    if asset_path.suffix.lower() in (".yaml", ".yml"):
                        for pat in (SINGLE_QUOTED_PREFIXED_LITERAL_RE, YAML_UNQUOTED_KEY_RE):
                            for match in pat.finditer(text):
                                lit = match.group(1)
                                if lit.split(".", 1)[0] in prefixes:
                                    direct_refs.add(lit)

    diags: list[LocalizationDiagnostic] = []
    referenced = 0
    for rel, line, key in entries:
        if key in direct_refs or any(pat.fullmatch(key) for pat in template_patterns):
            referenced += 1
            continue
        diags.append(
            LocalizationDiagnostic(
                rel,
                line,
                1,
                "L10N201",
                f"Orphan localization key '{key}' is not referenced in configured source/scene/YAML files.",
            )
        )
    return sorted(set(diags)), {
        "totalCatalogKeys": len(entries),
        "referencedCatalogKeys": referenced,
        "orphanKeys": len(diags),
    }


def check_hardcoded_cjk_literals(
    root: Path,
    config: LocalizationHygieneConfig,
) -> list[LocalizationDiagnostic]:
    """Emit L10N203 for hardcoded CJK string literals in non-excluded C# source files."""
    diags: list[LocalizationDiagnostic] = []
    allowed = set(config.allowed_cjk_literals)
    bridge_files = set(config.cjk_bridge_files)

    for base in config.source_dirs:
        base_dir = root / base
        if not base_dir.is_dir():
            continue
        for cs_path in sorted(base_dir.rglob("*.cs")):
            rel = cs_path.relative_to(root).as_posix()
            rel_slash = "/" + rel
            if any(seg in rel_slash for seg in config.skip_dir_segments):
                continue
            if any(rel.startswith(prefix) for prefix in config.excluded_cjk_prefixes):
                continue
            raw = cs_path.read_text(encoding="utf-8", errors="replace")
            raw_lines = raw.splitlines()
            clean = strip_cs_comments(raw)
            debug_spans = _find_debug_console_ranges(clean)
            debug_starts = [s for s, _ in debug_spans]
            is_bridge = rel in bridge_files
            for start, end in _collect_cs_literal_spans(clean):
                if clean[start] == "'":
                    continue
                parsed = _parse_cs_string_literal(clean, start)
                body = parsed[0] if parsed is not None else clean[start:end].strip('"')
                if not HAN_RE.search(body):
                    continue
                if body in allowed:
                    continue
                if _is_inside_spans(start, debug_starts, debug_spans):
                    continue
                line = _line_of(clean, start)
                if 1 <= line <= len(raw_lines) and IGNORE_MARKER in raw_lines[line - 1]:
                    continue
                line_start = clean.rfind("\n", 0, start) + 1
                before_line = clean[line_start:start]
                if "GD.PushError" in before_line or "GD.PushWarning" in before_line:
                    continue
                if is_bridge:
                    after_slice = clean[end : end + 24]
                    if _BRIDGE_MATCH_BEFORE_RE.search(before_line) or _BRIDGE_MATCH_AFTER_RE.search(after_slice):
                        continue
                diags.append(
                    LocalizationDiagnostic(
                        rel,
                        line,
                        1,
                        "L10N203",
                        f'Hardcoded CJK string literal found in C#: "{body.strip()}"; route through localization catalog.',
                    )
                )
    return sorted(set(diags))


def check_banned_po_patterns(
    root: Path,
    manifest: LocalizationManifest,
    config: LocalizationHygieneConfig,
) -> list[LocalizationDiagnostic]:
    """Emit L10N204 when .po translation values match configured declarative banned regex rules."""
    if not config.banned_patterns:
        return []
    compiled: list[tuple[BannedPatternRule, re.Pattern[str]]] = []
    for rule in config.banned_patterns:
        flags = re.IGNORECASE if rule.ignore_case else 0
        compiled.append((rule, re.compile(rule.pattern, flags)))

    diags: list[LocalizationDiagnostic] = []
    for loc in manifest.locales:
        locale_dir = root / manifest.localization_dir / loc.code
        if not locale_dir.is_dir():
            continue
        for po_path in sorted(locale_dir.glob("*.po"), key=lambda p: p.name):
            rel = po_path.relative_to(root).as_posix()
            domain_stem = po_path.stem
            raw_lines = po_path.read_text(encoding="utf-8", errors="replace").splitlines()
            parsed = parse_po_file(po_path, rel, loc.code)
            for entry in parsed.entries:
                if not entry.value:
                    continue
                # Respect l10n-hygiene:ignore anywhere in contiguous preceding comment block or entry lines
                ignored = False
                idx = entry.line - 2
                while idx >= 0 and raw_lines[idx].lstrip().startswith("#"):
                    if IGNORE_MARKER in raw_lines[idx]:
                        ignored = True
                        break
                    idx -= 1
                if not ignored:
                    idx = max(0, entry.line - 1)
                    while idx < len(raw_lines):
                        ln = raw_lines[idx]
                        if idx > entry.line - 1 and (not ln.strip() or ln.lstrip().startswith(("msgid ", "#"))):
                            break
                        if IGNORE_MARKER in ln:
                            ignored = True
                            break
                        idx += 1
                if ignored:
                    continue
                for rule, rx in compiled:
                    if rule.locales and loc.code not in rule.locales:
                        continue
                    if rule.domains and domain_stem not in rule.domains:
                        continue
                    m = rx.search(entry.value)
                    if m:
                        detail = f" ({rule.message})" if rule.message else ""
                        diags.append(
                            LocalizationDiagnostic(
                                rel,
                                entry.line,
                                1,
                                "L10N204",
                                f"Translation for '{entry.key}' matched banned pattern '{rule.name}' ('{m.group(0)}'){detail}.",
                            )
                        )
    return sorted(set(diags))


def check_localization_hygiene(
    root: Path,
    manifest_path: Path | None = None,
    config: LocalizationHygieneConfig | None = None,
    *,
    extra_rules: Mapping[str, LocalizationHygieneRuleFn] | Sequence[LocalizationHygieneRuleFn] | None = None,
) -> tuple[list[LocalizationDiagnostic], dict[str, int]]:
    """Run static UI hardcoded-text (L10N201), .po whitespace-parity (L10N202), optional orphan/CJK/banned-pattern (L10N201/L10N203/L10N204), and custom checks."""
    cfg = config or LocalizationHygieneConfig()
    diags: list[LocalizationDiagnostic] = []
    cs_files = _check_cs_ui_literals(root, cfg, diags)
    po_entries = _check_po_hygiene(root, manifest_path, diags) if cfg.check_po_whitespace_parity else 0
    manifest: LocalizationManifest | None = None
    if cfg.check_orphan_po_keys or cfg.banned_patterns:
        if manifest_path is None:
            raise LocalizationConfigError(
                "Configured check_orphan_po_keys / banned_patterns require a valid localization manifest path."
            )
        manifest = load_manifest(manifest_path)
    orphan_stats: dict[str, int] = {}
    if cfg.check_orphan_po_keys and manifest is not None:
        orphan_diags, orphan_stats = check_orphan_po_keys(root, manifest, cfg)
        diags.extend(orphan_diags)
    banned_count = 0
    if cfg.banned_patterns and manifest is not None:
        banned_diags = check_banned_po_patterns(root, manifest, cfg)
        banned_count = len(banned_diags)
        diags.extend(banned_diags)
    cjk_count = 0
    if cfg.check_hardcoded_cjk:
        cjk_diags = check_hardcoded_cjk_literals(root, cfg)
        cjk_count = len(cjk_diags)
        diags.extend(cjk_diags)
    custom_rules = _iter_custom_rules(extra_rules)
    for rule_fn in custom_rules:
        diags.extend(rule_fn(root, manifest_path, cfg))
    stats = {
        "csFiles": cs_files,
        "poEntries": po_entries,
        "customRulesExecuted": len(custom_rules),
        **orphan_stats,
        "cjkViolations": cjk_count,
        "bannedPatternViolations": banned_count,
    }
    return sorted(set(diags)), stats


def cli_main(argv: list[str] | None = None) -> int:
    """CLI entrypoint for static localization hygiene validation."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path.cwd(), help="Repository root directory.")
    parser.add_argument("--manifest", type=Path, default=None, help="Optional localization domains.json manifest path.")
    parser.add_argument("--source-dir", action="append", dest="source_dirs", default=None, help="Relative C# source directory to scan (repeatable).")
    parser.add_argument("--han-only", action="store_true", help="Only flag hardcoded C# UI literals containing Han characters.")
    parser.add_argument("--json", action="store_true", help="Emit structured JSON output.")
    args = parser.parse_args(argv)

    root = args.root.resolve()
    manifest_path = None
    if args.manifest is not None:
        manifest_path = args.manifest if args.manifest.is_absolute() else root / args.manifest
    cfg = LocalizationHygieneConfig(
        source_dirs=tuple(args.source_dirs) if args.source_dirs else ("game",),
        check_ascii_words=not args.han_only,
    )
    try:
        diags, stats = check_localization_hygiene(root, manifest_path, cfg)
    except (FileNotFoundError, LocalizationConfigError, OSError, ValueError, ToolError) as exc:
        if args.json:
            print(json.dumps({"verdict": "fail", "error": str(exc), "stats": {}, "diagnostics": []}, indent=2, ensure_ascii=False))
        else:
            print(f"LocalizationHygiene error: {exc}", file=sys.stderr)
        return 1
    if args.json:
        payload = {
            "verdict": "pass" if not diags else "fail",
            "stats": stats,
            "diagnostics": [
                {"path": d.file, "line": d.line, "column": d.column, "code": d.code, "message": d.message}
                for d in diags
            ],
        }
        print(json.dumps(payload, indent=2, ensure_ascii=False))
    else:
        for d in diags:
            print(d.format_line(), file=sys.stderr)
        print(f"LocalizationHygiene: {stats['csFiles']} C# files, {stats['poEntries']} .po entries, {len(diags)} violation(s).")
    return 0 if not diags else 1
