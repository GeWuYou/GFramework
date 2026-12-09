#!/usr/bin/env python3
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Validate that every NUnit test fixture declares a canonical test layer category."""
from __future__ import annotations

import argparse
from collections import defaultdict
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

REPO_ROOT = Path(__file__).resolve().parent.parent
ALLOWED_CATEGORIES = frozenset({
    "Unit",
    "Integration",
    "Contract",
    "Generator",
    "PerformanceContract",
    "NativeHost",
})

# Preserve normal string literals while stripping comments and C# 11+ raw string literals
# so embedded code snippets inside """...""" cannot confuse attribute or class scanning.
CS_TOKEN_RE = re.compile(
    r'(?P<rawq>"{3,})[\s\S]*?(?P=rawq)'
    r'|@"(?:""|[^"])*"'
    r'|"(?:\\.|[^"\\])*"'
    r"|'(?:\\.|[^'\\])*'"
    r"|//[^\n]*"
    r"|/\*[\s\S]*?\*/"
)

ASSEMBLY_CATEGORY_RE = re.compile(
    r"\[\s*assembly\s*:\s*(?:global::)?(?:NUnit\.Framework\.)?Category(?:Attribute)?\s*\(\s*([^)]*?)\s*\)\s*\]"
)

ANY_CATEGORY_RE = re.compile(
    r"(?:global::)?(?:NUnit\.Framework\.)?Category(?:Attribute)?\s*\(\s*([^)]*?)\s*\)"
)

STRING_LITERAL_RE = re.compile(r'^"([^"\\]+)"$')

TEST_MARKER_RE = re.compile(
    r"\[\s*(?:global::)?(?:NUnit\.Framework\.)?"
    r"(?:TestFixture|Test|TestCase|TestCaseSource|Theory)(?:Attribute)?\b"
)

# Match attribute blocks directly preceding a class declaration.
CLASS_DECL_RE = re.compile(
    r"(?P<attrs>(?:\s*\[[^\]]+\])*\s*)"
    r"(?P<mods>(?:(?:public|internal|private|protected|sealed|abstract|static|partial|new|unsafe)\s+)*)"
    r"class\s+(?P<name>[A-Za-z_][A-Za-z0-9_]*)\b"
)


def strip_comments(text: str) -> str:
    def replace(match: re.Match[str]) -> str:
        if match.group("rawq") is not None:
            return '""' + ("\n" * match.group(0).count("\n"))
        token = match.group(0)
        if token.startswith("//"):
            return ""
        if token.startswith("/*"):
            return "\n" * token.count("\n")
        return token

    return CS_TOKEN_RE.sub(replace, text)


def parse_category_literal(raw_arg: str) -> str | None:
    match = STRING_LITERAL_RE.match(raw_arg.strip())
    return match.group(1) if match else None


def discover_test_projects(repo_root: Path) -> list[Path]:
    sln_path = repo_root / "GFramework.sln"
    if not sln_path.is_file():
        raise ValueError(f"Solution file not found: {sln_path}")
    sln_text = sln_path.read_text(encoding="utf-8-sig")
    members = re.findall(r'^Project\([^\n]+?= "[^"]+", "([^"]+\.csproj)"', sln_text, re.M)
    test_projects: list[Path] = []
    for member in members:
        csproj = repo_root / member.replace("\\", "/")
        if not csproj.is_file():
            continue
        tree = ET.fromstring(csproj.read_text(encoding="utf-8-sig"))
        if any(
            elem.tag.split("}")[-1] == "IsTestProject"
            and (elem.text or "").strip().lower() == "true"
            for elem in tree.iter()
        ):
            test_projects.append(csproj)
    return sorted(test_projects)


def iter_project_cs_files(project_dir: Path) -> list[Path]:
    files = []
    for path in sorted(project_dir.rglob("*.cs")):
        try:
            rel_parts = path.relative_to(project_dir).parts
        except ValueError:
            rel_parts = path.parts
        if "obj" in rel_parts or "bin" in rel_parts:
            continue
        files.append(path)
    return files


def find_class_body_span(text: str, start: int) -> tuple[int, int] | None:
    """Return the (open_brace, close_brace) index span for a class declaration body."""
    i = start
    length = len(text)
    while i < length and text[i] not in "{;":
        i += 1
    if i >= length or text[i] != "{":
        return None
    open_brace = i
    depth = 0
    in_string: str | None = None
    while i < length:
        ch = text[i]
        if in_string == "@\"":
            if ch == '"':
                if i + 1 < length and text[i + 1] == '"':
                    i += 2
                    continue
                in_string = None
        elif in_string in ('"', "'"):
            if ch == "\\":
                i += 2
                continue
            if ch == in_string:
                in_string = None
        else:
            if ch == "@" and i + 1 < length and text[i + 1] == '"':
                in_string = "@\""
                i += 2
                continue
            if ch in ('"', "'"):
                in_string = ch
            elif ch == "{":
                depth += 1
            elif ch == "}":
                depth -= 1
                if depth == 0:
                    return open_brace, i
        i += 1
    return None


def validate_repository(repo_root: Path = REPO_ROOT) -> list[str]:
    errors: list[str] = []
    test_projects = discover_test_projects(repo_root)
    if not test_projects:
        return ["No test projects with <IsTestProject>true</IsTestProject> discovered in GFramework.sln"]

    for csproj in test_projects:
        project_dir = csproj.parent
        project_rel = csproj.relative_to(repo_root).as_posix()
        cs_files = iter_project_cs_files(project_dir)

        assembly_categories: set[str] = set()
        # Track class categories across partial declarations within the same project.
        class_categories: dict[str, set[str]] = defaultdict(set)
        test_classes: dict[str, list[str]] = defaultdict(list)

        for cs_file in cs_files:
            rel_file = cs_file.relative_to(repo_root).as_posix()
            stripped = strip_comments(cs_file.read_text(encoding="utf-8-sig"))

            for match in ASSEMBLY_CATEGORY_RE.finditer(stripped):
                cat = parse_category_literal(match.group(1))
                if cat is None or cat not in ALLOWED_CATEGORIES:
                    errors.append(
                        f"{rel_file}: invalid assembly-level Category({match.group(1).strip()}); "
                        f"expected one of {sorted(ALLOWED_CATEGORIES)}"
                    )
                else:
                    assembly_categories.add(cat)

            for match in ANY_CATEGORY_RE.finditer(stripped):
                # Validate every attribute-style Category(...) inside square brackets.
                start = match.start()
                bracket_open = stripped.rfind("[", 0, start)
                bracket_close = stripped.rfind("]", 0, start)
                if bracket_open == -1 or bracket_close > bracket_open:
                    continue
                cat = parse_category_literal(match.group(1))
                if cat is None or cat not in ALLOWED_CATEGORIES:
                    errors.append(
                        f"{rel_file}: invalid Category({match.group(1).strip()}); "
                        f"expected one of {sorted(ALLOWED_CATEGORIES)}"
                    )

            file_has_tests = bool(TEST_MARKER_RE.search(stripped))
            if not file_has_tests:
                continue

            class_matches = list(CLASS_DECL_RE.finditer(stripped))
            if not class_matches:
                errors.append(f"{rel_file}: contains NUnit test attributes without a discoverable test class")
                continue

            # Resolve each class's balanced brace body so nested helper types before [Test] methods
            # are never mistaken for test classes.
            class_entries = []
            for match in class_matches:
                span = find_class_body_span(stripped, match.end())
                body_start, body_end = span if span is not None else (match.end(), match.end())
                class_entries.append((match, body_start, body_end))

            for index, (match, body_start, body_end) in enumerate(class_entries):
                attrs = match.group("attrs")
                name = match.group("name")

                for cat_match in ANY_CATEGORY_RE.finditer(attrs):
                    cat = parse_category_literal(cat_match.group(1))
                    if cat in ALLOWED_CATEGORIES:
                        class_categories[name].add(cat)

                # Inspect the class's attributes plus its body excluding nested class spans.
                own_parts = [attrs]
                cursor = body_start
                for other_idx, (other_match, _, other_end) in enumerate(class_entries):
                    if other_idx == index:
                        continue
                    other_start = other_match.start()
                    if body_start <= other_start and other_end <= body_end and other_start >= cursor:
                        own_parts.append(stripped[cursor:other_start])
                        cursor = other_end + 1
                if cursor <= body_end:
                    own_parts.append(stripped[cursor:body_end + 1])

                if TEST_MARKER_RE.search("".join(own_parts)):
                    test_classes[name].append(rel_file)

        if assembly_categories:
            continue

        for class_name, files in sorted(test_classes.items()):
            if not class_categories.get(class_name):
                joined = ", ".join(files)
                errors.append(
                    f"{project_rel}: test class '{class_name}' ({joined}) is missing a canonical "
                    f"[Category(\"...\")] attribute ({', '.join(sorted(ALLOWED_CATEGORIES))})"
                )

    return errors


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=REPO_ROOT)
    args = parser.parse_args()
    try:
        errors = validate_repository(args.root)
    except (OSError, ET.ParseError, ValueError) as error:
        print(f"Test category validation error: {error}", file=sys.stderr)
        return 1

    if errors:
        print("Test category validation failed:", file=sys.stderr)
        for item in errors:
            print(f"  - {item}", file=sys.stderr)
        return 1

    print("All NUnit test classes declare canonical test layer categories.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
