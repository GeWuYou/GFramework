# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Immutable tag verification, Gitea Release publication, and shared CLI entrypoint."""
from __future__ import annotations

import argparse
import json
import os
from pathlib import Path
import subprocess
import sys

from . import release as rv
from .snapshot import (
    REPO_RE,
    SHA40_RE,
    SnapshotConfig,
    SnapshotError,
    package_windows,
    sha256_file,
)
from .snapshot_gitea import GiteaAPI, prune_snapshot_artifacts, upload_v4_artifact
from .toolchain import GODOT_VERSION, ToolError


def render_release_notes(manifest: dict[str, object]) -> str:
    return "\n".join([
        f"## {manifest['app']} {manifest['tag']} (Windows x64)",
        "",
        f"- **Version**: `{manifest['version']}` (`PE {manifest['pe_version']}`)",
        f"- **Commit**: `{manifest['revision']}`",
        f"- **Archive**: `{manifest['archive_name']}` ({manifest['archive_size']} bytes)",
        f"- **SHA256**: `{manifest['archive_sha256']}`",
        f"- **Engine**: Godot .NET `{GODOT_VERSION}`",
    ])


def _validate_release_manifest(
    repository: str,
    manifest: dict[str, object],
) -> tuple[str, str, Path, Path, str, int]:
    if not REPO_RE.fullmatch(repository):
        raise SnapshotError(f"Invalid Gitea repository slug: {repository!r}")
    tag = str(manifest.get("tag") or "")
    if not rv.STABLE_TAG_RE.fullmatch(tag):
        raise SnapshotError(f"Invalid stable release tag in manifest: {tag!r}")
    revision = str(manifest.get("revision") or "")
    if not SHA40_RE.fullmatch(revision):
        raise SnapshotError(f"Invalid release commit SHA in manifest: {revision!r}")
    archive_raw = manifest.get("archive_path")
    checksums_raw = manifest.get("checksums_path")
    if not isinstance(archive_raw, str) or not isinstance(checksums_raw, str):
        raise SnapshotError("Release manifest must include archive_path and checksums_path.")
    archive = Path(archive_raw)
    checksums = Path(checksums_raw)
    if not archive.is_file() or not checksums.is_file():
        raise SnapshotError("Release archive or SHA256SUMS.txt does not exist on disk.")
    actual_sha = sha256_file(archive)
    actual_size = archive.stat().st_size
    if actual_sha != manifest.get("archive_sha256") or actual_size != manifest.get("archive_size"):
        raise SnapshotError("Local release archive checksum or size differs from manifest.")
    expected_checksum_line = f"{actual_sha}  {archive.name}"
    checksum_lines = [line.strip() for line in checksums.read_text(encoding="utf-8").splitlines() if line.strip()]
    if checksum_lines != [expected_checksum_line]:
        raise SnapshotError("SHA256SUMS.txt does not match the manifest release archive hash and filename.")
    return tag, revision, archive, checksums, actual_sha, actual_size


def _sync_and_verify_release_assets(
    api: GiteaAPI,
    repository: str,
    release: dict,
    release_id: int,
    files: tuple[Path, Path],
) -> dict:
    existing_assets = {
        asset.get("name"): asset
        for asset in (release.get("assets") or [])
        if isinstance(asset, dict)
    }
    for file_path in files:
        expected_size = file_path.stat().st_size
        current = existing_assets.get(file_path.name)
        if current is not None:
            if current.get("size") != expected_size:
                raise SnapshotError(
                    f"Existing release asset {file_path.name} has size {current.get('size')}, expected {expected_size}."
                )
            download_url = current.get("browser_download_url")
            if not isinstance(download_url, str) or not download_url:
                raise SnapshotError(
                    f"Existing release asset {file_path.name} cannot be verified without browser_download_url."
                )
            remote_sha = api.download_asset_sha256(download_url)
            local_sha = sha256_file(file_path)
            if remote_sha != local_sha:
                raise SnapshotError(
                    f"Existing release asset {file_path.name} SHA256 ({remote_sha}) differs from local file ({local_sha})."
                )
            continue
        api.upload_release_asset(repository, release_id, file_path)

    reloaded = api.release_by_id(repository, release_id)
    if not isinstance(reloaded, dict):
        raise SnapshotError(f"Failed to read back release {release_id} after asset upload.")
    confirmed_assets = {
        asset.get("name"): asset.get("size")
        for asset in (reloaded.get("assets") or [])
        if isinstance(asset, dict)
    }
    for file_path in files:
        if confirmed_assets.get(file_path.name) != file_path.stat().st_size:
            raise SnapshotError(f"Uploaded release asset {file_path.name} failed size readback verification.")
    return reloaded


