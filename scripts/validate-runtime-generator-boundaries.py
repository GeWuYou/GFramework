#!/usr/bin/env python3
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

from __future__ import annotations

import argparse
import re
import sys
import zipfile
import xml.etree.ElementTree as ET
from dataclasses import dataclass
from pathlib import Path


REPO_ROOT = Path(__file__).resolve().parent.parent

RUNTIME_PROJECTS = (
    "GFramework",
    "GFramework.Core",
    "GFramework.Core.Abstractions",
    "GFramework.Cqrs",
    "GFramework.Cqrs.Abstractions",
    "GFramework.Game",
    "GFramework.Game.Modding",
    "GFramework.Game.Harmony",
    "GFramework.Game.Yaml",
    "GFramework.Game.Abstractions",
    "GFramework.Gameplay.Common",
    "GFramework.Gameplay.Grid",
    "GFramework.Gameplay.Stats",
    "GFramework.Gameplay.Timing",
    "GFramework.Godot",
    "GFramework.Godot.Acceptance",
    "GFramework.Godot.Yaml",
    "GFramework.Ecs.Arch",
    "GFramework.Ecs.Arch.Abstractions",
    "GFramework.Networking",
    "GFramework.Networking.Abstractions",
    "GFramework.Networking.Steam",
    "GFramework.Godot.Networking",
    "GFramework.Godot.Testing",
    "GFramework.Godot.Vfx",
    "GFramework.Testing",
)

# Consumer-facing meta-packages intentionally aggregate runtime modules together with
# compile-time generators/analyzers for final consumer projects. They are excluded from
# RUNTIME_PROJECTS and separately verified to ship no compiled C# build output.
CONSUMER_META_BUNDLES = (
    "GFramework.Godot.All",
)

FORBIDDEN_ATTRIBUTE_NAMES = (
    "GenerateEnumExtensions",
    "Priority",
    "GenerateSettingsData",
    "GetNode",
    "BindNodeSignal",
    "AutoScene",
    "AutoRegisterExportedCollections",
)

FORBIDDEN_PROJECT_REFERENCE_PREFIX = "GFramework."
FORBIDDEN_PACKAGE_REFERENCE_PREFIX = "GeWuYou.GFramework."
FORBIDDEN_BUILD_TIME_MARKERS = ("SourceGenerators", "GFramework.Analyzers")
FORBIDDEN_BUILD_TIME_MARKERS_FOLDED = tuple(marker.casefold() for marker in FORBIDDEN_BUILD_TIME_MARKERS)
IN_REPO_META_PACKAGE_ID = "GeWuYou.GFramework"
SOLUTION_PROJECT_PATTERN = re.compile(r'^Project\([^\n]+?= "[^"]+", "([^"]+\.csproj)"', re.MULTILINE)
PACKAGE_NAMESPACE = "http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd"
PACKAGE_NAMESPACE_2012 = "http://schemas.microsoft.com/packaging/2012/06/nuspec.xsd"


@dataclass(frozen=True)
class Violation:
    location: str
    message: str


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="Validate that runtime and abstractions modules do not depend on source-generator packages or attributes."
    )
    parser.add_argument(
        "--package-dir",
        type=Path,
        help="Optional package directory. When supplied, validate packed runtime nuspec dependencies as well.",
    )
    return parser.parse_args()


def get_project_file(project_name: str) -> Path:
    if project_name == "GFramework":
        return REPO_ROOT / "GFramework.csproj"

    return REPO_ROOT / project_name / f"{project_name}.csproj"


def get_source_root(project_name: str) -> Path | None:
    if project_name == "GFramework":
        return None

    return REPO_ROOT / project_name


def get_local_name(tag: str) -> str:
    return tag.split("}", 1)[-1]


def get_xml_text(element: ET.Element) -> str:
    return (element.text or "").strip()


def get_runtime_package_ids() -> set[str]:
    package_ids: set[str] = set()
    for project_name in RUNTIME_PROJECTS:
        project_file = get_project_file(project_name)
        tree = ET.parse(project_file)
        root = tree.getroot()
        package_id = None
        assembly_name = None

        for element in root.iter():
            local_name = get_local_name(element.tag)
            if local_name == "PackageId" and not package_id:
                package_id = get_xml_text(element)
            elif local_name == "AssemblyName" and not assembly_name:
                assembly_name = get_xml_text(element)

        resolved_assembly_name = assembly_name or project_name
        resolved_package_id = (
            package_id.replace("$(AssemblyName)", resolved_assembly_name).replace("$(MSBuildProjectName)", project_name)
            if package_id
            else f"GeWuYou.{resolved_assembly_name}"
        )
        package_ids.add(resolved_package_id)

    return package_ids


