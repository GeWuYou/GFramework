# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Pure-stdlib export presets, artifact leak, GDPC .pck forensic, and Windows .ico/brand-icon gate (EXP001..EXP004)."""
from __future__ import annotations

import argparse
from collections.abc import Iterable, Sequence
from dataclasses import dataclass
import fnmatch
import json
from pathlib import Path
import re
import struct
import sys

from . import export as export_mod

_GDPC_MAGIC = b"GDPC"
_PACK_DIR_ENCRYPTED = 1 << 0
_PACK_FILE_ENCRYPTED = 1 << 0
_MAX_REPORTED_CULPRITS = 4

_PRESET_HEADER_RE = re.compile(r"^\[preset\.(\d+)\]\s*$")
_PRESET_OPTIONS_RE = re.compile(r"^\[preset\.(\d+)\.options\]\s*$")
_QUOTED_VALUE_RE = re.compile(r'^"([^"]*)"$')
_PNG_SIG = b"\x89PNG\r\n\x1a\n"
_DEFAULT_ICO_SIZES: tuple[int, ...] = (16, 32, 48, 256)


@dataclass(frozen=True)
class ExportHygieneDiagnostic:
    """Single export hygiene violation."""

    path: str
    line: int
    code: str
    message: str


@dataclass(frozen=True)
class ExportHygieneConfig:
    """Configuration for static export preset, artifact, and GDPC .pck leak validation."""

    godot_project_dir: str = "game"
    presets_path: str | None = None
    required_presets: tuple[str, ...] = ()
    required_exclude_tokens: tuple[str, ...] = ()
    forbid_console_wrapper: bool = False
    require_company_and_copyright: bool = False
    artifact_dirs: tuple[str, ...] = ()
    forbidden_suffixes: tuple[str, ...] = (".pdb", ".xml")
    forbidden_filenames: tuple[str, ...] = ("steam_appid.txt", "art_manifest.json", "SOURCE.md")
    forbidden_rel_suffixes: tuple[str, ...] = ("assets/source.md",)
    pck_paths: tuple[str, ...] = ()
    forbidden_pck_markers: tuple[str, ...] = ()
    forbidden_pck_path_patterns: tuple[str, ...] = ()
    scan_artifact_pcks: bool = True
    # Optional EXP004 Windows .ico multi-frame resolution & project.godot brand-icon checks
    check_brand_icons: bool = False
    ico_paths: tuple[str, ...] = ()
    required_ico_sizes: tuple[int, ...] = _DEFAULT_ICO_SIZES
    require_project_godot_icons: bool = False
    forbid_default_icon_svg: bool = True


def _iter_gdpc_entry_spans(pck_bytes: bytes) -> list[tuple[str, int, int, bool]] | None:
    """Parse GDPC v2/v3/v4 directory metadata into ``(res_path, abs_ofs, size, is_encrypted)`` spans without copying payloads."""
    if len(pck_bytes) < 96 or pck_bytes[:4] != _GDPC_MAGIC:
        return None
    pack_version, _maj, _min, _patch, flags = struct.unpack_from("<5I", pck_bytes, 4)
    if flags & _PACK_DIR_ENCRYPTED:
        return None
    if pack_version == 2:
        file_base = struct.unpack_from("<Q", pck_bytes, 24)[0]
        dir_offset = 24 + 8 + 16 * 4
    elif pack_version in (3, 4):
        if len(pck_bytes) < 104:
            return None
        file_base, dir_offset = struct.unpack_from("<QQ", pck_bytes, 24)
    else:
        return None

    if dir_offset + 4 > len(pck_bytes):
        return None
    file_count = struct.unpack_from("<I", pck_bytes, dir_offset)[0]
    pos = dir_offset + 4
    # Each GDPC directory entry is at least 40 bytes (4 path_len + 16 ofs/size + 16 md5 + 4 flags).
    if file_count > (len(pck_bytes) - pos) // 40:
        return None
    spans: list[tuple[str, int, int, bool]] = []
    for _ in range(file_count):
        if pos + 4 > len(pck_bytes):
            return None
        path_len = struct.unpack_from("<I", pck_bytes, pos)[0]
        pos += 4
        if pos + path_len + 36 > len(pck_bytes):
            return None
        raw_path = pck_bytes[pos : pos + path_len].rstrip(b"\x00").decode("utf-8", errors="replace")
        pos += path_len
        rel_ofs, size = struct.unpack_from("<QQ", pck_bytes, pos)
        pos += 32  # offset(8) + size(8) + md5(16)
        entry_flags = struct.unpack_from("<I", pck_bytes, pos)[0]
        pos += 4
        res_path = raw_path if raw_path.startswith("res://") else f"res://{raw_path.lstrip('/')}"
        if entry_flags & _PACK_FILE_ENCRYPTED:
            spans.append((res_path, 0, 0, True))
            continue
        abs_ofs = file_base + rel_ofs
        if abs_ofs + size > len(pck_bytes):
            return None
        spans.append((res_path, abs_ofs, size, False))
    return spans


