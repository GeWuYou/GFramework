# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Regression tests for v2.0.0 lock boundaries, child reaping, custom presets, config flags, and remote auto-tagging."""
from __future__ import annotations

from contextlib import contextmanager, redirect_stderr, redirect_stdout
import io
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import time
import unittest
from unittest import mock
from urllib.error import HTTPError

from gframework_game_tools import auto_tag_cli, cli, config, dev_cli, export as export_mod, gate_cli, runtime, toolchain


def _run_cli(argv: list[str]) -> tuple[int, str, str]:
    out = io.StringIO()
    err = io.StringIO()
    with redirect_stdout(out), redirect_stderr(err):
        rc = cli.main(argv)
    return rc, out.getvalue(), err.getvalue()


def _init_git_repo(root: Path) -> None:
    subprocess.run(["git", "init", "-q", "-b", "main"], cwd=root, check=True)
    subprocess.run(["git", "config", "user.name", "Test User"], cwd=root, check=True)
    subprocess.run(["git", "config", "user.email", "test@example.com"], cwd=root, check=True)


def _git_commit(root: Path, rel_path: str, content: str, message: str) -> str:
    target = root / rel_path
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_text(content, encoding="utf-8")
    subprocess.run(["git", "add", rel_path], cwd=root, check=True)
    subprocess.run(["git", "commit", "-q", "-m", message], cwd=root, check=True)
    return subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=root, text=True).strip()


