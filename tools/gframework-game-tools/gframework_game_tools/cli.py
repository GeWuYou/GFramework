# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unified ``gft`` command-line interface driven by declarative ``game_tools.toml``."""
from __future__ import annotations

import argparse
import json
import os
from pathlib import Path
import platform
import subprocess
import sys

from . import __version__, ai_discovery, ai_editor, ai_sync, dev_cli, gate_cli, runtime, test_runners, toolchain, windows_pe_icon
from .config import ConfigError, GameToolsConfig, discover_config_path, load_config
from .localization import LocalizationConfigError
from .toolchain import ToolError

_OPTIONAL_CONFIG_COMMANDS = frozenset({
    "version",
    "check-file-size",
    "check-font-glyphs",
    "check-export-hygiene",
    "check-docs",
    "bake-ui-chrome",
    "edition-strip",
    "stamp-pe-icon",
    "auto-tag",
    "api",
    "ai",
    "ai-editor",
})


def build_parser() -> argparse.ArgumentParser:
    """Construct the unified ``gft`` argument parser."""
    parser = argparse.ArgumentParser(
        prog="gft",
        description="Declarative Godot/.NET game build, quality gate, localization, UI/audio, export, and release CLI.",
    )
    parser.add_argument("--version", action="version", version=f"gframework-game-tools {__version__}")
    parser.add_argument("--config", dest="game_tools_config", type=Path, default=None, help="Path to game_tools.toml.")
    parser.add_argument("--root", dest="root_override", type=Path, default=None, help="Override repository root directory.")

    sub = parser.add_subparsers(dest="command", required=True)

    ver = sub.add_parser("version", help="print package version and resolved config info")
    ver.add_argument("--json", action="store_true")

    sub.add_parser("doctor", help="check pinned .NET SDK, runtime, Godot binary, and export templates")
    sub.add_parser("bootstrap-tools", help="install verified pinned Godot .NET binary into user cache")

    bt = sub.add_parser("bootstrap-templates", help="install verified pinned Godot export templates")
    bt.add_argument("--platform", choices=tuple(toolchain.TEMPLATE_PROFILES), default="windows")
    bt.add_argument("--timeout", type=int, default=600)

    res = sub.add_parser("restore", help="restore locked NuGet dependency graphs")
    res.add_argument("--configuration", choices=("Debug", "Release", "ExportRelease"), default="Release")
    res.add_argument("--runtime", default=None)
    res.add_argument("--update-locks", action="store_true")
    res.add_argument("--timeout", type=int, default=300)

    for cmd_name in ("build", "import"):
        c = sub.add_parser(cmd_name, help=f"run project {cmd_name}")
        c.add_argument("--timeout", type=int, default=300)

    tst = sub.add_parser("test", help="run Python and C# tests (optionally filtered by NUnit --category)")
    tst.add_argument("--category", default=None, help="NUnit TestCategory filter (verifies TRX executed > 0)")
    tst.add_argument("--project", type=Path, default=None, help="Optional specific test .csproj path")
    tst.add_argument("--out-dir", type=Path, default=None, help="Optional report output directory for category runs")
    tst.add_argument("--report-dir-env", default=None, help="Environment variable receiving --out-dir")
    tst.add_argument("--no-build", dest="no_build", action=argparse.BooleanOptionalAction, default=True)
    tst.add_argument("--parallel", action="store_true", help="run Python tool test modules concurrently")
    tst.add_argument("--timeout", type=int, default=300)

    rs = sub.add_parser("run-suite", help="run or list declarative test/simulation suites configured under [suites.<name>]")
    rs.add_argument("suite_name", nargs="?", default=None, help="configured suite name under [suites.<name>]")
    rs.add_argument("--list", dest="list_suites", action="store_true", help="list configured suites")
    rs.add_argument("--out-dir", type=Path, default=None, help="override suite report output directory")
    rs_build_grp = rs.add_mutually_exclusive_group()
    rs_build_grp.add_argument("--no-build", dest="no_build", action="store_true", default=None, help="skip building before running NUnit suite")
    rs_build_grp.add_argument("--build", dest="no_build", action="store_false", help="force building before running NUnit suite (overrides suite no_build = true)")
    rs.add_argument("--env", action="append", dest="env_pairs", default=None, help="extra KEY=VALUE env override (repeatable)")
    rs.add_argument("--timeout", type=int, default=None)
    rs.add_argument("--json", action="store_true")

    sm = sub.add_parser("smoke", help="run headless smoke or isolated Xvfb capture")
    sm.add_argument("--capture", type=Path, default=None)
    sm.add_argument("--capture-dir", type=Path, default=None)
    sm.add_argument("--resolution", default="1280x720")
    sm.add_argument("--desktop", action="store_true")
    sm.add_argument("--timeout", type=int, default=180)

    aud = sub.add_parser("audit", help="run isolated Linux Xvfb UI readability audit and render audit-report.md")
    aud.add_argument("--out-dir", type=Path, default=None)
    aud.add_argument("--resolution", default="1280x720")
    aud.add_argument("--capture-flag", default="--newbie-audit-capture")
    aud.add_argument("--expected-png", action="append", dest="expected_pngs", default=None)
    aud.add_argument("--title", default="UI Readability Audit Report")
    aud.add_argument("--no-fail-on-errors", action="store_true")
    aud.add_argument("--timeout", type=int, default=180)

    prb = sub.add_parser("dev-probe", help="run a scripted isolated Xvfb dev probe and verify JSON report")
    prb_src = prb.add_mutually_exclusive_group(required=True)
    prb_src.add_argument("--script", default=None, help="inline semicolon/newline-separated probe script")
    prb_src.add_argument("--script-file", type=Path, default=None, help="path to probe script file")
    prb.add_argument("--report", type=Path, default=None, help="optional path to write structured JSON report")
    prb.add_argument("--resolution", default="1280x720")
    prb.add_argument("--skip-import", action="store_true")
    prb.add_argument("--marker", default="DEV_PROBE_PASS")
    prb.add_argument("--timeout", type=int, default=180)

    ns = sub.add_parser("net-smoke", help="run dual-process headless networking smoke (host + client)")
    ns.add_argument("--host-arg", action="append", dest="host_args", default=None)
    ns.add_argument("--client-arg", action="append", dest="client_args", default=None)
    ns.add_argument("--host-marker", default="")
    ns.add_argument("--client-marker", default="")
    ns.add_argument("--port", type=int, default=0, help="UDP port (0 allocates an ephemeral localhost port)")
    ns.add_argument("--resolution", default="1280x720")
    ns.add_argument("--timeout", type=int, default=180)
    ns.add_argument(
        "--steam-mock",
        action="store_true",
        help="run paired host/client with GFramework Steam loopback mock arguments and shared state directory",
    )
    ns.add_argument(
        "--steam-mock-dir",
        type=Path,
        default=None,
        help="optional shared directory for --steam-mock state (auto-created temp dir when omitted)",
    )
    ns.add_argument("--host-steam-id", type=int, default=test_runners.DEFAULT_STEAM_MOCK_HOST_ID)
    ns.add_argument("--client-steam-id", type=int, default=test_runners.DEFAULT_STEAM_MOCK_CLIENT_ID)
    ns.add_argument("--host-user", default=test_runners.DEFAULT_STEAM_MOCK_HOST_USER)
    ns.add_argument("--client-user", default=test_runners.DEFAULT_STEAM_MOCK_CLIENT_USER)

    chk = sub.add_parser("check", help="run all enabled gates, extra hooks, and build/test/import/smoke pipeline")
    chk.add_argument("--release", action="store_true", help="include release-only gates and ExportRelease restores")
    chk.add_argument(
        "--parallel",
        dest="parallel",
        action=argparse.BooleanOptionalAction,
        default=None,
        help="execute cgroup-aware 3-phase parallel DAG (overrides [check].parallel)",
    )
    chk.add_argument("--fast", action="store_true", help="skip slow native steps configured in [check].fast_skip_steps")
    chk.add_argument("--only", default="", help="comma-separated list of check steps to run")
    chk.add_argument("--skip", default="", help="comma-separated list of check steps to skip")
    chk.add_argument(
        "--gates-only",
        action="store_true",
        help="run only configured static and pre-restore extra gates (skips after_restore hooks)",
    )
    chk.add_argument("--test-filter", default=None, help="optional NUnit/VSTest filter expression for C# tests")
    chk.add_argument("--timeout", type=int, default=300)

    ex = sub.add_parser("export", help="export a configured desktop preset")
    ex.add_argument("--preset", required=True)
    ex.add_argument("--output", type=Path, default=None)
    ex.add_argument("--version-prefix", default=None)
    ex.add_argument("--version-suffix", default=None)
    ex.add_argument("--pe-version", "--file-version", dest="pe_version", default=None)
    ex.add_argument("--informational-version", default=None)
    ex.add_argument("--release-build", action="store_true")
    ex.add_argument("--pe-icon", default=None, help="override [export].windows_pe_icon .ico path (or res:// path) for Windows PE stamping")
    ex.add_argument("--pe-icon-dry-run", action="store_true", help="validate Windows PE .exe and .ico without invoking rcedit")
    ex.add_argument("--skip-pe-icon", action="store_true", help="skip configured [export].windows_pe_icon post-export hook")
    ex.add_argument("--timeout", type=int, default=600)

    exs = sub.add_parser("export-smoke", help="verify exported artifact layout and run headless opening smoke")
    exs.add_argument("--artifact", type=Path, required=True)
    exs.add_argument("--timeout", type=int, default=180)

    rn = sub.add_parser("run", help="launch foreground game preview (supports --coop dual-window local co-op)")
    rn.add_argument("--headless", action="store_true")
    rn.add_argument("--resolution", default="1280x720")
    rn.add_argument("--timeout", type=int, default=0)
    rn.add_argument("--coop", action="store_true", help="launch paired local host + client co-op preview windows")
    rn.add_argument("--port", type=int, default=0, help="UDP port for --coop (0 allocates an ephemeral localhost port)")
    rn.add_argument("--steam-mock", action="store_true", help="enable GFramework Steam loopback mock arguments")
    rn.add_argument("--steam-mock-dir", type=Path, default=None, help="optional shared mock directory for --steam-mock")
    rn.add_argument("--host-arg", action="append", dest="host_args", default=None)
    rn.add_argument("--client-arg", action="append", dest="client_args", default=None)
    rn.add_argument("--host-position", default=None, help="optional X,Y window position for --coop host (default: 40,60)")
    rn.add_argument("--client-position", default=None, help="optional X,Y window position for --coop client (default: auto side-by-side)")
    rn.add_argument("--client-delay", type=float, default=0.5, help="seconds to wait after spawning host before spawning client in --coop mode")
    rn.add_argument("--host-steam-id", type=int, default=test_runners.DEFAULT_STEAM_MOCK_HOST_ID)
    rn.add_argument("--client-steam-id", type=int, default=test_runners.DEFAULT_STEAM_MOCK_CLIENT_ID)
    rn.add_argument("--host-user", default=test_runners.DEFAULT_STEAM_MOCK_HOST_USER)
    rn.add_argument("--client-user", default=test_runners.DEFAULT_STEAM_MOCK_CLIENT_USER)

    ed = sub.add_parser("editor", help="open project in pinned Godot editor (supports --ai bridge)")
    ed.add_argument("--ai", action="store_true", help="enable checkout-isolated pinned Godot AI editor bridge")
    ed.add_argument("--http-port", type=int, default=None)
    ed.add_argument("--ws-port", type=int, default=None)
    ed.add_argument("--mcp-server-name", default=None)
    ed.add_argument("--timeout", type=int, default=0)

    snap = sub.add_parser("snapshot", help="package Windows snapshots/releases and publish to Gitea")
    snap.add_argument("--app-name", default=None)
    snap.add_argument("--exe-name", default=None)
    snap.add_argument("--preset-name", default=None)
    snap.add_argument("--platform-slug", default="win-x64")
    snap.add_argument(
        "snapshot_args",
        nargs=argparse.REMAINDER,
        help="subcommand and flags forwarded to snapshot CLI (version|package|upload-artifact|prune-artifacts|publish-release)",
    )

    sub.add_parser("runtime-bind", help="bind checkout to PREVIEW_TASK_ID")
    sub.add_parser("runtime-status", help="inspect checkout runtime receipt")
    for rt_cmd in ("runtime-stop", "runtime-destroy"):
        rc = sub.add_parser(rt_cmd, help=f"execute {rt_cmd}")
        rc.add_argument("--confirm-instance", default=None)
        rc.add_argument("--dry-run", action="store_true")

    cf = sub.add_parser("check-file-size", help="check non-C# file-size ceilings and ratchet baseline")
    cf.add_argument("--report", action="store_true")
    cf.add_argument("--json", action="store_true")
    cf.add_argument("--baseline", default=None)
    cf.add_argument("--no-baseline", action="store_true")
    cf.add_argument("--write-baseline", action="store_true")
    cf.add_argument("--tighten", action="store_true")
    cf.add_argument("--check-monotonicity", action="store_true")
    cf.add_argument("--base-ref", default=None)

    cl = sub.add_parser("check-localization", help="validate multi-domain PO catalogs and static references")
    cl.add_argument("--json", action="store_true")
    cl.add_argument("--manifest", type=Path, default=None)
    cl.add_argument("--check-unused-keys", action="store_true")

    fl = sub.add_parser("format-localization", help="normalize split PO catalogs and sync project.godot")
    fl.add_argument("--check", action="store_true")
    fl.add_argument("--migrate-flat", action="store_true")
    fl.add_argument("--json", action="store_true")
    fl.add_argument("--manifest", type=Path, default=None)

    lh = sub.add_parser("check-l10n-hygiene", help="check hardcoded C# UI text and PO whitespace hygiene")
    lh.add_argument("--json", action="store_true")
    lh.add_argument("--manifest", type=Path, default=None)
    lh.add_argument("--han-only", action="store_true")

    for gate_cmd in ("check-ui-theme", "check-ui-chrome", "check-ui-layout", "check-audio"):
        gc = sub.add_parser(gate_cmd, help=f"run {gate_cmd} gate")
        gc.add_argument("--json", action="store_true")

    fg = sub.add_parser("check-font-glyphs", help="validate bundled font cmap glyph coverage and emoji policy on .po files")
    fg.add_argument("--locale-dir", type=Path, default=None)
    fg.add_argument(
        "--font-stack",
        action="append",
        dest="font_stacks",
        default=None,
        help="comma-separated font paths forming one fallback stack (repeatable for Regular/Bold stacks)",
    )
    fg.add_argument("--allow-emoji", action="store_true")
    fg.add_argument("--json", action="store_true")

    eh = sub.add_parser("check-export-hygiene", help="validate export_presets.cfg, artifact leaks, and GDPC .pck forensics")
    eh.add_argument("--presets", default=None)
    eh.add_argument("--require-preset", action="append", dest="required_presets", default=None)
    eh.add_argument("--require-exclude", action="append", dest="required_exclude_tokens", default=None)
    eh.add_argument("--forbid-console-wrapper", action="store_true", default=None)
    eh.add_argument("--require-company-and-copyright", action="store_true", default=None)
    eh.add_argument("--artifact-dir", action="append", dest="artifact_dirs", default=None)
    eh.add_argument("--pck", action="append", dest="pck_paths", default=None)
    eh.add_argument("--forbidden-marker", action="append", dest="forbidden_pck_markers", default=None)
    eh.add_argument("--forbidden-pck-pattern", action="append", dest="forbidden_pck_path_patterns", default=None)
    eh.add_argument("--json", action="store_true")

    cd = sub.add_parser("check-docs", help="run pure-stdlib DOC001..DOC006 documentation hygiene gate")
    cd.add_argument("--max-total-bytes", type=int, default=None)
    cd.add_argument("--max-handwritten-bytes", type=int, default=None)
    cd.add_argument("--max-line-chars", type=int, default=None)
    cd.add_argument("--max-paragraph-chars", type=int, default=None)
    cd.add_argument("--fail-on-warnings", action="store_true", default=None)
    cd.add_argument("--json", action="store_true")

    bk = sub.add_parser("bake-ui-chrome", help="bake procedural 4x-supersampled 9-slice UI chrome PNGs")
    bk.add_argument("--spec", type=Path, default=None)
    bk.add_argument("--out-dir", type=Path, default=None)
    bk.add_argument("--manifest", type=Path, default=None)
    bk.add_argument("--json", action="store_true")

    es = sub.add_parser("edition-strip", help="strip JSON, PO, and PCK artifacts using an allowlist policy")
    es.add_argument("--out-dir", type=Path, required=True)
    es.add_argument("--config", "--policy", dest="policy", type=Path, default=None)
    es.add_argument("--json", action="store_true")

    spi = sub.add_parser("stamp-pe-icon", help="validate and stamp a Windows PE .exe icon via rcedit (supports --dry-run)")
    spi.add_argument("--exe", type=Path, required=True, help="target exported Windows PE executable (.exe)")
    spi.add_argument("--ico", default=None, help="source .ico path (or res:// path; defaults to [export].windows_pe_icon)")
    spi.add_argument("--rcedit", default=None, help="rcedit binary name or path (defaults to [export].windows_pe_icon_rcedit)")
    spi.add_argument("--wine", default=None, help="optional wine binary when invoking Windows rcedit.exe on POSIX")
    spi.add_argument("--on-missing", choices=("warn", "skip", "error"), default=None)
    spi.add_argument("--required-sizes", default=None, help="comma-separated square .ico sizes (empty string disables size check)")
    spi.add_argument("--dry-run", action="store_true")
    spi.add_argument("--timeout", type=int, default=60)
    spi.add_argument("--json", action="store_true")

    at = sub.add_parser("auto-tag", help="calculate SemVer tag from Conventional Commits and optionally tag via GitHub or local Git")
    at.add_argument("--revision", default="HEAD")
    at.add_argument("--mode", choices=("auto", "promote_1_0_0"), default=None)
    at.add_argument("--baseline", default=None)
    at.add_argument("--tag-prefix", default=None)
    at.add_argument("--pre-1-0", dest="pre_1_0", action=argparse.BooleanOptionalAction, default=None)
    at.add_argument("--provider", choices=("github", "local"), default=None)
    at.add_argument("--dry-run", action="store_true")
    at.add_argument("--github-output", type=Path, default=None)
    at.add_argument("--summary-file", type=Path, default=None)
    at.add_argument("--json", action="store_true")

    api_cmd = sub.add_parser("api", help="offline GFramework NuGet capability and XML-doc discovery (shorthand: gft api <Symbol>)")
    api_sub = api_cmd.add_subparsers(dest="api_command", required=True)

    api_search = api_sub.add_parser("search", help="search capability map and installed GFramework XML docs")
    api_search.add_argument("query", help="search query string")
    api_search.add_argument("--installed-only", action="store_true", help="only include installed packages")
    api_search.add_argument("--limit", type=int, default=20, help="maximum results to display")
    api_search.add_argument("--capability-map", type=Path, default=None, help="override capability-map.json path")
    api_search.add_argument("--json", action="store_true")

    api_show = api_sub.add_parser("show", help="inspect a GFramework type, member, or capability")
    api_show.add_argument("target", help="type name, member name, or capability id")
    api_show.add_argument("--signatures", action="store_true", help="include IL signatures via dnx dotnet-inspect when available")
    api_show.add_argument("--capability-map", type=Path, default=None, help="override capability-map.json path")
    api_show.add_argument("--json", action="store_true")

    ai_cmd = sub.add_parser("ai", help="synchronize GFramework AI index and skills for this checkout")
    ai_sub = ai_cmd.add_subparsers(dest="ai_command", required=True)

    ai_sync = ai_sub.add_parser("sync", help="sync bounded AGENTS.md AI index block and gframework-* skills")
    ai_sync.add_argument("--agents-file", type=Path, default=Path("AGENTS.md"))
    ai_sync.add_argument("--skills-dir", type=Path, default=Path(".agents/skills"))
    ai_sync.add_argument("--capability-map", type=Path, default=None, help="override capability-map.json path")
    ai_sync.add_argument("--skills-source", type=Path, default=None, help="override source skills directory")
    ai_sync.add_argument("--check", action="store_true", help="verify zero drift without writing files")
    ai_sync.add_argument("--offline", action="store_true", help="verify lockfile-only AI index freshness without NuGet restore")
    ai_sync.add_argument("--json", action="store_true")

    aie_cmd = sub.add_parser("ai-editor", help="manage pinned checkout-local Godot AI editor bridge")
    aie_sub = aie_cmd.add_subparsers(dest="ai_editor_command", required=True)

    aie_install = aie_sub.add_parser("install", help="install pinned Godot AI plugin and checkout-local venv")
    aie_install.add_argument("--timeout", type=int, default=600)
    aie_install.add_argument("--game-dir", default=None)
    aie_install.add_argument("--json", action="store_true")

    aie_status = aie_sub.add_parser("status", help="inspect Godot AI editor installation and running session")
    aie_status.add_argument("--game-dir", default=None)
    aie_status.add_argument("--json", action="store_true")

    aie_call = aie_sub.add_parser("call", help="invoke a tool on the owned Godot AI editor MCP bridge")
    aie_call.add_argument("tool", nargs="?", default="editor_state")
    aie_call.add_argument("--arguments", default="{}")
    aie_call.add_argument("--image-output", type=Path, default=None)
    aie_call.add_argument("--timeout", type=int, default=90)
    aie_call.add_argument("--game-dir", default=None)

    return parser


