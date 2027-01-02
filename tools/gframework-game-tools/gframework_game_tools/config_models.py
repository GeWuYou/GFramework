# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Typed immutable dataclass models for declarative ``game_tools.toml`` configuration."""
from __future__ import annotations

from collections.abc import Mapping
from dataclasses import dataclass, field
from pathlib import Path

from .docs_gate import (
    DEFAULT_ENTRYPOINT_DOCS,
    DEFAULT_REPO_PATH_PREFIXES,
    DEFAULT_SKIP_DIR_SEGMENTS,
    DocsSsotRule,
)
from .export import EXPORT_PROFILES
from .localization_hygiene import BannedPatternRule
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
    extra_scan_dirs: tuple[str, ...] = ()
    scan_scene_and_yaml: bool = True


@dataclass(frozen=True)
class L10nHygieneGateConfig:
    """Settings for static C# UI literal, PO whitespace, orphan-key, and CJK hygiene checks."""

    enabled: bool = False
    source_dirs: tuple[str, ...] = ()
    manifest: str | None = None
    han_only: bool = False
    allow_key_prefixes: tuple[str, ...] = ()
    extra_rules: tuple[str, ...] = ()
    check_orphan_po_keys: bool = False
    dynamic_key_patterns: tuple[str, ...] = ()
    check_hardcoded_cjk: bool = False
    allowed_cjk_literals: tuple[str, ...] = ()
    excluded_cjk_prefixes: tuple[str, ...] = ()
    cjk_bridge_files: tuple[str, ...] = ()
    scan_scene_and_yaml_for_orphans: bool = True
    banned_patterns: tuple[BannedPatternRule, ...] = ()


@dataclass(frozen=True)
class UiThemeConfig:
    """Settings for Godot ``.tscn``/``.tres`` and optional C# UI theme discipline checks."""

    enabled: bool = False
    scene_dirs: tuple[str, ...] = ()
    theme_files: tuple[str, ...] = ()
    max_inline_overrides: int = 0
    min_font_size: int = 12
    allowlist: tuple[str, ...] = ()
    disabled_rules: tuple[str, ...] = ()
    extra_rules: tuple[str, ...] = ()
    source_dirs: tuple[str, ...] = ()
    tokens_file: str | None = None
    theme_facade_files: tuple[str, ...] = ()
    style_facade_files: tuple[str, ...] = ()
    forbid_inline_colors: bool = False
    color_allowlist: tuple[str, ...] = ()
    check_cs_variations: bool = False
    forbid_reduced_motion_false: bool = False
    # v2.4.0 additive fields appended after v2.3.x positional fields
    tokens_files: tuple[str, ...] = ()
    color_allowlist_prefixes: tuple[str, ...] = ()
    color_denylist: tuple[str, ...] = ()
    require_empty_panel_variation: bool = False
    required_variations: tuple[str, ...] = ()
    forbid_system_font: bool = False
    forbid_nested_font_variation: bool = False
    check_cjk_ttf_import_determinism: bool = False
    font_import_dirs: tuple[str, ...] = ()
    required_font_import_params: Mapping[str, str] = field(default_factory=dict)
    min_bbcode_font_size_px: int | None = None
    min_canvas_draw_string_font_size_px: int | None = None


@dataclass(frozen=True)
class UiChromeConfig:
    """Settings for UI 9-slice chrome safety checks, parity rules, and optional procedural baking."""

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
    extra_rules: tuple[str, ...] = ()
    check_button_state_parity: bool = False
    parity_theme_files: tuple[str, ...] = ()
    button_variations: tuple[str, ...] = ()
    min_scroll_right_padding: float | None = None
    forbid_flat_button_overrides: bool = False
    source_dirs: tuple[str, ...] = ()
    flat_button_allowlist: tuple[str, ...] = ()
    min_edge_visibility_delta: float | None = None
    max_symmetry_diff: float | None = None
    min_ornament_clearance_px: int | None = None
    ornament_luma_delta_threshold: float = 24.0
    min_stylebox_border_width: float | None = None
    check_png_import_no_mipmaps: bool = False
    png_import_dirs: tuple[str, ...] = ()


@dataclass(frozen=True)
class UiLayoutConfig:
    """Settings for static Godot UI layout and optional modal/input safety guards."""

    enabled: bool = False
    scene_dirs: tuple[str, ...] = ()
    source_dirs: tuple[str, ...] = ()
    max_min_width: float = 1280.0
    max_min_height: float = 720.0
    max_unwrapped_chars: int = 48
    extra_rules: tuple[str, ...] = ()
    check_modal_input_guards: bool = False
    modal_show_methods: tuple[str, ...] = ("ShowModalAnimated",)
    modal_signature_files: tuple[str, ...] = ()
    modal_ticking_tokens: tuple[str, ...] = ("elapsed", "Elapsed", "Seconds", "Tick", "Rtt", "Ping")
    escape_handler_excluded_prefixes: tuple[str, ...] = ()
    escape_handler_allowlist: tuple[str, ...] = ()
    escape_consumed_patterns: tuple[str, ...] = ("SetInputAsHandled", "AcceptEvent")
    min_cs_scroll_inner_right_padding: int | None = None
    forbid_raw_create_tween: bool = False
    tween_facade_files: tuple[str, ...] = ()
    forbid_raw_collapsible_clip_host: bool = False
    collapsible_host_allowlist: tuple[str, ...] = ()


