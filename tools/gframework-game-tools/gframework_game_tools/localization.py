# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Multi-domain GNU gettext (.po) catalog validator, formatter, and Godot project sync helper."""
from __future__ import annotations

import argparse
from dataclasses import dataclass
import json
from pathlib import Path
import re
import sys

from gframework_game_tools.po_codec import (
    LocalizationDiagnostic,
    has_han,
    parse_dotnet_format,
    parse_po_file,
    render_po_file,
    utf16_ordinal_key,
)

SCHEMA_VERSION = 1
DOMAIN_NAME_RE = re.compile(r"^[a-z0-9][a-z0-9_]*$")
LOCALE_CODE_RE = re.compile(r"^[A-Za-z0-9_-]+$")
TRANSLATIONS_HEAD_RE = re.compile(
    r"^[ \t]*locale/translations[ \t]*=[ \t]*PackedStringArray\(", re.MULTILINE,
)
FALLBACK_RE = re.compile(r'^[ \t]*locale/fallback[ \t]*=[ \t]*"(?P<locale>[^"\r\n]*)"[ \t]*\r?$', re.MULTILINE)
SECTION_RE = re.compile(r"^\[(?P<name>[^\]\r\n]+)\][ \t]*\r?$", re.MULTILINE)


class LocalizationConfigError(ValueError):
    """Raised when a localization manifest or formatting operation fails validation."""


@dataclass(frozen=True)
class LocaleSpec:
    """Configuration for a single managed locale."""

    code: str
    plural_forms: str
    disallow_han: bool = False
    allow_han_keys: frozenset[str] = frozenset()


@dataclass(frozen=True)
class DomainSpec:
    """Configuration for a single localization domain file."""

    name: str
    prefixes: tuple[str, ...]


@dataclass(frozen=True)
class LocalizationManifest:
    """Validated schema-v1 multi-domain localization configuration."""

    localization_dir: str
    project_godot: str
    default_locale: str
    locales: tuple[LocaleSpec, ...]
    domains: tuple[DomainSpec, ...]
    key_pattern: re.Pattern[str] | None
    default_domain: str | None
    require_sorted: bool
    soft_max_keys_per_domain: int

    @property
    def domain_names(self) -> frozenset[str]:
        return frozenset(item.name for item in self.domains)


@dataclass(frozen=True)
class _IndexedEntry:
    file: str
    domain: str
    line: int
    value: str
    arity: int | None
    indices: tuple[int, ...]


def _add(diags: list[LocalizationDiagnostic], file: str, line: int, code: str, msg: str) -> None:
    diags.append(LocalizationDiagnostic(file, line, 1, code, msg))


def _rel(root: Path, path: Path) -> str:
    return path.relative_to(root).as_posix()


def _to_res_path(project_dir: Path, path: Path) -> str:
    return "res://" + path.relative_to(project_dir).as_posix()


