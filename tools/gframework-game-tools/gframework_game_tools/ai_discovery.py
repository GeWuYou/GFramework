# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Offline GFramework NuGet API discovery, XML-doc inspection, and bounded AGENTS.md/skill sync."""
from __future__ import annotations

from collections import Counter
from dataclasses import dataclass
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
from typing import Any
import xml.etree.ElementTree as ET

GFRAMEWORK_PACKAGE_PREFIX = "gewuyou.gframework"
SKIP_WALK_DIRS: frozenset[str] = frozenset({
    ".git",
    "artifacts",
    "node_modules",
    ".local",
    "__pycache__",
    ".venv",
})
PREFERRED_METADATA_PACKAGES: tuple[str, ...] = (
    "gewuyou.gframework.analyzers",
    "gewuyou.gframework.godot.all",
    "gewuyou.gframework",
)
AI_INDEX_START = "<!-- gframework:ai-index:start -->"
AI_INDEX_END = "<!-- gframework:ai-index:end -->"
AI_INDEX_MAX_BYTES = 4096
SKILL_DIR_PREFIX = "gframework-"
_SKIP_SKILL_NAMES: frozenset[str] = frozenset({"__pycache__", ".DS_Store"})
_TOKEN_RE = re.compile(r"[A-Za-z0-9_.+-]+")
_WS_RE = re.compile(r"\s+")
_XML_PREFIX_TO_KIND: dict[str, str] = {
    "T": "type",
    "M": "method",
    "P": "property",
    "F": "field",
    "E": "event",
}
_MEMBER_KIND_ORDER: dict[str, int] = {
    "constructor": 0,
    "property": 1,
    "method": 2,
    "event": 3,
    "field": 4,
}


@dataclass(frozen=True)
class ResolvedPackage:
    """A resolved ``GeWuYou.GFramework*`` NuGet package across discovered project graphs."""

    package_id: str
    version: str
    projects: tuple[str, ...]
    package_dir: Path | None
    sources: tuple[str, ...]


@dataclass(frozen=True)
class PackageGraph:
    """Merged offline package graph and resolved metadata locations for a repository."""

    root: Path
    nuget_packages_dir: Path
    packages: dict[str, ResolvedPackage]
    discovered_files: tuple[str, ...]
    primary_version: str | None
    capability_map_path: Path | None
    skills_source_dir: Path | None


@dataclass(frozen=True)
class CapabilityEntry:
    """Normalized entry from ``ai/capability-map.json``."""

    id: str
    domain: str
    intent: str
    package_id: str
    entry_types: tuple[str, ...]
    headless_escape_hatch: str
    never_hand_roll: tuple[str, ...]
    optional: bool = False
    when_not_to_use: str = ""
    skill: str = ""


@dataclass(frozen=True)
class XmlDocMember:
    """Parsed XML documentation entry from a resolved GFramework package."""

    xml_id: str
    kind: str
    full_name: str
    short_name: str
    declaring_type: str
    signature: str
    summary: str
    remarks: str
    params: tuple[tuple[str, str], ...]
    returns: str
    exceptions: tuple[tuple[str, str], ...]
    package_id: str
    package_version: str
    assembly_name: str
    dll_path: Path | None
    projects: tuple[str, ...]


def is_gframework_package(package_id: str) -> bool:
    """Return True when ``package_id`` belongs to the ``GeWuYou.GFramework`` package family."""
    lowered = package_id.strip().lower()
    return lowered == GFRAMEWORK_PACKAGE_PREFIX or lowered.startswith(GFRAMEWORK_PACKAGE_PREFIX + ".")


def _version_sort_key(version: str) -> tuple[tuple[int, ...], str]:
    core = version.split("-", 1)[0].split("+", 1)[0]
    nums: list[int] = []
    for part in core.split("."):
        try:
            nums.append(int(part))
        except ValueError:
            nums.append(0)
    return tuple(nums), version


def _infer_assets_project_name(root: Path, assets_path: Path, data: dict[str, Any]) -> str:
    restore = data.get("project", {}).get("restore", {})
    if isinstance(restore, dict):
        proj_name = restore.get("projectName")
        if isinstance(proj_name, str) and proj_name.strip():
            return proj_name.strip()
        proj_path = restore.get("projectPath")
        if isinstance(proj_path, str) and proj_path.strip():
            return Path(proj_path).stem
    rel = assets_path.relative_to(root).as_posix()
    marker = "/.godot/mono/temp/obj/project.assets.json"
    if rel.endswith(marker):
        prefix = rel[:-len(marker)]
        return Path(prefix).name if prefix else root.name
    if rel.endswith("/obj/project.assets.json"):
        prefix = rel[:-len("/obj/project.assets.json")]
        return Path(prefix).name if prefix else root.name
    return assets_path.parent.parent.name or root.name


def _infer_lock_project_name(root: Path, lock_path: Path) -> str:
    csprojs = sorted(lock_path.parent.glob("*.csproj"), key=lambda p: p.name)
    if csprojs:
        return csprojs[0].stem
    return lock_path.parent.name if lock_path.parent != root else root.name


def _extract_packages_from_assets(data: dict[str, Any]) -> list[tuple[str, str]]:
    found: list[tuple[str, str]] = []
    seen: set[tuple[str, str]] = set()

    libraries = data.get("libraries")
    if isinstance(libraries, dict):
        for key, meta in libraries.items():
            if not isinstance(key, str) or "/" not in key or not isinstance(meta, dict):
                continue
            if str(meta.get("type", "")).lower() != "package":
                continue
            pkg_id, ver = key.split("/", 1)
            if is_gframework_package(pkg_id) and ver.strip():
                pair = (pkg_id.strip(), ver.strip())
                if pair not in seen:
                    seen.add(pair)
                    found.append(pair)

    if not found:
        targets = data.get("targets")
        if isinstance(targets, dict):
            for tfm_map in targets.values():
                if not isinstance(tfm_map, dict):
                    continue
                for key, meta in tfm_map.items():
                    if not isinstance(key, str) or "/" not in key or not isinstance(meta, dict):
                        continue
                    if str(meta.get("type", "")).lower() != "package":
                        continue
                    pkg_id, ver = key.split("/", 1)
                    if is_gframework_package(pkg_id) and ver.strip():
                        pair = (pkg_id.strip(), ver.strip())
                        if pair not in seen:
                            seen.add(pair)
                            found.append(pair)
    return found


