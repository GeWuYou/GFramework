# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Pure-Python bundled font cmap coverage and optional no-emoji checker for localization catalogs."""
from __future__ import annotations

from collections.abc import Iterable, Sequence
from pathlib import Path
import struct

from .po_codec import LocalizationDiagnostic, parse_po_file


def read_font_cmap(path: Path) -> set[int]:
    """Read supported Unicode codepoints from a TrueType/OpenType cmap table (Format 4 & 12)."""
    data = path.read_bytes()
    if len(data) < 12:
        raise ValueError(f"Font file too small: {path}")
    num_tables = struct.unpack_from(">H", data, 4)[0]
    cmap_off: int | None = None
    for i in range(num_tables):
        tag, _, off, _ = struct.unpack_from(">4sIII", data, 12 + i * 16)
        if tag == b"cmap":
            cmap_off = off
            break
    if cmap_off is None:
        raise ValueError(f"Missing cmap table in {path}")

    num_subtables = struct.unpack_from(">H", data, cmap_off + 2)[0]
    codepoints: set[int] = set()
    for i in range(num_subtables):
        plat, enc, rel = struct.unpack_from(">HHI", data, cmap_off + 4 + i * 8)
        if (plat, enc) not in ((3, 10), (0, 4), (0, 3), (3, 1)):
            continue
        off = cmap_off + rel
        fmt = struct.unpack_from(">H", data, off)[0]
        if fmt == 12:
            num_groups = struct.unpack_from(">I", data, off + 12)[0]
            for g in range(num_groups):
                start, end, start_glyph_id = struct.unpack_from(">III", data, off + 16 + g * 12)
                first_supported = start + 1 if start_glyph_id == 0 else start
                if first_supported <= end:
                    codepoints.update(range(first_supported, end + 1))
        elif fmt == 4:
            seg_count_x2 = struct.unpack_from(">H", data, off + 6)[0]
            seg_count = seg_count_x2 // 2
            end_offs = off + 14
            start_offs = end_offs + seg_count_x2 + 2
            delta_offs = start_offs + seg_count_x2
            range_offs = delta_offs + seg_count_x2
            for s in range(seg_count):
                end = struct.unpack_from(">H", data, end_offs + s * 2)[0]
                start = struct.unpack_from(">H", data, start_offs + s * 2)[0]
                if start == 0xFFFF or start > end:
                    continue
                id_delta = struct.unpack_from(">h", data, delta_offs + s * 2)[0]
                range_field_pos = range_offs + s * 2
                id_range_offset = struct.unpack_from(">H", data, range_field_pos)[0]
                if id_range_offset == 0:
                    for cp in range(start, end + 1):
                        if (cp + id_delta) & 0xFFFF != 0:
                            codepoints.add(cp)
                else:
                    for cp in range(start, end + 1):
                        glyph_addr = range_field_pos + id_range_offset + (cp - start) * 2
                        if glyph_addr + 2 > len(data):
                            continue
                        raw_glyph = struct.unpack_from(">H", data, glyph_addr)[0]
                        if raw_glyph != 0 and ((raw_glyph + id_delta) & 0xFFFF) != 0:
                            codepoints.add(cp)
    return codepoints


def is_disallowed_emoji(cp: int) -> bool:
    """Return True for color-emoji codepoint blocks and VS16 variation selector."""
    return (0x1F300 <= cp <= 0x1FAFF) or cp == 0xFE0F


def check_text_glyphs(
    text: str,
    rel_file: str,
    line: int,
    label: str,
    supported: set[int],
    diags: list[LocalizationDiagnostic],
    *,
    reject_emoji: bool = True,
) -> None:
    """Append L10N010 (emoji) / L10N011 (missing glyph) diagnostics for every unsupported character in text."""
    reported: set[int] = set()
    for ch in text:
        cp = ord(ch)
        if cp < 0x20 or cp == 0x7F or cp in reported:
            continue
        if reject_emoji and is_disallowed_emoji(cp):
            reported.add(cp)
            diags.append(LocalizationDiagnostic(
                rel_file,
                line,
                1,
                "L10N010",
                f"Disallowed emoji character U+{cp:04X} ({ch!r}) in {label}.",
            ))
        elif cp not in supported:
            reported.add(cp)
            diags.append(LocalizationDiagnostic(
                rel_file,
                line,
                1,
                "L10N011",
                f"Character U+{cp:04X} ({ch!r}) in {label} is missing from bundled font fallback stack.",
            ))


def compute_supported_codepoints(
    root: Path,
    font_stacks: Sequence[Sequence[str]],
    diags: list[LocalizationDiagnostic],
) -> set[int] | None:
    """Intersect the codepoint unions of each configured font stack (e.g. Regular stack and Bold stack)."""
    if not font_stacks:
        raise ValueError("At least one font stack must be provided.")
    stack_unions: list[set[int]] = []
    for stack in font_stacks:
        union: set[int] = set()
        for rel in stack:
            font_path = Path(rel) if Path(rel).is_absolute() else (root / rel)
            if not font_path.is_file():
                diags.append(LocalizationDiagnostic(str(rel), 1, 1, "L10N011", f"Bundled font file missing: {rel}."))
                return None
            union |= read_font_cmap(font_path)
        stack_unions.append(union)
    supported = set(stack_unions[0])
    for union in stack_unions[1:]:
        supported &= union
    return supported


def check_font_glyph_coverage(
    root: Path,
    localization_dir: Path,
    font_stacks: Sequence[Sequence[str]],
    *,
    extra_texts: Iterable[tuple[str, int, str, str]] = (),
    reject_emoji: bool = True,
) -> list[LocalizationDiagnostic]:
    """Validate that every character in .po translations and optional extra texts exists in all font stacks.

    Each item in ``extra_texts`` is ``(rel_file, line, label, text)``.
    """
    diags: list[LocalizationDiagnostic] = []
    supported = compute_supported_codepoints(root, font_stacks, diags)
    if supported is None:
        return sorted(set(diags))

    if localization_dir.is_dir():
        for po_path in sorted(localization_dir.rglob("*.po")):
            rel_path = po_path.relative_to(root).as_posix()
            locale = po_path.parent.name
            parsed = parse_po_file(po_path, rel_path, locale)
            for entry in parsed.entries:
                check_text_glyphs(
                    entry.value,
                    rel_path,
                    entry.line,
                    f"key '{entry.key}'",
                    supported,
                    diags,
                    reject_emoji=reject_emoji,
                )

    for rel_file, line, label, text in extra_texts:
        check_text_glyphs(text, rel_file, line, label, supported, diags, reject_emoji=reject_emoji)

    return sorted(set(diags))
