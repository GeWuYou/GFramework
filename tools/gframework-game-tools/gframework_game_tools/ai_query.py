# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Offline GFramework API capability/XML-doc search, type/member inspection, and IL signature lookup."""
from __future__ import annotations

from contextlib import contextmanager
import json
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import time
from typing import TYPE_CHECKING, Any

if TYPE_CHECKING:
    from collections.abc import Iterator
    from .ai_discovery import CapabilityEntry, GeneratedSymbolEntry, PackageGraph, XmlDocMember

_TOKEN_RE = re.compile(r"[A-Za-z0-9_.+-]+")
_BACKTICK_ARITY_RE = re.compile(r"`{1,2}\d+")
_MEMBER_KIND_ORDER: dict[str, int] = {
    "constructor": 0,
    "property": 1,
    "method": 2,
    "event": 3,
    "field": 4,
}


def _strip_cref_prefix(cref: str) -> str:
    if len(cref) > 2 and cref[1] == ":" and cref[0] in "TMPFE!":
        return cref[2:]
    return cref


def _split_generic_args(inner: str) -> list[str]:
    parts: list[str] = []
    depth = 0
    buf: list[str] = []
    for ch in inner:
        if ch == "<":
            depth += 1
        elif ch == ">":
            depth = max(0, depth - 1)
        elif ch == "," and depth == 0:
            parts.append("".join(buf).strip())
            buf = []
            continue
        buf.append(ch)
    parts.append("".join(buf).strip())
    return parts


def _angle_to_backtick(name: str) -> str:
    """Convert C# generic angle-bracket syntax (``Foo<T, U>``) to CLR arity notation (``Foo`2``)."""
    out: list[str] = []
    idx = 0
    length = len(name)
    while idx < length:
        ch = name[idx]
        if ch == "<":
            depth = 1
            end = idx + 1
            while end < length and depth > 0:
                if name[end] == "<":
                    depth += 1
                elif name[end] == ">":
                    depth -= 1
                end += 1
            if depth == 0:
                inner = name[idx + 1 : end - 1]
                arity = max(1, len(_split_generic_args(inner)))
                out.append(f"`{arity}")
                idx = end
                continue
        out.append(ch)
        idx += 1
    return "".join(out)


def _strip_generic_suffix(name: str) -> str:
    """Strip both ``<...>`` and CLR `` `N `` / `` ``N `` generic arity suffixes for bare-name lookup."""
    return _BACKTICK_ARITY_RE.sub("", _angle_to_backtick(name))


def _install_status_for_package(
    graph: PackageGraph, package_id: str
) -> tuple[bool, str, str | None, tuple[str, ...], dict[str, list[str]]]:
    key = package_id.lower()
    matching = [inst for inst in graph.package_instances if inst.package_id.lower() == key]
    if not matching:
        return False, f"[AVAILABLE: {package_id or 'unknown'}]", None, (), {}
    versions_map = {inst.version: list(inst.projects) for inst in matching}
    all_projects = tuple(sorted({p for inst in matching for p in inst.projects}))
    if len(matching) == 1:
        inst = matching[0]
        tag = f"[INSTALLED in {', '.join(inst.projects)}]" if inst.projects else "[INSTALLED]"
        return True, tag, inst.version, inst.projects, versions_map
    detail = "; ".join(f"{inst.version} in {', '.join(inst.projects)}" for inst in matching)
    return True, f"[INSTALLED (CONFLICT): {detail}]", matching[-1].version, all_projects, versions_map


def _score_match(query_lower: str, tokens: list[str], primary_fields: tuple[str, ...], body: str) -> int:
    if not query_lower or query_lower == "*":
        return 10
    body_lower = body.lower()
    if not all(tok in body_lower for tok in tokens):
        return 0
    score = 15
    for field in primary_fields:
        fl = field.lower()
        if not fl:
            continue
        short = fl.rsplit(".", 1)[-1]
        if query_lower == fl or query_lower == short:
            score = max(score, 100)
        elif fl.startswith(query_lower) or short.startswith(query_lower):
            score = max(score, 65)
        elif query_lower in fl:
            score = max(score, 40)
    if query_lower in body_lower:
        score += 10
    return score


