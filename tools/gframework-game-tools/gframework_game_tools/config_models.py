# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Typed immutable dataclass models for declarative ``game_tools.toml`` configuration."""
from __future__ import annotations

from collections.abc import Mapping
from dataclasses import dataclass, field
from pathlib import Path

from .export import EXPORT_PROFILES
from .quality import DEFAULT_LIMITS, EXCLUDED_PREFIXES
from .ui_chrome_gate import NineSliceAssetSpec
from . import toolchain


class ConfigError(ValueError):
    """Raised when ``game_tools.toml`` is missing, unreadable, or fails schema validation."""


@dataclass(frozen=True)
class ProjectConfig:
    """Core repository topology and toolchain identifiers for a Godot/.NET game project."""

    name: str
    cache_namespace: str
    solution: str
    game_csproj: str
    core_csproj: str
    tests_csproj: tuple[str, ...] = ("tests/*/*.csproj",)
    extra_csprojs: tuple[str, ...] = ()
    godot_project_dir: str = "game"
    smoke_marker: str = ""
    export_smoke_marker: str = ""
    godot_version: str = toolchain.GODOT_VERSION
    dotnet_sdk: str = ""


@dataclass(frozen=True)
class PathsConfig:
    """Standard repository-relative directories and files consumed by quality gates."""

    artifacts_dir: str = "artifacts"
    logs_dir: str = "artifacts/logs"
    locale_dir: str = "game/localization"
    localization_manifest: str = "scripts/localization/domains.json"
    localization_manifest_explicit: bool = False
    ui_theme_path: str = ""
    ui_scenes: tuple[str, ...] = ("game",)
    ui_chrome_dir: str = ""
    audio_dir: str = "game/assets/audio"
    python_tests_dir: str = "scripts/tests"


@dataclass(frozen=True)
class FileSizeGateConfig:
    """Settings for the non-C# file-size ceiling and monotonic ratchet gate."""

    enabled: bool = True
    baseline: str | None = None
    no_baseline: bool = True
    limits: Mapping[str, int] = field(default_factory=lambda: dict(DEFAULT_LIMITS))
    limit_overrides: Mapping[str, int] = field(default_factory=dict)
    excluded_prefixes: tuple[str, ...] = EXCLUDED_PREFIXES
    allowlist: tuple[str, ...] = ()


@dataclass(frozen=True)
class LocalizationGateConfig:
    """Settings for multi-domain PO catalog validation and static C#/JSON reference checks."""

    enabled: bool = True
    manifest: str | None = None
    ref_check: bool = True
    ref_config: str | None = None
    call_heads: tuple[str, ...] = ()
    check_unused_keys: bool = False


@dataclass(frozen=True)
class L10nHygieneGateConfig:
    """Settings for static C# UI literal and PO whitespace hygiene checks."""

    enabled: bool = False
    source_dirs: tuple[str, ...] = ()
    manifest: str | None = None
    han_only: bool = False
    allow_key_prefixes: tuple[str, ...] = ()


@dataclass(frozen=True)
class UiThemeConfig:
    """Settings for Godot ``.tscn``/``.tres`` UI theme discipline checks."""

    enabled: bool = False
    scene_dirs: tuple[str, ...] = ()
    theme_files: tuple[str, ...] = ()
    max_inline_overrides: int = 0
    min_font_size: int = 12
    allowlist: tuple[str, ...] = ()
    disabled_rules: tuple[str, ...] = ()


@dataclass(frozen=True)
class UiChromeConfig:
    """Settings for UI 9-slice chrome safety checks and optional procedural baking."""

    enabled: bool = False
    resource_dirs: tuple[str, ...] = ()
    config_path: str | None = None
    required_assets: tuple[str, ...] = ()
    alpha_bleed_threshold: int = 0
    spec_path: str | None = None
    out_dir: str | None = None
    manifest_path: str | None = None
    nine_slice_assets: tuple[NineSliceAssetSpec, ...] = ()
    alpha_bleed_threshold_explicit: bool = False


@dataclass(frozen=True)
class UiLayoutConfig:
    """Settings for static Godot UI layout safety guards."""

    enabled: bool = False
    scene_dirs: tuple[str, ...] = ()
    source_dirs: tuple[str, ...] = ()
    max_min_width: float = 1280.0
    max_min_height: float = 720.0
    max_unwrapped_chars: int = 48


@dataclass(frozen=True)
class AudioConfig:
    """Settings for pure-stdlib WAV/compressed audio quality and manifest checks."""

    enabled: bool = False
    audio_dirs: tuple[str, ...] = ()
    manifest_path: str | None = None
    flag_orphans: bool = False
    max_file_size_bytes: int | None = None


@dataclass(frozen=True)
class ExtraGateConfig:
    """Project-defined custom command gate executed as part of ``gft check``."""

    name: str
    command: tuple[str, ...]
    release_only: bool = False
    timeout: int = 300
    after_restore: bool = False


