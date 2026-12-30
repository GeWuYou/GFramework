# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Config-driven static C#/JSON localization key reference, format-arity, template, and UI-probe gate."""
from __future__ import annotations

import argparse
from dataclasses import dataclass, field
import json
from pathlib import Path
import re
import sys
import unicodedata

from .localization import LocalizationConfigError, LocalizationManifest, load_manifest
from .po_codec import LocalizationDiagnostic, parse_dotnet_format, parse_po_file

DEFAULT_SKIP_DIR_SEGMENTS: tuple[str, ...] = ("/obj/", "/bin/", "/.godot/", "/Generated/")
DEFAULT_CALL_HEADS: tuple[str, ...] = (
    "LocalizedMessage",
    "TranslationServer.Translate",
    "Tr",
)
DEFAULT_ENUM_HOLE_SUFFIXES: tuple[str, ...] = (
    "kind", "type", "archetype", "doctrine", "priority", "state",
    "rarity", "edge", "mutator", "difficulty", "branch", "class", "family", "visibility",
)

DIRECT_LITERAL_RE = re.compile(r'^(?:[A-Za-z_][A-Za-z0-9_]*\s*:\s*)?"([^"\r\n]+)"$')
TERNARY_LITERAL_RE = re.compile(r'^.+\?\s*"([^"\r\n]+)"\s*:\s*"([^"\r\n]+)"$', re.DOTALL)
ANY_PREFIXED_LITERAL_RE = re.compile(r'"([a-z0-9][a-z0-9_]*(?:\.[A-Za-z0-9_]+)+)"')
SINGLE_QUOTED_PREFIXED_LITERAL_RE = re.compile(r"'([a-z0-9][a-z0-9_]*(?:\.[A-Za-z0-9_]+)+)'")
YAML_UNQUOTED_KEY_RE = re.compile(r"(?:^|[:\s,\[\{])([a-z0-9][a-z0-9_]*(?:\.[A-Za-z0-9_]+)+)(?=$|[\s,\]\}#])", re.MULTILINE)
INTERP_KEY_RE = re.compile(r'(?:\$@|@\$|\$)"([a-z0-9][a-z0-9_]*\.[^"\r\n]+)"')
HOLE_RE = re.compile(r"\{([^}]+)\}")
ENUM_DECL_RE = re.compile(r"\benum\s+(\w+)\s*(?::\s*\w+\s*)?\{([^}]+)\}", re.DOTALL)
PASS_THROUGH_ARGS_RE = re.compile(r"^(?:args|arguments|parameters|formatArgs)$")
TYPED_REF_RE = re.compile(
    r"(?:\bLocalizationKeys\s*\.|\.)(?=\s*([^\W\d]\w*)\s*\.\s*([^\W\d]\w*)\b)"
)

_LETTER_OR_DIGIT_CATEGORIES: frozenset[str] = frozenset({"Lu", "Ll", "Lt", "Lm", "Lo", "Nd"})
_IDENT_START_CATEGORIES: frozenset[str] = frozenset({"Lu", "Ll", "Lt", "Lm", "Lo", "Nl"})
_RESERVED_OBJECT_MEMBERS: frozenset[str] = frozenset({
    "ToString",
    "Equals",
    "GetHashCode",
    "GetType",
    "ReferenceEquals",
})
_RESERVED_GROUP_NAMES: frozenset[str] = frozenset({
    "LocalizationKeys",
    "TypedLocalizationAccessor",
    "_service",
    "AllPrefixes",
    "AllKeys",
    "RawKeyPattern",
})
_CS_KEYWORDS: frozenset[str] = frozenset({
    "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
    "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else",
    "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for",
    "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock",
    "long", "namespace", "new", "null", "object", "operator", "out", "override", "params",
    "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short",
    "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true",
    "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual",
    "void", "volatile", "while",
})


@dataclass(frozen=True)
class EnumKeyFamily:
    """Declares that every non-skipped member of ``enum_name`` must exist as ``{prefix}{member}{suffix}``."""

    prefix: str
    suffix: str
    enum_name: str
    skip_members: frozenset[str] = frozenset()


@dataclass(frozen=True)
class RegexKeyCheck:
    """Declares a regex scan on a specific file whose group(1) maps to ``{key_prefix}{match}{key_suffix}``."""

    rel_file: str
    pattern: str
    key_prefix: str
    key_suffix: str = ""
    label: str = "entry"


@dataclass(frozen=True)
class LocalizationRefCheckConfig:
    """Project-specific configuration for static localization reference validation."""

    source_dirs: tuple[str, ...] = ("game", "src")
    skip_dir_segments: tuple[str, ...] = DEFAULT_SKIP_DIR_SEGMENTS
    call_heads: tuple[str, ...] = DEFAULT_CALL_HEADS
    plural_call_heads: tuple[str, ...] = ()
    non_ui_context_pattern: str = r"(?:BeginScope|BeginPerfScope)\s*\([^)\n]*$|\bId\s*:\s*$"
    enum_hole_suffixes: tuple[str, ...] = DEFAULT_ENUM_HOLE_SUFFIXES
    json_rule_files: tuple[str, ...] = ()
    enum_key_families: tuple[EnumKeyFamily, ...] = ()
    ui_probe_file: str | None = None
    extra_regex_key_checks: tuple[RegexKeyCheck, ...] = field(default_factory=tuple)
    json_key_suffixes: tuple[str, ...] = ("key",)
    check_unused_keys: bool = False
    extra_scan_dirs: tuple[str, ...] = ()
    scan_scene_and_yaml: bool = True


