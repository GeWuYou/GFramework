# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Calculate Pre-1.0 / SemVer release and development snapshot versions from Git history."""
from __future__ import annotations

import argparse
from dataclasses import dataclass
import json
from pathlib import Path
import re
import subprocess
import sys


STABLE_TAG_RE = re.compile(r"^v(?P<major>0|[1-9][0-9]*)\.(?P<minor>0|[1-9][0-9]*)\.(?P<patch>0|[1-9][0-9]*)$")
SEMVER_RE = re.compile(r"^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$")
CONVENTIONAL_RE = re.compile(r"^(?P<type>[a-z]+)(?:\([^)]*\))?(?P<breaking>!)?:")
MERGE_PR_RE = re.compile(r"^Merge pull request ['\"](?P<title>.+?)['\"]")
RELEASE_TYPES = {"feat", "fix", "perf", "deps", "security", "revert", "refactor"}
MAX_PE_COMPONENT = 65535


@dataclass(frozen=True, order=True)
class Version:
    major: int
    minor: int
    patch: int

    @classmethod
    def parse(cls, value: str) -> "Version":
        match = SEMVER_RE.fullmatch(value.strip())
        if not match:
            raise ValueError(f"Invalid semantic version: {value!r}")
        return cls(*(int(part) for part in match.groups()))

    def text(self) -> str:
        return f"{self.major}.{self.minor}.{self.patch}"

    def bump(self, level: str) -> "Version":
        if level == "major":
            return Version(self.major + 1, 0, 0)
        if level == "minor":
            return Version(self.major, self.minor + 1, 0)
        return Version(self.major, self.minor, self.patch + 1)


def read_baseline(root: Path, fallback: str = "0.1.0") -> str:
    version_file = root / "VERSION"
    if version_file.is_file():
        value = version_file.read_text(encoding="utf-8").strip()
        Version.parse(value)
        return value
    Version.parse(fallback)
    return fallback


def stable_tag_regex(tag_prefix: str = "v") -> re.Pattern[str]:
    """Build a strict SemVer tag regex anchored to ``tag_prefix``."""
    return re.compile(
        rf"^{re.escape(tag_prefix)}(?P<major>0|[1-9][0-9]*)\.(?P<minor>0|[1-9][0-9]*)\.(?P<patch>0|[1-9][0-9]*)$"
    )


def stable_tags(tags: list[str], *, tag_prefix: str = "v") -> list[tuple[Version, str]]:
    tag_re = STABLE_TAG_RE if tag_prefix == "v" else stable_tag_regex(tag_prefix)
    values: list[tuple[Version, str]] = []
    for raw in tags:
        tag = raw.strip()
        match = tag_re.fullmatch(tag)
        if match:
            version = Version(*(int(match.group(part)) for part in ("major", "minor", "patch")))
            values.append((version, tag))
    return sorted(values)


def _extract_subject_candidate(subject: str) -> str:
    first = subject.strip()
    merge_match = MERGE_PR_RE.match(first)
    if merge_match:
        return merge_match.group("title").strip()
    return first


def release_level(commits: list[tuple[str, str]]) -> str | None:
    """Compute highest SemVer bump level from (subject, body) commit pairs."""
    level: str | None = None
    for subject, body in commits:
        combined = f"{subject}\n{body}"
        if "BREAKING CHANGE" in combined or "BREAKING-CHANGE" in combined:
            return "major"
        candidate_subject = _extract_subject_candidate(subject)
        match = CONVENTIONAL_RE.match(candidate_subject)
        if not match or match.group("type") not in RELEASE_TYPES:
            continue
        if match.group("breaking"):
            return "major"
        candidate = "minor" if match.group("type") == "feat" else "patch"
        if candidate == "minor" or level is None:
            level = candidate
    return level


