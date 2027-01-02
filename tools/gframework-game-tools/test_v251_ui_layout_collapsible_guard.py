# Copyright (c) 2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for UIL007 raw collapsible clip-host static guard and TOML config parity."""
from __future__ import annotations

from pathlib import Path
import tempfile
import unittest

from gframework_game_tools import __version__
from gframework_game_tools import config as gft_config
from gframework_game_tools import gate_cli
from gframework_game_tools.ui_layout_guards import UiLayoutGuardConfig, check_ui_layout_guards


class UiLayoutCollapsibleGuardTests(unittest.TestCase):
    """Verify UIL007 static detection, allowlist/ignore handling, and TOML/CLI wiring."""

    def test_uil007_disabled_by_default_and_flags_raw_collapsible_calls_when_enabled(self) -> None:
        self.assertEqual(__version__, "2.5.1")
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            panel = root / "game" / "ui" / "Panel.cs"
            panel.parent.mkdir(parents=True, exist_ok=True)
            panel.write_text(
                "\n".join([
                    "using GFramework.Godot.UI;",
                    "class Panel {",
                    "    void Build() {",
                    "        var clip = new Control { ClipContents = true };",
                    "        GodotUiMotion.AnimateCollapsible(this, clip, body, true, ref _tw);",
                    "        var ignored = \"GodotUiMotion.AnimateCollapsible(\";",
                    "        // AnimateCollapsible(commented)",
                    "        GodotUiMotion.AnimateCollapsible(this, clip, body, false, ref _tw); // ui-layout:ignore",
                    "    }",
                    "}",
                ]),
                encoding="utf-8",
            )

            diags_default, _ = check_ui_layout_guards(root, UiLayoutGuardConfig(scene_dirs=(), source_dirs=("game",)))
            self.assertEqual([d for d in diags_default if d.code == "UIL007"], [])

            diags_enabled, _ = check_ui_layout_guards(
                root,
                UiLayoutGuardConfig(
                    scene_dirs=(),
                    source_dirs=("game",),
                    forbid_raw_collapsible_clip_host=True,
                ),
            )
            uil007 = [d for d in diags_enabled if d.code == "UIL007"]
            self.assertEqual(len(uil007), 1)
            self.assertEqual(uil007[0].line, 5)
            self.assertIn("ClipContents = true", uil007[0].message)
            self.assertIn("GodotCollapsibleContainer", uil007[0].message)

            diags_allowed, _ = check_ui_layout_guards(
                root,
                UiLayoutGuardConfig(
                    scene_dirs=(),
                    source_dirs=("game",),
                    forbid_raw_collapsible_clip_host=True,
                    collapsible_host_allowlist=("game/ui/Panel.cs",),
                ),
            )
            self.assertEqual([d for d in diags_allowed if d.code == "UIL007"], [])

    def test_uil007_toml_config_and_gate_cli_passthrough(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            (root / "game" / "ui").mkdir(parents=True, exist_ok=True)
            (root / "game" / "ui" / "LegacyDrawer.cs").write_text(
                "class LegacyDrawer { void Run() { GodotUiMotion.AnimateCollapsible(a, b, c, true, ref t); } }\n",
                encoding="utf-8",
            )
            cfg_path = root / "gframework.tools.toml"
            cfg_path.write_text(
                "\n".join([
                    '[project]',
                    'name = "Sample"',
                    '[gates.ui_layout]',
                    'enabled = true',
                    'scene_dirs = []',
                    'source_dirs = ["game"]',
                    'forbid_raw_collapsible_clip_host = true',
                    'collapsible_host_allowlist = []',
                ]),
                encoding="utf-8",
            )

            loaded = gft_config.load_config(cfg_path)
            self.assertTrue(loaded.gates.ui_layout.forbid_raw_collapsible_clip_host)
            self.assertEqual(loaded.gates.ui_layout.collapsible_host_allowlist, ())
            self.assertEqual(gate_cli.run_check_ui_layout(loaded, as_json=True), 1)

            cfg_path.write_text(
                cfg_path.read_text(encoding="utf-8").replace(
                    "collapsible_host_allowlist = []",
                    'collapsible_host_allowlist = ["game/ui/LegacyDrawer.cs"]',
                ),
                encoding="utf-8",
            )
            loaded_allow = gft_config.load_config(cfg_path)
            self.assertEqual(gate_cli.run_check_ui_layout(loaded_allow, as_json=True), 0)

    def test_uil007_ignores_declarations_and_other_receivers_and_handles_using_static(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            helper = root / "game" / "ui" / "CustomMotionHelper.cs"
            helper.parent.mkdir(parents=True, exist_ok=True)
            helper.write_text(
                "\n".join([
                    "class CustomMotionHelper {",
                    "    public static void AnimateCollapsible(bool open) {",
                    "        OtherMotion.AnimateCollapsible(open);",
                    "        this.AnimateCollapsible(open);",
                    "        MyGodotUiMotion.AnimateCollapsible(open);",
                    "        AnimateCollapsible(open);",
                    "    }",
                    "    private Tween? AnimateCollapsible(Control c) => null;",
                    "}",
                ]),
                encoding="utf-8",
            )

            diags_helper, _ = check_ui_layout_guards(
                root,
                UiLayoutGuardConfig(
                    scene_dirs=(),
                    source_dirs=("game",),
                    forbid_raw_collapsible_clip_host=True,
                ),
            )
            self.assertEqual([d for d in diags_helper if d.code == "UIL007"], [])

            static_user = root / "game" / "ui" / "StaticMotionUser.cs"
            static_user.write_text(
                "\n".join([
                    "using static global::GFramework.Godot.UI.GodotUiMotion;",
                    "class StaticMotionUser {",
                    "    private void AnimateCollapsible(bool local) {}",
                    "    void Run() {",
                    "        OtherMotion.AnimateCollapsible(true);",
                    "        AnimateCollapsible(this, clip, body, true, ref _tw);",
                    "        _tw = global::GFramework.Godot.UI.GodotUiMotion.AnimateCollapsible(this, clip, body, false, ref _tw);",
                    "    }",
                    "}",
                ]),
                encoding="utf-8",
            )

            diags_static, _ = check_ui_layout_guards(
                root,
                UiLayoutGuardConfig(
                    scene_dirs=(),
                    source_dirs=("game",),
                    forbid_raw_collapsible_clip_host=True,
                ),
            )
            uil007_lines = [(d.path, d.line) for d in diags_static if d.code == "UIL007"]
            self.assertEqual(
                uil007_lines,
                [
                    ("game/ui/StaticMotionUser.cs", 6),
                    ("game/ui/StaticMotionUser.cs", 7),
                ],
            )


if __name__ == "__main__":
    unittest.main()