def _add(diags: list[LocalizationDiagnostic], rel: str, line: int, code: str, msg: str) -> None:
    diags.append(LocalizationDiagnostic(rel, line, 1, code, msg))


def _line_of(text: str, offset: int) -> int:
    return text.count("\n", 0, offset) + 1


def strip_cs_comments(text: str) -> str:
    """Replace C# line and block comments with spaces while preserving line numbers and string literals."""
    out: list[str] = []
    i, n = 0, len(text)
    in_str = False
    verbatim = False
    while i < n:
        ch = text[i]
        if in_str:
            out.append(ch)
            if verbatim:
                if ch == '"':
                    if i + 1 < n and text[i + 1] == '"':
                        out.append('"')
                        i += 2
                        continue
                    in_str = False
                    verbatim = False
            else:
                if ch == "\\" and i + 1 < n:
                    out.append(text[i + 1])
                    i += 2
                    continue
                if ch == '"':
                    in_str = False
            i += 1
            continue
        if ch == "/" and i + 1 < n and text[i + 1] == "/":
            while i < n and text[i] != "\n":
                out.append(" ")
                i += 1
        elif ch == "/" and i + 1 < n and text[i + 1] == "*":
            out.append("  ")
            i += 2
            while i < n and not (text[i] == "*" and i + 1 < n and text[i + 1] == "/"):
                out.append("\n" if text[i] == "\n" else " ")
                i += 1
            if i < n:
                out.append("  ")
                i += 2
        elif ch == "@" and i + 2 < n and text[i + 1] == "$" and text[i + 2] == '"':
            out.append('@$"')
            in_str = True
            verbatim = True
            i += 3
        elif ch == "$" and i + 2 < n and text[i + 1] == "@" and text[i + 2] == '"':
            out.append('$@"')
            in_str = True
            verbatim = True
            i += 3
        elif ch == "@" and i + 1 < n and text[i + 1] == '"':
            out.append('@"')
            in_str = True
            verbatim = True
            i += 2
        elif ch == '"' and i + 2 < n and text[i:i + 3] == '"""':
            q_end = i
            while q_end < n and text[q_end] == '"':
                q_end += 1
            q_count = q_end - i
            close_seq = '"' * q_count
            end_idx = text.find(close_seq, q_end)
            end = end_idx + q_count if end_idx != -1 else n
            out.append(text[i:end])
            i = end
        elif ch == '"':
            out.append('"')
            in_str = True
            verbatim = False
            i += 1
        elif ch == "'":
            out.append("'")
            i += 1
            while i < n and text[i] != "\n":
                if text[i] == "\\" and i + 1 < n:
                    out.append(text[i])
                    out.append(text[i + 1])
                    i += 2
                    continue
                out.append(text[i])
                if text[i] == "'":
                    i += 1
                    break
                i += 1
        else:
            out.append(ch)
            i += 1
    return "".join(out)


def split_call_args(source: str, start: int) -> list[str] | None:
    """Parse top-level comma-separated C# call arguments starting right after '('."""
    args: list[str] = []
    cur: list[str] = []
    dp = db = dc = 0
    in_str = False
    verbatim = False
    i, n = start, len(source)
    while i < n:
        ch = source[i]
        if in_str:
            cur.append(ch)
            if verbatim:
                if ch == '"':
                    if i + 1 < n and source[i + 1] == '"':
                        cur.append('"')
                        i += 2
                        continue
                    in_str = False
                    verbatim = False
            else:
                if ch == "\\" and i + 1 < n:
                    cur.append(source[i + 1])
                    i += 2
                    continue
                if ch == '"':
                    in_str = False
            i += 1
            continue
        if ch == "@" and i + 2 < n and source[i + 1] == "$" and source[i + 2] == '"':
            cur.append('@$"')
            in_str = True
            verbatim = True
            i += 3
            continue
        if ch == "$" and i + 2 < n and source[i + 1] == "@" and source[i + 2] == '"':
            cur.append('$@"')
            in_str = True
            verbatim = True
            i += 3
            continue
        if ch == "@" and i + 1 < n and source[i + 1] == '"':
            cur.append('@"')
            in_str = True
            verbatim = True
            i += 2
            continue
        if ch == '"':
            cur.append('"')
            in_str = True
            verbatim = False
            i += 1
            continue
        if ch == "'":
            cur.append(ch)
            i += 1
            if i < n and source[i] == "\\":
                cur.append(source[i:i + 2])
                i += 2
            elif i < n:
                cur.append(source[i])
                i += 1
            if i < n and source[i] == "'":
                cur.append(source[i])
                i += 1
            continue
        if ch == "(":
            dp += 1
        elif ch == ")":
            if dp == 0 and db == 0 and dc == 0:
                tail = "".join(cur).strip()
                if tail or args:
                    args.append(tail)
                return args
            dp -= 1
        elif ch == "[":
            db += 1
        elif ch == "]":
            db -= 1
        elif ch == "{":
            dc += 1
        elif ch == "}":
            dc -= 1
        elif ch == "," and dp == 0 and db == 0 and dc == 0:
            args.append("".join(cur).strip())
            cur = []
            i += 1
            continue
        cur.append(ch)
        i += 1
    return None


