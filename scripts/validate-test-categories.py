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

# Match comments and every C# string/char literal form so code scanning never inspects string contents.
CS_TOKEN_RE = re.compile(
    r'\$*(?P<rawq>"{3,})[\s\S]*?(?P=rawq)'
    r'|(?:\$@|@\$|@)"(?:""|[^"])*"'
    r'|\$?"(?:\\.|[^"\\])*"'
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

PLAIN_STRING_LITERAL_RE = re.compile(r'^"([^"\\]+)"$')

TEST_MARKER_RE = re.compile(
    r"\[\s*(?:global::)?(?:NUnit\.Framework\.)?"
    r"(?:TestFixture|Test|TestCase|TestCaseSource|Theory)(?:Attribute)?\b"
)

NAMESPACE_DECL_RE = re.compile(
    r"\bnamespace\s+(?P<name>[A-Za-z_][A-Za-z0-9_.]*)\s*(?P<term>[;{])"
)

# Match attribute blocks directly preceding a class declaration.
CLASS_DECL_RE = re.compile(
    r"(?P<attrs>(?:\s*\[[^\]]+\])*\s*)"
    r"(?P<mods>(?:(?:public|internal|private|protected|sealed|abstract|static|partial|new|unsafe)\s+)*)"
    r"class\s+(?P<name>[A-Za-z_][A-Za-z0-9_]*)\b"
)


def mask_comments_and_literals(text: str) -> tuple[str, dict[str, str]]:
    """Strip comments and replace every string/char literal with an indexed placeholder."""
    literals: dict[str, str] = {}
    counter = 0

    def replace(match: re.Match[str]) -> str:
        nonlocal counter
        token = match.group(0)
        if token.startswith("//"):
            return ""
        if token.startswith("/*"):
            return "\n" * token.count("\n")
        placeholder = f"__STR_{counter}__"
        counter += 1
        literals[placeholder] = token
        return placeholder + ("\n" * token.count("\n"))

    masked = CS_TOKEN_RE.sub(replace, text)
    return masked, literals


def parse_category_literal(raw_arg: str, literals: dict[str, str]) -> str | None:
    token = literals.get(raw_arg.strip())
    if token is None:
        return None
    match = PLAIN_STRING_LITERAL_RE.match(token)
    return match.group(1) if match else None


def find_balanced_brace_span(text: str, start: int) -> tuple[int, int] | None:
    """Return the (open_brace, close_brace) index span starting at or after start on masked text."""
    i = start
    length = len(text)
    while i < length and text[i] not in "{;":
        i += 1
    if i >= length or text[i] != "{":
        return None
    open_brace = i
    depth = 0
    while i < length:
        ch = text[i]
        if ch == "{":
            depth += 1
        elif ch == "}":
            depth -= 1
            if depth == 0:
                return open_brace, i
        i += 1
    return None


def collect_namespace_spans(masked: str) -> list[tuple[int, int, str]]:
    """Collect (start, end, namespace_name) spans for both file-scoped and block-scoped namespaces."""
    spans: list[tuple[int, int, str]] = []
    for match in NAMESPACE_DECL_RE.finditer(masked):
        name = match.group("name")
        if match.group("term") == ";":
            spans.append((match.end(), len(masked), name))
        else:
            brace_span = find_balanced_brace_span(masked, match.end() - 1)
            if brace_span is not None:
                spans.append((brace_span[0], brace_span[1], name))
    return spans


def resolve_namespace(pos: int, namespace_spans: list[tuple[int, int, str]]) -> str:
    parts = [name for start, end, name in namespace_spans if start <= pos <= end]
    return ".".join(parts)


def format_type_key(type_key: tuple[str, tuple[str, ...], str]) -> str:
    namespace_name, enclosing, class_name = type_key
    parts = [p for p in (namespace_name, *enclosing, class_name) if p]
    return ".".join(parts)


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
        # Key by (namespace, enclosing_types, class_name) so unrelated fixtures in different
        # namespaces never share categories while partial declarations of the same type merge.
        class_categories: dict[tuple[str, tuple[str, ...], str], set[str]] = defaultdict(set)
        test_classes: dict[tuple[str, tuple[str, ...], str], list[str]] = defaultdict(list)

        for cs_file in cs_files:
            rel_file = cs_file.relative_to(repo_root).as_posix()
            masked, literals = mask_comments_and_literals(cs_file.read_text(encoding="utf-8-sig"))

            for match in ASSEMBLY_CATEGORY_RE.finditer(masked):
                raw_arg = match.group(1).strip()
                cat = parse_category_literal(raw_arg, literals)
                if cat is None or cat not in ALLOWED_CATEGORIES:
                    display_arg = literals.get(raw_arg, raw_arg)
                    errors.append(
                        f"{rel_file}: invalid assembly-level Category({display_arg}); "
                        f"expected one of {sorted(ALLOWED_CATEGORIES)}"
                    )
                else:
                    assembly_categories.add(cat)

            for match in ANY_CATEGORY_RE.finditer(masked):
                start = match.start()
                bracket_open = masked.rfind("[", 0, start)
                bracket_close = masked.rfind("]", 0, start)
                if bracket_open == -1 or bracket_close > bracket_open:
                    continue
                raw_arg = match.group(1).strip()
                cat = parse_category_literal(raw_arg, literals)
                if cat is None or cat not in ALLOWED_CATEGORIES:
                    display_arg = literals.get(raw_arg, raw_arg)
                    errors.append(
                        f"{rel_file}: invalid Category({display_arg}); "
                        f"expected one of {sorted(ALLOWED_CATEGORIES)}"
                    )

            namespace_spans = collect_namespace_spans(masked)
            class_matches = list(CLASS_DECL_RE.finditer(masked))
            if not class_matches:
                if TEST_MARKER_RE.search(masked):
                    errors.append(f"{rel_file}: contains NUnit test attributes without a discoverable test class")
                continue

            class_entries = []
            for match in class_matches:
                span = find_balanced_brace_span(masked, match.end())
                body_start, body_end = span if span is not None else (match.end(), match.end())
                class_entries.append((match, body_start, body_end))

            for index, (match, body_start, body_end) in enumerate(class_entries):
                attrs = match.group("attrs")
                name = match.group("name")
                ns = resolve_namespace(match.start(), namespace_spans)
                enclosing = tuple(
                    other_match.group("name")
                    for other_idx, (other_match, other_start, other_end) in enumerate(class_entries)
                    if other_idx != index and other_start < match.start() < other_end
                )
                type_key = (ns, enclosing, name)

                for cat_match in ANY_CATEGORY_RE.finditer(attrs):
                    cat = parse_category_literal(cat_match.group(1), literals)
                    if cat in ALLOWED_CATEGORIES:
                        class_categories[type_key].add(cat)

                own_parts = [attrs]
                cursor = body_start
                for other_idx, (other_match, _, other_end) in enumerate(class_entries):
                    if other_idx == index:
                        continue
                    other_start = other_match.start()
                    if body_start <= other_start and other_end <= body_end and other_start >= cursor:
                        own_parts.append(masked[cursor:other_start])
                        cursor = other_end + 1
                if cursor <= body_end:
                    own_parts.append(masked[cursor:body_end + 1])

                if TEST_MARKER_RE.search("".join(own_parts)):
                    test_classes[type_key].append(rel_file)

        if assembly_categories:
            continue

        for type_key, files in sorted(test_classes.items()):
            if not class_categories.get(type_key):
                joined = ", ".join(files)
                errors.append(
                    f"{project_rel}: test class '{format_type_key(type_key)}' ({joined}) is missing a canonical "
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
