# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Config-driven development, build, smoke, export, and runtime orchestration engine."""
from __future__ import annotations

from collections import deque
from collections.abc import Callable, Iterator, Sequence
from contextlib import contextmanager, nullcontext
import functools
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import threading
import time
from typing import Any

from . import (
    ai_editor,
    audit as audit_mod,
    dev_probe as dev_probe_mod,
    development,
    export as export_mod,
    gate_cli,
    process_tree,
    runtime,
    snapshot as snapshot_mod,
    snapshot_release as snapshot_release_mod,
    test_runners,
    toolchain,
    windows_pe_icon,
)
from .config_models import ExtraGateConfig, GameToolsConfig
from .process_tree import (
    _WindowsProcessJob,
    _find_windows_descendants,
    _force_kill_owned,
    _has_exited_without_reap,
    _has_surviving_owned_children,
    _posix_group_alive,
    _stop_owned_process,
    _stop_receipt_children,
)
from .toolchain import ToolError

ERROR_LINE = re.compile(r"^(?:SCRIPT ERROR:|ERROR:|Unhandled exception|FATAL:)", re.MULTILINE)
MAX_CAPTURED_OUTPUT_CHARS = 512 * 1024
_STDOUT_LOCK = threading.Lock()
_KNOWN_CHECK_STEPS = frozenset({
    "check-file-size",
    "check-localization",
    "check-l10n-hygiene",
    "check-ui-theme",
    "check-ui-chrome",
    "check-ui-layout",
    "check-audio",
    "check-font-glyphs",
    "check-export-hygiene",
    "check-docs",
    "doctor",
    "restore",
    "build",
    "tool-tests",
    "test",
    "import",
    "smoke",
})


def _runtime_platforms(cfg: GameToolsConfig) -> dict[str, str]:
    platforms = {rid: platform for rid, platform in export_mod.EXPORT_PROFILES.values()}
    for rid, preset_name in cfg.export.presets.items():
        if preset_name in export_mod.EXPORT_PROFILES:
            _, platform = export_mod.EXPORT_PROFILES[preset_name]
            platforms[rid] = platform
        elif rid.startswith("osx-"):
            platforms[rid] = "macos"
    return platforms


def _has_unexpected_native_error(
    output: str,
    ignore_error_patterns: tuple[re.Pattern[str], ...] = (),
) -> bool:
    for line in output.splitlines():
        if not ERROR_LINE.search(line):
            continue
        if any(pattern.fullmatch(line.strip()) for pattern in ignore_error_patterns):
            continue
        return True
    return False


def _append_bounded_tail(tail: deque[str], current_chars: int, chunk: str, limit: int) -> int:
    if limit <= 0:
        tail.clear()
        return 0
    if len(chunk) >= limit:
        tail.clear()
        tail.append(chunk[-limit:])
        return limit
    tail.append(chunk)
    current_chars += len(chunk)
    while tail and current_chars > limit:
        overflow = current_chars - limit
        head = tail[0]
        if len(head) <= overflow:
            tail.popleft()
            current_chars -= len(head)
        else:
            tail[0] = head[overflow:]
            current_chars -= overflow
    return current_chars


class _StreamLineScanner:
    """Scan arbitrarily large chunked stdout streams across chunk boundaries with bounded memory."""

    def __init__(
        self,
        *,
        native: bool,
        ignore_error_patterns: tuple[re.Pattern[str], ...],
        expected_marker: str,
    ) -> None:
        self._native = native
        self._ignore_error_patterns = ignore_error_patterns
        self._expected_marker = expected_marker
        self._line_cap = max(4096, len(expected_marker) + 128)
        self._line_buf = ""
        self._line_truncated = False
        self.saw_native_error = False
        self.saw_marker = False

    def _finish_line(self) -> None:
        line = self._line_buf.rstrip("\r")
        truncated = self._line_truncated
        self._line_buf = ""
        self._line_truncated = False
        if self._native and not self.saw_native_error and ERROR_LINE.search(line):
            if not any(pattern.fullmatch(line.strip()) for pattern in self._ignore_error_patterns):
                self.saw_native_error = True
        if self._expected_marker and not truncated and line == self._expected_marker:
            self.saw_marker = True

    def feed(self, chunk: str) -> None:
        start = 0
        while True:
            nl = chunk.find("\n", start)
            if nl == -1:
                piece = chunk[start:]
                if piece and not self._line_truncated:
                    rem = self._line_cap - len(self._line_buf)
                    if len(piece) <= rem:
                        self._line_buf += piece
                    else:
                        self._line_buf += piece[:rem]
                        self._line_truncated = True
                break
            piece = chunk[start:nl]
            if piece and not self._line_truncated:
                rem = self._line_cap - len(self._line_buf)
                if len(piece) <= rem:
                    self._line_buf += piece
                else:
                    self._line_buf += piece[:rem]
                    self._line_truncated = True
            self._finish_line()
            start = nl + 1

    def finalize(self) -> None:
        if self._line_buf or self._line_truncated:
            self._finish_line()


def _is_windows() -> bool:
    return os.name == "nt"


def _is_dotnet_invocation(argv: Sequence[str]) -> bool:
    """Return True when ``argv[0]`` invokes the .NET CLI (which may spawn persistent VBCSCompiler)."""
    return bool(argv) and Path(argv[0]).stem.lower() == "dotnet"


def execute(
    cfg: GameToolsConfig,
    argv: list[str],
    env: dict[str, str],
    label: str,
    timeout: int,
    *,
    native: bool = False,
    require_marker: bool = False,
    expected_marker: str | None = None,
    mode: str | None = None,
    ignore_error_patterns: tuple[re.Pattern[str], ...] = (),
    max_buffer_chars: int = MAX_CAPTURED_OUTPUT_CHARS,
    preserve_build_servers: bool | None = None,
) -> str:
    """Run a child command with process-tree cleanup, chunked log streaming, bounded RAM tail, and contract checks."""
    _ = mode
    logs = cfg.resolve_path(cfg.paths.logs_dir)
    logs.mkdir(parents=True, exist_ok=True)
    log_path = logs / f"{label}.log"
    tail_chunks: deque[str] = deque()
    tail_chars = 0
    resolved_marker = (expected_marker if expected_marker is not None else cfg.project.smoke_marker) if require_marker else ""
    scanner = _StreamLineScanner(
        native=native,
        ignore_error_patterns=ignore_error_patterns,
        expected_marker=resolved_marker,
    )
    preserve_servers = (
        (not native and _is_dotnet_invocation(argv))
        if preserve_build_servers is None
        else preserve_build_servers
    )
    ignore_servers = (not native) and (preserve_build_servers is not False)
    is_win = _is_windows()
    own_pgroup = not is_win
    proc = subprocess.Popen(
        argv,
        cwd=cfg.root,
        env=env,
        stdout=subprocess.PIPE,
        stderr=subprocess.STDOUT,
        text=True,
        encoding="utf-8",
        errors="replace",
        start_new_session=own_pgroup,
    )
    windows_job = None if (preserve_servers or not is_win) else _WindowsProcessJob.attach(proc)
    pseudo_receipt: dict[str, Any] | None = None
    try:
        proc_identity = runtime.process_identity(proc.pid, include_exited=True)
        if proc_identity:
            pseudo_receipt = {"pid": proc.pid, "process_identity": proc_identity}
    except (runtime.OwnershipError, OSError):
        pseudo_receipt = None
    reader: threading.Thread | None = None
    deadline = (time.monotonic() + timeout) if timeout > 0 else None
    timed_out = False
    needs_tree_stop = True
    with log_path.open("w", encoding="utf-8") as log_handle:
        try:
            def pump() -> None:
                nonlocal tail_chars
                assert proc.stdout is not None
                while True:
                    chunk = proc.stdout.read(65536)
                    if not chunk:
                        break
                    log_handle.write(chunk)
                    log_handle.flush()
                    with _STDOUT_LOCK:
                        print(chunk, end="", flush=True)
                    tail_chars = _append_bounded_tail(tail_chunks, tail_chars, chunk, max_buffer_chars)
                    scanner.feed(chunk)
                scanner.finalize()

            reader = threading.Thread(target=pump, daemon=True)
            reader.start()
            while not _has_exited_without_reap(proc):
                if deadline is not None and time.monotonic() >= deadline:
                    timed_out = True
                    break
                time.sleep(0.05)
            if not timed_out:
                reader.join(timeout=1.0)
                if not reader.is_alive():
                    if is_win and preserve_servers:
                        proc.wait(timeout=10)
                        if proc.poll() is not None:
                            needs_tree_stop = False
                    elif not _has_surviving_owned_children(
                        proc,
                        pseudo_receipt,
                        windows_job=windows_job,
                        ignore_build_servers=ignore_servers,
                    ):
                        proc.wait(timeout=10)
                        if proc.poll() is not None:
                            needs_tree_stop = False
        finally:
            try:
                if needs_tree_stop or proc.poll() is None:
                    _stop_owned_process(proc, receipt=pseudo_receipt, windows_job=windows_job)
                if reader is not None:
                    try:
                        reader.join(timeout=5)
                    except KeyboardInterrupt:
                        _force_kill_owned(proc, receipt=pseudo_receipt, windows_job=windows_job)
                        raise
            finally:
                try:
                    if proc.stdout is not None and (reader is None or not reader.is_alive()):
                        try:
                            proc.stdout.close()
                        except (OSError, ValueError):
                            pass
                finally:
                    if windows_job is not None:
                        windows_job.close()

    output = "".join(tail_chunks)
    if timed_out:
        raise ToolError(f"{label} timed out after {timeout}s. See {log_path}")
    if proc.returncode != 0:
        msg = f"{label} failed with exit {proc.returncode}. See {log_path}"
        if native:
            raise development.NativeProcessError(msg, proc.returncode, output)
        raise ToolError(msg)
    if native and scanner.saw_native_error:
        raise ToolError(f"{label} logged native errors. See {log_path}")
    if require_marker and resolved_marker and not scanner.saw_marker:
        raise ToolError(f"{label} ended without {resolved_marker}.")
    return output