def validate_project_references() -> list[Violation]:
    violations: list[Violation] = []

    for project_name in RUNTIME_PROJECTS:
        project_file = get_project_file(project_name)
        tree = ET.parse(project_file)

        for element in tree.getroot().iter():
            local_name = get_local_name(element.tag)
            if local_name not in {"ProjectReference", "PackageReference"}:
                continue

            include = element.attrib.get("Include", "").strip()
            include_folded = include.casefold()
            if local_name == "ProjectReference":
                if FORBIDDEN_PROJECT_REFERENCE_PREFIX.casefold() not in include_folded or not any(
                    marker in include_folded for marker in FORBIDDEN_BUILD_TIME_MARKERS_FOLDED
                ):
                    continue
            else:
                if not include_folded.startswith(FORBIDDEN_PACKAGE_REFERENCE_PREFIX.casefold()) or not any(
                    marker in include_folded for marker in FORBIDDEN_BUILD_TIME_MARKERS_FOLDED
                ):
                    continue

            violations.append(
                Violation(
                    location=str(project_file.relative_to(REPO_ROOT)),
                    message=f"forbidden {local_name} -> {include}",
                )
            )

    return violations


def compile_attribute_patterns() -> dict[str, re.Pattern[str]]:
    patterns: dict[str, re.Pattern[str]] = {}
    for attribute_name in FORBIDDEN_ATTRIBUTE_NAMES:
        escaped_attribute_name = re.escape(attribute_name)
        patterns[attribute_name] = re.compile(
            # A C# collection expression may spread provider.GetServices; no attribute list can start with .. .
            rf"\[(?!\s*\.\.)[^\]]*(?:(?<=\[)|(?<=[\s,(]))(?:global::)?(?:[A-Za-z_][A-Za-z0-9_]*\.)*{escaped_attribute_name}(?:Attribute)?(?=\s*(?:\(|,|\]))[^\]]*\]",
            re.MULTILINE,
        )

    return patterns


def line_number_for_offset(text: str, offset: int) -> int:
    return text.count("\n", 0, offset) + 1


def is_comment_attribute_match(text: str, offset: int) -> bool:
    line_start = text.rfind("\n", 0, offset) + 1
    line_prefix = text[line_start:offset].lstrip()
    return line_prefix.startswith("///") or line_prefix.startswith("//") or line_prefix.startswith("/*") or line_prefix.startswith("*")


CSHARP_NON_CODE_PATTERN = re.compile(
    r'''
    //[^\n]*                                         # single-line comment
    | /\*[\s\S]*?\*/                                 # block comment
    | \$*"""[\s\S]*?"""                              # raw string literal (3 quotes)
    | (?:@\$|\$@|@)"(?:""|[^"])*"                    # verbatim or verbatim-interpolated string
    | \$?"(?:\\.|[^"\\\n])*"                         # regular or interpolated string
    ''',
    re.VERBOSE,
)


def mask_comments_and_strings(text: str) -> str:
    """Replace C# comments and string literals with spaces while preserving line breaks."""
    return CSHARP_NON_CODE_PATTERN.sub(
        lambda match: "".join("\n" if ch == "\n" else " " for ch in match.group(0)),
        text,
    )


def validate_source_attributes() -> list[Violation]:
    violations: list[Violation] = []
    patterns = compile_attribute_patterns()

    for project_name in RUNTIME_PROJECTS:
        source_root = get_source_root(project_name)
        if source_root is None or not source_root.is_dir():
            continue

        for file_path in source_root.rglob("*.cs"):
            if any(part in {"bin", "obj"} for part in file_path.parts):
                continue

            text = file_path.read_text(encoding="utf-8-sig")
            masked_text = mask_comments_and_strings(text)
            for attribute_name, pattern in patterns.items():
                for match in pattern.finditer(masked_text):
                    if is_comment_attribute_match(text, match.start()):
                        continue

                    line_number = line_number_for_offset(text, match.start())
                    relative_path = file_path.relative_to(REPO_ROOT)
                    violations.append(
                        Violation(
                            location=f"{relative_path}:{line_number}",
                            message=f"forbidden source-generator attribute [{attribute_name}] in runtime module",
                        )
                    )

    return violations


