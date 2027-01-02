# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Shared NUnit category test runners and dual-process headless networking smoke orchestration."""
from __future__ import annotations

from collections import deque
from collections.abc import Callable, Sequence
import os
from pathlib import Path
import re
import signal
import socket
import subprocess
import sys
import tempfile
import threading
import time
from typing import Any
import xml.etree.ElementTree as ET

from . import development, process_tree, runtime
from .toolchain import ToolError

DEFAULT_STEAM_MOCK_HOST_ID = 76561198000000001
DEFAULT_STEAM_MOCK_CLIENT_ID = 76561198000000002
DEFAULT_STEAM_MOCK_HOST_USER = "MockHost"
DEFAULT_STEAM_MOCK_CLIENT_USER = "MockClient"
DEFAULT_SESSION_TAIL_CHARS = 512 * 1024
_POSITION_RE = re.compile(r"^\s*(-?\d+)\s*,\s*(-?\d+)\s*$")


def verify_trx_executed_tests(trx_path: Path, suite_label: str, *, require_nonzero: bool = True) -> int:
    """Verify a VSTest/NUnit TRX file exists, parses cleanly, and optionally executed at least one test."""
    if not trx_path.is_file():
        raise ToolError(f"{suite_label} did not produce a TRX test result file at {trx_path}.")
    try:
        tree = ET.parse(trx_path)
    except ET.ParseError as error:
        raise ToolError(f"{suite_label} produced malformed TRX output: {error}") from None
    root_el = tree.getroot()
    executed = 0
    for elem in root_el.iter():
        if elem.tag.endswith("Counters"):
            executed = int(elem.attrib.get("executed", "0"))
            break
    if require_nonzero and executed <= 0:
        raise ToolError(f"{suite_label} executed 0 tests; verify the NUnit Category filter matches existing tests.")
    return executed


_verify_trx_executed_tests = verify_trx_executed_tests


def run_nunit_category_suite(
    root: Path,
    test_project: Path,
    category: str,
    dotnet: str,
    environment: dict[str, str],
    *,
    configuration: str = "Release",
    filter_expr: str | None = None,
    env_overrides: dict[str, str] | None = None,
    out_dir: Path | None = None,
    report_dir_env: str | None = None,
    expected_files: tuple[str, ...] = (),
    verbosity: str = "minimal",
    timeout: int = 300,
    no_build: bool = False,
    execute_fn: Callable | None = None,
    label: str | None = None,
    require_executed_tests: bool = True,
) -> Path | None:
    """Execute a dotnet test NUnit Category or custom filter with optional environment overrides and report checks."""
    effective_filter = (filter_expr.strip() if filter_expr else "") or (
        f"Category={category.strip()}" if category.strip() else ""
    )
    if not effective_filter:
        raise ToolError("NUnit test category or filter expression must not be empty.")

    if expected_files and out_dir is None:
        raise ToolError("expected_files requires a non-empty out_dir.")
    run_env = dict(environment)
    if env_overrides:
        run_env.update(env_overrides)
    resolved_out: Path | None = None
    contained_expected: list[tuple[str, Path]] = []
    if out_dir is not None:
        resolved = out_dir.expanduser()
        resolved_out = (root / resolved).resolve() if not resolved.is_absolute() else resolved.resolve()
        resolved_out.mkdir(parents=True, exist_ok=True)
        for name in expected_files:
            norm_name = name.replace("\\", "/")
            rel_part = Path(norm_name)
            if not norm_name.strip() or rel_part.is_absolute() or norm_name.startswith("/") or ".." in rel_part.parts:
                raise ToolError(f"expected_files entry {name!r} must be a relative path inside {resolved_out}.")
            named_path = resolved_out / rel_part
            if not named_path.parent.resolve().is_relative_to(resolved_out) or named_path == resolved_out:
                raise ToolError(f"expected_files entry {name!r} resolves outside out_dir {resolved_out}.")
            contained_expected.append((name, named_path))
        for _name, named_path in contained_expected:
            if named_path.is_symlink() or named_path.is_file():
                named_path.unlink(missing_ok=True)
        if report_dir_env:
            run_env[report_dir_env] = str(resolved_out)

    suite_label = label or (category.lower() if category.strip() else "suite")
    with tempfile.TemporaryDirectory(prefix="gframework-nunit-") as results_raw:
        results_dir = Path(results_raw)
        trx_name = "results.trx"
        base_cmd = (
            development.dotnet_command(dotnet, "test", test_project, configuration)
            if no_build
            else [dotnet, "test", str(test_project), "-c", configuration]
        )
        cmd = [
            *base_cmd,
            "--filter",
            effective_filter,
            "--results-directory",
            str(results_dir),
            "--logger",
            f"console;verbosity={verbosity}",
            "--logger",
            f"trx;LogFileName={trx_name}",
        ]

        if execute_fn is not None:
            execute_fn(cmd, run_env, suite_label, timeout)
        else:
            completed = subprocess.run(cmd, cwd=root, env=run_env, timeout=timeout, check=False)
            if completed.returncode != 0:
                raise ToolError(f"{suite_label} failed with exit {completed.returncode}.")

        if require_executed_tests:
            _verify_trx_executed_tests(results_dir / trx_name, suite_label)

    if contained_expected and resolved_out is not None:
        missing = [
            name
            for name, named_path in contained_expected
            if not (named_path.is_file() and named_path.resolve().is_relative_to(resolved_out))
        ]
        if missing:
            raise ToolError(f"{suite_label} completed without expected report file(s) in {resolved_out}: {', '.join(missing)}")
    return resolved_out