def execute_owned(
    cfg: GameToolsConfig,
    argv: list[str],
    env: dict[str, str],
    label: str,
    timeout: int,
    *,
    kind: str,
    native: bool = False,
    acquire_lock: bool = True,
    extra_receipt_fields: dict[str, Any] | None = None,
    max_buffer_chars: int = MAX_CAPTURED_OUTPUT_CHARS,
) -> str:
    """Run an interactive native Godot process with task-owned runtime receipt supervision and bounded streaming."""
    logs = cfg.resolve_path(cfg.paths.logs_dir)
    logs.mkdir(parents=True, exist_ok=True)
    log_path = logs / f"{label}.log"
    tail_chunks: deque[str] = deque()
    tail_chars = 0
    scanner = _StreamLineScanner(native=native, ignore_error_patterns=(), expected_marker="")
    lock_ctx = runtime.session_lock(cfg.root) if acquire_lock else nullcontext()
    with lock_ctx:
        proc = subprocess.Popen(
            argv,
            cwd=cfg.root,
            env=env,
            stdout=subprocess.PIPE,
            stderr=subprocess.STDOUT,
            text=True,
            encoding="utf-8",
            errors="replace",
            start_new_session=(os.name != "nt"),
        )
        windows_job = _WindowsProcessJob.attach(proc)
        session_id = proc.pid if sys.platform.startswith("linux") else None
        receipt: dict[str, Any] | None = None
        reader: threading.Thread | None = None
        deadline = (time.monotonic() + timeout) if timeout > 0 else None
        timed_out = False
        needs_tree_stop = True
        with log_path.open("w", encoding="utf-8") as log_handle:
            try:
                meta = {"kind": kind, "label": label, "session_id": session_id, **(extra_receipt_fields or {})}
                receipt = runtime.started(cfg.root, proc, **meta)

                def pump() -> None:
                    nonlocal tail_chars
                    assert proc.stdout is not None
                    while True:
                        chunk = proc.stdout.read(65536)
                        if not chunk:
                            break
                        log_handle.write(chunk)
                        log_handle.flush()
                        with _STDOUT_LOCK:
                            print(chunk, end="", flush=True)
                        tail_chars = _append_bounded_tail(tail_chunks, tail_chars, chunk, max_buffer_chars)
                        scanner.feed(chunk)
                    scanner.finalize()

                reader = threading.Thread(target=pump, daemon=True)
                reader.start()
                while not _has_exited_without_reap(proc):
                    receipt = runtime.refresh(cfg.root, receipt)
                    if deadline is not None and time.monotonic() >= deadline:
                        timed_out = True
                        break
                    time.sleep(0.2)
                if not timed_out:
                    receipt = runtime.refresh(cfg.root, receipt)
                    reader.join(timeout=1.0)
                    if not reader.is_alive() and not _has_surviving_owned_children(
                        proc, receipt, windows_job=windows_job
                    ):
                        proc.wait(timeout=10)
                        if proc.poll() is not None:
                            needs_tree_stop = False
            finally:
                try:
                    if needs_tree_stop or proc.poll() is None:
                        _stop_owned_process(proc, receipt=receipt, windows_job=windows_job)
                        _stop_receipt_children(cfg.root, receipt)
                    if reader is not None:
                        try:
                            reader.join(timeout=5)
                        except KeyboardInterrupt:
                            _force_kill_owned(proc, receipt=receipt, windows_job=windows_job)
                            _stop_receipt_children(cfg.root, receipt)
                            raise
                finally:
                    try:
                        if proc.stdout is not None and (reader is None or not reader.is_alive()):
                            try:
                                proc.stdout.close()
                            except (OSError, ValueError):
                                pass
                    finally:
                        try:
                            if windows_job is not None:
                                windows_job.close()
                        finally:
                            if receipt is not None:
                                runtime.finished(cfg.root, receipt)

    output = "".join(tail_chunks)
    if timed_out:
        raise ToolError(f"{label} timed out after {timeout}s. See {log_path}")
    if proc.returncode != 0:
        raise ToolError(f"{label} failed with exit {proc.returncode}. See {log_path}")
    if native and scanner.saw_native_error:
        raise ToolError(f"{label} logged native errors. See {log_path}")
    return output


def _make_execute_callback(cfg: GameToolsConfig):
    def _cb(
        argv: list[str],
        env: dict[str, str],
        label: str,
        timeout: int,
        *,
        native: bool = False,
        require_marker: bool = False,
        expected_marker: str | None = None,
        mode: str | None = None,
        ignore_error_patterns: tuple[re.Pattern[str], ...] = (),
        max_buffer_chars: int = MAX_CAPTURED_OUTPUT_CHARS,
    ) -> str:
        return execute(
            cfg, argv, env, label, timeout,
            native=native, require_marker=require_marker, expected_marker=expected_marker,
            mode=mode, ignore_error_patterns=ignore_error_patterns,
            max_buffer_chars=max_buffer_chars,
        )

    return _cb


def find_forbidden_export_artifacts(cfg: GameToolsConfig, root_dir: Path, *, recursive: bool = True) -> list[str]:
    """Return sorted relative POSIX paths of files forbidden in exported release outputs."""
    return export_mod.find_forbidden_export_artifacts(
        root_dir,
        forbidden_suffixes=cfg.export.forbidden_suffixes,
        forbidden_filenames=cfg.export.forbidden_filenames,
        forbidden_rel_suffixes=cfg.export.forbidden_rel_suffixes,
        recursive=recursive,
    )


def verify_clean_export_output(cfg: GameToolsConfig, destination: Path) -> None:
    """Reject exported outputs that leak debug symbols, XML docs, or internal manifests."""
    export_mod.verify_clean_export_output(
        destination,
        forbidden_suffixes=cfg.export.forbidden_suffixes,
        forbidden_filenames=cfg.export.forbidden_filenames,
        forbidden_rel_suffixes=cfg.export.forbidden_rel_suffixes,
    )


def _dotnet_env(cfg: GameToolsConfig) -> tuple[str, dict[str, str]]:
    cfg.apply_toolchain_overrides()
    dotnet, env = toolchain.dotnet_environment(cfg.root)
    development.require_net10_runtime(dotnet, env, cfg.root)
    return dotnet, env


def run_doctor(cfg: GameToolsConfig) -> int:
    """Verify .NET SDK, .NET 10 runtime, Godot binary, and desktop export templates."""
    dotnet, _ = _dotnet_env(cfg)
    binary = toolchain.godot_binary()
    templates_dir = toolchain.export_templates_dir(binary)
    print(json.dumps({
        "sdk": toolchain.SDK_VERSION,
        "dotnet": dotnet,
        "runtime_net10": True,
        "godot": str(binary),
        "godot_version": toolchain.godot_version(binary),
        "templates_dir": str(templates_dir),
        "export_templates_windows": toolchain._templates_ready(
            templates_dir, toolchain.PRESET_REQUIRED_TEMPLATES["Windows Desktop"]
        ),
        "export_templates_linux": toolchain._templates_ready(
            templates_dir, toolchain.PRESET_REQUIRED_TEMPLATES["Linux"]
        ),
    }, indent=2, ensure_ascii=False))
    return 0


def run_bootstrap_tools(cfg: GameToolsConfig) -> int:
    """Install the pinned Godot .NET binary into the user tool cache."""
    cfg.apply_toolchain_overrides()
    print(json.dumps({"godot": str(toolchain.bootstrap()), "version": toolchain.GODOT_VERSION}, ensure_ascii=False))
    return 0


def run_bootstrap_templates(cfg: GameToolsConfig, platform: str, timeout: int) -> int:
    """Install pinned Godot export templates for the selected platform profile."""
    cfg.apply_toolchain_overrides()
    dest = toolchain.bootstrap_templates(platform, timeout, binary=toolchain.godot_binary())
    print(json.dumps({
        "templates_dir": str(dest),
        "version": toolchain.EXPORT_TEMPLATES_VERSION,
        "platform": platform,
    }, ensure_ascii=False))
    return 0


def run_restore(
    cfg: GameToolsConfig,
    configuration: str,
    runtime_id: str | None,
    update_locks: bool,
    timeout: int,
    *,
    game_only: bool = False,
    dotnet_env: tuple[str, dict[str, str]] | None = None,
) -> int:
    """Restore locked NuGet dependency graphs for solution, game, and optional extra projects."""
    dotnet, env = dotnet_env if dotnet_env is not None else _dotnet_env(cfg)
    platforms = _runtime_platforms(cfg)
    exec_cb = _make_execute_callback(cfg)

    if configuration == "ExportRelease" and runtime_id in platforms and not game_only:
        extra_projects = list(cfg.resolve_extra_projects())
        seen_projects = {proj.resolve() for proj in extra_projects}
        for test_proj in cfg.resolve_test_projects():
            test_resolved = test_proj.resolve()
            if test_resolved in seen_projects:
                continue
            if (test_proj.parent / f"packages.{configuration}.{runtime_id}.lock.json").is_file():
                extra_projects.append(test_proj)
                seen_projects.add(test_resolved)
        for extra_proj in extra_projects:
            lockfile = extra_proj.parent / f"packages.{configuration}.{runtime_id}.lock.json"
            if not update_locks and not lockfile.is_file():
                raise ToolError(
                    f"Missing profile lockfile(s): {lockfile}. Generate and review explicitly with: "
                    f"gft restore --configuration {configuration} --runtime {runtime_id} --update-locks"
                )
            extra_args = [
                dotnet, "restore", str(extra_proj),
                f"-p:Configuration={configuration}",
                f"-p:RuntimeIdentifier={runtime_id}",
                "-p:SelfContained=false",
                *(["--force-evaluate", "-p:RestoreLockedMode=false"] if update_locks else
                  ["--locked-mode", "-p:RestoreLockedMode=true"]),
            ]
            execute(cfg, extra_args, env, f"restore-{extra_proj.stem.lower()}-{configuration.lower()}-{runtime_id}", timeout)

    development.restore_profile(
        dotnet, env, configuration, runtime_id, update_locks, timeout,
        solution=cfg.resolve_path(cfg.project.solution),
        game_project=cfg.resolve_path(cfg.project.game_csproj),
        core_project=cfg.resolve_path(cfg.project.core_csproj),
        test_projects=cfg.resolve_test_projects(),
        runtime_platforms=platforms,
        execute=exec_cb,
        game_only=game_only,
    )
    return 0