def publish_release(
    api: GiteaAPI,
    repository: str,
    manifest: dict[str, object],
    *,
    app_name: str | None = None,
    dry_run: bool = False,
) -> dict[str, object]:
    tag, revision, archive, checksums, actual_sha, actual_size = _validate_release_manifest(repository, manifest)
    title_app = app_name or str(manifest.get("app") or "App")

    existing_tag = api.tag(repository, tag)
    if existing_tag is not None:
        tag_sha = (existing_tag.get("commit") or {}).get("sha")
        if tag_sha != revision:
            raise SnapshotError(
                f"Release tag {tag} already points to {tag_sha}; refusing to move or overwrite it to {revision}."
            )

    prerelease = bool(manifest.get("prerelease", int(manifest.get("major", 0)) == 0))
    notes = render_release_notes(manifest)
    audit_payload = {
        "schema": 1,
        "app": title_app,
        "tag": tag,
        "version": manifest["version"],
        "revision": revision,
        "archive": archive.name,
        "archive_sha256": actual_sha,
        "archive_size": actual_size,
    }

    if dry_run:
        return {
            "dry_run": True,
            "repository": repository,
            "tag": tag,
            "revision": revision,
            "prerelease": prerelease,
            "archive": archive.name,
            "archive_sha256": actual_sha,
        }

    if existing_tag is None:
        api.create_tag(repository, tag, revision, json.dumps(audit_payload, sort_keys=True, separators=(",", ":")))
        verified_tag = api.tag(repository, tag)
        if not verified_tag or (verified_tag.get("commit") or {}).get("sha") != revision:
            raise SnapshotError(f"Created tag {tag} could not be confirmed on commit {revision}.")

    release = api.release_by_tag(repository, tag)
    if release is None:
        release = api.create_release(
            repository,
            tag=tag,
            revision=revision,
            title=f"{title_app} {tag}",
            body=notes,
            prerelease=prerelease,
        )
    if not isinstance(release, dict) or not isinstance(release.get("id"), int):
        raise SnapshotError(f"Failed to resolve Gitea Release record for tag {tag}.")
    release_id = int(release["id"])

    reloaded = _sync_and_verify_release_assets(api, repository, release, release_id, (archive, checksums))
    published = api.update_release(repository, release_id, body=notes, draft=False, prerelease=prerelease)
    return {
        "repository": repository,
        "tag": tag,
        "revision": revision,
        "release_id": release_id,
        "html_url": (published or reloaded).get("html_url"),
        "prerelease": prerelease,
        "assets": [archive.name, checksums.name],
        "archive_sha256": actual_sha,
    }


def _write_github_output(path: Path, pairs: dict[str, str]) -> None:
    with path.open("a", encoding="utf-8") as handle:
        for key, value in pairs.items():
            if "\n" in value or "\r" in value:
                raise SnapshotError(f"Refusing multiline value for GITHUB_OUTPUT key {key!r}.")
            handle.write(f"{key}={value}\n")


def _append_summary(path: Path, lines: list[str]) -> None:
    with path.open("a", encoding="utf-8") as handle:
        handle.write("\n".join(lines) + "\n")


def _build_parser(root: Path) -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description="Package Windows snapshots/releases and publish to Gitea.")
    sub = parser.add_subparsers(dest="command", required=True)

    ver = sub.add_parser("version", help="print calculated snapshot or release version")
    ver.add_argument("--mode", choices=("snapshot", "release"), default="snapshot")
    ver.add_argument("--release-mode", choices=("auto", "promote_1_0_0"), default="auto")
    ver.add_argument("--revision", default="HEAD")
    ver.add_argument("--json", action="store_true")

    pkg = sub.add_parser("package", help="export and package a Windows x64 build")
    pkg.add_argument("--mode", choices=("snapshot", "release"), default="snapshot")
    pkg.add_argument("--release-mode", choices=("auto", "promote_1_0_0"), default="auto")
    pkg.add_argument("--revision", default="HEAD")
    pkg.add_argument("--output-dir", type=Path, default=root / "artifacts" / "snapshots")
    pkg.add_argument("--staging-dir", type=Path, default=None)
    pkg.add_argument("--no-zip", action="store_true")
    pkg.add_argument("--timeout", type=int, default=600)
    pkg.add_argument("--github-output", type=Path, default=None)

    up = sub.add_parser("upload-artifact", help="upload packaged snapshot .zip via Gitea V4 artifact protocol")
    up.add_argument("--manifest", type=Path, required=True)
    up.add_argument("--run-id", type=int, required=True)
    up.add_argument("--retention-days", type=int, default=90)

    prune = sub.add_parser("prune-artifacts", help="verify latest Windows snapshot artifact and keep only newest N")
    prune.add_argument("--keep", type=int, default=2)
    prune.add_argument("--run-id", type=int, required=True)
    prune.add_argument("--expected-name", required=True)
    prune.add_argument("--dry-run", action="store_true")
    prune.add_argument("--summary-file", type=Path, default=None)

    pub = sub.add_parser("publish-release", help="create immutable SemVer tag and publish Gitea Release")
    pub.add_argument("--manifest", type=Path, required=True)
    pub.add_argument("--dry-run", action="store_true")
    pub.add_argument("--summary-file", type=Path, default=None)

    return parser