def allocate_udp_port() -> int:
    """Bind an ephemeral localhost UDP port and return the chosen port number."""
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sock:
        sock.bind(("127.0.0.1", 0))
        return int(sock.getsockname()[1])


def terminate_process_tree(process: subprocess.Popen[str]) -> None:
    """Stop a spawned native process cleanly without leaving orphan session children."""
    if process.poll() is not None:
        return
    if os.name != "nt":
        try:
            os.killpg(process.pid, signal.SIGTERM)
        except ProcessLookupError:
            pass
    else:
        process.terminate()
    try:
        process.wait(timeout=10)
    except subprocess.TimeoutExpired:
        if os.name != "nt":
            try:
                os.killpg(process.pid, signal.SIGKILL)
            except ProcessLookupError:
                pass
        else:
            process.kill()
        process.wait(timeout=10)


def _start_log_pump(proc: subprocess.Popen[str], prefix: str, chunks: list[str], fh) -> threading.Thread:
    def run_reader() -> None:
        assert proc.stdout is not None
        for line in proc.stdout:
            chunks.append(line)
            fh.write(line)
            fh.flush()
            print(f"[{prefix}] {line}", end="", flush=True)

    thread = threading.Thread(target=run_reader, daemon=True)
    thread.start()
    return thread


def build_steam_mock_args(
    existing_args: Sequence[str],
    *,
    mock_dir: Path,
    user: str,
    steam_id: int,
) -> list[str]:
    """Append canonical GFramework Steam loopback mock CLI arguments without duplicating explicit overrides."""
    if steam_id <= 0:
        raise ToolError(f"Steam mock SteamID must be a positive 64-bit integer (got {steam_id}).")
    if not user or not user.strip():
        raise ToolError("Steam mock persona name must not be empty.")
    lowered = {arg.lower() for arg in existing_args}
    result = list(existing_args)
    if "--steam-mock" not in lowered:
        result.append("--steam-mock")
    if "--steam-mock-dir" not in lowered:
        result.extend(["--steam-mock-dir", str(mock_dir)])
    if "--steam-mock-user" not in lowered:
        result.extend(["--steam-mock-user", user.strip()])
    if "--steam-mock-steam-id" not in lowered:
        result.extend(["--steam-mock-steam-id", str(steam_id)])
    return result


def build_steam_mock_env(
    *,
    mock_dir: Path,
    user: str,
    steam_id: int,
) -> dict[str, str]:
    """Return convenience environment variables mirroring canonical Steam loopback mock launch arguments."""
    return {
        "GFRAMEWORK_STEAM_MOCK": "1",
        "GFRAMEWORK_STEAM_MOCK_DIR": str(mock_dir),
        "GFRAMEWORK_STEAM_MOCK_USER": user.strip(),
        "GFRAMEWORK_STEAM_MOCK_STEAM_ID": str(steam_id),
    }


