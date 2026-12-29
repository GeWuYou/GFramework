# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Config-driven development, build, smoke, export, and runtime orchestration engine."""
from __future__ import annotations

from contextlib import nullcontext
import json
import os
from pathlib import Path
import re
import signal
import subprocess
import sys
import tempfile
import threading
import time
from typing import Any

from . import development, export as export_mod, gate_cli, runtime, toolchain
from .config_models import ExtraGateConfig, GameToolsConfig
from .toolchain import ToolError

ERROR_LINE = re.compile(r"^(?:SCRIPT ERROR:|ERROR:|Unhandled exception|FATAL:)", re.MULTILINE)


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


def execute(
    cfg: GameToolsConfig,
    argv: list[str],
    env: dict[str, str],
    label: str,
    timeout: int,
    *,
    native: bool = False,
    require_marker: bool = False,
    mode: str | None = None,
    ignore_error_patterns: tuple[re.Pattern[str], ...] = (),
) -> str:
    """Run a child command, tee output to logs_dir, and enforce exit/error/marker contracts."""
    _ = mode
    logs = cfg.resolve_path(cfg.paths.logs_dir)
    logs.mkdir(parents=True, exist_ok=True)
    log_path = logs / f"{label}.log"
    proc = subprocess.run(
        argv,
        cwd=cfg.root,
        env=env,
        stdout=subprocess.PIPE,
        stderr=subprocess.STDOUT,
        text=True,
        encoding="utf-8",
        errors="replace",
        timeout=timeout if timeout > 0 else None,
        check=False,
    )
    log_path.write_text(proc.stdout, encoding="utf-8")
    print(proc.stdout, end="", flush=True)
    if proc.returncode != 0:
        msg = f"{label} failed with exit {proc.returncode}. See {log_path}"
        if native:
            raise development.NativeProcessError(msg, proc.returncode, proc.stdout)
        raise ToolError(msg)
    if native and _has_unexpected_native_error(proc.stdout, ignore_error_patterns):
        raise ToolError(f"{label} logged native errors. See {log_path}")
    if require_marker and cfg.project.smoke_marker:
        development.check_marker(proc.stdout, cfg.project.smoke_marker, label)
    return proc.stdout


def _signal_posix_group(pid: int, sig: int) -> bool:
    try:
        os.killpg(pid, sig)
        return True
    except (ProcessLookupError, OSError):
        return False


def _posix_group_alive(pgid: int) -> bool:
    try:
        os.killpg(pgid, 0)
        return True
    except ProcessLookupError:
        return False
    except PermissionError:
        return True
    except OSError:
        return False


def _run_taskkill(pid: int, *, force: bool) -> bool:
    cmd = ["taskkill", *(["/F"] if force else []), "/T", "/PID", str(pid)]
    try:
        result = subprocess.run(
            cmd,
            stdout=subprocess.DEVNULL,
            stderr=subprocess.DEVNULL,
            check=False,
            timeout=5,
        )
        return result.returncode == 0
    except (OSError, subprocess.TimeoutExpired):
        return False


def _force_kill_owned(proc: subprocess.Popen[str]) -> None:
    if os.name != "nt":
        if not _signal_posix_group(proc.pid, signal.SIGKILL) and proc.poll() is None:
            try:
                proc.kill()
            except OSError:
                pass
    else:
        _run_taskkill(proc.pid, force=True)
        if proc.poll() is None:
            try:
                proc.kill()
            except OSError:
                pass
    try:
        if proc.poll() is None:
            proc.wait(timeout=5)
    except (subprocess.TimeoutExpired, KeyboardInterrupt, OSError):
        pass


