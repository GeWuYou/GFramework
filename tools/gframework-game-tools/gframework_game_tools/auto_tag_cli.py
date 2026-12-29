# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Reusable Conventional Commits SemVer auto-tagging engine and GitHub REST client."""
from __future__ import annotations

import argparse
from datetime import datetime, timezone
import json
import os
from pathlib import Path
import re
import subprocess
import sys
from urllib.error import HTTPError, URLError
from urllib.parse import quote
from urllib.request import Request, urlopen

from .release import STABLE_TAG_RE, Version, calculate_release, stable_tag_regex, stable_tags

SHA40_RE = re.compile(r"^[0-9a-f]{40}$")
REPO_RE = re.compile(r"^[A-Za-z0-9._-]+/[A-Za-z0-9._-]+$")
SUPPORTED_PROVIDERS = frozenset({"github", "local"})
BOT_NAME = "github-actions[bot]"
BOT_EMAIL = "41898282+github-actions[bot]@users.noreply.github.com"


class AutoTagError(RuntimeError):
    """Raised when tag calculation, validation, or remote tag creation fails."""


def _git(root: Path, *args: str) -> str:
    result = subprocess.run(
        ["git", "-C", str(root), *args],
        text=True,
        encoding="utf-8",
        capture_output=True,
        check=False,
    )
    if result.returncode != 0:
        detail = result.stderr.strip() or result.stdout.strip() or f"exit {result.returncode}"
        raise AutoTagError(f"git {' '.join(args)} failed: {detail}")
    return result.stdout.strip()


def _write_github_output(path: Path, pairs: dict[str, str]) -> None:
    with path.open("a", encoding="utf-8", newline="\n") as handle:
        for key, value in pairs.items():
            if "\n" in value or "\r" in value:
                raise AutoTagError(f"Refusing multiline value for GITHUB_OUTPUT key {key!r}.")
            handle.write(f"{key}={value}\n")


def _append_summary(path: Path, lines: list[str]) -> None:
    with path.open("a", encoding="utf-8", newline="\n") as handle:
        handle.write("\n".join(lines) + "\n")