def parse_window_position(raw: str) -> tuple[int, int]:
    """Parse an ``X,Y`` integer window position string."""
    match = _POSITION_RE.fullmatch(raw)
    if not match:
        raise ToolError(f"Window position must be X,Y integers (for example 40,60); got {raw!r}.")
    return int(match.group(1)), int(match.group(2))


def compute_coop_window_positions(
    resolution: str,
    *,
    host_position: str | None = None,
    client_position: str | None = None,
    gap: int = 20,
) -> tuple[str, str]:
    """Compute side-by-side ``X,Y`` window positions for dual-window local co-op launches."""
    width, _height = development.parse_resolution(resolution)
    hx, hy = parse_window_position(host_position) if host_position is not None else (40, 60)
    if client_position is not None:
        cx, cy = parse_window_position(client_position)
    else:
        cx, cy = hx + width + max(0, gap), hy
    return f"{hx},{hy}", f"{cx},{cy}"


def run_dual_process_smoke(
    *,
    root: Path,
    environment: dict[str, str],
    timeout: int,
    label: str,
    host_cmd: list[str],
    client_cmd: list[str],
    host_log: Path,
    client_log: Path,
    host_marker: str,
    client_marker: str,
    error_line_re: re.Pattern[str],
    host_prefix: str = "host",
    client_prefix: str = "client",
    isolate_data_dirs: bool = True,
    extra_host_env: dict[str, str] | None = None,
    extra_client_env: dict[str, str] | None = None,
) -> tuple[str, str]:
    """Run paired host/client headless native processes and verify exit codes, clean logs, and pass markers."""
    host_log.parent.mkdir(parents=True, exist_ok=True)
    client_log.parent.mkdir(parents=True, exist_ok=True)
    session_kwargs = {"start_new_session": os.name != "nt"}
    host_chunks: list[str] = []
    client_chunks: list[str] = []
    interrupted: BaseException | None = None

    scratch = tempfile.TemporaryDirectory(prefix="gframework-dual-smoke-") if isolate_data_dirs else None
    try:
        if scratch is not None:
            host_data = Path(scratch.name) / "host"
            client_data = Path(scratch.name) / "client"
            host_data.mkdir(parents=True, exist_ok=True)
            client_data.mkdir(parents=True, exist_ok=True)
            host_env = dict(environment, XDG_DATA_HOME=str(host_data), APPDATA=str(host_data))
            client_env = dict(environment, XDG_DATA_HOME=str(client_data), APPDATA=str(client_data))
        else:
            host_env = dict(environment)
            client_env = dict(environment)
        if extra_host_env:
            host_env.update(extra_host_env)
        if extra_client_env:
            client_env.update(extra_client_env)

        with host_log.open("w", encoding="utf-8") as hf, client_log.open("w", encoding="utf-8") as cf:
            host_proc = subprocess.Popen(
                host_cmd,
                cwd=root,
                env=host_env,
                stdout=subprocess.PIPE,
                stderr=subprocess.STDOUT,
                text=True,
                encoding="utf-8",
                errors="replace",
                **session_kwargs,
            )
            try:
                client_proc = subprocess.Popen(
                    client_cmd,
                    cwd=root,
                    env=client_env,
                    stdout=subprocess.PIPE,
                    stderr=subprocess.STDOUT,
                    text=True,
                    encoding="utf-8",
                    errors="replace",
                    **session_kwargs,
                )
            except Exception:
                terminate_process_tree(host_proc)
                if host_proc.stdout:
                    host_proc.stdout.close()
                raise

            host_reader = _start_log_pump(host_proc, host_prefix, host_chunks, hf)
            client_reader = _start_log_pump(client_proc, client_prefix, client_chunks, cf)
            start = time.monotonic()
            try:
                while host_proc.poll() is None or client_proc.poll() is None:
                    if timeout and time.monotonic() - start >= timeout:
                        raise subprocess.TimeoutExpired(host_cmd, timeout)
                    time.sleep(0.1)
            except (subprocess.TimeoutExpired, KeyboardInterrupt) as error:
                interrupted = error
            finally:
                terminate_process_tree(client_proc)
                terminate_process_tree(host_proc)
                host_reader.join(timeout=5)
                client_reader.join(timeout=5)
                if client_proc.stdout:
                    client_proc.stdout.close()
                if host_proc.stdout:
                    host_proc.stdout.close()
    finally:
        if scratch is not None:
            scratch.cleanup()

    host_text = "".join(host_chunks)
    client_text = "".join(client_chunks)
    if interrupted:
        if isinstance(interrupted, KeyboardInterrupt):
            raise ToolError(f"{label} interrupted; both native processes were stopped.") from interrupted
        raise ToolError(f"{label} timed out after {timeout}s. See {host_log} and {client_log}") from interrupted
    if host_proc.returncode:
        raise ToolError(f"{label} host failed with exit {host_proc.returncode}. See {host_log}")
    if client_proc.returncode:
        raise ToolError(f"{label} client failed with exit {client_proc.returncode}. See {client_log}")
    if error_line_re.search(host_text):
        raise ToolError(f"{label} host logged native errors. See {host_log}")
    if error_line_re.search(client_text):
        raise ToolError(f"{label} client logged native errors. See {client_log}")
    if host_marker not in host_text.splitlines():
        raise ToolError(f"{label} host ended without {host_marker}. See {host_log}")
    if client_marker not in client_text.splitlines():
        raise ToolError(f"{label} client ended without {client_marker}. See {client_log}")
    return host_text, client_text


