# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Pinned development tools without global environment or package-manager changes."""
from __future__ import annotations

import errno
import hashlib
import json
import os
from pathlib import Path
import platform
import shutil
import stat
import subprocess
import tempfile
import urllib.request
import zipfile

CACHE_NAMESPACE = "gframework"
SDK_VERSION = "10.0.403"
GODOT_VERSION = "4.8"
SUPPORTED_GODOT_VERSIONS: tuple[str, ...] = (GODOT_VERSION,)
EXPORT_TEMPLATES_VERSION = f"{GODOT_VERSION}.stable.mono"
RELEASE_ROOT = "https://github.com/godotengine/godot-builds/releases/download/4.8-stable"
# Values are from SHA512-SUMS.txt in this exact official release.
ARCHIVES = {
    ("Linux", "x64"): ("Godot_v4.8-stable_mono_linux_x86_64.zip", "1f1c74707951bb597000bdeaabf5b2ce3df30db558abb5c6a8acd626893bd2cce17b53bca544e1f5ef7431e24670195220e77c236cf4c6eb84e07b0dd337ca6c"),
    ("Windows", "x64"): ("Godot_v4.8-stable_mono_win64.zip", "949d5e8cb5c6e59d6c62ba925e41eb944500a11f5bf3f1959bfc6adf7b416b61229814de9a9ab6f834f40db6324c7a7dd76c16bdd631a7829d1e128c234fca79"),
    ("Darwin", "arm64"): ("Godot_v4.8-stable_mono_macos.arm64.zip", "bc0f45b37ae5ba971d2d679f6094801ed7dce044e8fe83d09079fc2d4ab5b0263a22b642e5a55c57ba5922b18028d0e52f60c13b9355bbcd8de11cf65961ef11"),
    ("Darwin", "x64"): ("Godot_v4.8-stable_mono_macos.x86_64.zip", "8ccd66d914261b497b1c8d763cac8e622ff9acf8731c470d6160e2c56c8b960449df8b710374200084f2cfd4424c1f63d87183e7919709c2a4df825a7e48c496"),
}
EXPORT_TEMPLATES_ARCHIVE = (
    "Godot_v4.8-stable_mono_export_templates.tpz",
    "50110c0834c8a5bd183aba85842d6836798084f22f25874d8289f2a4605e2192b732aba35d9298deb46314765f36f8461526fa655f0660fc58495535b130992c",
)
TEMPLATE_PROFILES: dict[str, tuple[str, ...] | None] = {
    "windows": ("version.txt", "windows_release_x86_64.exe"),
    "desktop": ("version.txt", "windows_release_x86_64.exe", "windows_debug_x86_64.exe",
                "linux_release.x86_64", "linux_debug.x86_64"),
    "all": None,
}


class ToolError(RuntimeError):
    """An actionable prerequisite or tool execution failure."""


def tool_cache() -> Path:
    """Return a user-local cache shared by checkouts without tracking machine paths."""
    base = Path(os.environ.get("XDG_CACHE_HOME", Path.home() / ".cache"))
    return base / CACHE_NAMESPACE / "tools" / f"godot-{GODOT_VERSION}"


def shared_tool_cache() -> Path:
    """Return a product-neutral user-local cache shared across Godot .NET projects."""
    base = Path(os.environ.get("XDG_CACHE_HOME", Path.home() / ".cache"))
    return base / "godot-dotnet" / f"godot-{GODOT_VERSION}"


def is_wsl() -> bool:
    """Return True when running inside Windows Subsystem for Linux."""
    if os.name == "nt":
        return False
    if os.environ.get("WSL_DISTRO_NAME") or os.environ.get("WSL_INTEROP"):
        return True
    return "microsoft" in platform.release().lower()


def dotnet_environment(root: Path) -> tuple[str, dict[str, str]]:
    """Select the pinned SDK and return process-local environment overrides."""
    exe = "dotnet.exe" if os.name == "nt" else "dotnet"
    explicit = os.environ.get("DOTNET_ROOT")
    candidates = [Path(explicit) / exe] if explicit else []
    if not explicit:
        candidates += [Path.home() / ".dotnet" / exe]
        on_path = shutil.which(exe)
        if on_path:
            candidates.append(Path(on_path))
    for candidate in candidates:
        if not candidate.is_file():
            continue
        environment = dict(os.environ, DOTNET_ROOT=str(candidate.resolve().parent),
                           DOTNET_NOLOGO="1", DOTNET_CLI_TELEMETRY_OPTOUT="1")
        if is_wsl():
            # Avoid hanging on blackholed WSL IPv6 routes during NuGet restore unless overridden.
            environment.setdefault("DOTNET_SYSTEM_NET_DISABLEIPV6", "1")
        environment["PATH"] = str(candidate.parent) + os.pathsep + environment.get("PATH", "")
        result = subprocess.run([str(candidate), "--version"], cwd=root, env=environment,
                                capture_output=True, text=True, timeout=20, check=False)
        if result.returncode == 0 and result.stdout.strip().splitlines()[-1:] == [SDK_VERSION]:
            return str(candidate), environment
    raise ToolError(f".NET SDK {SDK_VERSION} is required. Check global.json in the project and the SDK selected by DOTNET_ROOT.")


