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

    def test_read_font_cmap_excludes_zero_glyph_ids(self) -> None:
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            # Format 4: segment 0 uses idDelta mapping U+0041 ('A') -> glyph 0, U+0042 ('B') -> glyph 1;
            # segment 1 uses idRangeOffset pointing to glyphIdArray [10, 0, 12] for U+0050..U+0052 ('P','Q','R').
            segs = [(0x0041, 0x0042), (0x0050, 0x0052), (0xFFFF, 0xFFFF)]
            seg_count = len(segs)
            end_codes = b"".join(struct.pack(">H", end) for _, end in segs)
            start_codes = b"".join(struct.pack(">H", start) for start, _ in segs)
            id_deltas = struct.pack(">hhh", -0x0041, 0, 1)
            # Segment 1 is at index 1 of 3 -> distance in bytes from its idRangeOffset slot to glyphIdArray is (3 - 1) * 2 = 4.
            id_range_offsets = struct.pack(">HHH", 0, 4, 0)
            glyph_ids = struct.pack(">HHH", 10, 0, 12)
            subtable_len = 14 + len(end_codes) + 2 + len(start_codes) + len(id_deltas) + len(id_range_offsets) + len(glyph_ids)
            subtable = (
                struct.pack(">HHHHHHH", 4, subtable_len, 0, seg_count * 2, 0, 0, 0)
                + end_codes
                + struct.pack(">H", 0)
                + start_codes
                + id_deltas
                + id_range_offsets
                + glyph_ids
            )
            cmap_table = struct.pack(">HH", 0, 1) + struct.pack(">HHI", 3, 1, 12) + subtable
            sfnt = struct.pack(">IHHHH", 0x00010000, 1, 16, 0, 0) + struct.pack(">4sIII", b"cmap", 0, 28, len(cmap_table))
            f4 = root / "holes_f4.ttf"
            f4.write_bytes(sfnt + cmap_table)
            cps4 = font_glyph_check.read_font_cmap(f4)
            self.assertNotIn(ord("A"), cps4)
            self.assertIn(ord("B"), cps4)
            self.assertIn(ord("P"), cps4)
            self.assertNotIn(ord("Q"), cps4)
            self.assertIn(ord("R"), cps4)

            # Format 12: group starting at glyph_id 0 excludes start codepoint only.
            body = struct.pack(">III", 0x4E00, 0x4E02, 0)
            sub12 = struct.pack(">HHIII", 12, 0, 16 + len(body), 0, 1) + body
            cmap12 = struct.pack(">HH", 0, 1) + struct.pack(">HHI", 3, 10, 12) + sub12
            sfnt12 = struct.pack(">IHHHH", 0x00010000, 1, 16, 0, 0) + struct.pack(">4sIII", b"cmap", 0, 28, len(cmap12))
            f12 = root / "holes_f12.ttf"
            f12.write_bytes(sfnt12 + cmap12)
            cps12 = font_glyph_check.read_font_cmap(f12)
            self.assertNotIn(0x4E00, cps12)
            self.assertIn(0x4E01, cps12)
            self.assertIn(0x4E02, cps12)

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