def _native_preflight(
    cfg: GameToolsConfig,
    dotnet: str,
    env: dict[str, str],
    timeout: int,
    *,
    rebuild: bool = False,
    skip_restore: bool = False,
    skip_analyzers: bool = False,
) -> Path:
    cfg.apply_toolchain_overrides()
    binary = toolchain.godot_binary()
    if runtime.status(cfg.root)["status"] == "running":
        raise ToolError("This checkout already has a running preview; stop it before another native command.")
    if not skip_restore:
        run_restore(cfg, "Debug", None, False, timeout, game_only=True, dotnet_env=(dotnet, env))
    cmd = [
        *development.dotnet_command(dotnet, "build", cfg.resolve_path(cfg.project.game_csproj), "Debug"),
        *development.msbuild_budget_args(cfg.check.max_cpu),
    ]
    if skip_analyzers:
        cmd.extend(["-p:RunAnalyzers=false", "-p:RunAnalyzersDuringBuild=false"])
    if rebuild:
        cmd.append("--no-incremental")
    execute(cfg, cmd, env, "native-debug-build", timeout)
    return binary


def run_build(cfg: GameToolsConfig, timeout: int, *, dotnet_env: tuple[str, dict[str, str]] | None = None) -> int:
    """Build the configured .NET solution in Release configuration with cgroup-aware MSBuild budgeting."""
    dotnet, env = dotnet_env if dotnet_env is not None else _dotnet_env(cfg)
    cmd = [
        *development.dotnet_command(dotnet, "build", cfg.resolve_path(cfg.project.solution)),
        *development.msbuild_budget_args(cfg.check.max_cpu),
    ]
    execute(cfg, cmd, env, "release-build", timeout)
    return 0


def _discover_python_test_files(py_dir: Path) -> list[Path]:
    """Recursively collect ``test_*.py`` files from ``py_dir`` and importable subpackages (matching unittest discover)."""
    if not py_dir.is_dir():
        return []
    found: list[Path] = []

    def _walk(cur: Path) -> None:
        for entry in sorted(cur.iterdir(), key=lambda p: p.name):
            if entry.is_file() and entry.name.startswith("test_") and entry.suffix == ".py":
                found.append(entry)
            elif entry.is_dir() and not entry.name.startswith(".") and entry.name != "__pycache__":
                if (entry / "__init__.py").is_file():
                    _walk(entry)

    _walk(py_dir)
    return found


def _run_py_test_file(
    root: Path,
    py_dir: Path,
    env: dict[str, str],
    test_file: Path,
    timeout: int,
) -> tuple[str, int, str, float]:
    start = time.monotonic()
    rel_name = test_file.relative_to(py_dir).as_posix()
    completed = subprocess.run(
        [
            sys.executable,
            "-B",
            "-m",
            "unittest",
            "discover",
            "-s",
            str(test_file.parent),
            "-t",
            str(py_dir),
            "-p",
            test_file.name,
            "-v",
        ],
        cwd=root,
        env=env,
        stdout=subprocess.PIPE,
        stderr=subprocess.STDOUT,
        text=True,
        encoding="utf-8",
        errors="replace",
        timeout=timeout,
        check=False,
    )
    return rel_name, completed.returncode, completed.stdout or "", time.monotonic() - start


def run_python_tests_parallel(cfg: GameToolsConfig, env: dict[str, str], timeout: int) -> None:
    """Run all configured Python ``test_*.py`` modules (including nested subpackages) concurrently."""
    if not cfg.gates.python_tests:
        return
    py_dir = cfg.resolve_path(cfg.paths.python_tests_dir)
    test_files = _discover_python_test_files(py_dir)
    if not test_files:
        return
    workers = min(4, development.effective_cpu_count(), len(test_files))
    tasks = [
        (path.relative_to(py_dir).as_posix(), functools.partial(_run_py_test_file, cfg.root, py_dir, env, path, timeout))
        for path in test_files
    ]
    results = list(development.run_parallel_tasks(tasks, max_workers=workers).values())
    logs_dir = cfg.resolve_path(cfg.paths.logs_dir)
    logs_dir.mkdir(parents=True, exist_ok=True)
    log_path = logs_dir / "tool-tests.log"
    failed: list[str] = []
    with log_path.open("w", encoding="utf-8") as handle:
        for name, rc, output, elapsed in results:
            handle.write(f"=== {name} (exit={rc}, {elapsed:.2f}s) ===\n")
            handle.write(output)
            if output and not output.endswith("\n"):
                handle.write("\n")
            if rc != 0:
                failed.append(name)
    passed = len(results) - len(failed)
    with _STDOUT_LOCK:
        print(f"[tool-tests] {passed}/{len(results)} module(s) passed in parallel ({workers} workers). See {log_path}", flush=True)
    if failed:
        for name, rc, output, _ in results:
            if rc != 0:
                print(f"--- FAILED {name} (exit={rc}) ---\n{output}", file=sys.stderr, flush=True)
        raise ToolError(f"tool-tests failed in {len(failed)} module(s): {', '.join(failed)}. See {log_path}")


def run_test(
    cfg: GameToolsConfig,
    timeout: int,
    *,
    category: str | None = None,
    test_filter: str | None = None,
    project: Path | None = None,
    out_dir: Path | None = None,
    report_dir_env: str | None = None,
    no_build: bool = True,
    parallel: bool = False,
    verify_trx: bool | None = None,
    skip_python_tests: bool = False,
    dotnet_env: tuple[str, dict[str, str]] | None = None,
) -> int:
    """Execute Python tool tests (when enabled) and C# test projects, verifying TRX executed > 0."""
    dotnet, env = dotnet_env if dotnet_env is not None else _dotnet_env(cfg)
    check_trx = cfg.check.verify_trx_executed if verify_trx is None else verify_trx

    if category is not None:
        if test_filter:
            raise ToolError("Specify either category or test_filter in run_test(), not both.")
        if project is not None:
            resolved_proj = (project if project.is_absolute() else cfg.root / project).resolve()
            if not resolved_proj.is_file():
                raise ToolError(f"Test project not found: {resolved_proj}")
            targets: tuple[Path, ...] = (resolved_proj,)
        else:
            targets = cfg.resolve_test_projects()
        if not targets:
            raise ToolError(f"No C# test projects matched {cfg.project.tests_csproj!r}.")
        exec_cb = _make_execute_callback(cfg)
        for proj in targets:
            test_runners.run_nunit_category_suite(
                cfg.root,
                proj,
                category,
                dotnet,
                env,
                out_dir=out_dir,
                report_dir_env=report_dir_env,
                timeout=timeout,
                no_build=no_build,
                execute_fn=exec_cb,
                label=f"test-{proj.stem}-{category.lower()}",
                require_executed_tests=check_trx,
            )
        return 0

    if cfg.gates.python_tests and not skip_python_tests:
        if parallel:
            run_python_tests_parallel(cfg, env, timeout)
        else:
            py_dir = cfg.resolve_path(cfg.paths.python_tests_dir)
            if _discover_python_test_files(py_dir):
                execute(cfg, [sys.executable, "-B", "-m", "unittest", "discover", "-s", str(py_dir), "-v"], env, "tool-tests", timeout)
    if project is not None:
        resolved_proj = (project if project.is_absolute() else cfg.root / project).resolve()
        if not resolved_proj.is_file():
            raise ToolError(f"Test project not found: {resolved_proj}")
        test_projects: tuple[Path, ...] = (resolved_proj,)
    else:
        test_projects = cfg.resolve_test_projects()
    if not test_projects:
        raise ToolError(f"No C# test projects matched {cfg.project.tests_csproj!r}.")
    results_dir = cfg.resolve_path(cfg.paths.artifacts_dir) / "tests"
    results_dir.mkdir(parents=True, exist_ok=True)
    total_executed = 0
    for proj in test_projects:
        trx_name = f"{proj.stem}.trx"
        trx_path = results_dir / trx_name
        trx_path.unlink(missing_ok=True)
        base_cmd = (
            development.dotnet_command(dotnet, "test", proj)
            if no_build
            else [dotnet, "test", str(proj), "-c", "Release"]
        )
        test_cmd = [
            *base_cmd,
            "--verbosity", "normal",
            "--logger", f"trx;LogFileName={trx_name}",
            "--results-directory", str(results_dir),
        ]
        if test_filter:
            test_cmd.extend(["--filter", test_filter])
        execute(
            cfg,
            test_cmd,
            env,
            f"test-{proj.stem}",
            timeout,
        )
        if check_trx:
            total_executed += test_runners.verify_trx_executed_tests(
                trx_path,
                f"test-{proj.stem}",
                require_nonzero=(not bool(test_filter)),
            )
    if check_trx and test_filter and total_executed <= 0:
        raise ToolError(f"test filter {test_filter!r} executed 0 tests across {len(test_projects)} test project(s).")
    return 0


