# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Optional pinned Godot AI editor setup, checkout-local settings, and verified MCP bridge."""
from __future__ import annotations

import argparse
import asyncio
import base64
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import socket
import subprocess
import sys
import tempfile
import venv

from . import runtime
from .toolchain import ToolError, download, extract_checked

VERSION = "4.4.1"
UV_VERSION = "0.13.7"
PLUGIN_URL = f"https://github.com/hi-godot/godot-ai/releases/download/v{VERSION}/godot-ai-v4-plugin.zip"
PLUGIN_SHA256 = "aa101a3e8991e95fb2a358cae1aeb06f3550622daea10b366aeda81335a91f7f"
PLUGIN_ENTRY = "res://addons/godot_ai/plugin.cfg"
HELPER_ENTRY = "*res://addons/godot_ai/runtime/game_helper.gd"


def python(root: Path) -> Path:
    return root / ".local/ai-venv" / ("Scripts/python.exe" if os.name == "nt" else "bin/python")


def executable(root: Path, name: str) -> Path:
    return python(root).parent / (name + ".exe" if os.name == "nt" else name)


def environment(root: Path, base: dict[str, str]) -> dict[str, str]:
    local = root / ".local"
    result = dict(
        base,
        GODOT_AI_DISABLE_TELEMETRY="true",
        GODOT_AI_MODE="user",
        XDG_CONFIG_HOME=str(local / "editor-config"),
        XDG_DATA_HOME=str(local / "editor-data"),
        GODOT_AI_RUNTIME_DIR=str(local / "ai-runtime"),
        UV_CACHE_DIR=str(local / "uv-cache"),
        UV_OFFLINE="1",
    )
    result["PATH"] = str(python(root).parent) + os.pathsep + result.get("PATH", "")
    return result


def install(root: Path, timeout: int, *, game_subdir: str = "game") -> dict:
    """Install an exact optional release without changing global clients/tools."""
    local = root / ".local"
    local.mkdir(parents=True, exist_ok=True)
    plugin = root / game_subdir / "addons/godot_ai"
    marker = local / "ai-install.json"
    if plugin.exists():
        if plugin.is_symlink() or not marker.is_file() or json.loads(marker.read_text()).get("sha256") != PLUGIN_SHA256:
            raise ToolError("Existing Godot AI add-on is not this checkout's pinned installation; preserve it and migrate explicitly.")
        if f'version="{VERSION}"' not in (plugin / "plugin.cfg").read_text():
            raise ToolError("Existing Godot AI version differs; migrate explicitly.")
    else:
        with tempfile.TemporaryDirectory(prefix="ai-install-", dir=local) as temporary:
            stage = Path(temporary)
            archive = stage / "plugin.zip"
            download(PLUGIN_URL, archive, timeout=timeout)
            if hashlib.sha256(archive.read_bytes()).hexdigest() != PLUGIN_SHA256:
                raise ToolError("Godot AI archive SHA256 mismatch; nothing installed.")
            extract_checked(archive, stage / "unpacked")
            source = stage / "unpacked/addons/godot_ai"
            if not (source / "plugin.cfg").is_file():
                raise ToolError("Godot AI release has an unexpected layout.")
            plugin.parent.mkdir(parents=True, exist_ok=True)
            if plugin.parent.is_symlink():
                raise ToolError("Refusing a redirected add-ons installation directory.")
            shutil.copytree(source, plugin)
            marker.write_text(json.dumps({"version": VERSION, "sha256": PLUGIN_SHA256}, indent=2) + "\n")
    marker.write_text(json.dumps({"version": VERSION, "sha256": PLUGIN_SHA256, "ready": False}, indent=2) + "\n")
    interpreter = python(root)
    venv.EnvBuilder(with_pip=True).create(local / "ai-venv")
    subprocess.run(
        [str(interpreter), "-m", "pip", "install", "--disable-pip-version-check", f"godot-ai=={VERSION}", f"uv=={UV_VERSION}"],
        cwd=root,
        check=True,
        timeout=timeout,
    )
    env = environment(root, dict(os.environ))
    env.pop("UV_OFFLINE", None)
    subprocess.run(
        [str(executable(root, "uvx")), "--from", f"godot-ai=={VERSION}", "godot-ai", "--version"],
        cwd=root,
        env=env,
        check=True,
        timeout=timeout,
    )
    marker.write_text(json.dumps({"version": VERSION, "sha256": PLUGIN_SHA256, "ready": True}, indent=2) + "\n")
    return {"version": VERSION, "plugin": str(plugin), "python": str(interpreter)}


