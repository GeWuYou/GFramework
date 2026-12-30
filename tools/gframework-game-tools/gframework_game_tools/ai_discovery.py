# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Offline GFramework NuGet package graph discovery, capability map loading, and XML-doc parsing."""
from __future__ import annotations

from collections import Counter
from dataclasses import dataclass
import json
import os
from pathlib import Path
import re
from typing import Any
import xml.etree.ElementTree as ET

from .ai_query import (
    format_search_markdown,
    format_show_markdown,
    run_api_search,
    run_api_show,
    search_api,
    show_api,
)
from .ai_sync import (
    AI_INDEX_END,
    AI_INDEX_MAX_BYTES,
    AI_INDEX_START,
    SKILL_DIR_PREFIX,
    render_ai_index_block,
    run_ai_sync,
    sync_ai_context,
)

GFRAMEWORK_PACKAGE_PREFIX = "gewuyou.gframework"
SKIP_WALK_DIRS: frozenset[str] = frozenset({
    ".git",
    ".worktrees",
    ".vs",
    ".idea",
    "artifacts",
    "bin",
    "build",
    "dist",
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
_WS_RE = re.compile(r"\s+")
_XML_PREFIX_TO_KIND: dict[str, str] = {
    "T": "type",
    "M": "method",
    "P": "property",
    "F": "field",
    "E": "event",
}
_GODOT_NOISE_NESTED_TYPES: frozenset[str] = frozenset({
    "MethodName",
    "PropertyName",
    "SignalName",
    "GodotInternal",
})
_GODOT_NOISE_MEMBER_NAMES: frozenset[str] = frozenset({
    "GetGodotMethodList",
    "GetGodotPropertyList",
    "GetGodotSignalList",
    "SaveGodotObjectData",
    "RestoreGodotObjectData",
    "HasGodotClassMethod",
    "HasGodotClassSignal",
    "HasGodotClassPropertyValue",
    "InvokeGodotClassMethod",
    "GetGodotClassPropertyValue",
    "SetGodotClassPropertyValue",
    "GetGodotPropertyDefaultValues",
})
_BUILTIN_CLR_TYPES: dict[str, str] = {
    "System.Void": "void",
    "System.Boolean": "bool",
    "System.Byte": "byte",
    "System.SByte": "sbyte",
    "System.Char": "char",
    "System.Decimal": "decimal",
    "System.Double": "double",
    "System.Single": "float",
    "System.Int16": "short",
    "System.UInt16": "ushort",
    "System.Int32": "int",
    "System.UInt32": "uint",
    "System.Int64": "long",
    "System.UInt64": "ulong",
    "System.Object": "object",
    "System.String": "string",
}


@dataclass(frozen=True)
class ResolvedPackage:
    """A resolved ``(package_id, version)`` entry across discovered project graphs."""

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
    package_instances: tuple[ResolvedPackage, ...]
    version_conflicts: dict[str, dict[str, tuple[str, ...]]]
    discovered_files: tuple[str, ...]
    primary_version: str | None
    capability_map_path: Path | None
    skills_source_dir: Path | None
    warnings: tuple[str, ...] = ()


@dataclass(frozen=True)
class GeneratedSymbolMember:
    """Member description for a zero-DLL compile-time source-generated symbol."""

    kind: str
    signature: str
    summary: str


@dataclass(frozen=True)
class GeneratedSymbolEntry:
    """Compile-time source-generated type or attribute entry from ``ai/capability-map.json``."""

    name: str
    short_name: str
    aliases: tuple[str, ...]
    kind: str
    package_id: str
    bundled_in: tuple[str, ...]
    required_additional_files: tuple[str, ...]
    summary: str
    members: tuple[GeneratedSymbolMember, ...]
    skill: str = ""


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
    for suffix in ("/.godot/mono/temp/obj/project.assets.json", "/obj/project.assets.json"):
        if rel.endswith(suffix):
            prefix = rel[: -len(suffix)]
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

    def scan_mapping(mapping: Any) -> None:
        if not isinstance(mapping, dict):
            return
        for key, meta in mapping.items():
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

    scan_mapping(data.get("libraries"))
    if not found and isinstance(data.get("targets"), dict):
        for tfm_map in data["targets"].values():
            scan_mapping(tfm_map)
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
    # Prefer packages.Release.lock.json per project directory when both Release and Debug lockfiles exist.
    dedup_locks: list[Path] = []
    seen_lock_dirs: set[Path] = set()
    for lf in lock_files:
        parent_resolved = lf.parent.resolve()
        if parent_resolved in seen_lock_dirs:
            continue
        seen_lock_dirs.add(parent_resolved)
        dedup_locks.append(lf)
    return godot_assets, obj_assets, dedup_locks


def _resolve_assets_project_dir(root: Path, assets_path: Path, data: dict[str, Any]) -> Path:
    rel = assets_path.relative_to(root).as_posix()
    if rel.endswith("/.godot/mono/temp/obj/project.assets.json") or rel == ".godot/mono/temp/obj/project.assets.json":
        return assets_path.parents[4]
    if rel.endswith("/obj/project.assets.json") or rel == "obj/project.assets.json":
        return assets_path.parents[1]
    restore = data.get("project", {}).get("restore", {})
    if isinstance(restore, dict):
        raw_proj = restore.get("projectPath")
        if isinstance(raw_proj, str) and raw_proj.strip():
            candidate = Path(raw_proj.strip()).parent
            if candidate.is_dir():
                return candidate
    return assets_path.parent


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
        if candidate.is_dir() if expect_dir else candidate.is_file():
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

    instance_id: dict[tuple[str, str], str] = {}
    instance_projects: dict[tuple[str, str], set[str]] = {}
    instance_sources: dict[tuple[str, str], list[str]] = {}
    assets_seen_project_pkg: set[tuple[str, str]] = set()
    discovered_files: list[str] = []
    warnings: list[str] = []
    assets_packages_path: Path | None = None

    # Pre-read lockfiles indexed by project directory so stale pre-restore project.assets.json files
    # after `git pull` do not shadow newer git-tracked lockfiles or trigger false version conflicts.
    lock_by_dir: dict[Path, tuple[Path, dict[str, str]]] = {}
    parsed_locks: list[tuple[Path, str, list[tuple[str, str]]]] = []
    for lock_file in lock_files:
        rel_lock = lock_file.relative_to(resolved_root).as_posix()
        try:
            lock_data = json.loads(lock_file.read_text(encoding="utf-8"))
        except (OSError, json.JSONDecodeError):
            continue
        if not isinstance(lock_data, dict):
            continue
        lock_pairs = _extract_packages_from_lock(lock_data)
        parsed_locks.append((lock_file, rel_lock, lock_pairs))
        lock_by_dir[lock_file.parent.resolve()] = (
            lock_file,
            {pkg_id.lower(): ver for pkg_id, ver in lock_pairs},
        )

    def record(pkg_id: str, version: str, project_name: str, rel_source: str, *, from_assets: bool) -> None:
        key = pkg_id.lower()
        if not from_assets and (project_name, key) in assets_seen_project_pkg:
            return
        if from_assets:
            assets_seen_project_pkg.add((project_name, key))
        inst_key = (key, version)
        if inst_key not in instance_id:
            instance_id[inst_key] = pkg_id
            instance_projects[inst_key] = set()
            instance_sources[inst_key] = []
        instance_projects[inst_key].add(project_name)
        if rel_source not in instance_sources[inst_key]:
            instance_sources[inst_key].append(rel_source)

    for assets_file in (*godot_assets, *obj_assets):
        rel = assets_file.relative_to(resolved_root).as_posix()
        try:
            data = json.loads(assets_file.read_text(encoding="utf-8"))
        except (OSError, json.JSONDecodeError):
            continue
        if not isinstance(data, dict):
            continue
        if assets_packages_path is None:
            assets_packages_path = _extract_packages_path_from_assets(data)
        assets_pairs = _extract_packages_from_assets(data)
        proj_dir = _resolve_assets_project_dir(resolved_root, assets_file, data).resolve()
        sibling_lock_info = lock_by_dir.get(proj_dir)
        if sibling_lock_info is not None:
            sibling_lock, lock_pkgs = sibling_lock_info
            assets_pkgs = {pkg_id.lower(): ver for pkg_id, ver in assets_pairs}
            try:
                lock_newer = sibling_lock.stat().st_mtime > assets_file.stat().st_mtime
            except OSError:
                lock_newer = False
            if lock_pkgs and lock_pkgs != assets_pkgs and lock_newer:
                rel_lock = sibling_lock.relative_to(resolved_root).as_posix()
                warnings.append(
                    f"Stale project.assets.json ({rel}) is older than {rel_lock}; "
                    "using lockfile versions. Run 'gft restore' to refresh local build assets."
                )
                continue
        discovered_files.append(rel)
        project_name = _infer_assets_project_name(resolved_root, assets_file, data)
        for pkg_id, ver in assets_pairs:
            record(pkg_id, ver, project_name, rel, from_assets=True)

    for lock_file, rel, lock_pairs in parsed_locks:
        discovered_files.append(rel)
        project_name = _infer_lock_project_name(resolved_root, lock_file)
        for pkg_id, ver in lock_pairs:
            record(pkg_id, ver, project_name, rel, from_assets=False)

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

    instances_by_key: dict[str, list[ResolvedPackage]] = {}
    all_instances: list[ResolvedPackage] = []
    for key, version in sorted(instance_id, key=lambda kv: (kv[0], _version_sort_key(kv[1]))):
        pkg_id = instance_id[(key, version)]
        candidate_dir = effective_nuget / key / version.lower()
        resolved_pkg = ResolvedPackage(
            package_id=pkg_id,
            version=version,
            projects=tuple(sorted(instance_projects[(key, version)])),
            package_dir=candidate_dir if candidate_dir.is_dir() else None,
            sources=tuple(instance_sources[(key, version)]),
        )
        all_instances.append(resolved_pkg)
        instances_by_key.setdefault(key, []).append(resolved_pkg)

    packages: dict[str, ResolvedPackage] = {}
    version_conflicts: dict[str, dict[str, tuple[str, ...]]] = {}
    for key, group in sorted(instances_by_key.items()):
        packages[key] = group[-1]
        if len(group) > 1:
            version_conflicts[group[-1].package_id] = {inst.version: inst.projects for inst in group}

    primary_version: str | None = None
    if all_instances:
        counts = Counter(inst.version for inst in all_instances)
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
        package_instances=tuple(all_instances),
        version_conflicts=version_conflicts,
        discovered_files=tuple(discovered_files),
        primary_version=primary_version,
        capability_map_path=cap_path,
        skills_source_dir=skills_dir,
        warnings=tuple(warnings),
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


def load_generated_symbols(path: Path | None) -> list[GeneratedSymbolEntry]:
    """Load zero-DLL compile-time generated symbol entries from ``ai/capability-map.json``."""
    if path is None or not path.is_file():
        return []
    raw = json.loads(path.read_text(encoding="utf-8"))
    if not isinstance(raw, dict):
        return []
    items = raw.get("generatedSymbols") or raw.get("generated_symbols") or []
    if not isinstance(items, list):
        return []

    entries: list[GeneratedSymbolEntry] = []
    for item in items:
        if not isinstance(item, dict):
            continue
        name = str(item.get("name") or "").strip()
        if not name:
            continue
        short_name = str(item.get("shortName") or item.get("short_name") or name.rsplit(".", 1)[-1]).strip()
        raw_members = item.get("members") or []
        members: list[GeneratedSymbolMember] = []
        if isinstance(raw_members, list):
            for mem in raw_members:
                if not isinstance(mem, dict):
                    continue
                sig = str(mem.get("signature") or "").strip()
                if not sig:
                    continue
                members.append(
                    GeneratedSymbolMember(
                        kind=str(mem.get("kind") or "member").strip(),
                        signature=sig,
                        summary=str(mem.get("summary") or "").strip(),
                    )
                )
        entries.append(
            GeneratedSymbolEntry(
                name=name,
                short_name=short_name,
                aliases=_as_str_tuple(item.get("aliases")),
                kind=str(item.get("kind") or "generated-type").strip(),
                package_id=str(item.get("packageId") or item.get("package_id") or "").strip(),
                bundled_in=_as_str_tuple(item.get("bundledIn") if "bundledIn" in item else item.get("bundled_in")),
                required_additional_files=_as_str_tuple(
                    item.get("requiredAdditionalFiles")
                    if "requiredAdditionalFiles" in item
                    else item.get("required_additional_files")
                ),
                summary=str(item.get("summary") or "").strip(),
                members=tuple(members),
                skill=str(item.get("skill") or "").strip(),
            )
        )
    return entries


_TFM_RE = re.compile(r"^(net|netcoreapp|netstandard)(\d+)(?:\.(\d+))?(?:-(.+))?$", re.IGNORECASE)
_TFM_FAMILY_PRIORITY: dict[str, int] = {
    "net": 3,
    "netcoreapp": 2,
    "netstandard": 1,
}


def _tfm_sort_key(tfm_name: str) -> tuple[int, tuple[int, int], int, str]:
    """Sort NuGet lib TFM directories numerically (e.g. net11.0 > net10.0 > net9.0 > netstandard2.1)."""
    normalized = tfm_name.strip().lower()
    match = _TFM_RE.match(normalized)
    if not match:
        return (0, (0, 0), 0, normalized)
    family = match.group(1).lower()
    major = int(match.group(2))
    minor = int(match.group(3) or 0)
    # Prefer platform-neutral TFMs (e.g. net10.0) over OS-specific variants (e.g. net10.0-windows).
    platform_neutral = 1 if match.group(4) is None else 0
    return (_TFM_FAMILY_PRIORITY.get(family, 0), (major, minor), platform_neutral, normalized)


def _select_package_lib_dir(package_dir: Path) -> Path | None:
    lib_dir = package_dir / "lib"
    if not lib_dir.is_dir():
        return None
    tfms = sorted((p for p in lib_dir.iterdir() if p.is_dir()), key=lambda p: _tfm_sort_key(p.name), reverse=True)
    return tfms[0] if tfms else None


def iter_package_assemblies(graph: PackageGraph) -> list[tuple[ResolvedPackage, Path | None, Path | None]]:
    """Return ``(package, dll_path, xml_path)`` tuples across all resolved GFramework package instances."""
    results: list[tuple[ResolvedPackage, Path | None, Path | None]] = []
    for pkg in graph.package_instances:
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


def _strip_cref_prefix(cref: str) -> str:
    if len(cref) > 2 and cref[1] == ":" and cref[0] in "TMPFE!":
        return cref[2:]
    return cref


def _render_xml_inline(elem: ET.Element | None) -> str:
    if elem is None:
        return ""
    parts: list[str] = []
    if elem.text:
        parts.append(elem.text)
    for child in elem:
        tag = child.tag.rsplit("}", 1)[-1]
        if tag in ("see", "seealso"):
            cref = _strip_cref_prefix(child.attrib.get("cref") or child.attrib.get("langword") or child.attrib.get("href") or "")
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


def _split_xml_type_list(text: str) -> list[str]:
    parts: list[str] = []
    depth_brace = 0
    depth_bracket = 0
    buf: list[str] = []
    for ch in text:
        if ch == "{":
            depth_brace += 1
        elif ch == "}":
            depth_brace = max(0, depth_brace - 1)
        elif ch == "[":
            depth_bracket += 1
        elif ch == "]":
            depth_bracket = max(0, depth_bracket - 1)
        if ch == "," and depth_brace == 0 and depth_bracket == 0:
            parts.append("".join(buf).strip())
            buf = []
        else:
            buf.append(ch)
    tail = "".join(buf).strip()
    if tail:
        parts.append(tail)
    return parts


def _format_xml_type(raw: str) -> str:
    s = raw.strip()
    if not s:
        return ""
    by_ref = False
    if s.endswith("@"):
        by_ref = True
        s = s[:-1]
    array_suffix = ""
    while True:
        m_arr = re.search(r"(\[[,0-9:]*\])$", s)
        if not m_arr:
            break
        array_suffix = ("[" + "," * m_arr.group(1).count(",") + "]") + array_suffix
        s = s[: m_arr.start()]
    m_mparam = re.fullmatch(r"``(\d+)", s)
    if m_mparam:
        idx = int(m_mparam.group(1))
        res = ("TMethod" if idx == 0 else f"TMethod{idx + 1}") + array_suffix
        return f"ref {res}" if by_ref else res
    m_tparam = re.fullmatch(r"`(\d+)", s)
    if m_tparam:
        idx = int(m_tparam.group(1))
        res = ("T" if idx == 0 else f"T{idx + 1}") + array_suffix
        return f"ref {res}" if by_ref else res
    brace_start = s.find("{")
    if brace_start != -1 and s.endswith("}"):
        outer = s[:brace_start]
        inner = s[brace_start + 1 : -1]
        args = [_format_xml_type(a) for a in _split_xml_type_list(inner)]
        if outer == "System.Nullable" and len(args) == 1:
            res = f"{args[0]}?{array_suffix}"
            return f"ref {res}" if by_ref else res
        short_outer = re.sub(r"`+\d+$", "", outer.rsplit(".", 1)[-1])
        res = f"{short_outer}<{', '.join(args)}>{array_suffix}"
        return f"ref {res}" if by_ref else res
    if s in _BUILTIN_CLR_TYPES:
        res = f"{_BUILTIN_CLR_TYPES[s]}{array_suffix}"
        return f"ref {res}" if by_ref else res
    short = re.sub(r"`+\d+$", "", s.rsplit(".", 1)[-1])
    res = f"{short}{array_suffix}"
    return f"ref {res}" if by_ref else res


def _is_godot_generated_noise(kind: str, full_name: str, short_name: str, declaring_type: str) -> bool:
    for path in (full_name, declaring_type):
        if path and any(seg in _GODOT_NOISE_NESTED_TYPES for seg in path.split(".")):
            return True
    return kind == "method" and short_name in _GODOT_NOISE_MEMBER_NAMES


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
    declaring_type, member_name = no_params.rsplit(".", 1) if "." in no_params else ("", no_params)
    if member_name == "#ctor":
        kind = "constructor"
        display_name = declaring_type.rsplit(".", 1)[-1] if declaring_type else "#ctor"
    else:
        display_name = member_name
    if sep:
        raw_inner = params_tail[:-1] if params_tail.endswith(")") else params_tail
        formatted_params = ", ".join(_format_xml_type(p) for p in _split_xml_type_list(raw_inner))
        signature = f"{display_name}({formatted_params})"
    else:
        signature = display_name
    return kind, no_params, display_name, declaring_type, signature


def load_xml_doc_members(graph: PackageGraph, *, include_generated_noise: bool = False) -> list[XmlDocMember]:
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
            if not include_generated_noise and _is_godot_generated_noise(kind, full_name, short_name, declaring_type):
                continue
            members.append(
                XmlDocMember(
                    xml_id=xml_id,
                    kind=kind,
                    full_name=full_name,
                    short_name=short_name,
                    declaring_type=declaring_type,
                    signature=signature,
                    summary=_render_xml_inline(member_elem.find("summary")),
                    remarks=_render_xml_inline(member_elem.find("remarks")),
                    params=tuple(
                        (p.attrib.get("name", "").strip(), _render_xml_inline(p))
                        for p in member_elem.findall("param")
                        if p.attrib.get("name", "").strip()
                    ),
                    returns=_render_xml_inline(member_elem.find("returns")),
                    exceptions=tuple(
                        (_strip_cref_prefix(e.attrib.get("cref", "").strip()), _render_xml_inline(e))
                        for e in member_elem.findall("exception")
                        if e.attrib.get("cref", "").strip()
                    ),
                    package_id=pkg.package_id,
                    package_version=pkg.version,
                    assembly_name=assembly_name,
                    dll_path=dll_path,
                    projects=pkg.projects,
                )
            )
    return members


__all__ = [
    "AI_INDEX_END",
    "AI_INDEX_MAX_BYTES",
    "AI_INDEX_START",
    "CapabilityEntry",
    "GFRAMEWORK_PACKAGE_PREFIX",
    "GeneratedSymbolEntry",
    "GeneratedSymbolMember",
    "PREFERRED_METADATA_PACKAGES",
    "PackageGraph",
    "ResolvedPackage",
    "SKILL_DIR_PREFIX",
    "SKIP_WALK_DIRS",
    "XmlDocMember",
    "discover_package_graph",
    "format_search_markdown",
    "format_show_markdown",
    "is_gframework_package",
    "iter_package_assemblies",
    "load_capability_map",
    "load_generated_symbols",
    "load_xml_doc_members",
    "render_ai_index_block",
    "run_ai_sync",
    "run_api_search",
    "run_api_show",
    "search_api",
    "show_api",
    "sync_ai_context",
]
