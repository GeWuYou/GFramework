# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Pure-Python GNU gettext (.po) parser, canonical serializer, and .NET format validator."""
from __future__ import annotations

from collections.abc import Iterable
from dataclasses import dataclass
import json
from pathlib import Path


@dataclass(frozen=True, order=True)
class LocalizationDiagnostic:
    """Single actionable localization diagnostic bound to a repository-relative location."""

    file: str
    line: int
    column: int
    code: str
    message: str

    def format_line(self) -> str:
        """Render the diagnostic in standard compiler-like file:line:col format."""
        return f"{self.file}:{self.line}:{self.column}: {self.code} {self.message}"


@dataclass(frozen=True)
class PoEntry:
    """Single translated message entry parsed from a GNU gettext .po file."""

    key: str
    value: str
    line: int
    fuzzy: bool = False


@dataclass(frozen=True)
class PoFile:
    """Parsed GNU gettext .po file with header metadata, entries, and syntax diagnostics."""

    path: Path
    rel_path: str
    header: str | None
    language: str | None
    entries: tuple[PoEntry, ...]
    diagnostics: tuple[LocalizationDiagnostic, ...]


_SIMPLE_ESCAPES: dict[str, str] = {
    '"': '"',
    "'": "'",
    "\\": "\\",
    "n": "\n",
    "r": "\r",
    "t": "\t",
    "a": "\a",
    "b": "\b",
    "f": "\f",
    "v": "\v",
    "0": "\0",
}
_DOTNET_FORMAT_SCAN_LIMIT = 1_000_000


def _scan_dotnet_number(template: str, pos: int) -> tuple[int, int] | None:
    """Scan an ASCII index/width matching .NET ValueStringBuilder.AppendFormatHelper."""
    length = len(template)
    if pos >= length or not ("0" <= template[pos] <= "9"):
        return None
    value = ord(template[pos]) - ord("0")
    pos += 1
    while pos < length and "0" <= template[pos] <= "9" and value < _DOTNET_FORMAT_SCAN_LIMIT:
        value = value * 10 + (ord(template[pos]) - ord("0"))
        pos += 1
    return value, pos


def utf16_ordinal_key(text: str) -> bytes:
    """Return a sort key matching .NET StringComparer.Ordinal (UTF-16 code unit order)."""
    return text.encode("utf-16-be")


def has_han(text: str) -> bool:
    """Return True if text contains any CJK Unified Ideograph code point."""
    for ch in text:
        code = ord(ch)
        if 0x3400 <= code <= 0x9FFF or 0xF900 <= code <= 0xFAFF or 0x20000 <= code <= 0x323AF:
            return True
    return False


def parse_dotnet_format(template: str) -> tuple[int, tuple[int, ...]] | None:
    """Validate .NET CompositeFormat placeholders and return (arity, sorted_unique_indices).

    Returns None when the template contains unescaped lone braces or malformed placeholders.
    """
    indices: set[int] = set()
    pos = 0
    length = len(template)
    while pos < length:
        ch = template[pos]
        if ch == "{":
            if pos + 1 < length and template[pos + 1] == "{":
                pos += 2
                continue
            pos += 1
            scanned_index = _scan_dotnet_number(template, pos)
            if scanned_index is None:
                return None
            index, pos = scanned_index
            while pos < length and template[pos] == " ":
                pos += 1
            if pos < length and template[pos] == ",":
                pos += 1
                while pos < length and template[pos] == " ":
                    pos += 1
                if pos < length and template[pos] == "-":
                    pos += 1
                scanned_align = _scan_dotnet_number(template, pos)
                if scanned_align is None:
                    return None
                _, pos = scanned_align
                while pos < length and template[pos] == " ":
                    pos += 1
            if pos < length and template[pos] == ":":
                pos += 1
                while pos < length and template[pos] != "}":
                    if template[pos] == "{":
                        return None
                    pos += 1
            if pos >= length or template[pos] != "}":
                return None
            indices.add(index)
            pos += 1
        elif ch == "}":
            if pos + 1 < length and template[pos + 1] == "}":
                pos += 2
                continue
            return None
        else:
            pos += 1
    ordered = tuple(sorted(indices))
    arity = (ordered[-1] + 1) if ordered else 0
    return arity, ordered


