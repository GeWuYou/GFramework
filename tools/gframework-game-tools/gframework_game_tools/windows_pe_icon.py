# Copyright (c) 2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Product-neutral Windows PE executable (.exe) icon stamping & verification utility."""
from __future__ import annotations

import argparse
from collections.abc import Callable, Sequence
from dataclasses import dataclass
import json
import os
from pathlib import Path
import shutil
import struct
import subprocess
import sys
from typing import Any

from . import export_hygiene_gate
from .toolchain import ToolError

DEFAULT_REQUIRED_ICO_SIZES: tuple[int, ...] = (16, 32, 48, 256)
MISSING_TOOL_BEHAVIORS: frozenset[str] = frozenset({"warn", "skip", "error"})
_PE_MACHINE_NAMES: dict[int, str] = {
    0x014C: "x86",
    0x8664: "x64",
    0xAA64: "arm64",
}
_DEFAULT_RCEDIT_CANDIDATES: tuple[str, ...] = (
    "rcedit",
    "rcedit-x64",
    "rcedit-x64.exe",
    "rcedit.exe",
)


@dataclass(frozen=True)
class PeIconStampResult:
    """Structured result for Windows PE icon validation and stamping."""

    status: str
    exe_path: str
    ico_path: str
    ico_frames: tuple[tuple[int, int], ...]
    pe_arch: str
    pe_format: str
    rcedit_bin: str | None
    command: tuple[str, ...]
    warning: str | None = None

    def to_dict(self) -> dict[str, Any]:
        """Serialize the stamp result into a JSON-friendly dictionary."""
        return {
            "status": self.status,
            "exe": self.exe_path,
            "ico": self.ico_path,
            "icoFrames": [f"{w}x{h}" for w, h in self.ico_frames],
            "peArch": self.pe_arch,
            "peFormat": self.pe_format,
            "rcedit": self.rcedit_bin,
            "command": list(self.command),
            "warning": self.warning,
        }


def resolve_icon_path(root: Path, godot_project_dir: str, icon_spec: str | Path) -> Path:
    """Resolve a ``res://``, repository-relative, or absolute ``.ico`` path."""
    if isinstance(icon_spec, Path):
        candidate = icon_spec.expanduser()
        return candidate.resolve() if candidate.is_absolute() else (root / candidate).resolve()
    cleaned = icon_spec.strip().replace("\\", "/")
    if not cleaned:
        raise ToolError("Windows PE icon path must not be empty.")
    if cleaned.startswith("res://"):
        sub = cleaned[len("res://") :].lstrip("/")
        gdir = godot_project_dir.strip().replace("\\", "/").strip("/")
        rel = f"{gdir}/{sub}" if (gdir and gdir != ".") else sub
        return (root / rel).resolve()
    candidate = Path(cleaned).expanduser()
    return candidate.resolve() if candidate.is_absolute() else (root / candidate).resolve()


def validate_windows_pe_executable(exe_path: Path) -> dict[str, Any]:
    """Validate that ``exe_path`` is a well-formed Windows PE (``MZ`` + ``PE\\0\\0``) binary."""
    resolved = exe_path.expanduser().resolve()
    if not resolved.is_file():
        raise ToolError(f"Windows PE executable not found: {resolved}")
    size = resolved.stat().st_size
    if size < 64:
        raise ToolError(f"File is too small to be a Windows PE executable ({size} bytes): {resolved}")

    with resolved.open("rb") as fh:
        dos_header = fh.read(64)
        if dos_header[:2] != b"MZ":
            raise ToolError(f"File is not a Windows PE executable (missing 'MZ' DOS signature): {resolved}")
        pe_offset = struct.unpack_from("<I", dos_header, 0x3C)[0]
        if pe_offset < 64 or pe_offset + 24 > size:
            raise ToolError(f"Invalid Windows PE header offset (e_lfanew={pe_offset}) in: {resolved}")
        fh.seek(pe_offset)
        pe_header = fh.read(26)

    if len(pe_header) < 24 or pe_header[:4] != b"PE\x00\x00":
        raise ToolError(f"File is not a valid Windows PE executable (missing 'PE\\0\\0' signature): {resolved}")

    machine = struct.unpack_from("<H", pe_header, 4)[0]
    opt_header_size = struct.unpack_from("<H", pe_header, 20)[0]
    pe_format = "unknown"
    if opt_header_size >= 2 and len(pe_header) >= 26:
        opt_magic = struct.unpack_from("<H", pe_header, 24)[0]
        if opt_magic == 0x20B:
            pe_format = "PE32+"
        elif opt_magic == 0x10B:
            pe_format = "PE32"
    return {
        "arch": _PE_MACHINE_NAMES.get(machine, f"0x{machine:04x}"),
        "machine": machine,
        "pe_format": pe_format,
        "size_bytes": size,
    }


