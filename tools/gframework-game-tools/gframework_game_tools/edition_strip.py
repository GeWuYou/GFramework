# Copyright (c) 2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Policy-free build-time allowlist stripper for JSON, .po catalogs, and Godot GDPC .pck archives."""
from __future__ import annotations

import argparse
from collections.abc import Collection, Mapping, Sequence
from dataclasses import dataclass
import fnmatch
import hashlib
import json
from pathlib import Path
import struct
import sys

from .po_codec import parse_po_file, render_po_file

PCK_MAGIC = b"GDPC"
PCK_HEADER_RESERVED_INTS = 16


@dataclass(frozen=True)
class JsonStripRule:
    """Allowlist/denylist filter specification for a single relative JSON document."""

    rel_path: str
    allowed_keys: tuple[str, ...] = ()
    denied_keys: tuple[str, ...] = ()
    list_field: str | None = None
    id_field: str = "id"
    allowed_ids: tuple[str, ...] = ()
    denied_ids: tuple[str, ...] = ()


@dataclass(frozen=True)
class PoStripRule:
    """Allowlist/denylist filter specification for a GNU gettext .po catalog."""

    rel_path: str
    allowed_keys: tuple[str, ...] = ()
    allowed_prefixes: tuple[str, ...] = ()
    denied_prefixes: tuple[str, ...] = ()


@dataclass(frozen=True)
class PckStripRule:
    """Allowlist/denylist glob filter specification for a Godot GDPC .pck archive."""

    rel_path: str
    allowed_patterns: tuple[str, ...] = ()
    denied_patterns: tuple[str, ...] = ()


@dataclass(frozen=True)
class EditionStripConfig:
    """Generic build-time edition stripping rules (zero game-specific policy hardcoded)."""

    json_rules: tuple[JsonStripRule, ...] = ()
    po_rules: tuple[PoStripRule, ...] = ()
    pck_rules: tuple[PckStripRule, ...] = ()


def _matches_any(value: str, patterns: Sequence[str]) -> bool:
    return any(fnmatch.fnmatchcase(value, pat) for pat in patterns)


def strip_json_document(
    data: object,
    *,
    allowed_keys: Collection[str] | None = None,
    denied_keys: Collection[str] | None = None,
    list_field: str | None = None,
    id_field: str = "id",
    allowed_ids: Collection[str] | None = None,
    denied_ids: Collection[str] | None = None,
) -> tuple[object, dict[str, int]]:
    """Filter a JSON dict or list by explicit allowlist/denylist keys and/or item IDs."""
    kept = 0
    removed = 0
    allowed_key_set = set(allowed_keys) if allowed_keys else None
    denied_key_set = set(denied_keys) if denied_keys else set()
    allowed_id_set = set(allowed_ids) if allowed_ids else None
    denied_id_set = set(denied_ids) if denied_ids else set()

    def filter_list(items: list[object]) -> list[object]:
        nonlocal kept, removed
        out: list[object] = []
        for item in items:
            if isinstance(item, dict) and id_field in item:
                item_id = str(item[id_field])
                if allowed_id_set is not None and item_id not in allowed_id_set:
                    removed += 1
                    continue
                if item_id in denied_id_set:
                    removed += 1
                    continue
            kept += 1
            out.append(item)
        return out

    if isinstance(data, dict):
        result: dict[str, object] = {}
        for k, v in data.items():
            if allowed_key_set is not None and k not in allowed_key_set:
                removed += 1
                continue
            if k in denied_key_set:
                removed += 1
                continue
            if list_field is not None and k == list_field and isinstance(v, list):
                result[k] = filter_list(v)
            else:
                kept += 1
                result[k] = v
        return result, {"kept": kept, "removed": removed}

    if isinstance(data, list):
        return filter_list(data), {"kept": kept, "removed": removed}

    return data, {"kept": 1, "removed": 0}


def _resolve_contained_path(base_dir: Path, rel_path: str, *, label: str) -> Path:
    if not isinstance(rel_path, str) or not rel_path.strip():
        raise ValueError(f"{label} must be a non-empty relative path.")
    normalized = rel_path.replace("\\", "/")
    raw_path = Path(normalized)
    if raw_path.is_absolute() or (len(normalized) >= 2 and normalized[1] == ":"):
        raise ValueError(f"{label} '{rel_path}' must be relative, not absolute.")
    if any(part == ".." for part in raw_path.parts):
        raise ValueError(f"{label} '{rel_path}' cannot contain parent directory traversal ('..').")
    resolved_base = base_dir.resolve()
    resolved_target = (resolved_base / raw_path).resolve()
    try:
        resolved_target.relative_to(resolved_base)
    except ValueError as exc:
        raise ValueError(f"{label} '{rel_path}' escapes base directory '{resolved_base}'.") from exc
    if resolved_target == resolved_base:
        raise ValueError(f"{label} '{rel_path}' must target a file inside '{resolved_base}'.")
    return resolved_target