@dataclass(frozen=True)
class GatesConfig:
    """Aggregated built-in and custom domain verification gates."""

    file_size: FileSizeGateConfig = field(default_factory=FileSizeGateConfig)
    localization: LocalizationGateConfig = field(default_factory=LocalizationGateConfig)
    l10n_hygiene: L10nHygieneGateConfig = field(default_factory=L10nHygieneGateConfig)
    ui_theme: UiThemeConfig = field(default_factory=UiThemeConfig)
    ui_chrome: UiChromeConfig = field(default_factory=UiChromeConfig)
    ui_layout: UiLayoutConfig = field(default_factory=UiLayoutConfig)
    audio: AudioConfig = field(default_factory=AudioConfig)
    python_tests: bool = True
    extra: tuple[ExtraGateConfig, ...] = ()


@dataclass(frozen=True)
class ExportConfig:
    """Desktop export presets, output defaults, leak checks, and edition strip policy."""

    presets: Mapping[str, str] = field(
        default_factory=lambda: {"win-x64": "Windows Desktop", "linux-x64": "Linux"}
    )
    default_output_dir: str = "artifacts/exports"
    edition_strip_policy: str | None = None
    forbidden_suffixes: tuple[str, ...] = (".pdb", ".xml")
    forbidden_filenames: tuple[str, ...] = ("steam_appid.txt", "art_manifest.json")
    forbidden_rel_suffixes: tuple[str, ...] = ("assets/source.md",)
    verify_clean_output: bool = True
    release_restore_runtimes: tuple[str, ...] = ("win-x64", "linux-x64")

    def resolve_preset(self, preset_or_rid: str) -> tuple[str, str]:
        """Resolve a configured export RID or Godot preset name to ``(preset_name, runtime_id)``."""
        if preset_or_rid in self.presets:
            return self.presets[preset_or_rid], preset_or_rid
        for rid, name in self.presets.items():
            if name == preset_or_rid:
                return name, rid
        if preset_or_rid in EXPORT_PROFILES:
            return preset_or_rid, EXPORT_PROFILES[preset_or_rid][0]
        raise ConfigError(
            f"Unknown export preset {preset_or_rid!r}. Configured presets: "
            + ", ".join(f"{k}={v!r}" for k, v in sorted(self.presets.items()))
        )

    def resolve_preset_name(self, preset_or_rid: str) -> str:
        """Map an export RID key (e.g. ``linux-x64``) or Godot preset name to the Godot preset name."""
        return self.resolve_preset(preset_or_rid)[0]


@dataclass(frozen=True)
class ReleaseConfig:
    """SemVer and automated tagging defaults for ``gft auto-tag``."""

    pre_1_0: bool = True
    tag_prefix: str = "v"
    provider: str = "github"
    baseline: str | None = None
    release_mode: str = "auto"


@dataclass(frozen=True)
class GameToolsConfig:
    """Complete validated configuration loaded from ``game_tools.toml``."""

    root: Path
    config_path: Path | None
    project: ProjectConfig
    paths: PathsConfig = field(default_factory=PathsConfig)
    gates: GatesConfig = field(default_factory=GatesConfig)
    export: ExportConfig = field(default_factory=ExportConfig)
    release: ReleaseConfig = field(default_factory=ReleaseConfig)

    def resolve_path(self, rel_or_abs: str | Path) -> Path:
        """Resolve a repository-relative path against ``self.root``."""
        candidate = Path(rel_or_abs)
        return candidate.resolve() if candidate.is_absolute() else (self.root / candidate).resolve()

    def _expand_csprojs(self, entries: tuple[str, ...]) -> tuple[Path, ...]:
        found: list[Path] = []
        seen: set[Path] = set()
        for entry in entries:
            matches = (
                sorted(self.root.glob(entry))
                if any(ch in entry for ch in "*?[")
                else [self.resolve_path(entry)]
            )
            for item in matches:
                resolved = item.resolve()
                if resolved.is_file() and resolved not in seen:
                    seen.add(resolved)
                    found.append(resolved)
        return tuple(found)

    def resolve_test_projects(self) -> tuple[Path, ...]:
        """Expand configured C# test project paths and globs in deterministic sorted order."""
        return self._expand_csprojs(self.project.tests_csproj)

    def resolve_extra_projects(self) -> tuple[Path, ...]:
        """Resolve optional auxiliary ``.csproj`` files declared under ``[project].extra_csprojs``."""
        return self._expand_csprojs(self.project.extra_csprojs)

    def apply_toolchain_overrides(self) -> None:
        """Apply project cache namespace and validated toolchain overrides."""
        toolchain.CACHE_NAMESPACE = self.project.cache_namespace
        if self.project.godot_version and self.project.godot_version not in toolchain.SUPPORTED_GODOT_VERSIONS:
            supported = ", ".join(toolchain.SUPPORTED_GODOT_VERSIONS)
            raise ConfigError(
                f"Unsupported 'project.godot_version' {self.project.godot_version!r}. "
                f"Pinned download metadata is available only for: {supported}."
            )
        if self.project.dotnet_sdk:
            toolchain.SDK_VERSION = self.project.dotnet_sdk