def _load_default_catalog(root: Path, manifest: LocalizationManifest) -> dict[str, int]:
    locale_dir = root / manifest.localization_dir / manifest.default_locale
    catalog: dict[str, int] = {}
    if not locale_dir.is_dir():
        return catalog
    for po_path in sorted(locale_dir.glob("*.po"), key=lambda p: p.name):
        parsed = parse_po_file(po_path, po_path.relative_to(root).as_posix(), manifest.default_locale)
        for entry in parsed.entries:
            fmt = parse_dotnet_format(entry.value)
            catalog[entry.key] = fmt[0] if fmt is not None else 0
    return catalog


def _iter_cs_files(root: Path, config: LocalizationRefCheckConfig) -> list[Path]:
    files: list[Path] = []
    for base in config.source_dirs:
        base_dir = root / base
        if not base_dir.is_dir():
            continue
        for path in sorted(base_dir.rglob("*.cs")):
            rel = "/" + path.relative_to(root).as_posix()
            if any(seg in rel for seg in config.skip_dir_segments):
                continue
            files.append(path)
    return files


def _extract_literal_keys(expr: str) -> list[str]:
    direct = DIRECT_LITERAL_RE.fullmatch(expr)
    if direct:
        return [direct.group(1)]
    ternary = TERNARY_LITERAL_RE.fullmatch(expr)
    if ternary:
        return [ternary.group(1), ternary.group(2)]
    return []


def _compile_call_head_regex(config: LocalizationRefCheckConfig) -> re.Pattern[str] | None:
    all_heads = tuple(dict.fromkeys((*config.plural_call_heads, *config.call_heads)))
    if not all_heads:
        return None
    escaped = "|".join(re.escape(head) for head in sorted(all_heads, key=len, reverse=True))
    return re.compile(rf"\b(?P<kind>{escaped})\s*\(")


def _check_direct_calls(
    rel: str,
    clean: str,
    call_head_re: re.Pattern[str] | None,
    plural_heads: frozenset[str],
    catalog: dict[str, int],
    diags: list[LocalizationDiagnostic],
    reported_missing: set[tuple[str, int, str]],
    referenced_keys: set[str],
) -> int:
    if call_head_re is None:
        return 0
    checked = 0
    for match in call_head_re.finditer(clean):
        kind = match.group("kind")
        args = split_call_args(clean, match.end())
        if not args:
            continue
        line = _line_of(clean, match.start())
        if kind in plural_heads:
            if len(args) < 3:
                continue
            key_list = _extract_literal_keys(args[0]) + _extract_literal_keys(args[1])
            format_args = args[3:]
        else:
            key_list = _extract_literal_keys(args[0])
            format_args = args[1:]
        if not key_list:
            continue
        checked += len(key_list)
        pass_through = len(format_args) == 1 and bool(PASS_THROUGH_ARGS_RE.fullmatch(format_args[0]))
        for key in key_list:
            if key not in catalog:
                reported_missing.add((rel, line, key))
                _add(diags, rel, line, "L10N101", f"Unresolved localization key '{key}' in {kind}(...).")
                continue
            referenced_keys.add(key)
            expected = catalog[key]
            if not pass_through and len(format_args) != expected:
                _add(
                    diags,
                    rel,
                    line,
                    "L10N102",
                    f"Format arity mismatch for '{key}' in {kind}(...): expected {expected} argument(s), passed {len(format_args)}.",
                )
    return checked


def _flush_pascal_token(tokens: list[str], buffer: list[str]) -> None:
    if not buffer:
        return
    token = "".join(buffer)
    buffer.clear()
    tokens.append(token.upper() if len(token) == 1 else token[0].upper() + token[1:])


def sanitize_identifier(raw_name: str, fallback_prefix: str, *, avoid_object_members: bool = True) -> str:
    """Mirror ``PoLocalizationGenerator.SanitizeIdentifier`` from ``GFramework.Godot.SourceGenerators``."""
    tokens: list[str] = []
    current: list[str] = []
    for ch in raw_name:
        if unicodedata.category(ch) in _LETTER_OR_DIGIT_CATEGORIES:
            current.append(ch)
            continue
        _flush_pascal_token(tokens, current)
    _flush_pascal_token(tokens, current)

    identifier = fallback_prefix if not tokens else "".join(tokens)
    first = identifier[0]
    if first != "_" and unicodedata.category(first) not in _IDENT_START_CATEGORIES:
        identifier = fallback_prefix + identifier
    if identifier in _CS_KEYWORDS:
        identifier += "Value"
    if avoid_object_members and identifier in _RESERVED_OBJECT_MEMBERS:
        identifier += "Text"
    return identifier


def sanitize_group_identifier(raw_group: str) -> str:
    """Mirror ``PoLocalizationGenerator.SanitizeGroupIdentifier``."""
    ident = sanitize_identifier(raw_group, "Group", avoid_object_members=True)
    if ident in _RESERVED_GROUP_NAMES or ident.endswith("GroupAccessor"):
        ident += "Group"
    return ident


def create_reserved_member_names(group_id: str) -> set[str]:
    """Mirror ``PoLocalizationGenerator.CreateReservedMemberNames``."""
    return {
        group_id,
        f"{group_id}GroupAccessor",
        "LocalizationKeys",
        "TypedLocalizationAccessor",
        "_service",
        "ToString",
        "Equals",
        "GetHashCode",
        "GetType",
        "ReferenceEquals",
    }