def load_manifest(path: Path) -> LocalizationManifest:
    """Load and validate a schema-v1 localization domains manifest."""
    if not path.is_file():
        raise LocalizationConfigError(f"Localization manifest not found: {path}")
    try:
        raw = json.loads(path.read_text(encoding="utf-8"))
    except json.JSONDecodeError as exc:
        raise LocalizationConfigError(f"Invalid JSON in manifest {path}: {exc}") from exc
    if not isinstance(raw, dict) or raw.get("schemaVersion") != SCHEMA_VERSION:
        raise LocalizationConfigError(f"Manifest {path} must declare schemaVersion: {SCHEMA_VERSION}.")

    localization_dir = str(raw.get("localizationDir", "game/localization")).strip("/")
    project_godot = str(raw.get("projectGodot", "game/project.godot")).strip("/")
    default_locale = str(raw.get("defaultLocale", "")).strip()
    locales_raw, domains_raw = raw.get("locales"), raw.get("domains")
    if not isinstance(locales_raw, list) or not locales_raw:
        raise LocalizationConfigError("Manifest must declare a non-empty locales list.")
    if not isinstance(domains_raw, list) or not domains_raw:
        raise LocalizationConfigError("Manifest must declare a non-empty domains list.")

    locales: list[LocaleSpec] = []
    seen_locales: set[str] = set()
    for item in locales_raw:
        if not isinstance(item, dict):
            raise LocalizationConfigError("Each locale entry must be an object.")
        code = str(item.get("code", "")).strip()
        if not LOCALE_CODE_RE.fullmatch(code) or code in seen_locales:
            raise LocalizationConfigError(f"Invalid or duplicate locale code: {code!r}")
        seen_locales.add(code)
        allow_han = item.get("allowHanKeys", [])
        if not isinstance(allow_han, list) or not all(isinstance(k, str) for k in allow_han):
            raise LocalizationConfigError(f"allowHanKeys for locale {code!r} must be a list of strings.")
        plural_forms = str(item.get("pluralForms", "")).strip()
        if any(ord(ch) < 0x20 or ord(ch) == 0x7F for ch in plural_forms):
            raise LocalizationConfigError(f"pluralForms for locale {code!r} must not contain control characters.")
        locales.append(LocaleSpec(
            code=code,
            plural_forms=plural_forms,
            disallow_han=bool(item.get("disallowHan", False)),
            allow_han_keys=frozenset(allow_han),
        ))
    if default_locale not in seen_locales:
        raise LocalizationConfigError(f"defaultLocale {default_locale!r} is not listed in locales.")

    domains: list[DomainSpec] = []
    seen_domains: set[str] = set()
    seen_prefixes: set[str] = set()
    for item in domains_raw:
        if not isinstance(item, dict):
            raise LocalizationConfigError("Each domain entry must be an object.")
        name = str(item.get("name", "")).strip()
        if not DOMAIN_NAME_RE.fullmatch(name) or name in seen_domains:
            raise LocalizationConfigError(f"Invalid or duplicate domain name: {name!r}")
        seen_domains.add(name)
        prefixes_raw = item.get("prefixes", [])
        if not isinstance(prefixes_raw, list) or not all(isinstance(p, str) for p in prefixes_raw):
            raise LocalizationConfigError(f"prefixes for domain {name!r} must be a list of strings.")
        cleaned: list[str] = []
        for prefix in prefixes_raw:
            norm = prefix.strip().rstrip(".")
            if not norm or norm in seen_prefixes:
                raise LocalizationConfigError(f"Empty or duplicate prefix {prefix!r} in domain {name!r}.")
            seen_prefixes.add(norm)
            cleaned.append(norm)
        domains.append(DomainSpec(name=name, prefixes=tuple(cleaned)))

    default_domain_raw = raw.get("defaultDomain")
    default_domain = None if default_domain_raw is None else str(default_domain_raw).strip()
    if default_domain is not None and default_domain not in seen_domains:
        raise LocalizationConfigError(f"defaultDomain {default_domain!r} is not declared in domains.")

    pattern_raw = raw.get("keyPattern")
    key_pattern = re.compile(pattern_raw) if isinstance(pattern_raw, str) and pattern_raw else None
    return LocalizationManifest(
        localization_dir=localization_dir,
        project_godot=project_godot,
        default_locale=default_locale,
        locales=tuple(locales),
        domains=tuple(domains),
        key_pattern=key_pattern,
        default_domain=default_domain,
        require_sorted=bool(raw.get("requireSorted", True)),
        soft_max_keys_per_domain=int(raw.get("softMaxKeysPerDomain", 800)),
    )


def route_key(key: str, manifest: LocalizationManifest) -> str | None:
    """Resolve the canonical domain name for a key using longest dot-bounded prefix matching."""
    best_domain: str | None = None
    best_len = -1
    for domain in manifest.domains:
        for prefix in domain.prefixes:
            if (key == prefix or key.startswith(prefix + ".")) and len(prefix) > best_len:
                best_len = len(prefix)
                best_domain = domain.name
    return best_domain if best_domain is not None else manifest.default_domain


def discover_po_files(localization_dir: Path) -> list[Path]:
    """Return deterministically sorted .po files recursively under localization_dir."""
    if not localization_dir.is_dir():
        return []
    return sorted(
        (p for p in localization_dir.rglob("*.po") if p.is_file()),
        key=lambda p: p.relative_to(localization_dir).as_posix(),
    )


