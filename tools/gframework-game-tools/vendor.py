# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Legacy vendoring helper for copying a source snapshot into a game scripts directory.

Prefer installing the published wheel (`pip install gframework_game_tools-*.whl`) and using the
declarative `gft` CLI with `game_tools.toml`. This helper remains available for offline vendoring
compatibility.
"""
from __future__ import annotations

import argparse
import hashlib
from pathlib import Path

from gframework_game_tools import __version__


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("scripts", type=Path)
    parser.add_argument("--version", required=True, choices=[__version__])
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    if not (args.scripts / "dev.py").is_file():
        parser.error("Specify a game scripts directory containing dev.py")
    source = Path(__file__).resolve().parent / "gframework_game_tools"
    target = args.scripts.resolve() / source.name
    if target.is_symlink() or target == source:
        parser.error("Expected an independent local destination")
    contents = {p.name: p.read_text(encoding="utf-8") for p in sorted(source.glob("*.py"))}
    license_file = Path(__file__).resolve().parent / "LICENSE"
    if license_file.is_file():
        contents["LICENSE"] = license_file.read_text(encoding="utf-8")
    contents = dict(sorted(contents.items()))
    contents["SHA256SUMS"] = "".join(
        f"{hashlib.sha256(text.encode()).hexdigest()}  {name}\n" for name, text in contents.items())
    extra = sorted(path.name for path in target.glob("*.py") if path.name not in contents)
    if extra:
        parser.error("Unexpected modules in the destination: " + ", ".join(extra))
    for name in contents:
        dest = target / name
        if dest.is_symlink():
            parser.error(f"Refusing a symlink: {dest}")
    for name, text in contents.items():
        dest = target / name
        if args.check:
            if not dest.is_file() or dest.read_bytes() != text.encode("utf-8"):
                parser.error(f"Out of date: {dest}")
        else:
            target.mkdir(exist_ok=True)
            dest.write_text(text, encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
