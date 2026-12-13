# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Gitea REST API client, V4 Twirp Actions Artifact uploader, and snapshot retention pruner."""
from __future__ import annotations

import base64
from collections.abc import Callable
from datetime import datetime, timedelta, timezone
import hashlib
import json
from pathlib import Path
from urllib.error import HTTPError, URLError
from urllib.parse import quote, urlencode, urlsplit
from urllib.request import HTTPRedirectHandler, Request, build_opener

from .snapshot import (
    REPO_RE,
    SnapshotConfig,
    SnapshotError,
    parse_snapshot_artifact_name,
    sha256_file,
)

V4_TWIRP_PREFIX = "/twirp/github.actions.results.api.v1.ArtifactService/"
V4_CHUNK_SIZE = 4 * 1024 * 1024


class _NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, *_args, **_kwargs):
        return None


def validate_server_origin(server_url: str) -> str:
    clean = server_url.rstrip("/")
    parsed = urlsplit(clean)
    if (
        parsed.scheme not in {"http", "https"}
        or not parsed.netloc
        or parsed.username
        or parsed.password
        or parsed.query
        or parsed.fragment
    ):
        raise SnapshotError("GITEA_SERVER_URL must be a clean http(s) origin without credentials or query parameters.")
    return clean


class GiteaAPI:
    """Minimal same-origin Gitea REST API client without external dependencies."""

    def __init__(self, server_url: str, token: str, timeout: int = 30):
        clean_server = validate_server_origin(server_url)
        if not token:
            raise SnapshotError("Missing Gitea API token.")
        self.server = clean_server
        self.token = token
        self.timeout = timeout
        self.opener = build_opener(_NoRedirect())

    def call(
        self,
        method: str,
        path: str,
        payload: object | None = None,
        *,
        missing_ok: bool = False,
        stream=None,
        size: int | None = None,
        auth_hint: str = "",
    ):
        data = stream if stream is not None else (
            json.dumps(payload, sort_keys=True, separators=(",", ":")).encode("utf-8") if payload is not None else None
        )
        headers = {"Authorization": f"token {self.token}", "Accept": "application/json"}
        if stream is not None:
            headers["Content-Type"] = "application/octet-stream"
            if size is not None:
                headers["Content-Length"] = str(size)
        elif data is not None:
            headers["Content-Type"] = "application/json"
        request = Request(f"{self.server}/api/v1{path}", data=data, headers=headers, method=method)
        try:
            with self.opener.open(request, timeout=600 if stream is not None else self.timeout) as response:
                body = response.read(4 * 1024 * 1024 + 1)
                if len(body) > 4 * 1024 * 1024:
                    raise SnapshotError("Gitea API response exceeded safety size limit.")
                return json.loads(body) if body else None
        except HTTPError as error:
            if missing_ok and error.code == 404:
                return None
            if error.code in (401, 403) and auth_hint:
                raise SnapshotError(f"Gitea API denied {method} {path} (HTTP {error.code}). {auth_hint}") from None
            detail = ""
            try:
                raw = error.read(512).decode("utf-8", errors="replace").strip()
                if raw:
                    detail = f": {raw}"
            except OSError:
                pass
            raise SnapshotError(f"Gitea API {method} {path} failed (HTTP {error.code}){detail}") from None
        except (URLError, TimeoutError, OSError, ValueError) as error:
            raise SnapshotError(f"Gitea API {method} {path} failed: {error}") from None

    def _paginate_artifacts(self, path: str, *, page_size: int = 50, max_pages: int = 100) -> list[dict]:
        items: list[dict] = []
        sep = "&" if "?" in path else "?"
        for page in range(1, max_pages + 1):
            data = self.call(
                "GET",
                f"{path}{sep}limit={page_size}&page={page}",
                auth_hint="Configure SNAPSHOT_ARTIFACT_TOKEN with actions read/write scope.",
            )
            entries = data.get("artifacts") if isinstance(data, dict) else None
            if not isinstance(entries, list):
                raise SnapshotError(f"Unexpected Gitea artifacts response shape for {path}.")
            batch = [item for item in entries if isinstance(item, dict)]
            items.extend(batch)
            total_count = data.get("total_count")
            if not batch:
                break
            if isinstance(total_count, int) and len(items) >= total_count:
                break
            if total_count is None and len(batch) < page_size:
                break
        else:
            raise SnapshotError(f"Gitea artifacts pagination limit exceeded for {path}.")
        return items

    def run_artifacts(self, repository: str, run_id: int) -> list[dict]:
        return self._paginate_artifacts(f"/repos/{repository}/actions/runs/{run_id}/artifacts")

    def repo_artifacts(self, repository: str) -> list[dict]:
        return self._paginate_artifacts(f"/repos/{repository}/actions/artifacts")

    def delete_artifact(self, repository: str, artifact_id: int) -> None:
        self.call(
            "DELETE",
            f"/repos/{repository}/actions/artifacts/{artifact_id}",
            missing_ok=True,
            auth_hint="Configure SNAPSHOT_ARTIFACT_TOKEN with write:actions scope so old snapshots can be pruned.",
        )

    def tag(self, repository: str, name: str) -> dict | None:
        return self.call("GET", f"/repos/{repository}/tags/{quote(name, safe='')}", missing_ok=True)

    def create_tag(self, repository: str, name: str, revision: str, message: str) -> dict:
        return self.call(
            "POST",
            f"/repos/{repository}/tags",
            {"tag_name": name, "target": revision, "message": message},
            auth_hint="Configure RELEASE_TOKEN with write:repository scope.",
        )

    def release_by_tag(self, repository: str, tag: str) -> dict | None:
        return self.call("GET", f"/repos/{repository}/releases/tags/{quote(tag, safe='')}", missing_ok=True)

    def release_by_id(self, repository: str, release_id: int) -> dict | None:
        return self.call("GET", f"/repos/{repository}/releases/{release_id}", missing_ok=True)

    def create_release(self, repository: str, *, tag: str, revision: str, title: str, body: str, prerelease: bool) -> dict:
        return self.call(
            "POST",
            f"/repos/{repository}/releases",
            {
                "tag_name": tag,
                "target_commitish": revision,
                "name": title,
                "body": body,
                "draft": True,
                "prerelease": prerelease,
            },
            auth_hint="Configure RELEASE_TOKEN with write:repository scope.",
        )

    def upload_release_asset(self, repository: str, release_id: int, file_path: Path) -> dict:
        with file_path.open("rb") as stream:
            return self.call(
                "POST",
                f"/repos/{repository}/releases/{release_id}/assets?{urlencode({'name': file_path.name})}",
                stream=stream,
                size=file_path.stat().st_size,
                auth_hint="Configure RELEASE_TOKEN with write:repository scope.",
            )

    def update_release(self, repository: str, release_id: int, *, body: str, draft: bool, prerelease: bool) -> dict:
        return self.call(
            "PATCH",
            f"/repos/{repository}/releases/{release_id}",
            {"body": body, "draft": draft, "prerelease": prerelease},
            auth_hint="Configure RELEASE_TOKEN with write:repository scope.",
        )

    def download_asset_sha256(self, download_url: str) -> str:
        parsed_url = urlsplit(download_url)
        parsed_origin = urlsplit(self.server)
        if (
            parsed_url.scheme not in {"http", "https"}
            or (parsed_url.scheme, parsed_url.netloc) != (parsed_origin.scheme, parsed_origin.netloc)
        ):
            raise SnapshotError("Refusing to verify release asset from an unexpected origin.")
        request = Request(download_url, headers={"Authorization": f"token {self.token}"}, method="GET")
        digest = hashlib.sha256()
        try:
            with self.opener.open(request, timeout=300) as response:
                while True:
                    chunk = response.read(65536)
                    if not chunk:
                        break
                    digest.update(chunk)
        except (HTTPError, URLError, TimeoutError, OSError) as error:
            raise SnapshotError(f"Failed to verify existing release asset content: {error}") from None
        return digest.hexdigest()