def _find_section_span(text: str, section_name: str) -> tuple[int, int] | None:
    """Return (body_start, body_end) slice bounds for the named top-level INI section."""
    matches = list(SECTION_RE.finditer(text))
    for idx, match in enumerate(matches):
        if match.group("name") == section_name:
            return match.end(), (matches[idx + 1].start() if idx + 1 < len(matches) else len(text))
    return None


def _skip_ws_and_comments(text: str, pos: int) -> int:
    length = len(text)
    while pos < length:
        if text[pos] in " \t\r\n":
            pos += 1
        elif text[pos] == ";":
            nl = text.find("\n", pos)
            pos = length if nl < 0 else nl + 1
        else:
            break
    return pos


def _decode_godot_quoted(token: str) -> str | None:
    try:
        decoded = json.loads(token)
    except json.JSONDecodeError:
        decoded = token[1:-1]
    return decoded if isinstance(decoded, str) else None


def _find_packed_string_array(section_text: str) -> tuple[int, int, list[str]] | None:
    """Scan locale/translations=PackedStringArray(...) in linear time, honoring ';' comments."""
    length, found = len(section_text), None
    for head in TRANSLATIONS_HEAD_RE.finditer(section_text):
        pos, items = head.end(), []
        while True:
            pos = _skip_ws_and_comments(section_text, pos)
            if pos >= length:
                break
            if section_text[pos] == ")":
                found = (head.start(), pos + 1, items)
                break
            if section_text[pos] != '"':
                break
            q = pos + 1
            while q < length and section_text[q] != '"':
                q += 2 if section_text[q] == "\\" else 1
            if q >= length:
                break
            decoded = _decode_godot_quoted(section_text[pos:q + 1])
            if decoded is not None:
                items.append(decoded)
            pos = _skip_ws_and_comments(section_text, q + 1)
            if pos < length and section_text[pos] == ",":
                pos += 1
            elif pos < length and section_text[pos] == ")":
                found = (head.start(), pos + 1, items)
                break
            else:
                break
    return found


def _check_project_registration(
    root: Path, manifest: LocalizationManifest, expected_resources: list[str], diags: list[LocalizationDiagnostic],
) -> None:
    project_path, rel_project = root / manifest.project_godot, manifest.project_godot
    if not project_path.is_file():
        _add(diags, rel_project, 1, "L10N006", "Godot project file is missing.")
        return
    text = project_path.read_text(encoding="utf-8")
    span = _find_section_span(text, "internationalization")
    section = text[span[0]:span[1]] if span is not None else ""
    fallbacks = list(FALLBACK_RE.finditer(section))
    if not fallbacks or fallbacks[-1].group("locale") != manifest.default_locale:
        _add(diags, rel_project, 1, "L10N006", f"Set the Godot locale fallback to {manifest.default_locale}.")
    parsed_array = _find_packed_string_array(section)
    actual = parsed_array[2] if parsed_array is not None else []
    if actual != expected_resources:
        missing = [item for item in expected_resources if item not in actual]
        extra = [item for item in actual if item not in expected_resources]
        parts = [p for p in (f"missing={missing}" if missing else "", f"extra={extra}" if extra else "") if p]
        detail = "; ".join(parts) if parts else "order differs from canonical sorted list"
        _add(diags, rel_project, 1, "L10N006", f"locale/translations in {rel_project} is out of sync ({detail}).")