def iter_dependency_ids(nuspec_root: ET.Element) -> list[str]:
    dependency_ids: list[str] = []
    for namespace in (PACKAGE_NAMESPACE, PACKAGE_NAMESPACE_2012):
        dependency_ids.extend(
            element.attrib["id"]
            for element in nuspec_root.findall(f".//{{{namespace}}}dependency")
            if "id" in element.attrib
        )

    if dependency_ids:
        return dependency_ids

    dependency_ids.extend(
        element.attrib["id"]
        for element in nuspec_root.findall(".//dependency")
        if "id" in element.attrib
    )
    return dependency_ids


def validate_packed_dependencies(package_dir: Path) -> list[Violation]:
    violations: list[Violation] = []
    runtime_package_ids = get_runtime_package_ids()

    for package_path in sorted(package_dir.glob("*.nupkg")):
        with zipfile.ZipFile(package_path) as archive:
            nuspec_entries = [name for name in archive.namelist() if name.endswith(".nuspec")]
            if not nuspec_entries:
                violations.append(
                    Violation(
                        location=str(package_path.relative_to(REPO_ROOT if package_path.is_relative_to(REPO_ROOT) else package_dir.parent)),
                        message="missing nuspec entry",
                    )
                )
                continue

            nuspec_root = ET.fromstring(archive.read(nuspec_entries[0]))

        package_id_element = nuspec_root.find(f".//{{{PACKAGE_NAMESPACE}}}id")
        if package_id_element is None:
            package_id_element = nuspec_root.find(f".//{{{PACKAGE_NAMESPACE_2012}}}id")
        if package_id_element is None:
            package_id_element = nuspec_root.find(".//id")

        package_id = get_xml_text(package_id_element) if package_id_element is not None else package_path.stem
        if package_id not in runtime_package_ids:
            continue

        dependency_ids = iter_dependency_ids(nuspec_root)
        for dependency_id in dependency_ids:
            dependency_folded = dependency_id.casefold()
            if not dependency_folded.startswith(FORBIDDEN_PACKAGE_REFERENCE_PREFIX.casefold()) and not dependency_folded.startswith(
                FORBIDDEN_PROJECT_REFERENCE_PREFIX.casefold()
            ):
                continue

            if not any(marker in dependency_folded for marker in FORBIDDEN_BUILD_TIME_MARKERS_FOLDED):
                continue

            violations.append(
                Violation(
                    location=str(package_path),
                    message=f"runtime package {package_id} depends on forbidden package {dependency_id}",
                )
            )

    return violations


def is_in_repo_package_id(package_id: str) -> bool:
    """Return True for the root GeWuYou.GFramework meta-package or any GeWuYou.GFramework.* module package (case-insensitive per NuGet rules)."""
    normalized = package_id.casefold()
    return normalized == IN_REPO_META_PACKAGE_ID.casefold() or normalized.startswith(
        FORBIDDEN_PACKAGE_REFERENCE_PREFIX.casefold()
    )


def has_condition(element: ET.Element, parent_map: dict[ET.Element, ET.Element]) -> bool:
    """Walk element and its XML ancestors (such as an enclosing ItemGroup) to detect a non-empty MSBuild Condition."""
    current: ET.Element | None = element
    while current is not None:
        if (current.attrib.get("Condition") or "").strip():
            return True
        current = parent_map.get(current)
    return False


