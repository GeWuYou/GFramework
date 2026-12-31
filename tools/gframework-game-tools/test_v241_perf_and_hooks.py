# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for gframework-game-tools v2.4.1 build-server preservation, Phase 1 subprocess gates, and Phase 3 hooks."""
from __future__ import annotations

import io
import errno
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


def _pid_alive(pid: int) -> bool:
    try:
        os.kill(pid, 0)
        return True
    except ProcessLookupError:
        return False
    except PermissionError:
        return True


class V241PerfAndHooksTests(unittest.TestCase):
    def test_version_is_2_4_1_and_dotnet_detection(self) -> None:
        self.assertEqual(__version__, "2.4.1")
        self.assertTrue(dev_cli._is_dotnet_invocation(["dotnet", "build"]))
        self.assertTrue(dev_cli._is_dotnet_invocation(["/home/user/.dotnet/dotnet", "restore"]))
        self.assertTrue(dev_cli._is_dotnet_invocation(["C:/Program Files/dotnet/dotnet.exe", "vstest"]))
        self.assertFalse(dev_cli._is_dotnet_invocation([sys.executable, "-c", "pass"]))
        self.assertFalse(dev_cli._is_dotnet_invocation([]))

    @unittest.skipUnless(sys.platform.startswith("linux"), "Linux procfs compiler-server preservation test")
    def test_execute_preserve_build_servers_keeps_vbcscompiler_alive_and_cleans_pipe_holder(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)
            daemon_pid_file = root / "vbcs.pid"
            # 1. Normal exit with a closed-stdio compiler-server child -> preserved without _stop_owned_process.
            daemon_script = (
                "import pathlib, subprocess, sys\n"
                f"pid_file = pathlib.Path({str(daemon_pid_file)!r})\n"
                "child = subprocess.Popen(\n"
                "    [sys.executable, '-c', 'import time; time.sleep(30)', 'VBCSCompiler.dll'],\n"
                "    stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,\n"
                ")\n"
                "pid_file.write_text(str(child.pid), encoding='utf-8')\n"
                "print('build-ok', flush=True)\n"
            )
            daemon_pid: int | None = None
            try:
                started = time.monotonic()
                with (
                    mock.patch.object(dev_cli, "_stop_owned_process") as stop_mock,
                    mock.patch.object(dev_cli._WindowsProcessJob, "attach") as win_job_mock,
                ):
                    out = dev_cli.execute(
                        cfg,
                        [sys.executable, "-c", daemon_script],
                        {},
                        "preserve-server-test",
                        15,
                        preserve_build_servers=True,
                    )
                self.assertIn("build-ok", out)
                self.assertLess(time.monotonic() - started, 3.0)
                stop_mock.assert_not_called()
                win_job_mock.assert_not_called()
                daemon_pid = int(daemon_pid_file.read_text(encoding="utf-8").strip())
                self.assertTrue(_pid_alive(daemon_pid), "Preserved VBCSCompiler child should remain alive")
            finally:
                if daemon_pid is not None:
                    try:
                        os.kill(daemon_pid, signal.SIGKILL)
                    except ProcessLookupError:
                        pass

            # 2. Normal exit with BOTH a VBCSCompiler daemon AND a stdout pipe-holding child:
            #    pipe-holder MUST be terminated and full stdout returned, while VBCSCompiler stays alive!
            pipe_pid_file = root / "pipe.pid"
            vbcs2_pid_file = root / "vbcs2.pid"
            mixed_script = (
                "import pathlib, subprocess, sys\n"
                f"vbcs_file = pathlib.Path({str(vbcs2_pid_file)!r})\n"
                f"pipe_file = pathlib.Path({str(pipe_pid_file)!r})\n"
                "vbcs = subprocess.Popen(\n"
                "    [sys.executable, '-c', 'import time; time.sleep(30)', 'VBCSCompiler.dll'],\n"
                "    stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,\n"
                ")\n"
                "holder = subprocess.Popen([sys.executable, '-c', 'import time; time.sleep(30)'])\n"
                "vbcs_file.write_text(str(vbcs.pid), encoding='utf-8')\n"
                "pipe_file.write_text(str(holder.pid), encoding='utf-8')\n"
                "print('mixed-parent-done', flush=True)\n"
            )
            vbcs2_pid: int | None = None
            try:
                started = time.monotonic()
                out2 = dev_cli.execute(
                    cfg,
                    [sys.executable, "-c", mixed_script],
                    {},
                    "preserve-with-pipe-holder",
                    15,
                    preserve_build_servers=True,
                )
                self.assertIn("mixed-parent-done", out2)
                self.assertLess(time.monotonic() - started, 8.0)
                pipe_pid = int(pipe_pid_file.read_text(encoding="utf-8").strip())
                vbcs2_pid = int(vbcs2_pid_file.read_text(encoding="utf-8").strip())
                end = time.monotonic() + 2.0
                while _pid_alive(pipe_pid) and time.monotonic() < end:
                    time.sleep(0.05)
                self.assertFalse(_pid_alive(pipe_pid), f"Pipe-holding child {pipe_pid} survived exit")
                self.assertTrue(_pid_alive(vbcs2_pid), f"VBCSCompiler daemon {vbcs2_pid} was unexpectedly killed")
            finally:
                if vbcs2_pid is not None:
                    try:
                        os.kill(vbcs2_pid, signal.SIGKILL)
                    except ProcessLookupError:
                        pass

    @unittest.skipUnless(sys.platform.startswith("linux"), "Linux explicit preserve_build_servers=False test")
    def test_execute_explicit_preserve_build_servers_false_stops_vbcscompiler(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)
            pid_file = root / "vbcs_stop.pid"
            script = (
                "import pathlib, subprocess, sys\n"
                f"pid_file = pathlib.Path({str(pid_file)!r})\n"
                "child = subprocess.Popen(\n"
                "    [sys.executable, '-c', 'import time; time.sleep(30)', 'VBCSCompiler.dll'],\n"
                "    stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,\n"
                ")\n"
                "pid_file.write_text(str(child.pid), encoding='utf-8')\n"
                "print('stop-ok', flush=True)\n"
            )
            out = dev_cli.execute(
                cfg,
                [sys.executable, "-c", script],
                {},
                "no-preserve-server",
                15,
                preserve_build_servers=False,
            )
            self.assertIn("stop-ok", out)
            child_pid = int(pid_file.read_text(encoding="utf-8").strip())
            end = time.monotonic() + 2.0
            while _pid_alive(child_pid) and time.monotonic() < end:
                time.sleep(0.05)
            self.assertFalse(_pid_alive(child_pid), "Explicit preserve_build_servers=False must stop VBCSCompiler")

    @unittest.skipUnless(sys.platform.startswith("linux"), "Linux timeout selective-kill test")
    def test_execute_preserve_build_servers_timeout_stops_proc_without_killpg(self) -> None:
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
                mock.patch.object(dev_cli, "_is_windows", return_value=True),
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
            self.assertIn("check-file-size", by_label)
            gate_argv, _ = by_label["check-file-size"]
            self.assertIn("--config", gate_argv)
            self.assertIn("--root", gate_argv)
            self.assertEqual(gate_argv[gate_argv.index("--root") + 1], str(cfg.root))
            self.assertIn("check-file-size", gate_argv)
            self.assertIn("rule-tests", by_label)
            self.assertIn("--TestCaseFilter:TestCategory!=Slow", by_label["rule-tests"][0])
            self.assertIn("godot-smoke-1", by_label)
            self.assertIn("godot-smoke-2", by_label)
            s1_argv, s1_env = by_label["godot-smoke-1"]
            s2_argv, s2_env = by_label["godot-smoke-2"]
            self.assertIn("--fixed-fps", s1_argv)
            self.assertIn("1/2", s1_argv)
            self.assertIn("2/2", s2_argv)
            self.assertNotEqual(s1_env["XDG_DATA_HOME"], s2_env["XDG_DATA_HOME"])
            self.assertEqual(post_tasks_called, ["/fake/godot"])

    def test_sequential_run_check_and_multi_project_test_filter_aggregates_trx_counts(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(root / "tests/A.Tests/A.Tests.csproj", "<Project />")
            _write(root / "tests/B.Tests/B.Tests.csproj", "<Project />")
            cfg = config.parse_config_dict(
                {"project": {"name": "Sample"}, "gates": {"file_size": False, "localization": False, "python_tests": False}},
                root=root,
            )
            seen_argvs: list[list[str]] = []

            def fake_exec_split(c, argv, env, label, timeout, **kw):
                seen_argvs.append(list(argv))
                trx_dir = Path(argv[argv.index("--results-directory") + 1])
                trx_name = argv[argv.index("--logger") + 1].split("LogFileName=", 1)[1]
                # Project A matches 0 tests, Project B matches 2 tests -> aggregate > 0 passes!
                _write_trx(trx_dir / trx_name, executed=(0 if label == "test-A.Tests" else 2))
                return ""

            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})),
                mock.patch.object(dev_cli, "execute", side_effect=fake_exec_split),
            ):
                rc = dev_cli.run_check(cfg, parallel=False, only=("test",), test_filter="Category!=Long", timeout=30)

            self.assertEqual(rc, 0)
            self.assertEqual(len(seen_argvs), 2)
            for argv in seen_argvs:
                self.assertIn("--filter", argv)
                self.assertIn("Category!=Long", argv)

            # When all projects execute 0 tests under test_filter -> must fail!
            def fake_exec_zero(c, argv, env, label, timeout, **kw):
                trx_dir = Path(argv[argv.index("--results-directory") + 1])
                trx_name = argv[argv.index("--logger") + 1].split("LogFileName=", 1)[1]
                _write_trx(trx_dir / trx_name, executed=0)
                return ""

            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})),
                mock.patch.object(dev_cli, "execute", side_effect=fake_exec_zero),
            ):
                with self.assertRaisesRegex(toolchain.ToolError, "executed 0 tests across 2"):
                    dev_cli.run_test(cfg, 30, test_filter="Category=DoesNotExist", skip_python_tests=True, dotnet_env=("dotnet", {}))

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

    @unittest.skipUnless(sys.platform.startswith("linux"), "Linux pidfd identity verification test")
    def test_signal_posix_pids_verifies_birth_identity_and_skips_recycled_pid(self) -> None:
        sent: list[tuple[int, int]] = []
        closed: list[int] = []
        with (
            mock.patch.object(process_tree.os, "pidfd_open", return_value=99, create=True),
            mock.patch.object(process_tree.signal, "pidfd_send_signal", side_effect=lambda fd, s: sent.append((fd, s)), create=True),
            mock.patch.object(process_tree.os, "close", side_effect=lambda fd: closed.append(fd)),
            mock.patch.object(runtime, "process_identity", side_effect=lambda pid: "orig-birth" if pid == 2001 else "recycled-birth"),
            mock.patch.object(process_tree.os, "getsid", return_value=1000),
            mock.patch.object(process_tree.os, "getpgid", return_value=1000),
        ):
            process_tree._signal_posix_pids(1000, {2001: "orig-birth", 2002: "old-birth"}, signal.SIGTERM)

        self.assertEqual(sent, [(99, signal.SIGTERM)])
        self.assertEqual(closed, [99, 99])

    @unittest.skipUnless(sys.platform.startswith("linux"), "Linux pidfd blocked fallback test")
    def test_signal_posix_pids_falls_back_to_verified_kill_when_pidfd_blocked(self) -> None:
        killed: list[tuple[int, int]] = []
        with (
            mock.patch.object(process_tree.os, "pidfd_open", side_effect=OSError(errno.ENOSYS, "Function not implemented"), create=True),
            mock.patch.object(process_tree.signal, "pidfd_send_signal", mock.MagicMock(), create=True),
            mock.patch.object(process_tree.os, "kill", side_effect=lambda pid, s: killed.append((pid, s))),
            mock.patch.object(runtime, "process_identity", side_effect=lambda pid: "orig-birth" if pid == 2001 else "recycled-birth"),
            mock.patch.object(process_tree.os, "getsid", return_value=1000),
            mock.patch.object(process_tree.os, "getpgid", return_value=1000),
        ):
            pidfd_ok = process_tree._signal_posix_pids(1000, {2001: "orig-birth", 2002: "old-birth"}, signal.SIGTERM)

        self.assertFalse(pidfd_ok)
        self.assertEqual(killed, [(2001, signal.SIGTERM)])


if __name__ == "__main__":
    unittest.main()