def require_install(root: Path, *, game_subdir: str = "game") -> None:
    marker = root / ".local/ai-install.json"
    plugin = root / game_subdir / "addons/godot_ai/plugin.cfg"
    if not marker.is_file() or not python(root).is_file() or not plugin.is_file() or not all(
        executable(root, tool).is_file() for tool in ("godot-ai", "uvx")
    ):
        raise ToolError("Optional Godot AI is missing. Run: python3 scripts/dev.py bootstrap-ai")
    if json.loads(marker.read_text()).get("sha256") != PLUGIN_SHA256 or f'version="{VERSION}"' not in plugin.read_text():
        raise ToolError("Godot AI installation differs from the pinned release; migrate explicitly.")


def runtime_matches(root: Path) -> bool:
    """Check only the checkout-local Python runtime; never launch the engine."""
    try:
        result = subprocess.run(
            [str(python(root)), "-c", "from importlib.metadata import version; print(version('godot-ai')); print(version('uv'))"],
            cwd=root,
            capture_output=True,
            text=True,
            timeout=20,
            check=False,
        )
    except (OSError, subprocess.SubprocessError):
        return False
    return result.returncode == 0 and result.stdout.splitlines() == [VERSION, UV_VERSION]


def ensure_install(root: Path, timeout: int, *, game_subdir: str = "game") -> None:
    """Prepare optional AI on first explicit use in any checkout, reusing valid tools."""
    try:
        require_install(root, game_subdir=game_subdir)
    except ToolError:
        ready = False
    else:
        metadata = json.loads((root / ".local/ai-install.json").read_text())
        ready = metadata.get("ready") is True and runtime_matches(root)
    if ready:
        return
    print("Preparing pinned Godot AI tools for this checkout...", flush=True)
    install(root, timeout, game_subdir=game_subdir)
    require_install(root, game_subdir=game_subdir)
    if not runtime_matches(root):
        raise ToolError("Godot AI Python runtime did not become ready; inspect the setup output before retrying.")


def set_key(text: str, section: str, key: str, value: str) -> str:
    """Replace one Godot value, including dictionaries reformatted by Godot."""
    heading = re.search(r"(?m)^\[" + re.escape(section) + r"\]\s*$", text)
    if not heading:
        return text.rstrip() + f"\n\n[{section}]\n{key}={value}\n"
    start = heading.end()
    following = re.search(r"(?m)^\[", text[start:])
    end = start + following.start() if following else len(text)
    body = text[start:end]
    expression = r"(?m)^" + re.escape(key) + r"[ \t]*=[ \t]*"
    match = re.search(expression, body)
    if match:
        index = match.end()
        quoted = escaped = False
        depth = 0
        while index < len(body):
            char = body[index]
            if quoted:
                if escaped:
                    escaped = False
                elif char == "\\":
                    escaped = True
                elif char == '"':
                    quoted = False
            elif char == '"':
                quoted = True
            elif char in "([{":
                depth += 1
            elif char in ")]}":
                depth -= 1
            elif depth == 0 and char in "\n;":
                break
            index += 1
        suffix = body[index:]
        spacing = " " if suffix.startswith(";") else ""
        body = body[:match.end()] + value + spacing + suffix
    else:
        body = body.rstrip() + f"\n{key}={value}\n\n"
    return text[:start] + body + text[end:]


def choose_ports(root: Path, http: int | None, websocket: int | None) -> dict:
    if (http is None) != (websocket is None):
        raise ToolError("Specify --http-port and --ws-port together.")
    file = root / ".local/ai-endpoints.json"
    previous = json.loads(file.read_text()) if file.is_file() else None
    ports = [http, websocket] if http is not None else (
        [previous["http_port"], previous["ws_port"]] if previous else [0, 0]
    )
    if any(not isinstance(port, int) or port != 0 and not 1024 <= port <= 65535 for port in ports):
        raise ToolError("AI ports must be in 1024..65535.")
    if http is not None and http == websocket:
        raise ToolError("AI HTTP and WebSocket ports must differ.")
    sockets = []
    try:
        for port in ports:
            sock = socket.socket()
            sockets.append(sock)
            sock.bind(("127.0.0.1", port))
        pair = {"http_port": sockets[0].getsockname()[1], "ws_port": sockets[1].getsockname()[1]}
    except OSError as error:
        raise ToolError("AI port is already occupied; stop its owner or select another explicit port pair.") from error
    finally:
        for sock in sockets:
            sock.close()
    file.parent.mkdir(parents=True, exist_ok=True)
    file.write_text(json.dumps(pair, indent=2) + "\n")
    return pair