def next_stable_version(
    tags: list[str],
    commits: list[tuple[str, str]],
    baseline: str,
    *,
    release_mode: str = "auto",
    tag_prefix: str = "v",
    pre_1_0: bool = True,
) -> dict[str, object]:
    """Compute the next stable SemVer tag, optionally enforcing Pre-1.0 0.x.x locking rules."""
    if release_mode not in {"auto", "promote_1_0_0"}:
        raise ValueError(f"Unsupported release mode: {release_mode!r}")

    floor = Version.parse(baseline)
    stable = stable_tags(tags, tag_prefix=tag_prefix)
    latest_tag = stable[-1][1] if stable else None

    if release_mode == "promote_1_0_0":
        current_major = stable[-1][0].major if stable else floor.major
        if current_major >= 1:
            raise ValueError("Repository is already at or above v1.0.0; use release_mode='auto'.")
        target = Version(1, 0, 0)
        return {
            "releasable": True,
            "version": target.text(),
            "tag": f"{tag_prefix}{target.text()}",
            "major": target.major,
            "minor": target.minor,
            "patch": target.patch,
            "channel": "stable",
            "release_level": "promote_1_0_0",
            "latest_tag": latest_tag,
            "prerelease": False,
        }

    if not stable:
        target = floor
        level = None
    else:
        base, _ = stable[-1]
        level = release_level(commits)
        if level is None:
            return {
                "releasable": False,
                "version": None,
                "tag": None,
                "major": None,
                "minor": None,
                "patch": None,
                "channel": "stable",
                "release_level": None,
                "latest_tag": latest_tag,
                "prerelease": False,
            }
        effective_bump = "minor" if (pre_1_0 and level == "major" and base.major == 0) else level
        target = base.bump(effective_bump)
        if pre_1_0 and base.major == 0 and floor.major == 0 and floor > target:
            target = floor

    return {
        "releasable": True,
        "version": target.text(),
        "tag": f"{tag_prefix}{target.text()}",
        "major": target.major,
        "minor": target.minor,
        "patch": target.patch,
        "channel": "stable",
        "release_level": level,
        "latest_tag": latest_tag,
        "prerelease": pre_1_0 and target.major == 0,
    }


def _git(root: Path, *args: str) -> str:
    return subprocess.check_output(["git", "-C", str(root), *args], text=True, encoding="utf-8").strip()


def _git_commits_since(root: Path, since_tag: str, revision: str) -> list[tuple[str, str]]:
    raw = subprocess.check_output(
        ["git", "-C", str(root), "log", "--format=%s%x1f%b%x1e", f"{since_tag}..{revision}"],
        text=True,
        encoding="utf-8",
        errors="replace",
    )
    commits: list[tuple[str, str]] = []
    for record in raw.split("\x1e"):
        if not record.strip():
            continue
        subject, _, body = record.partition("\x1f")
        commits.append((subject.strip(), body.strip()))
    return commits


def _validate_pe_components(version: Version, build_number: int) -> str:
    for value in (version.major, version.minor, version.patch, build_number):
        if not 0 <= value <= MAX_PE_COMPONENT:
            raise ValueError(f"Windows PE version component out of 0..{MAX_PE_COMPONENT} range: {value}")
    return f"{version.major}.{version.minor}.{version.patch}.{build_number}"


def calculate_release(
    root: Path,
    *,
    revision: str = "HEAD",
    release_mode: str = "auto",
    baseline: str | None = None,
    tag_prefix: str = "v",
    pre_1_0: bool = True,
) -> dict[str, object]:
    """Calculate the release SemVer identity for the exact target revision."""
    resolved_baseline = baseline if baseline is not None else read_baseline(root)
    full_sha = _git(root, "rev-parse", f"{revision}^{{commit}}")
    short_sha = _git(root, "rev-parse", "--short=7", full_sha)
    committed_at = _git(root, "show", "-s", "--format=%cI", full_sha)
    tags = [line for line in _git(root, "tag", "--merged", full_sha).splitlines() if line.strip()]
    tag_re = STABLE_TAG_RE if tag_prefix == "v" else stable_tag_regex(tag_prefix)
    pointing = [
        line.strip()
        for line in _git(root, "tag", "--points-at", full_sha).splitlines()
        if tag_re.fullmatch(line.strip())
    ]
    if len(pointing) > 1:
        raise ValueError(f"Source revision {short_sha} has ambiguous stable tags: {', '.join(pointing)}")
    if pointing and release_mode == "auto":
        tag = pointing[0]
        parsed = Version.parse(tag[len(tag_prefix):])
        return {
            "releasable": True,
            "version": parsed.text(),
            "tag": tag,
            "major": parsed.major,
            "minor": parsed.minor,
            "patch": parsed.patch,
            "pe_version": _validate_pe_components(parsed, 0),
            "informational_version": f"{parsed.text()}+{short_sha}",
            "channel": "stable",
            "release_level": None,
            "latest_tag": tag,
            "prerelease": pre_1_0 and parsed.major == 0,
            "existing_tag": True,
            "revision": full_sha,
            "short_sha": short_sha,
            "committed_at": committed_at,
        }

    stable = stable_tags(tags, tag_prefix=tag_prefix)
    commits = _git_commits_since(root, stable[-1][1], full_sha) if stable else []
    result = next_stable_version(
        tags, commits, resolved_baseline,
        release_mode=release_mode, tag_prefix=tag_prefix, pre_1_0=pre_1_0,
    )
    if not result.get("releasable", True):
        result.update({
            "pe_version": None,
            "informational_version": None,
            "existing_tag": False,
            "revision": full_sha,
            "short_sha": short_sha,
            "committed_at": committed_at,
        })
        return result

    parsed = Version.parse(str(result["version"]))
    result.update({
        "pe_version": _validate_pe_components(parsed, 0),
        "informational_version": f"{parsed.text()}+{short_sha}",
        "existing_tag": False,
        "revision": full_sha,
        "short_sha": short_sha,
        "committed_at": committed_at,
    })
    return result