def run_suite(
    cfg: GameToolsConfig,
    suite_name: str | None,
    *,
    list_only: bool = False,
    as_json: bool = False,
    out_dir: Path | None = None,
    timeout: int | None = None,
    no_build: bool | None = None,
    env_overrides: dict[str, str] | None = None,
    dotnet_env: tuple[str, dict[str, str]] | None = None,
) -> int:
    """Execute or list declarative test/simulation suites configured under ``[suites.<name>]``."""
    if list_only:
        entries = [
            {
                "name": name,
                "description": s.description,
                "category": s.category,
                "filter": s.filter,
                "project": s.project,
                "command": list(s.command),
                "outDir": s.out_dir,
                "timeout": s.timeout,
            }
            for name, s in sorted(cfg.suites.items())
        ]
        if as_json:
            print(json.dumps({"suites": entries}, indent=2, ensure_ascii=False))
        else:
            if not entries:
                print("No [suites.<name>] configured in game_tools.toml.")
            for item in entries:
                mode = (
                    f"category={item['category']}"
                    if item["category"]
                    else (f"filter={item['filter']}" if item["filter"] else "command")
                )
                desc = f" — {item['description']}" if item["description"] else ""
                print(f"{item['name']} ({mode}){desc}")
        return 0

    if not suite_name or not suite_name.strip():
        raise ToolError("run-suite requires a suite name (or pass --list to inspect configured suites).")
    suite = cfg.suites.get(suite_name)
    if suite is None:
        available = ", ".join(sorted(cfg.suites)) or "(none)"
        raise ToolError(f"Unknown suite {suite_name!r}. Configured suites: {available}.")

    effective_timeout = timeout if timeout is not None else suite.timeout
    effective_out: Path | None = (
        out_dir
        if out_dir is not None
        else (Path(suite.out_dir) if suite.out_dir else None)
    )
    if suite.expected_files and effective_out is None:
        raise ToolError(
            f"Suite {suite.name!r} declares expected_files ({', '.join(suite.expected_files)}) "
            "but neither out_dir nor --out-dir was provided."
        )
    merged_env = dict(suite.env)
    if env_overrides:
        merged_env.update(env_overrides)

    if suite.command:
        base_env = dict(os.environ)
        needs_dotnet = any("{dotnet}" in tok for tok in suite.command)
        dotnet_bin = ""
        if needs_dotnet:
            dotnet_bin, dotnet_run_env = dotnet_env if dotnet_env is not None else _dotnet_env(cfg)
            base_env = dict(dotnet_run_env)
        resolved_out: Path | None = None
        contained_expected: list[tuple[str, Path]] = []
        if effective_out is not None:
            resolved_out = (
                effective_out.resolve()
                if effective_out.is_absolute()
                else (cfg.root / effective_out).resolve()
            )
            resolved_out.mkdir(parents=True, exist_ok=True)
            for expected in suite.expected_files:
                norm_exp = expected.replace("\\", "/")
                exp_rel = Path(norm_exp)
                if not norm_exp.strip() or exp_rel.is_absolute() or norm_exp.startswith("/") or ".." in exp_rel.parts:
                    raise ToolError(
                        f"suite-{suite.name} expected_files entry {expected!r} must be a relative path inside {resolved_out}."
                    )
                named_path = resolved_out / exp_rel
                parent_resolved = named_path.parent.resolve()
                if not parent_resolved.is_relative_to(resolved_out):
                    raise ToolError(
                        f"suite-{suite.name} expected_files entry {expected!r} escapes out_dir {resolved_out} via parent symlink."
                    )
                if named_path == resolved_out:
                    raise ToolError(
                        f"suite-{suite.name} expected_files entry {expected!r} must name a file inside out_dir {resolved_out}."
                    )
                contained_expected.append((expected, named_path))
            for _expected, named_path in contained_expected:
                # Unlink the named path itself (never resolve() target) so a symlink removes only the link.
                if named_path.is_symlink() or named_path.is_file():
                    named_path.unlink(missing_ok=True)
            if suite.report_dir_env:
                merged_env[suite.report_dir_env] = str(resolved_out)
        base_env.update(merged_env)
        replacements = {
            "{python}": sys.executable,
            "{dotnet}": dotnet_bin,
            "{root}": str(cfg.root),
            "{out_dir}": str(resolved_out) if resolved_out is not None else "",
        }
        argv: list[str] = []
        for token in suite.command:
            expanded = token
            for placeholder, val in replacements.items():
                expanded = expanded.replace(placeholder, val)
            argv.append(expanded)
        execute(cfg, argv, base_env, f"suite-{suite.name}", effective_timeout)
        if contained_expected:
            missing = [
                name
                for name, named_path in contained_expected
                if not (named_path.is_file() and named_path.resolve().is_relative_to(resolved_out))
            ]
            if missing:
                raise ToolError(
                    f"suite-{suite.name} completed without expected file(s) in {resolved_out}: {', '.join(missing)}"
                )
        return 0

    dotnet, env = dotnet_env if dotnet_env is not None else _dotnet_env(cfg)
    if suite.project:
        proj_path = cfg.resolve_path(suite.project)
        if not proj_path.is_file():
            raise ToolError(f"Suite {suite.name!r} project not found: {proj_path}")
        targets: tuple[Path, ...] = (proj_path,)
    else:
        targets = cfg.resolve_test_projects()
    if not targets:
        raise ToolError(f"No C# test projects matched {cfg.project.tests_csproj!r} for suite {suite.name!r}.")

    effective_no_build = suite.no_build if no_build is None else no_build
    exec_cb = _make_execute_callback(cfg)
    for proj in targets:
        test_runners.run_nunit_category_suite(
            cfg.root,
            proj,
            suite.category,
            dotnet,
            env,
            configuration=suite.configuration,
            filter_expr=suite.filter or None,
            env_overrides=merged_env or None,
            out_dir=effective_out,
            report_dir_env=suite.report_dir_env,
            expected_files=suite.expected_files,
            timeout=effective_timeout,
            no_build=effective_no_build,
            execute_fn=exec_cb,
            label=f"suite-{suite.name}-{proj.stem}",
            require_executed_tests=suite.verify_trx,
        )
    return 0


def run_import(cfg: GameToolsConfig, timeout: int, *, dotnet_env: tuple[str, dict[str, str]] | None = None) -> int:
    """Run headless Godot ``--editor --import`` under checkout session lock."""
    dotnet, env = dotnet_env if dotnet_env is not None else _dotnet_env(cfg)
    game_dir = cfg.resolve_path(cfg.project.godot_project_dir)
    with runtime.session_lock(cfg.root):
        binary = _native_preflight(cfg, dotnet, env, timeout)
        development.run_godot_import(
            binary,
            development.native_environment(env, cfg.root),
            timeout,
            native_args_fn=lambda b, h: development.native_args(b, game_dir, headless=h),
            execute_fn=_make_execute_callback(cfg),
            ignore_error_patterns=(export_mod.EXPORT_DUMMY_TEXTURE_LEAK,),
        )
    return 0


def run_smoke(
    cfg: GameToolsConfig,
    *,
    capture: Path | None,
    capture_dir: Path | None,
    resolution: str,
    desktop: bool,
    timeout: int,
    dotnet_env: tuple[str, dict[str, str]] | None = None,
) -> int:
    """Run headless smoke or isolated Xvfb capture and verify the configured smoke marker."""
    dotnet, env = dotnet_env if dotnet_env is not None else _dotnet_env(cfg)
    game_dir = cfg.resolve_path(cfg.project.godot_project_dir)
    with runtime.session_lock(cfg.root):
        binary = _native_preflight(cfg, dotnet, env, timeout)
        if capture_dir or capture:
            development.parse_resolution(resolution)
            if capture_dir:
                target = capture_dir.expanduser().resolve()
                target.mkdir(parents=True, exist_ok=True)
                capture_args = ["--capture-dir", str(target)]
            else:
                assert capture is not None
                target = capture.expanduser().resolve()
                target.parent.mkdir(parents=True, exist_ok=True)
                capture_args = ["--capture", str(target)]
            if sys.platform.startswith("linux") and not desktop:
                development.run_isolated_capture(
                    binary, env, resolution, capture_args, timeout,
                    game=game_dir, execute=_make_execute_callback(cfg),
                )
            else:
                cmd = [
                    str(binary), "--audio-driver", "Dummy", "--path", str(game_dir),
                    "--resolution", resolution, "--", *capture_args,
                ]
                execute(cfg, cmd, development.native_environment(env, cfg.root), "godot-smoke", timeout, native=True, require_marker=True)
            return 0
        cmd = [*development.native_args(binary, game_dir, headless=True), "--", "--smoke"]
        with tempfile.TemporaryDirectory(prefix=f"{cfg.project.cache_namespace}-smoke-") as scratch:
            isolated = dict(env, XDG_DATA_HOME=scratch, APPDATA=scratch)
            execute(cfg, cmd, isolated, "godot-smoke", timeout, native=True, require_marker=True)
    return 0


