#!/usr/bin/env python3
# Copyright (c) 2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Validate that all authored public and protected APIs in Godot modules have XML documentation.

Because Godot.SourceGenerators 4.8.0 emits undocumented public GodotInternal trampoline types
and Roslyn does not honor per-file .editorconfig CS1591 suppression on generated trees,
GFramework.Godot*.csproj keep <NoWarn>$(NoWarn);CS1591</NoWarn>. This deterministic gate closes
the gap by inspecting compiled Release PE metadata (via GFramework.Tools.ApiDocExtractor)
against the emitted Release XML documentation files while excluding Godot-generated trampoline
and compiler-synthesized symbols.
"""

from __future__ import annotations

import argparse
import json
import subprocess
import sys
import xml.etree.ElementTree as ET
from dataclasses import dataclass
from pathlib import Path


REPO_ROOT = Path(__file__).resolve().parent.parent

DEFAULT_GODOT_PROJECTS = (
    "GFramework.Godot",
    "GFramework.Godot.Acceptance",
    "GFramework.Godot.Vfx",
)

# Nested helper types synthesized by Godot.SourceGenerators on every GodotObject subclass.
GODOT_GENERATED_NESTED_SUFFIXES = (
    ".GodotInternal",
    ".MethodName",
    ".PropertyName",
    ".SignalName",
)

# Bridge methods synthesized by Godot.SourceGenerators onto partial GodotObject subclasses.
GODOT_GENERATED_MEMBER_NAMES = frozenset({
    "SaveGodotObjectData",
    "RestoreGodotObjectData",
    "GetGodotPropertyDefaultValues",
    "InvokeGodotClassMethod",
    "HasGodotClassMethod",
    "HasGodotClassSignal",
    "GetGodotClassPropertyValue",
    "SetGodotClassPropertyValue",
    "GetGodotMethodTrampolines",
    "GetGodotPropertyTrampolines",
    "GetGodotRaiseSignalTrampolines",
})


@dataclass(frozen=True)
class UndocumentedSymbol:
    """Represents a single authored public or protected API lacking XML documentation."""

    assembly: str
    kind: str
    doc_id: str
    signature: str


def is_godot_generated_type(doc_id: str) -> bool:
    """Return True when a type docId belongs to a Godot.SourceGenerators synthesized nested type."""
    body = doc_id[2:] if len(doc_id) > 2 and doc_id[1] == ":" else doc_id
    return any(
        body.endswith(suffix) or f"{suffix}." in body
        for suffix in GODOT_GENERATED_NESTED_SUFFIXES
    )


def is_excluded_member(type_doc_id: str, member_kind: str, member_doc_id: str) -> bool:
    """Return True for Godot-generated bridge methods or implicit parameterless constructors."""
    if is_godot_generated_type(type_doc_id):
        return True

    body = member_doc_id[2:] if len(member_doc_id) > 2 and member_doc_id[1] == ":" else member_doc_id
    paren_idx = body.find("(")
    name_path = body[:paren_idx] if paren_idx != -1 else body
    member_name = name_path.rsplit(".", 1)[-1]

    if member_name in GODOT_GENERATED_MEMBER_NAMES:
        return True

    # C# CS1591 does not require XML docs on compiler-synthesized default parameterless constructors
    # (which are indistinguishable from trivial parameterless ctors in PE metadata without PDB source maps).
    if member_kind == "constructor" and paren_idx == -1 and member_name == "#ctor":
        return True

    return False


def has_meaningful_xml_doc(member_element: ET.Element) -> bool:
    """Return True when a <member> XML node carries <inheritdoc/> or non-empty summary/remarks text."""
    if member_element.find("inheritdoc") is not None:
        return True

    for tag in ("summary", "remarks"):
        for child in member_element.findall(tag):
            text = "".join(child.itertext()).strip()
            if text:
                return True
            if child.find("see") is not None or child.find("paramref") is not None:
                return True

    return False


def load_documented_ids(xml_path: Path) -> set[str]:
    """Parse a compiler-generated XML documentation file and return all meaningfully documented docIds."""
    tree = ET.parse(xml_path)
    root = tree.getroot()
    members_el = root.find("members")
    if members_el is None:
        return set()

    documented: set[str] = set()
    for node in members_el.findall("member"):
        doc_id = (node.get("name") or "").strip()
        if doc_id and has_meaningful_xml_doc(node):
            documented.add(doc_id)
    return documented


def audit_assembly(assembly_meta: dict[str, object], documented_ids: set[str]) -> list[UndocumentedSymbol]:
    """Compare one extracted assembly's public/protected APIs against its documented XML IDs."""
    assembly_name = str(assembly_meta.get("assemblyName") or "")
    types = assembly_meta.get("types")
    if not isinstance(types, list):
        return []

    missing: list[UndocumentedSymbol] = []
    for type_entry in types:
        if not isinstance(type_entry, dict):
            continue
        type_doc_id = str(type_entry.get("docId") or "")
        if not type_doc_id or is_godot_generated_type(type_doc_id):
            continue

        if type_doc_id not in documented_ids:
            missing.append(
                UndocumentedSymbol(
                    assembly=assembly_name,
                    kind="type",
                    doc_id=type_doc_id,
                    signature=str(type_entry.get("declaration") or type_doc_id),
                )
            )

        members = type_entry.get("members")
        if not isinstance(members, list):
            continue
        for member_entry in members:
            if not isinstance(member_entry, dict):
                continue
            member_doc_id = str(member_entry.get("docId") or "")
            member_kind = str(member_entry.get("kind") or "member")
            if not member_doc_id or is_excluded_member(type_doc_id, member_kind, member_doc_id):
                continue
            if member_doc_id not in documented_ids:
                missing.append(
                    UndocumentedSymbol(
                        assembly=assembly_name,
                        kind=member_kind,
                        doc_id=member_doc_id,
                        signature=str(member_entry.get("signature") or member_doc_id),
                    )
                )

    return missing