def _stop_owned_process(proc: subprocess.Popen[str], *, grace_timeout: float = 5.0) -> None:
    """Terminate and reap the full owned process tree safely, even under repeated interrupts."""
    end = time.monotonic() + max(0.0, grace_timeout)
    if os.name != "nt":
        signaled = _signal_posix_group(proc.pid, signal.SIGTERM)
        if not signaled and proc.poll() is None:
            try:
                proc.terminate()
            except OSError:
                pass
        try:
            if proc.poll() is None:
                proc.wait(timeout=max(0.0, end - time.monotonic()))
            while _posix_group_alive(proc.pid) and time.monotonic() < end:
                time.sleep(0.05)
        except (subprocess.TimeoutExpired, KeyboardInterrupt):
            _force_kill_owned(proc)
            return
        if proc.poll() is None or _posix_group_alive(proc.pid):
            _force_kill_owned(proc)
        return

    graceful_tree = _run_taskkill(proc.pid, force=False)
    if not graceful_tree and proc.poll() is None:
        try:
            proc.terminate()
        except OSError:
            pass
    try:
        if proc.poll() is None:
            proc.wait(timeout=max(0.0, end - time.monotonic()))
    except (subprocess.TimeoutExpired, KeyboardInterrupt):
        _force_kill_owned(proc)
        return
    if proc.poll() is None or not graceful_tree:
        _force_kill_owned(proc)


def _has_exited_without_reap(proc: subprocess.Popen[str]) -> bool:
    """Detect child exit without reaping on POSIX so its PID/session cannot be recycled early."""
    if proc.returncode is not None:
        return True
    if (
        os.name != "nt"
        and hasattr(os, "waitid")
        and hasattr(os, "P_PID")
        and hasattr(os, "WEXITED")
        and hasattr(os, "WNOWAIT")
        and hasattr(os, "WNOHANG")
    ):
        try:
            return os.waitid(os.P_PID, proc.pid, os.WEXITED | os.WNOWAIT | os.WNOHANG) is not None
        except (ChildProcessError, OSError):
            return proc.poll() is not None
    return proc.poll() is not None


def _has_surviving_owned_children(
    proc: subprocess.Popen[str],
    receipt: dict[str, Any] | None,
) -> bool:
    """Return True if any non-leader process remains alive in the receipt or owned POSIX session/group."""
    if receipt is not None:
        try:
            if any(pid != proc.pid for pid in runtime.live_processes(receipt)):
                return True
        except (runtime.OwnershipError, OSError):
            pass
    if os.name != "nt":
        try:
            table = runtime.process_table()
        except (runtime.OwnershipError, OSError):
            return False
        for pid in table:
            if pid == proc.pid:
                continue
            try:
                if os.getsid(pid) == proc.pid or os.getpgid(pid) == proc.pid:
                    return True
            except (ProcessLookupError, PermissionError, OSError):
                continue
    return False


def _stop_receipt_children(cfg: GameToolsConfig, receipt: dict[str, Any] | None) -> None:
    """Stop any remaining receipt-tracked children (for example, detached sub-sessions)."""
    if receipt is None or not isinstance(receipt.get("instance"), str):
        return
    try:
        if runtime.live_processes(receipt):
            runtime.stop(cfg.root, receipt["instance"])
    except (runtime.OwnershipError, OSError):
        pass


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
) -> str:
    """Run an interactive native Godot process with task-owned runtime receipt supervision."""
    logs = cfg.resolve_path(cfg.paths.logs_dir)
    logs.mkdir(parents=True, exist_ok=True)
    log_path = logs / f"{label}.log"
    chunks: list[str] = []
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
        session_id = proc.pid if sys.platform.startswith("linux") else None
        receipt: dict[str, Any] | None = None
        reader: threading.Thread | None = None
        deadline = (time.monotonic() + timeout) if timeout > 0 else None
        timed_out = False
        needs_tree_stop = True
        try:
            receipt = runtime.started(cfg.root, proc, kind=kind, label=label, session_id=session_id)

            def pump() -> None:
                assert proc.stdout is not None
                for line in proc.stdout:
                    chunks.append(line)
                    print(line, end="", flush=True)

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
                if not reader.is_alive() and not _has_surviving_owned_children(proc, receipt):
                    proc.wait(timeout=10)
                    if proc.poll() is not None:
                        needs_tree_stop = False
        finally:
            try:
                if needs_tree_stop or proc.poll() is None:
                    _stop_owned_process(proc)
                    _stop_receipt_children(cfg, receipt)
                if reader is not None:
                    try:
                        reader.join(timeout=5)
                    except KeyboardInterrupt:
                        _force_kill_owned(proc)
                        _stop_receipt_children(cfg, receipt)
                        raise
            finally:
                try:
                    if proc.stdout is not None and (reader is None or not reader.is_alive()):
                        try:
                            proc.stdout.close()
                        except (OSError, ValueError):
                            pass
                finally:
                    if receipt is not None:
                        runtime.finished(cfg.root, receipt)

    output = "".join(chunks)
    log_path.write_text(output, encoding="utf-8")
    if timed_out:
        raise ToolError(f"{label} timed out after {timeout}s. See {log_path}")
    if proc.returncode != 0:
        raise ToolError(f"{label} failed with exit {proc.returncode}. See {log_path}")
    if native and ERROR_LINE.search(output):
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
        mode: str | None = None,
        ignore_error_patterns: tuple[re.Pattern[str], ...] = (),
    ) -> str:
        return execute(
            cfg, argv, env, label, timeout,
            native=native, require_marker=require_marker, mode=mode,
            ignore_error_patterns=ignore_error_patterns,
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
        for extra_proj in cfg.resolve_extra_projects():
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
) -> Path:
    cfg.apply_toolchain_overrides()
    binary = toolchain.godot_binary()
    if runtime.status(cfg.root)["status"] == "running":
        raise ToolError("This checkout already has a running preview; stop it before another native command.")
    run_restore(cfg, "Debug", None, False, timeout, game_only=True, dotnet_env=(dotnet, env))
    cmd = development.dotnet_command(dotnet, "build", cfg.resolve_path(cfg.project.game_csproj), "Debug")
    if rebuild:
        cmd.append("--no-incremental")
    execute(cfg, cmd, env, "native-debug-build", timeout)
    return binary


