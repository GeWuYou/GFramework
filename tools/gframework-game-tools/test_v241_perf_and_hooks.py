# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for gframework-game-tools v2.4.1 build-server preservation, Phase 1 subprocess gates, and Phase 3 hooks."""
from __future__ import annotations

import io
import os
from pathlib import Path
import signal
import subprocess
import sys
import tempfile
import threading
import time
import unittest
from unittest import mock

from gframework_game_tools import __version__, config, dev_cli, development, process_tree, runtime, toolchain


def _write(path: Path, text: str) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8")


def _write_trx(path: Path, executed: int = 3) -> None:
    _write(
        path,
        '<?xml version="1.0" encoding="utf-8"?>\n'
        '<TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">\n'
        f'  <ResultSummary outcome="Completed"><Counters total="{executed}" executed="{executed}" passed="{executed}" failed="0" /></ResultSummary>\n'
        "</TestRun>\n",
    )


class V241PerfAndHooksTests(unittest.TestCase):
    def test_version_is_2_4_1_and_dotnet_detection(self) -> None:
        self.assertEqual(__version__, "2.4.1")
        self.assertTrue(dev_cli._is_dotnet_invocation(["dotnet", "build"]))
        self.assertTrue(dev_cli._is_dotnet_invocation(["/home/user/.dotnet/dotnet", "restore"]))
        self.assertTrue(dev_cli._is_dotnet_invocation(["C:/Program Files/dotnet/dotnet.exe", "vstest"]))
        self.assertFalse(dev_cli._is_dotnet_invocation([sys.executable, "-c", "pass"]))
        self.assertFalse(dev_cli._is_dotnet_invocation([]))

    @unittest.skipIf(os.name == "nt", "POSIX process-group behavior test")
    def test_execute_preserve_build_servers_skips_session_isolation_and_keeps_daemon_alive(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)
            pid_file = root / "daemon.pid"
            # Parent spawns a closed-stdio background process (simulating VBCSCompiler) and exits 0 immediately.
            parent_script = (
                "import pathlib, subprocess, sys\n"
                f"pid_file = pathlib.Path({str(pid_file)!r})\n"
                "child = subprocess.Popen(\n"
                "    [sys.executable, '-c', 'import time; time.sleep(30)'],\n"
                "    stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,\n"
                ")\n"
                "pid_file.write_text(str(child.pid), encoding='utf-8')\n"
                "print('build-ok', flush=True)\n"
            )
            seen_popen_kwargs: list[dict[str, object]] = []
            real_popen = subprocess.Popen

            def tracking_popen(*args, **kwargs):
                seen_popen_kwargs.append(dict(kwargs))
                return real_popen(*args, **kwargs)

            child_pid: int | None = None
            try:
                started = time.monotonic()
                with (
                    mock.patch.object(subprocess, "Popen", side_effect=tracking_popen),
                    mock.patch.object(dev_cli, "_stop_owned_process") as stop_mock,
                    mock.patch.object(dev_cli._WindowsProcessJob, "attach") as win_job_mock,
                ):
                    out = dev_cli.execute(
                        cfg,
                        [sys.executable, "-c", parent_script],
                        {},
                        "preserve-server-test",
                        15,
                        preserve_build_servers=True,
                    )
                elapsed = time.monotonic() - started
                self.assertIn("build-ok", out)
                self.assertLess(elapsed, 3.0)
                self.assertEqual(seen_popen_kwargs[0].get("start_new_session"), False)
                stop_mock.assert_not_called()
                win_job_mock.assert_not_called()

                child_pid = int(pid_file.read_text(encoding="utf-8").strip())
                self.assertIsNotNone(runtime.process_identity(child_pid), "Preserved daemon child should remain alive")
            finally:
                if child_pid is not None:
                    try:
                        os.kill(child_pid, signal.SIGKILL)
                    except ProcessLookupError:
                        pass

    @unittest.skipIf(os.name == "nt", "POSIX timeout test")
    def test_execute_preserve_build_servers_timeout_terminates_proc_without_killpg(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)
            with mock.patch.object(process_tree, "_signal_posix_group") as killpg_mock:
                with self.assertRaisesRegex(toolchain.ToolError, "timed out"):
                    dev_cli.execute(
                        cfg,
                        [sys.executable, "-c", "import time; time.sleep(30)"],
                        {},
                        "preserve-timeout",
                        1,
                        preserve_build_servers=True,
                    )
            killpg_mock.assert_not_called()

    def test_execute_auto_enables_preserve_build_servers_for_dotnet_on_windows(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)
            fake_proc = mock.MagicMock()
            fake_proc.pid = 7777
            fake_proc.returncode = 0
            fake_proc.poll.return_value = 0
            fake_proc.wait.return_value = 0
            fake_proc.stdout = io.StringIO("Build succeeded.\n")

            with (
                mock.patch.object(dev_cli.os, "name", "nt"),
                mock.patch.object(dev_cli.subprocess, "Popen", return_value=fake_proc) as popen_mock,
                mock.patch.object(dev_cli._WindowsProcessJob, "attach") as attach_mock,
                mock.patch.object(dev_cli, "_stop_owned_process") as stop_mock,
                mock.patch.object(runtime, "process_identity", return_value="100"),
            ):
                out = dev_cli.execute(cfg, ["C:/dotnet/dotnet.exe", "build", "App.sln"], {}, "win-dotnet", 30)

            self.assertIn("Build succeeded.", out)
            self.assertEqual(popen_mock.call_args.kwargs.get("start_new_session"), False)
            attach_mock.assert_not_called()
            stop_mock.assert_not_called()

    @unittest.skipIf(os.name == "nt", "POSIX surviving-child filter test")
    def test_has_surviving_owned_children_ignores_vbcscompiler_when_requested(self) -> None:
        fake_proc = mock.MagicMock()
        fake_proc.pid = 1000
        table = {1000: (1, "10"), 2001: (1000, "20"), 2002: (1000, "21")}

        with (
            mock.patch.object(runtime, "live_processes", return_value={}),
            mock.patch.object(runtime, "process_table", return_value=table),
            mock.patch.object(process_tree.os, "getsid", side_effect=lambda p: 1000),
            mock.patch.object(process_tree.os, "getpgid", side_effect=lambda p: 1000),
            mock.patch.object(process_tree, "_is_build_server_process", side_effect=lambda p: p == 2001),
        ):
            # Only PID 2001 (VBCSCompiler) and 2002 (normal child) -> still True because of 2002.
            self.assertTrue(process_tree._has_surviving_owned_children(fake_proc, None, ignore_build_servers=True))

        table_only_compiler = {1000: (1, "10"), 2001: (1000, "20")}
        with (
            mock.patch.object(runtime, "live_processes", return_value={}),
            mock.patch.object(runtime, "process_table", return_value=table_only_compiler),
            mock.patch.object(process_tree.os, "getsid", side_effect=lambda p: 1000),
            mock.patch.object(process_tree.os, "getpgid", side_effect=lambda p: 1000),
            mock.patch.object(process_tree, "_is_build_server_process", side_effect=lambda p: p == 2001),
        ):
            self.assertTrue(process_tree._has_surviving_owned_children(fake_proc, None, ignore_build_servers=False))
            self.assertFalse(process_tree._has_surviving_owned_children(fake_proc, None, ignore_build_servers=True))

    def test_parallel_run_check_spawns_subprocesses_for_disk_backed_gates_and_supports_phase3_hooks(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            proj = root / "tests/Core.Tests/Core.Tests.csproj"
            _write(proj, "<Project />")
            dll = root / "tests/Core.Tests/bin/Release/net10.0/Core.Tests.dll"
            _write(dll, "fake-dll")
            _write(root / "scripts/small.py", "x = 1\n")
            toml = root / "game_tools.toml"
            _write(
                toml,
                '[project]\nname = "Sample"\n\n'
                '[gates]\npython_tests = false\n\n'
                '[gates.file_size]\nenabled = true\nno_baseline = true\n\n'
                '[gates.localization]\nenabled = false\n\n'
                '[check]\nparallel = true\nmax_cpu = 4\n',
            )
            cfg = config.load_config(toml)

            exec_calls: list[tuple[str, list[str], dict[str, str]]] = []
            lock = threading.Lock()
            post_tasks_called: list[str] = []

            def fake_exec(c, argv, env, label, timeout, **kw):
                with lock:
                    exec_calls.append((label, list(argv), dict(env)))
                if label == "rule-tests":
                    res_arg = next(a for a in argv if a.startswith("--ResultsDirectory:"))
                    _write_trx(Path(res_arg.split(":", 1)[1]) / "vstest-results.trx", executed=2)
                return "SAMPLE_SMOKE_PASS\n"

            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})),
                mock.patch.object(dev_cli, "run_doctor", return_value=0),
                mock.patch.object(dev_cli, "run_restore", return_value=0),
                mock.patch.object(dev_cli, "run_build", return_value=0),
                mock.patch.object(dev_cli, "_native_preflight", return_value=Path("/fake/godot")),
                mock.patch.object(development, "run_godot_import", return_value=""),
                mock.patch.object(dev_cli, "execute", side_effect=fake_exec),
            ):
                rc = dev_cli.run_check(
                    cfg,
                    parallel=True,
                    timeout=60,
                    test_filter="TestCategory!=Slow",
                    smoke_engine_args=("--fixed-fps", "60"),
                    smoke_variants=(
                        ("godot-smoke-1", ("--smoke", "--smoke-shard", "1/2")),
                        ("godot-smoke-2", ("--smoke", "--smoke-shard", "2/2")),
                    ),
                    post_import_tasks=(
                        ("extra-native", lambda binary, env: post_tasks_called.append(str(binary))),
                    ),
                )

            self.assertEqual(rc, 0)
            by_label = {lbl: (argv, env) for lbl, argv, env in exec_calls}
            # 1. Disk-backed Phase 1 built-in gate runs via subprocess execute() with both --config and --root
            self.assertIn("check-file-size", by_label)
            gate_argv, _ = by_label["check-file-size"]
            self.assertIn("--config", gate_argv)
            self.assertIn("--root", gate_argv)
            self.assertEqual(gate_argv[gate_argv.index("--root") + 1], str(cfg.root))
            self.assertIn("check-file-size", gate_argv)
            # 2. test_filter forwarded to vstest
            self.assertIn("rule-tests", by_label)
            self.assertIn("--TestCaseFilter:TestCategory!=Slow", by_label["rule-tests"][0])
            # 3. Smoke variants + engine args run with isolated XDG_DATA_HOME
            self.assertIn("godot-smoke-1", by_label)
            self.assertIn("godot-smoke-2", by_label)
            s1_argv, s1_env = by_label["godot-smoke-1"]
            s2_argv, s2_env = by_label["godot-smoke-2"]
            self.assertIn("--fixed-fps", s1_argv)
            self.assertIn("1/2", s1_argv)
            self.assertIn("2/2", s2_argv)
            self.assertNotEqual(s1_env["XDG_DATA_HOME"], s2_env["XDG_DATA_HOME"])
            # 4. post_import_tasks received preflight binary
            self.assertEqual(post_tasks_called, ["/fake/godot"])

    def test_sequential_run_check_forwards_test_filter(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            proj = root / "tests/Core.Tests/Core.Tests.csproj"
            _write(proj, "<Project />")
            cfg = config.parse_config_dict(
                {"project": {"name": "Sample"}, "gates": {"file_size": False, "localization": False, "python_tests": False}},
                root=root,
            )
            seen_argv: list[str] = []

            def fake_exec(c, argv, env, label, timeout, **kw):
                seen_argv.extend(argv)
                trx_dir = Path(argv[argv.index("--results-directory") + 1])
                _write_trx(trx_dir / "Core.Tests.trx", executed=1)
                return ""

            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})),
                mock.patch.object(dev_cli, "execute", side_effect=fake_exec),
            ):
                rc = dev_cli.run_check(cfg, parallel=False, only=("test",), test_filter="Category!=Long", timeout=30)

            self.assertEqual(rc, 0)
            self.assertIn("--filter", seen_argv)
            self.assertIn("Category!=Long", seen_argv)

    def test_parallel_gate_forwards_root_override_when_config_outside_root(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            base = Path(tmp)
            cfg_dir = base / "external-config"
            checkout_root = base / "checkout"
            checkout_root.mkdir(parents=True)
            toml = cfg_dir / "game_tools.toml"
            _write(
                toml,
                '[project]\nname = "Sample"\n\n'
                '[gates]\npython_tests = false\n\n'
                '[gates.file_size]\nenabled = true\nno_baseline = true\n\n'
                '[gates.localization]\nenabled = false\n',
            )
            cfg = config.load_config(toml, root_override=checkout_root)
            seen_argv: list[str] = []

            def fake_exec(c, argv, env, label, timeout, **kw):
                seen_argv.extend(argv)
                return ""

            with mock.patch.object(dev_cli, "execute", side_effect=fake_exec):
                rc = dev_cli.run_check(cfg, parallel=True, gates_only=True, timeout=30)

            self.assertEqual(rc, 0)
            self.assertEqual(seen_argv[seen_argv.index("--config") + 1], str(toml.resolve()))
            self.assertEqual(seen_argv[seen_argv.index("--root") + 1], str(checkout_root.resolve()))

    def test_run_test_rejects_simultaneous_category_and_test_filter(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=Path(tmp))
            with self.assertRaisesRegex(toolchain.ToolError, "either category or test_filter"):
                dev_cli.run_test(cfg, 30, category="Fast", test_filter="Name~Foo", dotnet_env=("dotnet", {}))


if __name__ == "__main__":
    unittest.main()