def extract_metadata(repo_root: Path, dll_paths: list[Path]) -> dict[str, object]:
    """Invoke GFramework.Tools.ApiDocExtractor on Release DLLs and return parsed JSON."""
    extractor_dir = repo_root / "GFramework.Tools.ApiDocExtractor"
    extractor_csproj = extractor_dir / "GFramework.Tools.ApiDocExtractor.csproj"
    extractor_dll = extractor_dir / "bin" / "Release" / "net10.0" / "GFramework.Tools.ApiDocExtractor.dll"

    if not extractor_dll.is_file():
        if not extractor_csproj.is_file():
            raise RuntimeError(f"ApiDocExtractor project not found at {extractor_csproj}.")
        build_proc = subprocess.run(
            ["dotnet", "build", str(extractor_csproj), "-c", "Release", "-v", "quiet", "--nologo"],
            cwd=repo_root,
            capture_output=True,
            text=True,
            check=False,
        )
        if build_proc.returncode != 0 or not extractor_dll.is_file():
            details = (build_proc.stderr or build_proc.stdout).strip()
            raise RuntimeError(f"Failed to build GFramework.Tools.ApiDocExtractor:\n{details}")

    run_proc = subprocess.run(
        ["dotnet", str(extractor_dll), *[str(p) for p in dll_paths]],
        cwd=repo_root,
        capture_output=True,
        text=True,
        check=False,
    )
    if run_proc.returncode != 0:
        details = (run_proc.stderr or run_proc.stdout).strip()
        raise RuntimeError(f"GFramework.Tools.ApiDocExtractor failed (exit {run_proc.returncode}):\n{details}")

    payload = json.loads(run_proc.stdout)
    if not isinstance(payload, dict) or not isinstance(payload.get("assemblies"), list):
        raise RuntimeError("GFramework.Tools.ApiDocExtractor JSON output missing 'assemblies' array.")
    return payload


def select_projects_from_impact(
    projects: tuple[str, ...],
    impact_file: Path,
) -> list[str]:
    """Filter target Godot projects using a ci_impact.py JSON plan when non-full."""
    plan = json.loads(impact_file.read_text(encoding="utf-8"))
    if not isinstance(plan, dict):
        raise ValueError(f"Impact file {impact_file} must contain a JSON object.")
    if plan.get("full"):
        return list(projects)

    affected_csproj: set[str] = set()
    for key in ("build_projects", "pack_projects"):
        for item in plan.get(key) or []:
            affected_csproj.add(str(item).strip().replace("\\", "/"))

    selected: list[str] = []
    for project in projects:
        csproj_rel = f"{project}/{project}.csproj"
        if csproj_rel in affected_csproj:
            selected.append(project)
    return selected