def _serialize_conflicts(conflicts: dict[str, dict[str, tuple[str, ...]]]) -> dict[str, dict[str, list[str]]]:
    return {
        pkg_id: {ver: list(projs) for ver, projs in ver_map.items()}
        for pkg_id, ver_map in conflicts.items()
    }


def _install_status_for_generated_symbol(
    graph: PackageGraph, sym: GeneratedSymbolEntry
) -> tuple[bool, str, str | None, tuple[str, ...]]:
    for pkg_id in (sym.package_id, *sym.bundled_in):
        if not pkg_id:
            continue
        installed, tag, version, projects, _ = _install_status_for_package(graph, pkg_id)
        if installed:
            return True, tag, version, projects
    return False, f"[AVAILABLE: {sym.package_id or 'unknown'}]", None, ()


def search_api(
    graph: PackageGraph,
    query: str,
    *,
    installed_only: bool = False,
    limit: int = 20,
) -> dict[str, Any]:
    """Search ``ai/capability-map.json`` (capabilities + generated symbols) and installed XML docs."""
    from .ai_discovery import load_capability_map, load_generated_symbols, load_xml_doc_members

    query_clean = query.strip()
    query_lower = query_clean.lower()
    tokens = [t.lower() for t in _TOKEN_RE.findall(query_clean)] if query_clean and query_clean != "*" else []

    capabilities = load_capability_map(graph.capability_map_path)
    generated_symbols = load_generated_symbols(graph.capability_map_path)
    xml_members = load_xml_doc_members(graph)
    scored: list[tuple[int, int, str, dict[str, Any]]] = []

    for cap in capabilities:
        installed, tag, version, projects, versions_map = _install_status_for_package(graph, cap.package_id)
        if installed_only and not installed:
            continue
        haystack = " ".join((
            cap.id, cap.domain, cap.intent, cap.package_id, " ".join(cap.entry_types),
            cap.headless_escape_hatch, " ".join(cap.never_hand_roll), cap.when_not_to_use, cap.skill,
        ))
        entry_variants: list[str] = []
        for et in cap.entry_types:
            entry_variants.append(et)
            bare_et = _strip_generic_suffix(et)
            if bare_et != et:
                entry_variants.append(bare_et)
        score = _score_match(query_lower, tokens, (cap.id, cap.domain, cap.package_id, *entry_variants), haystack)
        if score <= 0:
            continue
        if installed:
            score += 5
        scored.append((
            -score,
            0,
            cap.id.lower(),
            {
                "source": "capability",
                "id": cap.id,
                "domain": cap.domain,
                "intent": cap.intent,
                "packageId": cap.package_id,
                "version": version,
                "versions": versions_map,
                "versionConflict": len(versions_map) > 1,
                "installed": installed,
                "projects": list(projects),
                "statusTag": tag,
                "entryTypes": list(cap.entry_types),
                "headlessEscapeHatch": cap.headless_escape_hatch,
                "neverHandRoll": list(cap.never_hand_roll),
                "optional": cap.optional,
                "whenNotToUse": cap.when_not_to_use,
                "skill": cap.skill,
            },
        ))

    for sym in generated_symbols:
        installed, tag, version, projects = _install_status_for_generated_symbol(graph, sym)
        if installed_only and not installed:
            continue
        member_text = " ".join(f"{m.signature} {m.summary}" for m in sym.members)
        primary_fields: list[str] = [sym.name, sym.short_name]
        qualified_members: list[str] = []
        for alias in sym.aliases:
            primary_fields.append(alias)
            stripped_alias = alias.strip("[]")
            if stripped_alias and stripped_alias != alias:
                primary_fields.append(stripped_alias)
        for mem in sym.members:
            primary_fields.append(mem.signature)
            for tok in _TOKEN_RE.findall(mem.signature):
                qname = f"{sym.short_name}.{tok}"
                primary_fields.append(qname)
                qualified_members.append(qname)
        haystack = " ".join((
            sym.name,
            sym.short_name,
            " ".join(sym.aliases),
            sym.summary,
            sym.package_id,
            " ".join(sym.bundled_in),
            " ".join(sym.required_additional_files),
            member_text,
            " ".join(qualified_members),
            sym.skill,
        ))
        score = _score_match(query_lower, tokens, tuple(primary_fields), haystack)
        if score <= 0:
            continue
        if installed:
            score += 6
        scored.append((
            -score,
            1,
            sym.name.lower(),
            {
                "source": "generated_symbol",
                "kind": sym.kind,
                "name": sym.name,
                "shortName": sym.short_name,
                "aliases": list(sym.aliases),
                "summary": sym.summary,
                "packageId": sym.package_id,
                "version": version,
                "installed": installed,
                "projects": list(projects),
                "statusTag": tag,
                "requiredAdditionalFiles": list(sym.required_additional_files),
                "skill": sym.skill,
            },
        ))

    for member in xml_members:
        haystack = " ".join((
            member.full_name, member.short_name, member.declaring_type, member.signature,
            member.summary, member.remarks, member.package_id, member.assembly_name,
        ))
        decl_short = member.declaring_type.rsplit(".", 1)[-1]
        bare_full = _strip_generic_suffix(member.full_name)
        bare_short = _strip_generic_suffix(member.short_name)
        primary = (
            member.full_name,
            member.short_name,
            bare_full,
            bare_short,
            f"{decl_short}.{member.short_name}",
            f"{_strip_generic_suffix(decl_short)}.{bare_short}",
        )
        score = _score_match(query_lower, tokens, primary, haystack)
        if score <= 0:
            continue
        if member.kind == "type":
            score += 6
        tag = f"[INSTALLED in {', '.join(member.projects)}]" if member.projects else "[INSTALLED]"
        scored.append((
            -score,
            2 if member.kind == "type" else 3,
            f"{member.full_name.lower()}:{member.package_version}:{member.xml_id.lower()}",
            {
                "source": "xml_doc",
                "kind": member.kind,
                "name": member.full_name,
                "shortName": member.short_name,
                "signature": member.signature,
                "declaringType": member.declaring_type,
                "summary": member.summary,
                "packageId": member.package_id,
                "version": member.package_version,
                "installed": True,
                "projects": list(member.projects),
                "statusTag": tag,
            },
        ))

    scored.sort(key=lambda item: (item[0], item[1], item[2]))
    return {
        "query": query_clean,
        "root": str(graph.root),
        "primaryVersion": graph.primary_version,
        "installedOnly": installed_only,
        "capabilityMap": str(graph.capability_map_path) if graph.capability_map_path else None,
        "installedPackages": [
            {"packageId": inst.package_id, "version": inst.version, "projects": list(inst.projects)}
            for inst in graph.package_instances
        ],
        "versionConflicts": _serialize_conflicts(graph.version_conflicts),
        "warnings": list(graph.warnings),
        "totalMatches": len(scored),
        "results": [item[3] for item in scored[: max(1, limit)]],
    }


