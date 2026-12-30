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

from . import __version__, ai_discovery, ai_editor, ai_sync, dev_cli, gate_cli, runtime, toolchain
from .config import ConfigError, GameToolsConfig, discover_config_path, load_config
from .localization import LocalizationConfigError
from .toolchain import ToolError

_OPTIONAL_CONFIG_COMMANDS = frozenset({
    "version",
    "check-file-size",
    "bake-ui-chrome",
    "edition-strip",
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

    for cmd_name in ("build", "test", "import"):
        c = sub.add_parser(cmd_name, help=f"run project {cmd_name}")
        c.add_argument("--timeout", type=int, default=300)

    sm = sub.add_parser("smoke", help="run headless smoke or isolated Xvfb capture")
    sm.add_argument("--capture", type=Path, default=None)
    sm.add_argument("--capture-dir", type=Path, default=None)
    sm.add_argument("--resolution", default="1280x720")
    sm.add_argument("--desktop", action="store_true")
    sm.add_argument("--timeout", type=int, default=180)

    chk = sub.add_parser("check", help="run all enabled gates, extra hooks, and build/test/import/smoke pipeline")
    chk.add_argument("--release", action="store_true", help="include release-only gates and ExportRelease restores")
    chk.add_argument("--parallel", action="store_true", help="execute static quality gates concurrently")
    chk.add_argument(
        "--gates-only",
        action="store_true",
        help="run only configured static and pre-restore extra gates (skips after_restore hooks)",
    )
    chk.add_argument("--timeout", type=int, default=300)

    ex = sub.add_parser("export", help="export a configured desktop preset")
    ex.add_argument("--preset", required=True)
    ex.add_argument("--output", type=Path, default=None)
    ex.add_argument("--version-prefix", default=None)
    ex.add_argument("--version-suffix", default=None)
    ex.add_argument("--pe-version", "--file-version", dest="pe_version", default=None)
    ex.add_argument("--informational-version", default=None)
    ex.add_argument("--release-build", action="store_true")
    ex.add_argument("--timeout", type=int, default=600)

    exs = sub.add_parser("export-smoke", help="verify exported artifact layout and run headless opening smoke")
    exs.add_argument("--artifact", type=Path, required=True)
    exs.add_argument("--timeout", type=int, default=180)

    rn = sub.add_parser("run", help="launch foreground game preview")
    rn.add_argument("--headless", action="store_true")
    rn.add_argument("--resolution", default="1280x720")
    rn.add_argument("--timeout", type=int, default=0)

    ed = sub.add_parser("editor", help="open project in pinned Godot editor")
    ed.add_argument("--timeout", type=int, default=0)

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

    bk = sub.add_parser("bake-ui-chrome", help="bake procedural 4x-supersampled 9-slice UI chrome PNGs")
    bk.add_argument("--spec", type=Path, default=None)
    bk.add_argument("--out-dir", type=Path, default=None)
    bk.add_argument("--manifest", type=Path, default=None)
    bk.add_argument("--json", action="store_true")

    es = sub.add_parser("edition-strip", help="strip JSON, PO, and PCK artifacts using an allowlist policy")
    es.add_argument("--out-dir", type=Path, required=True)
    es.add_argument("--config", "--policy", dest="policy", type=Path, default=None)
    es.add_argument("--json", action="store_true")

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
        return dev_cli.run_test(cfg, args.timeout)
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
    if cmd == "check":
        return dev_cli.run_check(
            cfg,
            release=args.release,
            parallel=args.parallel,
            gates_only=args.gates_only,
            timeout=args.timeout,
        )
    if cmd == "export":
        return dev_cli.run_export(cfg, args)
    if cmd == "export-smoke":
        return dev_cli.run_export_smoke(cfg, args.artifact, args.timeout)
    if cmd == "run":
        return dev_cli.run_game(cfg, headless=args.headless, resolution=args.resolution, timeout=args.timeout)
    if cmd == "editor":
        return dev_cli.run_editor(cfg, timeout=args.timeout)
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