def _maybe_load_config(args: argparse.Namespace) -> GameToolsConfig | None:
    explicit = args.game_tools_config
    start_dir = args.root_override or Path.cwd()
    if args.command in _OPTIONAL_CONFIG_COMMANDS and explicit is None:
        try:
            discover_config_path(start_dir=start_dir)
        except ConfigError:
            return None
    return load_config(explicit, start_dir=start_dir, root_override=args.root_override)


def _handle_version(args: argparse.Namespace, cfg: GameToolsConfig | None) -> int:
    payload = {
        "package": "gframework-game-tools",
        "version": __version__,
        "python": platform.python_version(),
        "config": str(cfg.config_path) if (cfg and cfg.config_path) else None,
        "project": cfg.project.name if cfg else None,
    }
    if args.json:
        print(json.dumps(payload, indent=2, ensure_ascii=False))
    else:
        print(f"gframework-game-tools {__version__}")
    return 0


def _handle_ai_editor(args: argparse.Namespace, cfg: GameToolsConfig | None) -> int:
    root = (cfg.root if cfg is not None else (args.root_override or Path.cwd())).resolve()
    game_subdir = args.game_dir or (cfg.project.godot_project_dir if cfg is not None else "game")
    sub_cmd = args.ai_editor_command
    if sub_cmd == "install":
        result = ai_editor.install(root, args.timeout, game_subdir=game_subdir)
        if args.json:
            print(json.dumps(result, indent=2, ensure_ascii=False))
        else:
            print(f"Installed pinned Godot AI v{result['version']} ({result['plugin']}).")
        return 0
    if sub_cmd == "status":
        marker_path = root / ".local/ai-install.json"
        plugin_cfg = root / game_subdir / "addons/godot_ai/plugin.cfg"
        installed = False
        install_error: str | None = None
        try:
            ai_editor.require_install(root, game_subdir=game_subdir)
            installed = True
        except ToolError as exc:
            install_error = str(exc)
        marker_data = None
        if marker_path.is_file():
            try:
                marker_data = json.loads(marker_path.read_text(encoding="utf-8"))
            except (OSError, json.JSONDecodeError):
                marker_data = None
        rt_status = runtime.status(root)
        payload = {
            "version": ai_editor.VERSION,
            "root": str(root),
            "gameDir": game_subdir,
            "installed": installed,
            "ready": bool(installed and isinstance(marker_data, dict) and marker_data.get("ready") is True and ai_editor.runtime_matches(root)),
            "pluginPresent": plugin_cfg.is_file(),
            "python": str(ai_editor.python(root)),
            "runtime": rt_status,
            "error": install_error,
        }
        if args.json:
            print(json.dumps(payload, indent=2, ensure_ascii=False))
        else:
            state = "ready" if payload["ready"] else ("installed" if installed else "not-installed")
            print(f"ai-editor: {state} (pinned v{ai_editor.VERSION}, runtime={rt_status.get('status', 'unknown')})")
            if install_error:
                print(f"  detail: {install_error}")
        return 0
    if sub_cmd == "call":
        venv_python = ai_editor.python(root)
        if not venv_python.is_file():
            raise ToolError(
                f"Checkout AI Python runtime not found at {venv_python}. Run: gft ai-editor install"
            )
        call_argv = [args.tool, "--arguments", args.arguments, "--timeout", str(args.timeout)]
        if args.image_output is not None:
            call_argv.extend(["--image-output", str(args.image_output)])
        pkg_root = str(Path(__file__).resolve().parent.parent)
        env = dict(os.environ)
        existing_py_path = env.get("PYTHONPATH", "")
        env["PYTHONPATH"] = pkg_root + (os.pathsep + existing_py_path if existing_py_path else "")
        bridge_runner = (
            "import json, pathlib, sys; "
            "from gframework_game_tools import ai_editor; "
            "raise SystemExit(ai_editor.bridge_cli_main("
            "pathlib.Path(sys.argv[1]), json.loads(sys.argv[2]), game_subdir=sys.argv[3]))"
        )
        proc = subprocess.run(
            [str(venv_python), "-c", bridge_runner, str(root), json.dumps(call_argv), game_subdir],
            cwd=root,
            env=env,
            check=False,
        )
        return proc.returncode
    raise ToolError(f"Unknown ai-editor subcommand: {sub_cmd}")