def build_typed_localization_map(catalog_keys: list[str]) -> dict[tuple[str, str], str]:
    """Map generated ``(GroupId, MemberId)`` pairs back to canonical ``.po`` keys."""
    raw_groups: dict[str, list[tuple[str, str]]] = {}
    for key in sorted(catalog_keys):
        dot_index = key.find(".")
        raw_group = key[:dot_index] if dot_index > 0 else "General"
        raw_member = key[dot_index + 1:] if dot_index > 0 and dot_index + 1 < len(key) else key
        group_id = sanitize_group_identifier(raw_group)
        raw_groups.setdefault(group_id, []).append((key, raw_member))

    mapping: dict[tuple[str, str], str] = {}
    for group_id in sorted(raw_groups):
        reserved_names = create_reserved_member_names(group_id)
        used_names = set(reserved_names)
        for key, member_raw in raw_groups[group_id]:
            base_member_id = sanitize_identifier(member_raw, "Key", avoid_object_members=True)
            if base_member_id in reserved_names:
                base_member_id += "Key"
            if base_member_id not in used_names:
                used_names.add(base_member_id)
                member_id = base_member_id
            else:
                suffix = 2
                while True:
                    candidate = f"{base_member_id}_{suffix}"
                    suffix += 1
                    if candidate not in used_names:
                        used_names.add(candidate)
                        member_id = candidate
                        break
            mapping[(group_id, member_id)] = key
    return mapping


def _mask_interpolated_string(
    src: str,
    i: int,
    n: int,
    out: list[str],
    *,
    verbatim: bool,
    raw_quotes: int,
    dollar_count: int,
) -> int:
    """Mask literal segments of a C# interpolated string while preserving code inside ``{...}`` holes."""
    close_seq = '"' * raw_quotes if raw_quotes >= 3 else '"'
    open_braces = "{" * dollar_count
    close_braces = "}" * dollar_count

    while i < n:
        if raw_quotes >= 3:
            if src.startswith(close_seq, i):
                out.append(" " * raw_quotes)
                return i + raw_quotes
            if src[i] == "{":
                run_end = i
                while run_end < n and src[run_end] == "{":
                    run_end += 1
                run_len = run_end - i
                if run_len < dollar_count:
                    out.append(" " * run_len)
                    i = run_end
                    continue
                out.append(" " * run_len)
                i = _mask_code_segment(src, run_end, n, out, close_braces=close_braces)
                continue
            out.append("\n" if src[i] == "\n" else " ")
            i += 1
            continue

        ch = src[i]
        if verbatim:
            if ch == '"':
                if i + 1 < n and src[i + 1] == '"':
                    out.append("  ")
                    i += 2
                    continue
                out.append(" ")
                return i + 1
        else:
            if ch == "\\" and i + 1 < n:
                out.append("  ")
                i += 2
                continue
            if ch == '"':
                out.append(" ")
                return i + 1

        if ch == "{":
            if src.startswith(open_braces * 2, i):
                out.append(" " * (dollar_count * 2))
                i += dollar_count * 2
                continue
            out.append(" " * dollar_count)
            i = _mask_code_segment(src, i + dollar_count, n, out, close_braces=close_braces)
            continue
        if ch == "}" and src.startswith(close_braces * 2, i):
            out.append(" " * (dollar_count * 2))
            i += dollar_count * 2
            continue
        out.append("\n" if ch == "\n" else " ")
        i += 1
    return i