def _extract_packages_from_lock(data: dict[str, Any]) -> list[tuple[str, str]]:
    found: list[tuple[str, str]] = []
    seen: set[tuple[str, str]] = set()
    dependencies = data.get("dependencies")
    if not isinstance(dependencies, dict):
        return found
    for tfm_map in dependencies.values():
        if not isinstance(tfm_map, dict):
            continue
        for pkg_id, meta in tfm_map.items():
            if not isinstance(pkg_id, str) or not isinstance(meta, dict):
                continue
            resolved = meta.get("resolved")
            if is_gframework_package(pkg_id) and isinstance(resolved, str) and resolved.strip():
                pair = (pkg_id.strip(), resolved.strip())
                if pair not in seen:
                    seen.add(pair)
                    found.append(pair)
    return found


def _extract_packages_path_from_assets(data: dict[str, Any]) -> Path | None:
    restore = data.get("project", {}).get("restore", {})
    if isinstance(restore, dict):
        raw = restore.get("packagesPath")
        if isinstance(raw, str) and raw.strip():
            return Path(raw.strip()).expanduser()
    folders = data.get("packageFolders")
    if isinstance(folders, dict):
        for raw in folders:
            if isinstance(raw, str) and raw.strip():
                return Path(raw.strip()).expanduser()
    return None


def _collect_discovery_files(root: Path) -> tuple[list[Path], list[Path], list[Path]]:
    godot_assets: list[Path] = []
    obj_assets: list[Path] = []
    lock_files: list[Path] = []

    for dirpath, dirnames, filenames in os.walk(root):
        dirnames[:] = sorted(d for d in dirnames if d not in SKIP_WALK_DIRS)
        cur = Path(dirpath)
        rel_dir = cur.relative_to(root).as_posix()
        rel_dir_slashed = f"/{rel_dir}/" if rel_dir != "." else "/"
        for fname in sorted(filenames):
            if fname == "project.assets.json":
                full = cur / fname
                if rel_dir_slashed.endswith("/.godot/mono/temp/obj/"):
                    godot_assets.append(full)
                elif rel_dir_slashed.endswith("/obj/"):
                    obj_assets.append(full)
            elif fname in ("packages.Release.lock.json", "packages.lock.json"):
                lock_files.append(cur / fname)

    godot_assets.sort(key=lambda p: p.relative_to(root).as_posix())
    obj_assets.sort(key=lambda p: p.relative_to(root).as_posix())
    lock_files.sort(key=lambda p: (
        p.parent.relative_to(root).as_posix(),
        0 if p.name == "packages.Release.lock.json" else 1,
    ))
    return godot_assets, obj_assets, lock_files


def _resolve_metadata_file(
    root: Path,
    packages: dict[str, ResolvedPackage],
    override: Path | None,
    rel_in_pkg: str,
    repo_fallbacks: tuple[str, ...],
    *,
    expect_dir: bool,
) -> Path | None:
    if override is not None:
        resolved = override if override.is_absolute() else (root / override)
        resolved = resolved.resolve()
        exists = resolved.is_dir() if expect_dir else resolved.is_file()
        if not exists:
            kind = "directory" if expect_dir else "file"
            raise FileNotFoundError(f"Explicit metadata {kind} not found: {resolved}")
        return resolved

    ordered_keys = [k for k in PREFERRED_METADATA_PACKAGES if k in packages]
    ordered_keys.extend(sorted(k for k in packages if k not in ordered_keys))
    for key in ordered_keys:
        pkg_dir = packages[key].package_dir
        if pkg_dir is None:
            continue
        candidate = pkg_dir / rel_in_pkg
        if (candidate.is_dir() if expect_dir else candidate.is_file()):
            return candidate

    for rel_fb in repo_fallbacks:
        candidate = root / rel_fb
        if expect_dir:
            if candidate.is_dir() and any(
                child.is_dir() and child.name.startswith(SKILL_DIR_PREFIX)
                for child in candidate.iterdir()
            ):
                return candidate
        elif candidate.is_file():
            return candidate
    return None