def validate_windows_ico(
    ico_path: Path,
    *,
    required_sizes: Sequence[int] = DEFAULT_REQUIRED_ICO_SIZES,
) -> tuple[tuple[int, int], ...]:
    """Validate a Windows ``.ico`` container and optional required square frame sizes."""
    resolved = ico_path.expanduser().resolve()
    if not resolved.is_file():
        raise ToolError(f"Windows .ico file not found: {resolved}")
    frames = export_hygiene_gate.parse_ico_resolutions(resolved.read_bytes())
    if not frames:
        raise ToolError(f"Invalid or truncated Windows .ico binary: {resolved}")
    if required_sizes:
        found_square = {w for w, h in frames if w == h}
        missing = [int(s) for s in required_sizes if int(s) not in found_square]
        if missing:
            dims = ", ".join(f"{w}x{h}" for w, h in frames)
            raise ToolError(
                f"Windows .ico '{resolved}' is missing required square frame size(s) {missing} (found: {dims})."
            )
    return tuple(frames)


def _locate_executable(spec: str, fallback_names: Sequence[str] = ()) -> str | None:
    cleaned = spec.strip()
    if not cleaned:
        return None
    if "/" in cleaned or "\\" in cleaned:
        candidate = Path(cleaned).expanduser()
        return str(candidate.resolve()) if candidate.is_file() else None
    found = shutil.which(cleaned)
    if found:
        return found
    for alias in fallback_names:
        if alias == cleaned:
            continue
        alt = shutil.which(alias)
        if alt:
            return alt
    return None


def resolve_rcedit_command(
    rcedit_bin: str = "rcedit",
    *,
    wine_bin: str | None = None,
    platform_name: str | None = None,
) -> tuple[list[str] | None, str | None, str | None]:
    """Resolve the command prefix needed to invoke ``rcedit`` on the current platform."""
    effective_os = os.name if platform_name is None else platform_name
    fallbacks = _DEFAULT_RCEDIT_CANDIDATES if rcedit_bin.strip() == "rcedit" else ()
    resolved_rcedit = _locate_executable(rcedit_bin, fallback_names=fallbacks)
    if resolved_rcedit is None:
        return (
            None,
            None,
            (
                f"Windows PE icon stamping tool '{rcedit_bin}' was not found on PATH. "
                "Install rcedit (or pass --rcedit / configure [export].windows_pe_icon_rcedit), "
                "or set windows_pe_icon_on_missing = \"skip\" | \"warn\"."
            ),
        )

    if effective_os != "nt" and Path(resolved_rcedit).suffix.lower() == ".exe":
        wine_spec = (wine_bin or "wine").strip()
        resolved_wine = _locate_executable(wine_spec)
        if resolved_wine is None:
            return (
                None,
                resolved_rcedit,
                (
                    f"Resolved rcedit binary '{resolved_rcedit}' is a Windows .exe, which requires "
                    f"'{wine_spec}' on non-Windows hosts (not found on PATH). "
                    "Install wine or provide a native rcedit binary."
                ),
            )
        return [resolved_wine, resolved_rcedit], resolved_rcedit, None

    return [resolved_rcedit], resolved_rcedit, None