def _validate_v4_upload_inputs(
    server_url: str,
    runtime_token: str,
    run_id: int,
    artifact_name: str,
    archive_path: Path,
    expected_sha256: str | None,
    expected_size: int | None,
    retention_days: int,
    chunk_size: int,
    name_parser: Callable[[str], tuple[int, int, int, int] | None],
) -> tuple[str, int, str]:
    server = validate_server_origin(server_url)
    if not runtime_token:
        raise SnapshotError("Missing ACTIONS_RUNTIME_TOKEN for V4 artifact upload.")
    if run_id <= 0:
        raise SnapshotError(f"Invalid Gitea workflow run id: {run_id!r}")
    if retention_days < 1:
        raise SnapshotError("--retention-days must be at least 1.")
    if chunk_size <= 0:
        raise SnapshotError("chunk_size must be positive.")
    if name_parser(artifact_name) is None:
        raise SnapshotError(f"Artifact name does not match Windows snapshot naming: {artifact_name!r}")
    if not archive_path.is_file():
        raise SnapshotError(f"Snapshot archive does not exist on disk: {archive_path}")

    actual_size = archive_path.stat().st_size
    if actual_size <= 0:
        raise SnapshotError(f"Snapshot archive is empty: {archive_path}")
    actual_sha256 = sha256_file(archive_path)
    if expected_size is not None and actual_size != expected_size:
        raise SnapshotError(
            f"Local snapshot archive size ({actual_size}) differs from manifest ({expected_size})."
        )
    if expected_sha256 is not None and actual_sha256 != expected_sha256:
        raise SnapshotError("Local snapshot archive SHA256 differs from manifest.")
    return server, actual_size, actual_sha256