def format_search_markdown(payload: dict[str, Any]) -> str:
    """Format ``search_api`` payload as compact Markdown."""
    lines = [
        f"## GFramework API Search: `{payload['query']}`",
        f"- Matches: {len(payload['results'])} of {payload['totalMatches']}"
        + (f" (GFramework {payload['primaryVersion']})" if payload.get("primaryVersion") else ""),
    ]
    for warning in payload.get("warnings") or ():
        lines.append(f"- WARNING: {warning}")
    if payload.get("versionConflicts"):
        lines.append("- WARNING: Conflicting GFramework versions detected across projects:")
        for pkg_id, ver_map in sorted(payload["versionConflicts"].items()):
            detail = ", ".join(f"{ver} ({'/'.join(projs)})" for ver, projs in sorted(ver_map.items()))
            lines.append(f"  - `{pkg_id}`: {detail}")
    if not payload["results"]:
        lines.append("\nNo matching capabilities, source-generated symbols, or installed XML documentation members found.")
        return "\n".join(lines)

    for item in payload["results"]:
        lines.append("")
        if item["source"] == "capability":
            lines.append(f"### `{item['id']}` ({item['domain'] or 'capability'}) {item['statusTag']}")
            if item.get("intent"):
                lines.append(f"- Intent: {item['intent']}")
            if item.get("entryTypes"):
                lines.append("- Entry types: " + ", ".join(f"`{t}`" for t in item["entryTypes"]))
            if item.get("headlessEscapeHatch"):
                lines.append(f"- Headless escape hatch: `{item['headlessEscapeHatch']}`")
            if item.get("neverHandRoll"):
                lines.append("- Never hand-roll: " + "; ".join(item["neverHandRoll"]))
        elif item["source"] == "generated_symbol":
            lines.append(f"### `{item['name']}` ({item['kind']}) {item['statusTag']}")
            lines.append(f"- Generator package: `{item['packageId']}`" + (f" `{item['version']}`" if item.get("version") else ""))
            if item.get("requiredAdditionalFiles"):
                lines.append("- AdditionalFiles: " + ", ".join(f"`{p}`" for p in item["requiredAdditionalFiles"]))
            if item.get("summary"):
                lines.append(f"- Summary: {item['summary']}")
        else:
            lines.append(f"### `{item['name']}` ({item['kind']}) {item['statusTag']}")
            lines.append(f"- Package: `{item['packageId']}` `{item['version']}`")
            if item.get("summary"):
                lines.append(f"- Summary: {item['summary']}")
    return "\n".join(lines)