def _is_fatal_po_diagnostic(diag: object) -> bool:
    """Return True for syntax or unsupported gettext directives that prevent safe plain-entry rewriting."""
    code = getattr(diag, "code", "")
    message = getattr(diag, "message", "")
    if code == "L10N007":
        return True
    if message == "Duplicate catalog header.":
        return True
    if message.startswith("Expected msgid, msgstr or a quoted continuation"):
        return True
    return False


def strip_po_file(
    src: Path,
    dst: Path,
    *,
    allowed_keys: Collection[str] | None = None,
    allowed_prefixes: Sequence[str] = (),
    denied_prefixes: Sequence[str] = (),
    locale: str = "",
) -> dict[str, int]:
    """Filter entries in a .po file using key/prefix allowlists and write canonical UTF-8 output."""
    if src.resolve() == dst.resolve():
        raise ValueError(f"Output path '{dst}' would overwrite source catalog '{src}'.")
    parsed = parse_po_file(src, src.name, locale)
    if not locale and parsed.language:
        parsed = parse_po_file(src, src.name, parsed.language)

    # 仅阻断会破坏安全重写的语法错误与不受支持的 gettext 特性（如 msgctxt/msgid_plural），
    # 允许包含空白译文（有效纯 msgid/msgstr 条目）的目录继续按白名单裁剪。
    fatal_diags = [diag for diag in parsed.diagnostics if _is_fatal_po_diagnostic(diag)]
    if fatal_diags:
        details = "; ".join(diag.format_line() for diag in fatal_diags)
        raise ValueError(
            f"Refusing to rewrite unsupported or invalid .po catalog '{src}' "
            f"(only plain msgid/msgstr catalogs are supported): {details}"
        )

    allowed_key_set = set(allowed_keys) if allowed_keys else set()
    has_allowlist = bool(allowed_key_set or allowed_prefixes)

    kept_entries = []
    removed = 0
    for entry in parsed.entries:
        if has_allowlist:
            matched = entry.key in allowed_key_set or any(entry.key.startswith(p) for p in allowed_prefixes)
            if not matched:
                removed += 1
                continue
        if any(entry.key.startswith(p) for p in denied_prefixes):
            removed += 1
            continue
        kept_entries.append(entry)

    fuzzy_kept = [entry for entry in kept_entries if entry.fuzzy]
    if fuzzy_kept:
        keys = ", ".join(f"{entry.key!r} (line {entry.line})" for entry in fuzzy_kept)
        raise ValueError(
            f"Refusing to rewrite .po catalog '{src}' with kept fuzzy translation(s) "
            f"(would drop '#, fuzzy' markers): {keys}"
        )

    dst.parent.mkdir(parents=True, exist_ok=True)
    effective_locale = parsed.language or locale or "en"
    plural_forms = ""
    if parsed.header:
        for line in parsed.header.splitlines():
            if line.lower().startswith("plural-forms:"):
                plural_forms = line.split(":", 1)[1].strip()
                break
    rendered = render_po_file(
        effective_locale,
        plural_forms,
        ((entry.key, entry.value) for entry in kept_entries),
    )
    dst.write_text(rendered, encoding="utf-8", newline="\n")
    return {"kept": len(kept_entries), "removed": removed}


@dataclass(frozen=True)
class _PckHeader:
    pack_version: int
    engine_major: int
    engine_minor: int
    engine_patch: int
    flags: int
    file_base: int


@dataclass(frozen=True)
class _PckEntry:
    path: str
    data: bytes
    md5: bytes
    flags: int


