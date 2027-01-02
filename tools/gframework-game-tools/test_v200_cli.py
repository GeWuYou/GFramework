# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit and integration tests for gframework-game-tools v2.0.0 config, gft CLI, auto-tag, and wheel build."""
from __future__ import annotations

from contextlib import redirect_stderr, redirect_stdout
import io
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest import mock
import zipfile

from gframework_game_tools import __version__, auto_tag_cli, cli, config, dev_cli

PACKAGE_DIR = Path(__file__).resolve().parent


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


class ConfigSchemaAndDiscoveryTests(unittest.TestCase):
    def test_defaults_and_parent_directory_discovery(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            (root / ".git").mkdir()
            (root / "game_tools.toml").write_text(
                '[project]\nname = "SampleQuest"\n',
                encoding="utf-8",
            )
            nested = root / "game" / "scenes" / "ui"
            nested.mkdir(parents=True)

            discovered = config.discover_config_path(start_dir=nested)
            self.assertEqual(discovered, (root / "game_tools.toml").resolve())

            loaded = config.load_config(start_dir=nested)
            self.assertEqual(loaded.project.name, "SampleQuest")
            self.assertEqual(loaded.project.cache_namespace, "samplequest")
            self.assertEqual(loaded.project.solution, "SampleQuest.sln")
            self.assertEqual(loaded.project.game_csproj, "game/SampleQuest.csproj")
            self.assertEqual(loaded.project.core_csproj, "src/SampleQuest.Core/SampleQuest.Core.csproj")
            self.assertEqual(loaded.project.smoke_marker, "SAMPLEQUEST_SMOKE_PASS")
            self.assertEqual(loaded.project.godot_version, "4.8")
            self.assertTrue(loaded.gates.file_size.enabled)
            self.assertTrue(loaded.gates.localization.enabled)
            self.assertFalse(loaded.gates.ui_theme.enabled)
            self.assertEqual(loaded.export.resolve_preset_name("linux-x64"), "Linux")
            self.assertEqual(loaded.export.resolve_preset_name("Windows Desktop"), "Windows Desktop")

    def test_discovery_stops_at_git_boundary_and_errors_cleanly(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            outer = Path(tmp)
            (outer / "game_tools.toml").write_text('[project]\nname = "Outer"\n', encoding="utf-8")
            inner = outer / "subrepo"
            (inner / ".git").mkdir(parents=True)
            child = inner / "src"
            child.mkdir()
            with self.assertRaises(config.ConfigError):
                config.discover_config_path(start_dir=child)

    def test_validation_rejects_unknown_keys_bad_types_and_duplicate_extra_gates(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            with self.assertRaises(config.ConfigError):
                config.parse_config_dict({}, root=root)
            with self.assertRaises(config.ConfigError):
                config.parse_config_dict({"project": {"name": "A", "unknown_field": 1}}, root=root)
            with self.assertRaises(config.ConfigError):
                config.parse_config_dict(
                    {"project": {"name": "A"}, "gates": {"file_size": {"limits": {"bad_cat": 100}}}},
                    root=root,
                )
            with self.assertRaises(config.ConfigError):
                config.parse_config_dict(
                    {"project": {"name": "A"}, "release": {"provider": "unknown"}},
                    root=root,
                )
            with self.assertRaises(config.ConfigError):
                config.parse_config_dict(
                    {
                        "project": {"name": "A"},
                        "gates": {
                            "extra": [
                                {"name": "dup", "command": ["echo", "1"]},
                                {"name": "dup", "command": ["echo", "2"]},
                            ]
                        },
                    },
                    root=root,
                )

    def test_glob_test_and_extra_csproj_resolution(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            for rel in ("tests/Unit/Unit.csproj", "tests/Integration/Integration.csproj", "tools/Sim/Sim.csproj"):
                p = root / rel
                p.parent.mkdir(parents=True, exist_ok=True)
                p.write_text("<Project />", encoding="utf-8")
            cfg = config.parse_config_dict(
                {
                    "project": {
                        "name": "DemoApp",
                        "tests_csproj": ["tests/*/*.csproj"],
                        "extra_csprojs": ["tools/Sim/Sim.csproj"],
                    }
                },
                root=root,
            )
            self.assertEqual([p.name for p in cfg.resolve_test_projects()], ["Integration.csproj", "Unit.csproj"])
            self.assertEqual([p.name for p in cfg.resolve_extra_projects()], ["Sim.csproj"])


class GftCliSubcommandTests(unittest.TestCase):
    def test_version_subcommand_text_and_json(self) -> None:
        self.assertEqual(__version__, "2.5.0")
        rc, out, err = _run_cli(["version"])
        self.assertEqual(rc, 0, err)
        self.assertIn("2.5.0", out)

        rc_json, out_json, err_json = _run_cli(["version", "--json"])
        self.assertEqual(rc_json, 0, err_json)
        payload = json.loads(out_json)
        self.assertEqual(payload["package"], "gframework-game-tools")
        self.assertEqual(payload["version"], "2.5.0")

    def test_check_file_size_honors_config_limits_and_allowlist(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            (root / "scripts").mkdir()
            (root / "scripts" / "small.py").write_text("x = 1\n" * 8, encoding="utf-8")
            (root / "scripts" / "large.py").write_text("x = 1\n" * 20, encoding="utf-8")
            cfg_path = root / "game_tools.toml"
            cfg_path.write_text(
                '[project]\nname = "Sample"\n\n'
                '[gates.file_size]\n'
                'enabled = true\n'
                'no_baseline = true\n'
                'limits = { script_py = 10 }\n',
                encoding="utf-8",
            )

            rc_fail, out_fail, _ = _run_cli(["--config", str(cfg_path), "check-file-size", "--json"])
            self.assertEqual(rc_fail, 1)
            report_fail = json.loads(out_fail)
            self.assertEqual(report_fail["verdict"], "fail")
            self.assertEqual(report_fail["diagnostics"][0]["path"], "scripts/large.py")

            cfg_path.write_text(
                '[project]\nname = "Sample"\n\n'
                '[gates.file_size]\n'
                'enabled = true\n'
                'no_baseline = true\n'
                'limits = { script_py = 10 }\n'
                'allowlist = ["scripts/large.py"]\n',
                encoding="utf-8",
            )
            rc_pass, out_pass, err_pass = _run_cli(["--config", str(cfg_path), "check-file-size", "--json"])
            self.assertEqual(rc_pass, 0, err_pass)
            self.assertEqual(json.loads(out_pass)["verdict"], "pass")

    def test_check_ui_theme_honors_allowlist_and_disabled_rules(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            scene = root / "game" / "hud.tscn"
            scene.parent.mkdir(parents=True)
            scene.write_text(
                '[gd_scene format=3]\n[node name="Label" type="Label"]\n'
                'theme_override_font_sizes/font_size = 8\n',
                encoding="utf-8",
            )
            cfg_path = root / "game_tools.toml"
            cfg_path.write_text(
                '[project]\nname = "Sample"\n\n'
                '[gates.ui_theme]\n'
                'enabled = true\n'
                'min_font_size = 12\n'
                'max_inline_overrides = 0\n',
                encoding="utf-8",
            )
            rc_fail, out_fail, _ = _run_cli(["--config", str(cfg_path), "check-ui-theme", "--json"])
            self.assertEqual(rc_fail, 1)
            codes = {d["code"] for d in json.loads(out_fail)["diagnostics"]}
            self.assertIn("THEME001", codes)
            self.assertIn("THEME003", codes)

            cfg_path.write_text(
                '[project]\nname = "Sample"\n\n'
                '[gates.ui_theme]\n'
                'enabled = true\n'
                'min_font_size = 12\n'
                'max_inline_overrides = 0\n'
                'disabled_rules = ["THEME001", "THEME003"]\n',
                encoding="utf-8",
            )
            rc_pass, out_pass, err_pass = _run_cli(["--config", str(cfg_path), "check-ui-theme", "--json"])
            self.assertEqual(rc_pass, 0, err_pass)
            self.assertEqual(json.loads(out_pass)["verdict"], "pass")

    def test_auto_tag_dry_run_and_outputs(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _init_git_repo(root)
            _git_commit(root, "README.md", "init\n", "chore: initial commit")
            subprocess.run(["git", "tag", "v0.1.0"], cwd=root, check=True)
            _git_commit(root, "app.txt", "feature\n", "feat: add gameplay loop")

            gh_out = root / "gh_output.txt"
            summary = root / "summary.md"
            rc, out, err = _run_cli([
                "--root", str(root),
                "auto-tag",
                "--dry-run",
                "--github-output", str(gh_out),
                "--summary-file", str(summary),
            ])
            self.assertEqual(rc, 0, err)
            receipt = json.loads(out)
            self.assertEqual(receipt["status"], "would_create")
            self.assertEqual(receipt["tag"], "v0.2.0")
            self.assertEqual(receipt["version"], "0.2.0")
            self.assertFalse(receipt["created"])
            self.assertIn("tag=v0.2.0", gh_out.read_text(encoding="utf-8"))
            self.assertIn("would_create", summary.read_text(encoding="utf-8"))

            # Non-releasable docs commit after tagging should be skipped cleanly.
            subprocess.run(["git", "tag", "v0.2.0"], cwd=root, check=True)
            _git_commit(root, "docs.md", "notes\n", "docs: update guide")
            rc2, out2, err2 = _run_cli(["--root", str(root), "auto-tag", "--dry-run"])
            self.assertEqual(rc2, 0, err2)
            self.assertEqual(json.loads(out2)["status"], "skipped_no_releasable_commits")

    def test_edition_strip_cli_via_config_policy(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            data_file = root / "game" / "data" / "items.json"
            data_file.parent.mkdir(parents=True)
            data_file.write_text(
                json.dumps({"items": [{"id": "starter_sword"}, {"id": "endgame_relic"}]}),
                encoding="utf-8",
            )
            policy_path = root / "scripts" / "demo_policy.json"
            policy_path.parent.mkdir(parents=True)
            policy_path.write_text(
                json.dumps({
                    "json_rules": [{
                        "rel_path": "game/data/items.json",
                        "list_field": "items",
                        "id_field": "id",
                        "allowed_ids": ["starter_sword"],
                    }]
                }),
                encoding="utf-8",
            )
            cfg_path = root / "game_tools.toml"
            cfg_path.write_text(
                '[project]\nname = "Sample"\n\n'
                '[export]\nedition_strip_policy = "scripts/demo_policy.json"\n',
                encoding="utf-8",
            )
            out_dir = root / "stripped"
            rc, out, err = _run_cli([
                "--config", str(cfg_path),
                "edition-strip",
                "--out-dir", str(out_dir),
                "--json",
            ])
            self.assertEqual(rc, 0, err)
            summary = json.loads(out)
            self.assertEqual(summary["verdict"], "pass")
            stripped_items = json.loads((out_dir / "game" / "data" / "items.json").read_text(encoding="utf-8"))
            self.assertEqual(stripped_items, {"items": [{"id": "starter_sword"}]})

    def test_check_with_extra_gates_parallel_and_release_only(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            marker_fast = root / "artifacts" / "fast_ran.txt"
            marker_release = root / "artifacts" / "release_ran.txt"
            cfg_path = root / "game_tools.toml"
            cfg_path.write_text(
                '[project]\nname = "Sample"\n\n'
                '[gates]\n'
                'file_size = true\n'
                'localization = false\n'
                'python_tests = false\n\n'
                '[[gates.extra]]\n'
                'name = "fast-hook"\n'
                'command = ["{python}", "-c", "from pathlib import Path; p = Path(\'artifacts/fast_ran.txt\'); p.parent.mkdir(parents=True, exist_ok=True); p.write_text(\'ok\')"]\n'
                'release_only = false\n\n'
                '[[gates.extra]]\n'
                'name = "release-hook"\n'
                'command = ["{python}", "-c", "from pathlib import Path; p = Path(\'artifacts/release_ran.txt\'); p.parent.mkdir(parents=True, exist_ok=True); p.write_text(\'ok\')"]\n'
                'release_only = true\n',
                encoding="utf-8",
            )

            rc1, _, err1 = _run_cli(["--config", str(cfg_path), "check", "--gates-only", "--parallel"])
            self.assertEqual(rc1, 0, err1)
            self.assertTrue(marker_fast.is_file())
            self.assertFalse(marker_release.is_file())

            rc2, _, err2 = _run_cli(["--config", str(cfg_path), "check", "--gates-only", "--release"])
            self.assertEqual(rc2, 0, err2)
            self.assertTrue(marker_release.is_file())

            # Failing extra gate must fail gft check cleanly.
            cfg_path.write_text(
                '[project]\nname = "Sample"\n\n'
                '[gates]\nfile_size = false\nlocalization = false\n\n'
                '[[gates.extra]]\nname = "boom"\ncommand = ["{python}", "-c", "import sys; sys.exit(3)"]\n',
                encoding="utf-8",
            )
            rc3, _, err3 = _run_cli(["--config", str(cfg_path), "check", "--gates-only"])
            self.assertEqual(rc3, 1)
            self.assertIn("extra-boom failed with exit 3", err3)

    def test_check_full_pipeline_executes_ordered_phases(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg_path = root / "game_tools.toml"
            cfg_path.write_text(
                '[project]\nname = "Sample"\n\n'
                '[gates]\nfile_size = false\nlocalization = false\n',
                encoding="utf-8",
            )
            cfg = config.load_config(cfg_path)
            calls: list[str] = []
            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})),
                mock.patch.object(dev_cli, "run_doctor", side_effect=lambda c: calls.append("doctor") or 0),
                mock.patch.object(
                    dev_cli,
                    "run_restore",
                    side_effect=lambda c, conf, rid, *a, **kw: calls.append(f"restore:{conf}:{rid}") or 0,
                ),
                mock.patch.object(dev_cli, "run_build", side_effect=lambda c, *a, **kw: calls.append("build") or 0),
                mock.patch.object(dev_cli, "run_test", side_effect=lambda c, *a, **kw: calls.append("test") or 0),
                mock.patch.object(dev_cli, "run_import", side_effect=lambda c, *a, **kw: calls.append("import") or 0),
                mock.patch.object(dev_cli, "run_smoke", side_effect=lambda c, *a, **kw: calls.append("smoke") or 0),
            ):
                rc = dev_cli.run_check(cfg, release=True, timeout=120)
            self.assertEqual(rc, 0)
            self.assertEqual(
                calls,
                [
                    "doctor",
                    "restore:ExportRelease:win-x64",
                    "restore:ExportRelease:linux-x64",
                    "restore:Release:None",
                    "build",
                    "test",
                    "import",
                    "smoke",
                ],
            )

    def test_check_extra_gate_after_restore_ordering_and_validation(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            with self.assertRaises(config.ConfigError):
                config.parse_config_dict(
                    {
                        "project": {"name": "Sample"},
                        "gates": {
                            "extra": [
                                {"name": "bad", "command": ["echo", "hi"], "after_restore": "yes"},
                            ]
                        },
                    },
                    root=root,
                )

            cfg_path = root / "game_tools.toml"
            cfg_path.write_text(
                '[project]\nname = "Sample"\n\n'
                '[gates]\nfile_size = false\nlocalization = false\n\n'
                '[[gates.extra]]\n'
                'name = "pre-hook"\n'
                'command = ["{python}", "-c", "pass"]\n\n'
                '[[gates.extra]]\n'
                'name = "post-hook"\n'
                'command = ["{python}", "-c", "pass"]\n'
                'after_restore = true\n',
                encoding="utf-8",
            )
            cfg = config.load_config(cfg_path)
            self.assertFalse(cfg.gates.extra[0].after_restore)
            self.assertTrue(cfg.gates.extra[1].after_restore)

            # --gates-only must run pre-restore extra gates and skip after_restore extra gates.
            gates_only_calls: list[str] = []
            with mock.patch.object(
                dev_cli,
                "_run_extra_gate",
                side_effect=lambda c, g: gates_only_calls.append(f"extra:{g.name}"),
            ):
                rc_only = dev_cli.run_check(cfg, gates_only=True, timeout=60)
            self.assertEqual(rc_only, 0)
            self.assertEqual(gates_only_calls, ["extra:pre-hook"])

            # Full check must run after_restore extra gates strictly after restore and before build.
            full_calls: list[str] = []
            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})),
                mock.patch.object(
                    dev_cli,
                    "_run_extra_gate",
                    side_effect=lambda c, g: full_calls.append(f"extra:{g.name}"),
                ),
                mock.patch.object(dev_cli, "run_doctor", side_effect=lambda c: full_calls.append("doctor") or 0),
                mock.patch.object(
                    dev_cli,
                    "run_restore",
                    side_effect=lambda c, conf, rid, *a, **kw: full_calls.append(f"restore:{conf}:{rid}") or 0,
                ),
                mock.patch.object(dev_cli, "run_build", side_effect=lambda c, *a, **kw: full_calls.append("build") or 0),
                mock.patch.object(dev_cli, "run_test", side_effect=lambda c, *a, **kw: full_calls.append("test") or 0),
                mock.patch.object(dev_cli, "run_import", side_effect=lambda c, *a, **kw: full_calls.append("import") or 0),
                mock.patch.object(dev_cli, "run_smoke", side_effect=lambda c, *a, **kw: full_calls.append("smoke") or 0),
            ):
                rc_full = dev_cli.run_check(cfg, release=False, timeout=60)
            self.assertEqual(rc_full, 0)
            self.assertEqual(
                full_calls,
                [
                    "extra:pre-hook",
                    "doctor",
                    "restore:Release:None",
                    "extra:post-hook",
                    "build",
                    "test",
                    "import",
                    "smoke",
                ],
            )

    def test_run_restore_export_release_includes_test_project_only_when_export_lockfile_exists(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            (root / "game").mkdir(parents=True)
            (root / "game/Sample.csproj").write_text("<Project />", encoding="utf-8")
            (root / "src/Sample.Core").mkdir(parents=True)
            (root / "src/Sample.Core/Sample.Core.csproj").write_text("<Project />", encoding="utf-8")
            (root / "tests/WithExportLock").mkdir(parents=True)
            (root / "tests/WithExportLock/WithExportLock.csproj").write_text("<Project />", encoding="utf-8")
            (root / "tests/WithExportLock/packages.ExportRelease.linux-x64.lock.json").write_text("{}\n", encoding="utf-8")
            (root / "tests/WithoutExportLock").mkdir(parents=True)
            (root / "tests/WithoutExportLock/WithoutExportLock.csproj").write_text("<Project />", encoding="utf-8")

            cfg_path = root / "game_tools.toml"
            cfg_path.write_text(
                '[project]\n'
                'name = "Sample"\n'
                'solution = "Sample.sln"\n'
                'game_csproj = "game/Sample.csproj"\n'
                'core_csproj = "src/Sample.Core/Sample.Core.csproj"\n'
                'tests_csproj = ["tests/*/*.csproj"]\n\n'
                '[export]\n'
                'presets = { linux-x64 = "Linux" }\n',
                encoding="utf-8",
            )
            cfg = config.load_config(cfg_path)
            executed: list[list[str]] = []
            with (
                mock.patch.object(dev_cli, "execute", side_effect=lambda c, argv, *a, **kw: executed.append(argv) or ""),
                mock.patch.object(dev_cli.development, "restore_profile") as restore_mock,
            ):
                rc = dev_cli.run_restore(
                    cfg, "ExportRelease", "linux-x64", True, 120, dotnet_env=("dotnet", {}),
                )
            self.assertEqual(rc, 0)
            restore_mock.assert_called_once()
            self.assertEqual(len(executed), 1)
            self.assertIn("WithExportLock.csproj", executed[0][2])
            self.assertIn("--force-evaluate", executed[0])


class WheelBuildAndVenvInstallTests(unittest.TestCase):
    def test_wheel_builds_and_installs_cleanly_in_isolated_venv(self) -> None:
        with tempfile.TemporaryDirectory(prefix="gft-wheel-test-") as tmp:
            tmp_path = Path(tmp)
            wheel_dir = tmp_path / "dist-python"
            wheel_dir.mkdir()
            build_proc = subprocess.run(
                [
                    sys.executable, "-m", "pip", "wheel",
                    "--no-deps", "--no-build-isolation",
                    "--wheel-dir", str(wheel_dir),
                    str(PACKAGE_DIR),
                ],
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(
                build_proc.returncode,
                0,
                f"pip wheel failed:\nSTDOUT:\n{build_proc.stdout}\nSTDERR:\n{build_proc.stderr}",
            )
            wheels = sorted(wheel_dir.glob("gframework_game_tools-*.whl"))
            self.assertEqual(len(wheels), 1)
            wheel_path = wheels[0]
            self.assertEqual(wheel_path.name, f"gframework_game_tools-{__version__}-py3-none-any.whl")

            with zipfile.ZipFile(wheel_path) as archive:
                names = archive.namelist()
            self.assertTrue(any(n == "gframework_game_tools/cli.py" for n in names))
            self.assertTrue(any(n == "gframework_game_tools/test_runners.py" for n in names))
            self.assertFalse(
                any(n.startswith("test_") or Path(n).name in ("test_v200_cli.py", "test_game_tools.py") for n in names),
                f"Unexpected unit test files in wheel: {names}",
            )
            self.assertFalse(any(Path(n).name == "vendor.py" for n in names), f"Unexpected vendor.py in wheel: {names}")

            venv_dir = tmp_path / "venv"
            subprocess.run([sys.executable, "-m", "venv", str(venv_dir)], check=True)
            bin_dir = venv_dir / ("Scripts" if os.name == "nt" else "bin")
            pip_bin = bin_dir / ("pip.exe" if os.name == "nt" else "pip")
            gft_bin = bin_dir / ("gft.exe" if os.name == "nt" else "gft")

            install_proc = subprocess.run(
                [str(pip_bin), "install", "--no-deps", str(wheel_path)],
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(install_proc.returncode, 0, install_proc.stdout + install_proc.stderr)
            self.assertTrue(gft_bin.is_file())

            ver_proc = subprocess.run([str(gft_bin), "version", "--json"], capture_output=True, text=True, check=False)
            self.assertEqual(ver_proc.returncode, 0, ver_proc.stderr)
            self.assertEqual(json.loads(ver_proc.stdout)["version"], __version__)

            flag_ver = subprocess.run([str(gft_bin), "--version"], capture_output=True, text=True, check=False)
            self.assertEqual(flag_ver.returncode, 0, flag_ver.stderr)
            self.assertIn(__version__, flag_ver.stdout)

            help_proc = subprocess.run([str(gft_bin), "--help"], capture_output=True, text=True, check=False)
            self.assertEqual(help_proc.returncode, 0, help_proc.stderr)
            self.assertIn("auto-tag", help_proc.stdout)
            self.assertIn("check-file-size", help_proc.stdout)


if __name__ == "__main__":
    unittest.main()
