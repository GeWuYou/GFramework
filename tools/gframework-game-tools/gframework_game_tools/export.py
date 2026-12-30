# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Export preset version stamping, Release export orchestration, and exported artifact opening smoke."""
from __future__ import annotations

from contextlib import contextmanager
import os
from pathlib import Path
import re
import shutil
import sys
import tempfile
from typing import Callable

from .runtime import state_lock
from .toolchain import ToolError, require_export_templates

EXPORT_PROFILES = {"Windows Desktop": ("win-x64", "windows"), "Linux": ("linux-x64", "linuxbsd")}
RUNTIME_TO_TEMPLATE_PRESET = {rid: preset for preset, (rid, _) in EXPORT_PROFILES.items()}
PE_VERSION_RE = re.compile(r"^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$")
EXPORT_DUMMY_TEXTURE_LEAK = re.compile(
    r"^ERROR: \d+ RID allocations of type 'PN13RendererDummy14TextureStorage12DummyTextureE' were leaked at exit\.$"
)


def validate_pe_version(value: str) -> str:
    match = PE_VERSION_RE.fullmatch(value.strip())
    if not match or any(int(part) > 65535 for part in match.groups()):
        raise ToolError("PE version must be four numeric components A.B.C.D with each part in 0..65535.")
    return value.strip()


def _stamp_export_preset_version(text: str, preset_name: str, pe_version: str) -> str:
    lines = text.splitlines(keepends=True)
    header_re = re.compile(r"^\[preset\.(\d+)\]\s*$")
    options_re = re.compile(r"^\[preset\.(\d+)\.options\]\s*$")
    preset_id: str | None = None
    current_preset: str | None = None
    for line in lines:
        header = header_re.match(line)
        if header:
            current_preset = header.group(1)
            continue
        if line.startswith("["):
            current_preset = None
            continue
        if current_preset is not None and line.strip() == f'name="{preset_name}"':
            preset_id = current_preset
            break
    if preset_id is None:
        raise ToolError(f"Export preset {preset_name!r} was not found in game/export_presets.cfg.")

    target_section = f"[preset.{preset_id}.options]"
    start_idx: int | None = None
    end_idx = len(lines)
    for idx, line in enumerate(lines):
        if options_re.match(line) and line.strip() == target_section:
            start_idx = idx
            continue
        if start_idx is not None and idx > start_idx and line.startswith("["):
            end_idx = idx
            break
    if start_idx is None:
        raise ToolError(f"Options section {target_section} was not found in game/export_presets.cfg.")

    newline = "\r\n" if "\r\n" in text else "\n"
    updates = {
        "application/file_version": f'application/file_version="{pe_version}"{newline}',
        "application/product_version": f'application/product_version="{pe_version}"{newline}',
    }
    found: set[str] = set()
    section_lines = list(lines[start_idx + 1:end_idx])
    for idx, line in enumerate(section_lines):
        for key, replacement in updates.items():
            if line.startswith(key + "="):
                section_lines[idx] = replacement
                found.add(key)
    missing_lines = [updates[key] for key in updates if key not in found]
    if missing_lines:
        insert_at = len(section_lines)
        while insert_at > 0 and not section_lines[insert_at - 1].strip():
            insert_at -= 1
        if insert_at and not section_lines[insert_at - 1].endswith(("\n", "\r")):
            section_lines[insert_at - 1] += newline
        section_lines[insert_at:insert_at] = missing_lines
    return "".join(lines[:start_idx + 1] + section_lines + lines[end_idx:])


@contextmanager
def temporary_export_preset_version(presets_path: Path, preset_name: str, pe_version: str | None,
                                    *, timeout: float = 600):
    # This lock is distinct from the launch lock, including for unversioned readers.
    with state_lock(presets_path.resolve().parent / ".godot" / "export-preset", timeout=timeout):
        with _stamped_preset(presets_path, preset_name, pe_version):
            yield


def _atomic_write_bytes(target: Path, data: bytes) -> None:
    tmp_path: Path | None = None
    try:
        with tempfile.NamedTemporaryFile(
            dir=target.parent,
            prefix=f".{target.name}.",
            suffix=".tmp",
            delete=False,
        ) as fh:
            tmp_path = Path(fh.name)
            fh.write(data)
            fh.flush()
            os.fsync(fh.fileno())
        os.replace(tmp_path, target)
        tmp_path = None
    finally:
        if tmp_path is not None:
            try:
                tmp_path.unlink(missing_ok=True)
            except OSError:
                pass


