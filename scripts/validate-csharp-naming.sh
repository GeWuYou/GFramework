#!/usr/bin/env bash
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

set -euo pipefail

if ! command -v git >/dev/null 2>&1; then
    echo "git is required to enumerate tracked C# files." >&2
    exit 2
fi

if ! command -v python3 >/dev/null 2>&1; then
    echo "python3 is required to validate C# naming conventions." >&2
    exit 2
fi

repo_root="$(git rev-parse --show-toplevel)"
cd "$repo_root"

python3 - <<'PY'
import fnmatch
import os
import re
import subprocess
import sys

ALPHA_NUM_RE = re.compile(r"^[A-Za-z][A-Za-z0-9]*$")
UPPER_START_RE = re.compile(r"^[A-Z]")
ALL_UPPER_RE = re.compile(r"^[A-Z]+$")
PASCAL_CASE_RE = re.compile(
    r"^(?:[A-Z](?=[A-Z][a-z0-9])|[A-Z]{2}(?=$|[A-Z][a-z0-9])|[A-Z][a-z0-9]+)+$"
)
NAMESPACE_RE = re.compile(
    r"^[ \t\v\f]*namespace[ \t\v\f]+([A-Za-z][A-Za-z0-9_.]*)[ \t\v\f]*(?:[;{]|$)"
)


def is_excluded(path: str) -> bool:
    if path == "Godot/script_templates" or path.startswith("Godot/script_templates/"):
        return True
    if fnmatch.fnmatchcase(path, "GFramework.SourceGenerators.Tests/*/snapshots") or fnmatch.fnmatchcase(
        path, "GFramework.SourceGenerators.Tests/*/snapshots/*"
    ):
        return True
    return False


def validate_segment(segment: str) -> str | None:
    if not ALPHA_NUM_RE.match(segment):
        return "must start with a letter and contain only letters or digits"
    if not UPPER_START_RE.match(segment):
        return "must start with an uppercase letter"
    if ALL_UPPER_RE.match(segment):
        if len(segment) <= 2:
            return None
        return "acronyms longer than 2 letters must use PascalCase"
    if not PASCAL_CASE_RE.match(segment):
        return "must use PascalCase; only 2-letter acronyms may stay fully uppercase"
    return None


raw_tracked = subprocess.check_output(["git", "ls-files", "-z", "--", "*.cs"])
tracked = [os.fsdecode(entry) for entry in raw_tracked.split(b"\0") if entry]

files_checked = 0
namespace_violations: list[str] = []
directory_violations: list[str] = []
seen_directories: set[str] = set()
seen_directory_violations: set[str] = set()


def check_directory_path(relative_dir: str) -> None:
    for raw_segment in relative_dir.split("/"):
        for segment in raw_segment.split("."):
            reason = validate_segment(segment)
            if reason is not None:
                key = f"{relative_dir}|{segment}|{reason}"
                if key not in seen_directory_violations:
                    seen_directory_violations.add(key)
                    directory_violations.append(f'- {relative_dir} -> "{segment}": {reason}')
                return


for relative_file in tracked:
    if not relative_file or is_excluded(relative_file):
        continue

    files_checked += 1
    with open(relative_file, "r", encoding="utf-8", errors="replace") as fh:
        for line_number, raw_line in enumerate(fh, start=1):
            if line_number == 1 and raw_line.startswith("\ufeff"):
                raw_line = raw_line[1:]
            line = raw_line.rstrip("\r\n")
            match = NAMESPACE_RE.match(line)
            if not match:
                continue
            namespace = match.group(1)
            errors: list[str] = []
            for segment in namespace.split("."):
                reason = validate_segment(segment)
                if reason is not None:
                    errors.append(f"  * {segment}: {reason}")
            if errors:
                namespace_violations.append(f"- {relative_file}:{line_number} -> {namespace}")
                namespace_violations.extend(errors)

    current_dir = os.path.dirname(relative_file)
    while current_dir and current_dir != ".":
        if current_dir not in seen_directories:
            seen_directories.add(current_dir)
            check_directory_path(current_dir)
        parent = os.path.dirname(current_dir)
        if parent == current_dir:
            break
        current_dir = parent

if namespace_violations or directory_violations:
    print("C# naming validation failed.")
    if namespace_violations:
        print()
        print("Namespace violations:")
        for line in namespace_violations:
            print(line)
    if directory_violations:
        print()
        print("Directory violations:")
        for line in directory_violations:
            print(line)
    sys.exit(1)

print(f"C# naming validation passed for {files_checked} tracked C# files.")
PY