def parse_gdpc_entries(pck_bytes: bytes) -> list[tuple[str, bytes]] | None:
    """Parse a Godot GDPC v2/v3/v4 .pck archive into ``(res_path, payload)`` pairs.

    Returns ``None`` when the input is not a valid unencrypted GDPC v2/v3/v4 archive or is truncated.
    Encrypted individual file entries are returned with an empty ``b""`` payload so path leak checks still run.
    """
    spans = _iter_gdpc_entry_spans(pck_bytes)
    if spans is None:
        return None
    return [
        (res_path, b"" if is_enc else pck_bytes[abs_ofs : abs_ofs + size])
        for res_path, abs_ofs, size, is_enc in spans
    ]


def find_pck_marker_culprits(
    pck_bytes: bytes,
    markers: Iterable[str],
    *,
    _spans: Sequence[tuple[str, int, int, bool]] | None = None,
) -> dict[str, list[str]]:
    """Map each leaked marker to sorted ``res://`` entry paths whose path or payload contains it."""
    marker_list = [m for m in markers if m]
    if not marker_list:
        return {}
    spans = _spans if _spans is not None else _iter_gdpc_entry_spans(pck_bytes)
    if spans is None:
        return {}
    encoded = [(marker, marker.encode("utf-8")) for marker in marker_list]
    culprits: dict[str, list[str]] = {marker: [] for marker in marker_list}
    for res_path, abs_ofs, size, is_enc in spans:
        for marker, needle in encoded:
            if marker in res_path or (not is_enc and size > 0 and pck_bytes.find(needle, abs_ofs, abs_ofs + size) != -1):
                culprits[marker].append(res_path)
    return {marker: sorted(set(paths)) for marker, paths in culprits.items() if paths}


def format_pck_leak_report(
    pck_bytes: bytes,
    leaked_markers: Sequence[str],
    *,
    _spans: Sequence[tuple[str, int, int, bool]] | None = None,
) -> str:
    """Format leaked markers alongside offending ``res://`` paths when ``pck_bytes`` is a valid GDPC archive."""
    culprits = find_pck_marker_culprits(pck_bytes, leaked_markers, _spans=_spans)
    if not culprits:
        return ", ".join(leaked_markers)
    formatted: list[str] = []
    for marker in leaked_markers:
        paths = culprits.get(marker)
        if not paths:
            formatted.append(marker)
            continue
        shown = ", ".join(paths[:_MAX_REPORTED_CULPRITS])
        suffix = f", +{len(paths) - _MAX_REPORTED_CULPRITS} more" if len(paths) > _MAX_REPORTED_CULPRITS else ""
        formatted.append(f"{marker} (in {shown}{suffix})")
    return ", ".join(formatted)