@contextmanager
def _dotnet_inspect_lock(timeout_seconds: float = 45.0) -> Iterator[None]:
    """Serialize ``dnx dotnet-inspect`` invocations across processes to avoid .nupkg cache lock races."""
    lock_path = Path(tempfile.gettempdir()) / "gft-dotnet-inspect.lock"
    fh = lock_path.open("a+b")
    locked = False
    try:
        if sys.platform.startswith("win"):
            import msvcrt

            deadline = time.monotonic() + timeout_seconds
            while True:
                try:
                    fh.seek(0)
                    msvcrt.locking(fh.fileno(), msvcrt.LK_NBLCK, 1)
                    locked = True
                    break
                except OSError as exc:
                    if time.monotonic() >= deadline:
                        raise TimeoutError(
                            f"Timed out after {timeout_seconds:.0f}s waiting for cross-process dotnet-inspect lock."
                        ) from exc
                    time.sleep(0.1)
        else:
            import fcntl

            fcntl.flock(fh.fileno(), fcntl.LOCK_EX)
            locked = True
        yield
    finally:
        if locked:
            try:
                if sys.platform.startswith("win"):
                    import msvcrt

                    fh.seek(0)
                    msvcrt.locking(fh.fileno(), msvcrt.LK_UNLCK, 1)
                else:
                    import fcntl

                    fcntl.flock(fh.fileno(), fcntl.LOCK_UN)
            except OSError:
                pass
        try:
            fh.close()
        except OSError:
            pass


