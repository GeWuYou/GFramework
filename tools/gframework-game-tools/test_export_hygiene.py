# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for pure-stdlib export hygiene gate (EXP001..EXP003) and GDPC v2/v3/v4 .pck parser."""
from __future__ import annotations

from contextlib import redirect_stderr, redirect_stdout
import hashlib
import io
import json
from pathlib import Path
import struct
import tempfile
import unittest
from unittest import mock

from gframework_game_tools import cli, edition_strip, export_hygiene_gate


def _build_gdpc_v3_or_v4(version: int, files: dict[str, bytes], *, flags: int = 0, encrypt_first: bool = False) -> bytes:
    """Construct a synthetic Godot GDPC v3/v4 archive with header -> data -> trailing directory."""
    # Header: magic(4) + pack_ver/maj/min/patch/flags(20) + file_base(8) + dir_offset(8) + reserved(64) = 104 bytes
    header_size = 104
    file_base = header_size
    data_blob = bytearray()
    meta: list[tuple[str, int, int, bytes, int]] = []
    for idx, (path, payload) in enumerate(sorted(files.items())):
        ofs = len(data_blob)
        data_blob.extend(payload)
        entry_flags = 1 if (encrypt_first and idx == 0) else 0
        meta.append((path, ofs, len(payload), hashlib.md5(payload).digest(), entry_flags))
    dir_offset = file_base + len(data_blob)

    out = bytearray()
    out.extend(b"GDPC")
    out.extend(struct.pack("<5I", version, 4, 8, 0, flags))
    out.extend(struct.pack("<QQ", file_base, dir_offset))
    out.extend(b"\x00" * 64)
    assert len(out) == header_size
    out.extend(data_blob)
    out.extend(struct.pack("<I", len(meta)))
    for path, rel_ofs, size, md5, entry_flags in meta:
        raw = path.encode("utf-8")
        padded = raw + b"\x00" * ((4 - len(raw) % 4) % 4)
        out.extend(struct.pack("<I", len(padded)))
        out.extend(padded)
        out.extend(struct.pack("<QQ", rel_ofs, size))
        out.extend(md5)
        out.extend(struct.pack("<I", entry_flags))
    return bytes(out)