def _parse_export_presets(text: str) -> dict[str, dict[str, object]]:
    presets: dict[str, dict[str, object]] = {}
    current_id: str | None = None
    in_options = False
    for line_no, raw in enumerate(text.splitlines(), start=1):
        line = raw.strip()
        if not line or line.startswith(";"):
            continue
        m_hdr = _PRESET_HEADER_RE.match(line)
        if m_hdr:
            current_id = m_hdr.group(1)
            in_options = False
            presets.setdefault(
                current_id,
                {"line": line_no, "meta": {}, "options": {}, "meta_lines": {}, "option_lines": {}},
            )
            continue
        m_opt = _PRESET_OPTIONS_RE.match(line)
        if m_opt:
            current_id = m_opt.group(1)
            in_options = True
            presets.setdefault(
                current_id,
                {"line": line_no, "meta": {}, "options": {}, "meta_lines": {}, "option_lines": {}},
            )
            continue
        if line.startswith("["):
            current_id = None
            in_options = False
            continue
        if current_id is None or "=" not in line:
            continue
        key, val = line.split("=", 1)
        key = key.strip()
        val = val.strip()
        bucket = "options" if in_options else "meta"
        line_bucket = "option_lines" if in_options else "meta_lines"
        entry = presets[current_id]
        assert isinstance(entry[bucket], dict) and isinstance(entry[line_bucket], dict)
        entry[bucket][key] = val  # type: ignore[index]
        entry[line_bucket][key] = line_no  # type: ignore[index]
    return presets


def _unquote(raw: str) -> str:
    m = _QUOTED_VALUE_RE.match(raw.strip())
    return m.group(1) if m else raw.strip()


def _check_export_presets(
    root: Path,
    cfg: ExportHygieneConfig,
    diags: list[ExportHygieneDiagnostic],
) -> int:
    rel_presets = cfg.presets_path or f"{cfg.godot_project_dir.rstrip('/')}/export_presets.cfg"
    presets_file = Path(rel_presets) if Path(rel_presets).is_absolute() else (root / rel_presets)
    display_rel = (
        presets_file.resolve().relative_to(root.resolve()).as_posix()
        if presets_file.resolve().is_relative_to(root.resolve())
        else rel_presets
    )
    if not presets_file.is_file():
        diags.append(ExportHygieneDiagnostic(display_rel, 1, "EXP001", f"Missing export presets file: '{display_rel}'."))
        return 0

    presets = _parse_export_presets(presets_file.read_text(encoding="utf-8", errors="replace"))
    if not presets:
        diags.append(ExportHygieneDiagnostic(display_rel, 1, "EXP001", f"'{display_rel}' defines zero [preset.N] entries."))
        return 0

    names_found: set[str] = set()
    for pid, info in sorted(presets.items(), key=lambda kv: int(kv[0])):
        meta = info["meta"]
        options = info["options"]
        meta_lines = info["meta_lines"]
        option_lines = info["option_lines"]
        assert isinstance(meta, dict) and isinstance(options, dict)
        assert isinstance(meta_lines, dict) and isinstance(option_lines, dict)
        preset_line = int(info["line"])  # type: ignore[arg-type]

        name_raw = meta.get("name")
        preset_name = _unquote(str(name_raw)) if name_raw is not None else ""
        if not preset_name:
            diags.append(ExportHygieneDiagnostic(display_rel, preset_line, "EXP001", f"preset.{pid} is missing a non-empty name."))
        else:
            names_found.add(preset_name)

        if cfg.required_exclude_tokens:
            excl_raw = meta.get("exclude_filter")
            if excl_raw is None:
                diags.append(
                    ExportHygieneDiagnostic(
                        display_rel,
                        preset_line,
                        "EXP001",
                        f"preset.{pid} ({preset_name or pid}) is missing exclude_filter.",
                    )
                )
            else:
                excl_val = _unquote(str(excl_raw))
                excl_line = int(meta_lines.get("exclude_filter", preset_line))
                for token in cfg.required_exclude_tokens:
                    if token not in excl_val:
                        diags.append(
                            ExportHygieneDiagnostic(
                                display_rel,
                                excl_line,
                                "EXP001",
                                f"preset.{pid} ({preset_name or pid}) exclude_filter is missing required token '{token}'.",
                            )
                        )

        if cfg.forbid_console_wrapper and str(options.get("debug/export_console_wrapper", "")).strip() == "1":
            line_no = int(option_lines.get("debug/export_console_wrapper", preset_line))
            diags.append(
                ExportHygieneDiagnostic(
                    display_rel,
                    line_no,
                    "EXP001",
                    f"preset.{pid} ({preset_name or pid}) enables debug/export_console_wrapper=1; set to 0 for release hygiene.",
                )
            )

        if cfg.require_company_and_copyright:
            platform_val = _unquote(str(meta.get("platform", ""))).lower()
            is_windows = "windows" in platform_val or "windows" in preset_name.lower()
            if is_windows:
                for opt_key in ("application/company_name", "application/copyright"):
                    val = _unquote(str(options.get(opt_key, ""))) if opt_key in options else ""
                    if not val:
                        diags.append(
                            ExportHygieneDiagnostic(
                                display_rel,
                                int(option_lines.get(opt_key, preset_line)),
                                "EXP001",
                                f"preset.{pid} ({preset_name or pid}) must define non-empty {opt_key}.",
                            )
                        )

    for req_name in cfg.required_presets:
        if req_name not in names_found:
            diags.append(
                ExportHygieneDiagnostic(
                    display_rel,
                    1,
                    "EXP001",
                    f"Required export preset '{req_name}' not found in '{display_rel}'.",
                )
            )
    return len(presets)


