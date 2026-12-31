# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Shared NUnit category test runners and dual-process headless networking smoke orchestration."""
from __future__ import annotations

from collections.abc import Callable
import os
from pathlib import Path
import re
import signal
import socket
import subprocess
import tempfile
import threading
import time
import xml.etree.ElementTree as ET

from . import development
from .toolchain import ToolError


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