def _inspect_signatures(
    full_type_name: str,
    dll_path: Path | None,
    *,
    member_name: str | None = None,
) -> dict[str, Any]:
    if not full_type_name:
        return {"available": False, "command": None, "output": None, "note": "No CLR type name resolved for IL inspection."}
    if dll_path is None or not dll_path.is_file():
        return {"available": False, "command": None, "output": None, "note": f"Resolved assembly DLL not found on disk for {full_type_name}."}
    cmd = ["dnx", "-y", "dotnet-inspect", "--", "member", full_type_name]
    if member_name:
        cmd.append(member_name)
    cmd.extend(["--library", str(dll_path), "--offline", "-v", "d"])
    if not shutil.which("dnx"):
        return {
            "available": False,
            "command": cmd,
            "output": None,
            "note": "dnx is not available on PATH; install .NET 10 SDK with dnx to inspect exact IL signatures.",
        }
    proc: subprocess.CompletedProcess[str] | None = None
    try:
        with _dotnet_inspect_lock():
            for attempt in range(2):
                try:
                    proc = subprocess.run(cmd, capture_output=True, text=True, timeout=30, check=False)
                except (OSError, subprocess.SubprocessError) as exc:
                    return {"available": False, "command": cmd, "output": None, "note": f"dnx dotnet-inspect failed to execute: {exc}"}
                if proc.returncode == 0:
                    break
                combined = f"{proc.stderr or ''}\n{proc.stdout or ''}"
                if attempt == 0 and ("being used by another process" in combined or "IOException" in combined):
                    time.sleep(0.5)
                    continue
                break
    except (TimeoutError, OSError) as exc:
        return {"available": False, "command": cmd, "output": None, "note": f"Failed to acquire dotnet-inspect lock: {exc}"}
    assert proc is not None
    if proc.returncode != 0:
        detail = (proc.stderr or proc.stdout or "").strip()
        return {
            "available": False,
            "command": cmd,
            "output": None,
            "note": f"dnx dotnet-inspect exited with code {proc.returncode}" + (f": {detail}" if detail else "."),
        }
    return {"available": True, "command": cmd, "output": proc.stdout.strip(), "note": None}


def _find_matching_xml_member(members: list[XmlDocMember], target: str) -> XmlDocMember | None:
    raw = target.strip()
    if not raw:
        return None
    stripped = _strip_cref_prefix(raw)
    has_parens = "(" in stripped
    no_parens = stripped.split("(", 1)[0]
    clr_name = _angle_to_backtick(no_parens)
    clr_lower = clr_name.lower()
    bare_name = _strip_generic_suffix(no_parens)
    bare_lower = bare_name.lower()
    lowered = no_parens.lower()

    def pick(candidates: list[XmlDocMember]) -> XmlDocMember | None:
        if not candidates:
            return None
        candidates.sort(
            key=lambda m: (
                0 if m.kind == "type" else 1,
                0 if "`" not in m.full_name else 1,
                len(m.full_name),
                m.full_name,
                m.xml_id,
            )
        )
        return candidates[0]

    predicates = [
        lambda m: m.xml_id == raw,
        lambda m: m.xml_id.lower() == raw.lower(),
    ]
    if has_parens:
        predicates.extend([
            lambda m: _strip_cref_prefix(m.xml_id) == stripped,
            lambda m: _strip_cref_prefix(m.xml_id).lower() == stripped.lower(),
        ])
    predicates.extend([
        lambda m: m.full_name == no_parens or m.full_name == clr_name,
        lambda m: m.full_name.lower() == lowered or m.full_name.lower() == clr_lower,
        lambda m: (
            m.short_name in (no_parens, clr_name)
            or f"{m.declaring_type.rsplit('.', 1)[-1]}.{m.short_name}" in (no_parens, clr_name)
        ),
        lambda m: (
            m.short_name.lower() in (lowered, clr_lower)
            or f"{m.declaring_type.rsplit('.', 1)[-1]}.{m.short_name}".lower() in (lowered, clr_lower)
        ),
        lambda m: m.full_name.lower().endswith("." + lowered) or m.full_name.lower().endswith("." + clr_lower),
        lambda m: _strip_generic_suffix(m.full_name) == bare_name,
        lambda m: _strip_generic_suffix(m.full_name).lower() == bare_lower,
        lambda m: (
            _strip_generic_suffix(m.short_name) == bare_name
            or f"{_strip_generic_suffix(m.declaring_type.rsplit('.', 1)[-1])}.{_strip_generic_suffix(m.short_name)}" == bare_name
        ),
        lambda m: (
            _strip_generic_suffix(m.short_name).lower() == bare_lower
            or f"{_strip_generic_suffix(m.declaring_type.rsplit('.', 1)[-1])}.{_strip_generic_suffix(m.short_name)}".lower() == bare_lower
        ),
        lambda m: _strip_generic_suffix(m.full_name).lower().endswith("." + bare_lower),
    ])
    for predicate in predicates:
        match = pick([m for m in members if predicate(m)])
        if match is not None:
            return match
    return None