def run_export(cfg: GameToolsConfig, args: Any) -> int:
    """Export a configured Godot desktop preset and verify the release output is leak-free."""
    dotnet, env = _dotnet_env(cfg)
    game_dir = cfg.resolve_path(cfg.project.godot_project_dir)
    preset_name, rid = cfg.export.resolve_preset(args.preset)
    if args.output is not None:
        output_path = args.output
    else:
        ext = ".exe" if rid.startswith("win-") else ".x86_64"
        output_path = cfg.resolve_path(cfg.export.default_output_dir) / rid / f"{cfg.project.name}{ext}"

    class _ExportArgs:
        preset = preset_name
        output = output_path
        version_prefix = args.version_prefix
        version_suffix = args.version_suffix
        pe_version = args.pe_version
        informational_version = args.informational_version
        release_build = args.release_build

    with runtime.session_lock(cfg.root):
        export_mod.run_export_command(
            game_dir, _ExportArgs(), dotnet, env, args.timeout,
            native_preflight_fn=lambda e, d, t, rebuild=True: _native_preflight(cfg, d, e, t, rebuild=rebuild),
            native_args_fn=lambda b, h: development.native_args(b, game_dir, headless=h),
            restore_profile_fn=lambda d, e, c, r, u, t: run_restore(cfg, c, r, u, t, dotnet_env=(d, e)),
            execute_fn=_make_execute_callback(cfg),
            runtime_id=rid,
        )
        pe_icon_override = getattr(args, "pe_icon", None)
        pe_icon_dry_run = bool(getattr(args, "pe_icon_dry_run", False))
        skip_pe_icon = bool(getattr(args, "skip_pe_icon", False))
        icon_spec = pe_icon_override if pe_icon_override is not None else cfg.export.windows_pe_icon
        is_windows_exe = rid.startswith("win-") or output_path.suffix.lower() == ".exe"
        if is_windows_exe and icon_spec and not skip_pe_icon:
            resolved_ico = windows_pe_icon.resolve_icon_path(
                cfg.root, cfg.project.godot_project_dir, icon_spec
            )
            windows_pe_icon.stamp_windows_pe_icon(
                output_path,
                resolved_ico,
                rcedit_bin=cfg.export.windows_pe_icon_rcedit,
                required_ico_sizes=cfg.export.windows_pe_icon_required_sizes,
                dry_run=pe_icon_dry_run,
                on_missing_rcedit=cfg.export.windows_pe_icon_on_missing,
                timeout=min(args.timeout, 120) if args.timeout else 60,
            )
        if cfg.export.verify_clean_output:
            verify_clean_export_output(cfg, output_path)
    return 0


def run_export_smoke(cfg: GameToolsConfig, artifact: Path, timeout: int) -> int:
    """Validate exported layout and run headless opening smoke against the exported artifact."""
    marker = (cfg.project.export_smoke_marker or cfg.project.smoke_marker).strip()
    if not marker:
        raise ToolError(
            "Export opening smoke requires a non-empty marker "
            "(configure [project].export_smoke_marker or [project].smoke_marker)."
        )
    with runtime.session_lock(cfg.root):
        export_mod.verify_export_layout(artifact)
        export_mod.run_export_smoke_impl(
            cfg.root, artifact, timeout,
            execute_fn=_make_execute_callback(cfg),
            error_line_re=ERROR_LINE,
            marker=marker,
        )
    return 0


@contextmanager
def _steam_mock_context(
    cfg: GameToolsConfig,
    *,
    enabled: bool,
    mock_dir: Path | None,
    host_steam_id: int,
    client_steam_id: int,
    host_user: str,
    client_user: str,
    require_distinct_ids: bool = True,
) -> Iterator[tuple[Path | None, dict[str, str], dict[str, str]]]:
    if not enabled:
        yield None, {}, {}
        return
    if host_steam_id <= 0:
        raise ToolError(f"--host-steam-id must be a positive 64-bit integer (got {host_steam_id}).")
    if require_distinct_ids:
        if client_steam_id <= 0:
            raise ToolError(f"--client-steam-id must be a positive 64-bit integer (got {client_steam_id}).")
        if host_steam_id == client_steam_id:
            raise ToolError(
                f"--host-steam-id and --client-steam-id must be distinct in dual-process --steam-mock mode (both {host_steam_id})."
            )
    if mock_dir is not None:
        resolved = mock_dir.expanduser().resolve()
        resolved.mkdir(parents=True, exist_ok=True)
        yield (
            resolved,
            test_runners.build_steam_mock_env(mock_dir=resolved, user=host_user, steam_id=host_steam_id),
            test_runners.build_steam_mock_env(mock_dir=resolved, user=client_user, steam_id=client_steam_id),
        )
        return
    with tempfile.TemporaryDirectory(prefix=f"{cfg.project.cache_namespace}-steam-mock-") as scratch:
        resolved = Path(scratch)
        yield (
            resolved,
            test_runners.build_steam_mock_env(mock_dir=resolved, user=host_user, steam_id=host_steam_id),
            test_runners.build_steam_mock_env(mock_dir=resolved, user=client_user, steam_id=client_steam_id),
        )


def _expand_peer_args(
    raw_args: Sequence[str],
    *,
    port: int,
    mock_dir: Path | None,
) -> list[str]:
    mock_str = str(mock_dir) if mock_dir is not None else ""
    return [arg.replace("{port}", str(port)).replace("{steam_mock_dir}", mock_str) for arg in raw_args]


def run_game(
    cfg: GameToolsConfig,
    *,
    headless: bool,
    resolution: str,
    timeout: int,
    coop: bool = False,
    port: int = 0,
    steam_mock: bool = False,
    steam_mock_dir: Path | None = None,
    host_args: tuple[str, ...] = (),
    client_args: tuple[str, ...] = (),
    host_position: str | None = None,
    client_position: str | None = None,
    client_delay: float = 0.5,
    host_steam_id: int = test_runners.DEFAULT_STEAM_MOCK_HOST_ID,
    client_steam_id: int = test_runners.DEFAULT_STEAM_MOCK_CLIENT_ID,
    host_user: str = test_runners.DEFAULT_STEAM_MOCK_HOST_USER,
    client_user: str = test_runners.DEFAULT_STEAM_MOCK_CLIENT_USER,
) -> int:
    """Launch an owned foreground game preview (or paired dual-window ``--coop`` session)."""
    dotnet, env = _dotnet_env(cfg)
    game_dir = cfg.resolve_path(cfg.project.godot_project_dir)
    if not coop:
        with runtime.session_lock(cfg.root), _steam_mock_context(
            cfg,
            enabled=steam_mock,
            mock_dir=steam_mock_dir,
            host_steam_id=host_steam_id,
            client_steam_id=client_steam_id,
            host_user=host_user,
            client_user=client_user,
            require_distinct_ids=False,
        ) as (resolved_mock_dir, extra_host_env, _):
            binary = _native_preflight(cfg, dotnet, env, 300)
            cmd = development.native_args(binary, game_dir, headless, resolution)
            run_env = development.native_environment(env, cfg.root)
            if steam_mock and resolved_mock_dir is not None:
                user_args = test_runners.build_steam_mock_args(
                    (),
                    mock_dir=resolved_mock_dir,
                    user=host_user,
                    steam_id=host_steam_id,
                )
                cmd = [*cmd, "--", *user_args]
                run_env.update(extra_host_env)
            execute_owned(
                cfg, cmd, run_env, "godot-run", timeout,
                kind="run", native=True, acquire_lock=False,
            )
        return 0

    host_pos, client_pos = test_runners.compute_coop_window_positions(
        resolution,
        host_position=host_position,
        client_position=client_position,
    )
    chosen_port = port if port > 0 else test_runners.allocate_udp_port()
    logs_dir = cfg.resolve_path(cfg.paths.logs_dir)
    coop_data_root = cfg.root / ".local" / "user-data-coop"
    with runtime.session_lock(cfg.root), _steam_mock_context(
        cfg,
        enabled=steam_mock,
        mock_dir=steam_mock_dir,
        host_steam_id=host_steam_id,
        client_steam_id=client_steam_id,
        host_user=host_user,
        client_user=client_user,
        require_distinct_ids=True,
    ) as (resolved_mock_dir, extra_host_env, extra_client_env):
        binary = _native_preflight(cfg, dotnet, env, 300)
        host_base = development.native_args(binary, game_dir, headless, resolution)
        client_base = development.native_args(binary, game_dir, headless, resolution)
        if not headless:
            host_base.extend(["--position", host_pos])
            client_base.extend(["--position", client_pos])
        eff_host = _expand_peer_args(
            host_args or ("--coop-host", "--port", str(chosen_port)),
            port=chosen_port,
            mock_dir=resolved_mock_dir,
        )
        eff_client = _expand_peer_args(
            client_args or ("--coop-client", "--port", str(chosen_port)),
            port=chosen_port,
            mock_dir=resolved_mock_dir,
        )
        if steam_mock and resolved_mock_dir is not None:
            eff_host = test_runners.build_steam_mock_args(
                eff_host,
                mock_dir=resolved_mock_dir,
                user=host_user,
                steam_id=host_steam_id,
            )
            eff_client = test_runners.build_steam_mock_args(
                eff_client,
                mock_dir=resolved_mock_dir,
                user=client_user,
                steam_id=client_steam_id,
            )
        test_runners.run_dual_process_session(
            root=cfg.root,
            environment=env,
            timeout=timeout,
            label="godot-run-coop",
            host_cmd=[*host_base, "--", *eff_host],
            client_cmd=[*client_base, "--", *eff_client],
            host_log=logs_dir / "godot-coop-host.log",
            client_log=logs_dir / "godot-coop-client.log",
            host_data_dir=coop_data_root / "host",
            client_data_dir=coop_data_root / "client",
            extra_host_env=extra_host_env or None,
            extra_client_env=extra_client_env or None,
            client_delay=client_delay,
            error_line_re=ERROR_LINE,
            track_runtime=runtime.supports_owned_receipts(),
            runtime_kind="run",
            extra_receipt_fields={"mode": "coop"},
            max_buffer_chars=MAX_CAPTURED_OUTPUT_CHARS,
        )
    return 0