class _BoundedLogBuffer:
    """In-memory bounded log tail with incremental line-by-line native error detection."""

    def __init__(self, max_chars: int, error_line_re: re.Pattern[str] | None = None) -> None:
        self._max_chars = max(0, int(max_chars))
        self._error_line_re = error_line_re
        self._chunks: deque[str] = deque()
        self._total_chars = 0
        self.saw_error = False

    def append_line(self, line: str) -> None:
        if self._error_line_re is not None and not self.saw_error and self._error_line_re.search(line):
            self.saw_error = True
        if self._max_chars <= 0 or not line:
            return
        if len(line) >= self._max_chars:
            self._chunks.clear()
            self._chunks.append(line[-self._max_chars:])
            self._total_chars = self._max_chars
            return
        self._chunks.append(line)
        self._total_chars += len(line)
        while self._total_chars > self._max_chars and self._chunks:
            dropped = self._chunks.popleft()
            self._total_chars -= len(dropped)

    def text(self) -> str:
        return "".join(self._chunks)


def _start_bounded_log_pump(
    proc: subprocess.Popen[str],
    prefix: str,
    log_buffer: _BoundedLogBuffer,
    fh,
) -> threading.Thread:
    def run_reader() -> None:
        assert proc.stdout is not None
        for line in proc.stdout:
            fh.write(line)
            fh.flush()
            print(f"[{prefix}] {line}", end="", flush=True)
            log_buffer.append_line(line)

    thread = threading.Thread(target=run_reader, daemon=True)
    thread.start()
    return thread


def _was_externally_stopped(root: Path, receipt: dict[str, Any] | None) -> bool:
    if receipt is None:
        return False
    if receipt.get("stop_requested"):
        return True
    try:
        latest = runtime.read_receipt(root)
    except (runtime.OwnershipError, OSError):
        return False
    if latest is None or latest.get("instance") != receipt.get("instance"):
        return True
    return bool(latest.get("stop_requested") or latest.get("status") == "destroyed")