def resolve_project_artifacts(repo_root: Path, project: str) -> tuple[Path, Path]:
    """Locate Release .dll and .xml artifacts for a Godot project."""
    release_dir = repo_root / project / "bin" / "Release" / "net10.0"
    dll_path = release_dir / f"{project}.dll"
    xml_path = release_dir / f"{project}.xml"
    return dll_path, xml_path


def parse_args(argv: list[str] | None = None) -> argparse.Namespace:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--root",
        type=Path,
        default=REPO_ROOT,
        help="Repository root containing Godot module projects (default: repo root).",
    )
    parser.add_argument(
        "--projects",
        nargs="+",
        default=list(DEFAULT_GODOT_PROJECTS),
        help="Godot project names to validate (default: GFramework.Godot, GFramework.Godot.Acceptance, GFramework.Godot.Vfx).",
    )
    parser.add_argument(
        "--impact-file",
        type=Path,
        default=None,
        help="Optional ci_impact.py JSON plan to scope validation to affected Godot projects.",
    )
    parser.add_argument(
        "--metadata-json",
        type=Path,
        default=None,
        help="Optional pre-extracted ApiDocExtractor JSON file (for testing or offline runs).",
    )
    return parser.parse_args(argv)


def main(argv: list[str] | None = None) -> int:
    args = parse_args(argv)
    root = args.root.resolve()
    projects = tuple(args.projects)

    if args.impact_file is not None:
        try:
            selected = select_projects_from_impact(projects, args.impact_file.resolve())
        except (OSError, ValueError, json.JSONDecodeError) as exc:
            print(f"Error reading impact file: {exc}", file=sys.stderr)
            return 1
        if not selected:
            print("No affected Godot modules in CI impact plan; skipping authored XML doc validation.")
            return 0
    else:
        selected = list(projects)

    dll_paths: list[Path] = []
    xml_by_project: dict[str, Path] = {}
    missing_artifacts: list[str] = []

    for project in selected:
        dll_path, xml_path = resolve_project_artifacts(root, project)
        if not xml_path.is_file():
            missing_artifacts.append(str(xml_path.relative_to(root)))
        if args.metadata_json is None and not dll_path.is_file():
            missing_artifacts.append(str(dll_path.relative_to(root)))
        dll_paths.append(dll_path)
        xml_by_project[project] = xml_path

    if missing_artifacts:
        print(
            "Error: Missing compiled Release artifacts for authored XML doc validation:\n"
            + "\n".join(f"  - {item}" for item in missing_artifacts)
            + "\nRun `dotnet build GFramework.sln -c Release` first.",
            file=sys.stderr,
        )
        return 1

    try:
        if args.metadata_json is not None:
            payload = json.loads(args.metadata_json.resolve().read_text(encoding="utf-8"))
        else:
            payload = extract_metadata(root, dll_paths)
    except (OSError, RuntimeError, json.JSONDecodeError) as exc:
        print(f"Error: {exc}", file=sys.stderr)
        return 1

    assemblies_by_name = {
        str(item.get("assemblyName") or ""): item
        for item in payload.get("assemblies", [])
        if isinstance(item, dict)
    }

    violations: list[UndocumentedSymbol] = []
    for project in selected:
        assembly_meta = assemblies_by_name.get(project)
        if assembly_meta is None:
            print(f"Error: Extracted metadata missing assembly '{project}'.", file=sys.stderr)
            return 1
        documented_ids = load_documented_ids(xml_by_project[project])
        violations.extend(audit_assembly(assembly_meta, documented_ids))

    if violations:
        print(
            f"Authored XML documentation validation failed: {len(violations)} undocumented public/protected API(s):",
            file=sys.stderr,
        )
        for item in violations:
            print(f"  - [{item.assembly}] ({item.kind}) {item.doc_id} :: {item.signature}", file=sys.stderr)
        return 1

    print(
        f"Authored XML documentation validation passed for {len(selected)} Godot module(s): "
        + ", ".join(selected)
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