def _dispatch(args: argparse.Namespace, cfg: GameToolsConfig | None) -> int:
    cmd = args.command
    if cmd == "version":
        return _handle_version(args, cfg)
    if cmd == "api":
        root = cfg.root if cfg is not None else (args.root_override or Path.cwd())
        if args.api_command == "search":
            return ai_discovery.run_api_search(
                root,
                query=args.query,
                installed_only=args.installed_only,
                limit=args.limit,
                as_json=args.json,
                capability_map=args.capability_map,
            )
        if args.api_command == "show":
            return ai_discovery.run_api_show(
                root,
                target=args.target,
                signatures=args.signatures,
                as_json=args.json,
                capability_map=args.capability_map,
            )
        raise ToolError(f"Unknown api subcommand: {args.api_command}")
    if cmd == "ai":
        root = cfg.root if cfg is not None else (args.root_override or Path.cwd())
        if args.ai_command == "sync":
            return ai_sync.run_ai_sync(
                root,
                agents_file=args.agents_file,
                skills_dir=args.skills_dir,
                check_only=args.check,
                as_json=args.json,
                capability_map=args.capability_map,
                skills_source=args.skills_source,
                offline=args.offline,
            )
        raise ToolError(f"Unknown ai subcommand: {args.ai_command}")
    if cmd == "ai-editor":
        return _handle_ai_editor(args, cfg)
    if cmd == "check-file-size":
        return gate_cli.run_check_file_size(
            cfg,
            root=args.root_override or Path.cwd(),
            report=args.report,
            as_json=args.json,
            baseline=args.baseline,
            no_baseline=args.no_baseline,
            write_baseline=args.write_baseline,
            tighten=args.tighten,
            check_monotonicity=args.check_monotonicity,
            base_ref=args.base_ref,
        )
    if cmd == "check-font-glyphs":
        parsed_stacks = tuple(
            tuple(part.strip() for part in raw_stack.split(",") if part.strip())
            for raw_stack in (args.font_stacks or ())
        )
        return gate_cli.run_check_font_glyphs(
            cfg,
            root=args.root_override or Path.cwd(),
            locale_dir=args.locale_dir,
            font_stacks=parsed_stacks,
            reject_emoji=(False if args.allow_emoji else None),
            as_json=args.json,
        )
    if cmd == "check-export-hygiene":
        return gate_cli.run_check_export_hygiene(
            cfg,
            root=args.root_override or Path.cwd(),
            presets=args.presets,
            required_presets=tuple(args.required_presets or ()),
            required_exclude_tokens=tuple(args.required_exclude_tokens or ()),
            forbid_console_wrapper=args.forbid_console_wrapper,
            require_company_and_copyright=args.require_company_and_copyright,
            artifact_dirs=tuple(args.artifact_dirs or ()),
            pck_paths=tuple(args.pck_paths or ()),
            forbidden_pck_markers=tuple(args.forbidden_pck_markers or ()),
            forbidden_pck_path_patterns=tuple(args.forbidden_pck_path_patterns or ()),
            as_json=args.json,
        )
    if cmd == "check-docs":
        return gate_cli.run_check_docs(
            cfg,
            root=args.root_override or Path.cwd(),
            max_total_bytes=args.max_total_bytes,
            max_handwritten_bytes=args.max_handwritten_bytes,
            max_line_chars=args.max_line_chars,
            max_paragraph_chars=args.max_paragraph_chars,
            fail_on_warnings=args.fail_on_warnings,
            as_json=args.json,
        )
    if cmd == "bake-ui-chrome":
        return gate_cli.run_bake_ui_chrome(
            cfg, spec=args.spec, out_dir=args.out_dir, manifest=args.manifest, as_json=args.json
        )
    if cmd == "edition-strip":
        return gate_cli.run_edition_strip(
            cfg,
            root=args.root_override or Path.cwd(),
            out_dir=args.out_dir,
            policy=args.policy,
            as_json=args.json,
        )
    if cmd == "stamp-pe-icon":
        effective_root = cfg.root if cfg is not None else (args.root_override or Path.cwd()).resolve()
        godot_dir = cfg.project.godot_project_dir if cfg is not None else "game"
        icon_spec = args.ico if args.ico is not None else (cfg.export.windows_pe_icon if cfg is not None else None)
        if not icon_spec:
            raise ToolError("stamp-pe-icon requires --ico (or [export].windows_pe_icon in game_tools.toml).")
        resolved_ico = windows_pe_icon.resolve_icon_path(effective_root, godot_dir, icon_spec)
        rcedit_bin = args.rcedit if args.rcedit is not None else (
            cfg.export.windows_pe_icon_rcedit if cfg is not None else "rcedit"
        )
        on_missing = args.on_missing if args.on_missing is not None else (
            cfg.export.windows_pe_icon_on_missing if cfg is not None else "warn"
        )
        req_sizes = (
            windows_pe_icon._parse_required_sizes(args.required_sizes)
            if args.required_sizes is not None
            else (cfg.export.windows_pe_icon_required_sizes if cfg is not None else windows_pe_icon.DEFAULT_REQUIRED_ICO_SIZES)
        )
        resolved_exe = (
            args.exe.expanduser().resolve()
            if args.exe.is_absolute()
            else (effective_root / args.exe).resolve()
        )
        result = windows_pe_icon.stamp_windows_pe_icon(
            resolved_exe,
            resolved_ico,
            rcedit_bin=rcedit_bin,
            wine_bin=args.wine,
            required_ico_sizes=req_sizes,
            dry_run=args.dry_run,
            on_missing_rcedit=on_missing,
            timeout=args.timeout,
        )
        if args.json:
            print(json.dumps(result.to_dict(), indent=2, ensure_ascii=False))
        else:
            frames_str = ", ".join(f"{w}x{h}" for w, h in result.ico_frames)
            print(
                f"WindowsPeIcon [{result.status}]: {result.exe_path} ({result.pe_format}/{result.pe_arch}) "
                f"<- {result.ico_path} [{frames_str}]"
            )
        return 0
    if cmd == "auto-tag":
        at_argv: list[str] = ["--revision", args.revision]
        if args.root_override is not None:
            at_argv.extend(["--root", str(args.root_override)])
        if args.mode is not None:
            at_argv.extend(["--mode", args.mode])
        if args.baseline is not None:
            at_argv.extend(["--baseline", args.baseline])
        if args.tag_prefix is not None:
            at_argv.extend(["--tag-prefix", args.tag_prefix])
        if args.pre_1_0 is not None:
            at_argv.append("--pre-1-0" if args.pre_1_0 else "--no-pre-1-0")
        if args.provider is not None:
            at_argv.extend(["--provider", args.provider])
        if args.dry_run:
            at_argv.append("--dry-run")
        if args.github_output is not None:
            at_argv.extend(["--github-output", str(args.github_output)])
        if args.summary_file is not None:
            at_argv.extend(["--summary-file", str(args.summary_file)])
        if args.json:
            at_argv.append("--json")
        return gate_cli.run_auto_tag(cfg, at_argv)

    assert cfg is not None
    if cmd == "doctor":
        return dev_cli.run_doctor(cfg)
    if cmd == "bootstrap-tools":
        return dev_cli.run_bootstrap_tools(cfg)
    if cmd == "bootstrap-templates":
        return dev_cli.run_bootstrap_templates(cfg, args.platform, args.timeout)
    if cmd == "restore":
        return dev_cli.run_restore(cfg, args.configuration, args.runtime, args.update_locks, args.timeout)
    if cmd == "build":
        return dev_cli.run_build(cfg, args.timeout)
    if cmd == "test":
        return dev_cli.run_test(
            cfg,
            args.timeout,
            category=args.category,
            project=args.project,
            out_dir=args.out_dir,
            report_dir_env=args.report_dir_env,
            no_build=args.no_build,
            parallel=args.parallel,
        )
    if cmd == "run-suite":
        env_overrides: dict[str, str] = {}
        for pair in args.env_pairs or ():
            if "=" not in pair:
                raise ToolError(f"Invalid --env entry {pair!r}; expected KEY=VALUE.")
            k, v = pair.split("=", 1)
            k = k.strip()
            if not k:
                raise ToolError(f"Invalid --env entry {pair!r}; key must not be empty.")
            env_overrides[k] = v
        return dev_cli.run_suite(
            cfg,
            args.suite_name,
            list_only=args.list_suites,
            as_json=args.json,
            out_dir=args.out_dir,
            timeout=args.timeout,
            no_build=args.no_build,
            env_overrides=env_overrides or None,
        )
    if cmd == "import":
        return dev_cli.run_import(cfg, args.timeout)
    if cmd == "smoke":
        return dev_cli.run_smoke(
            cfg,
            capture=args.capture,
            capture_dir=args.capture_dir,
            resolution=args.resolution,
            desktop=args.desktop,
            timeout=args.timeout,
        )
    if cmd == "audit":
        return dev_cli.run_audit(
            cfg,
            out_dir=args.out_dir,
            resolution=args.resolution,
            capture_flag=args.capture_flag,
            expected_pngs=tuple(args.expected_pngs or ()),
            title=args.title,
            fail_on_errors=not args.no_fail_on_errors,
            timeout=args.timeout,
        )
    if cmd == "dev-probe":
        return dev_cli.run_dev_probe(cfg, args)
    if cmd == "net-smoke":
        return dev_cli.run_net_smoke(
            cfg,
            host_args=tuple(args.host_args or ()),
            client_args=tuple(args.client_args or ()),
            host_marker=args.host_marker,
            client_marker=args.client_marker,
            port=args.port,
            resolution=args.resolution,
            timeout=args.timeout,
            steam_mock=args.steam_mock,
            steam_mock_dir=args.steam_mock_dir,
            host_steam_id=args.host_steam_id,
            client_steam_id=args.client_steam_id,
            host_user=args.host_user,
            client_user=args.client_user,
        )
    if cmd == "check":
        only_steps = tuple(s.strip() for s in args.only.split(",") if s.strip())
        skip_steps = tuple(s.strip() for s in args.skip.split(",") if s.strip())
        return dev_cli.run_check(
            cfg,
            release=args.release,
            parallel=args.parallel,
            gates_only=args.gates_only,
            fast=args.fast,
            only=only_steps,
            skip=skip_steps,
            timeout=args.timeout,
            test_filter=args.test_filter,
        )
    if cmd == "export":
        return dev_cli.run_export(cfg, args)
    if cmd == "export-smoke":
        return dev_cli.run_export_smoke(cfg, args.artifact, args.timeout)
    if cmd == "run":
        return dev_cli.run_game(
            cfg,
            headless=args.headless,
            resolution=args.resolution,
            timeout=args.timeout,
            coop=args.coop,
            port=args.port,
            steam_mock=args.steam_mock,
            steam_mock_dir=args.steam_mock_dir,
            host_args=tuple(args.host_args or ()),
            client_args=tuple(args.client_args or ()),
            host_position=args.host_position,
            client_position=args.client_position,
            client_delay=args.client_delay,
            host_steam_id=args.host_steam_id,
            client_steam_id=args.client_steam_id,
            host_user=args.host_user,
            client_user=args.client_user,
        )
    if cmd == "editor":
        return dev_cli.run_editor(
            cfg,
            timeout=args.timeout,
            ai=args.ai,
            http_port=args.http_port,
            ws_port=args.ws_port,
            mcp_server_name=args.mcp_server_name,
        )
    if cmd == "snapshot":
        snap_argv = list(args.snapshot_args or ())
        if snap_argv and snap_argv[0] == "--":
            snap_argv = snap_argv[1:]
        if not snap_argv:
            snap_argv = ["--help"]
        return dev_cli.run_snapshot(
            cfg,
            snap_argv,
            app_name=args.app_name,
            exe_name=args.exe_name,
            preset_name=args.preset_name,
            platform_slug=args.platform_slug,
        )
    if cmd in ("runtime-bind", "runtime-status", "runtime-stop", "runtime-destroy"):
        return dev_cli.run_runtime_command(
            cfg,
            cmd,
            confirm_instance=getattr(args, "confirm_instance", None),
            dry_run=bool(getattr(args, "dry_run", False)),
        )
    if cmd == "check-localization":
        return gate_cli.run_check_localization(
            cfg, as_json=args.json, manifest=args.manifest, check_unused_keys=args.check_unused_keys
        )
    if cmd == "format-localization":
        return gate_cli.run_format_localization(
            cfg, check_only=args.check, migrate_flat=args.migrate_flat, as_json=args.json, manifest=args.manifest
        )
    if cmd == "check-l10n-hygiene":
        return gate_cli.run_check_l10n_hygiene(cfg, as_json=args.json, manifest=args.manifest, han_only=args.han_only)
    if cmd == "check-ui-theme":
        return gate_cli.run_check_ui_theme(cfg, as_json=args.json)
    if cmd == "check-ui-chrome":
        return gate_cli.run_check_ui_chrome(cfg, as_json=args.json)
    if cmd == "check-ui-layout":
        return gate_cli.run_check_ui_layout(cfg, as_json=args.json)
    if cmd == "check-audio":
        return gate_cli.run_check_audio(cfg, as_json=args.json)
    raise ToolError(f"Unknown command: {cmd}")