def discover_package_graph(
    root: Path,
    *,
    capability_map: Path | None = None,
    skills_source: Path | None = None,
    nuget_packages_dir: Path | None = None,
) -> PackageGraph:
    """Discover all resolved ``GeWuYou.GFramework*`` NuGet packages across Godot and .NET projects."""
    resolved_root = root.resolve()
    godot_assets, obj_assets, lock_files = _collect_discovery_files(resolved_root)

    merged_id: dict[str, str] = {}
    merged_version: dict[str, str] = {}
    merged_projects: dict[str, set[str]] = {}
    merged_sources: dict[str, list[str]] = {}
    discovered_files: list[str] = []
    assets_packages_path: Path | None = None

    def record(pkg_id: str, version: str, project_name: str, rel_source: str) -> None:
        key = pkg_id.lower()
        if key not in merged_id:
            merged_id[key] = pkg_id
            merged_version[key] = version
            merged_projects[key] = set()
            merged_sources[key] = []
        merged_projects[key].add(project_name)
        if rel_source not in merged_sources[key]:
            merged_sources[key].append(rel_source)

    for assets_file in (*godot_assets, *obj_assets):
        rel = assets_file.relative_to(resolved_root).as_posix()
        try:
            data = json.loads(assets_file.read_text(encoding="utf-8"))
        except (OSError, json.JSONDecodeError):
            continue
        if not isinstance(data, dict):
            continue
        discovered_files.append(rel)
        if assets_packages_path is None:
            assets_packages_path = _extract_packages_path_from_assets(data)
        project_name = _infer_assets_project_name(resolved_root, assets_file, data)
        for pkg_id, ver in _extract_packages_from_assets(data):
            record(pkg_id, ver, project_name, rel)

    for lock_file in lock_files:
        rel = lock_file.relative_to(resolved_root).as_posix()
        try:
            data = json.loads(lock_file.read_text(encoding="utf-8"))
        except (OSError, json.JSONDecodeError):
            continue
        if not isinstance(data, dict):
            continue
        discovered_files.append(rel)
        project_name = _infer_lock_project_name(resolved_root, lock_file)
        for pkg_id, ver in _extract_packages_from_lock(data):
            record(pkg_id, ver, project_name, rel)

    if nuget_packages_dir is not None:
        effective_nuget = nuget_packages_dir.expanduser().resolve()
    else:
        env_nuget = os.environ.get("NUGET_PACKAGES", "").strip()
        if env_nuget:
            effective_nuget = Path(env_nuget).expanduser().resolve()
        elif assets_packages_path is not None:
            effective_nuget = assets_packages_path.resolve()
        else:
            effective_nuget = (Path.home() / ".nuget" / "packages").resolve()

    packages: dict[str, ResolvedPackage] = {}
    for key in sorted(merged_id):
        pkg_id = merged_id[key]
        version = merged_version[key]
        candidate_dir = effective_nuget / key / version.lower()
        packages[key] = ResolvedPackage(
            package_id=pkg_id,
            version=version,
            projects=tuple(sorted(merged_projects[key])),
            package_dir=candidate_dir if candidate_dir.is_dir() else None,
            sources=tuple(merged_sources[key]),
        )

    primary_version: str | None = None
    if packages:
        counts = Counter(pkg.version for pkg in packages.values())
        primary_version = max(counts.items(), key=lambda item: (item[1], _version_sort_key(item[0])))[0]

    cap_path = _resolve_metadata_file(
        resolved_root,
        packages,
        capability_map,
        "ai/capability-map.json",
        ("ai/capability-map.json",),
        expect_dir=False,
    )
    skills_dir = _resolve_metadata_file(
        resolved_root,
        packages,
        skills_source,
        "skills",
        ("ai/skills", "skills"),
        expect_dir=True,
    )

    return PackageGraph(
        root=resolved_root,
        nuget_packages_dir=effective_nuget,
        packages=packages,
        discovered_files=tuple(discovered_files),
        primary_version=primary_version,
        capability_map_path=cap_path,
        skills_source_dir=skills_dir,
    )


def _as_str_tuple(raw: Any) -> tuple[str, ...]:
    if raw is None:
        return ()
    if isinstance(raw, str):
        val = raw.strip()
        return (val,) if val else ()
    if isinstance(raw, list):
        return tuple(str(item).strip() for item in raw if str(item).strip())
    return ()


def load_capability_map(path: Path | None) -> list[CapabilityEntry]:
    """Load and normalize entries from ``ai/capability-map.json``."""
    if path is None or not path.is_file():
        return []
    raw = json.loads(path.read_text(encoding="utf-8"))
    if isinstance(raw, list):
        items = raw
    elif isinstance(raw, dict):
        items = raw.get("capabilities") or raw.get("entries") or raw.get("items") or []
    else:
        return []
    if not isinstance(items, list):
        return []

    entries: list[CapabilityEntry] = []
    for item in items:
        if not isinstance(item, dict):
            continue
        cap_id = str(item.get("id") or "").strip()
        if not cap_id:
            continue
        entries.append(
            CapabilityEntry(
                id=cap_id,
                domain=str(item.get("domain") or item.get("category") or "").strip(),
                intent=str(item.get("intent") or item.get("summary") or item.get("description") or "").strip(),
                package_id=str(item.get("packageId") or item.get("package_id") or item.get("package") or "").strip(),
                entry_types=_as_str_tuple(item.get("entryTypes") if "entryTypes" in item else item.get("entry_types")),
                headless_escape_hatch=str(
                    item.get("headlessEscapeHatch") or item.get("headless_escape_hatch") or ""
                ).strip(),
                never_hand_roll=_as_str_tuple(
                    item.get("neverHandRoll") if "neverHandRoll" in item else item.get("never_hand_roll")
                ),
                optional=bool(item.get("optional") or item.get("optIn") or item.get("opt_in")),
                when_not_to_use=str(
                    item.get("whenNotToUse") or item.get("when_not_to_use") or ""
                ).strip(),
                skill=str(item.get("skill") or "").strip(),
            )
        )
    return entries


def _select_package_lib_dir(package_dir: Path) -> Path | None:
    lib_dir = package_dir / "lib"
    if not lib_dir.is_dir():
        return None
    net10 = lib_dir / "net10.0"
    if net10.is_dir():
        return net10
    tfms = sorted((p for p in lib_dir.iterdir() if p.is_dir()), key=lambda p: p.name, reverse=True)
    return tfms[0] if tfms else None


def iter_package_assemblies(graph: PackageGraph) -> list[tuple[ResolvedPackage, Path | None, Path | None]]:
    """Return ``(package, dll_path, xml_path)`` tuples across all resolved GFramework packages."""
    results: list[tuple[ResolvedPackage, Path | None, Path | None]] = []
    for key in sorted(graph.packages):
        pkg = graph.packages[key]
        if pkg.package_dir is None:
            continue
        tfm_dir = _select_package_lib_dir(pkg.package_dir)
        if tfm_dir is None:
            continue
        dlls = {p.stem: p for p in sorted(tfm_dir.glob("*.dll"))}
        xmls = {p.stem: p for p in sorted(tfm_dir.glob("*.xml"))}
        for stem in sorted(set(dlls) | set(xmls)):
            results.append((pkg, dlls.get(stem), xmls.get(stem)))
    return results


