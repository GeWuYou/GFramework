# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Comprehensive tests for gframework-game-tools 2.3.0 CLI exposure, DAG check, extra_rules, and promoted static gates."""
from __future__ import annotations

from contextlib import redirect_stderr, redirect_stdout
import io
import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest import mock

from gframework_game_tools import (
    __version__,
    ai_sync,
    cli,
    config,
    dev_cli,
    dev_probe,
    development,
    gate_cli,
    localization_hygiene,
    localization_ref_check,
    test_runners,
    toolchain,
    ui_chrome_gate,
    ui_layout_guards,
    ui_theme_gate,
)


def _write(path: Path, text: str) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8")


def _run_cli(argv: list[str]) -> tuple[int, str, str]:
    out = io.StringIO()
    err = io.StringIO()
    with redirect_stdout(out), redirect_stderr(err):
        rc = cli.main(argv)
    return rc, out.getvalue(), err.getvalue()


def _write_trx(path: Path, executed: int) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(
        '<?xml version="1.0" encoding="utf-8"?>'
        f'<TestRun><ResultSummary outcome="Completed"><Counters total="{executed}" executed="{executed}" passed="{executed}" /></ResultSummary></TestRun>',
        encoding="utf-8",
    )


class CgroupAndStreamingTests(unittest.TestCase):
    def test_effective_cpu_count_reads_cgroup_v2_and_v1(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            cg = Path(tmp)
            # cgroup v2: 200000 / 100000 -> 2 CPUs
            _write(cg / "cpu.max", "200000 100000\n")
            with mock.patch("os.cpu_count", return_value=16):
                self.assertEqual(development.effective_cpu_count(cgroup_root=cg), 2)
                self.assertEqual(development.msbuild_budget_args(), ["-m:4", "-nodeReuse:false"])
                self.assertEqual(development.msbuild_budget_args(2), ["-m:2", "-nodeReuse:false"])

            # cgroup v2 "max" falls through to cgroup v1 (300000 / 100000 -> 3 CPUs)
            _write(cg / "cpu.max", "max 100000\n")
            _write(cg / "cpu/cpu.cfs_quota_us", "300000\n")
            _write(cg / "cpu/cpu.cfs_period_us", "100000\n")
            with mock.patch("os.cpu_count", return_value=16):
                self.assertEqual(development.effective_cpu_count(cgroup_root=cg), 3)

            # Unlimited cgroup v1 (-1) falls back to host CPU count
            _write(cg / "cpu/cpu.cfs_quota_us", "-1\n")
            with mock.patch("os.cpu_count", return_value=8):
                self.assertEqual(development.effective_cpu_count(cgroup_root=cg), 8)

    def test_execute_streams_full_log_to_disk_with_bounded_ram_tail_and_marker_detection(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict({"project": {"name": "Sample", "smoke_marker": "EARLY_MARKER"}}, root=root)
            script = (
                "print('EARLY_MARKER')\n"
                "for i in range(60):\n"
                "    print('LINE_' + str(i) + '_' + 'X' * 80)\n"
            )
            out = io.StringIO()
            with redirect_stdout(out):
                tail = dev_cli.execute(
                    cfg,
                    [sys.executable, "-c", script],
                    {},
                    "stream-test",
                    30,
                    require_marker=True,
                    max_buffer_chars=400,
                )
            # Tail buffer is bounded, yet EARLY_MARKER at line 1 was still detected!
            self.assertLessEqual(len(tail), 500)
            log_file = root / "artifacts/logs/stream-test.log"
            full_log = log_file.read_text(encoding="utf-8")
            self.assertIn("EARLY_MARKER", full_log)
            self.assertIn("LINE_59_", full_log)

    def test_execute_caps_single_long_line_ram_and_detects_marker_across_chunk_boundary(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)
            # Emit a marker line split across the 65536-byte read chunk boundary, followed by a 2 MiB single line.
            script = (
                "import sys\n"
                "sys.stdout.write('A' * 65525 + '\\nCHUNK_BOUNDARY_MARKER\\n' + 'B' * (2 * 1024 * 1024))\n"
                "sys.stdout.flush()\n"
            )
            out = io.StringIO()
            with redirect_stdout(out):
                tail = dev_cli.execute(
                    cfg,
                    [sys.executable, "-c", script],
                    {},
                    "single-long-line",
                    30,
                    require_marker=True,
                    expected_marker="CHUNK_BOUNDARY_MARKER",
                    max_buffer_chars=4096,
                )
            self.assertLessEqual(len(tail), 4096)
            log_file = root / "artifacts/logs/single-long-line.log"
            self.assertGreaterEqual(log_file.stat().st_size, 2 * 1024 * 1024)

    def test_dev_probe_detects_marker_before_large_trailing_output(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)
            report_path = root / "artifacts/dev-probe/report.json"
            probe_script = (
                "import json, pathlib\n"
                f"p = pathlib.Path({str(report_path)!r})\n"
                "p.parent.mkdir(parents=True, exist_ok=True)\n"
                "p.write_text(json.dumps({'schemaVersion': 1, 'ok': True, 'passedSteps': 1, 'totalDurationMs': 5.0}), encoding='utf-8')\n"
                "print('DEV_PROBE_PASS')\n"
                "for _ in range(700):\n"
                "    print('TRAILING_' + 'Z' * 1000)\n"
            )
            import argparse

            args = argparse.Namespace(
                script="wait 1",
                script_file=None,
                report=report_path,
                resolution="1280x720",
                skip_import=True,
                timeout=30,
            )

            def fake_capture(binary, env, resolution, capture_args, timeout, *, game, execute):
                execute([sys.executable, "-c", probe_script], env, "dev-probe", timeout, native=True, require_marker=True)

            orig_execute = dev_cli.execute

            def bounded_execute(*a, **kw):
                kw.setdefault("max_buffer_chars", 4096)
                return orig_execute(*a, **kw)

            out = io.StringIO()
            with (
                mock.patch.object(dev_cli, "execute", side_effect=bounded_execute),
                mock.patch.object(development, "run_isolated_capture", side_effect=fake_capture),
                redirect_stdout(out),
            ):
                rc = dev_probe.run_dev_probe(
                    args,
                    root=root,
                    game_dir=root / "game",
                    dotnet="dotnet",
                    environment={},
                    native_preflight_fn=lambda *a, **kw: Path("/fake/godot"),
                    native_args_fn=lambda *a, **kw: [],
                    execute_fn=dev_cli._make_execute_callback(cfg),
                )
            self.assertEqual(rc, 0)
            self.assertIn("Dev probe passed", out.getvalue())


class ExposedCliCommandsAndParallelDagTests(unittest.TestCase):
    def test_cli_exposes_all_new_v230_subcommands_in_help(self) -> None:
        parser = cli.build_parser()
        help_text = parser.format_help()
        for cmd in (
            "audit",
            "dev-probe",
            "check-font-glyphs",
            "test",
            "net-smoke",
            "snapshot",
            "editor",
            "check-export-hygiene",
            "check-docs",
        ):
            self.assertIn(cmd, help_text)

    def test_test_command_verifies_trx_executed_and_supports_category(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            proj = root / "tests/Unit/Unit.csproj"
            _write(proj, "<Project />")
            cfg = config.parse_config_dict({"project": {"name": "Sample"}, "gates": {"python_tests": False}}, root=root)

            # 0 executed tests in TRX must fail
            def fake_exec_zero(c, argv, env, label, timeout, **kw):
                trx_dir = Path(argv[argv.index("--results-directory") + 1])
                _write_trx(trx_dir / "Unit.trx", executed=0)
                return ""

            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})),
                mock.patch.object(dev_cli, "execute", side_effect=fake_exec_zero),
            ):
                with self.assertRaisesRegex(toolchain.ToolError, "executed 0 tests"):
                    dev_cli.run_test(cfg, 60)

            # >0 executed tests passes
            def fake_exec_ok(c, argv, env, label, timeout, **kw):
                trx_dir = Path(argv[argv.index("--results-directory") + 1])
                _write_trx(trx_dir / "Unit.trx", executed=5)
                return ""

            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})),
                mock.patch.object(dev_cli, "execute", side_effect=fake_exec_ok),
            ):
                self.assertEqual(dev_cli.run_test(cfg, 60), 0)

            # --category delegates to test_runners.run_nunit_category_suite
            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})),
                mock.patch.object(test_runners, "run_nunit_category_suite", return_value=None) as cat_mock,
            ):
                rc, _, err = _run_cli(["--root", str(root), "test", "--category", "BalanceSim"])
                # Fails without game_tools.toml; write toml and re-run
            _write(root / "game_tools.toml", '[project]\nname = "Sample"\n')
            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})),
                mock.patch.object(test_runners, "run_nunit_category_suite", return_value=None) as cat_mock,
            ):
                rc, _, err = _run_cli(["--config", str(root / "game_tools.toml"), "test", "--category", "BalanceSim"])
                self.assertEqual(rc, 0, err)
                cat_mock.assert_called_once()
                self.assertEqual(cat_mock.call_args.args[2], "BalanceSim")

    def test_parallel_dag_check_single_preflight_vstest_fast_only_skip(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            proj = root / "tests/Core.Tests/Core.Tests.csproj"
            _write(proj, "<Project />")
            dll = root / "tests/Core.Tests/bin/Release/net10.0/Core.Tests.dll"
            _write(dll, "fake-dll")
            _write(
                root / "scripts/tests/test_ok.py",
                "import unittest\nclass T(unittest.TestCase):\n    def test_a(self): self.assertTrue(True)\n",
            )
            toml = root / "game_tools.toml"
            _write(
                toml,
                '[project]\nname = "Sample"\n\n'
                '[gates]\nfile_size = false\nlocalization = false\npython_tests = true\n\n'
                '[check]\nparallel = true\nmax_cpu = 2\n',
            )
            cfg = config.load_config(toml)
            self.assertTrue(cfg.check.parallel)
            self.assertEqual(cfg.check.max_cpu, 2)

            events: list[str] = []

            def fake_exec(c, argv, env, label, timeout, **kw):
                events.append(label)
                if label == "rule-tests":
                    self.assertIn("vstest", argv)
                    res_arg = next(a for a in argv if a.startswith("--ResultsDirectory:"))
                    _write_trx(Path(res_arg.split(":", 1)[1]) / "vstest-results.trx", executed=4)
                return "SAMPLE_SMOKE_PASS\n"

            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})),
                mock.patch.object(dev_cli, "run_doctor", side_effect=lambda c: events.append("doctor") or 0),
                mock.patch.object(dev_cli, "run_restore", side_effect=lambda c, conf, rid, *a, **kw: events.append(f"restore:{conf}") or 0),
                mock.patch.object(dev_cli, "run_build", side_effect=lambda c, *a, **kw: events.append("build") or 0),
                mock.patch.object(dev_cli, "_native_preflight", side_effect=lambda *a, **kw: events.append("preflight") or Path("/fake/godot")),
                mock.patch.object(development, "run_godot_import", side_effect=lambda *a, **kw: events.append("import") or ""),
                mock.patch.object(dev_cli, "execute", side_effect=fake_exec),
            ):
                rc = dev_cli.run_check(cfg, timeout=60)
            self.assertEqual(rc, 0)
            # Single Debug preflight shared by both import and smoke!
            self.assertEqual(events.count("preflight"), 1)
            self.assertIn("rule-tests", events)
            self.assertIn("import", events)
            self.assertIn("godot-smoke", events)

            # --fast skips import and smoke (no preflight!)
            events.clear()
            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})),
                mock.patch.object(dev_cli, "run_doctor", side_effect=lambda c: events.append("doctor") or 0),
                mock.patch.object(dev_cli, "run_restore", side_effect=lambda c, conf, rid, *a, **kw: events.append(f"restore:{conf}") or 0),
                mock.patch.object(dev_cli, "run_build", side_effect=lambda c, *a, **kw: events.append("build") or 0),
                mock.patch.object(dev_cli, "_native_preflight", side_effect=lambda *a, **kw: events.append("preflight") or Path("/fake/godot")),
                mock.patch.object(dev_cli, "execute", side_effect=fake_exec),
            ):
                rc_fast = dev_cli.run_check(cfg, fast=True, timeout=60)
            self.assertEqual(rc_fast, 0)
            self.assertNotIn("preflight", events)
            self.assertNotIn("import", events)
            self.assertNotIn("godot-smoke", events)

            # --only doctor runs only doctor; unknown step fails cleanly
            events.clear()
            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})),
                mock.patch.object(dev_cli, "run_doctor", side_effect=lambda c: events.append("doctor") or 0),
            ):
                self.assertEqual(dev_cli.run_check(cfg, parallel=False, only=("doctor",)), 0)
            self.assertEqual(events, ["doctor"])

            with self.assertRaisesRegex(toolchain.ToolError, "Unknown --only"):
                dev_cli.run_check(cfg, only=("nonexistent-step",))

    def test_only_post_restore_extra_step_and_skip_tool_tests_in_both_modes(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            proj = root / "tests/Core.Tests/Core.Tests.csproj"
            _write(proj, "<Project />")
            dll = root / "tests/Core.Tests/bin/Release/net10.0/Core.Tests.dll"
            _write(dll, "fake-dll")
            marker_file = root / "artifacts/post_hook_ran.txt"
            # Failing Python test that MUST be skipped when --skip tool-tests is passed.
            _write(
                root / "scripts/tests/test_fail.py",
                "import unittest\nclass F(unittest.TestCase):\n    def test_boom(self): self.fail('should be skipped')\n",
            )
            toml = root / "game_tools.toml"
            _write(
                toml,
                '[project]\nname = "Sample"\n\n'
                '[gates]\nfile_size = false\nlocalization = false\npython_tests = true\n\n'
                '[[gates.extra]]\n'
                'name = "post-hook"\n'
                f'command = ["{sys.executable}", "-c", "from pathlib import Path; p = Path(\'artifacts/post_hook_ran.txt\'); p.parent.mkdir(parents=True, exist_ok=True); p.write_text(\'ok\')"]\n'
                'after_restore = true\n',
            )
            cfg = config.load_config(toml)

            # 1. --only extra:post-hook executes cleanly in both sequential and parallel modes without requiring .NET.
            for par in (False, True):
                if marker_file.exists():
                    marker_file.unlink()
                rc = dev_cli.run_check(cfg, parallel=par, only=("extra:post-hook",), timeout=30)
                self.assertEqual(rc, 0)
                self.assertTrue(marker_file.is_file(), f"post-hook did not run with parallel={par}")

            # 2. --skip tool-tests skips Python tests even while C# `test` stays selected in both modes.
            def fake_exec(c, argv, env, label, timeout, **kw):
                if label == "rule-tests" or label.startswith("test-"):
                    if "--results-directory" in argv:
                        trx_dir = Path(argv[argv.index("--results-directory") + 1])
                        _write_trx(trx_dir / "Core.Tests.trx", executed=3)
                    else:
                        res_arg = next(a for a in argv if a.startswith("--ResultsDirectory:"))
                        _write_trx(Path(res_arg.split(":", 1)[1]) / "vstest-results.trx", executed=3)
                return ""

            for par in (False, True):
                with (
                    mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})),
                    mock.patch.object(dev_cli, "execute", side_effect=fake_exec),
                ):
                    rc = dev_cli.run_check(cfg, parallel=par, only=("test",), skip=("tool-tests",), timeout=30)
                    self.assertEqual(rc, 0, f"--skip tool-tests failed in parallel={par}")

    def test_parallel_python_tests_discovers_nested_importable_subpackages(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(root / "scripts/tests/test_root.py", "import unittest\nclass R(unittest.TestCase):\n    def test_r(self): self.assertTrue(True)\n")
            _write(root / "scripts/tests/integration/__init__.py", "")
            _write(root / "scripts/tests/integration/helper.py", "VAL = 42\n")
            _write(
                root / "scripts/tests/integration/test_nested.py",
                "import unittest\nfrom .helper import VAL\n"
                "class N(unittest.TestCase):\n    def test_n(self): self.assertEqual(VAL, 42)\n",
            )
            # Non-package subdir without __init__.py should be ignored just like unittest discover.
            _write(root / "scripts/tests/non_pkg/test_ignored.py", "raise RuntimeError('should not be discovered')\n")
            cfg = config.parse_config_dict({"project": {"name": "Sample"}}, root=root)

            discovered = dev_cli._discover_python_test_files(root / "scripts/tests")
            rel_names = [p.relative_to(root / "scripts/tests").as_posix() for p in discovered]
            self.assertEqual(rel_names, ["integration/test_nested.py", "test_root.py"])
            dev_cli.run_python_tests_parallel(cfg, {}, 30)
            log_text = (root / "artifacts/logs/tool-tests.log").read_text(encoding="utf-8")
            self.assertIn("=== integration/test_nested.py (exit=0,", log_text)
            self.assertIn("=== test_root.py (exit=0,", log_text)

            # A failing nested test must fail the parallel runner.
            _write(
                root / "scripts/tests/integration/test_nested.py",
                "import unittest\nclass N(unittest.TestCase):\n    def test_fail(self): self.fail('nested boom')\n",
            )
            with self.assertRaisesRegex(toolchain.ToolError, "integration/test_nested.py"):
                dev_cli.run_python_tests_parallel(cfg, {}, 30)

    def test_editor_ai_audit_dev_probe_net_smoke_and_snapshot_dispatch(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            toml = root / "game_tools.toml"
            _write(toml, '[project]\nname = "Sample"\n')
            with mock.patch.object(dev_cli, "run_audit", return_value=0) as m_audit:
                rc, _, err = _run_cli(["--config", str(toml), "audit", "--resolution", "1280x720"])
                self.assertEqual(rc, 0, err)
                m_audit.assert_called_once()
            with mock.patch.object(dev_cli, "run_dev_probe", return_value=0) as m_probe:
                rc, _, err = _run_cli(["--config", str(toml), "dev-probe", "--script", "wait 1"])
                self.assertEqual(rc, 0, err)
                m_probe.assert_called_once()
            with mock.patch.object(dev_cli, "run_net_smoke", return_value=0) as m_net:
                rc, _, err = _run_cli(["--config", str(toml), "net-smoke", "--port", "7777"])
                self.assertEqual(rc, 0, err)
                m_net.assert_called_once()
            with mock.patch.object(dev_cli, "run_editor", return_value=0) as m_ed:
                rc, _, err = _run_cli(["--config", str(toml), "editor", "--ai", "--http-port", "6080", "--ws-port", "6081"])
                self.assertEqual(rc, 0, err)
                m_ed.assert_called_once()
                self.assertTrue(m_ed.call_args.kwargs["ai"])
            with mock.patch.object(dev_cli, "run_snapshot", return_value=0) as m_snap:
                rc, _, err = _run_cli(["--config", str(toml), "snapshot", "version", "--json"])
                self.assertEqual(rc, 0, err)
                m_snap.assert_called_once()
                self.assertEqual(m_snap.call_args.args[1], ["version", "--json"])


class ExtraRulesAndPromotedStaticGatesTests(unittest.TestCase):
    def test_declarative_extra_rules_hook_loading_and_traversal_rejection(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(
                root / "scripts/custom_rules.py",
                "from gframework_game_tools.ui_theme_gate import UiThemeDiagnostic\n"
                "def check_brand(root, cfg):\n"
                "    return [UiThemeDiagnostic('game/hud.tscn', 1, 'UIT999', 'custom hook fired')]\n",
            )
            _write(
                root / "game_tools.toml",
                '[project]\nname = "Sample"\n\n'
                '[gates.ui_theme]\n'
                'enabled = true\n'
                'extra_rules = ["scripts/custom_rules.py:check_brand"]\n',
            )
            rc, out, _ = _run_cli(["--config", str(root / "game_tools.toml"), "check-ui-theme", "--json"])
            self.assertEqual(rc, 1)
            payload = json.loads(out)
            self.assertTrue(any(d["code"] == "UIT999" for d in payload["diagnostics"]), payload)

            # File-based hook using `from __future__ import annotations` + `@dataclass` must load cleanly.
            _write(
                root / "scripts/dc_rules.py",
                "from __future__ import annotations\n"
                "from dataclasses import dataclass\n"
                "from gframework_game_tools.ui_theme_gate import UiThemeDiagnostic\n\n"
                "@dataclass(frozen=True)\n"
                "class Finding:\n"
                "    code: str\n"
                "    msg: str\n\n"
                "def check_dc(root, cfg):\n"
                "    f = Finding('UIT998', 'dataclass hook ok')\n"
                "    return [UiThemeDiagnostic('game/hud.tscn', 2, f.code, f.msg)]\n",
            )
            rules = gate_cli.load_extra_rules(root, ("scripts/dc_rules.py:check_dc",))
            self.assertEqual(len(rules), 1)
            dc_diags = list(rules[0](root, ui_theme_gate.UiThemeGateConfig()))
            self.assertEqual([(d.code, d.message) for d in dc_diags], [("UIT998", "dataclass hook ok")])

            # Traversal outside repo root is rejected
            with self.assertRaisesRegex(toolchain.ToolError, "relative"):
                gate_cli.load_extra_rules(root, ("../outside.py:fn",))

    def test_promoted_ui_theme_cs_uit_rules(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(
                root / "game/theme.tres",
                '[gd_resource type="Theme" format=3]\n'
                '[resource]\n'
                'PrimaryButton/base_type = &"Button"\n'
                'UiPalette/colors/ink = Color(1, 1, 1, 1)\n'
                'UiTypography/font_sizes/body = 16\n'
                'UiSpacing/constants/sm = 8\n',
            )
            _write(
                root / "game/UiTokens.cs",
                'class UiTokens {\n'
                '  static readonly UiColorToken Missing = new("missing_color");\n'
                '  static readonly UiColorToken Ink = new("ink");\n'
                '}\n',
            )
            _write(
                root / "game/View.cs",
                'class View {\n'
                '  void Build() {\n'
                '    label.AddThemeFontSizeOverride("font_size", 14);\n'
                '    var box = new StyleBoxFlat();\n'
                '    var col = new Color(1, 0, 0);\n'
                '    var hex = "#FF00AA";\n'
                '    btn.ThemeTypeVariation = "UnknownVar";\n'
                '    var okBtn = new Button { ThemeTypeVariation = "PrimaryButton", Text = "Play" };\n'
                '    GodotButtonFeedback.Attach(btn, reducedMotion: false);\n'
                '  }\n'
                '}\n',
            )
            cfg = ui_theme_gate.UiThemeGateConfig(
                scene_dirs=("game",),
                theme_files=("game/theme.tres",),
                source_dirs=("game",),
                tokens_file="game/UiTokens.cs",
                theme_facade_files=("game/UiTheme.cs",),
                style_facade_files=("game/UiStyle.cs",),
                forbid_inline_colors=True,
                check_cs_variations=True,
                forbid_reduced_motion_false=True,
            )
            diags, stats = ui_theme_gate.check_ui_theme_gate(root, cfg)
            codes = {d.code for d in diags}
            self.assertEqual(codes, {"UIT001", "UIT002", "UIT003", "UIT004", "UIT005", "UIT006"})
            uit005 = [d for d in diags if d.code == "UIT005"]
            self.assertEqual(len(uit005), 1, uit005)
            self.assertIn("UnknownVar", uit005[0].message)
            self.assertEqual(stats["csFilesScanned"], 2)

    def test_promoted_ui_chrome_parity_scroll_padding_and_flat_button_ban(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(
                root / "game/theme.tres",
                '[gd_resource type="Theme" format=3]\n'
                '[sub_resource type="StyleBoxTexture" id="s_norm"]\n'
                'texture = ExtResource("1")\n'
                'texture_margin_left = 8.0\ntexture_margin_top = 8.0\ntexture_margin_right = 8.0\ntexture_margin_bottom = 8.0\n'
                'content_margin_left = 10.0\ncontent_margin_top = 10.0\ncontent_margin_right = 10.0\ncontent_margin_bottom = 10.0\n'
                '[sub_resource type="StyleBoxTexture" id="s_hov"]\n'
                'texture = ExtResource("2")\n'
                'texture_margin_left = 8.0\ntexture_margin_top = 8.0\ntexture_margin_right = 8.0\ntexture_margin_bottom = 8.0\n'
                'content_margin_left = 12.0\ncontent_margin_top = 10.0\ncontent_margin_right = 10.0\ncontent_margin_bottom = 10.0\n'
                '[sub_resource type="StyleBoxEmpty" id="s_scroll"]\n'
                'content_margin_right = 2.0\n'
                '[resource]\n'
                'Button/styles/normal = SubResource("s_norm")\n'
                'Button/styles/hover = SubResource("s_hov")\n'
                'ScrollContainer/styles/panel = SubResource("s_scroll")\n',
            )
            _write(
                root / "game/Btn.cs",
                'class Btn { void F() { b.AddThemeStyleboxOverride("normal", new StyleBoxFlat()); } }\n',
            )
            cfg = ui_chrome_gate.UiChromeGateConfig(
                resource_dirs=("game",),
                check_button_state_parity=True,
                min_scroll_right_padding=8.0,
                forbid_flat_button_overrides=True,
                source_dirs=("game",),
            )
            diags, _ = ui_chrome_gate.check_ui_chrome_gate(root, cfg)
            codes = {d.code for d in diags}
            self.assertEqual(codes, {"UIB006", "UIB007", "UIB008"})

    def test_uil004_root_scroll_container_fix_and_uim001_to_uim003(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            # Root node is ScrollContainer; grandchild under VBox is nested ScrollContainer -> must trigger UIL004!
            _write(
                root / "game/root_scroll.tscn",
                '[gd_scene format=3]\n'
                '[node name="RootScroll" type="ScrollContainer"]\n'
                '[node name="VBox" type="VBoxContainer" parent="."]\n'
                '[node name="InnerScroll" type="ScrollContainer" parent="VBox"]\n',
            )
            _write(
                root / "game/Modal.cs",
                'class Modal {\n'
                '  void Open() { ShowModalAnimated(panel, ""); }\n'
                '  void Sync() { var sig = $"{state}|{elapsedSeconds}"; }\n'
                '  public override void _UnhandledInput(InputEvent e) {\n'
                '    if (e is InputEventKey k && k.Keycode == Key.Escape) Close();\n'
                '  }\n'
                '  string Label(Key k) => k switch { Key.Escape => "ESC", _ => "" };\n'
                '}\n',
            )
            cfg = ui_layout_guards.UiLayoutGuardConfig(
                scene_dirs=("game",),
                source_dirs=("game",),
                check_modal_input_guards=True,
            )
            diags, _ = ui_layout_guards.check_ui_layout_guards(root, cfg)
            codes = {d.code for d in diags}
            self.assertEqual(codes, {"UIL004", "UIM001", "UIM002", "UIM003"})

    def test_localization_verbatim_interpolated_scene_yaml_and_orphan_cjk_scanners(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(
                root / "scripts/localization/domains.json",
                json.dumps({
                    "schemaVersion": 1,
                    "defaultLocale": "en",
                    "localizationDir": "game/localization",
                    "locales": [{"code": "en", "pluralForms": "nplurals=2; plural=(n != 1);"}],
                    "domains": [{"name": "ui", "prefixes": ["ui."]}],
                }),
            )
            _write(
                root / "game/localization/en/ui.po",
                'msgid ""\nmsgstr "Language: en\\n"\n\n'
                'msgid "ui.play"\nmsgstr "Play"\n\n'
                'msgid "ui.scene_only"\nmsgstr "Scene"\n\n'
                'msgid "ui.yaml_only"\nmsgstr "Yaml"\n\n'
                'msgid "ui.yaml_single"\nmsgstr "Yaml Single"\n\n'
                'msgid "ui.kind_a"\nmsgstr "Kind A"\n\n'
                'msgid "ui.truly_unused"\nmsgstr "Unused"\n',
            )
            _write(root / "game/menu.tscn", '[gd_scene format=3]\n[node name="Btn" type="Button"]\ntext = "ui.scene_only"\n')
            _write(root / "game/config/items.yaml", "title_key: ui.yaml_only\nsubtitle_key: 'ui.yaml_single'\n")
            _write(
                root / "game/View.cs",
                'class View {\n'
                '  void Run(string kind) {\n'
                '    var a = LocalizationKeys.Ui.Play;\n'
                '    var b = $@"ui.kind_{kind}";\n'
                '    var c = "未本地化中文";\n'
                '    var ok = "简体中文";\n'
                '    GD.PushWarning("仅调试日志");\n'
                '  }\n'
                '}\n',
            )
            ref_diags, ref_stats = localization_ref_check.check_localization_references(
                root,
                root / "scripts/localization/domains.json",
                localization_ref_check.LocalizationRefCheckConfig(check_unused_keys=True),
            )
            # Only ui.truly_unused should be L10N106; scene/yaml/typed/$@"" template are all recognized!
            l10n106 = [d for d in ref_diags if d.code == "L10N106"]
            self.assertEqual(len(l10n106), 1, ref_diags)
            self.assertIn("ui.truly_unused", l10n106[0].message)
            self.assertGreaterEqual(ref_stats["sceneAndYamlKeys"], 2)

            hyg_diags, hyg_stats = localization_hygiene.check_localization_hygiene(
                root,
                root / "scripts/localization/domains.json",
                localization_hygiene.LocalizationHygieneConfig(
                    source_dirs=("game",),
                    check_ascii_words=False,
                    check_orphan_po_keys=True,
                    check_hardcoded_cjk=True,
                    allowed_cjk_literals=("简体中文",),
                ),
            )
            l10n201 = [d for d in hyg_diags if d.code == "L10N201"]
            l10n203 = [d for d in hyg_diags if d.code == "L10N203"]
            self.assertEqual(len(l10n201), 1, hyg_diags)
            self.assertIn("ui.truly_unused", l10n201[0].message)
            self.assertEqual(len(l10n203), 1, hyg_diags)
            self.assertIn("未本地化中文", l10n203[0].message)
            self.assertEqual(hyg_stats["orphanKeys"], 1)
            self.assertEqual(hyg_stats["cjkViolations"], 1)

    def test_ai_sync_check_offline_lockfile_fallback(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(
                root / "game/packages.Release.lock.json",
                json.dumps({
                    "version": 1,
                    "dependencies": {
                        "net10.0": {
                            "GeWuYou.GFramework.Godot.All": {"type": "Direct", "resolved": "5.3.0"},
                        }
                    },
                }),
            )
            _write(
                root / "AGENTS.md",
                f"# Project\n\n{ai_sync.AI_INDEX_START}\n## GFramework AI Index (v5.3.0)\n{ai_sync.AI_INDEX_END}\n",
            )
            _write(root / ".agents/skills/gframework-godot-runtime/SKILL.md", "---\nname: gframework-godot-runtime\n---\n")

            with mock.patch.dict("os.environ", {"NUGET_PACKAGES": str(root / "empty-nuget")}):
                rc, out, err = _run_cli(["--root", str(root), "ai", "sync", "--check", "--offline", "--json"])
                self.assertEqual(rc, 0, out + err)
                payload = json.loads(out)
                self.assertTrue(payload["inSync"])
                self.assertTrue(payload["offline"])
                self.assertEqual(payload["mode"], "lockfile-offline")

                # Without --offline, missing metadata MUST fail strictly (no silent downgrade)
                rc_strict, out_strict, _ = _run_cli(["--root", str(root), "ai", "sync", "--check", "--json"])
                self.assertEqual(rc_strict, 1)
                strict_payload = json.loads(out_strict)
                self.assertFalse(strict_payload["inSync"])
                self.assertFalse(strict_payload["offline"])

                # Drift in header version must fail offline check
                _write(
                    root / "AGENTS.md",
                    f"# Project\n\n{ai_sync.AI_INDEX_START}\n## GFramework AI Index (v5.2.0)\n{ai_sync.AI_INDEX_END}\n",
                )
                rc_drift, out_drift, _ = _run_cli(["--root", str(root), "ai", "sync", "--check", "--offline", "--json"])
                self.assertEqual(rc_drift, 1)
                self.assertFalse(json.loads(out_drift)["inSync"])

    def test_version_is_2_4_0(self) -> None:
        self.assertEqual(__version__, "2.4.1")

    def test_positional_backward_compatibility_for_extended_dataclasses(self) -> None:
        # Full v2.3.x positional constructor compatibility for UiThemeGateConfig (all 14 pre-v2.4.0 args)
        th = ui_theme_gate.UiThemeGateConfig(
            ("game",),
            ("game/t.tres",),
            0,
            12,
            ("/obj/",),
            ("game/ui",),
            "game/ui/Tokens.cs",
            ("game/ui/ThemeFacade.cs",),
            ("game/ui/StyleFacade.cs",),
            True,
            ("game/ui/Allowed.cs",),
            True,
            True,
        )
        self.assertEqual(th.scene_dirs, ("game",))
        self.assertEqual(th.tokens_file, "game/ui/Tokens.cs")
        self.assertEqual(th.theme_facade_files, ("game/ui/ThemeFacade.cs",))
        self.assertEqual(th.style_facade_files, ("game/ui/StyleFacade.cs",))
        self.assertTrue(th.forbid_inline_colors)
        self.assertEqual(th.color_allowlist, ("game/ui/Allowed.cs",))
        self.assertTrue(th.check_cs_variations)
        self.assertTrue(th.forbid_reduced_motion_false)

        # Full v2.3.x positional constructor compatibility for UiThemeConfig (all 17 pre-v2.4.0 args)
        th_cfg = config.UiThemeConfig(
            True,
            ("game",),
            ("game/t.tres",),
            0,
            12,
            ("game/allow.tscn",),
            ("THEME001",),
            ("scripts/hook.py:rule",),
            ("game/ui",),
            "game/ui/Tokens.cs",
            ("game/ui/ThemeFacade.cs",),
            ("game/ui/StyleFacade.cs",),
            True,
            ("game/ui/Allowed.cs",),
            True,
            True,
        )
        self.assertEqual(th_cfg.theme_facade_files, ("game/ui/ThemeFacade.cs",))
        self.assertEqual(th_cfg.style_facade_files, ("game/ui/StyleFacade.cs",))
        self.assertTrue(th_cfg.forbid_inline_colors)
        self.assertTrue(th_cfg.forbid_reduced_motion_false)

        ch = ui_chrome_gate.UiChromeGateConfig(("game",), (), ("req.png",), 16)
        self.assertEqual(ch.required_assets, ("req.png",))
        self.assertFalse(ch.check_button_state_parity)

        lay = ui_layout_guards.UiLayoutGuardConfig(("game",), ("game",), 1280.0, 720.0, 48)
        self.assertEqual(lay.max_unwrapped_label_chars, 48)
        self.assertFalse(lay.check_modal_input_guards)

        hyg = localization_hygiene.LocalizationHygieneConfig(("game",), ("/obj/",), ("ui.",), True, True)
        self.assertFalse(hyg.check_orphan_po_keys)
        self.assertFalse(hyg.check_hardcoded_cjk)

        # check-font-glyphs CLI rejects missing font stacks cleanly with exit 1
        with tempfile.TemporaryDirectory() as tmp:
            rc, _, err = _run_cli(["--root", tmp, "check-font-glyphs"])
            self.assertEqual(rc, 1)
            self.assertIn("font_stacks", err)


if __name__ == "__main__":
    unittest.main()