def godot_version(binary: Path) -> str:
    """Verify both version and .NET capability before adopting an executable."""
    result = subprocess.run([str(binary), "--version"], capture_output=True, text=True,
                            timeout=20, check=False)
    value = result.stdout.strip()
    if result.returncode or not value.startswith(GODOT_VERSION + ".stable.mono"):
        raise ToolError(f"Expected Godot .NET {GODOT_VERSION}; got {value or result.stderr.strip()} from {binary}")
    return value


def cache_binary(directory: Path) -> Path | None:
    """Find only the expected executable inside this product's tool directory."""
    patterns = {"Linux": "Godot_v4.8-stable_mono_linux.x86_64",
                "Windows": "Godot_v4.8-stable_mono_win64_console.exe", "Darwin": "Godot"}
    if not directory.is_dir():
        return None
    for item in directory.rglob(patterns.get(platform.system(), "unsupported-platform")):
        if item.is_file() and (platform.system() != "Darwin" or "Contents/MacOS" in item.as_posix()):
            return item
    return None


def godot_binary() -> Path:
    """Honor explicit configuration, then PATH and the pinned per-user cache."""
    explicit = os.environ.get("GODOT_BIN")
    if explicit:
        candidate = Path(explicit).expanduser().resolve()
        if not candidate.is_file():
            raise ToolError("GODOT_BIN does not name an existing executable.")
        godot_version(candidate)
        return candidate
    for name in ("godot", "godot4", "godot-mono"):
        found = shutil.which(name)
        if found:
            try:
                godot_version(Path(found))
                return Path(found)
            except ToolError:
                continue
    for cache_dir in (tool_cache(), shared_tool_cache()):
        cached = cache_binary(cache_dir)
        if cached:
            godot_version(cached)
            return cached
    raise ToolError(f"Godot .NET {GODOT_VERSION} was not found. Set GODOT_BIN or run: python3 scripts/dev.py bootstrap-tools")


def extract_checked(archive: Path, destination: Path) -> None:
    """Reject path escapes and symlinks before extracting an official archive."""
    with zipfile.ZipFile(archive) as source:
        for member in source.infolist():
            target = (destination / member.filename).resolve()
            mode = member.external_attr >> 16
            if not target.is_relative_to(destination.resolve()) or stat.S_ISLNK(mode):
                raise ToolError("Tool archive contains an unsafe member.")
        source.extractall(destination)
        if os.name != "nt":
            for member in source.infolist():
                mode = member.external_attr >> 16
                if stat.S_ISREG(mode) and mode & stat.S_IXUSR:
                    (destination / member.filename).chmod(0o755)


def download(url: str, target: Path, timeout: int = 180) -> None:
    """Download a versioned public asset to an owned temporary file."""
    # Curl's bounded IPv4 transport avoids long IPv6 route waits on some WSL hosts.
    curl = shutil.which("curl")
    if curl:
        result = subprocess.run([curl, "-4", "--fail", "--location", "--retry", "2", "--connect-timeout", "15",
                                 "--max-time", str(timeout), "--output", str(target), url],
                                timeout=timeout + 30, check=False)
        if result.returncode:
            raise ToolError(f"Download failed ({result.returncode}): {url}")
    else:
        request = urllib.request.Request(url, headers={"User-Agent": "GFramework-tool-bootstrap"})
        with urllib.request.urlopen(request, timeout=timeout) as response, target.open("wb") as output:
            shutil.copyfileobj(response, output)


def archive_for_platform(system: str | None = None, machine: str | None = None) -> tuple[str, str]:
    """Select the official Godot archive and SHA512 for the current OS and CPU architecture."""
    resolved_system = system or platform.system()
    raw_machine = (machine or platform.machine()).lower()
    arch = "arm64" if raw_machine in ("arm64", "aarch64") else ("x64" if raw_machine in ("x86_64", "amd64") else raw_machine)
    selected = ARCHIVES.get((resolved_system, arch))
    if selected is None:
        raise ToolError("Automatic Godot bootstrap supports x64 Linux/Windows and arm64/x64 macOS. Set GODOT_BIN on this platform.")
    return selected