def _render_xml_inline(elem: ET.Element | None) -> str:
    if elem is None:
        return ""
    parts: list[str] = []
    if elem.text:
        parts.append(elem.text)
    for child in elem:
        tag = child.tag.rsplit("}", 1)[-1]
        if tag in ("see", "seealso"):
            cref = child.attrib.get("cref") or child.attrib.get("langword") or child.attrib.get("href") or ""
            if len(cref) > 2 and cref[1] == ":" and cref[0] in "TMPFE!":
                cref = cref[2:]
            inner = _render_xml_inline(child).strip()
            parts.append(inner or cref)
        elif tag in ("paramref", "typeparamref"):
            parts.append(child.attrib.get("name", ""))
        elif tag == "para":
            parts.append(" " + _render_xml_inline(child) + " ")
        else:
            parts.append(_render_xml_inline(child))
        if child.tail:
            parts.append(child.tail)
    return _WS_RE.sub(" ", "".join(parts)).strip()


def _parse_xml_member_id(xml_id: str) -> tuple[str, str, str, str, str]:
    if len(xml_id) < 3 or xml_id[1] != ":":
        return "member", xml_id, xml_id.rsplit(".", 1)[-1], "", xml_id
    prefix = xml_id[0]
    body = xml_id[2:]
    kind = _XML_PREFIX_TO_KIND.get(prefix, "member")
    if prefix == "T":
        short_name = body.rsplit(".", 1)[-1]
        return kind, body, short_name, body, short_name

    no_params, sep, params_tail = body.partition("(")
    if "." in no_params:
        declaring_type, member_name = no_params.rsplit(".", 1)
    else:
        declaring_type, member_name = "", no_params
    if member_name == "#ctor":
        kind = "constructor"
        display_name = declaring_type.rsplit(".", 1)[-1] if declaring_type else "#ctor"
    else:
        display_name = member_name
    signature = f"{display_name}({params_tail}" if sep else display_name
    return kind, no_params, display_name, declaring_type, signature


def load_xml_doc_members(graph: PackageGraph) -> list[XmlDocMember]:
    """Parse XML documentation members across all resolved GFramework NuGet packages."""
    members: list[XmlDocMember] = []
    for pkg, dll_path, xml_path in iter_package_assemblies(graph):
        if xml_path is None or not xml_path.is_file():
            continue
        try:
            tree = ET.parse(xml_path)
        except (ET.ParseError, OSError):
            continue
        root = tree.getroot()
        asm_elem = root.find("assembly/name")
        assembly_name = (asm_elem.text or "").strip() if asm_elem is not None else xml_path.stem
        members_node = root.find("members")
        if members_node is None:
            continue
        for member_elem in members_node.findall("member"):
            xml_id = (member_elem.attrib.get("name") or "").strip()
            if not xml_id:
                continue
            kind, full_name, short_name, declaring_type, signature = _parse_xml_member_id(xml_id)
            summary = _render_xml_inline(member_elem.find("summary"))
            remarks = _render_xml_inline(member_elem.find("remarks"))
            returns = _render_xml_inline(member_elem.find("returns"))
            params = tuple(
                (p.attrib.get("name", "").strip(), _render_xml_inline(p))
                for p in member_elem.findall("param")
                if p.attrib.get("name", "").strip()
            )
            exceptions = tuple(
                (_strip_cref_prefix(e.attrib.get("cref", "").strip()), _render_xml_inline(e))
                for e in member_elem.findall("exception")
                if e.attrib.get("cref", "").strip()
            )
            members.append(
                XmlDocMember(
                    xml_id=xml_id,
                    kind=kind,
                    full_name=full_name,
                    short_name=short_name,
                    declaring_type=declaring_type,
                    signature=signature,
                    summary=summary,
                    remarks=remarks,
                    params=params,
                    returns=returns,
                    exceptions=exceptions,
                    package_id=pkg.package_id,
                    package_version=pkg.version,
                    assembly_name=assembly_name,
                    dll_path=dll_path,
                    projects=pkg.projects,
                )
            )
    return members


def _strip_cref_prefix(cref: str) -> str:
    if len(cref) > 2 and cref[1] == ":" and cref[0] in "TMPFE!":
        return cref[2:]
    return cref


def _install_status_for_package(
    graph: PackageGraph, package_id: str
) -> tuple[bool, str, str | None, tuple[str, ...]]:
    pkg = graph.packages.get(package_id.lower())
    if pkg is not None:
        if pkg.projects:
            tag = f"[INSTALLED in {', '.join(pkg.projects)}]"
        else:
            tag = "[INSTALLED]"
        return True, tag, pkg.version, pkg.projects
    return False, f"[AVAILABLE: {package_id or 'unknown'}]", None, ()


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