def stamp_windows_pe_icon(
    exe_path: Path,
    ico_path: Path,
    *,
    rcedit_bin: str = "rcedit",
    wine_bin: str | None = None,
    required_ico_sizes: Sequence[int] = DEFAULT_REQUIRED_ICO_SIZES,
    dry_run: bool = False,
    on_missing_rcedit: str = "warn",
    timeout: int = 60,
    runner: Callable[[list[str], int], tuple[int, str]] | None = None,
    extra_rcedit_args: Sequence[str] = (),
    platform_name: str | None = None,
) -> PeIconStampResult:
    """Validate a Windows PE ``.exe`` and ``.ico`` and stamp the icon via ``rcedit``.

    Supports ``--dry-run`` preview and configurable missing-tool behavior (``warn``, ``skip``, ``error``).
    """
    if on_missing_rcedit not in MISSING_TOOL_BEHAVIORS:
        raise ToolError(
            f"Unsupported on_missing_rcedit policy {on_missing_rcedit!r}; "
            f"expected one of: {', '.join(sorted(MISSING_TOOL_BEHAVIORS))}."
        )

    resolved_exe = exe_path.expanduser().resolve()
    resolved_ico = ico_path.expanduser().resolve()
    pe_info = validate_windows_pe_executable(resolved_exe)
    ico_frames = validate_windows_ico(resolved_ico, required_sizes=required_ico_sizes)

    cmd_prefix, resolved_tool, missing_reason = resolve_rcedit_command(
        rcedit_bin,
        wine_bin=wine_bin,
        platform_name=platform_name,
    )
    tail_args = [str(resolved_exe), "--set-icon", str(resolved_ico), *extra_rcedit_args]
    preview_prefix = cmd_prefix if cmd_prefix is not None else [rcedit_bin]
    full_cmd = [*preview_prefix, *tail_args]

    if dry_run:
        return PeIconStampResult(
            status="dry_run",
            exe_path=str(resolved_exe),
            ico_path=str(resolved_ico),
            ico_frames=ico_frames,
            pe_arch=str(pe_info["arch"]),
            pe_format=str(pe_info["pe_format"]),
            rcedit_bin=resolved_tool,
            command=tuple(full_cmd),
            warning=missing_reason,
        )

    if runner is None and cmd_prefix is None:
        assert missing_reason is not None
        if on_missing_rcedit == "error":
            raise ToolError(missing_reason)
        if on_missing_rcedit == "warn":
            print(f"WARNING: {missing_reason}", file=sys.stderr)
        return PeIconStampResult(
            status="skipped_missing_tool",
            exe_path=str(resolved_exe),
            ico_path=str(resolved_ico),
            ico_frames=ico_frames,
            pe_arch=str(pe_info["arch"]),
            pe_format=str(pe_info["pe_format"]),
            rcedit_bin=resolved_tool,
            command=tuple(full_cmd),
            warning=missing_reason,
        )

    if runner is not None:
        rc, output = runner(full_cmd, timeout)
    else:
        try:
            proc = subprocess.run(
                full_cmd,
                stdout=subprocess.PIPE,
                stderr=subprocess.STDOUT,
                text=True,
                encoding="utf-8",
                errors="replace",
                timeout=timeout,
                check=False,
            )
            rc, output = proc.returncode, proc.stdout or ""
        except (OSError, subprocess.SubprocessError) as exc:
            raise ToolError(f"Failed to execute rcedit ({full_cmd[0]}): {exc}") from exc

    if rc != 0:
        detail = f": {output.strip()}" if output.strip() else ""
        raise ToolError(f"rcedit exited with status {rc}{detail}")

    post_pe_info = validate_windows_pe_executable(resolved_exe)
    return PeIconStampResult(
        status="stamped",
        exe_path=str(resolved_exe),
        ico_path=str(resolved_ico),
        ico_frames=ico_frames,
        pe_arch=str(post_pe_info["arch"]),
        pe_format=str(post_pe_info["pe_format"]),
        rcedit_bin=resolved_tool or preview_prefix[-1],
        command=tuple(full_cmd),
        warning=None,
    )


def _parse_required_sizes(raw: str | None) -> tuple[int, ...]:
    if raw is None:
        return DEFAULT_REQUIRED_ICO_SIZES
    cleaned = raw.strip()
    if not cleaned:
        return ()
    out: list[int] = []
    for part in cleaned.split(","):
        token = part.strip()
        if not token:
            continue
        try:
            val = int(token)
        except ValueError as exc:
            raise ToolError(f"Invalid --required-sizes entry {token!r}; expected positive integers.") from exc
        if val <= 0:
            raise ToolError(f"Invalid --required-sizes entry {val}; must be > 0.")
        out.append(val)
    return tuple(out)


def cli_main(argv: list[str] | None = None) -> int:
    """Standalone CLI entrypoint for Windows PE icon validation and stamping."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--exe", type=Path, required=True, help="Target exported Windows PE executable (.exe).")
    parser.add_argument("--ico", type=Path, required=True, help="Source multi-frame Windows icon (.ico).")
    parser.add_argument("--rcedit", default="rcedit", help="rcedit binary name or path (default: rcedit).")
    parser.add_argument("--wine", default=None, help="Optional wine binary when invoking Windows rcedit.exe on POSIX.")
    parser.add_argument(
        "--on-missing",
        choices=("warn", "skip", "error"),
        default="warn",
        help="Behavior when rcedit (or wine) is absent (default: warn).",
    )
    parser.add_argument(
        "--required-sizes",
        default=None,
        help="Comma-separated required square .ico frame sizes (default: 16,32,48,256; pass '' to disable).",
    )
    parser.add_argument("--dry-run", action="store_true", help="Validate PE .exe and .ico without invoking rcedit.")
    parser.add_argument("--timeout", type=int, default=60, help="Subprocess timeout in seconds (default: 60).")
    parser.add_argument("--json", action="store_true", help="Emit structured JSON output.")
    args = parser.parse_args(argv)

    result = stamp_windows_pe_icon(
        args.exe,
        args.ico,
        rcedit_bin=args.rcedit,
        wine_bin=args.wine,
        required_ico_sizes=_parse_required_sizes(args.required_sizes),
        dry_run=args.dry_run,
        on_missing_rcedit=args.on_missing,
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