def _expand_name_variants(name: str) -> set[str]:
    clean = name.strip()
    if not clean:
        return set()
    variants = {clean, _angle_to_backtick(clean), _strip_generic_suffix(clean)}
    expanded: set[str] = set()
    for item in variants:
        low = item.lower()
        expanded.add(low)
        expanded.add(low.rsplit(".", 1)[-1])
    return expanded


def _match_capabilities_for_target(
    capabilities: list[CapabilityEntry], target: str, matched_member: XmlDocMember | None
) -> list[CapabilityEntry]:
    base_target = _strip_cref_prefix(target.strip()).split("(", 1)[0]
    lowered = base_target.lower()
    type_names = _expand_name_variants(base_target)
    if matched_member is not None:
        type_names.update(_expand_name_variants(matched_member.full_name))
        type_names.update(_expand_name_variants(matched_member.short_name))
        if matched_member.declaring_type:
            type_names.update(_expand_name_variants(matched_member.declaring_type))

    hits: list[CapabilityEntry] = []
    for cap in capabilities:
        if cap.id.lower() == lowered:
            hits.append(cap)
            continue
        entry_lowers: set[str] = set()
        for et in cap.entry_types:
            entry_lowers.update(_expand_name_variants(et))
        if type_names & entry_lowers:
            hits.append(cap)
            continue
        if matched_member is not None and cap.package_id.lower() == matched_member.package_id.lower():
            hits.append(cap)
    return hits


def _find_matching_generated_symbol(
    symbols: list[GeneratedSymbolEntry], target: str
) -> GeneratedSymbolEntry | None:
    raw = target.strip()
    if not raw:
        return None
    clean = raw.strip("[]")
    clean_lower = clean.lower()
    raw_lower = raw.lower()

    for sym in symbols:
        names = {sym.name.lower(), sym.short_name.lower()}
        for alias in sym.aliases:
            names.add(alias.lower())
            names.add(alias.strip("[]").lower())
        if raw_lower in names or clean_lower in names:
            return sym

    if "." in clean:
        type_part, member_part = clean.rsplit(".", 1)
        type_lower = type_part.lower()
        member_lower = member_part.lower()
        for sym in symbols:
            names = {sym.name.lower(), sym.short_name.lower()}
            for alias in sym.aliases:
                names.add(alias.strip("[]").lower())
            if type_lower in names:
                if any(member_lower in m.signature.lower() for m in sym.members):
                    return sym
    return None