def run_dual_process_session(
    *,
    root: Path,
    environment: dict[str, str],
    timeout: int,
    label: str,
    host_cmd: list[str],
    client_cmd: list[str],
    host_log: Path,
    client_log: Path,
    host_data_dir: Path | None = None,
    client_data_dir: Path | None = None,
    extra_host_env: dict[str, str] | None = None,
    extra_client_env: dict[str, str] | None = None,
    client_delay: float = 0.5,
    error_line_re: re.Pattern[str] | None = None,
    host_prefix: str = "host",
    client_prefix: str = "client",
    popen_fn: Callable[..., Any] | None = None,
    track_runtime: bool = False,
    runtime_kind: str = "run",
    extra_receipt_fields: dict[str, Any] | None = None,
    max_buffer_chars: int = DEFAULT_SESSION_TAIL_CHARS,
) -> tuple[str, str]:
    """Run paired interactive host/client processes with runtime ownership registration and bounded log buffering."""
    if track_runtime and not runtime.supports_owned_receipts():
        raise runtime.OwnershipError(
            "Owned native process receipts currently support Linux/WSL and Windows."
        )
    host_log.parent.mkdir(parents=True, exist_ok=True)
    client_log.parent.mkdir(parents=True, exist_ok=True)
    session_kwargs = {"start_new_session": os.name != "nt"}
    host_buf = _BoundedLogBuffer(max_buffer_chars, error_line_re)
    client_buf = _BoundedLogBuffer(max_buffer_chars, error_line_re)
    interrupted: BaseException | None = None
    first_exited_role: str | None = None
    first_rc: int | None = None
    other_exited_rc: int | None = None
    external_stop = False
    spawner = popen_fn or subprocess.Popen

    host_env = dict(environment)
    client_env = dict(environment)
    if host_data_dir is not None:
        host_data_dir.mkdir(parents=True, exist_ok=True)
        host_env.update(XDG_DATA_HOME=str(host_data_dir), APPDATA=str(host_data_dir))
    if client_data_dir is not None:
        client_data_dir.mkdir(parents=True, exist_ok=True)
        client_env.update(XDG_DATA_HOME=str(client_data_dir), APPDATA=str(client_data_dir))
    if extra_host_env:
        host_env.update(extra_host_env)
    if extra_client_env:
        client_env.update(extra_client_env)

    with host_log.open("w", encoding="utf-8") as hf, client_log.open("w", encoding="utf-8") as cf:
        host_proc = spawner(
            host_cmd,
            cwd=root,
            env=host_env,
            stdout=subprocess.PIPE,
            stderr=subprocess.STDOUT,
            text=True,
            encoding="utf-8",
            errors="replace",
            **session_kwargs,
        )
        host_job = process_tree._WindowsProcessJob.attach(host_proc)
        client_proc = None
        client_job: process_tree._WindowsProcessJob | None = None
        host_reader: threading.Thread | None = None
        client_reader: threading.Thread | None = None
        receipt: dict[str, Any] | None = None
        start = time.monotonic()
        try:
            if track_runtime:
                host_session_id = host_proc.pid if sys.platform.startswith("linux") else None
                meta = {
                    "kind": runtime_kind,
                    "label": label,
                    "session_id": host_session_id,
                    **(extra_receipt_fields or {}),
                }
                receipt = runtime.started(root, host_proc, **meta)

            host_reader = _start_bounded_log_pump(host_proc, host_prefix, host_buf, hf)

            delay_until = start + max(0.0, client_delay)
            while time.monotonic() < delay_until:
                if receipt is not None:
                    receipt = runtime.refresh(root, receipt)
                    if _was_externally_stopped(root, receipt):
                        external_stop = True
                        break
                if process_tree._has_exited_without_reap(host_proc):
                    first_exited_role = "host"
                    first_rc = host_proc.wait(timeout=10)
                    break
                if timeout and time.monotonic() - start >= timeout:
                    raise subprocess.TimeoutExpired(host_cmd, timeout)
                time.sleep(min(0.05, max(0.0, delay_until - time.monotonic())))

            if first_exited_role is None and not external_stop:
                client_proc = spawner(
                    client_cmd,
                    cwd=root,
                    env=client_env,
                    stdout=subprocess.PIPE,
                    stderr=subprocess.STDOUT,
                    text=True,
                    encoding="utf-8",
                    errors="replace",
                    **session_kwargs,
                )
                client_job = process_tree._WindowsProcessJob.attach(client_proc)
                if receipt is not None:
                    try:
                        receipt = runtime.register_child(root, receipt["instance"], client_proc)
                    except runtime.OwnershipError:
                        if _was_externally_stopped(root, receipt):
                            external_stop = True
                        elif process_tree._has_exited_without_reap(host_proc):
                            first_exited_role = "host"
                            first_rc = host_proc.wait(timeout=10)
                        else:
                            raise

                if first_exited_role is None and not external_stop:
                    client_reader = _start_bounded_log_pump(client_proc, client_prefix, client_buf, cf)
                    while True:
                        if receipt is not None:
                            receipt = runtime.refresh(root, receipt)
                            if _was_externally_stopped(root, receipt):
                                external_stop = True
                                break
                        host_exited = process_tree._has_exited_without_reap(host_proc)
                        client_exited = process_tree._has_exited_without_reap(client_proc)
                        if host_exited:
                            first_exited_role = "host"
                            first_rc = host_proc.wait(timeout=10)
                            if client_exited:
                                other_exited_rc = client_proc.wait(timeout=10)
                            break
                        if client_exited:
                            first_exited_role = "client"
                            first_rc = client_proc.wait(timeout=10)
                            if host_exited:
                                other_exited_rc = host_proc.wait(timeout=10)
                            break
                        if timeout and time.monotonic() - start >= timeout:
                            raise subprocess.TimeoutExpired(host_cmd, timeout)
                        time.sleep(0.1)
        except (subprocess.TimeoutExpired, KeyboardInterrupt) as error:
            interrupted = error
        finally:
            if not external_stop and _was_externally_stopped(root, receipt):
                external_stop = True
            try:
                if client_proc is not None:
                    process_tree._stop_owned_process(client_proc, windows_job=client_job)
                process_tree._stop_owned_process(host_proc, receipt=receipt, windows_job=host_job)
                if receipt is not None:
                    process_tree._stop_receipt_children(root, receipt)
                if host_reader is not None:
                    try:
                        host_reader.join(timeout=5)
                    except KeyboardInterrupt:
                        if client_proc is not None:
                            process_tree._force_kill_owned(client_proc, windows_job=client_job)
                        process_tree._force_kill_owned(host_proc, receipt=receipt, windows_job=host_job)
                        raise
                if client_reader is not None:
                    try:
                        client_reader.join(timeout=5)
                    except KeyboardInterrupt:
                        if client_proc is not None:
                            process_tree._force_kill_owned(client_proc, windows_job=client_job)
                        process_tree._force_kill_owned(host_proc, receipt=receipt, windows_job=host_job)
                        raise
            finally:
                try:
                    if client_proc is not None and client_proc.stdout and (client_reader is None or not client_reader.is_alive()):
                        try:
                            client_proc.stdout.close()
                        except (OSError, ValueError):
                            pass
                    if host_proc.stdout and (host_reader is None or not host_reader.is_alive()):
                        try:
                            host_proc.stdout.close()
                        except (OSError, ValueError):
                            pass
                finally:
                    try:
                        if client_job is not None:
                            client_job.close()
                        if host_job is not None:
                            host_job.close()
                    finally:
                        if receipt is not None:
                            runtime.finished(root, receipt)

    host_text = host_buf.text()
    client_text = client_buf.text()
    if interrupted:
        if isinstance(interrupted, KeyboardInterrupt):
            raise ToolError(f"{label} interrupted; both native processes were stopped.") from interrupted
        raise ToolError(f"{label} timed out after {timeout}s. See {host_log} and {client_log}") from interrupted
    if external_stop:
        return host_text, client_text
    if first_exited_role == "host" and first_rc:
        raise ToolError(f"{label} host failed with exit {first_rc}. See {host_log}")
    if first_exited_role == "client" and first_rc:
        raise ToolError(f"{label} client failed with exit {first_rc}. See {client_log}")
    if other_exited_rc:
        peer = "client" if first_exited_role == "host" else "host"
        peer_log = client_log if peer == "client" else host_log
        raise ToolError(f"{label} {peer} failed with exit {other_exited_rc}. See {peer_log}")
    if host_buf.saw_error:
        raise ToolError(f"{label} host logged native errors. See {host_log}")
    if client_buf.saw_error:
        raise ToolError(f"{label} client logged native errors. See {client_log}")
    return host_text, client_text