def run_editor(
    cfg: GameToolsConfig,
    *,
    timeout: int,
    ai: bool = False,
    http_port: int | None = None,
    ws_port: int | None = None,
    mcp_server_name: str | None = None,
) -> int:
    """Open the configured project in the pinned Godot editor (optionally with isolated AI bridge)."""
    dotnet, env = _dotnet_env(cfg)
    game_dir = cfg.resolve_path(cfg.project.godot_project_dir)
    with runtime.session_lock(cfg.root):
        binary = _native_preflight(cfg, dotnet, env, 300)
        native_env = development.native_environment(env, cfg.root)
        if not ai:
            execute_owned(
                cfg,
                [str(binary), "--path", str(game_dir), "--editor"],
                native_env,
                "godot-editor",
                timeout,
                kind="editor",
                acquire_lock=False,
            )
            return 0

        ai_editor.ensure_install(cfg.root, timeout or 600, game_subdir=cfg.project.godot_project_dir)
        pair = ai_editor.choose_ports(cfg.root, http_port, ws_port)
        ai_editor.configure(
            cfg.root,
            pair,
            mcp_server_name=mcp_server_name or f"{cfg.project.cache_namespace}-godot",
        )
        ai_editor.enable(cfg.root, game_subdir=cfg.project.godot_project_dir)
        try:
            execute_owned(
                cfg,
                [str(binary), "--path", str(game_dir), "--editor"],
                ai_editor.environment(cfg.root, native_env),
                "godot-editor-ai",
                timeout,
                kind="editor",
                acquire_lock=False,
                extra_receipt_fields={"mode": "ai", "ai_ports": pair},
            )
        finally:
            ai_editor.cleanup(cfg.root, game_subdir=cfg.project.godot_project_dir)
    return 0


def run_audit(
    cfg: GameToolsConfig,
    *,
    out_dir: Path | None = None,
    resolution: str = "1280x720",
    capture_flag: str = "--newbie-audit-capture",
    expected_pngs: tuple[str, ...] = (),
    title: str = "UI Readability Audit Report",
    fail_on_errors: bool = True,
    timeout: int = 180,
) -> int:
    """Capture UI readability audit screens inside isolated Linux Xvfb and verify audit_manifest.json."""
    dotnet, env = _dotnet_env(cfg)
    game_dir = cfg.resolve_path(cfg.project.godot_project_dir)
    resolved_out = out_dir if out_dir is not None else (cfg.resolve_path(cfg.paths.artifacts_dir) / "audit")
    with runtime.session_lock(cfg.root):
        binary = _native_preflight(cfg, dotnet, env, timeout)
        audit_mod.run_ui_audit(
            binary,
            development.native_environment(env, cfg.root),
            root=cfg.root,
            game_dir=game_dir,
            resolution=resolution,
            out_dir=resolved_out,
            timeout=timeout,
            expected_pngs=expected_pngs,
            capture_flag=capture_flag,
            title=title,
            fail_on_errors=fail_on_errors,
            execute_fn=_make_execute_callback(cfg),
        )
    return 0


def run_dev_probe(cfg: GameToolsConfig, args: Any) -> int:
    """Execute a scripted isolated Xvfb dev probe and verify its structured JSON report."""
    dotnet, env = _dotnet_env(cfg)
    game_dir = cfg.resolve_path(cfg.project.godot_project_dir)
    marker = getattr(args, "marker", None) or dev_probe_mod.DEFAULT_DEV_PROBE_MARKER
    with runtime.session_lock(cfg.root):
        return dev_probe_mod.run_dev_probe(
            args,
            root=cfg.root,
            game_dir=game_dir,
            dotnet=dotnet,
            environment=development.native_environment(env, cfg.root),
            native_preflight_fn=lambda e, d, t: _native_preflight(cfg, d, e, t),
            native_args_fn=lambda b, h: development.native_args(b, game_dir, headless=h),
            execute_fn=_make_execute_callback(cfg),
            marker=marker,
            temp_prefix=f"{cfg.project.cache_namespace}-probe-",
        )


def run_net_smoke(
    cfg: GameToolsConfig,
    *,
    host_args: tuple[str, ...] = (),
    client_args: tuple[str, ...] = (),
    host_marker: str = "",
    client_marker: str = "",
    port: int = 0,
    resolution: str = "1280x720",
    timeout: int = 180,
    steam_mock: bool = False,
    steam_mock_dir: Path | None = None,
    host_steam_id: int = test_runners.DEFAULT_STEAM_MOCK_HOST_ID,
    client_steam_id: int = test_runners.DEFAULT_STEAM_MOCK_CLIENT_ID,
    host_user: str = test_runners.DEFAULT_STEAM_MOCK_HOST_USER,
    client_user: str = test_runners.DEFAULT_STEAM_MOCK_CLIENT_USER,
) -> int:
    """Run paired headless host/client networking smoke processes (optionally with Steam loopback mock)."""
    dotnet, env = _dotnet_env(cfg)
    game_dir = cfg.resolve_path(cfg.project.godot_project_dir)
    logs_dir = cfg.resolve_path(cfg.paths.logs_dir)
    chosen_port = port if port > 0 else test_runners.allocate_udp_port()
    eff_host_marker = host_marker or cfg.project.smoke_marker or "NET_SMOKE_HOST_PASS"
    eff_client_marker = client_marker or cfg.project.smoke_marker or "NET_SMOKE_CLIENT_PASS"
    with runtime.session_lock(cfg.root), _steam_mock_context(
        cfg,
        enabled=steam_mock,
        mock_dir=steam_mock_dir,
        host_steam_id=host_steam_id,
        client_steam_id=client_steam_id,
        host_user=host_user,
        client_user=client_user,
        require_distinct_ids=True,
    ) as (resolved_mock_dir, extra_host_env, extra_client_env):
        eff_host_args = _expand_peer_args(
            host_args or ("--net-smoke-host", "--port", str(chosen_port)),
            port=chosen_port,
            mock_dir=resolved_mock_dir,
        )
        eff_client_args = _expand_peer_args(
            client_args or ("--net-smoke-client", "--port", str(chosen_port)),
            port=chosen_port,
            mock_dir=resolved_mock_dir,
        )
        if steam_mock and resolved_mock_dir is not None:
            eff_host_args = test_runners.build_steam_mock_args(
                eff_host_args,
                mock_dir=resolved_mock_dir,
                user=host_user,
                steam_id=host_steam_id,
            )
            eff_client_args = test_runners.build_steam_mock_args(
                eff_client_args,
                mock_dir=resolved_mock_dir,
                user=client_user,
                steam_id=client_steam_id,
            )
        binary = _native_preflight(cfg, dotnet, env, timeout)
        base_cmd = development.native_args(binary, game_dir, headless=True, resolution=resolution)
        test_runners.run_dual_process_smoke(
            root=cfg.root,
            environment=env,
            timeout=timeout,
            label="net-smoke",
            host_cmd=[*base_cmd, "--", *eff_host_args],
            client_cmd=[*base_cmd, "--", *eff_client_args],
            host_log=logs_dir / "net-smoke-host.log",
            client_log=logs_dir / "net-smoke-client.log",
            host_marker=eff_host_marker,
            client_marker=eff_client_marker,
            error_line_re=ERROR_LINE,
            extra_host_env=extra_host_env or None,
            extra_client_env=extra_client_env or None,
        )
    return 0


def run_snapshot(
    cfg: GameToolsConfig,
    argv: list[str],
    *,
    app_name: str | None = None,
    exe_name: str | None = None,
    preset_name: str | None = None,
    platform_slug: str = "win-x64",
) -> int:
    """Invoke snapshot packaging, artifact upload/pruning, or Gitea release publication."""
    resolved_app = app_name or cfg.project.name
    resolved_exe = exe_name or f"{resolved_app}.exe"
    resolved_preset = preset_name or cfg.export.presets.get(platform_slug, "Windows Desktop")
    snap_cfg = snapshot_mod.SnapshotConfig(
        app_name=resolved_app,
        exe_name=resolved_exe,
        preset_name=resolved_preset,
        platform_slug=platform_slug,
    )
    return snapshot_release_mod.snapshot_cli_main(cfg.root, snap_cfg, argv)


def run_runtime_command(
    cfg: GameToolsConfig,
    action: str,
    *,
    confirm_instance: str | None = None,
    dry_run: bool = False,
) -> int:
    """Execute checkout-scoped runtime bind/status/stop/destroy operations."""
    if action == "runtime-bind":
        payload = runtime.bind(cfg.root)
    elif action == "runtime-status":
        payload = runtime.status(cfg.root)
    elif action == "runtime-stop":
        payload = runtime.stop(cfg.root, confirm_instance, dry_run)
    elif action == "runtime-destroy":
        payload = runtime.destroy(cfg.root, confirm_instance, dry_run)
    else:
        raise ToolError(f"Unsupported runtime action: {action}")
    print(json.dumps(payload, ensure_ascii=False))
    return 0


def _run_extra_gate(cfg: GameToolsConfig, gate: ExtraGateConfig) -> None:
    resolved_argv = [
        arg.replace("{python}", sys.executable).replace("{root}", str(cfg.root))
        for arg in gate.command
    ]
    safe_label = re.sub(r"[^a-zA-Z0-9._-]+", "-", gate.name).strip("-") or "extra"
    execute(cfg, resolved_argv, dict(os.environ), f"extra-{safe_label}", gate.timeout)


def _run_gate_step(name: str, fn) -> None:
    rc = fn()
    if rc != 0:
        raise ToolError(f"Gate '{name}' failed with exit code {rc}.")


def _record_timing(timings: dict[str, float], lock: threading.Lock, name: str, fn) -> Any:
    start = time.monotonic()
    try:
        return fn()
    finally:
        with lock:
            timings[name] = time.monotonic() - start


def _resolve_release_test_dll(proj: Path) -> Path | None:
    release_dir = proj.parent / "bin" / "Release"
    if not release_dir.is_dir():
        return None
    for candidate in sorted(release_dir.rglob(f"{proj.stem}.dll")):
        if candidate.parent.parent == release_dir:
            return candidate
    return None