@dataclass(frozen=True)
class AudioConfig:
    """Settings for pure-stdlib WAV/compressed audio quality and manifest checks."""

    enabled: bool = False
    audio_dirs: tuple[str, ...] = ()
    manifest_path: str | None = None
    flag_orphans: bool = False
    max_file_size_bytes: int | None = None
    extra_rules: tuple[str, ...] = ()
    check_spectral_quality: bool = False
    min_spectral_centroid_hz: float | None = None
    max_spectral_centroid_hz: float | None = None
    max_narrowband_ratio: float | None = None
    max_tail_click_delta: float | None = None
    max_loop_seam_rms_diff: float | None = None
    loop_path_patterns: tuple[str, ...] = ()
    sha256_ledger_path: str | None = None
    require_all_in_ledger: bool = False
    check_ffmpeg_lufs: bool = False
    ffmpeg_bin: str = "ffmpeg"
    lufs_target_extensions: tuple[str, ...] = (".ogg", ".wav", ".mp3")
    min_integrated_lufs: float | None = None
    max_integrated_lufs: float | None = None
    max_true_peak_dbtp: float | None = None
    ffmpeg_missing_behavior: str = "skip"
    max_onset_ms: float | None = None
    onset_threshold_ratio: float = 0.05
    onset_threshold_dbfs: float | None = None
    onset_skip_patterns: tuple[str, ...] = ()
    check_variant_consistency: bool = False
    max_variant_centroid_ratio: float | None = 2.0
    max_variant_band_l1: float | None = 0.6
    max_variant_rms_spread_db: float | None = 6.0


@dataclass(frozen=True)
class FontGlyphsGateConfig:
    """Settings for pure-Python bundled font cmap coverage and emoji checks."""

    enabled: bool = False
    font_stacks: tuple[tuple[str, ...], ...] = ()
    locale_dir: str | None = None
    reject_emoji: bool = True


@dataclass(frozen=True)
class ExportHygieneGateConfig:
    """Settings for static export_presets.cfg, artifact leak, and GDPC .pck forensic checks."""

    enabled: bool = False
    presets_path: str | None = None
    required_presets: tuple[str, ...] = ()
    required_exclude_tokens: tuple[str, ...] = ()
    forbid_console_wrapper: bool = False
    require_company_and_copyright: bool = False
    artifact_dirs: tuple[str, ...] = ()
    pck_paths: tuple[str, ...] = ()
    forbidden_pck_markers: tuple[str, ...] = ()
    forbidden_pck_path_patterns: tuple[str, ...] = ()
    scan_artifact_pcks: bool = True
    check_brand_icons: bool = False
    ico_paths: tuple[str, ...] = ()
    required_ico_sizes: tuple[int, ...] = (16, 32, 48, 256)
    require_project_godot_icons: bool = False
    forbid_default_icon_svg: bool = True


@dataclass(frozen=True)
class DocsGateSectionConfig:
    """Settings for pure-stdlib DOC001..DOC006 documentation hygiene checks."""

    enabled: bool = False
    agents_file: str = "AGENTS.md"
    docs_dir: str = "docs"
    archive_dir: str = "docs/archive"
    skills_dir: str = ".agents/skills"
    entrypoint_docs: tuple[str, ...] = DEFAULT_ENTRYPOINT_DOCS
    repo_path_prefixes: tuple[str, ...] = DEFAULT_REPO_PATH_PREFIXES
    max_total_bytes: int = 12288
    max_handwritten_bytes: int = 8192
    max_lines: int = 0
    max_nested_agents_bytes: int = 0
    max_nested_agents_lines: int = 0
    companion_files: Mapping[str, int] = field(default_factory=dict)
    max_line_chars: int = 350
    max_paragraph_chars: int = 1600
    max_binary_file_bytes: int = 2 * 1024 * 1024
    archive_banner_marker: str = ""
    ssot: tuple[DocsSsotRule, ...] = ()
    banned_stale_terms: tuple[str, ...] = ()
    expected_gate_ranges: Mapping[str, str] = field(default_factory=dict)
    check_ci_wheel_parity: bool = True
    check_editorconfig_parity: bool = True
    check_orphan_docs: bool = True
    orphan_allowlist: tuple[str, ...] = ()
    check_ai_index_offline: bool = True
    fail_on_warnings: bool = False
    disabled_rules: tuple[str, ...] = ()
    skip_dir_segments: tuple[str, ...] = DEFAULT_SKIP_DIR_SEGMENTS


@dataclass(frozen=True)
class CheckConfig:
    """Execution settings for ``gft check`` parallel DAG, CPU budgeting, and fast mode."""

    parallel: bool = False
    max_cpu: int | None = None
    fast_skip_steps: tuple[str, ...] = ("import", "smoke")
    skip_analyzers_on_debug_preflight: bool = True
    verify_trx_executed: bool = True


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
    font_glyphs: FontGlyphsGateConfig = field(default_factory=FontGlyphsGateConfig)
    export_hygiene: ExportHygieneGateConfig = field(default_factory=ExportHygieneGateConfig)
    docs: DocsGateSectionConfig = field(default_factory=DocsGateSectionConfig)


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
    windows_pe_icon: str | None = None
    windows_pe_icon_rcedit: str = "rcedit"
    windows_pe_icon_on_missing: str = "warn"
    windows_pe_icon_required_sizes: tuple[int, ...] = (16, 32, 48, 256)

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
class SuiteConfig:
    """Declarative test or simulation suite invoked via ``gft run-suite <name>``."""

    name: str
    category: str = ""
    filter: str = ""
    project: str | None = None
    command: tuple[str, ...] = ()
    configuration: str = "Release"
    no_build: bool = False
    env: Mapping[str, str] = field(default_factory=dict)
    out_dir: str | None = None
    report_dir_env: str | None = None
    expected_files: tuple[str, ...] = ()
    timeout: int = 300
    verify_trx: bool = True
    description: str = ""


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
    check: CheckConfig = field(default_factory=CheckConfig)
    suites: Mapping[str, SuiteConfig] = field(default_factory=dict)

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