def _index_locale(
    root: Path, manifest: LocalizationManifest, locale: LocaleSpec,
    po_files: list[Path], diags: list[LocalizationDiagnostic],
) -> dict[str, _IndexedEntry]:
    indexed: dict[str, _IndexedEntry] = {}
    for po_path in po_files:
        rel_path, domain = _rel(root, po_path), po_path.stem
        if domain not in manifest.domain_names:
            _add(diags, rel_path, 1, "L10N008", f"Domain file '{domain}.po' is not declared in domains manifest.")
        parsed = parse_po_file(po_path, rel_path, locale.code)
        diags.extend(parsed.diagnostics)

        previous_key: str | None = None
        for entry in parsed.entries:
            if manifest.key_pattern is not None and not manifest.key_pattern.fullmatch(entry.key):
                _add(diags, rel_path, entry.line, "L10N004", f"Invalid translation key '{entry.key}'.")
            if locale.disallow_han and entry.key not in locale.allow_han_keys and has_han(entry.value):
                _add(diags, rel_path, entry.line, "L10N003", f"Untranslated Han character(s) found in {locale.code} translation for '{entry.key}'.")
            expected_domain = route_key(entry.key, manifest)
            if expected_domain is None:
                _add(diags, rel_path, entry.line, "L10N008", f"Translation key '{entry.key}' does not match any configured domain prefix.")
            elif expected_domain != domain:
                expected_rel = f"{manifest.localization_dir}/{locale.code}/{expected_domain}.po"
                _add(diags, rel_path, entry.line, "L10N008", f"Key '{entry.key}' belongs in '{expected_rel}', found in '{rel_path}'.")
            if manifest.require_sorted and previous_key is not None and utf16_ordinal_key(entry.key) < utf16_ordinal_key(previous_key):
                _add(diags, rel_path, entry.line, "L10N009", f"Key '{entry.key}' is out of Ordinal sort order after '{previous_key}'.")
            previous_key = entry.key

            fmt = parse_dotnet_format(entry.value)
            if fmt is None:
                _add(diags, rel_path, entry.line, "L10N005", f"Invalid .NET composite format for '{entry.key}'. Escape literal braces.")
                arity, indices = None, ()
            else:
                arity, indices = fmt

            existing = indexed.get(entry.key)
            if existing is not None:
                _add(diags, rel_path, entry.line, "L10N003", f"Duplicate translation key '{entry.key}' (first defined at {existing.file}:{existing.line}).")
            else:
                indexed[entry.key] = _IndexedEntry(rel_path, domain, entry.line, entry.value, arity, indices)
    return indexed


