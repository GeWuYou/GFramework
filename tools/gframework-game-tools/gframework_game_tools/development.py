# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Project-independent restore profiles, command arguments and silent capture."""
from __future__ import annotations

from concurrent.futures import ThreadPoolExecutor, as_completed
from contextlib import contextmanager
import os
from typing import Any, TypeVar
import re
import shutil
import subprocess
import tempfile
from pathlib import Path
from collections.abc import Callable, Iterator, Sequence
from .toolchain import ToolError

TResult = TypeVar("TResult")

RESOLUTION_RE = re.compile(r"^(?P<w>[1-9][0-9]{2,4})x(?P<h>[1-9][0-9]{2,4})$")
DESKTOP_ENV_KEYS = ("DISPLAY", "XAUTHORITY", "WAYLAND_DISPLAY", "WAYLAND_SOCKET", "DBUS_SESSION_BUS_ADDRESS")


def effective_cpu_count(*, cgroup_root: Path = Path("/sys/fs/cgroup")) -> int:
    """Return Linux cgroup v2/v1 CPU quota ceiling when present, else host logical CPU count."""
    host = max(1, os.cpu_count() or 2)
    quota_cpus: int | None = None
    try:
        raw = (cgroup_root / "cpu.max").read_text(encoding="utf-8").strip().split()
        if len(raw) == 2 and raw[0] != "max":
            quota, period = int(raw[0]), int(raw[1])
            if quota > 0 and period > 0:
                quota_cpus = max(1, (quota + period - 1) // period)
    except (OSError, ValueError):
        pass
    if quota_cpus is None:
        try:
            quota = int((cgroup_root / "cpu" / "cpu.cfs_quota_us").read_text(encoding="utf-8").strip())
            period = int((cgroup_root / "cpu" / "cpu.cfs_period_us").read_text(encoding="utf-8").strip())
            if quota > 0 and period > 0:
                quota_cpus = max(1, (quota + period - 1) // period)
        except (OSError, ValueError):
            pass
    return min(host, quota_cpus) if quota_cpus is not None else host


def msbuild_budget_args(max_cpu: int | None = None) -> list[str]:
    """Bound MSBuild parallel nodes and disable node reuse to avoid container CPU over-subscription."""
    budget = max_cpu if max_cpu is not None else min(4, effective_cpu_count())
    return [f"-m:{max(1, budget)}", "-nodeReuse:false"]


def require_net10_runtime(dotnet: str, env: dict[str, str], root: Path) -> None:
    runtimes = subprocess.run([dotnet, "--list-runtimes"], cwd=root, env=env, capture_output=True,
                              text=True, timeout=20, check=True).stdout
    if not any(line.startswith("Microsoft.NETCore.App 10.") for line in runtimes.splitlines()):
        raise ToolError("A .NET 10 runtime is required alongside .NET SDK 10.")


def native_environment(environment: dict[str, str], root: Path) -> dict[str, str]:
    data = root / ".local" / "user-data"
    data.mkdir(parents=True, exist_ok=True)
    return dict(environment, XDG_DATA_HOME=str(data), APPDATA=str(data))


def dotnet_command(dotnet: str, command: str, project: Path, configuration: str = "Release") -> list[str]:
    if command not in ("build", "test"):
        raise ToolError("Expected build or test")
    return [dotnet, command, str(project), "-c", configuration, "--no-restore",
            *([] if command == "build" else ["--no-build"])]


def native_args(binary: Path, game: Path, headless: bool, resolution: str | None = None) -> list[str]:
    args = [str(binary), "--path", str(game)]
    if headless:
        args.extend(["--headless", "--audio-driver", "Dummy"])
    if resolution:
        parse_resolution(resolution)
        args.extend(["--resolution", resolution])
    return args


def check_marker(output: str, marker: str, label: str) -> None:
    if marker not in output.splitlines():
        raise ToolError(f"{label} ended without {marker}.")


def parse_resolution(resolution: str) -> tuple[int, int]:
    match = RESOLUTION_RE.fullmatch(resolution)
    if not match:
        raise ToolError("Resolution must be WIDTHxHEIGHT, for example 1440x810.")
    return int(match.group("w")), int(match.group("h"))


def run_isolated_capture(
    binary: Path,
    env: dict[str, str],
    resolution: str,
    capture_args: list[str],
    timeout: int,
    *, game: Path, execute: Callable,
) -> None:
    """Render and capture inside an isolated Linux Xvfb display without touching WSLg/desktop windows or audio."""
    width, height = parse_resolution(resolution)
    screen = f"{max(width, 1920)}x{max(height, 1080)}x24"
    with isolated_xvfb_env(env, error_message=(
        "xvfb-run is required for non-intrusive Linux captures so no desktop/WSLg window pops up. "
        "Install xvfb or pass --desktop only with explicit user approval."
    )) as (xvfb, isolated):
        cmd = [
            xvfb, "-a", "-s", f"-screen 0 {screen} -nolisten tcp",
            str(binary), "--display-driver", "x11", "--audio-driver", "Dummy",
            "--path", str(game), "--resolution", resolution, "--", *capture_args,
        ]
        execute(cmd, isolated, "godot-smoke", timeout, native=True, require_marker=True)


def restore_profile(dotnet: str, environment: dict[str, str], configuration: str,
                    runtime_id: str | None, update_locks: bool, timeout: int,
                    *, solution: Path, game_project: Path, core_project: Path,
                    test_projects: tuple[Path, ...], runtime_platforms: dict[str, str], execute: Callable, game_only: bool = False) -> None:
    """Restore one explicit dependency graph, never silently unlocking a profile.

    Godot's Debug graph includes editor assemblies; export graphs also vary by
    target RID. The project properties select their independent lockfile paths.
    """
    if (configuration == "ExportRelease") != (runtime_id is not None):
        raise ToolError("ExportRelease requires an explicit desktop --runtime; runtime profiles require ExportRelease.")
    if runtime_id is not None and runtime_id not in runtime_platforms:
        raise ToolError("Unsupported export runtime.")
    target = game_project if game_only or runtime_id else solution
    filename = "packages.lock.json" if configuration == "Debug" and not runtime_id else (
        f"packages.{configuration}.{runtime_id}.lock.json" if runtime_id else f"packages.{configuration}.lock.json")
    projects = [game_project, core_project]
    if target == solution:
        projects.extend(test_projects)
    if not update_locks:
        missing = [str(project.parent / filename) for project in projects if not (project.parent / filename).is_file()]
        if missing:
            command = f"python3 scripts/dev.py restore --configuration {configuration}"
            if runtime_id:
                command += f" --runtime {runtime_id}"
            raise ToolError("Missing profile lockfile(s): " + ", ".join(missing) +
                            f". Generate and review explicitly with: {command} --update-locks")
    arguments = [dotnet, "restore", str(target), f"-p:Configuration={configuration}"]
    if runtime_id:
        arguments += [f"-p:RuntimeIdentifier={runtime_id}", f"-p:GodotTargetPlatform={runtime_platforms[runtime_id]}"]
    arguments += (["--force-evaluate", "-p:RestoreLockedMode=false"] if update_locks else
                  ["--locked-mode", "-p:RestoreLockedMode=true"])
    label = "restore-" + configuration.lower() + ("-" + runtime_id if runtime_id else "")
    execute(arguments, environment, label, timeout)


MONO_IMPORT_TEARDOWN_MARKER = "_instance_binding_reference_callback (modules/mono/csharp_script.cpp:1258)"


class NativeProcessError(ToolError):
    """Bind an unsuccessful exit to its captured output, even during concurrent imports."""

    def __init__(self, message: str, returncode: int, output: str):
        super().__init__(message)
        self.returncode = returncode
        self.output = output


def run_godot_import(
    binary: Path,
    environment: dict[str, str],
    timeout: int,
    *,
    native_args_fn: Callable,
    execute_fn: Callable,
    ignore_error_patterns: tuple[re.Pattern[str], ...] = (),
    **metadata,
) -> str:
    """Run headless Godot `--editor --import` with a single retry on the Mono `-6` teardown race."""
    argv = [*native_args_fn(binary, True), "--editor", "--import"]
    kw: dict[str, Any] = dict(native=True, **metadata)
    if ignore_error_patterns:
        kw["ignore_error_patterns"] = ignore_error_patterns
    try:
        return execute_fn(argv, environment, "godot-import", timeout, **kw)
    except NativeProcessError as error:
        if (error.returncode != -6 or "loading_editor_layout" not in error.output
                or MONO_IMPORT_TEARDOWN_MARKER not in error.output):
            raise
        return execute_fn(argv, environment, "godot-import", timeout, **kw)


@contextmanager
def isolated_xvfb_env(
    environment: dict[str, str],
    *,
    prefix: str = "game-xvfb-",
    error_message: str = "xvfb-run is required for isolated Linux rendering.",
) -> Iterator[tuple[str, dict[str, str]]]:
    """Prepare a desktop-isolated Xvfb runtime environment and yield `(xvfb_path, isolated_env)`."""
    xvfb = shutil.which("xvfb-run")
    if not xvfb:
        raise ToolError(error_message)
    with tempfile.TemporaryDirectory(prefix=prefix) as runtime_dir:
        runtime_path = Path(runtime_dir)
        data_dir = runtime_path / "data"
        config_dir = runtime_path / "config"
        data_dir.mkdir(parents=True, exist_ok=True)
        config_dir.mkdir(parents=True, exist_ok=True)
        isolated = dict(environment)
        for key in DESKTOP_ENV_KEYS:
            isolated.pop(key, None)
        isolated.update(
            XDG_RUNTIME_DIR=str(runtime_path),
            XDG_DATA_HOME=str(data_dir),
            XDG_CONFIG_HOME=str(config_dir),
            APPDATA=str(data_dir),
            PULSE_SERVER=f"unix:{runtime_path / 'no-pulse'}",
        )
        yield xvfb, isolated


def verify_invalid_launch(
    binary: Path,
    environment: dict[str, str],
    timeout: int,
    *,
    native_args_fn: Callable,
    execute_fn: Callable,
    cases: tuple[tuple[str, ...], ...],
    rejection_marker: str,
    success_marker: str,
    expected_exit: int = 2,
) -> None:
    """Exercise malformed launches in real, silent Godot before any successful smoke."""
    with tempfile.TemporaryDirectory(prefix="game-invalid-") as scratch:
        isolated = dict(environment, HOME=scratch, USERPROFILE=scratch, XDG_DATA_HOME=scratch,
                        XDG_CONFIG_HOME=scratch, APPDATA=scratch, LOCALAPPDATA=scratch)
        for index, args in enumerate(cases):
            output = execute_fn(
                [*native_args_fn(binary, True), "--", *args],
                isolated,
                f"launch-invalid-{index}",
                min(20, timeout),
                native=True,
                mode="smoke",
                expected_exit=expected_exit,
            )
            if rejection_marker not in output or success_marker in output:
                raise ToolError(f"Expected launch rejection for {args}")
            if any(Path(scratch).rglob("*.json")):
                raise ToolError(f"Invalid launch wrote user data for {args}")


def run_parallel_tasks(
    tasks: Sequence[tuple[str, Callable[[], TResult]]],
    *,
    max_workers: int | None = None,
    fail_fast: bool = False,
) -> dict[str, TResult]:
    """Execute independent named tasks concurrently and return results in input order."""
    if not tasks:
        return {}
    seen: set[str] = set()
    for name, _ in tasks:
        if not name or name in seen:
            raise ValueError(f"Task names must be non-empty and unique (got {name!r}).")
        seen.add(name)
    if max_workers is not None and max_workers < 1:
        raise ValueError(f"max_workers must be >= 1 (got {max_workers}).")

    workers = min(len(tasks), max_workers) if max_workers is not None else min(len(tasks), 4)
    results: dict[str, TResult] = {}
    errors: dict[str, Exception] = {}

    with ThreadPoolExecutor(max_workers=workers) as pool:
        future_map = {pool.submit(fn): name for name, fn in tasks}
        for future in as_completed(future_map):
            name = future_map[future]
            try:
                results[name] = future.result()
            except Exception as exc:
                errors[name] = exc
                if fail_fast:
                    for pending in future_map:
                        pending.cancel()
                    raise ToolError(f"Task '{name}' failed: {exc}") from exc

    if errors:
        ordered_errors = [f"{name}: {errors[name]}" for name, _ in tasks if name in errors]
        raise ToolError("Parallel task execution failed:\n- " + "\n- ".join(ordered_errors))

    return {name: results[name] for name, _ in tasks}


def execute_check_steps(
    steps: Sequence[tuple[str, Callable[[], Any]]],
    *,
    parallel: bool = False,
    max_workers: int | None = None,
) -> dict[str, Any]:
    """Run independent validation steps sequentially or concurrently when ``parallel=True``."""
    if parallel:
        return run_parallel_tasks(steps, max_workers=max_workers, fail_fast=False)
    results: dict[str, Any] = {}
    for name, fn in steps:
        results[name] = fn()
    return results