def _check_pck_file(
    root: Path,
    pck_path: Path,
    cfg: ExportHygieneConfig,
    diags: list[ExportHygieneDiagnostic],
) -> int:
    resolved_root = root.resolve()
    resolved_pck = pck_path.resolve()
    display_rel = (
        resolved_pck.relative_to(resolved_root).as_posix()
        if resolved_pck.is_relative_to(resolved_root)
        else str(pck_path)
    )
    if not resolved_pck.is_file():
        diags.append(ExportHygieneDiagnostic(display_rel, 1, "EXP003", f"Configured .pck archive not found: '{display_rel}'."))
        return 0

    pck_bytes = resolved_pck.read_bytes()
    spans = _iter_gdpc_entry_spans(pck_bytes)
    if spans is None:
        diags.append(
            ExportHygieneDiagnostic(
                display_rel,
                1,
                "EXP003",
                f"Archive '{display_rel}' is not a valid unencrypted Godot GDPC v2/v3/v4 .pck.",
            )
        )
        return 0

    for res_path, _abs_ofs, _size, _is_enc in spans:
        normalized = res_path[len("res://"):] if res_path.startswith("res://") else res_path
        for pattern in cfg.forbidden_pck_path_patterns:
            if fnmatch.fnmatchcase(res_path, pattern) or fnmatch.fnmatchcase(normalized, pattern):
                diags.append(
                    ExportHygieneDiagnostic(
                        display_rel,
                        1,
                        "EXP003",
                        f"Forbidden resource '{res_path}' matched leak pattern '{pattern}' inside '{display_rel}'.",
                    )
                )
                break

    if cfg.forbidden_pck_markers:
        leaked = [marker for marker in cfg.forbidden_pck_markers if marker and marker.encode("utf-8") in pck_bytes]
        if leaked:
            details = format_pck_leak_report(pck_bytes, leaked, _spans=spans)
            diags.append(
                ExportHygieneDiagnostic(
                    display_rel,
                    1,
                    "EXP003",
                    f"Archive '{display_rel}' leaked forbidden marker(s): {details}.",
                )
            )
    return len(spans)