class LockAndProcessLifecycleTests(unittest.TestCase):
    def test_run_game_and_run_editor_hold_single_session_lock_across_preflight(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)

            for fn_name, invoke in (
                ("run_game", lambda: dev_cli.run_game(cfg, headless=True, resolution="1280x720", timeout=5)),
                ("run_editor", lambda: dev_cli.run_editor(cfg, timeout=5)),
            ):
                events: list[str] = []

                @contextmanager
                def fake_lock(_root: Path):
                    events.append("lock_enter")
                    try:
                        yield
                    finally:
                        events.append("lock_exit")

                def fake_preflight(*_a, **_kw) -> Path:
                    events.append("preflight")
                    return Path("/fake/godot")

                def fake_owned(*_a, **kw) -> str:
                    events.append(f"owned:acquire_lock={kw.get('acquire_lock')}")
                    return ""

                with (
                    mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})),
                    mock.patch.object(runtime, "session_lock", side_effect=fake_lock),
                    mock.patch.object(dev_cli, "_native_preflight", side_effect=fake_preflight),
                    mock.patch.object(dev_cli, "execute_owned", side_effect=fake_owned),
                ):
                    rc = invoke()
                self.assertEqual(rc, 0, fn_name)
                self.assertEqual(
                    events,
                    ["lock_enter", "preflight", "owned:acquire_lock=False", "lock_exit"],
                    fn_name,
                )

    def test_execute_owned_stops_and_reaps_child_on_interrupt_refresh_and_started_failure(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)
            sleeper = [sys.executable, "-c", "import time; time.sleep(30)"]

            # Case 1: KeyboardInterrupt during runtime.refresh must terminate/reap child and call runtime.finished.
            spawned: list[subprocess.Popen[str]] = []
            real_popen = subprocess.Popen

            def track_popen(*args, **kwargs):
                proc = real_popen(*args, **kwargs)
                spawned.append(proc)
                return proc

            finished_calls: list[dict] = []
            with (
                mock.patch.object(subprocess, "Popen", side_effect=track_popen),
                mock.patch.object(runtime, "started", return_value={"instance": "test-1"}),
                mock.patch.object(runtime, "refresh", side_effect=KeyboardInterrupt("ctrl-c")),
                mock.patch.object(runtime, "finished", side_effect=lambda _r, rec: finished_calls.append(rec)),
            ):
                with self.assertRaises(KeyboardInterrupt):
                    dev_cli.execute_owned(cfg, sleeper, {}, "run-ctrlc", 0, kind="run")
            self.assertEqual(len(spawned), 1)
            self.assertIsNotNone(spawned[0].poll(), "Child process survived KeyboardInterrupt")
            self.assertEqual(len(finished_calls), 1)

            # Case 2: RuntimeError in runtime.refresh must stop/reap child and call runtime.finished.
            spawned.clear()
            finished_calls.clear()
            with (
                mock.patch.object(subprocess, "Popen", side_effect=track_popen),
                mock.patch.object(runtime, "started", return_value={"instance": "test-2"}),
                mock.patch.object(runtime, "refresh", side_effect=RuntimeError("refresh failed")),
                mock.patch.object(runtime, "finished", side_effect=lambda _r, rec: finished_calls.append(rec)),
            ):
                with self.assertRaises(RuntimeError):
                    dev_cli.execute_owned(cfg, sleeper, {}, "run-refresh-fail", 0, kind="run")
            self.assertEqual(len(spawned), 1)
            self.assertIsNotNone(spawned[0].poll(), "Child process survived runtime.refresh failure")
            self.assertEqual(len(finished_calls), 1)

            # Case 3: Exception in runtime.started must still stop/reap child and skip runtime.finished.
            spawned.clear()
            finished_calls.clear()
            with (
                mock.patch.object(subprocess, "Popen", side_effect=track_popen),
                mock.patch.object(runtime, "started", side_effect=runtime.OwnershipError("receipt write failed")),
                mock.patch.object(runtime, "finished", side_effect=lambda _r, rec: finished_calls.append(rec)),
            ):
                with self.assertRaises(runtime.OwnershipError):
                    dev_cli.execute_owned(cfg, sleeper, {}, "run-start-fail", 0, kind="run")
            self.assertEqual(len(spawned), 1)
            self.assertIsNotNone(spawned[0].poll(), "Child process survived runtime.started failure")
            self.assertEqual(len(finished_calls), 0)

            # Case 4: Second KeyboardInterrupt during wait inside _stop_owned_process must force-kill and reap.
            proc = real_popen(sleeper, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, start_new_session=True)
            real_wait = proc.wait
            wait_calls = {"n": 0}

            def interrupted_once_wait(timeout=None):
                wait_calls["n"] += 1
                if wait_calls["n"] == 1:
                    raise KeyboardInterrupt("second ctrl-c during wait")
                return real_wait(timeout=timeout)

            try:
                with mock.patch.object(proc, "wait", side_effect=interrupted_once_wait):
                    dev_cli._stop_owned_process(proc)
                self.assertIsNotNone(proc.poll(), "Child process survived second KeyboardInterrupt")
            finally:
                if proc.stdout is not None:
                    proc.stdout.close()
                if proc.poll() is None:
                    proc.kill()
                    proc.wait(timeout=5)

    @unittest.skipIf(os.name == "nt", "POSIX process-group test")
    def test_posix_stop_escalates_sigkill_for_sigterm_ignoring_grandchild(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            pid_file = Path(tmp) / "grandchild.pid"
            # Leader spawns a grandchild in the same session/pgid that ignores SIGTERM; leader exits on SIGTERM.
            script = (
                "import pathlib, signal, subprocess, sys, time\n"
                f"pid_file = pathlib.Path({str(pid_file)!r})\n"
                "gc = subprocess.Popen([sys.executable, '-c', "
                "'import signal, time; signal.signal(signal.SIGTERM, signal.SIG_IGN); time.sleep(30)'])\n"
                "pid_file.write_text(str(gc.pid), encoding='utf-8')\n"
                "time.sleep(30)\n"
            )
            proc = subprocess.Popen(
                [sys.executable, "-c", script],
                stdout=subprocess.PIPE,
                stderr=subprocess.STDOUT,
                text=True,
                start_new_session=True,
            )
            try:
                deadline = time.monotonic() + 5.0
                while not pid_file.is_file() and time.monotonic() < deadline:
                    time.sleep(0.05)
                self.assertTrue(pid_file.is_file(), "Grandchild PID file was not written")
                gc_pid = int(pid_file.read_text(encoding="utf-8").strip())

                dev_cli._stop_owned_process(proc, grace_timeout=0.3)
                self.assertIsNotNone(proc.poll(), "Leader process was not reaped")
                # Give kernel a brief moment to finish reaping SIGKILLed grandchild.
                end = time.monotonic() + 2.0
                while dev_cli._posix_group_alive(proc.pid) and time.monotonic() < end:
                    time.sleep(0.05)
                self.assertFalse(dev_cli._posix_group_alive(proc.pid), f"Grandchild {gc_pid} survived SIGKILL")
            finally:
                if proc.stdout is not None:
                    proc.stdout.close()
                if dev_cli._posix_group_alive(proc.pid):
                    dev_cli._force_kill_owned(proc)

    def test_clean_exit_skips_killpg_and_finished_runs_despite_stdout_close_error(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)
            quick = [sys.executable, "-c", "print('hello')"]

            # Clean normal exit must NOT invoke os.killpg after proc.wait reaps the PID.
            with (
                mock.patch.object(runtime, "started", return_value={"instance": "clean-1"}),
                mock.patch.object(runtime, "refresh", side_effect=lambda _r, rec: rec),
                mock.patch.object(runtime, "finished") as finished_mock,
                mock.patch.object(dev_cli, "_stop_owned_process") as stop_mock,
            ):
                out = dev_cli.execute_owned(cfg, quick, {}, "clean-exit", 0, kind="run")
            self.assertIn("hello", out)
            stop_mock.assert_not_called()
            finished_mock.assert_called_once()

            # ValueError from proc.stdout.close() must NOT prevent runtime.finished from executing.
            real_popen = subprocess.Popen

            class _BadCloseStdout:
                def __init__(self, inner) -> None:
                    self._inner = inner

                def __iter__(self):
                    return iter(self._inner)

                def close(self) -> None:
                    self._inner.close()
                    raise ValueError("I/O operation on closed file")

            def popen_with_bad_close(*args, **kwargs):
                p = real_popen(*args, **kwargs)
                p.stdout = _BadCloseStdout(p.stdout)  # type: ignore[assignment]
                return p

            with (
                mock.patch.object(subprocess, "Popen", side_effect=popen_with_bad_close),
                mock.patch.object(runtime, "started", return_value={"instance": "bad-close-1"}),
                mock.patch.object(runtime, "refresh", side_effect=lambda _r, rec: rec),
                mock.patch.object(runtime, "finished") as finished_mock2,
            ):
                dev_cli.execute_owned(cfg, quick, {}, "bad-close", 0, kind="run")
            finished_mock2.assert_called_once()

    def test_windows_stop_runs_taskkill_tree_and_handles_taskkill_errors(self) -> None:
        # 1. Graceful taskkill /T fails with TimeoutExpired -> escalates to taskkill /F /T + proc.kill fallback.
        proc = mock.MagicMock()
        proc.pid = 4242
        killed = {"done": False}
        proc.poll.side_effect = lambda: 1 if killed["done"] else None
        proc.kill.side_effect = lambda: killed.__setitem__("done", True)
        proc.wait.side_effect = [subprocess.TimeoutExpired("cmd", 0.1), 1]

        calls: list[list[str]] = []

        def fake_run(cmd, **_kw):
            calls.append(list(cmd))
            if "/F" not in cmd:
                raise subprocess.TimeoutExpired(cmd, 5)
            raise OSError("taskkill unavailable")

        with (
            mock.patch.object(dev_cli.os, "name", "nt"),
            mock.patch.object(dev_cli.subprocess, "run", side_effect=fake_run),
        ):
            dev_cli._stop_owned_process(proc, grace_timeout=0.1)

        self.assertEqual(calls[0], ["taskkill", "/T", "/PID", "4242"])
        self.assertEqual(calls[1], ["taskkill", "/F", "/T", "/PID", "4242"])
        proc.terminate.assert_called_once()
        proc.kill.assert_called_once()

        # 2. Graceful taskkill /T succeeds and process exits -> no forced kill needed.
        proc2 = mock.MagicMock()
        proc2.pid = 5151
        exited = {"done": False}
        proc2.poll.side_effect = lambda: 0 if exited["done"] else None
        proc2.wait.side_effect = lambda timeout=None: (exited.__setitem__("done", True), 0)[1]
        ok_res = mock.MagicMock(returncode=0)
        calls2: list[list[str]] = []

        def fake_run_ok(cmd, **_kw):
            calls2.append(list(cmd))
            return ok_res

        with (
            mock.patch.object(dev_cli.os, "name", "nt"),
            mock.patch.object(dev_cli.subprocess, "run", side_effect=fake_run_ok),
        ):
            dev_cli._stop_owned_process(proc2, grace_timeout=0.1)

        self.assertEqual(calls2, [["taskkill", "/T", "/PID", "5151"]])
        proc2.kill.assert_not_called()

    @unittest.skipIf(os.name == "nt", "POSIX surviving-child test")
    def test_normal_exit_stops_surviving_child_holding_stdout_pipe_without_hanging(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)
            pid_file = root / "pipe_child.pid"
            # Parent spawns a child that inherits stdout pipe and sleeps 30s, then parent exits 0 immediately.
            parent_script = (
                "import pathlib, subprocess, sys\n"
                f"pid_file = pathlib.Path({str(pid_file)!r})\n"
                "child = subprocess.Popen([sys.executable, '-c', 'import time; time.sleep(30)'])\n"
                "pid_file.write_text(str(child.pid), encoding='utf-8')\n"
                "print('parent-done', flush=True)\n"
            )
            started_at = time.monotonic()
            out = dev_cli.execute_owned(
                cfg,
                [sys.executable, "-c", parent_script],
                {},
                "pipe-holder",
                15,
                kind="run",
            )
            elapsed = time.monotonic() - started_at
            self.assertIn("parent-done", out)
            self.assertLess(elapsed, 8.0, "execute_owned hung waiting for pipe-holding surviving child")
            child_pid = int(pid_file.read_text(encoding="utf-8").strip())
            end = time.monotonic() + 2.0
            while runtime.process_identity(child_pid) is not None and time.monotonic() < end:
                time.sleep(0.05)
            self.assertIsNone(runtime.process_identity(child_pid), f"Pipe-holding child {child_pid} survived exit")
            self.assertEqual(runtime.status(root)["status"], "stopped")

    @unittest.skipIf(os.name == "nt", "POSIX surviving-child test")
    def test_normal_exit_stops_silent_surviving_child_with_closed_stdout(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)
            pid_file = root / "silent_child.pid"
            # Parent spawns a child with DEVNULL stdio (pipe closes immediately when parent exits), then exits 0.
            parent_script = (
                "import pathlib, subprocess, sys\n"
                f"pid_file = pathlib.Path({str(pid_file)!r})\n"
                "child = subprocess.Popen(\n"
                "    [sys.executable, '-c', 'import time; time.sleep(30)'],\n"
                "    stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,\n"
                ")\n"
                "pid_file.write_text(str(child.pid), encoding='utf-8')\n"
                "print('parent-silent-done', flush=True)\n"
            )
            out = dev_cli.execute_owned(
                cfg,
                [sys.executable, "-c", parent_script],
                {},
                "silent-child",
                15,
                kind="run",
            )
            self.assertIn("parent-silent-done", out)
            child_pid = int(pid_file.read_text(encoding="utf-8").strip())
            end = time.monotonic() + 2.0
            while runtime.process_identity(child_pid) is not None and time.monotonic() < end:
                time.sleep(0.05)
            self.assertIsNone(runtime.process_identity(child_pid), f"Silent child {child_pid} survived exit")
            self.assertEqual(runtime.status(root)["status"], "stopped")

    def test_windows_normal_exit_detects_and_kills_surviving_descendants(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)
            receipt_data = {"instance": "win-1", "pid": 1000, "process_identity": "5000"}
            # Parent 1000 already exited; child 2000 (birth 5100) and grandchild 3000 (birth 5200) survive.
            table = {
                2000: (1000, "5100"),
                3000: (2000, "5200"),
                9999: (1, "9000"),
            }
            fake_proc = mock.MagicMock()
            fake_proc.pid = 1000
            fake_proc.returncode = 0
            fake_proc.poll.return_value = 0
            fake_proc.stdout = io.StringIO("win-parent-done\n")

            terminated: list[tuple[int, str]] = []

            def fake_terminate_owned(pid: int, identity: str) -> None:
                terminated.append((pid, identity))
                table.pop(pid, None)

            with (
                mock.patch.object(dev_cli.os, "name", "nt"),
                mock.patch.object(dev_cli.subprocess, "Popen", return_value=fake_proc),
                mock.patch.object(dev_cli._WindowsProcessJob, "attach", return_value=None),
                mock.patch.object(runtime, "started", return_value=receipt_data),
                mock.patch.object(runtime, "refresh", return_value=receipt_data),
                mock.patch.object(runtime, "live_processes", return_value={}),
                mock.patch.object(runtime, "process_table", side_effect=lambda: dict(table)),
                mock.patch.object(runtime, "_terminate_owned", side_effect=fake_terminate_owned),
                mock.patch.object(runtime, "finished") as finished_mock,
            ):
                out = dev_cli.execute_owned(cfg, ["godot.exe"], {}, "win-surviving", 10, kind="run", acquire_lock=False)

            self.assertIn("win-parent-done", out)
            self.assertEqual(set(terminated), {(2000, "5100"), (3000, "5200")})
            finished_mock.assert_called_once()

    def test_windows_descendant_walk_ignores_recycled_root_pid(self) -> None:
        receipt_data = {"instance": "win-2", "pid": 1000, "process_identity": "5000"}
        # PID 1000 was recycled by an unrelated process with newer birth identity 9000.
        recycled_table = {
            1000: (1, "9000"),
            2000: (1000, "9100"),
        }
        with (
            mock.patch.object(dev_cli.os, "name", "nt"),
            mock.patch.object(runtime, "process_table", return_value=recycled_table),
        ):
            self.assertEqual(dev_cli._find_windows_descendants(1000, receipt_data), {})

    def test_windows_job_object_detects_terminates_and_always_closes(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)
            receipt_data = {"instance": "win-job-1", "pid": 1111, "process_identity": "6000"}

            # Case 1: Job Object reports active child after parent exits -> triggers terminate() and close().
            fake_job = mock.MagicMock(spec=dev_cli._WindowsProcessJob)
            fake_job.has_active_processes.return_value = True
            fake_proc = mock.MagicMock()
            fake_proc.pid = 1111
            fake_proc.returncode = 0
            fake_proc.poll.return_value = 0
            fake_proc.stdout = io.StringIO("job-parent-done\n")

            with (
                mock.patch.object(dev_cli.os, "name", "nt"),
                mock.patch.object(dev_cli.subprocess, "Popen", return_value=fake_proc),
                mock.patch.object(dev_cli._WindowsProcessJob, "attach", return_value=fake_job),
                mock.patch.object(runtime, "started", return_value=receipt_data),
                mock.patch.object(runtime, "refresh", return_value=receipt_data),
                mock.patch.object(runtime, "live_processes", return_value={}),
                mock.patch.object(runtime, "process_table", return_value={}),
                mock.patch.object(runtime, "finished") as finished_mock,
            ):
                dev_cli.execute_owned(cfg, ["godot.exe"], {}, "win-job-active", 10, kind="run", acquire_lock=False)

            fake_job.has_active_processes.assert_called_with(exclude_pid=1111)
            fake_job.terminate.assert_called_once()
            fake_job.close.assert_called_once()
            finished_mock.assert_called_once()

            # Case 2: Clean exit with no active job children -> skips terminate() but still calls close().
            fake_job2 = mock.MagicMock(spec=dev_cli._WindowsProcessJob)
            fake_job2.has_active_processes.return_value = False
            fake_proc2 = mock.MagicMock()
            fake_proc2.pid = 2222
            fake_proc2.returncode = 0
            fake_proc2.poll.return_value = 0
            fake_proc2.stdout = io.StringIO("clean\n")

            with (
                mock.patch.object(dev_cli.os, "name", "nt"),
                mock.patch.object(dev_cli.subprocess, "Popen", return_value=fake_proc2),
                mock.patch.object(dev_cli._WindowsProcessJob, "attach", return_value=fake_job2),
                mock.patch.object(runtime, "started", return_value=receipt_data),
                mock.patch.object(runtime, "refresh", return_value=receipt_data),
                mock.patch.object(runtime, "live_processes", return_value={}),
                mock.patch.object(runtime, "process_table", return_value={}),
                mock.patch.object(runtime, "finished"),
            ):
                dev_cli.execute_owned(cfg, ["godot.exe"], {}, "win-job-clean", 10, kind="run", acquire_lock=False)

            fake_job2.terminate.assert_not_called()
            fake_job2.close.assert_called_once()

    @unittest.skipIf(os.name == "nt", "POSIX process-tree test")
    def test_execute_timeout_stops_grandchild_tree_and_writes_partial_log(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)
            pid_file = root / "exec_gc.pid"
            script = (
                "import pathlib, subprocess, sys, time\n"
                f"pid_file = pathlib.Path({str(pid_file)!r})\n"
                "gc = subprocess.Popen([sys.executable, '-c', "
                "'import signal, time; signal.signal(signal.SIGTERM, signal.SIG_IGN); time.sleep(30)'])\n"
                "pid_file.write_text(str(gc.pid), encoding='utf-8')\n"
                "print('partial-before-timeout', flush=True)\n"
                "time.sleep(30)\n"
            )
            real_stop = dev_cli._stop_owned_process
            with mock.patch.object(
                dev_cli,
                "_stop_owned_process",
                side_effect=lambda proc, **kw: real_stop(proc, grace_timeout=0.3, **kw),
            ):
                with self.assertRaises(toolchain.ToolError) as ctx:
                    dev_cli.execute(cfg, [sys.executable, "-c", script], {}, "timeout-tree", 1)
            self.assertIn("timed out", str(ctx.exception))
            log_text = (root / "artifacts" / "logs" / "timeout-tree.log").read_text(encoding="utf-8")
            self.assertIn("partial-before-timeout", log_text)
            gc_pid = int(pid_file.read_text(encoding="utf-8").strip())
            end = time.monotonic() + 2.0
            while runtime.process_identity(gc_pid) is not None and time.monotonic() < end:
                time.sleep(0.05)
            self.assertIsNone(runtime.process_identity(gc_pid), f"Grandchild {gc_pid} survived execute() timeout")

    @unittest.skipIf(os.name == "nt", "POSIX process-tree test")
    def test_execute_normal_exit_stops_pipe_holding_surviving_child_without_hanging(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)
            pid_file = root / "exec_pipe_child.pid"
            script = (
                "import pathlib, subprocess, sys\n"
                f"pid_file = pathlib.Path({str(pid_file)!r})\n"
                "child = subprocess.Popen([sys.executable, '-c', 'import time; time.sleep(30)'])\n"
                "pid_file.write_text(str(child.pid), encoding='utf-8')\n"
                "print('exec-parent-done', flush=True)\n"
            )
            started_at = time.monotonic()
            out = dev_cli.execute(cfg, [sys.executable, "-c", script], {}, "exec-pipe", 15)
            self.assertIn("exec-parent-done", out)
            self.assertLess(time.monotonic() - started_at, 8.0, "execute() hung on surviving pipe-holding child")
            child_pid = int(pid_file.read_text(encoding="utf-8").strip())
            end = time.monotonic() + 2.0
            while runtime.process_identity(child_pid) is not None and time.monotonic() < end:
                time.sleep(0.05)
            self.assertIsNone(runtime.process_identity(child_pid), f"Child {child_pid} survived execute() normal exit")


class CustomExportPresetAndConfigGuardTests(unittest.TestCase):
    def test_custom_configured_export_preset_name_exports_with_pe_version_and_rid(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            game_dir = root / "game"
            game_dir.mkdir()
            presets_cfg = game_dir / "export_presets.cfg"
            original_presets = (
                '[preset.0]\nname="Windows Demo"\nplatform="Windows Desktop"\n\n'
                '[preset.0.options]\napplication/file_version="0.0.0.0"\n'
            )
            presets_cfg.write_text(original_presets, encoding="utf-8")

            cfg = config.parse_config_dict(
                {
                    "project": {"name": "Sample"},
                    "export": {"presets": {"win-x64": "Windows Demo", "linux-x64": "Linux Demo"}},
                },
                root=root,
            )
            self.assertEqual(cfg.export.resolve_preset("win-x64"), ("Windows Demo", "win-x64"))
            self.assertEqual(cfg.export.resolve_preset("Windows Demo"), ("Windows Demo", "win-x64"))

            observed: dict[str, object] = {}

            def fake_execute(_cfg, argv, _env, label, _timeout, **_kw) -> str:
                if label == "godot-export":
                    observed["export_argv"] = list(argv)
                    observed["stamped_presets"] = presets_cfg.read_text(encoding="utf-8")
                    out_file = Path(argv[-1])
                    out_file.parent.mkdir(parents=True, exist_ok=True)
                    out_file.write_bytes(b"exe")
                return ""

            class _Args:
                preset = "win-x64"
                output = root / "out" / "SampleDemo.exe"
                version_prefix = "1.2.3"
                version_suffix = None
                pe_version = "1.2.3.4"
                informational_version = None
                release_build = True
                timeout = 60

            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})),
                mock.patch.object(dev_cli, "_native_preflight", return_value=Path("/fake/godot")),
                mock.patch.object(export_mod, "require_export_templates") as req_tpl,
                mock.patch.object(dev_cli, "run_restore") as restore_mock,
                mock.patch.object(dev_cli, "execute", side_effect=fake_execute),
            ):
                rc = dev_cli.run_export(cfg, _Args())

            self.assertEqual(rc, 0)
            req_tpl.assert_called_once_with("Windows Desktop", binary=Path("/fake/godot"))
            restore_mock.assert_called_once()
            self.assertEqual(restore_mock.call_args.args[1:3], ("ExportRelease", "win-x64"))
            self.assertIn("Windows Demo", observed["export_argv"])
            self.assertIn('application/file_version="1.2.3.4"', str(observed["stamped_presets"]))
            self.assertEqual(presets_cfg.read_text(encoding="utf-8"), original_presets)

    def test_unsupported_godot_version_is_rejected_during_config_load(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            with self.assertRaises(config.ConfigError) as ctx:
                config.parse_config_dict({"project": {"name": "Sample", "godot_version": "4.7"}}, root=root)
            self.assertIn("4.8", str(ctx.exception))

            valid = config.parse_config_dict({"project": {"name": "Sample", "godot_version": "4.8"}}, root=root)
            self.assertEqual(valid.project.godot_version, "4.8")

    def test_file_size_no_baseline_true_disables_configured_baseline(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            (root / "scripts").mkdir()
            (root / "scripts" / "large.py").write_text("x = 1\n" * 20, encoding="utf-8")
            (root / "scripts" / "file-size-baseline.json").write_text(
                json.dumps({
                    "schema_version": 1,
                    "limits": {"script_py": 10, "test_py": 800, "art_py": 800, "shader": 300},
                    "files": {"scripts/large.py": 20},
                }),
                encoding="utf-8",
            )
            cfg_path = root / "game_tools.toml"
            cfg_path.write_text(
                '[project]\nname = "Sample"\n\n'
                '[gates.file_size]\n'
                'enabled = true\n'
                'baseline = "scripts/file-size-baseline.json"\n'
                'no_baseline = true\n'
                'limits = { script_py = 10 }\n',
                encoding="utf-8",
            )

            # Config no_baseline = true must enforce ceilings strictly despite configured baseline path.
            rc_strict, out_strict, _ = _run_cli(["--config", str(cfg_path), "check-file-size", "--json"])
            self.assertEqual(rc_strict, 1)
            self.assertEqual(json.loads(out_strict)["diagnostics"][0]["code"], "SIZE001")

            # Without no_baseline = true, baseline applies; CLI --no-baseline still overrides to strict.
            cfg_path.write_text(
                '[project]\nname = "Sample"\n\n'
                '[gates.file_size]\n'
                'enabled = true\n'
                'baseline = "scripts/file-size-baseline.json"\n'
                'limits = { script_py = 10 }\n',
                encoding="utf-8",
            )
            rc_base, out_base, err_base = _run_cli(["--config", str(cfg_path), "check-file-size", "--json"])
            self.assertEqual(rc_base, 0, err_base)
            self.assertEqual(json.loads(out_base)["verdict"], "pass")

            rc_cli_strict, out_cli_strict, _ = _run_cli([
                "--config", str(cfg_path), "check-file-size", "--no-baseline", "--json"
            ])
            self.assertEqual(rc_cli_strict, 1)
            self.assertEqual(json.loads(out_cli_strict)["diagnostics"][0]["code"], "SIZE001")

    def test_file_size_preserves_baseline_limits_when_toml_omits_limits(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            (root / "scripts").mkdir()
            (root / "scripts" / "medium.py").write_text("x = 1\n" * 20, encoding="utf-8")
            (root / "scripts" / "file-size-baseline.json").write_text(
                json.dumps({
                    "schema_version": 1,
                    "limits": {"script_py": 15, "test_py": 800, "art_py": 800, "shader": 300},
                    "files": {},
                }),
                encoding="utf-8",
            )
            cfg_path = root / "game_tools.toml"
            cfg_path.write_text(
                '[project]\nname = "Sample"\n\n'
                '[gates.file_size]\n'
                'enabled = true\n'
                'baseline = "scripts/file-size-baseline.json"\n',
                encoding="utf-8",
            )
            # Baseline file ceiling (15) must NOT be overwritten by DEFAULT_LIMITS (600).
            rc_fail, out_fail, _ = _run_cli(["--config", str(cfg_path), "check-file-size", "--json"])
            self.assertEqual(rc_fail, 1)
            diags = json.loads(out_fail)["diagnostics"]
            self.assertEqual(diags[0]["code"], "SIZE001")
            self.assertIn("ceiling 15", diags[0]["message"])

    def test_extra_gate_command_preserves_raw_whitespace_and_empty_arguments(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict(
                {
                    "project": {"name": "Sample"},
                    "gates": {
                        "extra": [{
                            "name": "preserve-args",
                            "command": ["python3", "-c", "  keep spaces  ", ""],
                        }]
                    },
                },
                root=root,
            )
            self.assertEqual(cfg.gates.extra[0].command, ("python3", "-c", "  keep spaces  ", ""))
            with self.assertRaises(config.ConfigError):
                config.parse_config_dict(
                    {
                        "project": {"name": "Sample"},
                        "gates": {"extra": [{"name": "bad-exec", "command": ["   ", "arg"]}]},
                    },
                    root=root,
                )

    def test_l10n_hygiene_rejects_missing_explicit_manifest_and_allows_missing_default(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            (root / "game").mkdir()
            (root / "game" / "Clean.cs").write_text("public class Clean {}\n", encoding="utf-8")

            # 1. No manifest explicitly configured and default path absent -> passes C#-only check cleanly.
            cfg_default = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)
            self.assertFalse(cfg_default.paths.localization_manifest_explicit)
            buf = io.StringIO()
            with redirect_stdout(buf):
                rc_ok = gate_cli.run_check_l10n_hygiene(cfg_default, as_json=True)
            self.assertEqual(rc_ok, 0)
            self.assertEqual(json.loads(buf.getvalue())["verdict"], "pass")

            # 2. Explicit CLI --manifest missing -> raises ToolError.
            with self.assertRaises(toolchain.ToolError) as ctx_cli:
                gate_cli.run_check_l10n_hygiene(cfg_default, manifest=Path("missing/domains.json"))
            self.assertIn("Localization manifest not found", str(ctx_cli.exception))

            # 3. Explicit [gates.l10n_hygiene].manifest missing -> raises ToolError.
            cfg_gate = config.parse_config_dict(
                {"project": {"name": "Sample"}, "gates": {"l10n_hygiene": {"manifest": "missing/hygiene.json"}}},
                root=root,
            )
            with self.assertRaises(toolchain.ToolError) as ctx_gate:
                gate_cli.run_check_l10n_hygiene(cfg_gate)
            self.assertIn("Localization manifest not found", str(ctx_gate.exception))

            # 4. Explicit [paths].localization_manifest missing -> raises ToolError.
            cfg_path = config.parse_config_dict(
                {"project": {"name": "Sample"}, "paths": {"localization_manifest": "missing/paths.json"}},
                root=root,
            )
            self.assertTrue(cfg_path.paths.localization_manifest_explicit)
            with self.assertRaises(toolchain.ToolError) as ctx_path:
                gate_cli.run_check_l10n_hygiene(cfg_path)
            self.assertIn("Localization manifest not found", str(ctx_path.exception))


class ReleaseConfigAndRemoteAutoTagTests(unittest.TestCase):
    def test_release_settings_prefix_pre_1_0_false_and_local_provider(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _init_git_repo(root)
            _git_commit(root, "README.md", "init\n", "chore: initial commit")
            subprocess.run(["git", "tag", "rel-0.2.0"], cwd=root, check=True)
            head_sha = _git_commit(root, "api.txt", "v1\n", "feat!: finalize public API")

            cfg_path = root / "game_tools.toml"
            cfg_path.write_text(
                '[project]\nname = "Sample"\n\n'
                '[release]\n'
                'pre_1_0 = false\n'
                'tag_prefix = "rel-"\n'
                'provider = "local"\n',
                encoding="utf-8",
            )
            rc, out, err = _run_cli(["--config", str(cfg_path), "auto-tag"])
            self.assertEqual(rc, 0, err)
            receipt = json.loads(out)
            self.assertTrue(receipt["created"])
            self.assertEqual(receipt["status"], "created_local")
            self.assertEqual(receipt["tag"], "rel-1.0.0")
            self.assertEqual(receipt["version"], "1.0.0")
            self.assertEqual(receipt["provider"], "local")
            self.assertFalse(receipt["prerelease"])

            tagged_sha = subprocess.check_output(
                ["git", "rev-parse", "rel-1.0.0^{commit}"], cwd=root, text=True
            ).strip()
            self.assertEqual(tagged_sha, head_sha)

            # Re-running on same commit is idempotent.
            rc2, out2, err2 = _run_cli(["--config", str(cfg_path), "auto-tag"])
            self.assertEqual(rc2, 0, err2)
            self.assertEqual(json.loads(out2)["status"], "already_tagged")

            # Unsupported provider is rejected during config parsing.
            with self.assertRaises(config.ConfigError):
                config.parse_config_dict({"project": {"name": "Sample"}, "release": {"provider": "gitea"}}, root=root)

    def test_promote_1_0_0_rejects_commit_with_pre_1_0_tag_and_is_idempotent_on_1_0_0(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _init_git_repo(root)
            _git_commit(root, "a.txt", "1\n", "feat: initial")
            subprocess.run(["git", "tag", "v0.2.0"], cwd=root, check=True)
            with self.assertRaises(auto_tag_cli.AutoTagError) as ctx:
                auto_tag_cli.auto_tag(root, release_mode="promote_1_0_0", dry_run=True)
            self.assertIn("v0.2.0", str(ctx.exception))

            _git_commit(root, "b.txt", "2\n", "chore: ready for v1")
            subprocess.run(["git", "tag", "v1.0.0"], cwd=root, check=True)
            receipt = auto_tag_cli.auto_tag(root, release_mode="promote_1_0_0", dry_run=True)
            self.assertEqual(receipt["status"], "already_tagged")
            self.assertEqual(receipt["tag"], "v1.0.0")

    def test_remote_auto_tag_creation_idempotency_conflict_race_and_readback_failure(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _init_git_repo(root)
            c1 = _git_commit(root, "a.txt", "1\n", "chore: init")
            subprocess.run(["git", "tag", "v0.1.0"], cwd=root, check=True)
            c2 = _git_commit(root, "b.txt", "2\n", "feat: add combat system")

            # 1. Clean remote creation + read-back verification.
            api_create = mock.Mock(spec=auto_tag_cli.GitHubTagAPI)
            api_create.tag_commit_sha.side_effect = [None, c2]
            api_create.create_annotated_tag.return_value = True
            r1 = auto_tag_cli.auto_tag(root, api=api_create, repository="org/repo", provider="github")
            self.assertTrue(r1["created"])
            self.assertEqual(r1["status"], "created")
            self.assertEqual(r1["tag"], "v0.2.0")
            api_create.create_annotated_tag.assert_called_once()

            # 2. Existing remote tag on the same commit is idempotent and does not recreate.
            api_same = mock.Mock(spec=auto_tag_cli.GitHubTagAPI)
            api_same.tag_commit_sha.return_value = c2
            r2 = auto_tag_cli.auto_tag(root, api=api_same, repository="org/repo", provider="github")
            self.assertFalse(r2["created"])
            self.assertEqual(r2["status"], "already_tagged_remote")
            api_same.create_annotated_tag.assert_not_called()

            # 3. Existing remote tag on a different commit raises conflict error and never moves tag.
            api_conflict = mock.Mock(spec=auto_tag_cli.GitHubTagAPI)
            api_conflict.tag_commit_sha.return_value = c1
            with self.assertRaises(auto_tag_cli.AutoTagError) as ctx_conflict:
                auto_tag_cli.auto_tag(root, api=api_conflict, repository="org/repo", provider="github")
            self.assertIn("refusing to move", str(ctx_conflict.exception))
            api_conflict.create_annotated_tag.assert_not_called()

            # 4. Creation race (HTTP 422 -> create_annotated_tag returns False) with matching read-back.
            api_race = mock.Mock(spec=auto_tag_cli.GitHubTagAPI)
            api_race.tag_commit_sha.side_effect = [None, c2]
            api_race.create_annotated_tag.return_value = False
            r4 = auto_tag_cli.auto_tag(root, api=api_race, repository="org/repo", provider="github")
            self.assertFalse(r4["created"])
            self.assertEqual(r4["status"], "already_tagged_remote")

            # 5. Failed read-back after creation (points to different commit or missing) raises AutoTagError.
            api_bad_readback = mock.Mock(spec=auto_tag_cli.GitHubTagAPI)
            api_bad_readback.tag_commit_sha.side_effect = [None, c1]
            api_bad_readback.create_annotated_tag.return_value = True
            with self.assertRaises(auto_tag_cli.AutoTagError) as ctx_rb:
                auto_tag_cli.auto_tag(root, api=api_bad_readback, repository="org/repo", provider="github")
            self.assertIn("expected", str(ctx_rb.exception))

    def test_github_tag_api_http_handling_and_annotated_dereference(self) -> None:
        with self.assertRaises(auto_tag_cli.AutoTagError):
            auto_tag_cli.GitHubTagAPI("http://api.github.com", "tok")
        with self.assertRaises(auto_tag_cli.AutoTagError):
            auto_tag_cli.GitHubTagAPI("https://api.github.com", "   ")

        api = auto_tag_cli.GitHubTagAPI("https://api.github.com", "test-token")
        commit_sha = "a" * 40
        tag_sha = "b" * 40

        def _fake_resp(status: int, body: dict):
            resp = mock.MagicMock()
            resp.status = status
            resp.read.return_value = json.dumps(body).encode("utf-8")
            resp.__enter__.return_value = resp
            resp.__exit__.return_value = False
            return resp

        # Dereference annotated tag ref -> tag object -> commit SHA.
        with mock.patch.object(
            auto_tag_cli,
            "urlopen",
            side_effect=[
                _fake_resp(200, {"object": {"type": "tag", "sha": tag_sha}}),
                _fake_resp(200, {"object": {"type": "commit", "sha": commit_sha}}),
            ],
        ):
            self.assertEqual(api.tag_commit_sha("org/repo", "v1.0.0"), commit_sha)

        # HTTP 404 returns None cleanly.
        not_found = HTTPError("https://api.github.com", 404, "Not Found", hdrs=None, fp=io.BytesIO(b'{"message":"Not Found"}'))
        with mock.patch.object(auto_tag_cli, "urlopen", side_effect=not_found):
            self.assertIsNone(api.tag_commit_sha("org/repo", "v1.0.0"))

        # create_annotated_tag returns False on HTTP 422 ref conflict.
        conflict = HTTPError("https://api.github.com", 422, "Unprocessable", hdrs=None, fp=io.BytesIO(b'{"message":"Reference already exists"}'))
        with mock.patch.object(
            auto_tag_cli,
            "urlopen",
            side_effect=[
                _fake_resp(201, {"sha": tag_sha}),
                conflict,
            ],
        ):
            self.assertFalse(api.create_annotated_tag("org/repo", "v1.0.0", commit_sha, "v1.0.0"))


if __name__ == "__main__":
    unittest.main()