def _build_gate_step_runner(
    cfg: GameToolsConfig,
    gate_name: str,
    in_process_fn: Callable[[], int],
    *,
    use_subprocess: bool,
    timeout: int,
) -> Callable[[], None]:
    config_file = cfg.config_path
    if use_subprocess and config_file is not None and config_file.is_file():
        argv = [
            sys.executable,
            "-B",
            "-c",
            "import sys; from gframework_game_tools.cli import main; raise SystemExit(main(sys.argv[1:]))",
            "--config",
            str(config_file),
            "--root",
            str(cfg.root),
            gate_name,
        ]
        pkg_root = str(Path(__file__).resolve().parent.parent)

        def _run_subprocess() -> None:
            env = dict(os.environ)
            existing_py = env.get("PYTHONPATH", "")
            if pkg_root not in existing_py.split(os.pathsep):
                env["PYTHONPATH"] = pkg_root + (os.pathsep + existing_py if existing_py else "")
            execute(cfg, argv, env, gate_name, timeout)

        return _run_subprocess
    return lambda: _run_gate_step(gate_name, in_process_fn)


def _run_release_tests_vstest(
    cfg: GameToolsConfig,
    dotnet: str,
    env: dict[str, str],
    timeout: int,
    *,
    test_filter: str | None = None,
) -> None:
    test_projects = cfg.resolve_test_projects()
    if not test_projects:
        raise ToolError(f"No C# test projects matched {cfg.project.tests_csproj!r}.")
    dlls: list[Path] = []
    for proj in test_projects:
        dll = _resolve_release_test_dll(proj)
        if dll is None:
            # Fallback to per-project dotnet test when built Release DLLs are not under standard bin/Release/<tfm>/.
            run_test(cfg, timeout, test_filter=test_filter, skip_python_tests=True, dotnet_env=(dotnet, env))
            return
        dlls.append(dll)

    results_dir = cfg.resolve_path(cfg.paths.artifacts_dir) / "tests"
    results_dir.mkdir(parents=True, exist_ok=True)
    trx_name = "vstest-results.trx"
    trx_path = results_dir / trx_name
    trx_path.unlink(missing_ok=True)
    workers = min(4, max(2, development.effective_cpu_count() // 2))
    cmd = [
        dotnet,
        "vstest",
        *[str(dll) for dll in dlls],
        f"--logger:trx;LogFileName={trx_name}",
        f"--ResultsDirectory:{results_dir}",
        "--logger:console;verbosity=minimal",
    ]
    if test_filter:
        cmd.append(f"--TestCaseFilter:{test_filter}")
    cmd.extend([
        "--",
        f"NUnit.NumberOfTestWorkers={workers}",
    ])
    execute(cfg, cmd, env, "rule-tests", timeout)
    if cfg.check.verify_trx_executed:
        test_runners.verify_trx_executed_tests(trx_path, "rule-tests")


def _parse_step_selector(
    cfg: GameToolsConfig,
    only: tuple[str, ...],
    skip: tuple[str, ...],
    fast: bool,
) -> tuple[set[str] | None, set[str]]:
    known = set(_KNOWN_CHECK_STEPS) | {f"extra:{e.name}" for e in cfg.gates.extra}
    only_set: set[str] | None = None
    if only:
        unknown_only = sorted(s for s in only if s not in known)
        if unknown_only:
            raise ToolError(f"Unknown --only check step(s): {', '.join(unknown_only)}. Valid steps: {', '.join(sorted(known))}.")
        only_set = set(only)
    skip_set = set(skip)
    if skip_set:
        unknown_skip = sorted(s for s in skip_set if s not in known)
        if unknown_skip:
            raise ToolError(f"Unknown --skip check step(s): {', '.join(unknown_skip)}. Valid steps: {', '.join(sorted(known))}.")
    if fast:
        for step in cfg.check.fast_skip_steps:
            if only_set is None or step not in only_set:
                skip_set.add(step)
    return only_set, skip_set


def _step_selected(name: str, only_set: set[str] | None, skip_set: set[str]) -> bool:
    if name in skip_set:
        return False
    if only_set is not None and name not in only_set:
        return False
    return True


def run_check(
    cfg: GameToolsConfig,
    *,
    release: bool = False,
    parallel: bool | None = None,
    gates_only: bool = False,
    fast: bool = False,
    only: tuple[str, ...] = (),
    skip: tuple[str, ...] = (),
    timeout: int = 300,
    test_filter: str | None = None,
    smoke_variants: Sequence[tuple[str, Sequence[str]]] | None = None,
    smoke_engine_args: Sequence[str] = (),
    post_import_tasks: Sequence[tuple[str, Callable[[Path, dict[str, str]], Any]]] = (),
) -> int:
    """Run enabled gates, extra hooks, and build/test/import/smoke (sequential or cgroup-aware 3-phase DAG)."""
    use_parallel = cfg.check.parallel if parallel is None else parallel
    only_set, skip_set = _parse_step_selector(cfg, only, skip, fast)

    gate_steps: list[tuple[str, Any]] = []
    if cfg.gates.file_size.enabled and _step_selected("check-file-size", only_set, skip_set):
        gate_steps.append(("check-file-size", _build_gate_step_runner(cfg, "check-file-size", lambda: gate_cli.run_check_file_size(cfg, root=cfg.root), use_subprocess=use_parallel, timeout=timeout)))
    if cfg.gates.localization.enabled and _step_selected("check-localization", only_set, skip_set):
        gate_steps.append(("check-localization", _build_gate_step_runner(cfg, "check-localization", lambda: gate_cli.run_check_localization(cfg), use_subprocess=use_parallel, timeout=timeout)))
    if cfg.gates.l10n_hygiene.enabled and _step_selected("check-l10n-hygiene", only_set, skip_set):
        gate_steps.append(("check-l10n-hygiene", _build_gate_step_runner(cfg, "check-l10n-hygiene", lambda: gate_cli.run_check_l10n_hygiene(cfg), use_subprocess=use_parallel, timeout=timeout)))
    if cfg.gates.ui_theme.enabled and _step_selected("check-ui-theme", only_set, skip_set):
        gate_steps.append(("check-ui-theme", _build_gate_step_runner(cfg, "check-ui-theme", lambda: gate_cli.run_check_ui_theme(cfg), use_subprocess=use_parallel, timeout=timeout)))
    if cfg.gates.ui_chrome.enabled and _step_selected("check-ui-chrome", only_set, skip_set):
        gate_steps.append(("check-ui-chrome", _build_gate_step_runner(cfg, "check-ui-chrome", lambda: gate_cli.run_check_ui_chrome(cfg), use_subprocess=use_parallel, timeout=timeout)))
    if cfg.gates.ui_layout.enabled and _step_selected("check-ui-layout", only_set, skip_set):
        gate_steps.append(("check-ui-layout", _build_gate_step_runner(cfg, "check-ui-layout", lambda: gate_cli.run_check_ui_layout(cfg), use_subprocess=use_parallel, timeout=timeout)))
    if cfg.gates.audio.enabled and _step_selected("check-audio", only_set, skip_set):
        gate_steps.append(("check-audio", _build_gate_step_runner(cfg, "check-audio", lambda: gate_cli.run_check_audio(cfg), use_subprocess=use_parallel, timeout=timeout)))
    if cfg.gates.font_glyphs.enabled and _step_selected("check-font-glyphs", only_set, skip_set):
        gate_steps.append(("check-font-glyphs", _build_gate_step_runner(cfg, "check-font-glyphs", lambda: gate_cli.run_check_font_glyphs(cfg, root=cfg.root), use_subprocess=use_parallel, timeout=timeout)))
    if cfg.gates.export_hygiene.enabled and _step_selected("check-export-hygiene", only_set, skip_set):
        gate_steps.append(("check-export-hygiene", _build_gate_step_runner(cfg, "check-export-hygiene", lambda: gate_cli.run_check_export_hygiene(cfg, root=cfg.root), use_subprocess=use_parallel, timeout=timeout)))
    if cfg.gates.docs.enabled and _step_selected("check-docs", only_set, skip_set):
        gate_steps.append(("check-docs", _build_gate_step_runner(cfg, "check-docs", lambda: gate_cli.run_check_docs(cfg, root=cfg.root), use_subprocess=use_parallel, timeout=timeout)))

    post_restore_steps: list[tuple[str, Any]] = []
    for extra in cfg.gates.extra:
        if extra.release_only and not release:
            continue
        step_key = f"extra:{extra.name}"
        if not _step_selected(step_key, only_set, skip_set):
            continue
        step = (step_key, lambda g=extra: _run_extra_gate(cfg, g))
        if extra.after_restore:
            post_restore_steps.append(step)
        else:
            gate_steps.append(step)

    if gates_only:
        development.execute_check_steps(gate_steps, parallel=use_parallel)
        return 0

    want_doctor = _step_selected("doctor", only_set, skip_set)
    want_restore = _step_selected("restore", only_set, skip_set)
    want_build = _step_selected("build", only_set, skip_set)
    want_tool_tests = _step_selected("tool-tests", only_set, skip_set)
    want_test = _step_selected("test", only_set, skip_set)
    want_import = _step_selected("import", only_set, skip_set)
    want_smoke = _step_selected("smoke", only_set, skip_set)
    has_post_import = bool(post_import_tasks)
    need_native = want_import or want_smoke or has_post_import
    need_dotnet = any((want_doctor, want_restore, want_build, want_test, need_native))

    if not use_parallel:
        development.execute_check_steps(gate_steps, parallel=False)
        if not need_dotnet:
            if post_restore_steps:
                development.execute_check_steps(post_restore_steps, parallel=False)
            if want_tool_tests and cfg.gates.python_tests:
                py_dir = cfg.resolve_path(cfg.paths.python_tests_dir)
                if _discover_python_test_files(py_dir):
                    execute(cfg, [sys.executable, "-B", "-m", "unittest", "discover", "-s", str(py_dir), "-v"], dict(os.environ), "tool-tests", timeout)
            return 0
        dotnet_env = _dotnet_env(cfg)
        if want_doctor:
            run_doctor(cfg)
        if want_restore:
            if release:
                for rid in cfg.export.release_restore_runtimes:
                    run_restore(cfg, "ExportRelease", rid, False, timeout, dotnet_env=dotnet_env)
            run_restore(cfg, "Release", None, False, timeout, dotnet_env=dotnet_env)
        if post_restore_steps:
            development.execute_check_steps(post_restore_steps, parallel=False)
        if want_build:
            run_build(cfg, timeout, dotnet_env=dotnet_env)
        if want_test:
            run_test(cfg, timeout, test_filter=test_filter, skip_python_tests=(not want_tool_tests), dotnet_env=dotnet_env)
        elif want_tool_tests and cfg.gates.python_tests:
            py_dir = cfg.resolve_path(cfg.paths.python_tests_dir)
            if _discover_python_test_files(py_dir):
                execute(cfg, [sys.executable, "-B", "-m", "unittest", "discover", "-s", str(py_dir), "-v"], dotnet_env[1], "tool-tests", timeout)
        if want_import:
            run_import(cfg, timeout, dotnet_env=dotnet_env)
        if want_smoke and smoke_variants is None and not smoke_engine_args:
            run_smoke(cfg, capture=None, capture_dir=None, resolution="1280x720", desktop=False, timeout=timeout, dotnet_env=dotnet_env)
        elif want_smoke or has_post_import:
            game_dir = cfg.resolve_path(cfg.project.godot_project_dir)
            native_env = development.native_environment(dotnet_env[1], cfg.root)
            with runtime.session_lock(cfg.root):
                binary = _native_preflight(
                    cfg,
                    dotnet_env[0],
                    dotnet_env[1],
                    timeout,
                    skip_restore=want_restore,
                    skip_analyzers=(want_build and cfg.check.skip_analyzers_on_debug_preflight),
                )
                if want_smoke:
                    variants = tuple(smoke_variants) if smoke_variants is not None else (("godot-smoke", ("--smoke",)),)
                    for smoke_label, user_args in variants:
                        cmd = [*development.native_args(binary, game_dir, headless=True), *smoke_engine_args, "--", *user_args]
                        with tempfile.TemporaryDirectory(prefix=f"{cfg.project.cache_namespace}-smoke-") as scratch:
                            isolated = dict(native_env, XDG_DATA_HOME=scratch, APPDATA=scratch)
                            execute(cfg, cmd, isolated, smoke_label, timeout, native=True, require_marker=True)
                for _task_name, task_fn in post_import_tasks:
                    task_fn(binary, native_env)
            return 0
        if has_post_import:
            game_dir = cfg.resolve_path(cfg.project.godot_project_dir)
            native_env = development.native_environment(dotnet_env[1], cfg.root)
            with runtime.session_lock(cfg.root):
                binary = _native_preflight(
                    cfg,
                    dotnet_env[0],
                    dotnet_env[1],
                    timeout,
                    skip_restore=want_restore,
                    skip_analyzers=(want_build and cfg.check.skip_analyzers_on_debug_preflight),
                )
                for _task_name, task_fn in post_import_tasks:
                    task_fn(binary, native_env)
        return 0

    # Cgroup-aware 3-phase parallel DAG execution
    total_start = time.monotonic()
    timings: dict[str, float] = {}
    tlock = threading.Lock()
    dotnet_env = _dotnet_env(cfg) if need_dotnet else None

    def _phase1_build_chain() -> None:
        if want_restore:
            assert dotnet_env is not None
            if release:
                for rid in cfg.export.release_restore_runtimes:
                    _record_timing(
                        timings, tlock, f"restore-export-{rid}",
                        lambda r=rid: run_restore(cfg, "ExportRelease", r, False, timeout, dotnet_env=dotnet_env),
                    )
            _record_timing(
                timings, tlock, "restore-release",
                lambda: run_restore(cfg, "Release", None, False, timeout, dotnet_env=dotnet_env),
            )
        if post_restore_steps:
            for name, fn in post_restore_steps:
                _record_timing(timings, tlock, name, fn)
        if want_build:
            assert dotnet_env is not None
            _record_timing(timings, tlock, "release-build", lambda: run_build(cfg, timeout, dotnet_env=dotnet_env))
        if need_native and want_restore:
            assert dotnet_env is not None
            _record_timing(
                timings, tlock, "restore-debug-game",
                lambda: run_restore(cfg, "Debug", None, False, timeout, game_only=True, dotnet_env=dotnet_env),
            )

    # Phase 1: overlap pre-restore static gates & doctor with restore/Release build/Debug restore chain.
    phase1_tasks: list[tuple[str, Any]] = [
        (name, (lambda n=name, f=fn: _record_timing(timings, tlock, n, f)))
        for name, fn in gate_steps
    ]
    if want_doctor:
        phase1_tasks.append(("doctor", lambda: _record_timing(timings, tlock, "doctor", lambda: run_doctor(cfg))))
    if want_restore or post_restore_steps or want_build:
        phase1_tasks.append(("build-chain", _phase1_build_chain))
    phase1_workers = min(max(2, development.effective_cpu_count()), max(1, len(phase1_tasks)), 6)
    if phase1_tasks:
        development.run_parallel_tasks(phase1_tasks, max_workers=phase1_workers)

    # Phase 2: single Debug native preflight overlapped with parallel Python tool tests.
    phase2_tasks: list[tuple[str, Any]] = []
    if need_native:
        assert dotnet_env is not None

        def _single_debug_preflight() -> Path:
            with runtime.session_lock(cfg.root):
                return _native_preflight(
                    cfg,
                    dotnet_env[0],
                    dotnet_env[1],
                    timeout,
                    skip_restore=want_restore,
                    skip_analyzers=(want_build and cfg.check.skip_analyzers_on_debug_preflight),
                )

        phase2_tasks.append(("native-debug-build", lambda: _record_timing(timings, tlock, "native-debug-build", _single_debug_preflight)))
    if want_tool_tests and cfg.gates.python_tests:
        py_env = dotnet_env[1] if dotnet_env is not None else dict(os.environ)
        phase2_tasks.append(("tool-tests", lambda: _record_timing(timings, tlock, "tool-tests", lambda: run_python_tests_parallel(cfg, py_env, timeout))))

    phase2_results = development.run_parallel_tasks(phase2_tasks, max_workers=max(1, len(phase2_tasks))) if phase2_tasks else {}
    binary: Path | None = phase2_results.get("native-debug-build")

    # Phase 3: overlap Release vstest with godot-import -> parallel smoke variants & post-import hooks.
    phase3_tasks: list[tuple[str, Any]] = []
    if want_test:
        assert dotnet_env is not None
        phase3_tasks.append(
            ("rule-tests", lambda: _record_timing(timings, tlock, "rule-tests", lambda: _run_release_tests_vstest(cfg, dotnet_env[0], dotnet_env[1], timeout, test_filter=test_filter)))
        )
    if need_native:
        assert dotnet_env is not None and binary is not None
        game_dir = cfg.resolve_path(cfg.project.godot_project_dir)
        native_env = development.native_environment(dotnet_env[1], cfg.root)
        exec_cb = _make_execute_callback(cfg)

        def _native_suite() -> None:
            with runtime.session_lock(cfg.root):
                if want_import:
                    _record_timing(
                        timings, tlock, "godot-import",
                        lambda: development.run_godot_import(
                            binary,
                            native_env,
                            timeout,
                            native_args_fn=lambda b, h: development.native_args(b, game_dir, headless=h),
                            execute_fn=exec_cb,
                            ignore_error_patterns=(export_mod.EXPORT_DUMMY_TEXTURE_LEAK,),
                        ),
                    )
                post_import_list: list[tuple[str, Any]] = []
                if want_smoke:
                    variants = tuple(smoke_variants) if smoke_variants is not None else (("godot-smoke", ("--smoke",)),)
                    for smoke_label, user_args in variants:
                        def _make_smoke_runner(lbl: str, uargs: tuple[str, ...]) -> Callable[[], None]:
                            def _run_headless_smoke() -> None:
                                cmd = [
                                    *development.native_args(binary, game_dir, headless=True),
                                    *smoke_engine_args,
                                    "--",
                                    *uargs,
                                ]
                                with tempfile.TemporaryDirectory(prefix=f"{cfg.project.cache_namespace}-smoke-") as scratch:
                                    isolated = dict(native_env, XDG_DATA_HOME=scratch, APPDATA=scratch)
                                    execute(cfg, cmd, isolated, lbl, timeout, native=True, require_marker=True)

                            return lambda: _record_timing(timings, tlock, lbl, _run_headless_smoke)

                        post_import_list.append((smoke_label, _make_smoke_runner(smoke_label, tuple(user_args))))
                for task_name, task_fn in post_import_tasks:
                    post_import_list.append(
                        (task_name, lambda n=task_name, f=task_fn: _record_timing(timings, tlock, n, lambda: f(binary, native_env)))
                    )
                if len(post_import_list) == 1:
                    post_import_list[0][1]()
                elif len(post_import_list) > 1:
                    post_workers = min(max(2, development.effective_cpu_count() - (1 if want_test else 0)), len(post_import_list))
                    development.run_parallel_tasks(post_import_list, max_workers=post_workers)

        phase3_tasks.append(("native-suite", _native_suite))

    if phase3_tasks:
        development.run_parallel_tasks(phase3_tasks, max_workers=min(2, len(phase3_tasks)))

    total_elapsed = time.monotonic() - total_start
    ordered = ", ".join(f"{k}={v:.1f}s" for k, v in sorted(timings.items()))
    with _STDOUT_LOCK:
        print(f"[check --parallel] Completed in {total_elapsed:.1f}s ({ordered})", flush=True)
    return 0