def show_api(
    graph: PackageGraph,
    target: str,
    *,
    signatures: bool = False,
) -> dict[str, Any]:
    """Inspect a specific GFramework type, member, generated symbol, or capability from offline docs."""
    from .ai_discovery import load_capability_map, load_generated_symbols, load_xml_doc_members

    capabilities = load_capability_map(graph.capability_map_path)
    generated_symbols = load_generated_symbols(graph.capability_map_path)
    xml_members = load_xml_doc_members(graph)
    matched = _find_matching_xml_member(xml_members, target)
    matched_gen = _find_matching_generated_symbol(generated_symbols, target) if matched is None else None
    related_caps = _match_capabilities_for_target(capabilities, target, matched)

    if matched is None and matched_gen is None and not related_caps:
        return {
            "found": False,
            "query": target,
            "versionConflicts": _serialize_conflicts(graph.version_conflicts),
            "warnings": list(graph.warnings),
            "error": f"No installed XML documentation, source-generated symbol, or capability entry matched '{target}'.",
        }

    public_members: list[dict[str, str]] = []
    full_type_name = ""
    member_filter: str | None = None
    dll_path: Path | None = None
    package_id = ""
    package_version: str | None = None
    projects: list[str] = []
    required_additional_files: list[str] = []

    if matched is not None:
        package_id = matched.package_id
        package_version = matched.package_version
        projects = list(matched.projects)
        dll_path = matched.dll_path
        full_type_name = matched.full_name if matched.kind == "type" else matched.declaring_type
        if matched.kind != "type":
            member_filter = ".ctor" if matched.kind == "constructor" else _strip_generic_suffix(matched.short_name)
        if matched.kind == "type":
            type_members = [
                m for m in xml_members
                if m.kind != "type"
                and m.declaring_type == matched.full_name
                and m.package_id == matched.package_id
                and m.package_version == matched.package_version
            ]
            type_members.sort(key=lambda m: (_MEMBER_KIND_ORDER.get(m.kind, 9), m.signature.lower()))
            public_members = [
                {"kind": m.kind, "name": m.short_name, "signature": m.signature, "summary": m.summary}
                for m in type_members
            ]
    elif matched_gen is not None:
        package_id = matched_gen.package_id
        _, _, package_version, gen_projects = _install_status_for_generated_symbol(graph, matched_gen)
        projects = list(gen_projects)
        required_additional_files = list(matched_gen.required_additional_files)
        public_members = [
            {"kind": m.kind, "name": m.signature, "signature": m.signature, "summary": m.summary}
            for m in matched_gen.members
        ]
        if matched_gen.skill:
            related_caps = [c for c in capabilities if c.skill == matched_gen.skill][:2]
    else:
        primary_cap = related_caps[0]
        package_id = primary_cap.package_id
        _, _, package_version, pkg_projects, _ = _install_status_for_package(graph, package_id)
        projects = list(pkg_projects)
        if primary_cap.entry_types:
            full_type_name = primary_cap.entry_types[0]

    sig_payload: dict[str, Any] | None = None
    if signatures:
        if matched_gen is not None:
            sig_payload = {
                "available": False,
                "command": None,
                "output": None,
                "note": "Compile-time source-generated symbol (zero runtime DLL); see Public Members above.",
            }
        else:
            sig_payload = _inspect_signatures(full_type_name, dll_path, member_name=member_filter)

    return {
        "found": True,
        "query": target,
        "kind": matched.kind if matched else (matched_gen.kind if matched_gen else "capability"),
        "xmlId": matched.xml_id if matched else None,
        "name": matched.full_name if matched else (matched_gen.name if matched_gen else related_caps[0].id),
        "signature": matched.signature if matched else (matched_gen.short_name if matched_gen else related_caps[0].id),
        "packageId": package_id,
        "version": package_version,
        "projects": projects,
        "versionConflicts": _serialize_conflicts(graph.version_conflicts),
        "warnings": list(graph.warnings),
        "assembly": matched.assembly_name if matched else None,
        "dllPath": str(dll_path) if dll_path else None,
        "requiredAdditionalFiles": required_additional_files,
        "summary": matched.summary if matched else (matched_gen.summary if matched_gen else related_caps[0].intent),
        "remarks": matched.remarks if matched else "",
        "params": [{"name": k, "description": v} for k, v in matched.params] if matched else [],
        "returns": matched.returns if matched else "",
        "exceptions": [{"type": k, "description": v} for k, v in matched.exceptions] if matched else [],
        "members": public_members,
        "capabilities": [
            {
                "id": c.id,
                "domain": c.domain,
                "intent": c.intent,
                "packageId": c.package_id,
                "entryTypes": list(c.entry_types),
                "headlessEscapeHatch": c.headless_escape_hatch,
                "neverHandRoll": list(c.never_hand_roll),
                "skill": c.skill,
            }
            for c in related_caps
        ],
        "signatures": sig_payload,
    }