class GitHubTagAPI:
    """Minimal stdlib GitHub REST client for reading and creating immutable annotated tags."""

    def __init__(self, api_url: str, token: str, *, timeout: int = 30) -> None:
        cleaned_url = api_url.strip().rstrip("/")
        if not cleaned_url.startswith("https://"):
            raise AutoTagError(f"GitHub API URL must use https://: {api_url!r}")
        cleaned_token = token.strip()
        if not cleaned_token:
            raise AutoTagError("GITHUB_TOKEN is required when creating remote tags.")
        self._api_url = cleaned_url
        self._token = cleaned_token
        self._timeout = timeout

    def _request(
        self,
        method: str,
        path: str,
        payload: dict[str, object] | None = None,
    ) -> tuple[int, dict[str, object] | None]:
        url = f"{self._api_url}{path}"
        headers = {
            "Authorization": f"Bearer {self._token}",
            "Accept": "application/vnd.github+json",
            "X-GitHub-Api-Version": "2022-11-28",
            "User-Agent": "gframework-game-tools-auto-tag",
        }
        data: bytes | None = None
        if payload is not None:
            headers["Content-Type"] = "application/json"
            data = json.dumps(payload, separators=(",", ":")).encode("utf-8")

        req = Request(url, data=data, headers=headers, method=method)
        try:
            with urlopen(req, timeout=self._timeout) as resp:
                raw = resp.read().decode("utf-8", errors="replace")
                parsed = json.loads(raw) if raw.strip() else None
                return int(resp.status), parsed if isinstance(parsed, dict) else None
        except HTTPError as err:
            raw = err.read().decode("utf-8", errors="replace")
            try:
                parsed = json.loads(raw) if raw.strip() else None
            except ValueError:
                parsed = None
            return int(err.code), parsed if isinstance(parsed, dict) else None
        except URLError as err:
            raise AutoTagError(f"GitHub API request {method} {path} failed: {err.reason}") from err

    def tag_commit_sha(self, repository: str, tag: str) -> str | None:
        """Resolve a remote tag ref to its underlying commit SHA, or None when absent."""
        encoded_tag = quote(tag, safe="")
        status, data = self._request("GET", f"/repos/{repository}/git/ref/tags/{encoded_tag}")
        if status == 404:
            return None
        if status != 200 or not isinstance(data, dict):
            msg = data.get("message") if isinstance(data, dict) else None
            raise AutoTagError(f"Failed to read remote tag {tag} (HTTP {status}): {msg or 'unexpected response'}")

        obj = data.get("object")
        for _ in range(4):
            if not isinstance(obj, dict):
                break
            obj_type = obj.get("type")
            obj_sha = obj.get("sha")
            if obj_type == "commit" and isinstance(obj_sha, str) and SHA40_RE.fullmatch(obj_sha):
                return obj_sha
            if obj_type == "tag" and isinstance(obj_sha, str) and SHA40_RE.fullmatch(obj_sha):
                t_status, t_data = self._request("GET", f"/repos/{repository}/git/tags/{obj_sha}")
                if t_status != 200 or not isinstance(t_data, dict):
                    raise AutoTagError(f"Failed to dereference annotated tag {tag} ({obj_sha}, HTTP {t_status}).")
                obj = t_data.get("object")
                continue
            break

        raise AutoTagError(f"Could not resolve remote tag {tag} to a commit SHA.")

    def create_annotated_tag(self, repository: str, tag: str, commit_sha: str, message: str) -> bool:
        """Create an annotated tag object and ref. Returns False if the ref already exists (HTTP 422)."""
        timestamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
        status, tag_obj = self._request(
            "POST",
            f"/repos/{repository}/git/tags",
            {
                "tag": tag,
                "message": message,
                "object": commit_sha,
                "type": "commit",
                "tagger": {
                    "name": BOT_NAME,
                    "email": BOT_EMAIL,
                    "date": timestamp,
                },
            },
        )
        if status != 201 or not isinstance(tag_obj, dict) or not isinstance(tag_obj.get("sha"), str):
            msg = tag_obj.get("message") if isinstance(tag_obj, dict) else None
            raise AutoTagError(
                f"Failed to create annotated tag object {tag} (HTTP {status}): {msg or 'unexpected response'}"
            )

        tag_sha = tag_obj["sha"]
        ref_status, ref_data = self._request(
            "POST",
            f"/repos/{repository}/git/refs",
            {
                "ref": f"refs/tags/{tag}",
                "sha": tag_sha,
            },
        )
        if ref_status == 201:
            return True
        if ref_status == 422:
            return False
        msg = ref_data.get("message") if isinstance(ref_data, dict) else None
        raise AutoTagError(
            f"Failed to create tag ref refs/tags/{tag} (HTTP {ref_status}): {msg or 'unexpected response'}"
        )


def _local_tag_commit_sha(root: Path, tag: str) -> str | None:
    """Resolve an existing local tag to its commit SHA, or None when absent."""
    result = subprocess.run(
        ["git", "-C", str(root), "rev-parse", "--verify", "--quiet", f"refs/tags/{tag}^{{commit}}"],
        text=True,
        encoding="utf-8",
        capture_output=True,
        check=False,
    )
    if result.returncode != 0:
        return None
    sha = result.stdout.strip()
    return sha if SHA40_RE.fullmatch(sha) else None