def bootstrap() -> Path:
    """Install the pinned .NET editor in a verified user-local cache."""
    try:
        return godot_binary()
    except ToolError:
        if os.environ.get("GODOT_BIN"):
            raise
    filename, expected = archive_for_platform()
    destination = tool_cache()
    destination.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="godot-download-", dir=destination.parent) as temporary:
        work = Path(temporary)
        archive = work / filename
        download(f"{RELEASE_ROOT}/{filename}", archive)
        with archive.open("rb") as downloaded:
            actual = hashlib.file_digest(downloaded, "sha512").hexdigest()
        if actual != expected:
            raise ToolError("Godot archive SHA512 mismatch; the download will not be installed.")
        unpacked = work / "unpacked"
        unpacked.mkdir()
        extract_checked(archive, unpacked)
        candidate = cache_binary(unpacked)
        if candidate is None:
            raise ToolError("Verified archive has no expected .NET Godot executable.")
        if os.name != "nt":
            candidate.chmod(0o755)
        godot_version(candidate)
        if destination.exists():
            raise ToolError("An incomplete tool directory exists; inspect it before replacing local work.")
        unpacked.rename(destination)
    installed = cache_binary(destination)
    assert installed is not None
    return installed


def export_templates_dir(binary: Path | None = None) -> Path:
    """Return Godot's user-local export templates directory for the pinned .NET version."""
    system = platform.system()
    if binary is None and os.environ.get("GODOT_BIN"):
        binary = Path(os.environ["GODOT_BIN"]).expanduser()
    if binary is not None:
        directory = binary.resolve().parent
        if system == "Darwin" and directory.name == "MacOS" and directory.parent.name == "Contents":
            directory = directory.parent
        if any((directory / marker).is_file() for marker in ("._sc_", "_sc_")):
            return directory / "editor_data" / "export_templates" / EXPORT_TEMPLATES_VERSION
    if system == "Windows":
        base = Path(os.environ.get("APPDATA", Path.home() / "AppData" / "Roaming"))
        return base / "Godot" / "export_templates" / EXPORT_TEMPLATES_VERSION
    if system == "Darwin":
        return Path.home() / "Library" / "Application Support" / "Godot" / "export_templates" / EXPORT_TEMPLATES_VERSION
    base = Path(os.environ.get("XDG_DATA_HOME", Path.home() / ".local" / "share"))
    return base / "godot" / "export_templates" / EXPORT_TEMPLATES_VERSION


PRESET_REQUIRED_TEMPLATES: dict[str, tuple[str, ...]] = {
    "Windows Desktop": ("version.txt", "windows_release_x86_64.exe"),
    "Linux": ("version.txt", "linux_release.x86_64"),
}


def require_export_templates(preset_name: str, *, binary: Path | None = None) -> Path:
    """Verify required Godot .NET export templates exist before invoking headless export."""
    required = PRESET_REQUIRED_TEMPLATES.get(preset_name)
    if required is None:
        raise ToolError(f"Unsupported export preset for template preflight: {preset_name!r}.")
    destination = export_templates_dir(binary) if binary is not None else export_templates_dir()
    if not _templates_ready(destination, required):
        platform_arg = "windows" if preset_name == "Windows Desktop" else "desktop"
        raise ToolError(
            f"Godot .NET {EXPORT_TEMPLATES_VERSION} export templates for {preset_name!r} were not found in "
            f"{destination}. Run: python3 scripts/dev.py bootstrap-templates --platform {platform_arg}"
        )
    return destination


def _templates_ready(directory: Path, required: tuple[str, ...] | None) -> bool:
    version_file = directory / "version.txt"
    if not version_file.is_file():
        return False
    if not version_file.read_text(encoding="utf-8", errors="replace").strip().startswith(EXPORT_TEMPLATES_VERSION):
        return False
    if required is None:
        # A partial profile shares version.txt with the complete distribution.
        try:
            manifest = json.loads((directory / ".gframework-all.json").read_text(encoding="utf-8"))
            files = manifest["files"]
            return (manifest["sha512"] == EXPORT_TEMPLATES_ARCHIVE[1] and isinstance(files, dict)
                    and len(files) > 1 and "version.txt" in files
                    and all((directory / name).resolve().is_relative_to(directory.resolve())
                            and (directory / name).is_file() and (directory / name).stat().st_size == size
                            for name, size in files.items()))
        except (OSError, ValueError, TypeError, KeyError):
            return False
    return all((directory / name).is_file() and (directory / name).stat().st_size > 0 for name in required)


