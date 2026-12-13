# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Windows x64 export verification, notice staging, archive packaging, and snapshot naming helpers."""
from __future__ import annotations

from dataclasses import dataclass
from datetime import datetime, timezone
import hashlib
import json
from pathlib import Path
import re
import shutil
import subprocess
import sys
import zipfile

from . import release as rv
from .toolchain import GODOT_VERSION

SHA40_RE = re.compile(r"^[0-9a-f]{40}$")
REPO_RE = re.compile(r"^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$")


@dataclass(frozen=True)
class SnapshotConfig:
    """Repository-specific naming and notice metadata for desktop snapshot/release packaging."""

    app_name: str
    exe_name: str
    preset_name: str = "Windows Desktop"
    platform_slug: str = "win-x64"
    notice_files: tuple[tuple[str, str], ...] = (("LICENSE", "LICENSE"),)

    @property
    def artifact_regex(self) -> re.Pattern[str]:
        return re.compile(
            rf"^{re.escape(self.app_name)}-"
            r"(?P<major>0|[1-9][0-9]*)\.(?P<minor>0|[1-9][0-9]*)\.(?P<patch>0|[1-9][0-9]*)"
            r"-dev\.(?P<rev>[1-9][0-9]*)-(?P<sha>[0-9a-f]{7,40})"
            rf"-{re.escape(self.platform_slug)}$"
        )


class SnapshotError(RuntimeError):
    """Actionable failure during packaging, artifact pruning, or release publication."""


def _git_branch(root: Path) -> str:
    result = subprocess.run(
        ["git", "-C", str(root), "rev-parse", "--abbrev-ref", "HEAD"],
        capture_output=True,
        text=True,
        check=False,
    )
    return result.stdout.strip() or "detached"


def sha256_file(path: Path) -> str:
    with path.open("rb") as handle:
        return hashlib.file_digest(handle, "sha256").hexdigest()


def verify_export_bundle(bundle_dir: Path, exe_name: str) -> dict[str, object]:
    exe = bundle_dir / exe_name
    pck = exe.with_suffix(".pck")
    if not exe.is_file() or exe.stat().st_size <= 0:
        raise SnapshotError(f"Exported executable is missing or empty: {exe}")
    if not pck.is_file() or pck.stat().st_size <= 0:
        raise SnapshotError(f"Exported PCK archive is missing or empty: {pck}")
    data_dirs = [
        item for item in sorted(bundle_dir.iterdir())
        if item.is_dir() and item.name.startswith("data_") and item.name.endswith("_windows_x86_64")
    ]
    if not data_dirs:
        raise SnapshotError(f"Expected Godot .NET data_*_windows_x86_64 directory in {bundle_dir}")
    data_files = [item for directory in data_dirs for item in directory.rglob("*") if item.is_file()]
    if not data_files:
        raise SnapshotError(f"Godot .NET data directory is empty in {bundle_dir}")
    return {
        "exe": exe.name,
        "pck": pck.name,
        "data_dirs": [item.name for item in data_dirs],
        "data_file_count": len(data_files),
    }