def configure(root: Path, pair: dict, *, mcp_server_name: str = "gframework-godot") -> None:
    path = root / ".local/editor-config/godot/editor_settings-4.8.tres"
    path.parent.mkdir(parents=True, exist_ok=True)
    text = path.read_text() if path.is_file() else '[gd_resource type="EditorSettings" format=3]\n\n[resource]\n'
    values = {
        "v4_endpoint_ports": '{"http_port":%d,"ws_port":%d}' % (pair["http_port"], pair["ws_port"]),
        "telemetry_enabled": "false",
        "auto_reconfigure_clients": "false",
        "mcp_client_scope": '"project"',
        "keep_server_on_exit": "false",
    }
    for name, value in values.items():
        text = set_key(text, "resource", "godot_ai/" + name, value)
    path.write_text(text)
    args = ["attach", "--port", str(pair["http_port"]), "--ws-port", str(pair["ws_port"]), "--disable-telemetry"]
    env = environment(root, {})
    env.pop("PATH", None)
    entry = {"command": str(executable(root, "godot-ai")), "args": args, "env": env}
    (root / ".local/mcp.wsl.json").write_text(json.dumps({"mcpServers": {mcp_server_name: entry}}, indent=2) + "\n")
    distro = os.environ.get("WSL_DISTRO_NAME")
    if distro:
        windows = {
            "command": "wsl.exe",
            "args": [
                "-d", distro, "--cd", str(root), "--", "env",
                *[key + "=" + value for key, value in env.items()],
                str(executable(root, "godot-ai")),
                *args,
            ],
        }
        (root / ".local/mcp.windows.json").write_text(
            json.dumps({"mcpServers": {mcp_server_name: windows}}, indent=2) + "\n"
        )


def enable(root: Path, *, game_subdir: str = "game") -> None:
    path = root / game_subdir / "project.godot"
    text = path.read_text()
    journal = root / ".local/ai-session.json"
    if journal.exists():
        raise ToolError("An unfinished AI session needs runtime-stop before another launch.")
    if PLUGIN_ENTRY in text or re.search(r"(?m)^_mcp_game_helper\s*=", text):
        raise ToolError("Godot AI is already registered outside this session; preserve it and disable it explicitly first.")
    section = re.search(r"(?ms)^\[editor_plugins\]\s*(.*?)(?=^\[|\Z)", text)
    enabled = re.search(r"(?ms)^enabled\s*=\s*PackedStringArray\((.*?)\)", section[1]) if section else None
    items = re.findall(r'"([^"\n]+)"', enabled[1]) if enabled else []
    journal.parent.mkdir(parents=True, exist_ok=True)
    activated = set_key(
        text,
        "editor_plugins",
        "enabled",
        "PackedStringArray(" + ", ".join(json.dumps(item) for item in [*items, PLUGIN_ENTRY]) + ")",
    )
    journal.write_text(
        json.dumps(
            {
                "original": text,
                "activated": activated,
                "plugin_section_existed": bool(section),
                "autoload_section_existed": "[autoload]" in text,
            },
            ensure_ascii=False,
        )
    )
    path.write_text(activated)


def cleanup(root: Path, *, game_subdir: str = "game") -> None:
    """Remove session registrations; restore original bytes if no user edit exists."""
    journal = root / ".local/ai-session.json"
    if not journal.is_file():
        return
    saved = json.loads(journal.read_text())
    path = root / game_subdir / "project.godot"
    text = path.read_text()
    if text == saved["activated"]:
        path.write_text(saved["original"])
        journal.unlink()
        return
    helper = re.search(r"(?m)^_mcp_game_helper\s*=\s*(.*)$", text)
    if helper and helper[1].strip() != json.dumps(HELPER_ENTRY):
        raise ToolError("AI helper registration was changed externally; preserve it for inspection.")
    text = re.sub(r"(?m)^_mcp_game_helper\s*=.*\n?", "", text)
    section = re.search(r"(?ms)^\[editor_plugins\]\s*(.*?)(?=^\[|\Z)", text)
    if section:
        enabled = re.search(r"(?ms)^enabled\s*=\s*PackedStringArray\((.*?)\)", section[1])
        if enabled:
            items = [item for item in re.findall(r'"([^"\n]+)"', enabled[1]) if item != PLUGIN_ENTRY]
            offset = section.start(1)
            text = (
                text[:offset + enabled.start(1)]
                + ", ".join(json.dumps(item) for item in items)
                + text[offset + enabled.end(1):]
            )
            if not items and not saved["plugin_section_existed"]:
                section = re.search(r"(?ms)^\[editor_plugins\]\s*(.*?)(?=^\[|\Z)", text)
                body = re.sub(r"(?m)^enabled\s*=\s*PackedStringArray\(\)[ \t]*\n?", "", section[1])
                text = text[:section.start(1)] + body + text[section.end(1):]
    for sec_name, existed in (("editor_plugins", saved["plugin_section_existed"]), ("autoload", saved["autoload_section_existed"])):
        if not existed:
            text = re.sub(r"(?m)^\[" + sec_name + r"\]\s*(?=^\[|\Z)", "", text)
    path.write_text(text)
    journal.unlink(missing_ok=True)