def calculate_snapshot(
    root: Path,
    *,
    revision: str = "HEAD",
    baseline: str | None = None,
) -> dict[str, object]:
    """Calculate the deterministic early-development snapshot version for a commit."""
    release_info = calculate_release(root, revision=revision, release_mode="auto", baseline=baseline)
    full_sha = str(release_info["revision"])
    short_sha = str(release_info["short_sha"])
    build_number = int(_git(root, "rev-list", "--count", "--first-parent", full_sha))
    if not 1 <= build_number <= MAX_PE_COMPONENT:
        raise ValueError(f"First-parent build number {build_number} exceeds Windows PE limit {MAX_PE_COMPONENT}.")
    if release_info.get("releasable", True) and release_info.get("version"):
        parsed = Version.parse(str(release_info["version"]))
    else:
        latest = release_info.get("latest_tag")
        parsed = Version.parse(str(latest)[1:]).bump("patch") if isinstance(latest, str) and latest.startswith("v") else Version.parse(baseline or read_baseline(root))
    base_version = parsed.text()
    suffix = f"dev.{build_number}-{short_sha}"
    snapshot_version = f"{base_version}-{suffix}"
    return {
        "base_version": base_version,
        "snapshot_version": snapshot_version,
        "version_prefix": base_version,
        "version_suffix": suffix,
        "pe_version": _validate_pe_components(parsed, build_number),
        "informational_version": f"{base_version}-dev.{build_number}+{short_sha}",
        "major": parsed.major,
        "minor": parsed.minor,
        "patch": parsed.patch,
        "build_number": build_number,
        "revision": full_sha,
        "short_sha": short_sha,
        "committed_at": str(release_info["committed_at"]),
        "latest_tag": release_info["latest_tag"],
    }


def main(argv: list[str] | None = None, *, default_root: Path | None = None) -> int:
    resolved_default = default_root or Path.cwd()
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)
    snap = sub.add_parser("snapshot", help="calculate development snapshot version")
    snap.add_argument("--root", type=Path, default=resolved_default)
    snap.add_argument("--revision", default="HEAD")
    snap.add_argument("--baseline", default=None)
    snap.add_argument("--json", action="store_true")

    rel = sub.add_parser("release", help="calculate next stable SemVer release tag")
    rel.add_argument("--root", type=Path, default=resolved_default)
    rel.add_argument("--revision", default="HEAD")
    rel.add_argument("--mode", choices=("auto", "promote_1_0_0"), default="auto")
    rel.add_argument("--baseline", default=None)
    rel.add_argument("--json", action="store_true")

    args = parser.parse_args(argv)
    try:
        if args.command == "snapshot":
            result = calculate_snapshot(args.root, revision=args.revision, baseline=args.baseline)
            print(json.dumps(result, ensure_ascii=False, indent=2) if args.json else result["snapshot_version"])
        else:
            result = calculate_release(args.root, revision=args.revision, release_mode=args.mode, baseline=args.baseline)
            if not result.get("releasable", True):
                if args.json:
                    print(json.dumps(result, ensure_ascii=False, indent=2))
                else:
                    print("no-release")
                return 0
            print(json.dumps(result, ensure_ascii=False, indent=2) if args.json else result["tag"])
        return 0
    except (ValueError, OSError, subprocess.SubprocessError) as error:
        print(f"ERROR: {error}", file=sys.stderr)
        return 1