def auto_tag(
    root: Path,
    *,
    api: GitHubTagAPI | None = None,
    repository: str = "",
    revision: str = "HEAD",
    release_mode: str = "auto",
    dry_run: bool = False,
    baseline: str | None = None,
    tag_prefix: str = "v",
    pre_1_0: bool = True,
    provider: str = "github",
) -> dict[str, object]:
    """Calculate the next SemVer tag for ``revision`` and create an immutable local or GitHub tag."""
    if not tag_prefix or any(ch.isspace() for ch in tag_prefix):
        raise AutoTagError(f"Invalid tag_prefix: {tag_prefix!r}")
    if provider not in SUPPORTED_PROVIDERS:
        raise AutoTagError(
            f"Unsupported auto-tag provider {provider!r}; expected one of: {', '.join(sorted(SUPPORTED_PROVIDERS))}."
        )

    full_sha = _git(root, "rev-parse", f"{revision}^{{commit}}")
    if not SHA40_RE.fullmatch(full_sha):
        raise AutoTagError(f"Invalid target revision SHA: {full_sha!r}")
    short_sha = _git(root, "rev-parse", "--short=7", full_sha)

    tag_re = STABLE_TAG_RE if tag_prefix == "v" else stable_tag_regex(tag_prefix)
    pointing = [
        line.strip()
        for line in _git(root, "tag", "--points-at", full_sha).splitlines()
        if tag_re.fullmatch(line.strip())
    ]
    if len(pointing) > 1:
        raise AutoTagError(f"Revision {short_sha} has ambiguous stable tags: {', '.join(pointing)}")
    if len(pointing) == 1:
        existing_local = pointing[0]
        existing_ver = Version.parse(existing_local[len(tag_prefix):])
        if release_mode == "promote_1_0_0" and existing_ver.major == 0:
            raise AutoTagError(
                f"Revision {short_sha} already carries pre-1.0 stable tag {existing_local}; "
                f"create a new commit before promoting to {tag_prefix}1.0.0."
            )
        return {
            "created": False,
            "status": "already_tagged",
            "tag": existing_local,
            "version": existing_ver.text(),
            "revision": full_sha,
            "short_sha": short_sha,
            "latest_tag": existing_local,
        }

    containing = stable_tags(_git(root, "tag", "--contains", full_sha).splitlines(), tag_prefix=tag_prefix)
    if containing:
        desc_tag = containing[-1][1]
        return {
            "created": False,
            "status": "superseded_by_newer_tag",
            "tag": desc_tag,
            "version": desc_tag[len(tag_prefix):],
            "revision": full_sha,
            "short_sha": short_sha,
            "latest_tag": desc_tag,
        }

    result = calculate_release(
        root,
        revision=full_sha,
        release_mode=release_mode,
        baseline=baseline,
        tag_prefix=tag_prefix,
        pre_1_0=pre_1_0,
    )
    latest_tag = result.get("latest_tag")
    if not result.get("releasable", False) or not result.get("tag"):
        return {
            "created": False,
            "status": "skipped_no_releasable_commits",
            "tag": None,
            "version": None,
            "revision": full_sha,
            "short_sha": short_sha,
            "latest_tag": latest_tag,
        }

    tag = str(result["tag"])
    version = str(result["version"])
    prerelease = bool(result["prerelease"])
    level = result.get("release_level")

    if dry_run:
        return {
            "created": False,
            "dry_run": True,
            "status": "would_create",
            "tag": tag,
            "version": version,
            "revision": full_sha,
            "short_sha": short_sha,
            "prerelease": prerelease,
            "release_level": level,
            "latest_tag": latest_tag,
            "provider": provider,
        }

    audit = json.dumps(
        {
            "schema": 1,
            "tag": tag,
            "version": version,
            "revision": full_sha,
            "release_level": level,
            "source": "auto-tag",
        },
        sort_keys=True,
        separators=(",", ":"),
    )

    if provider == "local":
        existing_sha = _local_tag_commit_sha(root, tag)
        if existing_sha is not None:
            if existing_sha == full_sha:
                return {
                    "created": False,
                    "status": "already_tagged",
                    "tag": tag,
                    "version": version,
                    "revision": full_sha,
                    "short_sha": short_sha,
                    "latest_tag": tag,
                    "provider": provider,
                }
            raise AutoTagError(
                f"Local tag {tag} already points to {existing_sha}; refusing to move to {full_sha}."
            )
        _git(root, "tag", "-a", tag, "-m", f"{tag}\n\n{audit}", full_sha)
        verified_local = _local_tag_commit_sha(root, tag)
        if verified_local != full_sha:
            raise AutoTagError(f"Local tag {tag} points to {verified_local}, expected {full_sha}.")
        return {
            "created": True,
            "status": "created_local",
            "tag": tag,
            "version": version,
            "revision": full_sha,
            "short_sha": short_sha,
            "prerelease": prerelease,
            "release_level": level,
            "latest_tag": latest_tag,
            "provider": provider,
        }

    if not REPO_RE.fullmatch(repository):
        raise AutoTagError(f"Invalid GitHub repository slug: {repository!r}")
    if api is None:
        raise AutoTagError("GitHubTagAPI client is required when provider='github' and dry_run is False.")

    remote_sha = api.tag_commit_sha(repository, tag)
    if remote_sha is not None:
        if remote_sha == full_sha:
            return {
                "created": False,
                "status": "already_tagged_remote",
                "tag": tag,
                "version": version,
                "revision": full_sha,
                "short_sha": short_sha,
                "latest_tag": tag,
                "provider": provider,
            }
        raise AutoTagError(
            f"Remote tag {tag} already points to {remote_sha}; refusing to move to {full_sha}."
        )

    created_ref = api.create_annotated_tag(repository, tag, full_sha, f"{tag}\n\n{audit}")
    verified_sha = api.tag_commit_sha(repository, tag)
    if verified_sha != full_sha:
        raise AutoTagError(f"Tag {tag} points to {verified_sha}, expected {full_sha}.")

    if not created_ref:
        return {
            "created": False,
            "status": "already_tagged_remote",
            "tag": tag,
            "version": version,
            "revision": full_sha,
            "short_sha": short_sha,
            "latest_tag": tag,
            "provider": provider,
        }

    return {
        "created": True,
        "status": "created",
        "tag": tag,
        "version": version,
        "revision": full_sha,
        "short_sha": short_sha,
        "prerelease": prerelease,
        "release_level": level,
        "latest_tag": latest_tag,
        "provider": provider,
    }