_VALID_BMP_HEADER_SIZES: frozenset[int] = frozenset({40, 52, 56, 108, 124})
_VALID_BMP_BPPS: frozenset[int] = frozenset({1, 4, 8, 16, 24, 32})
_VALID_PNG_BIT_DEPTHS: frozenset[int] = frozenset({1, 2, 4, 8, 16})
_VALID_PNG_COLOR_TYPES: frozenset[int] = frozenset({0, 2, 3, 4, 6})


def _parse_ico_png_frame(payload: bytes) -> tuple[int, int] | None:
    if len(payload) < 33 or payload[:8] != _PNG_SIG:
        return None
    pos = 8
    png_w = png_h = 0
    seen_ihdr = seen_idat = seen_iend = False
    while pos + 12 <= len(payload):
        chunk_len = struct.unpack_from(">I", payload, pos)[0]
        chunk_type = payload[pos + 4 : pos + 8]
        data_start = pos + 8
        data_end = data_start + chunk_len
        if data_end + 4 > len(payload):
            return None
        if chunk_type == b"IHDR":
            if seen_ihdr or chunk_len != 13:
                return None
            png_w, png_h, bit_depth, color_type = struct.unpack_from(">IIBB", payload, data_start)
            if png_w <= 0 or png_h <= 0 or bit_depth not in _VALID_PNG_BIT_DEPTHS or color_type not in _VALID_PNG_COLOR_TYPES:
                return None
            seen_ihdr = True
        elif chunk_type == b"IDAT":
            if not seen_ihdr:
                return None
            seen_idat = True
        elif chunk_type == b"IEND":
            if chunk_len != 0 or not seen_ihdr:
                return None
            seen_iend = True
            break
        pos = data_end + 4
    if not (seen_ihdr and seen_idat and seen_iend):
        return None
    return int(png_w), int(png_h)