def _read_pck(path: Path) -> tuple[_PckHeader, list[_PckEntry]]:
    blob = path.read_bytes()
    if len(blob) < 20 or blob[:4] != PCK_MAGIC:
        raise ValueError(f"'{path}' is not a valid Godot GDPC .pck archive.")
    pack_version, maj, minor, patch = struct.unpack_from("<4I", blob, 4)
    if pack_version not in (2, 3, 4):
        raise ValueError(f"Unsupported Godot PCK format version {pack_version} (expected 2, 3, or 4).")

    pos = 20
    flags, file_base = struct.unpack_from("<IQ", blob, pos)
    if flags & 1:
        raise ValueError(f"Encrypted Godot PCK directories are not supported: '{path}'.")
    pos += 12
    if pack_version >= 3:
        dir_offset = struct.unpack_from("<Q", blob, pos)[0]
        pos = dir_offset
    else:
        pos += PCK_HEADER_RESERVED_INTS * 4

    file_count = struct.unpack_from("<I", blob, pos)[0]
    pos += 4

    entries: list[_PckEntry] = []
    for _ in range(file_count):
        path_len = struct.unpack_from("<I", blob, pos)[0]
        pos += 4
        raw_name = blob[pos:pos + path_len]
        pos += path_len
        entry_path = raw_name.rstrip(b"\x00").decode("utf-8")
        rel_offset, size = struct.unpack_from("<QQ", blob, pos)
        pos += 16
        md5 = blob[pos:pos + 16]
        pos += 16
        entry_flags = struct.unpack_from("<I", blob, pos)[0]
        pos += 4

        abs_offset = file_base + rel_offset
        if abs_offset + size > len(blob):
            raise ValueError(f"PCK entry '{entry_path}' exceeds archive bounds.")
        entries.append(_PckEntry(entry_path, blob[abs_offset:abs_offset + size], md5, entry_flags))

    header = _PckHeader(pack_version, maj, minor, patch, flags, file_base)
    return header, entries


def _align(value: int, alignment: int = 32) -> int:
    rem = value % alignment
    return value if rem == 0 else value + (alignment - rem)


def _write_pck(dst: Path, header: _PckHeader, entries: Sequence[_PckEntry]) -> None:
    # Always emit standard PCK v2 layout (header -> directory -> aligned data) compatible with Godot 4.x.
    encoded_names = []
    for entry in entries:
        raw = entry.path.encode("utf-8")
        padded_len = _align(len(raw), 4)
        encoded_names.append(raw + b"\x00" * (padded_len - len(raw)))

    header_size = 4 + 16 + 12 + (PCK_HEADER_RESERVED_INTS * 4)
    dir_size = 4 + sum(4 + len(name) + 16 + 16 + 4 for name in encoded_names)
    file_base = _align(header_size + dir_size, 32)

    data_chunks: list[bytes] = []
    offsets: list[int] = []
    cursor = 0
    for entry in entries:
        aligned_cursor = _align(cursor, 32)
        if aligned_cursor > cursor:
            data_chunks.append(b"\x00" * (aligned_cursor - cursor))
            cursor = aligned_cursor
        offsets.append(cursor)
        data_chunks.append(entry.data)
        cursor += len(entry.data)

    out = bytearray()
    out.extend(PCK_MAGIC)
    out.extend(struct.pack("<4I", 2, header.engine_major, header.engine_minor, header.engine_patch))
    # 清除独立归档无需的 PACK_REL_FILEBASE 标志位，输出标准 Godot 4 兼容 PCK v2 布局。
    out.extend(struct.pack("<IQ", header.flags & ~2, file_base))
    out.extend(b"\x00" * (PCK_HEADER_RESERVED_INTS * 4))
    out.extend(struct.pack("<I", len(entries)))

    for entry, enc_name, rel_offset in zip(entries, encoded_names, offsets):
        md5 = entry.md5 if len(entry.md5) == 16 else hashlib.md5(entry.data).digest()
        out.extend(struct.pack("<I", len(enc_name)))
        out.extend(enc_name)
        out.extend(struct.pack("<QQ", rel_offset, len(entry.data)))
        out.extend(md5)
        out.extend(struct.pack("<I", entry.flags))

    if len(out) < file_base:
        out.extend(b"\x00" * (file_base - len(out)))
    for chunk in data_chunks:
        out.extend(chunk)

    dst.parent.mkdir(parents=True, exist_ok=True)
    dst.write_bytes(bytes(out))


def create_pck_archive(
    dst: Path,
    files: Mapping[str, bytes],
    *,
    engine_version: tuple[int, int, int] = (4, 8, 0),
) -> None:
    """Create a valid Godot GDPC v2 .pck archive from a mapping of virtual paths to raw bytes."""
    header = _PckHeader(2, engine_version[0], engine_version[1], engine_version[2], 0, 0)
    entries = [
        _PckEntry(path=k, data=v, md5=hashlib.md5(v).digest(), flags=0)
        for k, v in sorted(files.items())
    ]
    _write_pck(dst, header, entries)


def list_pck_entries(src: Path) -> list[str]:
    """List virtual file paths stored inside a Godot GDPC .pck archive."""
    _, entries = _read_pck(src)
    return [e.path for e in entries]


