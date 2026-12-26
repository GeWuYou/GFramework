# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Static localization hygiene gate for hardcoded C# UI text literals and .po formatting drift."""
from __future__ import annotations

import argparse
from dataclasses import dataclass
import json
from pathlib import Path
import re
import sys

from .localization import load_manifest
from .localization_ref_check import DEFAULT_SKIP_DIR_SEGMENTS, strip_cs_comments
from .po_codec import LocalizationDiagnostic, parse_po_file

UI_TEXT_ASSIGN_RE = re.compile(
    r"\.(?P<prop>Text|TooltipText|Title|PlaceholderText|DialogText)\s*=\s*\"(?P<val>(?:[^\"\\\r\n]|\\.)+)\""
)
HAN_RE = re.compile(r"[\u3400-\u4DBF\u4E00-\u9FFF\uF900-\uFAFF]")
ALPHA_WORD_RE = re.compile(r"[A-Za-z]{2,}")
IGNORE_MARKER = "l10n-hygiene:ignore"


@dataclass(frozen=True)
class LocalizationHygieneConfig:
    """Configuration for C# UI hardcoded text and .po punctuation/whitespace hygiene checks."""

    source_dirs: tuple[str, ...] = ("game",)
    skip_dir_segments: tuple[str, ...] = DEFAULT_SKIP_DIR_SEGMENTS
    allow_key_prefixes: tuple[str, ...] = ("l10n.", "ui.", "common.", "settings.")
    check_ascii_words: bool = True
    check_po_whitespace_parity: bool = True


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
            rel = cs_path.relative_to(root).as_posix()
            for match in UI_TEXT_ASSIGN_RE.finditer(clean):
                line = _line_of(clean, match.start())
                if 1 <= line <= len(raw_lines) and IGNORE_MARKER in raw_lines[line - 1]:
                    continue
                val = match.group("val")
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
                    f"Hardcoded UI display text assigned to .{prop} = \"{val}\"; use a localization key instead.",
                ))
    return scanned


def _check_po_hygiene(
    root: Path,
    manifest_path: Path | None,
    diags: list[LocalizationDiagnostic],
) -> int:
    if manifest_path is None or not manifest_path.is_file():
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


def check_localization_hygiene(
    root: Path,
    manifest_path: Path | None = None,
    config: LocalizationHygieneConfig | None = None,
) -> tuple[list[LocalizationDiagnostic], dict[str, int]]:
    """Run static UI hardcoded-text (L10N201) and .po whitespace-parity (L10N202) checks."""
    cfg = config or LocalizationHygieneConfig()
    diags: list[LocalizationDiagnostic] = []
    cs_files = _check_cs_ui_literals(root, cfg, diags)
    po_entries = _check_po_hygiene(root, manifest_path, diags) if cfg.check_po_whitespace_parity else 0
    stats = {"csFiles": cs_files, "poEntries": po_entries}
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
    diags, stats = check_localization_hygiene(root, manifest_path, cfg)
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