def check_catalogs(root: Path, manifest_path: Path) -> tuple[list[LocalizationDiagnostic], dict[str, int]]:
    """Validate multi-domain PO catalogs, cross-file uniqueness, parity, routing, sorting, and registration."""
    manifest = load_manifest(manifest_path)
    loc_root = root / manifest.localization_dir
    diags: list[LocalizationDiagnostic] = []
    if not loc_root.is_dir():
        _add(diags, manifest.localization_dir, 1, "L10N006", f"Localization directory '{manifest.localization_dir}' is missing.")
        return diags, {}

    for flat_po in sorted(loc_root.glob("*.po")):
        rel_flat = _rel(root, flat_po)
        _add(diags, rel_flat, 1, "L10N006", f"Legacy flat catalog '{rel_flat}' must be split into locale subdirectories.")

    known_codes = {item.code for item in manifest.locales}
    for subdir in sorted(p for p in loc_root.iterdir() if p.is_dir()):
        if subdir.name not in known_codes and any(subdir.rglob("*.po")):
            rel_sub = _rel(root, subdir)
            _add(diags, rel_sub, 1, "L10N006", f"Undeclared locale directory '{rel_sub}' contains .po files.")

    locale_files: dict[str, list[Path]] = {}
    locale_indexes: dict[str, dict[str, _IndexedEntry]] = {}
    for locale in manifest.locales:
        locale_dir = loc_root / locale.code
        if not locale_dir.is_dir():
            _add(diags, f"{manifest.localization_dir}/{locale.code}", 1, "L10N006", f"Locale directory '{manifest.localization_dir}/{locale.code}' is missing.")
            locale_files[locale.code], locale_indexes[locale.code] = [], {}
            continue
        for nested in sorted(p for p in locale_dir.rglob("*.po") if p.is_file() and p.parent != locale_dir):
            rel_nested = _rel(root, nested)
            _add(diags, rel_nested, 1, "L10N006", f"Nested catalog '{rel_nested}' is not allowed inside '{manifest.localization_dir}/{locale.code}'.")
        files = sorted((p for p in locale_dir.glob("*.po") if p.is_file()), key=lambda p: p.name)
        if not files:
            _add(diags, _rel(root, locale_dir), 1, "L10N006", f"Locale directory '{_rel(root, locale_dir)}' contains no .po catalogs.")
        locale_files[locale.code] = files
        locale_indexes[locale.code] = _index_locale(root, manifest, locale, files, diags)

    base_code = manifest.default_locale
    base_domains = {p.name for p in locale_files.get(base_code, [])}
    base_index = locale_indexes.get(base_code, {})
    for locale in manifest.locales:
        if locale.code == base_code:
            continue
        other_domains = {p.name for p in locale_files.get(locale.code, [])}
        for missing_file in sorted(base_domains - other_domains):
            _add(diags, f"{manifest.localization_dir}/{locale.code}/{missing_file}", 1, "L10N003", f"Missing domain catalog '{missing_file}' for locale {locale.code}.")
        for extra_file in sorted(other_domains - base_domains):
            _add(diags, f"{manifest.localization_dir}/{locale.code}/{extra_file}", 1, "L10N003", f"Extra domain catalog '{extra_file}' for locale {locale.code} not present in {base_code}.")

        other_index = locale_indexes.get(locale.code, {})
        for key, base_entry in base_index.items():
            other_entry = other_index.get(key)
            if other_entry is None:
                expected = f"{manifest.localization_dir}/{locale.code}/{base_entry.domain}.po"
                _add(diags, expected, 1, "L10N003", f"Missing {locale.code} translation for key '{key}' in {expected}.")
                continue
            if other_entry.domain != base_entry.domain:
                _add(diags, other_entry.file, other_entry.line, "L10N003", f"Key '{key}' is in '{other_entry.domain}.po' for {locale.code}, but in '{base_entry.domain}.po' for {base_code}.")
            if (base_entry.arity is not None and other_entry.arity is not None
                    and (base_entry.arity != other_entry.arity or base_entry.indices != other_entry.indices)):
                _add(diags, other_entry.file, other_entry.line, "L10N005",
                     f"Placeholder mismatch for '{key}' in {other_entry.file}: expected {base_entry.arity} argument(s) {list(base_entry.indices)} to match {base_entry.file}, found {other_entry.arity} {list(other_entry.indices)}.")
        for key, other_entry in other_index.items():
            if key not in base_index:
                _add(diags, other_entry.file, other_entry.line, "L10N003", f"Extra translation key '{key}' in {other_entry.file} is not present in {base_code}.")

    project_dir = (root / manifest.project_godot).parent
    expected_resources = sorted(_to_res_path(project_dir, p) for files in locale_files.values() for p in files)
    _check_project_registration(root, manifest, expected_resources, diags)
    return sorted(set(diags)), {code: len(entries) for code, entries in locale_indexes.items()}


def _update_project_godot_text(text: str, resources: list[str], default_locale: str) -> str:
    quoted = ", ".join(json.dumps(item, ensure_ascii=False) for item in resources)
    trans_line = f"locale/translations=PackedStringArray({quoted})"
    fallback_line = f'locale/fallback="{default_locale}"'
    span = _find_section_span(text, "internationalization")
    if span is None:
        suffix = "" if text.endswith("\n") or not text else "\n"
        return f"{text}{suffix}\n[internationalization]\n\n{fallback_line}\n{trans_line}\n"

    body_start, body_end = span
    section = text[body_start:body_end]
    fallbacks = list(FALLBACK_RE.finditer(section))
    if fallbacks:
        fb = fallbacks[-1]
        section = section[:fb.start()] + fallback_line + section[fb.end():]
    else:
        section = "\n" + fallback_line + section
    parsed_array = _find_packed_string_array(section)
    if parsed_array is not None:
        section = section[:parsed_array[0]] + trans_line + section[parsed_array[1]:]
    else:
        fb_after = list(FALLBACK_RE.finditer(section))
        insert_at = fb_after[-1].end() if fb_after else 0
        section = section[:insert_at] + "\n" + trans_line + section[insert_at:]
    return text[:body_start] + section + text[body_end:]