def strip_pck_archive(
    src: Path,
    dst: Path,
    *,
    allowed_patterns: Sequence[str] = (),
    denied_patterns: Sequence[str] = (),
) -> dict[str, int]:
    """Repack a Godot GDPC .pck archive keeping only entries matching the allowlist and excluding denylist matches."""
    if src.resolve() == dst.resolve():
        raise ValueError(f"Output path '{dst}' would overwrite source archive '{src}'.")
    header, entries = _read_pck(src)
    kept: list[_PckEntry] = []
    removed = 0
    for entry in entries:
        normalized = entry.path[len("res://"):] if entry.path.startswith("res://") else entry.path
        if allowed_patterns and not (_matches_any(entry.path, allowed_patterns) or _matches_any(normalized, allowed_patterns)):
            removed += 1
            continue
        if denied_patterns and (_matches_any(entry.path, denied_patterns) or _matches_any(normalized, denied_patterns)):
            removed += 1
            continue
        kept.append(entry)

    _write_pck(dst, header, kept)
    return {"kept": len(kept), "removed": removed}


def apply_edition_strip(
    root: Path,
    output_dir: Path,
    config: EditionStripConfig,
) -> dict[str, object]:
    """Apply configured JSON, .po, and .pck allowlist strip rules from ``root`` into ``output_dir``."""
    resolved_root = root.resolve()
    resolved_out = output_dir.resolve()
    results: dict[str, dict[str, int]] = {}

    for rule in config.json_rules:
        src = _resolve_contained_path(resolved_root, rule.rel_path, label="JSON rule rel_path")
        dst = _resolve_contained_path(resolved_out, rule.rel_path, label="JSON rule rel_path")
        if dst == src:
            raise ValueError(f"Output path '{dst}' would overwrite source file '{src}'.")
        raw = json.loads(src.read_text(encoding="utf-8"))
        filtered, stats = strip_json_document(
            raw,
            allowed_keys=rule.allowed_keys or None,
            denied_keys=rule.denied_keys or None,
            list_field=rule.list_field,
            id_field=rule.id_field,
            allowed_ids=rule.allowed_ids or None,
            denied_ids=rule.denied_ids or None,
        )
        dst.parent.mkdir(parents=True, exist_ok=True)
        dst.write_text(json.dumps(filtered, indent=2, ensure_ascii=False) + "\n", encoding="utf-8", newline="\n")
        results[rule.rel_path] = stats

    for rule in config.po_rules:
        src = _resolve_contained_path(resolved_root, rule.rel_path, label="PO rule rel_path")
        dst = _resolve_contained_path(resolved_out, rule.rel_path, label="PO rule rel_path")
        if dst == src:
            raise ValueError(f"Output path '{dst}' would overwrite source file '{src}'.")
        results[rule.rel_path] = strip_po_file(
            src,
            dst,
            allowed_keys=rule.allowed_keys or None,
            allowed_prefixes=rule.allowed_prefixes,
            denied_prefixes=rule.denied_prefixes,
        )

    for rule in config.pck_rules:
        src = _resolve_contained_path(resolved_root, rule.rel_path, label="PCK rule rel_path")
        dst = _resolve_contained_path(resolved_out, rule.rel_path, label="PCK rule rel_path")
        if dst == src:
            raise ValueError(f"Output path '{dst}' would overwrite source file '{src}'.")
        results[rule.rel_path] = strip_pck_archive(
            src,
            dst,
            allowed_patterns=rule.allowed_patterns,
            denied_patterns=rule.denied_patterns,
        )

    return {
        "filesProcessed": len(results),
        "files": results,
    }


_CONFIG_ROOT_ALLOWED_KEYS = frozenset({"json_rules", "po_rules", "pck_rules"})
_JSON_RULE_ALLOWED_KEYS = frozenset({
    "rel_path",
    "allowed_keys",
    "denied_keys",
    "list_field",
    "id_field",
    "allowed_ids",
    "denied_ids",
})
_PO_RULE_ALLOWED_KEYS = frozenset({
    "rel_path",
    "allowed_keys",
    "allowed_prefixes",
    "denied_prefixes",
})
_PCK_RULE_ALLOWED_KEYS = frozenset({
    "rel_path",
    "allowed_patterns",
    "denied_patterns",
})


def _validate_rule_mapping(item: object, allowed_keys: frozenset[str], label: str) -> Mapping[str, object]:
    if not isinstance(item, Mapping):
        raise ValueError(f"{label} must be a JSON object.")
    unknown = sorted(set(item) - allowed_keys)
    if unknown:
        raise ValueError(f"Unsupported key(s) in {label}: {', '.join(unknown)}.")
    if "rel_path" not in item or not isinstance(item["rel_path"], str) or not item["rel_path"].strip():
        raise ValueError(f"{label} requires a non-empty string 'rel_path'.")
    return item


