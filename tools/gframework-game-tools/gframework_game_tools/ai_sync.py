# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Bounded AGENTS.md AI index rendering and symlink-safe ``gframework-*`` skill synchronization."""
from __future__ import annotations

import json
import os
from pathlib import Path
import re
import shutil
import sys
from typing import TYPE_CHECKING, Any

if TYPE_CHECKING:
    from .ai_discovery import CapabilityEntry, PackageGraph

AI_INDEX_START = "<!-- gframework:ai-index:start -->"
AI_INDEX_END = "<!-- gframework:ai-index:end -->"
AI_INDEX_MAX_BYTES = 4096
SKILL_DIR_PREFIX = "gframework-"
_SKIP_SKILL_NAMES: frozenset[str] = frozenset({"__pycache__", ".DS_Store"})
_WS_RE = re.compile(r"\s+")


def _cell(text: str, max_len: int = 72) -> str:
    cleaned = _WS_RE.sub(" ", text).replace("|", "/").strip()
    if len(cleaned) <= max_len:
        return cleaned
    return cleaned[: max(1, max_len - 1)].rstrip() + "…"


def _list_source_skills(skills_source_dir: Path | None) -> list[Path]:
    if skills_source_dir is None or not skills_source_dir.is_dir():
        return []
    return sorted(
        (
            p
            for p in skills_source_dir.iterdir()
            if not p.is_symlink() and p.is_dir() and p.name.startswith(SKILL_DIR_PREFIX)
        ),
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

    installed_keys = set(graph.packages)
    optional_entries = [
        c for c in capabilities
        if (c.optional or c.when_not_to_use) and c.package_id.lower() not in installed_keys
    ]
    table_entries = sorted(
        [c for c in capabilities if (not c.optional) or (c.package_id.lower() in installed_keys)],
        key=lambda c: (0 if c.package_id.lower() in installed_keys else 1, c.domain.lower(), c.id.lower()),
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
        return "\n".join([*header_lines, *rows, *opt, *sk, AI_INDEX_END])

    def byte_len(text: str) -> int:
        return len(text.encode("utf-8"))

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


def _assert_no_symlink_components(path: Path, boundary: Path) -> None:
    """Reject symlinks on ``path`` and any intermediate component inside ``boundary``."""
    if path.is_symlink():
        raise ValueError(f"Refusing symlink path: {path}")
    boundary_norm = Path(os.path.normpath(str(boundary)))
    current = Path(os.path.normpath(str(path)))
    checked: list[Path] = []
    while True:
        checked.append(current)
        if current == boundary_norm or current.parent == current:
            break
        current = current.parent
    for node in reversed(checked):
        if node.is_symlink():
            raise ValueError(f"Refusing symlink path component: {node}")


def _assert_contained_real_path(path: Path, boundary_real: Path) -> None:
    resolved = path.resolve()
    if not resolved.is_relative_to(boundary_real):
        raise ValueError(f"Refusing path outside managed boundary '{boundary_real}': {path} -> {resolved}")


def _validate_agents_target(resolved_agents: Path, root: Path) -> None:
    root_real = root.resolve()
    if resolved_agents.is_symlink():
        raise ValueError(f"Refusing to read or modify symlink AGENTS file: {resolved_agents}")
    try:
        resolved_agents.relative_to(root)
    except ValueError:
        pass
    else:
        _assert_no_symlink_components(resolved_agents, root)
        _assert_contained_real_path(resolved_agents, root_real)
    if resolved_agents.exists() and resolved_agents.is_dir():
        raise ValueError(f"AGENTS target is a directory, expected a file: {resolved_agents}")


def _validate_skills_root(resolved_skills: Path, root: Path) -> Path:
    if resolved_skills.is_symlink():
        raise ValueError(f"Refusing symlink skills directory: {resolved_skills}")
    try:
        resolved_skills.relative_to(root)
    except ValueError:
        pass
    else:
        _assert_no_symlink_components(resolved_skills, root)
    if resolved_skills.exists() and not resolved_skills.is_dir():
        raise ValueError(f"Skills target exists and is not a directory: {resolved_skills}")
    return resolved_skills.resolve()


def _collect_tree_bytes(directory: Path, *, reject_symlinks: bool = False, boundary_real: Path | None = None) -> tuple[dict[str, bytes], set[str]]:
    """Collect relative file bytes and relative subdirectory paths under ``directory``."""
    files: dict[str, bytes] = {}
    dirs: set[str] = set()
    for dirpath, dirnames, filenames in os.walk(directory, followlinks=False):
        cur = Path(dirpath)
        kept_dirs: list[str] = []
        for dname in sorted(dirnames):
            if dname in _SKIP_SKILL_NAMES:
                continue
            dpath = cur / dname
            if dpath.is_symlink():
                if reject_symlinks:
                    raise ValueError(f"Refusing symlink inside managed skills directory: {dpath}")
                continue
            if boundary_real is not None:
                _assert_contained_real_path(dpath, boundary_real)
            dirs.add(dpath.relative_to(directory).as_posix())
            kept_dirs.append(dname)
        dirnames[:] = kept_dirs
        for fname in sorted(filenames):
            if fname in _SKIP_SKILL_NAMES:
                continue
            full = cur / fname
            if full.is_symlink():
                if reject_symlinks:
                    raise ValueError(f"Refusing symlink inside managed skills directory: {full}")
                continue
            if boundary_real is not None:
                _assert_contained_real_path(full, boundary_real)
            rel = full.relative_to(directory).as_posix()
            files[rel] = full.read_bytes()
    return files, dirs


def _required_parent_dirs(rel_files: dict[str, bytes]) -> set[str]:
    needed: set[str] = set()
    for rel in rel_files:
        parts = Path(rel).parts[:-1]
        for idx in range(1, len(parts) + 1):
            needed.add("/".join(parts[:idx]))
    return needed


def _prepare_writable_file(dest_dir: Path, rel: str, skills_real: Path) -> Path:
    """Ensure parent dirs exist (replacing conflicting regular files) and replace any dir at target."""
    parts = Path(rel).parts
    cur = dest_dir
    for part in parts[:-1]:
        cur = cur / part
        if cur.is_symlink():
            raise ValueError(f"Refusing symlink inside managed skills directory: {cur}")
        if cur.exists():
            if not cur.is_dir():
                cur.unlink()
                cur.mkdir()
        else:
            cur.mkdir()
        _assert_contained_real_path(cur, skills_real)

    target = cur / parts[-1]
    if target.is_symlink():
        raise ValueError(f"Refusing symlink inside managed skills directory: {target}")
    if target.exists() and target.is_dir():
        _assert_contained_real_path(target, skills_real)
        shutil.rmtree(target)
    _assert_contained_real_path(target, skills_real)
    return target


def _prune_empty_dirs(dest_dir: Path, skills_real: Path) -> None:
    if not dest_dir.is_dir():
        return
    for dirpath, _, _ in os.walk(dest_dir, topdown=False, followlinks=False):
        cur = Path(dirpath)
        if cur == dest_dir:
            continue
        if cur.is_symlink():
            raise ValueError(f"Refusing symlink inside managed skills directory: {cur}")
        _assert_contained_real_path(cur, skills_real)
        if not any(cur.iterdir()):
            cur.rmdir()


def sync_ai_context(
    graph: PackageGraph,
    *,
    agents_file: Path,
    skills_dir: Path,
    check_only: bool = False,
) -> dict[str, Any]:
    """Idempotently sync the bounded AGENTS.md AI index block and ``gframework-*`` skills."""
    from .ai_discovery import load_capability_map

    resolved_agents = agents_file if agents_file.is_absolute() else (graph.root / agents_file)
    resolved_skills = skills_dir if skills_dir.is_absolute() else (graph.root / skills_dir)
    _validate_agents_target(resolved_agents, graph.root)
    skills_real = _validate_skills_root(resolved_skills, graph.root)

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
        drifts.append(
            f"agents_file_missing: {resolved_agents}"
            if not agents_exists
            else f"agents_block_out_of_date: {resolved_agents}"
        )

    skills_added: list[str] = []
    skills_updated: list[str] = []
    skills_removed: list[str] = []
    skills_unchanged: list[str] = []

    if graph.skills_source_dir is not None:
        desired_skill_names = {p.name for p in source_skill_dirs}
        existing_managed: dict[str, Path] = {}
        if resolved_skills.is_dir():
            for child in sorted(resolved_skills.iterdir(), key=lambda p: p.name):
                if not child.name.startswith(SKILL_DIR_PREFIX):
                    continue
                if child.is_symlink():
                    raise ValueError(f"Refusing symlink inside managed skills directory: {child}")
                _assert_contained_real_path(child, skills_real)
                existing_managed[child.name] = child

        for stale_name in sorted(set(existing_managed) - desired_skill_names):
            skills_removed.append(stale_name)
            drifts.append(f"skill_stale_dir: {existing_managed[stale_name]}")

        source_trees: dict[str, tuple[dict[str, bytes], set[str]]] = {}
        for src_dir in source_skill_dirs:
            name = src_dir.name
            dest_dir = resolved_skills / name
            src_files, _ = _collect_tree_bytes(src_dir)
            req_dirs = _required_parent_dirs(src_files)
            source_trees[name] = (src_files, req_dirs)

            if not dest_dir.exists():
                skills_added.append(name)
                drifts.append(f"skill_missing: {dest_dir}")
                continue
            if dest_dir.is_symlink():
                raise ValueError(f"Refusing symlink inside managed skills directory: {dest_dir}")
            _assert_contained_real_path(dest_dir, skills_real)
            if not dest_dir.is_dir():
                skills_updated.append(name)
                drifts.append(f"skill_type_mismatch: {dest_dir}")
                continue

            dest_files, dest_dirs = _collect_tree_bytes(dest_dir, reject_symlinks=True, boundary_real=skills_real)
            extra_dirs = sorted(dest_dirs - req_dirs)
            if src_files == dest_files and not extra_dirs:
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
            for extra_rel in extra_dirs:
                drifts.append(f"skill_stale_dir: {dest_dir / extra_rel}")

        if not check_only:
            for stale_name in skills_removed:
                stale_path = existing_managed[stale_name]
                if stale_path.is_dir():
                    shutil.rmtree(stale_path)
                else:
                    stale_path.unlink(missing_ok=True)
            for src_dir in source_skill_dirs:
                name = src_dir.name
                dest_dir = resolved_skills / name
                src_files, req_dirs = source_trees[name]
                if dest_dir.exists() and not dest_dir.is_dir():
                    dest_dir.unlink()
                dest_files, dest_dirs = (
                    _collect_tree_bytes(dest_dir, reject_symlinks=True, boundary_real=skills_real)
                    if dest_dir.is_dir()
                    else ({}, set())
                )
                if dest_dir.is_dir() and src_files == dest_files and not (dest_dirs - req_dirs):
                    continue
                dest_dir.mkdir(parents=True, exist_ok=True)
                _assert_contained_real_path(dest_dir, skills_real)
                for rel in sorted(set(dest_files) - set(src_files)):
                    stale_file = dest_dir / rel
                    if stale_file.is_symlink():
                        raise ValueError(f"Refusing symlink inside managed skills directory: {stale_file}")
                    stale_file.unlink(missing_ok=True)
                for rel, content in src_files.items():
                    target_path = _prepare_writable_file(dest_dir, rel, skills_real)
                    if dest_files.get(rel) == content and target_path.is_file():
                        continue
                    target_path.write_bytes(content)
                _prune_empty_dirs(dest_dir, skills_real)

    if not check_only and agents_changed:
        resolved_agents.parent.mkdir(parents=True, exist_ok=True)
        resolved_agents.write_text(desired_text, encoding="utf-8", newline="\n")

    in_sync = not drifts
    return {
        "inSync": in_sync if check_only else True,
        "checkOnly": check_only,
        "changed": not in_sync,
        "primaryVersion": graph.primary_version,
        "versionConflicts": {
            pkg_id: {ver: list(projs) for ver, projs in ver_map.items()}
            for pkg_id, ver_map in graph.version_conflicts.items()
        },
        "warnings": list(graph.warnings),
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


def _format_conflict_summary(conflicts: dict[str, dict[str, tuple[str, ...]]]) -> str:
    parts = []
    for pkg_id, ver_map in sorted(conflicts.items()):
        details = ", ".join(f"{ver} ({'/'.join(projs)})" for ver, projs in sorted(ver_map.items()))
        parts.append(f"{pkg_id}: {details}")
    return "; ".join(parts)


_AI_INDEX_HEADER_VERSION_RE = re.compile(
    r"^##\s+GFramework AI Index \((?:v(?P<ver>[0-9]+\.[0-9]+\.[0-9]+[^)]*)|(?P<state>unrestored))\)",
    re.MULTILINE,
)


def _check_offline_lockfile_sync(
    graph: PackageGraph,
    *,
    agents_file: Path,
    skills_dir: Path,
) -> dict[str, Any]:
    """Validate AGENTS.md AI index & managed skills offline using only lockfile metadata."""
    resolved_agents = agents_file if agents_file.is_absolute() else (graph.root / agents_file)
    resolved_skills = skills_dir if skills_dir.is_absolute() else (graph.root / skills_dir)
    _validate_agents_target(resolved_agents, graph.root)
    skills_real = _validate_skills_root(resolved_skills, graph.root)

    drifts: list[str] = []
    block_bytes = 0
    if not resolved_agents.is_file():
        drifts.append(f"agents_file_missing: {resolved_agents}")
    else:
        text = resolved_agents.read_text(encoding="utf-8")
        start_idx = text.find(AI_INDEX_START)
        end_idx = text.find(AI_INDEX_END)
        if start_idx == -1 and end_idx == -1:
            drifts.append(f"agents_ai_index_missing: {resolved_agents}")
        elif (start_idx == -1) != (end_idx == -1) or end_idx < start_idx:
            drifts.append(f"agents_markers_unbalanced: {resolved_agents}")
        else:
            block = text[start_idx : end_idx + len(AI_INDEX_END)]
            block_bytes = len(block.encode("utf-8"))
            if block_bytes > AI_INDEX_MAX_BYTES:
                drifts.append(
                    f"agents_block_too_large: {block_bytes} B > {AI_INDEX_MAX_BYTES} B ({resolved_agents})"
                )
            ver_m = _AI_INDEX_HEADER_VERSION_RE.search(block)
            if ver_m is None:
                drifts.append(f"agents_header_missing: {resolved_agents}")
            else:
                header_ver = ver_m.group("ver")
                if graph.primary_version and header_ver != graph.primary_version:
                    drifts.append(
                        f"agents_version_drift: header=v{header_ver or 'unrestored'} "
                        f"lockfile=v{graph.primary_version} ({resolved_agents})"
                    )

    skills_unchanged: list[str] = []
    if resolved_skills.is_dir():
        for child in sorted(resolved_skills.iterdir(), key=lambda p: p.name):
            if not child.name.startswith(SKILL_DIR_PREFIX):
                continue
            if child.is_symlink():
                raise ValueError(f"Refusing symlink inside managed skills directory: {child}")
            _assert_contained_real_path(child, skills_real)
            if not child.is_dir() or not (child / "SKILL.md").is_file():
                drifts.append(f"skill_invalid: {child}")
            else:
                skills_unchanged.append(child.name)

    return {
        "inSync": not drifts,
        "checkOnly": True,
        "offline": True,
        "mode": "lockfile-offline",
        "changed": bool(drifts),
        "primaryVersion": graph.primary_version,
        "versionConflicts": {},
        "warnings": list(graph.warnings),
        "blockBytes": block_bytes,
        "maxBytes": AI_INDEX_MAX_BYTES,
        "agentsFile": str(resolved_agents),
        "agentsChanged": False,
        "skillsDir": str(resolved_skills),
        "skillsSource": None,
        "skillsAdded": [],
        "skillsUpdated": [],
        "skillsRemoved": [],
        "skillsUnchanged": skills_unchanged,
        "drifts": drifts,
    }


def run_ai_sync(
    root: Path,
    *,
    agents_file: Path = Path("AGENTS.md"),
    skills_dir: Path = Path(".agents/skills"),
    check_only: bool = False,
    as_json: bool = False,
    capability_map: Path | None = None,
    skills_source: Path | None = None,
    offline: bool = False,
) -> int:
    """CLI handler for ``gft ai sync`` (supports ``--offline`` and lockfile-only check fallback)."""
    from .ai_discovery import discover_package_graph

    graph = discover_package_graph(root, capability_map=capability_map, skills_source=skills_source)

    if graph.version_conflicts:
        conflict_msg = (
            "Conflicting GeWuYou.GFramework package versions detected across projects: "
            + _format_conflict_summary(graph.version_conflicts)
            + ". Align package versions before running `gft ai sync`."
        )
        if as_json:
            print(json.dumps({
                "inSync": False,
                "checkOnly": check_only,
                "offline": offline,
                "error": conflict_msg,
                "versionConflicts": {
                    pkg_id: {ver: list(projs) for ver, projs in ver_map.items()}
                    for pkg_id, ver_map in graph.version_conflicts.items()
                },
            }, indent=2, ensure_ascii=False))
        else:
            print(f"ERROR: {conflict_msg}", file=sys.stderr)
        return 1

    metadata_missing = graph.capability_map_path is None and graph.skills_source_dir is None
    has_lockfile_packages = bool(graph.packages)
    use_offline_lockfile = check_only and metadata_missing and (offline or has_lockfile_packages)

    if use_offline_lockfile:
        result = _check_offline_lockfile_sync(graph, agents_file=agents_file, skills_dir=skills_dir)
        if as_json:
            print(json.dumps(result, indent=2, ensure_ascii=False))
        else:
            for warning in graph.warnings:
                print(f"WARNING: {warning}", file=sys.stderr)
            if result["inSync"]:
                print(
                    f"AI sync check PASS (offline lockfile mode): {result['agentsFile']} "
                    f"({result['blockBytes']}/{result['maxBytes']} B) matches v{graph.primary_version or 'unrestored'}."
                )
            else:
                for drift in result["drifts"]:
                    print(f"DRIFT: {drift}", file=sys.stderr)
                print(
                    f"AI sync check FAIL (offline lockfile mode): {len(result['drifts'])} drift item(s) detected.",
                    file=sys.stderr,
                )
        return 0 if result["inSync"] else 1

    if metadata_missing:
        missing_msg = (
            "No GFramework AI metadata found (neither ai/capability-map.json nor skills/ directory "
            "was discovered in restored NuGet packages or repository). Restore packages first or "
            "pass --capability-map / --skills-source."
        )
        if as_json:
            print(json.dumps({
                "inSync": False,
                "checkOnly": check_only,
                "offline": offline,
                "error": missing_msg,
                "primaryVersion": graph.primary_version,
                "capabilityMap": None,
                "skillsSource": None,
            }, indent=2, ensure_ascii=False))
        else:
            print(f"ERROR: {missing_msg}", file=sys.stderr)
        return 1

    result = sync_ai_context(graph, agents_file=agents_file, skills_dir=skills_dir, check_only=check_only)
    if offline:
        result["offline"] = True
    if as_json:
        print(json.dumps(result, indent=2, ensure_ascii=False))
    else:
        for warning in graph.warnings:
            print(f"WARNING: {warning}", file=sys.stderr)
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