def format_catalogs(
    root: Path, manifest_path: Path, *, migrate_flat: bool = False, check_only: bool = False,
) -> dict[str, object]:
    """Route, sort, and serialize locale catalogs and synchronize project.godot.

    Sequence: (1) preflight validation (project file, stray flat files, undeclared/nested dirs,
    parse/duplicate/routing checks); (2) plan desired domain files and project diff (return early
    on check_only); (3) write domain .po files; (4) verify post-write round-trip parse and
    key-value identity before deleting any source file so legacy catalogs stay intact on error;
    (5) remove stale/migrated sources; (6) write project.godot. Failures after step (3) do not
    roll back already-written domain files.
    """
    manifest = load_manifest(manifest_path)
    loc_root = root / manifest.localization_dir
    project_path = root / manifest.project_godot
    if not project_path.is_file():
        raise LocalizationConfigError(f"Godot project file not found: {project_path}")

    known_codes = {item.code for item in manifest.locales}
    if loc_root.is_dir():
        for flat_po in sorted(loc_root.glob("*.po")):
            if not migrate_flat or flat_po.stem not in known_codes:
                raise LocalizationConfigError(f"Legacy or undeclared flat catalog '{_rel(root, flat_po)}' must be migrated with --migrate-flat or removed.")
        for subdir in sorted(p for p in loc_root.iterdir() if p.is_dir()):
            if subdir.name not in known_codes and any(subdir.rglob("*.po")):
                raise LocalizationConfigError(f"Undeclared locale directory '{_rel(root, subdir)}' contains .po files.")

    pre_maps: dict[str, dict[str, str]] = {}
    flat_to_remove: list[Path] = []
    routed: dict[str, dict[str, list[tuple[str, str]]]] = {}

    for locale in manifest.locales:
        sources: list[Path] = []
        locale_dir = loc_root / locale.code
        if locale_dir.is_dir():
            nested = sorted(p for p in locale_dir.rglob("*.po") if p.is_file() and p.parent != locale_dir)
            if nested:
                raise LocalizationConfigError(f"Nested catalog '{_rel(root, nested[0])}' is not allowed under '{manifest.localization_dir}/{locale.code}'.")
            sources.extend(sorted((p for p in locale_dir.glob("*.po") if p.is_file()), key=lambda p: p.name))
        if migrate_flat and (loc_root / f"{locale.code}.po").is_file():
            flat = loc_root / f"{locale.code}.po"
            sources.append(flat)
            flat_to_remove.append(flat)
        if not sources:
            raise LocalizationConfigError(f"No .po catalog files found for locale {locale.code!r}.")

        locale_map: dict[str, str] = {}
        buckets: dict[str, list[tuple[str, str]]] = {}
        for source in sources:
            parsed = parse_po_file(source, _rel(root, source), locale.code)
            fatal = [d for d in parsed.diagnostics if d.code in ("L10N007", "L10N003")]
            if fatal:
                raise LocalizationConfigError(f"Cannot format {source}: {fatal[0].format_line()}")
            for entry in parsed.entries:
                if entry.key in locale_map:
                    raise LocalizationConfigError(f"Duplicate key '{entry.key}' in locale {locale.code!r} ({_rel(root, source)}:{entry.line}).")
                domain = route_key(entry.key, manifest)
                if domain is None:
                    raise LocalizationConfigError(f"Key '{entry.key}' in locale {locale.code!r} does not match any domain in {manifest_path}.")
                locale_map[entry.key] = entry.value
                buckets.setdefault(domain, []).append((entry.key, entry.value))
        pre_maps[locale.code] = locale_map
        routed[locale.code] = buckets

    active_domains = sorted({domain for buckets in routed.values() for domain in buckets})
    if not active_domains:
        raise LocalizationConfigError("No translation entries found across catalogs; refusing to clear domain files.")
    desired_files: dict[Path, str] = {}
    expected_resources: list[str] = []
    project_dir = project_path.parent
    for locale in manifest.locales:
        for domain in active_domains:
            target = loc_root / locale.code / f"{domain}.po"
            desired_files[target] = render_po_file(locale.code, locale.plural_forms, routed[locale.code].get(domain, []))
            expected_resources.append(_to_res_path(project_dir, target))
    expected_resources.sort()

    stale_files = [
        existing
        for locale in manifest.locales
        if (loc_root / locale.code).is_dir()
        for existing in sorted((loc_root / locale.code).glob("*.po"))
        if existing not in desired_files
    ]
    original_project = project_path.read_text(encoding="utf-8")
    updated_project = _update_project_godot_text(original_project, expected_resources, manifest.default_locale)

    changed_files = [
        _rel(root, target)
        for target, content in sorted(desired_files.items())
        if not target.is_file() or target.read_text(encoding="utf-8") != content
    ]
    changed_files.extend(_rel(root, p) for p in stale_files + flat_to_remove)
    if updated_project != original_project:
        changed_files.append(manifest.project_godot)

    counts = {code: len(entries) for code, entries in pre_maps.items()}
    if check_only:
        return {"changed": bool(changed_files), "changedFiles": changed_files, "counts": counts}

    for target, content in sorted(desired_files.items()):
        target.parent.mkdir(parents=True, exist_ok=True)
        if not target.is_file() or target.read_text(encoding="utf-8") != content:
            target.write_text(content, encoding="utf-8", newline="\n")

    for locale in manifest.locales:
        post_map: dict[str, str] = {}
        for domain in active_domains:
            target = loc_root / locale.code / f"{domain}.po"
            parsed = parse_po_file(target, _rel(root, target), locale.code)
            if parsed.diagnostics:
                raise RuntimeError(f"Post-write validation failed for {target}: {parsed.diagnostics[0].format_line()}")
            for entry in parsed.entries:
                post_map[entry.key] = entry.value
        if post_map != pre_maps[locale.code]:
            raise RuntimeError(f"Post-write identity mismatch for locale {locale.code}.")

    for stale in stale_files + flat_to_remove:
        if stale.is_file():
            stale.unlink()
    if updated_project != original_project:
        project_path.write_text(updated_project, encoding="utf-8", newline="\n")

    return {"changed": bool(changed_files), "changedFiles": changed_files, "counts": counts}