@contextmanager
def _stamped_preset(presets_path: Path, preset_name: str, pe_version: str | None):
    if pe_version is None:
        yield
        return
    validated = validate_pe_version(pe_version)
    # Resolve symlinks once so atomic replacement updates the real target file without breaking symlinks.
    target_path = presets_path.resolve()
    original_stat = target_path.stat()
    original = target_path.read_bytes()
    updated = _stamp_export_preset_version(original.decode("utf-8"), preset_name, validated).encode("utf-8")
    if updated == original:
        yield
        return
    try:
        _atomic_write_bytes(target_path, updated)
        yield
    finally:
        _atomic_write_bytes(target_path, original)
        try:
            os.chmod(target_path, original_stat.st_mode & 0o7777)
        except OSError:
            pass
        try:
            os.utime(target_path, ns=(original_stat.st_atime_ns, original_stat.st_mtime_ns))
        except OSError:
            pass


def run_export_smoke_impl(
    root: Path,
    artifact: Path,
    timeout: int,
    *,
    execute_fn: Callable[..., str],
    error_line_re: re.Pattern[str],
    marker: str,
    extra_args: tuple[str, ...] = (),
) -> None:
    if not marker or not marker.strip():
        raise ToolError(
            "Export opening smoke requires a non-empty marker "
            "(configure [project].export_smoke_marker or [project].smoke_marker)."
        )
    artifact = artifact.expanduser().resolve()
    pack = artifact.with_suffix(".pck")
    if not artifact.is_file() or not pack.is_file():
        raise ToolError("Select an exported game executable with its adjacent .pck file.")
    if (os.name == "nt" and artifact.suffix.lower() != ".exe" or
            sys.platform.startswith("linux") and artifact.suffix != ".x86_64" or
            os.name != "nt" and not sys.platform.startswith("linux")):
        raise ToolError("Run this Windows Desktop or Linux artifact on its corresponding native host.")
    with tempfile.TemporaryDirectory(prefix="game-export-smoke-") as scratch:
        # Isolate Godot's user directory as well as the game's own smoke-mode save paths.
        environment = dict(os.environ, APPDATA=scratch, XDG_DATA_HOME=scratch)
        log = Path(scratch) / "opening.log"
        label = "godot-export-opening-" + ("windows" if os.name == "nt" else "linux")
        log_path = root / "artifacts" / "logs" / f"{label}.log"
        output = ""
        try:
            output = execute_fn(
                [str(artifact), "--headless", *extra_args, "--audio-driver", "Dummy", "--log-file", str(log), "--", "--export-opening-smoke"],
                environment,
                label,
                timeout,
            )
        finally:
            # Windows GUI-subsystem exports need not forward Godot stdout to Python.
            if log.is_file():
                log_path.parent.mkdir(parents=True, exist_ok=True)
                output += "\n" + log.read_text(encoding="utf-8", errors="replace")
                log_path.write_text(output, encoding="utf-8")
        if error_line_re.search(output) or marker not in output.splitlines():
            raise ToolError(f"The Release artifact did not pass opening smoke. See {log_path}")
        print(f"Release opening smoke passed. See {log_path}")


def find_forbidden_export_artifacts(
    root_dir: Path,
    *,
    forbidden_suffixes: tuple[str, ...] = (".pdb", ".xml"),
    forbidden_filenames: tuple[str, ...] = ("steam_appid.txt", "art_manifest.json"),
    forbidden_rel_suffixes: tuple[str, ...] = ("assets/source.md",),
    recursive: bool = True,
) -> list[str]:
    """Return sorted relative POSIX paths of files forbidden in exported release outputs."""
    if not root_dir.is_dir():
        return []
    candidates = root_dir.rglob("*") if recursive else root_dir.iterdir()
    found: list[str] = []
    suffixes = tuple(s.lower() for s in forbidden_suffixes)
    filenames = {name.lower() for name in forbidden_filenames}
    rel_suffixes = tuple(s.lower() for s in forbidden_rel_suffixes)
    for item in candidates:
        if not item.is_file():
            continue
        rel = item.relative_to(root_dir).as_posix()
        lowered = rel.lower()
        name = Path(lowered).name
        if (
            any(name.endswith(suffix) for suffix in suffixes)
            or name in filenames
            or any(lowered == suffix or lowered.endswith("/" + suffix) for suffix in rel_suffixes)
        ):
            found.append(rel)
    return sorted(found)


def verify_clean_export_output(
    destination: Path,
    *,
    forbidden_suffixes: tuple[str, ...] = (".pdb", ".xml"),
    forbidden_filenames: tuple[str, ...] = ("steam_appid.txt", "art_manifest.json"),
    forbidden_rel_suffixes: tuple[str, ...] = ("assets/source.md",),
) -> None:
    """Reject exported outputs that leak debug symbols, XML docs, or internal manifests."""
    output_dir = destination.expanduser().resolve().parent
    leaks = find_forbidden_export_artifacts(
        output_dir,
        forbidden_suffixes=forbidden_suffixes,
        forbidden_filenames=forbidden_filenames,
        forbidden_rel_suffixes=forbidden_rel_suffixes,
        recursive=False,
    )
    for child in sorted(output_dir.iterdir()):
        if child.is_dir() and child.name.startswith("data_"):
            for rel in find_forbidden_export_artifacts(
                child,
                forbidden_suffixes=forbidden_suffixes,
                forbidden_filenames=forbidden_filenames,
                forbidden_rel_suffixes=forbidden_rel_suffixes,
                recursive=True,
            ):
                leaks.append(f"{child.name}/{rel}")
    if leaks:
        raise ToolError(f"Exported output contains forbidden release artifacts: {', '.join(sorted(leaks))}")