def _normalize_argv(argv: list[str] | None) -> list[str] | None:
    """Allow ``gft api <Symbol> [options]`` as shorthand for ``gft api show <Symbol> [options]``."""
    tokens = list(sys.argv[1:] if argv is None else argv)
    idx = 0
    while idx < len(tokens):
        tok = tokens[idx]
        if tok in ("--config", "--root"):
            idx += 2
            continue
        if tok.startswith(("--config=", "--root=")):
            idx += 1
            continue
        if tok.startswith("-"):
            return tokens
        break

    if idx >= len(tokens) or tokens[idx] != "api":
        return tokens

    scan = idx + 1
    while scan < len(tokens):
        tok = tokens[scan]
        if tok in ("-h", "--help"):
            return tokens
        if tok in ("--capability-map", "--limit"):
            scan += 2
            continue
        if tok.startswith(("--capability-map=", "--limit=")) or tok in ("--signatures", "--json", "--installed-only"):
            scan += 1
            continue
        if tok.startswith("-"):
            scan += 1
            continue
        if tok in ("search", "show"):
            return tokens
        tokens.insert(idx + 1, "show")
        return tokens
    return tokens


def main(argv: list[str] | None = None) -> int:
    """Primary console-script entrypoint for ``gft``."""
    args = build_parser().parse_args(_normalize_argv(argv))
    try:
        cfg = _maybe_load_config(args)
        return _dispatch(args, cfg)
    except (
        ConfigError,
        LocalizationConfigError,
        ToolError,
        runtime.OwnershipError,
        OSError,
        ValueError,
        subprocess.SubprocessError,
    ) as exc:
        print(f"ERROR: {exc}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