def _unescape_po_literal(raw: str) -> str | None:
    """Decode one quoted PO string literal with C/gettext and Unicode escape validation.

    Supports ``_SIMPLE_ESCAPES`` (including ``\\'`` and ``\\0``), ``\\uXXXX`` (combining valid
    UTF-16 high/low surrogate pairs into one Unicode scalar and rejecting lone/malformed
    surrogates), and ``\\UXXXXXXXX`` (rejecting surrogate and out-of-range code points).
    Returns ``None`` on missing outer quotes, unescaped inner quotes, truncated escapes, or
    unknown escape sequences.
    """
    if len(raw) < 2 or raw[0] != '"' or raw[-1] != '"':
        return None
    out: list[str] = []
    pos = 1
    end = len(raw) - 1
    while pos < end:
        ch = raw[pos]
        if ch == '"':
            return None
        if ch != "\\":
            out.append(ch)
            pos += 1
            continue
        pos += 1
        if pos >= end:
            return None
        esc = raw[pos]
        if esc in _SIMPLE_ESCAPES:
            out.append(_SIMPLE_ESCAPES[esc])
            pos += 1
        elif esc == "u":
            hex_part = raw[pos + 1:pos + 5]
            if len(hex_part) != 4:
                return None
            try:
                code = int(hex_part, 16)
            except ValueError:
                return None
            pos += 5
            if 0xD800 <= code <= 0xDBFF:
                if pos + 6 > end or raw[pos:pos + 2] != "\\u":
                    return None
                try:
                    low = int(raw[pos + 2:pos + 6], 16)
                except ValueError:
                    return None
                if not (0xDC00 <= low <= 0xDFFF):
                    return None
                out.append(chr(0x10000 + ((code - 0xD800) << 10) + (low - 0xDC00)))
                pos += 6
            elif 0xDC00 <= code <= 0xDFFF:
                return None
            else:
                out.append(chr(code))
        elif esc == "U":
            hex_part = raw[pos + 1:pos + 9]
            if len(hex_part) != 8:
                return None
            try:
                code = int(hex_part, 16)
                if 0xD800 <= code <= 0xDFFF:
                    return None
                out.append(chr(code))
            except ValueError:
                return None
            pos += 9
        else:
            return None
    return "".join(out)


def _decode_quoted(raw: str, rel_path: str, line_no: int, diagnostics: list[LocalizationDiagnostic]) -> str | None:
    decoded = _unescape_po_literal(raw.strip())
    if decoded is None:
        diagnostics.append(LocalizationDiagnostic(rel_path, line_no, 1, "L10N007", "Malformed quoted string."))
        return None
    return decoded


def _extract_language(header_text: str) -> str | None:
    for line in header_text.replace("\r\n", "\n").replace("\r", "\n").split("\n"):
        stripped = line.strip()
        if stripped.startswith("Language:"):
            return stripped[len("Language:"):].strip()
    return None