def _mask_code_segment(
    src: str,
    i: int,
    n: int,
    out: list[str],
    *,
    close_braces: str = "",
) -> int:
    """Mask C# string/char literals while preserving code, optionally stopping at an interpolation close."""
    brace_depth = 0
    paren_depth = 0
    bracket_depth = 0
    in_format_spec = False

    while i < n:
        ch = src[i]
        if close_braces and brace_depth == 0 and paren_depth == 0 and bracket_depth == 0:
            if src.startswith(close_braces, i):
                out.append(" " * len(close_braces))
                return i + len(close_braces)
            if in_format_spec:
                out.append("\n" if ch == "\n" else " ")
                i += 1
                continue
            if ch == ":":
                if i + 1 < n and src[i + 1] == ":":
                    out.append("::")
                    i += 2
                    continue
                in_format_spec = True
                out.append(" ")
                i += 1
                continue

        # Raw interpolated strings: $$"""..."""
        if ch == "$":
            d_end = i
            while d_end < n and src[d_end] == "$":
                d_end += 1
            dollar_count = d_end - i
            if d_end + 2 < n and src[d_end : d_end + 3] == '"""':
                q_end = d_end
                while q_end < n and src[q_end] == '"':
                    q_end += 1
                q_count = q_end - d_end
                out.append(" " * (q_end - i))
                i = _mask_interpolated_string(
                    src, q_end, n, out, verbatim=False, raw_quotes=q_count, dollar_count=dollar_count
                )
                continue
            if dollar_count == 1 and d_end + 1 < n and src[d_end] == "@" and src[d_end + 1] == '"':
                out.append("   ")
                i = _mask_interpolated_string(
                    src, d_end + 2, n, out, verbatim=True, raw_quotes=0, dollar_count=1
                )
                continue
            if dollar_count == 1 and d_end < n and src[d_end] == '"':
                out.append("  ")
                i = _mask_interpolated_string(
                    src, d_end + 1, n, out, verbatim=False, raw_quotes=0, dollar_count=1
                )
                continue

        if ch == "@" and i + 2 < n and src[i + 1] == "$" and src[i + 2] == '"':
            out.append("   ")
            i = _mask_interpolated_string(src, i + 3, n, out, verbatim=True, raw_quotes=0, dollar_count=1)
            continue

        if ch == "@" and i + 1 < n and src[i + 1] == '"':
            out.append("  ")
            i += 2
            while i < n:
                if src[i] == '"':
                    if i + 1 < n and src[i + 1] == '"':
                        out.append("  ")
                        i += 2
                        continue
                    out.append(" ")
                    i += 1
                    break
                out.append("\n" if src[i] == "\n" else " ")
                i += 1
            continue

        if ch == '"' and i + 2 < n and src[i : i + 3] == '"""':
            q_end = i
            while q_end < n and src[q_end] == '"':
                q_end += 1
            q_count = q_end - i
            close_seq = '"' * q_count
            end_idx = src.find(close_seq, q_end)
            end = end_idx + q_count if end_idx != -1 else n
            out.append("".join("\n" if c == "\n" else " " for c in src[i:end]))
            i = end
            continue

        if ch == '"':
            out.append(" ")
            i += 1
            while i < n:
                if src[i] == "\\" and i + 1 < n:
                    out.append("  ")
                    i += 2
                    continue
                if src[i] == '"':
                    out.append(" ")
                    i += 1
                    break
                out.append("\n" if src[i] == "\n" else " ")
                i += 1
            continue

        if ch == "'":
            out.append(" ")
            i += 1
            while i < n and src[i] != "\n":
                if src[i] == "\\" and i + 1 < n:
                    out.append("  ")
                    i += 2
                    continue
                if src[i] == "'":
                    out.append(" ")
                    i += 1
                    break
                out.append(" ")
                i += 1
            continue

        if ch == "{":
            brace_depth += 1
        elif ch == "}" and brace_depth > 0:
            brace_depth -= 1
        elif ch == "(":
            paren_depth += 1
        elif ch == ")" and paren_depth > 0:
            paren_depth -= 1
        elif ch == "[":
            bracket_depth += 1
        elif ch == "]" and bracket_depth > 0:
            bracket_depth -= 1
        out.append(ch)
        i += 1
    return i


def _strip_cs_string_literals(clean: str) -> str:
    """Replace C# string/char literal text with spaces while preserving interpolation hole expressions."""
    out: list[str] = []
    _mask_code_segment(clean, 0, len(clean), out)
    return "".join(out)


def _check_typed_references(
    clean: str,
    typed_map: dict[tuple[str, str], str],
    referenced_keys: set[str],
) -> int:
    if not typed_map:
        return 0
    code_only = _strip_cs_string_literals(clean)
    matched = 0
    for match in TYPED_REF_RE.finditer(code_only):
        key = typed_map.get((match.group(1), match.group(2)))
        if key is not None:
            referenced_keys.add(key)
            matched += 1
    return matched


def _check_indirect_literals(
    rel: str,
    clean: str,
    prefixes: frozenset[str],
    non_ui_re: re.Pattern[str] | None,
    catalog: dict[str, int],
    diags: list[LocalizationDiagnostic],
    reported_missing: set[tuple[str, int, str]],
    referenced_keys: set[str],
) -> None:
    for match in ANY_PREFIXED_LITERAL_RE.finditer(clean):
        literal = match.group(1)
        head = literal.split(".", 1)[0]
        if head not in prefixes:
            continue
        if literal in catalog:
            referenced_keys.add(literal)
            continue
        line_start = clean.rfind("\n", 0, match.start()) + 1
        before = clean[line_start:match.start()]
        if non_ui_re is not None and non_ui_re.search(before):
            continue
        line = _line_of(clean, match.start())
        if (rel, line, literal) in reported_missing:
            continue
        _add(diags, rel, line, "L10N103", f"Unresolved localization-prefixed key literal '{literal}'.")


def _check_interpolated_templates(
    rel: str,
    clean: str,
    prefixes: frozenset[str],
    non_ui_re: re.Pattern[str] | None,
    enum_hole_suffixes: tuple[str, ...],
    catalog_keys: list[str],
    diags: list[LocalizationDiagnostic],
    referenced_keys: set[str],
) -> int:
    checked = 0
    for match in INTERP_KEY_RE.finditer(clean):
        template = match.group(1)
        head = template.split(".", 1)[0]
        if head not in prefixes:
            continue
        line_start = clean.rfind("\n", 0, match.start()) + 1
        before = clean[line_start:match.start()]
        if non_ui_re is not None and non_ui_re.search(before):
            continue
        checked += 1
        line = _line_of(clean, match.start())
        parts = HOLE_RE.split(template)
        holes = parts[1::2]
        regex_parts = [re.escape(parts[0])]
        for idx in range(1, len(parts), 2):
            regex_parts.append(r"([^.]+)")
            regex_parts.append(re.escape(parts[idx + 1]))
        pattern = re.compile("^" + "".join(regex_parts) + "$")
        matched = [m for k in catalog_keys if (m := pattern.fullmatch(k)) is not None]
        if not matched:
            _add(diags, rel, line, "L10N104", f"Interpolated localization key template $\"{template}\" matches 0 .po entries.")
            continue
        for m in matched:
            referenced_keys.add(m.group(0))
        for hole_idx, hole_expr in enumerate(holes):
            token = hole_expr.strip().split(":")[-1].strip().rstrip(")")
            last_ident = re.split(r"[^A-Za-z0-9_]+", token)[-1].lower()
            if not any(last_ident.endswith(sfx) for sfx in enum_hole_suffixes):
                continue
            captured = [m.group(hole_idx + 1) for m in matched]
            if captured and all(seg and seg[0].islower() for seg in captured):
                sample = ", ".join(sorted(set(captured))[:3])
                _add(
                    diags,
                    rel,
                    line,
                    "L10N104",
                    f"Case mismatch in interpolated key $\"{template}\": PascalCase enum '{hole_expr}' targets lowercase .po segment(s) ({sample}).",
                )
    return checked