def _v4_twirp_rpc(
    rpc_client,
    twirp_base: str,
    runtime_token: str,
    method: str,
    payload: dict[str, object],
    *,
    timeout: int = 60,
) -> dict:
    data = json.dumps(payload, sort_keys=True, separators=(",", ":")).encode("utf-8")
    request = Request(
        f"{twirp_base}{method}",
        data=data,
        headers={
            "Authorization": f"Bearer {runtime_token}",
            "Content-Type": "application/json",
            "Accept": "application/json",
        },
        method="POST",
    )
    try:
        with rpc_client.open(request, timeout=timeout) as response:
            body = response.read(1024 * 1024 + 1)
            if len(body) > 1024 * 1024:
                raise SnapshotError(f"Gitea V4 {method} response exceeded safety size limit.")
            result = json.loads(body) if body else None
    except HTTPError as error:
        detail = ""
        try:
            raw = error.read(512).decode("utf-8", errors="replace").strip()
            if raw:
                detail = f": {raw}"
        except OSError:
            pass
        raise SnapshotError(f"Gitea V4 {method} failed (HTTP {error.code}){detail}") from None
    except (URLError, TimeoutError, OSError, ValueError) as error:
        raise SnapshotError(f"Gitea V4 {method} failed: {error}") from None
    if not isinstance(result, dict) or result.get("ok") is not True:
        raise SnapshotError(f"Gitea V4 {method} was rejected by the artifact service.")
    return result


def _resolve_v4_upload_base(server: str, signed_url: object) -> str:
    if not isinstance(signed_url, str) or not signed_url:
        raise SnapshotError("Gitea V4 CreateArtifact did not return a signedUploadUrl.")
    parsed_signed = urlsplit(signed_url)
    parsed_origin = urlsplit(server)
    if (
        parsed_signed.scheme not in {"http", "https"}
        or not parsed_signed.netloc
        or parsed_signed.username
        or parsed_signed.password
        or parsed_signed.path != f"{V4_TWIRP_PREFIX}UploadArtifact"
        or not parsed_signed.query
    ):
        raise SnapshotError("Artifact upload URL is not the expected same-origin UploadArtifact endpoint.")
    if (parsed_signed.scheme, parsed_signed.netloc) == (parsed_origin.scheme, parsed_origin.netloc):
        return signed_url
    if parsed_origin.scheme == "http":
        return f"{server}{parsed_signed.path}?{parsed_signed.query}"
    raise SnapshotError("Artifact upload URL is not the expected same-origin UploadArtifact endpoint.")


def _put_v4_blob(
    blob_client,
    upload_base: str,
    query_suffix: str,
    payload: bytes,
    *,
    content_type: str,
    timeout: int,
    label: str,
) -> None:
    request = Request(
        f"{upload_base}&{query_suffix}",
        data=payload,
        headers={
            "Content-Type": content_type,
            "Content-Length": str(len(payload)),
        },
        method="PUT",
    )
    try:
        with blob_client.open(request, timeout=timeout):
            pass
    except HTTPError as error:
        raise SnapshotError(f"Gitea V4 UploadArtifact ({label}) failed (HTTP {error.code}).") from None
    except (URLError, TimeoutError, OSError) as error:
        raise SnapshotError(f"Gitea V4 UploadArtifact ({label}) failed: {error}") from None