def verify_export_layout(artifact: Path, *, required_siblings: tuple[str, ...] = ()) -> None:
    """Verify an exported executable, its adjacent .pck bundle, and any required sibling files exist and are non-empty."""
    resolved = artifact.expanduser().resolve()
    if not resolved.is_file() or resolved.stat().st_size == 0:
        raise ToolError(f"Exported executable is missing or empty: {resolved}")
    pack = resolved.with_suffix(".pck")
    if not pack.is_file() or pack.stat().st_size == 0:
        raise ToolError(f"Adjacent .pck bundle is missing or empty: {pack}")
    parent = resolved.parent
    for rel in required_siblings:
        candidate = (parent / rel).resolve()
        if not candidate.is_relative_to(parent):
            raise ToolError(f"Required sibling path escapes export directory: {rel!r}")
        if not candidate.is_file():
            raise ToolError(f"Required exported sibling is missing or not a file: {rel}")
        if candidate.stat().st_size == 0:
            raise ToolError(f"Required exported sibling is empty: {rel}")


def run_export_command(
    game_dir: Path,
    args,
    dotnet: str,
    environment: dict[str, str],
    timeout: int,
    *,
    native_preflight_fn: Callable[..., Path],
    native_args_fn: Callable[..., list[str]],
    restore_profile_fn: Callable[..., None],
    execute_fn: Callable[..., str],
    extra_env: dict[str, str] | None = None,
    extra_export_args: tuple[str, ...] = (),
    skip_import: bool = False,
    runtime_id: str | None = None,
) -> None:
    if not (game_dir / "export_presets.cfg").is_file():
        raise ToolError("game/export_presets.cfg is missing; add an explicit export preset first.")
    if runtime_id is not None:
        template_preset = RUNTIME_TO_TEMPLATE_PRESET.get(runtime_id)
        if template_preset is None:
            raise ToolError(f"Unsupported export runtime {runtime_id!r}; expected one of: {', '.join(sorted(RUNTIME_TO_TEMPLATE_PRESET))}.")
        resolved_rid = runtime_id
    else:
        if args.preset not in EXPORT_PROFILES:
            raise ToolError("Select the configured Windows Desktop or Linux export preset.")
        template_preset = args.preset
        resolved_rid, _ = EXPORT_PROFILES[args.preset]
    binary = native_preflight_fn(environment, dotnet, timeout, rebuild=True)
    require_export_templates(template_preset, binary=binary)
    if not skip_import:
        execute_fn([*native_args_fn(binary, True), "--editor", "--import"], environment,
                   "godot-import", timeout, native=True, mode="import")
    # Cached binary scenes can preserve properties dropped by an older Debug assembly.
    converted_scenes = game_dir / ".godot" / "exported"
    if converted_scenes.exists():
        if not converted_scenes.resolve().is_relative_to(game_dir.resolve()):
            raise ToolError("The generated export cache must be inside this checkout's game directory.")
        shutil.rmtree(converted_scenes)
    restore_profile_fn(dotnet, environment, "ExportRelease", resolved_rid, False, timeout)
    # Godot's internal publish restores again; both environment and root
    # properties keep that restore locked to this configuration/RID graph.
    export_environment = dict(environment, RestoreLockedMode="true")
    if extra_env:
        export_environment.update(extra_env)
    if args.version_prefix:
        export_environment["GameVersionPrefix"] = args.version_prefix
    if args.version_suffix:
        export_environment["GameVersionSuffix"] = args.version_suffix
    if args.pe_version:
        validated_pe = validate_pe_version(args.pe_version)
        export_environment["GameFileVersion"] = validated_pe
    else:
        validated_pe = None
    if args.informational_version:
        export_environment["GameInformationalVersion"] = args.informational_version
    if args.release_build:
        export_environment["GameReleaseBuild"] = "true"
    destination = args.output.expanduser().resolve()
    destination.parent.mkdir(parents=True, exist_ok=True)
    preset_pe = validated_pe if template_preset == "Windows Desktop" else None
    with temporary_export_preset_version(game_dir / "export_presets.cfg", args.preset, preset_pe, timeout=timeout or 600):
        execute_fn([*native_args_fn(binary, True), *extra_export_args, "--export-release", args.preset, str(destination)],
                   export_environment, "godot-export", timeout, native=True,
                   ignore_error_patterns=(EXPORT_DUMMY_TEXTURE_LEAK,))
    if not destination.is_file():
        raise ToolError("Godot reported success but the requested export file is missing.")