def create_verified_zip(bundle_dir: Path, archive_path: Path) -> tuple[str, int]:
    archive_path.parent.mkdir(parents=True, exist_ok=True)
    tmp_path = archive_path.with_name(archive_path.name + ".tmp")
    top_name = bundle_dir.name
    files = sorted(item for item in bundle_dir.rglob("*") if item.is_file())
    if not files:
        raise SnapshotError(f"Cannot archive empty bundle directory: {bundle_dir}")
    try:
        with zipfile.ZipFile(tmp_path, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
            for item in files:
                arcname = f"{top_name}/{item.relative_to(bundle_dir).as_posix()}"
                archive.write(item, arcname)
        with zipfile.ZipFile(tmp_path, "r") as check:
            bad = check.testzip()
            if bad is not None:
                raise SnapshotError(f"Archive integrity check failed on member: {bad}")
        tmp_path.replace(archive_path)
    finally:
        tmp_path.unlink(missing_ok=True)
    return sha256_file(archive_path), archive_path.stat().st_size


def copy_notices(root: Path, bundle_dir: Path, notice_files: tuple[tuple[str, str], ...]) -> list[str]:
    copied: list[str] = []
    for src_rel, dst_rel in notice_files:
        src = root / src_rel
        if not src.is_file():
            continue
        dst = bundle_dir / dst_rel
        dst.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(src, dst)
        copied.append(dst_rel)
    return copied


def parse_snapshot_artifact_name(name: str, config: SnapshotConfig) -> tuple[int, int, int, int] | None:
    match = config.artifact_regex.fullmatch(name)
    if not match:
        return None
    return (
        int(match.group("major")),
        int(match.group("minor")),
        int(match.group("patch")),
        int(match.group("rev")),
    )


def _resolve_package_plan(root: Path, config: SnapshotConfig, mode: str, release_mode: str, revision: str) -> dict[str, object]:
    if mode not in {"snapshot", "release"}:
        raise SnapshotError(f"Unsupported package mode: {mode}")
    if mode == "snapshot":
        info = rv.calculate_snapshot(root, revision=revision)
        display_version = str(info["snapshot_version"])
        return {
            "info": info,
            "display_version": display_version,
            "version_prefix": str(info["version_prefix"]),
            "version_suffix": str(info["version_suffix"]),
            "pe_version": str(info["pe_version"]),
            "informational_version": str(info["informational_version"]),
            "release_tag": None,
            "prerelease": True,
            "build_number": int(info["build_number"]),
            "bundle_name": f"{config.app_name}-{display_version}-{config.platform_slug}",
        }
    info = rv.calculate_release(root, revision=revision, release_mode=release_mode)
    if not info.get("releasable", True) or not info.get("tag"):
        raise SnapshotError("No releasable commits since latest stable tag; refusing to package an empty release.")
    display_version = str(info["version"])
    release_tag = str(info["tag"])
    return {
        "info": info,
        "display_version": display_version,
        "version_prefix": display_version,
        "version_suffix": None,
        "pe_version": str(info["pe_version"]),
        "informational_version": str(info["informational_version"]),
        "release_tag": release_tag,
        "prerelease": bool(info["prerelease"]),
        "build_number": 0,
        "bundle_name": f"{config.app_name}-{release_tag}-{config.platform_slug}",
    }


def _build_export_command(
    root: Path,
    config: SnapshotConfig,
    bundle_dir: Path,
    mode: str,
    plan: dict[str, object],
    timeout: int,
) -> list[str]:
    export_cmd = [
        sys.executable,
        str(root / "scripts" / "dev.py"),
        "export",
        "--preset",
        config.preset_name,
        "--output",
        str(bundle_dir / config.exe_name),
        "--version-prefix",
        str(plan["version_prefix"]),
        "--pe-version",
        str(plan["pe_version"]),
        "--informational-version",
        str(plan["informational_version"]),
        "--timeout",
        str(timeout),
    ]
    if plan["version_suffix"]:
        export_cmd.extend(["--version-suffix", str(plan["version_suffix"])])
    if mode == "release":
        export_cmd.append("--release-build")
    return export_cmd


def _verify_checkout_matches_revision(root: Path, expected_sha: str, revision: str, *, allow_dirty: bool) -> None:
    head = subprocess.check_output(["git", "-C", str(root), "rev-parse", "HEAD^{commit}"], text=True, encoding="utf-8").strip()
    if head != expected_sha:
        raise SnapshotError(
            f"Requested revision {revision!r} ({expected_sha[:7]}) differs from checked-out HEAD ({head[:7]}); "
            "check out the exact target commit before packaging."
        )
    if not allow_dirty:
        dirty = subprocess.check_output(["git", "-C", str(root), "status", "--porcelain"], text=True, encoding="utf-8").strip()
        if dirty:
            raise SnapshotError("Checkout has uncommitted changes; commit or stash before packaging a reproducible build.")


def package_windows(
    root: Path,
    config: SnapshotConfig,
    *,
    mode: str = "snapshot",
    release_mode: str = "auto",
    output_dir: Path,
    staging_dir: Path | None = None,
    create_zip: bool = True,
    revision: str = "HEAD",
    timeout: int = 600,
    allow_dirty: bool = False,
) -> dict[str, object]:
    plan = _resolve_package_plan(root, config, mode, release_mode, revision)
    info = plan["info"]
    assert isinstance(info, dict)
    _verify_checkout_matches_revision(root, str(info["revision"]), revision, allow_dirty=allow_dirty)
    bundle_name = str(plan["bundle_name"])

    resolved_root = root.resolve()
    output_dir = output_dir.expanduser().resolve()
    output_dir.mkdir(parents=True, exist_ok=True)
    stage_parent = staging_dir.expanduser().resolve() if staging_dir else output_dir / "staging"
    stage_parent.mkdir(parents=True, exist_ok=True)
    bundle_dir = stage_parent / bundle_name
    if bundle_dir.is_symlink():
        raise SnapshotError(f"Refusing symlinked staging bundle directory: {bundle_dir}")
    if bundle_dir.parent != stage_parent:
        raise SnapshotError(f"Staging bundle path escaped staging directory: {bundle_dir}")
    resolved_bundle = bundle_dir.resolve()
    if resolved_bundle == resolved_root or resolved_bundle in resolved_root.parents:
        raise SnapshotError(f"Refusing unsafe staging bundle path: {bundle_dir}")
    if bundle_dir.exists():
        shutil.rmtree(bundle_dir)
    bundle_dir.mkdir(parents=True, exist_ok=True)

    export_cmd = _build_export_command(root, config, bundle_dir, mode, plan, timeout)
    completed = subprocess.run(export_cmd, cwd=root, check=False)
    if completed.returncode != 0:
        raise SnapshotError(f"Windows export failed with exit code {completed.returncode}.")

    bundle_check = verify_export_bundle(bundle_dir, config.exe_name)
    notices = copy_notices(root, bundle_dir, config.notice_files)

    build_info = {
        "app": config.app_name,
        "mode": mode,
        "version": plan["display_version"],
        "tag": plan["release_tag"],
        "base_version": str(info.get("base_version", plan["display_version"])),
        "pe_version": plan["pe_version"],
        "informational_version": plan["informational_version"],
        "build_number": plan["build_number"],
        "revision": str(info["revision"]),
        "short_sha": str(info["short_sha"]),
        "branch": _git_branch(root),
        "committed_at": str(info["committed_at"]),
        "built_at_utc": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "godot_version": GODOT_VERSION,
        "platform": "windows-x86_64",
        "notices": notices,
    }
    (bundle_dir / "BUILD_INFO.json").write_text(
        json.dumps(build_info, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )

    archive_path: Path | None = None
    checksums_path: Path | None = None
    archive_sha256: str | None = None
    archive_size: int | None = None
    if create_zip:
        archive_path = output_dir / f"{bundle_name}.zip"
        archive_sha256, archive_size = create_verified_zip(bundle_dir, archive_path)
        checksums_path = output_dir / "SHA256SUMS.txt"
        checksums_path.write_text(f"{archive_sha256}  {archive_path.name}\n", encoding="utf-8")

    manifest = {
        "schema": 1,
        "app": config.app_name,
        "mode": mode,
        "version": plan["display_version"],
        "tag": plan["release_tag"],
        "major": int(info["major"]),
        "minor": int(info["minor"]),
        "patch": int(info["patch"]),
        "build_number": plan["build_number"],
        "pe_version": plan["pe_version"],
        "informational_version": plan["informational_version"],
        "prerelease": plan["prerelease"],
        "revision": str(info["revision"]),
        "short_sha": str(info["short_sha"]),
        "committed_at": str(info["committed_at"]),
        "built_at_utc": build_info["built_at_utc"],
        "artifact_name": bundle_name,
        "staging_dir": str(stage_parent),
        "bundle_dir": str(bundle_dir),
        "bundle": bundle_check,
        "archive_path": str(archive_path) if archive_path else None,
        "archive_name": archive_path.name if archive_path else None,
        "archive_sha256": archive_sha256,
        "archive_size": archive_size,
        "checksums_path": str(checksums_path) if checksums_path else None,
    }
    manifest_path = output_dir / "manifest.json"
    manifest_path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    manifest["manifest_path"] = str(manifest_path)
    return manifest