def cli_main(
    argv: list[str] | None = None, *, root: Path | None = None,
    default_manifest: str = "scripts/localization/domains.json",
) -> int:
    """Shared CLI entrypoint for multi-domain PO catalog validation and formatting."""
    parser = argparse.ArgumentParser(description="Validate or format multi-domain GNU gettext .po catalogs.")
    parser.add_argument("mode", choices=("check", "format"))
    parser.add_argument("--root", type=Path, default=root or Path.cwd())
    parser.add_argument("--manifest", type=Path, default=None)
    parser.add_argument("--migrate-flat", action="store_true")
    parser.add_argument("--check", action="store_true")
    parser.add_argument("--json", action="store_true")
    args = parser.parse_args(argv)

    repo_root = args.root.resolve()
    manifest_path = (args.manifest if args.manifest is not None else repo_root / default_manifest).resolve()
    try:
        if args.mode == "check":
            diags, counts = check_catalogs(repo_root, manifest_path)
            if args.json:
                print(json.dumps({"counts": counts, "violations": [d.format_line() for d in diags]},
                                 ensure_ascii=False, indent=2))
            else:
                for diag in diags:
                    print(diag.format_line())
                summary = ", ".join(f"{code}={count}" for code, count in counts.items())
                print(f"Localization catalogs ({summary}): {len(diags)} violation(s).")
            return 0 if not diags else 1

        result = format_catalogs(repo_root, manifest_path, migrate_flat=args.migrate_flat, check_only=args.check)
        if args.json:
            print(json.dumps(result, ensure_ascii=False, indent=2))
        else:
            status = "needs formatting" if (args.check and result["changed"]) else "formatted"
            print(f"Localization catalogs {status}: {len(result['changedFiles'])} file(s), counts={result['counts']}.")
        return 1 if (args.check and result["changed"]) else 0
    except LocalizationConfigError as exc:
        print(f"ERROR: {exc}", file=sys.stderr)
        return 1