def extract_templates_checked(archive: Path, destination: Path, selected: tuple[str, ...] | None) -> list[str]:
    """Safely extract selected Godot export templates from an official .tpz archive."""
    selected_set = set(selected) if selected is not None else None
    extracted: list[str] = []
    dest_root = destination.resolve()
    with zipfile.ZipFile(archive) as source:
        entries: list[tuple[zipfile.ZipInfo, Path, str]] = []
        for member in source.infolist():
            mode = member.external_attr >> 16
            if stat.S_ISLNK(mode):
                raise ToolError("Export templates archive contains an unsafe symlink.")
            raw_name = member.filename.replace("\\", "/")
            if raw_name.endswith("/"):
                continue
            parts = [part for part in raw_name.split("/") if part]
            if not parts or any(part in (".", "..") for part in parts):
                raise ToolError("Export templates archive contains an unsafe path.")
            if parts[0] == "templates":
                parts = parts[1:]
            if not parts:
                continue
            rel = "/".join(parts)
            if selected_set is not None and rel not in selected_set:
                continue
            target = (dest_root / rel).resolve()
            if not target.is_relative_to(dest_root):
                raise ToolError("Export templates archive escapes destination directory.")
            entries.append((member, target, rel))
        if selected_set is not None:
            found = {rel for _, _, rel in entries}
            missing = sorted(selected_set - found)
            if missing:
                raise ToolError("Export templates archive is missing expected file(s): " + ", ".join(missing))
        for member, target, rel in entries:
            target.parent.mkdir(parents=True, exist_ok=True)
            with source.open(member) as reader, target.open("wb") as writer:
                shutil.copyfileobj(reader, writer)
            if os.name != "nt":
                mode = member.external_attr >> 16
                if (stat.S_ISREG(mode) and mode & stat.S_IXUSR) or rel.startswith("linux_"):
                    target.chmod(0o755)
            extracted.append(rel)
    return sorted(extracted)


def _publish_template(source: Path, destination: Path) -> None:
    """Keep the fast rename on one volume and isolate each cross-volume copy."""
    try:
        source.replace(destination)
    except OSError as error:
        if error.errno != errno.EXDEV:
            raise
        # A nested template directory may itself be a mount point. Stage on
        # that mount and never expose a partial copy or a shared .tmp path.
        with tempfile.TemporaryDirectory(prefix=".publish-", dir=destination.parent) as temporary:
            local = Path(temporary) / "payload"
            shutil.copy2(source, local)
            local.replace(destination)


def bootstrap_templates(platform_profile: str = "windows", timeout: int = 600, *, binary: Path | None = None) -> Path:
    """Install pinned Godot .NET export templates into Godot's user data directory."""
    if platform_profile not in TEMPLATE_PROFILES:
        raise ToolError(f"Unsupported template profile: {platform_profile}. Choose from: {', '.join(TEMPLATE_PROFILES)}.")
    required = TEMPLATE_PROFILES[platform_profile]
    destination = export_templates_dir(binary) if binary is not None else export_templates_dir()
    if _templates_ready(destination, required):
        return destination
    destination.mkdir(parents=True, exist_ok=True)
    filename, expected = EXPORT_TEMPLATES_ARCHIVE
    with tempfile.TemporaryDirectory(prefix=".godot-templates-", dir=destination) as temporary:
        work = Path(temporary)
        archive = work / filename
        download(f"{RELEASE_ROOT}/{filename}", archive, timeout=timeout)
        with archive.open("rb") as downloaded:
            actual = hashlib.file_digest(downloaded, "sha512").hexdigest()
        if actual != expected:
            raise ToolError("Godot export templates SHA512 mismatch; the download will not be installed.")
        staged = work / "unpacked"
        staged.mkdir()
        extracted = extract_templates_checked(archive, staged, required)
        target_root = destination.resolve()
        files = {rel: (staged / rel).stat().st_size for rel in extracted}
        for rel in extracted:
            dst = destination / rel
            if not dst.parent.resolve().is_relative_to(target_root):
                raise ToolError("Template directory escapes the selected installation.")
            dst.parent.mkdir(parents=True, exist_ok=True)
            _publish_template(staged / rel, dst)
        if required is None:
            marker = work / "all.json"
            marker.write_text(json.dumps({"sha512": expected, "files": files}), encoding="utf-8")
            _publish_template(marker, destination / ".gframework-all.json")
    if not _templates_ready(destination, required):
        raise ToolError("Installed export templates did not satisfy the expected version or file list.")
    return destination