def _check_json_rule_keys(
    root: Path,
    json_rule_files: tuple[str, ...],
    json_key_suffixes: tuple[str, ...],
    catalog: dict[str, int],
    diags: list[LocalizationDiagnostic],
    referenced_keys: set[str],
) -> int:
    checked = 0
    lowered_suffixes = tuple(sfx.lower() for sfx in json_key_suffixes)

    def walk(obj: object, rel: str, path: str) -> None:
        nonlocal checked
        if isinstance(obj, dict):
            for k, v in obj.items():
                if any(k.lower().endswith(sfx) for sfx in lowered_suffixes) and isinstance(v, str) and "." in v:
                    checked += 1
                    if v not in catalog:
                        _add(diags, rel, 1, "L10N103", f"Unresolved JSON localization key '{v}' at {path}.{k}.")
                    else:
                        referenced_keys.add(v)
                walk(v, rel, f"{path}.{k}")
        elif isinstance(obj, list):
            for idx, item in enumerate(obj):
                walk(item, rel, f"{path}[{idx}]")

    for rel in json_rule_files:
        path = root / rel
        if not path.is_file():
            continue
        walk(json.loads(path.read_text(encoding="utf-8")), rel, path.stem)
    return checked


def _check_enum_and_regex_families(
    root: Path,
    config: LocalizationRefCheckConfig,
    parsed_enums: dict[str, tuple[str, list[str]]],
    catalog: dict[str, int],
    diags: list[LocalizationDiagnostic],
    referenced_keys: set[str],
) -> None:
    for family in config.enum_key_families:
        entry = parsed_enums.get(family.enum_name)
        if entry is None:
            continue
        rel, members = entry
        for member in members:
            if member in family.skip_members:
                continue
            key = f"{family.prefix}{member}{family.suffix}"
            if key not in catalog:
                _add(diags, rel, 1, "L10N104", f"Missing localization key '{key}' required by enum {family.enum_name}.{member}.")
            else:
                referenced_keys.add(key)

    for check in config.extra_regex_key_checks:
        file_path = root / check.rel_file
        if not file_path.is_file():
            continue
        clean = strip_cs_comments(file_path.read_text(encoding="utf-8"))
        compiled = re.compile(check.pattern)
        for match in compiled.finditer(clean):
            token = match.group(1)
            key = f"{check.key_prefix}{token}{check.key_suffix}"
            if key not in catalog:
                _add(
                    diags,
                    check.rel_file,
                    _line_of(clean, match.start()),
                    "L10N104",
                    f"Missing localization key '{key}' for {check.label} '{token}'.",
                )
            else:
                referenced_keys.add(key)


def _check_ui_probe_sync(
    root: Path,
    ui_probe_file: str | None,
    prefixes: frozenset[str],
    diags: list[LocalizationDiagnostic],
) -> None:
    if not ui_probe_file:
        return
    probe_path = root / ui_probe_file
    if not probe_path.is_file():
        return
    text = probe_path.read_text(encoding="utf-8")
    block_match = re.search(r"RawKeyRegexPatterns\s*=\s*\[(?P<body>.*?)\]", text, re.DOTALL)
    if block_match is None:
        _add(diags, ui_probe_file, 1, "L10N105", f"{ui_probe_file} is missing RawKeyRegexPatterns.")
        return
    body = block_match.group("body")
    line = _line_of(text, block_match.start())
    if "LocalizationKeys.RawKeyPattern" not in body:
        alt_match = re.search(r"\(\?:([a-z0-9_|]+)\)", body)
        probe_prefixes = set(alt_match.group(1).split("|")) if alt_match else set()
        missing_prefixes = sorted(prefixes - probe_prefixes)
        if missing_prefixes:
            _add(
                diags,
                ui_probe_file,
                line,
                "L10N105",
                f"UI probe RawKeyRegexPatterns is missing domain prefix(es) from manifest: {', '.join(missing_prefixes)}.",
            )
    if r"\{\d+" not in body:
        _add(
            diags,
            ui_probe_file,
            line,
            "L10N105",
            "UI probe RawKeyRegexPatterns must include a composite placeholder regex (e.g. \\{\\d+...) to catch unformatted '{0}' leaks.",
        )


