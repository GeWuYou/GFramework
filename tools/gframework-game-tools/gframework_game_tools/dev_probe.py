# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Generic isolated Linux Xvfb scripted development-probe runner for Godot hosts."""
from __future__ import annotations

import argparse
from collections.abc import Callable
import inspect
import json
from pathlib import Path
import tempfile
from typing import Any

from . import development
from .toolchain import ToolError

DEFAULT_DEV_PROBE_MARKER = "DEV_PROBE_PASS"


def register_probe_subparser(
    commands: argparse._SubParsersAction,
    *,
    default_resolution: str = "1280x720",
    default_timeout: int = 180,
) -> argparse.ArgumentParser:
    """Register a standard `probe` subcommand on a game `dev.py` argparse subparser group."""
    probe = commands.add_parser(
        "probe",
        help="run a scripted isolated Xvfb dev probe (debug commands, capture, ui-audit, dump-state)",
    )
    source = probe.add_mutually_exclusive_group(required=True)
    source.add_argument("--script", default=None, help="inline semicolon/newline-separated probe script")
    source.add_argument("--script-file", type=Path, default=None, help="path to a probe script file")
    probe.add_argument("--report", type=Path, default=None, help="optional path to write structured JSON report")
    probe.add_argument("--resolution", default=default_resolution, help="viewport WIDTHxHEIGHT for isolated Xvfb capture")
    probe.add_argument("--skip-import", action="store_true", help="skip `godot --editor --import` pre-pass")
    probe.add_argument("--timeout", type=int, default=default_timeout, help="execution timeout in seconds")
    return probe


def build_probe_args(
    script: str | None,
    script_file: Path | None,
    report_path: Path,
) -> list[str]:
    """Build Godot user-args forwarded to GodotDevScriptRunner."""
    if bool(script) == bool(script_file):
        raise ToolError("Specify exactly one of --script or --script-file.")
    args: list[str] = []
    if script is not None:
        if not script.strip():
            raise ToolError("--script must not be empty.")
        args.extend(["--dev-script", script])
    else:
        assert script_file is not None
        resolved_script = script_file.resolve()
        if not resolved_script.is_file():
            raise ToolError(f"Probe script file does not exist: {resolved_script}")
        args.extend(["--dev-script-file", str(resolved_script)])
    args.extend(["--dev-script-report", str(report_path.resolve())])
    return args


def verify_probe_report(report_path: Path) -> dict[str, Any]:
    """Validate structured GodotDevScriptReport JSON (schemaVersion=1, ok=true)."""
    if not report_path.is_file():
        raise ToolError(f"Dev probe report was not created: {report_path}")
    try:
        payload = json.loads(report_path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as error:
        raise ToolError(f"Failed to read dev probe report '{report_path}': {error}") from error
    if not isinstance(payload, dict) or payload.get("schemaVersion") != 1:
        raise ToolError(f"Unexpected dev probe report schema in '{report_path}'.")
    if payload.get("ok") is not True:
        steps = payload.get("steps") or []
        failed = next((s for s in steps if isinstance(s, dict) and not s.get("succeeded")), None)
        detail = f"step {failed.get('index')} ({failed.get('command')}): {failed.get('message')}" if failed else "ok=false"
        raise ToolError(f"Dev probe reported failure: {detail}")
    return payload


def run_dev_probe(
    args: argparse.Namespace,
    *,
    root: Path,
    game_dir: Path,
    dotnet: str,
    environment: dict[str, str],
    native_preflight_fn: Callable,
    native_args_fn: Callable,
    execute_fn: Callable,
    marker: str = DEFAULT_DEV_PROBE_MARKER,
    temp_prefix: str = "dev-probe-",
) -> int:
    """Execute a scripted dev probe under isolated Linux Xvfb + Dummy audio and verify its JSON report."""
    timeout = getattr(args, "timeout", 180)
    if timeout <= 0:
        raise ToolError("--timeout must be a positive integer.")

    binary = native_preflight_fn(environment, dotnet, timeout)
    if not getattr(args, "skip_import", False):
        execute_fn(
            [*native_args_fn(binary, True), "--editor", "--import"],
            environment,
            "godot-import",
            timeout,
            native=True,
            mode="import",
        )

    exec_supports_expected_marker = False
    try:
        sig = inspect.signature(execute_fn)
        exec_supports_expected_marker = (
            "expected_marker" in sig.parameters
            or any(p.kind == inspect.Parameter.VAR_KEYWORD for p in sig.parameters.values())
        )
    except (TypeError, ValueError):
        exec_supports_expected_marker = False

    def probe_exec(argv, env, label, limit, *, native, require_marker=True):
        run_label = f"dev-probe-{args.resolution}"
        if require_marker and exec_supports_expected_marker:
            return execute_fn(
                argv,
                env,
                run_label,
                limit,
                native=native,
                mode="smoke",
                require_marker=True,
                expected_marker=marker,
            )
        output = execute_fn(
            argv,
            env,
            run_label,
            limit,
            native=native,
            mode="smoke",
            require_marker=False,
        )
        if require_marker:
            development.check_marker(output, marker, run_label)
        return output

    user_report: Path | None = args.report
    if user_report is not None:
        report_path = user_report if user_report.is_absolute() else (root / user_report)
        probe_args = build_probe_args(args.script, args.script_file, report_path)
        development.run_isolated_capture(
            binary, environment, args.resolution, probe_args, timeout, game=game_dir, execute=probe_exec,
        )
        payload = verify_probe_report(report_path)
    else:
        with tempfile.TemporaryDirectory(prefix=temp_prefix) as tmp:
            report_path = Path(tmp) / "probe-report.json"
            probe_args = build_probe_args(args.script, args.script_file, report_path)
            development.run_isolated_capture(
                binary, environment, args.resolution, probe_args, timeout, game=game_dir, execute=probe_exec,
            )
            payload = verify_probe_report(report_path)

    print(
        f"Dev probe passed: {payload.get('passedSteps', 0)} step(s) in "
        f"{payload.get('totalDurationMs', 0):.1f}ms ({args.resolution})."
    )
    return 0