def format_show_markdown(payload: dict[str, Any]) -> str:
    """Format ``show_api`` payload as Markdown."""
    if not payload.get("found"):
        return f"ERROR: {payload.get('error', 'Not found.')}"

    lines = [f"## `{payload['name']}` ({payload['kind']})"]
    pkg_line = f"- Package: `{payload['packageId']}`"
    if payload.get("version"):
        pkg_line += f" `{payload['version']}`"
    if payload.get("projects"):
        pkg_line += f" [INSTALLED in {', '.join(payload['projects'])}]"
    lines.append(pkg_line)
    if payload.get("requiredAdditionalFiles"):
        lines.append("- Required AdditionalFiles: " + ", ".join(f"`{p}`" for p in payload["requiredAdditionalFiles"]))
    for warning in payload.get("warnings") or ():
        lines.append(f"- WARNING: {warning}")
    if payload.get("versionConflicts"):
        lines.append("- WARNING: Conflicting GFramework versions detected across projects.")
    if payload.get("summary"):
        lines.append(f"\n### Summary\n{payload['summary']}")
    if payload.get("remarks"):
        lines.append(f"\n### Remarks\n{payload['remarks']}")
    if payload.get("params"):
        lines.append("\n### Parameters")
        for p in payload["params"]:
            lines.append(f"- `{p['name']}`: {p['description']}")
    if payload.get("returns"):
        lines.append(f"\n### Returns\n{payload['returns']}")
    if payload.get("exceptions"):
        lines.append("\n### Exceptions")
        for exc in payload["exceptions"]:
            lines.append(f"- `{exc['type']}`: {exc['description']}")
    if payload.get("capabilities"):
        lines.append("\n### Capability Context")
        for cap in payload["capabilities"]:
            lines.append(f"- `{cap['id']}` ({cap['domain']}): {cap['intent']}")
            if cap.get("neverHandRoll"):
                lines.append("  - Never hand-roll: " + "; ".join(cap["neverHandRoll"]))
            if cap.get("headlessEscapeHatch"):
                lines.append(f"  - Headless escape hatch: `{cap['headlessEscapeHatch']}`")
    if payload.get("members"):
        lines.append(f"\n### Public Members ({len(payload['members'])})")
        for m in payload["members"]:
            desc = f" — {m['summary']}" if m.get("summary") else ""
            lines.append(f"- `{m['kind']}` `{m['signature']}`{desc}")
    if payload.get("signatures") is not None:
        sig = payload["signatures"]
        lines.append("\n### IL Signatures")
        if sig.get("available") and sig.get("output"):
            lines.extend(["```text", sig["output"], "```"])
        else:
            lines.append(f"- Note: {sig.get('note') or 'Unavailable.'}")
    elif payload.get("dllPath"):
        lines.append("\n> Tip: pass `--signatures` for exact IL return types, event delegate types, and default parameter values.")
    return "\n".join(lines)


def run_api_search(
    root: Path,
    *,
    query: str,
    installed_only: bool = False,
    limit: int = 20,
    as_json: bool = False,
    capability_map: Path | None = None,
) -> int:
    """CLI handler for ``gft api search``."""
    from .ai_discovery import discover_package_graph

    graph = discover_package_graph(root, capability_map=capability_map)
    payload = search_api(graph, query, installed_only=installed_only, limit=limit)
    if as_json:
        print(json.dumps(payload, indent=2, ensure_ascii=False))
    else:
        print(format_search_markdown(payload))
    return 0


def run_api_show(
    root: Path,
    *,
    target: str,
    signatures: bool = False,
    as_json: bool = False,
    capability_map: Path | None = None,
) -> int:
    """CLI handler for ``gft api show``."""
    from .ai_discovery import discover_package_graph

    graph = discover_package_graph(root, capability_map=capability_map)
    payload = show_api(graph, target, signatures=signatures)
    if as_json:
        print(json.dumps(payload, indent=2, ensure_ascii=False))
    else:
        stream = sys.stdout if payload.get("found") else sys.stderr
        print(format_show_markdown(payload), file=stream)
    return 0 if payload.get("found") else 1