def validate_solution_self_package_references(repo_root: Path = REPO_ROOT) -> list[Violation]:
    """Scan every project in GFramework.sln to block stale NuGet self-references during solution builds.

    Key decisions and edge cases:
    - Any PackageReference to GeWuYou.GFramework.*.SourceGenerators is unconditionally rejected (even when guarded
      by an MSBuild Condition): loading a published generator package in a solution project can load an older
      GFramework.SourceGenerators.Common.dll into the shared VBCSCompiler daemon and poison subsequent in-tree
      generator compilations with CS8784 / TypeLoadException.
    - Non-generator GeWuYou.GFramework* PackageReferences are permitted only when guarded by a non-empty Condition
      on the PackageReference or an enclosing element (e.g. Samples/TurnBasedStats opting into StatsPackageVersion
      to smoke-test a locally packed runtime .nupkg while default builds still use in-tree ProjectReferences).
    - Missing GFramework.sln, empty project lists, or missing .csproj entries fail closed with violations so a
      drifted solution layout cannot silently bypass this check.
    """
    violations: list[Violation] = []
    solution_file = repo_root / "GFramework.sln"
    if not solution_file.is_file():
        return [Violation(location="GFramework.sln", message="solution file not found")]

    solution_text = solution_file.read_text(encoding="utf-8-sig")
    project_paths = SOLUTION_PROJECT_PATTERN.findall(solution_text)
    if not project_paths:
        return [Violation(location="GFramework.sln", message="solution declares no .csproj projects")]

    for raw_project_path in project_paths:
        normalized_path = raw_project_path.replace("\\", "/")
        project_file = repo_root / normalized_path
        if not project_file.is_file():
            violations.append(
                Violation(
                    location=normalized_path,
                    message="solution project file not found",
                )
            )
            continue

        tree = ET.parse(project_file)
        root = tree.getroot()
        parent_map = {child: parent for parent in root.iter() for child in parent}

        for element in root.iter():
            if get_local_name(element.tag) != "PackageReference":
                continue

            include = element.attrib.get("Include", "").strip()
            if not is_in_repo_package_id(include):
                continue

            if any(marker in include.casefold() for marker in FORBIDDEN_BUILD_TIME_MARKERS_FOLDED):
                violations.append(
                    Violation(
                        location=normalized_path,
                        message=(
                            f"forbidden solution PackageReference -> {include}; "
                            'reference in-tree source generator/analyzer projects via ProjectReference (OutputItemType="Analyzer") '
                            "to avoid VBCSCompiler assembly collisions"
                        ),
                    )
                )
                continue

            if not has_condition(element, parent_map):
                violations.append(
                    Violation(
                        location=normalized_path,
                        message=(
                            f"forbidden unconditional solution PackageReference -> {include}; "
                            "use in-tree ProjectReference by default and guard opt-in local package verification with a Condition"
                        ),
                    )
                )

    return violations


def validate_consumer_meta_bundles() -> list[Violation]:
    """Ensure consumer meta-bundles ship no C# source files or build output while aggregating build-time tools."""
    violations: list[Violation] = []

    for project_name in CONSUMER_META_BUNDLES:
        project_file = get_project_file(project_name)
        if not project_file.is_file():
            violations.append(
                Violation(
                    location=str(project_file.relative_to(REPO_ROOT)),
                    message="consumer meta-bundle project file not found",
                )
            )
            continue

        tree = ET.parse(project_file)
        include_build_output = None
        for element in tree.getroot().iter():
            if get_local_name(element.tag) == "IncludeBuildOutput":
                include_build_output = get_xml_text(element).casefold()
                break

        if include_build_output != "false":
            violations.append(
                Violation(
                    location=str(project_file.relative_to(REPO_ROOT)),
                    message="consumer meta-bundle must set <IncludeBuildOutput>false</IncludeBuildOutput>",
                )
            )

        source_root = get_source_root(project_name)
        if source_root is not None and source_root.is_dir():
            for cs_file in sorted(source_root.rglob("*.cs")):
                if any(part in {"bin", "obj"} for part in cs_file.parts):
                    continue
                violations.append(
                    Violation(
                        location=str(cs_file.relative_to(REPO_ROOT)),
                        message="consumer meta-bundle must not contain C# source files",
                    )
                )

    return violations


def print_violations(violations: list[Violation]) -> None:
    for violation in violations:
        print(f"- {violation.location}: {violation.message}")


def main() -> int:
    args = parse_args()

    violations: list[Violation] = []
    violations.extend(validate_project_references())
    violations.extend(validate_source_attributes())
    violations.extend(validate_consumer_meta_bundles())
    violations.extend(validate_solution_self_package_references())

    if args.package_dir is not None:
        package_dir = args.package_dir if args.package_dir.is_absolute() else REPO_ROOT / args.package_dir
        if not package_dir.is_dir():
            print(f"Package directory does not exist: {package_dir}", file=sys.stderr)
            return 2

        violations.extend(validate_packed_dependencies(package_dir))

    if violations:
        print("Runtime/source-generator boundary validation failed.")
        print_violations(violations)
        return 1

    print("Runtime/source-generator boundary validation passed.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