def _parse_ico_bmp_frame(payload: bytes) -> tuple[int, int] | None:
    if len(payload) < 40:
        return None
    bi_size, bi_width, bi_height, bi_planes, bi_bpp, bi_compression = struct.unpack_from("<IiiHHI", payload, 0)
    if bi_size not in _VALID_BMP_HEADER_SIZES or bi_size > len(payload):
        return None
    if bi_width <= 0 or bi_height == 0 or (abs(bi_height) % 2) != 0:
        return None
    if bi_planes != 1 or bi_bpp not in _VALID_BMP_BPPS:
        return None
    frame_h = abs(bi_height) // 2
    if frame_h <= 0:
        return None
    if bi_compression == 0:
        # Uncompressed BI_RGB frame must hold at least the XOR pixel bitmap bytes
        xor_row_bytes = ((bi_width * bi_bpp + 31) // 32) * 4
        if len(payload) < bi_size + (xor_row_bytes * frame_h):
            return None
    return int(bi_width), int(frame_h)


def parse_ico_resolutions(ico_bytes: bytes) -> list[tuple[int, int]] | None:
    """Parse a Windows .ico binary container into ``[(width, height), ...]`` frame dimensions.

    Validates each embedded PNG or BMP/DIB frame structure and returns ``None`` when the header,
    directory span, or any frame payload is malformed, unknown, or truncated.
    """
    if len(ico_bytes) < 6:
        return None
    reserved, img_type, count = struct.unpack_from("<HHH", ico_bytes, 0)
    if reserved != 0 or img_type != 1 or count == 0:
        return None
    dir_end = 6 + count * 16
    if dir_end > len(ico_bytes):
        return None
    frames: list[tuple[int, int]] = []
    for idx in range(count):
        off = 6 + idx * 16
        _w_byte, _h_byte, _colors, _res, _planes, _bpp, size_bytes, img_offset = struct.unpack_from(
            "<BBBBHHII", ico_bytes, off
        )
        if size_bytes == 0 or img_offset < dir_end or img_offset + size_bytes > len(ico_bytes):
            return None
        payload = ico_bytes[img_offset : img_offset + size_bytes]
        dims = _parse_ico_png_frame(payload) if payload[:8] == _PNG_SIG else _parse_ico_bmp_frame(payload)
        if dims is None:
            return None
        frames.append(dims)
    return frames


def _resolve_res_path(root: Path, godot_project_dir: str, raw_val: str) -> tuple[str, Path]:
    cleaned = raw_val.strip().replace("\\", "/")
    if cleaned.startswith("res://"):
        sub = cleaned[len("res://") :].lstrip("/")
        gdir = godot_project_dir.strip().replace("\\", "/").strip("/")
        rel = f"{gdir}/{sub}" if (gdir and gdir != ".") else sub
        return rel, root / rel
    raw_path = Path(cleaned)
    if raw_path.is_absolute():
        resolved_root = root.resolve()
        resolved_target = raw_path.resolve()
        display = (
            resolved_target.relative_to(resolved_root).as_posix()
            if resolved_target.is_relative_to(resolved_root)
            else str(raw_path)
        )
        return display, raw_path
    rel = cleaned.lstrip("/")
    return rel, root / rel


def _parse_project_godot_application(project_file: Path) -> dict[str, tuple[int, str]]:
    out: dict[str, tuple[int, str]] = {}
    in_app = False
    for line_no, raw in enumerate(project_file.read_text(encoding="utf-8", errors="replace").splitlines(), start=1):
        s = raw.strip()
        if not s or s.startswith(";"):
            continue
        if s.startswith("["):
            in_app = s == "[application]"
            continue
        if in_app and "=" in s:
            k, v = s.split("=", 1)
            out[k.strip()] = (line_no, _unquote(v.strip()))
    return out


def _check_brand_icons(
    root: Path,
    cfg: ExportHygieneConfig,
    diags: list[ExportHygieneDiagnostic],
) -> int:
    should_run = bool(cfg.check_brand_icons or cfg.ico_paths or cfg.require_project_godot_icons)
    if not should_run:
        return 0

    ico_candidates: list[tuple[str, Path]] = []
    seen_icos: set[Path] = set()

    def add_ico(rel: str, path: Path) -> None:
        resolved = path.resolve()
        if resolved not in seen_icos:
            seen_icos.add(resolved)
            ico_candidates.append((rel, resolved))

    for raw_ico in cfg.ico_paths:
        rel, p = _resolve_res_path(root, cfg.godot_project_dir, raw_ico)
        add_ico(rel, p)

    # Check project.godot [application] icons when requested or when discovering brand icons
    proj_rel = f"{cfg.godot_project_dir.rstrip('/')}/project.godot"
    proj_file = root / proj_rel
    if cfg.require_project_godot_icons or cfg.check_brand_icons:
        if not proj_file.is_file():
            if cfg.require_project_godot_icons:
                diags.append(ExportHygieneDiagnostic(proj_rel, 1, "EXP004", f"Missing project.godot for brand icon check: '{proj_rel}'."))
        else:
            app_props = _parse_project_godot_application(proj_file)
            for key in ("config/icon", "config/windows_native_icon"):
                entry = app_props.get(key)
                if entry is None or not entry[1]:
                    if cfg.require_project_godot_icons:
                        diags.append(ExportHygieneDiagnostic(proj_rel, 1, "EXP004", f"project.godot [application] must define non-empty '{key}'."))
                    continue
                ln, val = entry
                if cfg.forbid_default_icon_svg and val.strip().lower() in ("res://icon.svg", "icon.svg"):
                    diags.append(ExportHygieneDiagnostic(
                        proj_rel,
                        ln,
                        "EXP004",
                        f"project.godot '{key}' still references default placeholder '{val}'; configure a custom brand icon.",
                    ))
                asset_rel, asset_path = _resolve_res_path(root, cfg.godot_project_dir, val)
                if not asset_path.is_file():
                    diags.append(ExportHygieneDiagnostic(
                        proj_rel,
                        ln,
                        "EXP004",
                        f"project.godot '{key}' references missing icon file '{asset_rel}'.",
                    ))
                elif key == "config/windows_native_icon" or asset_path.suffix.lower() == ".ico":
                    add_ico(asset_rel, asset_path)

    # Also discover application/icon from export_presets.cfg Windows presets when check_brand_icons is active
    if cfg.check_brand_icons and not cfg.ico_paths:
        rel_presets = cfg.presets_path or f"{cfg.godot_project_dir.rstrip('/')}/export_presets.cfg"
        presets_file = Path(rel_presets) if Path(rel_presets).is_absolute() else (root / rel_presets)
        if presets_file.is_file():
            presets = _parse_export_presets(presets_file.read_text(encoding="utf-8", errors="replace"))
            for info in presets.values():
                opts = info.get("options")
                if isinstance(opts, dict) and "application/icon" in opts:
                    raw_val = _unquote(str(opts["application/icon"]))
                    if raw_val.lower().endswith(".ico"):
                        asset_rel, asset_path = _resolve_res_path(root, cfg.godot_project_dir, raw_val)
                        add_ico(asset_rel, asset_path)

    checked_icos = 0
    for rel, ico_path in ico_candidates:
        if not ico_path.is_file():
            diags.append(ExportHygieneDiagnostic(rel, 1, "EXP004", f"Configured Windows .ico file not found: '{rel}'."))
            continue
        checked_icos += 1
        frames = parse_ico_resolutions(ico_path.read_bytes())
        if frames is None:
            diags.append(ExportHygieneDiagnostic(rel, 1, "EXP004", f"Invalid or truncated Windows .ico binary header: '{rel}'."))
            continue
        found_square = {w for w, h in frames if w == h}
        missing = [s for s in cfg.required_ico_sizes if s not in found_square]
        if missing:
            dims_str = ", ".join(f"{w}x{h}" for w, h in frames)
            diags.append(ExportHygieneDiagnostic(
                rel,
                1,
                "EXP004",
                f"Windows .ico '{rel}' is missing required frame resolution(s) {missing} (found: {dims_str}).",
            ))
    return checked_icos


def check_export_hygiene(
    root: Path,
    config: ExportHygieneConfig | None = None,
) -> tuple[list[ExportHygieneDiagnostic], dict[str, int]]:
    """Run EXP001 (export_presets.cfg), EXP002 (artifacts), EXP003 (GDPC .pck), and optional EXP004 (.ico/brand icons)."""
    cfg = config or ExportHygieneConfig()
    resolved_root = root.resolve()
    diags: list[ExportHygieneDiagnostic] = []

    presets_checked = _check_export_presets(resolved_root, cfg, diags)

    artifact_dirs_scanned = 0
    discovered_pcks: list[Path] = []
    seen_pcks: set[Path] = set()

    for rel_dir in cfg.artifact_dirs:
        art_dir = Path(rel_dir) if Path(rel_dir).is_absolute() else (resolved_root / rel_dir)
        if not art_dir.is_dir():
            resolved_art = art_dir.resolve()
            display_dir = (
                resolved_art.relative_to(resolved_root).as_posix()
                if resolved_art.is_relative_to(resolved_root)
                else str(rel_dir)
            )
            diags.append(
                ExportHygieneDiagnostic(
                    display_dir,
                    1,
                    "EXP002",
                    f"Configured export artifact directory not found: '{display_dir}'.",
                )
            )
            continue
        artifact_dirs_scanned += 1
        leaks = export_mod.find_forbidden_export_artifacts(
            art_dir,
            forbidden_suffixes=cfg.forbidden_suffixes,
            forbidden_filenames=cfg.forbidden_filenames,
            forbidden_rel_suffixes=cfg.forbidden_rel_suffixes,
            recursive=True,
        )
        prefix = (
            art_dir.resolve().relative_to(resolved_root).as_posix()
            if art_dir.resolve().is_relative_to(resolved_root)
            else str(art_dir)
        )
        for leak in leaks:
            diags.append(
                ExportHygieneDiagnostic(
                    f"{prefix}/{leak}" if prefix and prefix != "." else leak,
                    1,
                    "EXP002",
                    f"Forbidden export artifact leaked in output directory: '{leak}'.",
                )
            )
        if cfg.scan_artifact_pcks:
            for pck in sorted(art_dir.rglob("*.pck")):
                resolved = pck.resolve()
                if resolved not in seen_pcks:
                    seen_pcks.add(resolved)
                    discovered_pcks.append(resolved)

    for rel_pck in cfg.pck_paths:
        pck = Path(rel_pck) if Path(rel_pck).is_absolute() else (resolved_root / rel_pck)
        resolved = pck.resolve()
        if resolved not in seen_pcks:
            seen_pcks.add(resolved)
            discovered_pcks.append(resolved)

    pck_entries_scanned = 0
    for pck in discovered_pcks:
        pck_entries_scanned += _check_pck_file(resolved_root, pck, cfg, diags)

    icos_checked = _check_brand_icons(resolved_root, cfg, diags)

    diags = sorted(set(diags), key=lambda d: (d.path, d.line, d.code, d.message))
    stats = {
        "presetsChecked": presets_checked,
        "artifactDirsScanned": artifact_dirs_scanned,
        "pckArchivesScanned": len(discovered_pcks),
        "pckEntriesScanned": pck_entries_scanned,
        "icoFilesChecked": icos_checked,
    }
    return diags, stats


def cli_main(argv: list[str] | None = None) -> int:
    """CLI entrypoint for pure-stdlib export hygiene checks."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path.cwd(), help="Repository root directory.")
    parser.add_argument("--presets", default=None, help="Path to export_presets.cfg (default: game/export_presets.cfg).")
    parser.add_argument("--require-preset", action="append", dest="required_presets", default=None)
    parser.add_argument("--require-exclude", action="append", dest="required_exclude_tokens", default=None)
    parser.add_argument("--forbid-console-wrapper", action="store_true")
    parser.add_argument("--require-company-and-copyright", action="store_true")
    parser.add_argument("--artifact-dir", action="append", dest="artifact_dirs", default=None)
    parser.add_argument("--pck", action="append", dest="pck_paths", default=None)
    parser.add_argument("--forbidden-marker", action="append", dest="forbidden_pck_markers", default=None)
    parser.add_argument("--forbidden-pck-pattern", action="append", dest="forbidden_pck_path_patterns", default=None)
    parser.add_argument("--json", action="store_true")
    args = parser.parse_args(argv)

    cfg = ExportHygieneConfig(
        presets_path=args.presets,
        required_presets=tuple(args.required_presets or ()),
        required_exclude_tokens=tuple(args.required_exclude_tokens or ()),
        forbid_console_wrapper=args.forbid_console_wrapper,
        require_company_and_copyright=args.require_company_and_copyright,
        artifact_dirs=tuple(args.artifact_dirs or ()),
        pck_paths=tuple(args.pck_paths or ()),
        forbidden_pck_markers=tuple(args.forbidden_pck_markers or ()),
        forbidden_pck_path_patterns=tuple(args.forbidden_pck_path_patterns or ()),
    )
    diags, stats = check_export_hygiene(args.root.resolve(), cfg)
    if args.json:
        print(json.dumps({
            "verdict": "pass" if not diags else "fail",
            "stats": stats,
            "diagnostics": [
                {"path": d.path, "line": d.line, "code": d.code, "message": d.message}
                for d in diags
            ],
        }, indent=2, ensure_ascii=False))
    else:
        for d in diags:
            print(f"{d.path}:{d.line}:1: {d.code} {d.message}", file=sys.stderr)
        print(
            f"ExportHygiene: {stats['presetsChecked']} preset(s), {stats['artifactDirsScanned']} artifact dir(s), "
            f"{stats['pckArchivesScanned']} .pck archive(s), {len(diags)} violation(s)."
        )
    return 0 if not diags else 1
