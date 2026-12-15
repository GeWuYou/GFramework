# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for gframework_game_tools.font_glyph_check."""
from __future__ import annotations

from pathlib import Path
import struct
import tempfile
import unittest

from gframework_game_tools import font_glyph_check


def _build_minimal_ttf_format4(ranges: list[tuple[int, int]]) -> bytes:
    """Build a minimal synthetic TrueType binary containing a valid cmap Format 4 subtable."""
    segs = sorted(ranges) + [(0xFFFF, 0xFFFF)]
    seg_count = len(segs)
    end_codes = b"".join(struct.pack(">H", end) for _, end in segs)
    start_codes = b"".join(struct.pack(">H", start) for start, _ in segs)
    id_deltas = b"".join(struct.pack(">h", 0) for _ in segs)
    id_range_offsets = b"".join(struct.pack(">H", 0) for _ in segs)
    subtable_len = 14 + len(end_codes) + 2 + len(start_codes) + len(id_deltas) + len(id_range_offsets)
    subtable = (
        struct.pack(">HHHHHHH", 4, subtable_len, 0, seg_count * 2, 0, 0, 0)
        + end_codes
        + struct.pack(">H", 0)
        + start_codes
        + id_deltas
        + id_range_offsets
    )
    cmap_header = struct.pack(">HH", 0, 1) + struct.pack(">HHI", 3, 1, 12)
    cmap_table = cmap_header + subtable
    offset = 12 + 16
    sfnt = struct.pack(">IHHHH", 0x00010000, 1, 16, 0, 0) + struct.pack(">4sIII", b"cmap", 0, offset, len(cmap_table))
    return sfnt + cmap_table


def _build_minimal_ttf_format12(groups: list[tuple[int, int]]) -> bytes:
    """Build a minimal synthetic TrueType binary containing a valid cmap Format 12 subtable."""
    body = b"".join(struct.pack(">III", start, end, 1) for start, end in groups)
    subtable = struct.pack(">HHIII", 12, 0, 16 + len(body), 0, len(groups)) + body
    cmap_header = struct.pack(">HH", 0, 1) + struct.pack(">HHI", 3, 10, 12)
    cmap_table = cmap_header + subtable
    offset = 12 + 16
    sfnt = struct.pack(">IHHHH", 0x00010000, 1, 16, 0, 0) + struct.pack(">4sIII", b"cmap", 0, offset, len(cmap_table))
    return sfnt + cmap_table


class FontGlyphCheckTests(unittest.TestCase):
    def test_read_font_cmap_format4_and_format12(self) -> None:
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            f4 = root / "latin.ttf"
            f12 = root / "cjk.ttf"
            f4.write_bytes(_build_minimal_ttf_format4([(0x0020, 0x007E)]))
            f12.write_bytes(_build_minimal_ttf_format12([(0x4E00, 0x4E10)]))
            cps4 = font_glyph_check.read_font_cmap(f4)
            cps12 = font_glyph_check.read_font_cmap(f12)
            self.assertIn(ord("A"), cps4)
            self.assertNotIn(0x4E00, cps4)
            self.assertIn(0x4E00, cps12)

    def test_coverage_detects_missing_glyph_and_disallowed_emoji(self) -> None:
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            (root / "fonts").mkdir()
            (root / "fonts/regular.ttf").write_bytes(_build_minimal_ttf_format4([(0x0020, 0x007E)]))
            (root / "fonts/bold.ttf").write_bytes(_build_minimal_ttf_format4([(0x0020, 0x007E)]))
            po_dir = root / "loc/en"
            po_dir.mkdir(parents=True)
            (po_dir / "ui.po").write_text(
                'msgid "ui.ok"\nmsgstr "Ready"\n\n'
                'msgid "ui.bad_emoji"\nmsgstr "Boom 🔥"\n\n'
                'msgid "ui.missing"\nmsgstr "你好"\n',
                encoding="utf-8",
            )
            diags = font_glyph_check.check_font_glyph_coverage(
                root,
                root / "loc",
                font_stacks=(("fonts/regular.ttf",), ("fonts/bold.ttf",)),
            )
            codes = {d.code for d in diags}
            self.assertIn("L10N010", codes)
            self.assertIn("L10N011", codes)


if __name__ == "__main__":
    unittest.main()