def _format_summary(receipt: dict[str, object]) -> list[str]:
    status = str(receipt.get("status") or "")
    tag = receipt.get("tag") or "(none)"
    return [
        f"### Auto Tag Result: `{status}`",
        "",
        f"- **Tag**: `{tag}`",
        f"- **Commit**: `{receipt.get('revision')}`",
        f"- **Previous Tag**: `{receipt.get('latest_tag') or '(none)'}`",
        f"- **Created**: `{bool(receipt.get('created'))}`",
    ]


def build_parser(
    *,
    default_root: Path | None = None,
    default_mode: str = "auto",
    default_tag_prefix: str = "v",
    default_pre_1_0: bool = True,
    default_provider: str = "github",
) -> argparse.ArgumentParser:
    """Build argument parser for Conventional Commits SemVer auto-tagging."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=default_root or Path.cwd())
    parser.add_argument("--revision", default="HEAD")
    parser.add_argument("--mode", choices=("auto", "promote_1_0_0"), default=default_mode)
    parser.add_argument("--baseline", default=None)
    parser.add_argument("--tag-prefix", default=default_tag_prefix)
    parser.add_argument("--pre-1-0", dest="pre_1_0", action=argparse.BooleanOptionalAction, default=default_pre_1_0)
    parser.add_argument("--provider", choices=tuple(sorted(SUPPORTED_PROVIDERS)), default=default_provider)
    parser.add_argument("--dry-run", action="store_true")
    parser.add_argument("--github-output", type=Path, default=None)
    parser.add_argument("--summary-file", type=Path, default=None)
    parser.add_argument("--json", action="store_true")
    return parser


def cli_main(
    argv: list[str] | None = None,
    *,
    default_root: Path | None = None,
    default_mode: str = "auto",
    default_baseline: str | None = None,
    default_tag_prefix: str = "v",
    default_pre_1_0: bool = True,
    default_provider: str = "github",
) -> int:
    """CLI entrypoint for Conventional Commits auto-tagging."""
    args = build_parser(
        default_root=default_root,
        default_mode=default_mode,
        default_tag_prefix=default_tag_prefix,
        default_pre_1_0=default_pre_1_0,
        default_provider=default_provider,
    ).parse_args(argv)
    try:
        api = None
        repository = ""
        if not args.dry_run and args.provider == "github":
            repository = os.environ.get("GITHUB_REPOSITORY", "")
            api = GitHubTagAPI(
                os.environ.get("GITHUB_API_URL", "https://api.github.com"),
                os.environ.get("GITHUB_TOKEN", ""),
            )
        receipt = auto_tag(
            args.root.expanduser().resolve(),
            api=api,
            repository=repository,
            revision=args.revision,
            release_mode=args.mode,
            dry_run=args.dry_run,
            baseline=args.baseline if args.baseline is not None else default_baseline,
            tag_prefix=args.tag_prefix,
            pre_1_0=bool(args.pre_1_0),
            provider=args.provider,
        )
        if args.github_output:
            _write_github_output(
                args.github_output,
                {
                    "created": str(bool(receipt.get("created"))).lower(),
                    "status": str(receipt.get("status") or ""),
                    "tag": str(receipt.get("tag") or ""),
                    "version": str(receipt.get("version") or ""),
                    "revision": str(receipt.get("revision") or ""),
                    "latest_tag": str(receipt.get("latest_tag") or ""),
                },
            )
        if args.summary_file:
            _append_summary(args.summary_file, _format_summary(receipt))
        print(json.dumps(receipt, ensure_ascii=False, indent=2))
        return 0
    except (AutoTagError, ValueError, OSError, subprocess.SubprocessError) as error:
        print(f"ERROR: {error}", file=sys.stderr)
        return 1


main = cli_main