def _load_config(config_path: Path) -> EditionStripConfig:
    raw = json.loads(config_path.read_text(encoding="utf-8"))
    if not isinstance(raw, dict):
        raise ValueError("EditionStripConfig JSON root must be an object.")
    unknown_root = sorted(set(raw) - _CONFIG_ROOT_ALLOWED_KEYS)
    if unknown_root:
        raise ValueError(f"Unsupported key(s) in EditionStripConfig root: {', '.join(unknown_root)}.")

    raw_json_rules = raw.get("json_rules", ())
    if not isinstance(raw_json_rules, (list, tuple)):
        raise ValueError("EditionStripConfig field 'json_rules' must be a list.")
    json_rules_list: list[JsonStripRule] = []
    for idx, item in enumerate(raw_json_rules):
        rule = _validate_rule_mapping(item, _JSON_RULE_ALLOWED_KEYS, f"json_rules[{idx}]")
        json_rules_list.append(
            JsonStripRule(
                rel_path=str(rule["rel_path"]),
                allowed_keys=tuple(rule.get("allowed_keys", ())),  # type: ignore[arg-type]
                denied_keys=tuple(rule.get("denied_keys", ())),  # type: ignore[arg-type]
                list_field=rule.get("list_field"),  # type: ignore[arg-type]
                id_field=str(rule.get("id_field", "id")),
                allowed_ids=tuple(rule.get("allowed_ids", ())),  # type: ignore[arg-type]
                denied_ids=tuple(rule.get("denied_ids", ())),  # type: ignore[arg-type]
            )
        )

    raw_po_rules = raw.get("po_rules", ())
    if not isinstance(raw_po_rules, (list, tuple)):
        raise ValueError("EditionStripConfig field 'po_rules' must be a list.")
    po_rules_list: list[PoStripRule] = []
    for idx, item in enumerate(raw_po_rules):
        rule = _validate_rule_mapping(item, _PO_RULE_ALLOWED_KEYS, f"po_rules[{idx}]")
        po_rules_list.append(
            PoStripRule(
                rel_path=str(rule["rel_path"]),
                allowed_keys=tuple(rule.get("allowed_keys", ())),  # type: ignore[arg-type]
                allowed_prefixes=tuple(rule.get("allowed_prefixes", ())),  # type: ignore[arg-type]
                denied_prefixes=tuple(rule.get("denied_prefixes", ())),  # type: ignore[arg-type]
            )
        )

    raw_pck_rules = raw.get("pck_rules", ())
    if not isinstance(raw_pck_rules, (list, tuple)):
        raise ValueError("EditionStripConfig field 'pck_rules' must be a list.")
    pck_rules_list: list[PckStripRule] = []
    for idx, item in enumerate(raw_pck_rules):
        rule = _validate_rule_mapping(item, _PCK_RULE_ALLOWED_KEYS, f"pck_rules[{idx}]")
        pck_rules_list.append(
            PckStripRule(
                rel_path=str(rule["rel_path"]),
                allowed_patterns=tuple(rule.get("allowed_patterns", ())),  # type: ignore[arg-type]
                denied_patterns=tuple(rule.get("denied_patterns", ())),  # type: ignore[arg-type]
            )
        )

    return EditionStripConfig(
        json_rules=tuple(json_rules_list),
        po_rules=tuple(po_rules_list),
        pck_rules=tuple(pck_rules_list),
    )


def cli_main(argv: list[str] | None = None) -> int:
    """CLI entrypoint for generic build-time JSON/.po/.pck allowlist stripping."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path.cwd(), help="Input root directory.")
    parser.add_argument("--out-dir", type=Path, required=True, help="Output directory for stripped artifacts.")
    parser.add_argument("--config", type=Path, required=True, help="JSON edition strip policy file.")
    parser.add_argument("--json", action="store_true", help="Emit structured JSON summary.")
    args = parser.parse_args(argv)

    try:
        cfg = _load_config(args.config)
        summary = apply_edition_strip(args.root.resolve(), args.out_dir.resolve(), cfg)
    except (FileNotFoundError, KeyError, OSError, TypeError, ValueError, json.JSONDecodeError) as exc:
        if args.json:
            print(json.dumps({"verdict": "fail", "error": str(exc)}, indent=2, ensure_ascii=False))
        else:
            print(f"EditionStrip error: {exc}", file=sys.stderr)
        return 1

    if args.json:
        print(json.dumps({"verdict": "pass", **summary}, indent=2, ensure_ascii=False))
    else:
        print(f"EditionStrip: processed {summary['filesProcessed']} file(s) into {args.out_dir}.")
    return 0
