# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Project-independent restore profiles, command arguments and silent capture."""
from __future__ import annotations

import re
import shutil
import subprocess
import tempfile
from pathlib import Path
from collections.abc import Callable
from .toolchain import ToolError

RESOLUTION_RE = re.compile(r"^(?P<w>[1-9][0-9]{2,4})x(?P<h>[1-9][0-9]{2,4})$")
DESKTOP_ENV_KEYS = ("DISPLAY", "XAUTHORITY", "WAYLAND_DISPLAY", "WAYLAND_SOCKET", "DBUS_SESSION_BUS_ADDRESS")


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
    xvfb = shutil.which("xvfb-run")
    if not xvfb:
        raise ToolError(
            "xvfb-run is required for non-intrusive Linux captures so no desktop/WSLg window pops up. "
            "Install xvfb or pass --desktop only with explicit user approval."
        )
    width, height = parse_resolution(resolution)
    screen = f"{max(width, 1920)}x{max(height, 1080)}x24"
    with tempfile.TemporaryDirectory(prefix="game-xvfb-") as runtime_dir:
        runtime_path = Path(runtime_dir)
        data_dir = runtime_path / "data"
        config_dir = runtime_path / "config"
        data_dir.mkdir(parents=True, exist_ok=True)
        config_dir.mkdir(parents=True, exist_ok=True)

        isolated = dict(env)
        for key in DESKTOP_ENV_KEYS:
            isolated.pop(key, None)
        isolated.update(
            XDG_RUNTIME_DIR=str(runtime_path),
            XDG_DATA_HOME=str(data_dir),
            XDG_CONFIG_HOME=str(config_dir),
            APPDATA=str(data_dir),
            PULSE_SERVER=f"unix:{runtime_path / 'no-pulse'}",
        )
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