def search_api(
    graph: PackageGraph,
    query: str,
    *,
    installed_only: bool = False,
    limit: int = 20,
) -> dict[str, Any]:
    """Search ``ai/capability-map.json`` and installed XML docs for matching GFramework APIs."""
    query_clean = query.strip()
    query_lower = query_clean.lower()
    tokens = [t.lower() for t in _TOKEN_RE.findall(query_clean)] if query_clean and query_clean != "*" else []

    capabilities = load_capability_map(graph.capability_map_path)
    xml_members = load_xml_doc_members(graph)

    scored: list[tuple[int, int, str, dict[str, Any]]] = []

    for cap in capabilities:
        installed, tag, version, projects = _install_status_for_package(graph, cap.package_id)
        if installed_only and not installed:
            continue
        haystack = " ".join((
            cap.id,
            cap.domain,
            cap.intent,
            cap.package_id,
            " ".join(cap.entry_types),
            cap.headless_escape_hatch,
            " ".join(cap.never_hand_roll),
            cap.when_not_to_use,
            cap.skill,
        ))
        score = _score_match(query_lower, tokens, (cap.id, cap.domain, cap.package_id, *cap.entry_types), haystack)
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

    for member in xml_members:
        haystack = " ".join((
            member.full_name,
            member.short_name,
            member.declaring_type,
            member.signature,
            member.summary,
            member.remarks,
            member.package_id,
            member.assembly_name,
        ))
        primary = (member.full_name, member.short_name, f"{member.declaring_type.rsplit('.', 1)[-1]}.{member.short_name}")
        score = _score_match(query_lower, tokens, primary, haystack)
        if score <= 0:
            continue
        if member.kind == "type":
            score += 6
        tag = f"[INSTALLED in {', '.join(member.projects)}]" if member.projects else "[INSTALLED]"
        scored.append((
            -score,
            1 if member.kind == "type" else 2,
            member.full_name.lower(),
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
    total = len(scored)
    capped = [item[3] for item in scored[:max(1, limit)]]

    return {
        "query": query_clean,
        "root": str(graph.root),
        "primaryVersion": graph.primary_version,
        "installedOnly": installed_only,
        "capabilityMap": str(graph.capability_map_path) if graph.capability_map_path else None,
        "installedPackages": [
            {"packageId": pkg.package_id, "version": pkg.version, "projects": list(pkg.projects)}
            for pkg in graph.packages.values()
        ],
        "totalMatches": total,
        "results": capped,
    }


def format_search_markdown(payload: dict[str, Any]) -> str:
    """Format ``search_api`` payload as compact Markdown."""
    lines = [
        f"## GFramework API Search: `{payload['query']}`",
        f"- Matches: {len(payload['results'])} of {payload['totalMatches']}"
        + (f" (GFramework {payload['primaryVersion']})" if payload.get("primaryVersion") else ""),
    ]
    if not payload["results"]:
        lines.append("\nNo matching capabilities or installed XML documentation members found.")
        return "\n".join(lines)

    for item in payload["results"]:
        lines.append("")
        if item["source"] == "capability":
            header = f"### `{item['id']}` ({item['domain'] or 'capability'}) {item['statusTag']}"
            lines.append(header)
            if item.get("intent"):
                lines.append(f"- Intent: {item['intent']}")
            if item.get("entryTypes"):
                lines.append("- Entry types: " + ", ".join(f"`{t}`" for t in item["entryTypes"]))
            if item.get("headlessEscapeHatch"):
                lines.append(f"- Headless escape hatch: `{item['headlessEscapeHatch']}`")
            if item.get("neverHandRoll"):
                lines.append("- Never hand-roll: " + "; ".join(item["neverHandRoll"]))
        else:
            lines.append(f"### `{item['name']}` ({item['kind']}) {item['statusTag']}")
            lines.append(f"- Package: `{item['packageId']}` `{item['version']}`")
            if item.get("summary"):
                lines.append(f"- Summary: {item['summary']}")
    return "\n".join(lines)


def _inspect_signatures(full_type_name: str, dll_path: Path | None) -> dict[str, Any]:
    if not full_type_name:
        return {"available": False, "command": None, "output": None, "note": "No CLR type name resolved for IL inspection."}
    if dll_path is None or not dll_path.is_file():
        return {"available": False, "command": None, "output": None, "note": f"Resolved assembly DLL not found on disk for {full_type_name}."}
    dnx_path = shutil.which("dnx")
    cmd = ["dnx", "dotnet-inspect", "-y", "--", "type", full_type_name, "--dll", str(dll_path)]
    if not dnx_path:
        return {
            "available": False,
            "command": cmd,
            "output": None,
            "note": "dnx is not available on PATH; install .NET 10 SDK with dnx to inspect exact IL signatures.",
        }
    try:
        proc = subprocess.run(cmd, capture_output=True, text=True, timeout=30, check=False)
    except (OSError, subprocess.SubprocessError) as exc:
        return {
            "available": False,
            "command": cmd,
            "output": None,
            "note": f"dnx dotnet-inspect failed to execute: {exc}",
        }
    if proc.returncode != 0:
        detail = (proc.stderr or proc.stdout or "").strip()
        return {
            "available": False,
            "command": cmd,
            "output": None,
            "note": f"dnx dotnet-inspect exited with code {proc.returncode}" + (f": {detail}" if detail else "."),
        }
    return {
        "available": True,
        "command": cmd,
        "output": proc.stdout.strip(),
        "note": None,
    }


def _find_matching_xml_member(members: list[XmlDocMember], target: str) -> XmlDocMember | None:
    raw = target.strip()
    if not raw:
        return None
    stripped = _strip_cref_prefix(raw)
    no_parens = stripped.split("(", 1)[0]
    lowered = no_parens.lower()

    def pick(candidates: list[XmlDocMember]) -> XmlDocMember | None:
        if not candidates:
            return None
        candidates.sort(key=lambda m: (0 if m.kind == "type" else 1, len(m.full_name), m.full_name))
        return candidates[0]

    for predicate in (
        lambda m: m.xml_id == raw or m.full_name == no_parens,
        lambda m: m.full_name.lower() == lowered,
        lambda m: m.short_name == no_parens or f"{m.declaring_type.rsplit('.', 1)[-1]}.{m.short_name}" == no_parens,
        lambda m: m.short_name.lower() == lowered or f"{m.declaring_type.rsplit('.', 1)[-1]}.{m.short_name}".lower() == lowered,
        lambda m: m.full_name.lower().endswith("." + lowered),
    ):
        match = pick([m for m in members if predicate(m)])
        if match is not None:
            return match
    return None


def _match_capabilities_for_target(
    capabilities: list[CapabilityEntry], target: str, matched_member: XmlDocMember | None
) -> list[CapabilityEntry]:
    lowered = _strip_cref_prefix(target.strip()).split("(", 1)[0].lower()
    type_names = {lowered}
    if matched_member is not None:
        type_names.add(matched_member.full_name.lower())
        type_names.add(matched_member.short_name.lower())
        if matched_member.declaring_type:
            type_names.add(matched_member.declaring_type.lower())
            type_names.add(matched_member.declaring_type.rsplit(".", 1)[-1].lower())

    hits: list[CapabilityEntry] = []
    for cap in capabilities:
        if cap.id.lower() == lowered:
            hits.append(cap)
            continue
        entry_lowers = set()
        for et in cap.entry_types:
            el = et.lower()
            entry_lowers.add(el)
            entry_lowers.add(el.rsplit(".", 1)[-1])
        if type_names & entry_lowers:
            hits.append(cap)
            continue
        if matched_member is not None and cap.package_id.lower() == matched_member.package_id.lower():
            hits.append(cap)
    return hits


def show_api(
    graph: PackageGraph,
    target: str,
    *,
    signatures: bool = False,
) -> dict[str, Any]:
    """Inspect a specific GFramework type, member, or capability from offline XML docs and metadata."""
    capabilities = load_capability_map(graph.capability_map_path)
    xml_members = load_xml_doc_members(graph)
    matched = _find_matching_xml_member(xml_members, target)
    related_caps = _match_capabilities_for_target(capabilities, target, matched)

    if matched is None and not related_caps:
        return {
            "found": False,
            "query": target,
            "error": f"No installed XML documentation or capability entry matched '{target}'.",
        }

    public_members: list[dict[str, str]] = []
    full_type_name = ""
    dll_path: Path | None = None
    package_id = ""
    package_version: str | None = None
    projects: list[str] = []

    if matched is not None:
        package_id = matched.package_id
        package_version = matched.package_version
        projects = list(matched.projects)
        dll_path = matched.dll_path
        full_type_name = matched.full_name if matched.kind == "type" else matched.declaring_type
        if matched.kind == "type":
            type_members = [
                m for m in xml_members
                if m.kind != "type" and m.declaring_type == matched.full_name
            ]
            type_members.sort(key=lambda m: (_MEMBER_KIND_ORDER.get(m.kind, 9), m.signature.lower()))
            public_members = [
                {"kind": m.kind, "name": m.short_name, "signature": m.signature, "summary": m.summary}
                for m in type_members
            ]
    else:
        primary_cap = related_caps[0]
        package_id = primary_cap.package_id
        _, _, package_version, pkg_projects = _install_status_for_package(graph, package_id)
        projects = list(pkg_projects)
        if primary_cap.entry_types:
            full_type_name = primary_cap.entry_types[0]

    sig_info = _inspect_signatures(full_type_name, dll_path) if signatures else None

    return {
        "found": True,
        "query": target,
        "kind": matched.kind if matched else "capability",
        "name": matched.full_name if matched else related_caps[0].id,
        "signature": matched.signature if matched else related_caps[0].id,
        "packageId": package_id,
        "version": package_version,
        "projects": projects,
        "assembly": matched.assembly_name if matched else None,
        "dllPath": str(dll_path) if dll_path else None,
        "summary": matched.summary if matched else related_caps[0].intent,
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
        "signatures": sig_info,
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
            lines.append("```text")
            lines.append(sig["output"])
            lines.append("```")
        else:
            lines.append(f"- Note: {sig.get('note') or 'Unavailable.'}")
    return "\n".join(lines)


def _cell(text: str, max_len: int = 72) -> str:
    cleaned = _WS_RE.sub(" ", text).replace("|", "/").strip()
    if len(cleaned) <= max_len:
        return cleaned
    return cleaned[: max(1, max_len - 1)].rstrip() + "…"


def _list_source_skills(skills_source_dir: Path | None) -> list[Path]:
    if skills_source_dir is None or not skills_source_dir.is_dir():
        return []
    return sorted(
        (p for p in skills_source_dir.iterdir() if p.is_dir() and p.name.startswith(SKILL_DIR_PREFIX)),
        key=lambda p: p.name,
    )


def render_ai_index_block(
    graph: PackageGraph,
    capabilities: list[CapabilityEntry],
    skill_names: list[str],
    *,
    skills_dir_display: str = ".agents/skills",
) -> str:
    """Render the bounded ``<= 4096`` UTF-8 byte managed AGENTS.md index block."""
    version_label = f"v{graph.primary_version}" if graph.primary_version else "unrestored"
    installed_ids = sorted(pkg.package_id for pkg in graph.packages.values())
    if installed_ids:
        shown_pkgs = installed_ids[:6]
        pkg_summary = ", ".join(f"`{p}`" for p in shown_pkgs)
        if len(installed_ids) > len(shown_pkgs):
            pkg_summary += f" (+{len(installed_ids) - len(shown_pkgs)} more)"
    else:
        pkg_summary = "none detected (run restore or `gft api search`)"

    header_lines = [
        AI_INDEX_START,
        f"## GFramework AI Index ({version_label})",
        f"- Installed packages ({len(installed_ids)}): {pkg_summary}",
        "- Mandatory discovery rule: Before implementing infrastructure or guessing framework APIs, "
        "run `gft api search <query>` and `gft api show <TypeOrMember> [--signatures]`.",
        "",
        "| Need | Entrypoint / Package | Never Hand-Roll |",
        "| --- | --- | --- |",
    ]

    optional_entries = [c for c in capabilities if c.optional or c.when_not_to_use]
    table_entries = sorted(
        [c for c in capabilities if not c.optional],
        key=lambda c: (0 if c.package_id.lower() in graph.packages else 1, c.domain.lower(), c.id.lower()),
    )

    opt_lines: list[str] = []
    if optional_entries:
        opt_lines.append("")
        opt_lines.append("### Optional / When NOT to Use")
        for cap in optional_entries[:8]:
            reason = _cell(cap.when_not_to_use or cap.intent or "Opt-in package.", 90)
            pkg = _cell(cap.package_id or cap.id, 48)
            opt_lines.append(f"- `{pkg}`: {reason}")

    skill_lines: list[str] = []
    if skill_names:
        skill_lines.append("")
        skill_lines.append("### Synced Skills")
        for name in sorted(skill_names)[:10]:
            skill_lines.append(f"- `{name}`: `{skills_dir_display.rstrip('/')}/{name}/SKILL.md`")

    def assemble(rows: list[str], opt: list[str], sk: list[str]) -> str:
        parts = [*header_lines, *rows, *opt, *sk, AI_INDEX_END]
        return "\n".join(parts)

    def byte_len(text: str) -> int:
        return len(text.encode("utf-8"))

    # Ensure trailing sections fit alongside at least an empty/placeholder table.
    while opt_lines and byte_len(assemble([], opt_lines, skill_lines)) > AI_INDEX_MAX_BYTES - 256:
        opt_lines.pop()
        if len(opt_lines) <= 2:
            opt_lines.clear()
    while skill_lines and byte_len(assemble([], opt_lines, skill_lines)) > AI_INDEX_MAX_BYTES - 160:
        skill_lines.pop()
        if len(skill_lines) <= 2:
            skill_lines.clear()

    rows: list[str] = []
    omitted = 0
    for idx, cap in enumerate(table_entries):
        installed = cap.package_id.lower() in graph.packages
        need = _cell(cap.intent or cap.id, 44)
        ep = cap.entry_types[0].rsplit(".", 1)[-1] if cap.entry_types else cap.id
        pkg_short = cap.package_id.replace("GeWuYou.", "") if cap.package_id else ""
        status = "" if installed else " [opt]"
        entrypoint = _cell(f"`{ep}` ({pkg_short}){status}" if pkg_short else f"`{ep}`{status}", 54)
        never = _cell("; ".join(cap.never_hand_roll) if cap.never_hand_roll else "-", 48)
        row = f"| {need} | {entrypoint} | {never} |"
        remaining = len(table_entries) - (idx + 1)
        more_row = f"| ... | Run `gft api search <query>` (+{remaining} more) | - |" if remaining > 0 else None
        candidate_rows = [*rows, row] + ([more_row] if more_row else [])
        if byte_len(assemble(candidate_rows, opt_lines, skill_lines)) <= AI_INDEX_MAX_BYTES:
            rows.append(row)
        else:
            omitted = len(table_entries) - idx
            break

    if not rows and not table_entries:
        rows.append("| Discover framework APIs | `gft api search <query>` | Hand-rolled framework plumbing |")
    elif omitted > 0:
        more_row = f"| ... | Run `gft api search <query>` (+{omitted} more) | - |"
        if byte_len(assemble([*rows, more_row], opt_lines, skill_lines)) <= AI_INDEX_MAX_BYTES:
            rows.append(more_row)

    rendered = assemble(rows, opt_lines, skill_lines)
    if byte_len(rendered) > AI_INDEX_MAX_BYTES:
        # Final deterministic safety guard so the 4096-byte invariant always holds.
        suffix = "\n" + AI_INDEX_END
        budget = AI_INDEX_MAX_BYTES - len(suffix.encode("utf-8"))
        body_bytes = rendered[: -len(AI_INDEX_END)].rstrip("\n").encode("utf-8")[:budget]
        body_text = body_bytes.decode("utf-8", errors="ignore").rstrip()
        rendered = body_text + suffix
    return rendered


def _merge_agents_content(existing: str | None, block: str) -> str:
    if existing is None:
        return block + "\n"
    start_idx = existing.find(AI_INDEX_START)
    end_idx = existing.find(AI_INDEX_END)
    if (start_idx == -1) != (end_idx == -1):
        raise ValueError(
            f"Unbalanced GFramework AI index markers: expected both '{AI_INDEX_START}' and '{AI_INDEX_END}'."
        )
    if start_idx != -1 and end_idx != -1:
        if end_idx < start_idx:
            raise ValueError("Invalid GFramework AI index marker order: end marker appears before start marker.")
        end_after = end_idx + len(AI_INDEX_END)
        return existing[:start_idx] + block + existing[end_after:]
    if not existing:
        return block + "\n"
    if existing.endswith("\n\n"):
        sep = ""
    elif existing.endswith("\n"):
        sep = "\n"
    else:
        sep = "\n\n"
    return existing + sep + block + "\n"


def _collect_tree_bytes(directory: Path) -> dict[str, bytes]:
    files: dict[str, bytes] = {}
    for dirpath, dirnames, filenames in os.walk(directory):
        dirnames[:] = sorted(d for d in dirnames if d not in _SKIP_SKILL_NAMES)
        cur = Path(dirpath)
        for fname in sorted(filenames):
            if fname in _SKIP_SKILL_NAMES:
                continue
            full = cur / fname
            rel = full.relative_to(directory).as_posix()
            files[rel] = full.read_bytes()
    return files


def sync_ai_context(
    graph: PackageGraph,
    *,
    agents_file: Path,
    skills_dir: Path,
    check_only: bool = False,
) -> dict[str, Any]:
    """Idempotently sync the bounded AGENTS.md AI index block and ``gframework-*`` skills."""
    resolved_agents = agents_file if agents_file.is_absolute() else (graph.root / agents_file)
    resolved_skills = skills_dir if skills_dir.is_absolute() else (graph.root / skills_dir)
    try:
        skills_display = resolved_skills.relative_to(graph.root).as_posix()
    except ValueError:
        skills_display = str(resolved_skills)

    capabilities = load_capability_map(graph.capability_map_path)
    source_skill_dirs = _list_source_skills(graph.skills_source_dir)
    skill_names = [p.name for p in source_skill_dirs]

    block = render_ai_index_block(graph, capabilities, skill_names, skills_dir_display=skills_display)
    block_bytes = len(block.encode("utf-8"))

    drifts: list[str] = []
    agents_exists = resolved_agents.is_file()
    existing_text = resolved_agents.read_text(encoding="utf-8") if agents_exists else None
    desired_text = _merge_agents_content(existing_text, block)
    agents_changed = (not agents_exists) or (existing_text != desired_text)
    if agents_changed:
        if not agents_exists:
            drifts.append(f"agents_file_missing: {resolved_agents}")
        else:
            drifts.append(f"agents_block_out_of_date: {resolved_agents}")

    skills_added: list[str] = []
    skills_updated: list[str] = []
    skills_removed: list[str] = []
    skills_unchanged: list[str] = []

    if graph.skills_source_dir is not None:
        desired_skill_names = {p.name for p in source_skill_dirs}
        existing_managed_dirs: set[str] = set()
        if resolved_skills.is_dir():
            for child in sorted(resolved_skills.iterdir(), key=lambda p: p.name):
                if child.is_dir() and child.name.startswith(SKILL_DIR_PREFIX):
                    existing_managed_dirs.add(child.name)

        for stale_dir_name in sorted(existing_managed_dirs - desired_skill_names):
            skills_removed.append(stale_dir_name)
            drifts.append(f"skill_stale_dir: {resolved_skills / stale_dir_name}")

        for src_dir in source_skill_dirs:
            name = src_dir.name
            dest_dir = resolved_skills / name
            src_files = _collect_tree_bytes(src_dir)
            if not dest_dir.is_dir():
                skills_added.append(name)
                drifts.append(f"skill_missing: {dest_dir}")
                continue
            dest_files = _collect_tree_bytes(dest_dir)
            if src_files == dest_files:
                skills_unchanged.append(name)
                continue
            skills_updated.append(name)
            for rel in sorted(set(src_files) | set(dest_files)):
                if rel not in dest_files:
                    drifts.append(f"skill_file_missing: {dest_dir / rel}")
                elif rel not in src_files:
                    drifts.append(f"skill_stale_file: {dest_dir / rel}")
                elif src_files[rel] != dest_files[rel]:
                    drifts.append(f"skill_file_differs: {dest_dir / rel}")

        if not check_only:
            for stale_dir_name in skills_removed:
                shutil.rmtree(resolved_skills / stale_dir_name)
            for src_dir in source_skill_dirs:
                dest_dir = resolved_skills / src_dir.name
                src_files = _collect_tree_bytes(src_dir)
                dest_files = _collect_tree_bytes(dest_dir) if dest_dir.is_dir() else {}
                if dest_dir.is_dir() and src_files == dest_files:
                    continue
                for rel in sorted(set(dest_files) - set(src_files)):
                    (dest_dir / rel).unlink(missing_ok=True)
                for rel, content in src_files.items():
                    target_path = dest_dir / rel
                    if dest_files.get(rel) == content and target_path.is_file():
                        continue
                    target_path.parent.mkdir(parents=True, exist_ok=True)
                    target_path.write_bytes(content)

    if not check_only and agents_changed:
        resolved_agents.parent.mkdir(parents=True, exist_ok=True)
        resolved_agents.write_text(desired_text, encoding="utf-8", newline="\n")

    in_sync = not drifts
    return {
        "inSync": in_sync if check_only else True,
        "checkOnly": check_only,
        "changed": not in_sync,
        "primaryVersion": graph.primary_version,
        "blockBytes": block_bytes,
        "maxBytes": AI_INDEX_MAX_BYTES,
        "agentsFile": str(resolved_agents),
        "agentsChanged": agents_changed,
        "skillsDir": str(resolved_skills),
        "skillsSource": str(graph.skills_source_dir) if graph.skills_source_dir else None,
        "skillsAdded": skills_added,
        "skillsUpdated": skills_updated,
        "skillsRemoved": skills_removed,
        "skillsUnchanged": skills_unchanged,
        "drifts": drifts,
    }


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
    graph = discover_package_graph(root, capability_map=capability_map)
    payload = show_api(graph, target, signatures=signatures)
    if as_json:
        print(json.dumps(payload, indent=2, ensure_ascii=False))
    else:
        stream = sys.stdout if payload.get("found") else sys.stderr
        print(format_show_markdown(payload), file=stream)
    return 0 if payload.get("found") else 1


def run_ai_sync(
    root: Path,
    *,
    agents_file: Path = Path("AGENTS.md"),
    skills_dir: Path = Path(".agents/skills"),
    check_only: bool = False,
    as_json: bool = False,
    capability_map: Path | None = None,
    skills_source: Path | None = None,
) -> int:
    """CLI handler for ``gft ai sync``."""
    graph = discover_package_graph(root, capability_map=capability_map, skills_source=skills_source)
    result = sync_ai_context(graph, agents_file=agents_file, skills_dir=skills_dir, check_only=check_only)
    if as_json:
        print(json.dumps(result, indent=2, ensure_ascii=False))
    else:
        if check_only:
            if result["inSync"]:
                print(
                    f"AI sync check PASS: {result['agentsFile']} ({result['blockBytes']}/{result['maxBytes']} B) "
                    f"and {len(result['skillsUnchanged'])} skill(s) are up to date."
                )
            else:
                for drift in result["drifts"]:
                    print(f"DRIFT: {drift}", file=sys.stderr)
                print(
                    f"AI sync check FAIL: {len(result['drifts'])} drift item(s) detected. Run `gft ai sync` to update.",
                    file=sys.stderr,
                )
        else:
            print(
                f"AI sync complete: {result['agentsFile']} ({result['blockBytes']}/{result['maxBytes']} B, "
                f"{'updated' if result['agentsChanged'] else 'unchanged'}), "
                f"skills +{len(result['skillsAdded'])} ~{len(result['skillsUpdated'])} -{len(result['skillsRemoved'])}."
            )
    if check_only and not result["inSync"]:
        return 1
    return 0