def structured(result) -> dict:
    """Accept MCP SDK aliases while retaining truthful errors and text responses."""
    error = getattr(result, "is_error", getattr(result, "isError", False))
    if error:
        raise ToolError("Godot AI tool failed: " + str(result))
    value = getattr(result, "structured_content", getattr(result, "structuredContent", None))
    if value is None:
        for block in result.content:
            if getattr(block, "type", None) == "text":
                try:
                    value = json.loads(block.text)
                    break
                except json.JSONDecodeError:
                    continue
    return value or {}


def editor_session(data: dict, sessions: list[dict], game: Path) -> str:
    matches = [
        entry for entry in sessions
        if entry.get("project_path")
        and Path(entry["project_path"]).resolve() == game.resolve()
        and str(entry.get("editor_pid")) == str(data["pid"])
        and entry.get("plugin_version") == VERSION
    ]
    if len(matches) != 1:
        raise ToolError(
            "AI endpoint is not uniquely connected to this checkout's recorded editor; no tool was dispatched. "
            + json.dumps([{key: entry.get(key) for key in ("project_path", "editor_pid", "plugin_version")} for entry in sessions])
        )
    return matches[0]["session_id"]


async def call_bridge(root: Path, args, *, game_subdir: str = "game") -> int:
    from mcp import ClientSession, StdioServerParameters
    from mcp.client.stdio import stdio_client

    data = runtime.status(root)
    if data["status"] != "running" or data.get("mode") != "ai" or not data.get("ai_ports"):
        raise ToolError("No owned AI editor is running. Start: python3 scripts/dev.py editor --ai")
    ports = data["ai_ports"]
    parameters = StdioServerParameters(
        command=str(executable(root, "godot-ai")),
        args=["attach", "--port", str(ports["http_port"]), "--ws-port", str(ports["ws_port"]), "--disable-telemetry"],
        env=environment(root, dict(os.environ)),
    )
    arguments = json.loads(args.arguments)
    if not isinstance(arguments, dict):
        raise ToolError("--arguments must be a JSON object.")
    with (root / ".local/mcp-client.log").open("a", encoding="utf-8") as errors:
        async with stdio_client(parameters, errlog=errors) as (read, write):
            async with ClientSession(read, write) as session:
                await session.initialize()
                result = structured(await session.call_tool("session_manage", {"op": "list"}))
                deadline = asyncio.get_running_loop().time() + 20
                while not result.get("sessions") and asyncio.get_running_loop().time() < deadline:
                    if runtime.status(root)["status"] != "running":
                        raise ToolError("The owned AI editor stopped before becoming ready.")
                    await asyncio.sleep(0.5)
                    result = structured(await session.call_tool("session_manage", {"op": "list"}))
                sid = editor_session(data, result.get("sessions", []), root / game_subdir)
                requested = arguments.get("session_id", sid)
                if requested != sid:
                    raise ToolError("The requested session differs from this checkout's owned editor.")
                arguments["session_id"] = sid
                result = await session.call_tool(args.tool, arguments)
                value = structured(result)
                if args.image_output:
                    images = [block for block in result.content if getattr(block, "type", None) == "image"]
                    if not images:
                        raise ToolError("Tool returned no image; no screenshot was saved.")
                    destination = args.image_output.expanduser().resolve()
                    destination.parent.mkdir(parents=True, exist_ok=True)
                    destination.write_bytes(base64.b64decode(images[0].data, validate=True))
                print(json.dumps(value, ensure_ascii=False), flush=True)
    return 0


def bridge_cli_main(root: Path, argv: list[str] | None = None, *, game_subdir: str = "game") -> int:
    parser = argparse.ArgumentParser(description="Call a verified Godot AI editor MCP bridge.")
    parser.add_argument("tool", nargs="?", default="editor_state")
    parser.add_argument("--arguments", default="{}")
    parser.add_argument("--image-output", type=Path)
    parser.add_argument("--timeout", type=int, default=90)
    args = parser.parse_args(argv)
    if args.timeout <= 0:
        parser.error("--timeout must be positive")
    runtime.enable_subreaper()
    try:
        return asyncio.run(asyncio.wait_for(call_bridge(root, args, game_subdir=game_subdir), timeout=args.timeout))
    except Exception as error:
        def messages(item):
            return "; ".join(messages(child) for child in item.exceptions) if isinstance(item, ExceptionGroup) else str(item)

        print(f"ERROR: {messages(error)}", file=sys.stderr)
        return 1
    finally:
        data = runtime.status(root)
        if data["status"] == "running":
            runtime.refresh(root, data)