def snapshot_cli_main(root: Path, config: SnapshotConfig, argv: list[str] | None = None) -> int:
    """Shared CLI entrypoint for game snapshot/release wrapper scripts."""
    args = _build_parser(root).parse_args(argv)
    try:
        if args.command == "version":
            if args.mode == "snapshot":
                info = rv.calculate_snapshot(root, revision=args.revision)
                print(json.dumps(info, ensure_ascii=False, indent=2) if args.json else info["snapshot_version"])
            else:
                info = rv.calculate_release(root, revision=args.revision, release_mode=args.release_mode)
                print(json.dumps(info, ensure_ascii=False, indent=2) if args.json else info["tag"])
            return 0
        if args.command == "package":
            if args.mode == "release" and args.no_zip:
                raise SnapshotError("Release mode requires creating a verified .zip archive.")
            manifest = package_windows(
                root,
                config,
                mode=args.mode,
                release_mode=args.release_mode,
                output_dir=args.output_dir,
                staging_dir=args.staging_dir,
                create_zip=not args.no_zip,
                revision=args.revision,
                timeout=args.timeout,
            )
            if args.github_output:
                outputs = {
                    "artifact_name": str(manifest["artifact_name"]),
                    "version": str(manifest["version"]),
                    "pe_version": str(manifest["pe_version"]),
                    "revision": str(manifest["revision"]),
                    "manifest_path": str(manifest["manifest_path"]),
                    "staging_dir": str(manifest["staging_dir"]),
                }
                for key in ("tag", "archive_path", "checksums_path"):
                    if manifest.get(key):
                        outputs[key] = str(manifest[key])
                _write_github_output(args.github_output, outputs)
            print(json.dumps(manifest, ensure_ascii=False, indent=2))
            return 0
        if args.command == "upload-artifact":
            manifest = json.loads(args.manifest.read_text(encoding="utf-8"))
            archive_raw = manifest.get("archive_path")
            if not isinstance(archive_raw, str) or not archive_raw:
                raise SnapshotError("Snapshot manifest does not include archive_path; run package without --no-zip.")
            receipt = upload_v4_artifact(
                os.environ.get("GITEA_SERVER_URL", ""),
                os.environ.get("ACTIONS_RUNTIME_TOKEN", ""),
                config=config,
                run_id=args.run_id,
                artifact_name=str(manifest.get("artifact_name") or ""),
                archive_path=Path(archive_raw),
                expected_sha256=str(manifest["archive_sha256"]) if manifest.get("archive_sha256") else None,
                expected_size=int(manifest["archive_size"]) if manifest.get("archive_size") is not None else None,
                retention_days=args.retention_days,
            )
            print(json.dumps(receipt, ensure_ascii=False, indent=2))
            return 0
        if args.command == "prune-artifacts":
            api = GiteaAPI(os.environ.get("GITEA_SERVER_URL", ""), os.environ.get("SNAPSHOT_TOKEN", ""))
            report = prune_snapshot_artifacts(
                api,
                os.environ.get("GITEA_REPOSITORY", ""),
                config=config,
                run_id=args.run_id,
                expected_name=args.expected_name,
                keep=args.keep,
                dry_run=args.dry_run,
            )
            if args.summary_file:
                kept_lines = [f"- `{item['name']}` (id={item['id']}, {item['size_in_bytes']} bytes)" for item in report["kept"]]
                del_lines = [f"- `{item['name']}` (id={item['id']})" for item in report["deleted"]] or ["- (none)"]
                _append_summary(args.summary_file, [
                    f"### {config.app_name} Windows 快照产物（保留最近 {report['keep']} 个）",
                    "",
                    f"- **本次上传产物**: `{report['verified_name']}`",
                    "",
                    "**当前保留**:",
                    *kept_lines,
                    "",
                    "**本次清理**:",
                    *del_lines,
                ])
            print(json.dumps(report, ensure_ascii=False, indent=2))
            return 0
        if args.command == "publish-release":
            manifest = json.loads(args.manifest.read_text(encoding="utf-8"))
            api = GiteaAPI(os.environ.get("GITEA_SERVER_URL", ""), os.environ.get("RELEASE_TOKEN", ""))
            receipt = publish_release(api, os.environ.get("GITEA_REPOSITORY", ""), manifest, app_name=config.app_name, dry_run=args.dry_run)
            if args.summary_file:
                _append_summary(args.summary_file, [
                    f"### {config.app_name} 手动发布完成：`{receipt['tag']}`",
                    "",
                    f"- **提交 SHA**: `{receipt['revision']}`",
                    f"- **预发布标记**: `{receipt['prerelease']}`",
                    f"- **SHA256**: `{receipt['archive_sha256']}`",
                    f"- **Release 链接**: {receipt.get('html_url') or '(dry-run)'}",
                ])
            print(json.dumps(receipt, ensure_ascii=False, indent=2))
            return 0
        return 1
    except (SnapshotError, ToolError, ValueError, OSError, subprocess.SubprocessError) as error:
        print(f"ERROR: {error}", file=sys.stderr)
        return 1