class ExportHygieneGateTests(unittest.TestCase):
    def test_parse_gdpc_entries_supports_v2_v3_v4_and_rejects_corrupt_or_encrypted(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            pck_v2 = Path(tmp) / "v2.pck"
            edition_strip.create_pck_archive(
                pck_v2,
                {"res://data/config.json": b'{"secret":"nope"}', "res://assets/ui.txt": b"ok"},
            )
            entries_v2 = export_hygiene_gate.parse_gdpc_entries(pck_v2.read_bytes())
            self.assertIsNotNone(entries_v2)
            assert entries_v2 is not None
            self.assertEqual(dict(entries_v2)["res://assets/ui.txt"], b"ok")
            self.assertEqual(dict(entries_v2)["res://data/config.json"], b'{"secret":"nope"}')

            for ver in (3, 4):
                blob = _build_gdpc_v3_or_v4(ver, {"data/boss.json": b"FINAL_BOSS_MARKER", "res://ok.txt": b"clean"})
                parsed = export_hygiene_gate.parse_gdpc_entries(blob)
                self.assertIsNotNone(parsed)
                assert parsed is not None
                as_dict = dict(parsed)
                self.assertEqual(as_dict["res://data/boss.json"], b"FINAL_BOSS_MARKER")
                self.assertEqual(as_dict["res://ok.txt"], b"clean")

            # Encrypted directory returns None
            enc_dir = _build_gdpc_v3_or_v4(3, {"res://a.txt": b"abc"}, flags=1)
            self.assertIsNone(export_hygiene_gate.parse_gdpc_entries(enc_dir))

            # Encrypted individual entry preserves path with empty payload
            enc_file = _build_gdpc_v3_or_v4(3, {"res://secret.txt": b"cipher"}, encrypt_first=True)
            parsed_enc = export_hygiene_gate.parse_gdpc_entries(enc_file)
            self.assertEqual(parsed_enc, [("res://secret.txt", b"")])

            # Invalid magic / truncated
            self.assertIsNone(export_hygiene_gate.parse_gdpc_entries(b"NOT_A_PCK"))
            self.assertIsNone(export_hygiene_gate.parse_gdpc_entries(b"GDPC" + b"\x00" * 10))

    def test_exp001_exp002_exp003_checks_and_cli_integration(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            presets = root / "game/export_presets.cfg"
            presets.parent.mkdir(parents=True)
            presets.write_text(
                '[preset.0]\n'
                'name="Windows Desktop"\n'
                'platform="Windows Desktop"\n'
                'exclude_filter="assets/audio/LICENSE.txt"\n'
                '[preset.0.options]\n'
                'debug/export_console_wrapper=1\n'
                'application/company_name=""\n'
                'application/copyright=""\n',
                encoding="utf-8",
            )
            art_dir = root / "artifacts/exports/win-x64"
            art_dir.mkdir(parents=True)
            (art_dir / "game.pdb").write_bytes(b"pdb")
            (art_dir / "steam_appid.txt").write_text("480\n", encoding="utf-8")
            (art_dir / "SOURCE.md").write_text("internal\n", encoding="utf-8")
            pck = art_dir / "Game.pck"
            edition_strip.create_pck_archive(
                pck,
                {
                    "res://dlc/endgame.json": b'{"boss":"SPOILER_BOSS_99"}',
                    "res://ui/menu.txt": b"Play",
                },
            )

            cfg = export_hygiene_gate.ExportHygieneConfig(
                required_presets=("Windows Desktop", "Linux"),
                required_exclude_tokens=("assets/audio/SOURCE.md",),
                forbid_console_wrapper=True,
                require_company_and_copyright=True,
                artifact_dirs=("artifacts/exports/win-x64",),
                forbidden_pck_markers=("SPOILER_BOSS_99",),
                forbidden_pck_path_patterns=("dlc/*",),
            )
            diags, stats = export_hygiene_gate.check_export_hygiene(root, cfg)
            codes = {d.code for d in diags}
            self.assertEqual(codes, {"EXP001", "EXP002", "EXP003"})
            self.assertEqual(stats["presetsChecked"], 1)
            self.assertEqual(stats["pckArchivesScanned"], 1)
            self.assertEqual(stats["pckEntriesScanned"], 2)
            # Culprit path reported inside EXP003 marker leak message
            self.assertTrue(any("res://dlc/endgame.json" in d.message and "SPOILER_BOSS_99" in d.message for d in diags))

            # Now fix everything and verify gft CLI passes
            presets.write_text(
                '[preset.0]\n'
                'name="Windows Desktop"\n'
                'platform="Windows Desktop"\n'
                'exclude_filter="assets/audio/SOURCE.md"\n'
                '[preset.0.options]\n'
                'debug/export_console_wrapper=0\n'
                'application/company_name="Studio"\n'
                'application/copyright="Copyright 2026"\n',
                encoding="utf-8",
            )
            for fname in ("game.pdb", "steam_appid.txt", "SOURCE.md"):
                (art_dir / fname).unlink()
            edition_strip.create_pck_archive(pck, {"res://ui/menu.txt": b"Play"})

            toml = root / "game_tools.toml"
            toml.write_text(
                '[project]\nname = "Sample"\n\n'
                '[gates.export_hygiene]\n'
                'enabled = true\n'
                'required_presets = ["Windows Desktop"]\n'
                'required_exclude_tokens = ["assets/audio/SOURCE.md"]\n'
                'forbid_console_wrapper = true\n'
                'require_company_and_copyright = true\n'
                'artifact_dirs = ["artifacts/exports/win-x64"]\n'
                'forbidden_pck_markers = ["SPOILER_BOSS_99"]\n'
                'forbidden_pck_path_patterns = ["dlc/*"]\n',
                encoding="utf-8",
            )
            buf = io.StringIO()
            err = io.StringIO()
            with redirect_stdout(buf), redirect_stderr(err):
                rc = cli.main(["--config", str(toml), "check-export-hygiene", "--json"])
            self.assertEqual(rc, 0, buf.getvalue() + err.getvalue())
            payload = json.loads(buf.getvalue())
            self.assertEqual(payload["verdict"], "pass")

    def test_missing_artifact_dir_emits_exp002_and_pck_parses_directory_once_without_copying_payloads(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            presets = root / "game/export_presets.cfg"
            presets.parent.mkdir(parents=True)
            presets.write_text('[preset.0]\nname="Linux"\n', encoding="utf-8")
            pck = root / "artifacts/game.pck"
            edition_strip.create_pck_archive(
                pck,
                {"res://data/secret.json": b'{"token":"LEAK_TOKEN_XYZ"}', "res://ok.txt": b"clean"},
            )

            cfg = export_hygiene_gate.ExportHygieneConfig(
                artifact_dirs=("artifacts/does-not-exist",),
                pck_paths=("artifacts/game.pck",),
                forbidden_pck_markers=("LEAK_TOKEN_XYZ",),
            )
            with (
                mock.patch.object(
                    export_hygiene_gate,
                    "_iter_gdpc_entry_spans",
                    wraps=export_hygiene_gate._iter_gdpc_entry_spans,
                ) as spans_spy,
                mock.patch.object(
                    export_hygiene_gate,
                    "parse_gdpc_entries",
                    wraps=export_hygiene_gate.parse_gdpc_entries,
                ) as copy_spy,
            ):
                diags, _ = export_hygiene_gate.check_export_hygiene(root, cfg)

            self.assertEqual(spans_spy.call_count, 1)
            self.assertEqual(copy_spy.call_count, 0)
            self.assertTrue(any(d.code == "EXP002" and "does-not-exist" in d.message for d in diags), diags)
            self.assertTrue(any(d.code == "EXP003" and "res://data/secret.json" in d.message for d in diags), diags)


if __name__ == "__main__":
    unittest.main()