def _scan_scene_and_yaml_references(
    root: Path,
    config: LocalizationRefCheckConfig,
    prefixes: frozenset[str],
    catalog: dict[str, int],
    referenced_keys: set[str],
) -> int:
    """Scan .tscn/.tres/.yaml/.yml files for catalog keys so L10N106 avoids false orphans."""
    if not config.scan_scene_and_yaml:
        return 0
    scan_dirs = tuple(dict.fromkeys((*config.source_dirs, *config.extra_scan_dirs)))
    matched = 0
    seen_files: set[Path] = set()
    for base in scan_dirs:
        base_dir = root / base
        if not base_dir.is_dir():
            continue
        for suffix in ("*.tscn", "*.tres", "*.yaml", "*.yml"):
            for path in sorted(base_dir.rglob(suffix)):
                resolved = path.resolve()
                if resolved in seen_files:
                    continue
                rel_slash = "/" + path.relative_to(root).as_posix()
                if any(seg in rel_slash for seg in config.skip_dir_segments):
                    continue
                seen_files.add(resolved)
                text = path.read_text(encoding="utf-8", errors="replace")
                for m in ANY_PREFIXED_LITERAL_RE.finditer(text):
                    key = m.group(1)
                    if key.split(".", 1)[0] in prefixes and key in catalog:
                        referenced_keys.add(key)
                        matched += 1
                if path.suffix.lower() in (".yaml", ".yml"):
                    for pat in (SINGLE_QUOTED_PREFIXED_LITERAL_RE, YAML_UNQUOTED_KEY_RE):
                        for m in pat.finditer(text):
                            key = m.group(1)
                            if key.split(".", 1)[0] in prefixes and key in catalog:
                                referenced_keys.add(key)
                                matched += 1
    return matched


def check_localization_references(
    root: Path,
    manifest_path: Path,
    config: LocalizationRefCheckConfig | None = None,
) -> tuple[list[LocalizationDiagnostic], dict[str, int]]:
    """Validate C#/JSON localization key references, format arity, templates, enum families, and UI probe sync."""
    cfg = config or LocalizationRefCheckConfig()
    manifest = load_manifest(manifest_path)
    prefixes = frozenset(p for d in manifest.domains for p in d.prefixes)
    catalog = _load_default_catalog(root, manifest)
    catalog_keys = sorted(catalog)
    typed_map = build_typed_localization_map(catalog_keys)
    diags: list[LocalizationDiagnostic] = []
    reported_missing: set[tuple[str, int, str]] = set()
    referenced_keys: set[str] = set()
    parsed_enums: dict[str, tuple[str, list[str]]] = {}

    call_head_re = _compile_call_head_regex(cfg)
    plural_heads = frozenset(cfg.plural_call_heads)
    non_ui_re = re.compile(cfg.non_ui_context_pattern) if cfg.non_ui_context_pattern else None

    cs_files = _iter_cs_files(root, cfg)
    direct_checked = 0
    typed_refs = 0
    templates_checked = 0
    for cs_path in cs_files:
        rel = cs_path.relative_to(root).as_posix()
        clean = strip_cs_comments(cs_path.read_text(encoding="utf-8"))
        for em in ENUM_DECL_RE.finditer(clean):
            members: list[str] = []
            for part in em.group(2).split(","):
                part = re.sub(r"\[[^\]]*\]", "", part).strip()
                ident = re.split(r"[\s=]", part)[0].strip()
                if ident:
                    members.append(ident)
            parsed_enums[em.group(1)] = (rel, members)
        direct_checked += _check_direct_calls(
            rel, clean, call_head_re, plural_heads, catalog, diags, reported_missing, referenced_keys,
        )
        typed_refs += _check_typed_references(clean, typed_map, referenced_keys)
        _check_indirect_literals(rel, clean, prefixes, non_ui_re, catalog, diags, reported_missing, referenced_keys)
        templates_checked += _check_interpolated_templates(
            rel, clean, prefixes, non_ui_re, cfg.enum_hole_suffixes, catalog_keys, diags, referenced_keys,
        )

    json_checked = _check_json_rule_keys(root, cfg.json_rule_files, cfg.json_key_suffixes, catalog, diags, referenced_keys)
    scene_yaml_checked = _scan_scene_and_yaml_references(root, cfg, prefixes, catalog, referenced_keys)
    _check_enum_and_regex_families(root, cfg, parsed_enums, catalog, diags, referenced_keys)
    _check_ui_probe_sync(root, cfg.ui_probe_file, prefixes, diags)

    if cfg.check_unused_keys:
        manifest_rel = manifest_path.relative_to(root).as_posix() if manifest_path.is_relative_to(root) else manifest_path.as_posix()
        for key in catalog_keys:
            if key not in referenced_keys:
                _add(diags, manifest_rel, 1, "L10N106", f"Unused localization key '{key}' has no static C#/JSON/scene/YAML reference.")

    stats = {
        "csFiles": len(cs_files),
        "directCalls": direct_checked,
        "typedRefs": typed_refs,
        "templates": templates_checked,
        "jsonKeys": json_checked,
        "sceneAndYamlKeys": scene_yaml_checked,
        "referencedKeys": len(referenced_keys),
    }
    return sorted(set(diags)), stats


_CONFIG_TUPLE_KEYS = frozenset({
    "source_dirs",
    "skip_dir_segments",
    "call_heads",
    "plural_call_heads",
    "enum_hole_suffixes",
    "json_rule_files",
    "json_key_suffixes",
    "extra_scan_dirs",
})
_CONFIG_SCALAR_KEYS = frozenset({"non_ui_context_pattern", "ui_probe_file", "check_unused_keys", "scan_scene_and_yaml"})
_CONFIG_ALLOWED_KEYS = _CONFIG_TUPLE_KEYS | _CONFIG_SCALAR_KEYS | frozenset({
    "enum_key_families",
    "extra_regex_key_checks",
})
_ENUM_FAMILY_KEYS = frozenset({"prefix", "suffix", "enum_name", "skip_members"})
_REGEX_CHECK_KEYS = frozenset({"rel_file", "pattern", "key_prefix", "key_suffix", "label"})