def run_build(cfg: GameToolsConfig, timeout: int, *, dotnet_env: tuple[str, dict[str, str]] | None = None) -> int:
    """Build the configured .NET solution in Release configuration."""
    dotnet, env = dotnet_env if dotnet_env is not None else _dotnet_env(cfg)
    execute(cfg, development.dotnet_command(dotnet, "build", cfg.resolve_path(cfg.project.solution)), env, "release-build", timeout)
    return 0


def run_test(cfg: GameToolsConfig, timeout: int, *, dotnet_env: tuple[str, dict[str, str]] | None = None) -> int:
    """Execute Python tool tests (when enabled and present) and all C# test projects."""
    dotnet, env = dotnet_env if dotnet_env is not None else _dotnet_env(cfg)
    if cfg.gates.python_tests:
        py_dir = cfg.resolve_path(cfg.paths.python_tests_dir)
        if py_dir.is_dir() and any(py_dir.glob("test_*.py")):
            execute(cfg, [sys.executable, "-B", "-m", "unittest", "discover", "-s", str(py_dir), "-v"], env, "tool-tests", timeout)
    test_projects = cfg.resolve_test_projects()
    if not test_projects:
        raise ToolError(f"No C# test projects matched {cfg.project.tests_csproj!r}.")
    results_dir = cfg.resolve_path(cfg.paths.artifacts_dir) / "tests"
    for proj in test_projects:
        execute(
            cfg,
            [
                *development.dotnet_command(dotnet, "test", proj),
                "--verbosity", "normal",
                "--logger", f"trx;LogFileName={proj.stem}.trx",
                "--results-directory", str(results_dir),
            ],
            env,
            f"test-{proj.stem}",
            timeout,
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
        if cfg.export.verify_clean_output:
            verify_clean_export_output(cfg, output_path)
    return 0


def run_export_smoke(cfg: GameToolsConfig, artifact: Path, timeout: int) -> int:
    """Validate exported layout and run headless opening smoke against the exported artifact."""
    with runtime.session_lock(cfg.root):
        export_mod.verify_export_layout(artifact)
        export_mod.run_export_smoke_impl(
            cfg.root, artifact, timeout,
            execute_fn=_make_execute_callback(cfg),
            error_line_re=ERROR_LINE,
            marker=cfg.project.export_smoke_marker or cfg.project.smoke_marker,
        )
    return 0


def run_game(cfg: GameToolsConfig, *, headless: bool, resolution: str, timeout: int) -> int:
    """Launch an owned foreground game preview under a single checkout session lock."""
    dotnet, env = _dotnet_env(cfg)
    game_dir = cfg.resolve_path(cfg.project.godot_project_dir)
    with runtime.session_lock(cfg.root):
        binary = _native_preflight(cfg, dotnet, env, 300)
        cmd = development.native_args(binary, game_dir, headless, resolution)
        execute_owned(
            cfg, cmd, development.native_environment(env, cfg.root), "godot-run", timeout,
            kind="run", native=True, acquire_lock=False,
        )
    return 0


def run_editor(cfg: GameToolsConfig, *, timeout: int) -> int:
    """Open the configured project in the pinned Godot editor under a single checkout session lock."""
    dotnet, env = _dotnet_env(cfg)
    game_dir = cfg.resolve_path(cfg.project.godot_project_dir)
    with runtime.session_lock(cfg.root):
        binary = _native_preflight(cfg, dotnet, env, 300)
        execute_owned(
            cfg,
            [str(binary), "--path", str(game_dir), "--editor"],
            development.native_environment(env, cfg.root),
            "godot-editor",
            timeout,
            kind="editor",
            acquire_lock=False,
        )
    return 0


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


def run_check(
    cfg: GameToolsConfig,
    *,
    release: bool = False,
    parallel: bool = False,
    gates_only: bool = False,
    timeout: int = 300,
) -> int:
    """Run all enabled built-in gates, configured ``[[gates.extra]]`` hooks, and build/test/smoke pipeline."""
    gate_steps: list[tuple[str, Any]] = []
    if cfg.gates.file_size.enabled:
        gate_steps.append(("check-file-size", lambda: _run_gate_step("check-file-size", lambda: gate_cli.run_check_file_size(cfg, root=cfg.root))))
    if cfg.gates.localization.enabled:
        gate_steps.append(("check-localization", lambda: _run_gate_step("check-localization", lambda: gate_cli.run_check_localization(cfg))))
    if cfg.gates.l10n_hygiene.enabled:
        gate_steps.append(("check-l10n-hygiene", lambda: _run_gate_step("check-l10n-hygiene", lambda: gate_cli.run_check_l10n_hygiene(cfg))))
    if cfg.gates.ui_theme.enabled:
        gate_steps.append(("check-ui-theme", lambda: _run_gate_step("check-ui-theme", lambda: gate_cli.run_check_ui_theme(cfg))))
    if cfg.gates.ui_chrome.enabled:
        gate_steps.append(("check-ui-chrome", lambda: _run_gate_step("check-ui-chrome", lambda: gate_cli.run_check_ui_chrome(cfg))))
    if cfg.gates.ui_layout.enabled:
        gate_steps.append(("check-ui-layout", lambda: _run_gate_step("check-ui-layout", lambda: gate_cli.run_check_ui_layout(cfg))))
    if cfg.gates.audio.enabled:
        gate_steps.append(("check-audio", lambda: _run_gate_step("check-audio", lambda: gate_cli.run_check_audio(cfg))))
    for extra in cfg.gates.extra:
        if extra.release_only and not release:
            continue
        gate_steps.append((f"extra:{extra.name}", lambda g=extra: _run_extra_gate(cfg, g)))

    development.execute_check_steps(gate_steps, parallel=parallel)
    if gates_only:
        return 0

    dotnet_env = _dotnet_env(cfg)
    run_doctor(cfg)
    if release:
        for rid in cfg.export.release_restore_runtimes:
            run_restore(cfg, "ExportRelease", rid, False, timeout, dotnet_env=dotnet_env)
    run_restore(cfg, "Release", None, False, timeout, dotnet_env=dotnet_env)
    run_build(cfg, timeout, dotnet_env=dotnet_env)
    run_test(cfg, timeout, dotnet_env=dotnet_env)
    run_import(cfg, timeout, dotnet_env=dotnet_env)
    run_smoke(cfg, capture=None, capture_dir=None, resolution="1280x720", desktop=False, timeout=timeout, dotnet_env=dotnet_env)
    return 0