def parse_po_file(path: Path, rel_path: str, expected_locale: str) -> PoFile:
    """Parse one GNU gettext .po file and emit structural diagnostics."""
    diagnostics: list[LocalizationDiagnostic] = []
    entries: list[PoEntry] = []
    header_text: str | None = None
    seen_header = False
    detected_language: str | None = None

    id_parts: list[str] = []
    str_parts: list[str] = []
    id_line = 0
    reached_translation = False
    is_fuzzy = False

    def flush() -> None:
        """Commit the buffered PO entry on blank/comment/next-msgid/EOF boundaries and reset state.

        Validates duplicate headers as well as missing, blank, or fuzzy translations before
        clearing ``id_parts``, ``str_parts``, ``id_line``, ``reached_translation``, and
        ``is_fuzzy`` together so per-entry state cannot leak into the following record.
        """
        nonlocal header_text, seen_header, detected_language, id_line, reached_translation, is_fuzzy
        if id_line == 0:
            return
        key = "".join(id_parts)
        value = "".join(str_parts)
        if key == "":
            if seen_header:
                diagnostics.append(LocalizationDiagnostic(rel_path, id_line, 1, "L10N003", "Duplicate catalog header."))
            if reached_translation:
                header_text = value
                lang = _extract_language(value)
                if lang is not None:
                    detected_language = lang
                if any(item.rstrip("\r") == f"Language: {expected_locale}" for item in value.split("\n")):
                    seen_header = True
        else:
            if is_fuzzy or not reached_translation or not value.strip():
                diagnostics.append(LocalizationDiagnostic(
                    rel_path, id_line, 1, "L10N003", f"Missing, blank or fuzzy translation for '{key}'.",
                ))
            entries.append(PoEntry(key=key, value=value, line=id_line, fuzzy=is_fuzzy))
        id_parts.clear()
        str_parts.clear()
        id_line = 0
        reached_translation = False
        is_fuzzy = False

    raw_lines = path.read_text(encoding="utf-8").replace("\r\n", "\n").replace("\r", "\n").split("\n")
    for line_no, raw_line in enumerate(raw_lines, start=1):
        line = raw_line.strip()
        if not line:
            flush()
            is_fuzzy = False
            continue
        if line.startswith("#"):
            if id_line != 0:
                flush()
            if line.startswith("#,") and any(flag.strip() == "fuzzy" for flag in line[2:].split(",")):
                is_fuzzy = True
            if line.startswith("#~"):
                diagnostics.append(LocalizationDiagnostic(
                    rel_path, line_no, 1, "L10N003",
                    f"Remove obsolete entries from the active {expected_locale} catalog.",
                ))
            continue
        if line.startswith("msgid "):
            if id_line != 0:
                flush()
            id_line = line_no
            decoded = _decode_quoted(line[6:].lstrip(), rel_path, line_no, diagnostics)
            if decoded is not None:
                id_parts.append(decoded)
        elif line.startswith("msgstr ") and id_line != 0 and not reached_translation:
            reached_translation = True
            decoded = _decode_quoted(line[7:].lstrip(), rel_path, line_no, diagnostics)
            if decoded is not None:
                str_parts.append(decoded)
        elif line.startswith('"') and id_line != 0:
            decoded = _decode_quoted(line, rel_path, line_no, diagnostics)
            if decoded is not None:
                (str_parts if reached_translation else id_parts).append(decoded)
        else:
            diagnostics.append(LocalizationDiagnostic(
                rel_path, line_no, 1, "L10N003",
                "Expected msgid, msgstr or a quoted continuation in the project catalog.",
            ))

    flush()
    if not seen_header:
        diagnostics.append(LocalizationDiagnostic(
            rel_path, 1, 1, "L10N003", f"Catalog header must declare Language: {expected_locale}.",
        ))
    return PoFile(
        path=path,
        rel_path=rel_path,
        header=header_text,
        language=detected_language,
        entries=tuple(entries),
        diagnostics=tuple(diagnostics),
    )


def render_po_file(locale: str, plural_forms: str, entries: Iterable[tuple[str, str]]) -> str:
    """Serialize a locale domain catalog in canonical UTF-8 gettext format sorted by Ordinal key."""
    lines = [
        'msgid ""',
        'msgstr ""',
        f'"Language: {locale}\\n"',
        '"MIME-Version: 1.0\\n"',
        '"Content-Type: text/plain; charset=UTF-8\\n"',
        '"Content-Transfer-Encoding: 8bit\\n"',
    ]
    if plural_forms:
        if any(ord(ch) < 0x20 or ord(ch) == 0x7F for ch in plural_forms):
            raise ValueError(f"Invalid pluralForms value containing control characters: {plural_forms!r}")
        lines.append(json.dumps(f"Plural-Forms: {plural_forms}\n", ensure_ascii=False))
    for key, value in sorted(entries, key=lambda item: utf16_ordinal_key(item[0])):
        lines.append("")
        lines.append(f"msgid {json.dumps(key, ensure_ascii=False)}")
        lines.append(f"msgstr {json.dumps(value, ensure_ascii=False)}")
    return "\n".join(lines) + "\n"