def _load_ref_check_config(cfg_path: Path) -> dict[str, object]:
    raw = json.loads(cfg_path.read_text(encoding="utf-8"))
    if not isinstance(raw, dict):
        raise ValueError("LocalizationRefCheckConfig JSON root must be an object.")
    unknown = set(raw) - _CONFIG_ALLOWED_KEYS
    if unknown:
        raise ValueError(f"Unsupported LocalizationRefCheckConfig field(s): {', '.join(sorted(unknown))}.")
    cfg_kwargs: dict[str, object] = {}
    for key in _CONFIG_TUPLE_KEYS:
        if key in raw:
            val = raw[key]
            if not isinstance(val, list):
                raise ValueError(f"Config field '{key}' must be a JSON array.")
            cfg_kwargs[key] = tuple(val)
    for key in _CONFIG_SCALAR_KEYS:
        if key in raw:
            cfg_kwargs[key] = raw[key]
    if "enum_key_families" in raw:
        items = raw["enum_key_families"]
        if not isinstance(items, list):
            raise ValueError("Config field 'enum_key_families' must be a JSON array.")
        families: list[EnumKeyFamily] = []
        for idx, item in enumerate(items):
            if not isinstance(item, dict):
                raise ValueError(f"enum_key_families[{idx}] must be a JSON object.")
            bad_keys = set(item) - _ENUM_FAMILY_KEYS
            if bad_keys:
                raise ValueError(f"Unsupported enum_key_families[{idx}] field(s): {', '.join(sorted(bad_keys))}.")
            skip = item.get("skip_members", ())
            if not isinstance(skip, (list, tuple)):
                raise ValueError(f"enum_key_families[{idx}].skip_members must be a JSON array.")
            families.append(EnumKeyFamily(
                prefix=str(item["prefix"]),
                suffix=str(item["suffix"]),
                enum_name=str(item["enum_name"]),
                skip_members=frozenset(str(m) for m in skip),
            ))
        cfg_kwargs["enum_key_families"] = tuple(families)
    if "extra_regex_key_checks" in raw:
        items = raw["extra_regex_key_checks"]
        if not isinstance(items, list):
            raise ValueError("Config field 'extra_regex_key_checks' must be a JSON array.")
        checks: list[RegexKeyCheck] = []
        for idx, item in enumerate(items):
            if not isinstance(item, dict):
                raise ValueError(f"extra_regex_key_checks[{idx}] must be a JSON object.")
            bad_keys = set(item) - _REGEX_CHECK_KEYS
            if bad_keys:
                raise ValueError(f"Unsupported extra_regex_key_checks[{idx}] field(s): {', '.join(sorted(bad_keys))}.")
            checks.append(RegexKeyCheck(
                rel_file=str(item["rel_file"]),
                pattern=str(item["pattern"]),
                key_prefix=str(item["key_prefix"]),
                key_suffix=str(item.get("key_suffix", "")),
                label=str(item.get("label", "entry")),
            ))
        cfg_kwargs["extra_regex_key_checks"] = tuple(checks)
    return cfg_kwargs


def cli_main(argv: list[str] | None = None) -> int:
    """CLI entrypoint for static localization reference validation."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path.cwd(), help="Repository root directory.")
    parser.add_argument("--manifest", type=Path, default=Path("scripts/localization/domains.json"), help="Localization manifest path.")
    parser.add_argument("--config", type=Path, default=None, help="Optional JSON file overriding LocalizationRefCheckConfig fields.")
    parser.add_argument("--check-unused-keys", action="store_true", help="Report L10N106 for unreferenced catalog keys.")
    parser.add_argument("--json", action="store_true", help="Emit JSON output.")
    args = parser.parse_args(argv)

    root = args.root.resolve()
    manifest_path = args.manifest if args.manifest.is_absolute() else root / args.manifest
    try:
        cfg_kwargs: dict[str, object] = {}
        if args.config is not None:
            cfg_path = args.config if args.config.is_absolute() else root / args.config
            cfg_kwargs = _load_ref_check_config(cfg_path)
        if args.check_unused_keys:
            cfg_kwargs["check_unused_keys"] = True
        diags, stats = check_localization_references(root, manifest_path, LocalizationRefCheckConfig(**cfg_kwargs))  # type: ignore[arg-type]
    except (FileNotFoundError, KeyError, LocalizationConfigError, OSError, TypeError, ValueError, json.JSONDecodeError) as exc:
        if args.json:
            print(json.dumps({"verdict": "fail", "error": str(exc), "stats": {}, "diagnostics": []}, indent=2, ensure_ascii=False))
        else:
            print(f"LocalizationRefCheck error: {exc}", file=sys.stderr)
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
        print(
            f"LocalizationRefCheck: {stats['csFiles']} C# files, {stats['directCalls']} calls, "
            f"{stats['templates']} templates, {stats['jsonKeys']} JSON keys, {len(diags)} violation(s)."
        )
    return 0 if not diags else 1