def upload_v4_artifact(
    server_url: str,
    runtime_token: str,
    *,
    config: SnapshotConfig,
    run_id: int,
    artifact_name: str,
    archive_path: Path,
    expected_sha256: str | None = None,
    expected_size: int | None = None,
    retention_days: int = 90,
    chunk_size: int = V4_CHUNK_SIZE,
    twirp_opener=None,
    blob_opener=None,
) -> dict[str, object]:
    """Upload a verified .zip archive through Gitea's V4 Actions Artifact Twirp protocol."""
    server, actual_size, actual_sha256 = _validate_v4_upload_inputs(
        server_url,
        runtime_token,
        run_id,
        artifact_name,
        archive_path,
        expected_sha256,
        expected_size,
        retention_days,
        chunk_size,
        lambda name: parse_snapshot_artifact_name(name, config),
    )
    rpc_client = twirp_opener or build_opener(_NoRedirect())
    blob_client = blob_opener or build_opener(_NoRedirect())
    twirp_base = f"{server}{V4_TWIRP_PREFIX}"

    expiry = (datetime.now(timezone.utc) + timedelta(days=retention_days, minutes=1)).isoformat().replace("+00:00", "Z")
    created = _v4_twirp_rpc(
        rpc_client,
        twirp_base,
        runtime_token,
        "CreateArtifact",
        {
            "workflow_run_backend_id": str(run_id),
            "name": artifact_name,
            "version": 4,
            "expires_at": expiry,
        },
        timeout=60,
    )
    upload_base = _resolve_v4_upload_base(server, created.get("signedUploadUrl"))

    block_ids: list[str] = []
    with archive_path.open("rb") as handle:
        index = 0
        while True:
            chunk = handle.read(chunk_size)
            if not chunk:
                break
            block_id = base64.b64encode(f"blk{index:06d}".encode("ascii")).decode("ascii")
            _put_v4_blob(
                blob_client,
                upload_base,
                f"comp=block&blockid={block_id}",
                chunk,
                content_type="application/octet-stream",
                timeout=180,
                label=f"block {index}",
            )
            block_ids.append(block_id)
            index += 1

    blocklist_xml = (
        "<BlockList>"
        + "".join(f"<Latest>{bid}</Latest>" for bid in block_ids)
        + "</BlockList>"
    ).encode("utf-8")
    _put_v4_blob(
        blob_client,
        upload_base,
        "comp=blocklist",
        blocklist_xml,
        content_type="application/xml",
        timeout=60,
        label="blocklist",
    )

    finalized = _v4_twirp_rpc(
        rpc_client,
        twirp_base,
        runtime_token,
        "FinalizeArtifact",
        {
            "workflow_run_backend_id": str(run_id),
            "name": artifact_name,
            "size": str(actual_size),
            "hash": f"sha256:{actual_sha256}",
        },
        timeout=300,
    )
    return {
        "artifact_name": artifact_name,
        "artifact_id": finalized.get("artifactId"),
        "run_id": run_id,
        "size_in_bytes": actual_size,
        "sha256": actual_sha256,
        "blocks": len(block_ids),
        "retention_days": retention_days,
    }


def prune_snapshot_artifacts(
    api: GiteaAPI,
    repository: str,
    *,
    config: SnapshotConfig,
    run_id: int,
    expected_name: str,
    keep: int = 2,
    dry_run: bool = False,
) -> dict[str, object]:
    if not REPO_RE.fullmatch(repository):
        raise SnapshotError(f"Invalid Gitea repository slug: {repository!r}")
    if keep < 1:
        raise SnapshotError("--keep must be at least 1.")
    if parse_snapshot_artifact_name(expected_name, config) is None:
        raise SnapshotError(f"Expected artifact name does not match Windows snapshot naming: {expected_name!r}")

    run_entries = api.run_artifacts(repository, run_id)
    verified = [
        item for item in run_entries
        if item.get("name") == expected_name
        and item.get("expired") is not True
        and isinstance(item.get("id"), int)
        and isinstance(item.get("size_in_bytes"), int)
        and item["size_in_bytes"] > 0
    ]
    if not verified:
        raise SnapshotError(
            f"Newly uploaded artifact {expected_name!r} was not confirmed on run {run_id}; skipping pruning."
        )
    verified_ids = {item["id"] for item in verified}

    all_entries = api.repo_artifacts(repository)
    snapshots: list[tuple[tuple[int, int, int, int, str, int], dict]] = []
    skipped_unrelated = 0
    for item in all_entries:
        if item.get("expired") is True:
            continue
        name = item.get("name")
        artifact_id = item.get("id")
        if not isinstance(name, str) or not isinstance(artifact_id, int):
            skipped_unrelated += 1
            continue
        parsed = parse_snapshot_artifact_name(name, config)
        if parsed is None:
            skipped_unrelated += 1
            continue
        created_at = str(item.get("created_at") or "")
        snapshots.append(((*parsed, created_at, artifact_id), item))

    if not any(item["id"] in verified_ids for _, item in snapshots):
        raise SnapshotError(
            f"Confirmed artifact {expected_name!r} was absent from repository artifact listing; skipping pruning."
        )

    ordered = [item for _, item in sorted(snapshots, key=lambda pair: pair[0], reverse=True)]
    kept = ordered[:keep]
    to_delete = ordered[keep:]
    deleted: list[dict[str, object]] = []
    for old in to_delete:
        if not dry_run:
            api.delete_artifact(repository, int(old["id"]))
        deleted.append({
            "id": old["id"],
            "name": old["name"],
            "size_in_bytes": old.get("size_in_bytes"),
            "created_at": old.get("created_at"),
        })

    return {
        "repository": repository,
        "keep": keep,
        "dry_run": dry_run,
        "verified_name": expected_name,
        "kept": [
            {
                "id": item["id"],
                "name": item["name"],
                "size_in_bytes": item.get("size_in_bytes"),
                "created_at": item.get("created_at"),
            }
            for item in kept
        ],
        "deleted": deleted,
        "skipped_unrelated_count": skipped_unrelated,
    }
