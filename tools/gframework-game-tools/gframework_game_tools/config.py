# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Declarative ``game_tools.toml`` auto-discovery, parsing, and strict validation."""
from __future__ import annotations

from collections.abc import Mapping
from pathlib import Path
import re
import tomllib
from typing import Any

from . import toolchain
from .config_models import (
    AudioConfig,
    ConfigError,
    ExportConfig,
    ExtraGateConfig,
    FileSizeGateConfig,
    GameToolsConfig,
    GatesConfig,
    L10nHygieneGateConfig,
    LocalizationGateConfig,
    PathsConfig,
    ProjectConfig,
    ReleaseConfig,
    UiChromeConfig,
    UiLayoutConfig,
    UiThemeConfig,
)
from .quality import DEFAULT_LIMITS, EXCLUDED_PREFIXES
from .ui_chrome_gate import NineSliceAssetSpec

__all__ = [
    "AudioConfig",
    "CONFIG_FILENAME",
    "ConfigError",
    "ExportConfig",
    "ExtraGateConfig",
    "FileSizeGateConfig",
    "GameToolsConfig",
    "GatesConfig",
    "L10nHygieneGateConfig",
    "LocalizationGateConfig",
    "PathsConfig",
    "ProjectConfig",
    "ReleaseConfig",
    "UiChromeConfig",
    "UiLayoutConfig",
    "UiThemeConfig",
    "discover_config_path",
    "load_config",
    "parse_config_dict",
]

CONFIG_FILENAME = "game_tools.toml"
_SLUG_RE = re.compile(r"[^a-z0-9]+")
_RELEASE_PROVIDERS = frozenset({"github", "local"})
_RELEASE_MODES = frozenset({"auto", "promote_1_0_0"})


def _slugify(name: str) -> str:
    return _SLUG_RE.sub("-", name.strip().lower()).strip("-") or "game"


def _upper_marker_prefix(name: str) -> str:
    return _SLUG_RE.sub("_", name.strip().lower()).strip("_").upper() or "GAME"


def _reject_unknown_keys(section: Mapping[str, Any], allowed: set[str], label: str) -> None:
    unknown = sorted(set(section) - allowed)
    if unknown:
        raise ConfigError(f"Unsupported key(s) in [{label}]: {', '.join(unknown)}.")


def _expect_table(value: Any, label: str) -> Mapping[str, Any]:
    if not isinstance(value, Mapping):
        raise ConfigError(f"[{label}] must be a TOML table.")
    return value


def _expect_str(value: Any, label: str, *, allow_empty: bool = False) -> str:
    if not isinstance(value, str):
        raise ConfigError(f"'{label}' must be a string.")
    cleaned = value.strip()
    if not allow_empty and not cleaned:
        raise ConfigError(f"'{label}' must be a non-empty string.")
    return cleaned


def _expect_optional_str(value: Any, label: str) -> str | None:
    if value is None:
        return None
    return _expect_str(value, label, allow_empty=True) or None


def _expect_bool(value: Any, label: str) -> bool:
    if not isinstance(value, bool):
        raise ConfigError(f"'{label}' must be a boolean.")
    return value


def _expect_int(value: Any, label: str, *, min_value: int | None = None) -> int:
    if isinstance(value, bool) or not isinstance(value, int):
        raise ConfigError(f"'{label}' must be an integer.")
    if min_value is not None and value < min_value:
        raise ConfigError(f"'{label}' must be >= {min_value} (got {value}).")
    return value


def _expect_float(value: Any, label: str, *, min_value: float | None = None) -> float:
    if isinstance(value, bool) or not isinstance(value, (int, float)):
        raise ConfigError(f"'{label}' must be a number.")
    num = float(value)
    if min_value is not None and num < min_value:
        raise ConfigError(f"'{label}' must be >= {min_value} (got {num}).")
    return num


def _expect_str_tuple(
    value: Any,
    label: str,
    *,
    allow_single_str: bool = False,
) -> tuple[str, ...]:
    if allow_single_str and isinstance(value, str):
        cleaned = value.strip()
        if not cleaned:
            raise ConfigError(f"'{label}' must not be empty.")
        return (cleaned,)
    if not isinstance(value, list):
        kind = "string or list of strings" if allow_single_str else "list of strings"
        raise ConfigError(f"'{label}' must be a {kind}.")
    return tuple(_expect_str(item, f"{label}[{idx}]") for idx, item in enumerate(value))


def discover_config_path(start_dir: Path | None = None, explicit_path: Path | None = None) -> Path:
    """Locate ``game_tools.toml`` via explicit path or by walking upward to the Git repository root."""
    if explicit_path is not None:
        candidate = explicit_path.expanduser().resolve()
        if candidate.is_dir():
            candidate = candidate / CONFIG_FILENAME
        if not candidate.is_file():
            raise ConfigError(f"Configuration file not found: {candidate}")
        return candidate

    current = (start_dir or Path.cwd()).expanduser().resolve()
    if current.is_file():
        current = current.parent
    for directory in (current, *current.parents):
        candidate = directory / CONFIG_FILENAME
        if candidate.is_file():
            return candidate
        if (directory / ".git").exists():
            break
    raise ConfigError(
        f"Could not find {CONFIG_FILENAME} in {current} or any parent directory up to the repository root. "
        "Pass --config <path> or create game_tools.toml at the project root."
    )


def _parse_project(raw: Mapping[str, Any]) -> ProjectConfig:
    allowed = {
        "name", "cache_namespace", "solution", "game_csproj", "core_csproj",
        "tests_csproj", "extra_csprojs", "godot_project_dir", "smoke_marker",
        "export_smoke_marker", "godot_version", "dotnet_sdk",
    }
    _reject_unknown_keys(raw, allowed, "project")
    if "name" not in raw:
        raise ConfigError("[project] requires 'name'.")
    name = _expect_str(raw["name"], "project.name")
    godot_dir = _expect_str(raw.get("godot_project_dir", "game"), "project.godot_project_dir")
    marker_prefix = _upper_marker_prefix(name)
    godot_version = _expect_str(raw.get("godot_version", toolchain.GODOT_VERSION), "project.godot_version")
    if godot_version not in toolchain.SUPPORTED_GODOT_VERSIONS:
        supported = ", ".join(toolchain.SUPPORTED_GODOT_VERSIONS)
        raise ConfigError(
            f"Unsupported 'project.godot_version' {godot_version!r}. "
            f"Pinned download metadata is available only for: {supported}."
        )
    return ProjectConfig(
        name=name,
        cache_namespace=_expect_str(raw.get("cache_namespace", _slugify(name)), "project.cache_namespace"),
        solution=_expect_str(raw.get("solution", f"{name}.sln"), "project.solution"),
        game_csproj=_expect_str(raw.get("game_csproj", f"{godot_dir}/{name}.csproj"), "project.game_csproj"),
        core_csproj=_expect_str(raw.get("core_csproj", f"src/{name}.Core/{name}.Core.csproj"), "project.core_csproj"),
        tests_csproj=(
            _expect_str_tuple(raw["tests_csproj"], "project.tests_csproj", allow_single_str=True)
            if "tests_csproj" in raw else ("tests/*/*.csproj",)
        ),
        extra_csprojs=(
            _expect_str_tuple(raw["extra_csprojs"], "project.extra_csprojs", allow_single_str=True)
            if "extra_csprojs" in raw else ()
        ),
        godot_project_dir=godot_dir,
        smoke_marker=_expect_str(raw.get("smoke_marker", f"{marker_prefix}_SMOKE_PASS"), "project.smoke_marker", allow_empty=True),
        export_smoke_marker=_expect_str(raw.get("export_smoke_marker", f"{marker_prefix}_EXPORT_OPENING_PASS"), "project.export_smoke_marker", allow_empty=True),
        godot_version=godot_version,
        dotnet_sdk=_expect_str(raw.get("dotnet_sdk", ""), "project.dotnet_sdk", allow_empty=True),
    )


def _parse_paths(raw: Mapping[str, Any], project: ProjectConfig) -> PathsConfig:
    allowed = {
        "artifacts_dir", "logs_dir", "locale_dir", "localization_manifest",
        "ui_theme_path", "ui_scenes", "ui_chrome_dir", "audio_dir", "python_tests_dir",
    }
    _reject_unknown_keys(raw, allowed, "paths")
    artifacts_dir = _expect_str(raw.get("artifacts_dir", "artifacts"), "paths.artifacts_dir")
    return PathsConfig(
        artifacts_dir=artifacts_dir,
        logs_dir=_expect_str(raw.get("logs_dir", f"{artifacts_dir}/logs"), "paths.logs_dir"),
        locale_dir=_expect_str(raw.get("locale_dir", f"{project.godot_project_dir}/localization"), "paths.locale_dir"),
        localization_manifest=_expect_str(raw.get("localization_manifest", "scripts/localization/domains.json"), "paths.localization_manifest"),
        localization_manifest_explicit=("localization_manifest" in raw),
        ui_theme_path=_expect_str(raw.get("ui_theme_path", ""), "paths.ui_theme_path", allow_empty=True),
        ui_scenes=(
            _expect_str_tuple(raw["ui_scenes"], "paths.ui_scenes", allow_single_str=True)
            if "ui_scenes" in raw else (project.godot_project_dir,)
        ),
        ui_chrome_dir=_expect_str(raw.get("ui_chrome_dir", ""), "paths.ui_chrome_dir", allow_empty=True),
        audio_dir=_expect_str(raw.get("audio_dir", f"{project.godot_project_dir}/assets/audio"), "paths.audio_dir"),
        python_tests_dir=_expect_str(raw.get("python_tests_dir", "scripts/tests"), "paths.python_tests_dir"),
    )


def _unpack_gate_section(raw_gates: Mapping[str, Any], key: str, default_enabled: bool) -> tuple[bool, Mapping[str, Any]]:
    if key not in raw_gates:
        return default_enabled, {}
    value = raw_gates[key]
    if isinstance(value, bool):
        return value, {}
    if isinstance(value, Mapping):
        return _expect_bool(value.get("enabled", True), f"gates.{key}.enabled"), value
    raise ConfigError(f"'gates.{key}' must be a boolean or a TOML table.")


def _expect_command_argv(value: Any, label: str) -> tuple[str, ...]:
    if not isinstance(value, list) or not value:
        raise ConfigError(f"'{label}' must be a non-empty list of command argument strings.")
    argv: list[str] = []
    for idx, item in enumerate(value):
        if not isinstance(item, str):
            raise ConfigError(f"'{label}[{idx}]' must be a string.")
        argv.append(item)
    if not argv[0].strip():
        raise ConfigError(f"'{label}[0]' (executable) must not be empty.")
    return tuple(argv)


def _parse_file_size_gate(raw_gates: Mapping[str, Any]) -> FileSizeGateConfig:
    enabled, tbl = _unpack_gate_section(raw_gates, "file_size", default_enabled=True)
    _reject_unknown_keys(tbl, {"enabled", "baseline", "no_baseline", "limits", "excluded_prefixes", "allowlist"}, "gates.file_size")
    baseline = _expect_optional_str(tbl.get("baseline"), "gates.file_size.baseline")
    limit_overrides: dict[str, int] = {}
    if "limits" in tbl:
        for cat, ceiling in _expect_table(tbl["limits"], "gates.file_size.limits").items():
            if cat not in DEFAULT_LIMITS:
                raise ConfigError(f"Unsupported file_size category '{cat}'. Expected one of: {', '.join(sorted(DEFAULT_LIMITS))}.")
            limit_overrides[cat] = _expect_int(ceiling, f"gates.file_size.limits.{cat}", min_value=1)
    limits = {**DEFAULT_LIMITS, **limit_overrides}
    return FileSizeGateConfig(
        enabled=enabled,
        baseline=baseline,
        no_baseline=_expect_bool(tbl.get("no_baseline", baseline is None), "gates.file_size.no_baseline"),
        limits=limits,
        limit_overrides=limit_overrides,
        excluded_prefixes=_expect_str_tuple(tbl["excluded_prefixes"], "gates.file_size.excluded_prefixes") if "excluded_prefixes" in tbl else EXCLUDED_PREFIXES,
        allowlist=_expect_str_tuple(tbl["allowlist"], "gates.file_size.allowlist") if "allowlist" in tbl else (),
    )


def _parse_extra_gates(raw: Mapping[str, Any]) -> tuple[ExtraGateConfig, ...]:
    if "extra" not in raw:
        return ()
    raw_extra = raw["extra"]
    if not isinstance(raw_extra, list):
        raise ConfigError("'gates.extra' must be an array of tables ([[gates.extra]]).")
    out: list[ExtraGateConfig] = []
    seen_names: set[str] = set()
    for idx, item in enumerate(raw_extra):
        tbl = _expect_table(item, f"gates.extra[{idx}]")
        _reject_unknown_keys(tbl, {"name", "command", "release_only", "timeout", "after_restore"}, f"gates.extra[{idx}]")
        if "name" not in tbl or "command" not in tbl:
            raise ConfigError(f"gates.extra[{idx}] requires both 'name' and 'command'.")
        name = _expect_str(tbl["name"], f"gates.extra[{idx}].name")
        if name in seen_names:
            raise ConfigError(f"Duplicate [[gates.extra]] gate name: {name!r}.")
        seen_names.add(name)
        command = _expect_command_argv(tbl["command"], f"gates.extra[{idx}].command")
        out.append(ExtraGateConfig(
            name=name,
            command=command,
            release_only=_expect_bool(tbl.get("release_only", False), f"gates.extra[{idx}].release_only"),
            timeout=_expect_int(tbl.get("timeout", 300), f"gates.extra[{idx}].timeout", min_value=1),
            after_restore=_expect_bool(tbl.get("after_restore", False), f"gates.extra[{idx}].after_restore"),
        ))
    return tuple(out)


def _parse_nine_slice_assets(raw: Any) -> tuple[NineSliceAssetSpec, ...]:
    if not isinstance(raw, list):
        raise ConfigError("'gates.ui_chrome.nine_slice_assets' must be an array of tables ([[gates.ui_chrome.nine_slice_assets]]).")
    allowed = {
        "rel_path",
        "margin_left",
        "margin_top",
        "margin_right",
        "margin_bottom",
        "require_transparent_outer_border",
    }
    specs: list[NineSliceAssetSpec] = []
    for idx, item in enumerate(raw):
        label = f"gates.ui_chrome.nine_slice_assets[{idx}]"
        tbl = _expect_table(item, label)
        _reject_unknown_keys(tbl, allowed, label)
        if "rel_path" not in tbl:
            raise ConfigError(f"{label} requires 'rel_path'.")
        for margin_key in ("margin_left", "margin_top", "margin_right", "margin_bottom"):
            if margin_key not in tbl:
                raise ConfigError(f"{label} requires '{margin_key}'.")
        specs.append(NineSliceAssetSpec(
            rel_path=_expect_str(tbl["rel_path"], f"{label}.rel_path"),
            margin_left=_expect_int(tbl["margin_left"], f"{label}.margin_left", min_value=0),
            margin_top=_expect_int(tbl["margin_top"], f"{label}.margin_top", min_value=0),
            margin_right=_expect_int(tbl["margin_right"], f"{label}.margin_right", min_value=0),
            margin_bottom=_expect_int(tbl["margin_bottom"], f"{label}.margin_bottom", min_value=0),
            require_transparent_outer_border=_expect_bool(
                tbl.get("require_transparent_outer_border", False),
                f"{label}.require_transparent_outer_border",
            ),
        ))
    return tuple(specs)


def _parse_gates(raw: Mapping[str, Any]) -> GatesConfig:
    allowed = {
        "file_size", "localization", "l10n_hygiene", "ui_theme", "ui_chrome",
        "ui_layout", "audio", "python_tests", "extra",
    }
    _reject_unknown_keys(raw, allowed, "gates")

    loc_en, loc_tbl = _unpack_gate_section(raw, "localization", default_enabled=True)
    _reject_unknown_keys(loc_tbl, {"enabled", "manifest", "ref_check", "ref_config", "call_heads", "check_unused_keys"}, "gates.localization")

    hyg_en, hyg_tbl = _unpack_gate_section(raw, "l10n_hygiene", default_enabled=False)
    _reject_unknown_keys(hyg_tbl, {"enabled", "source_dirs", "manifest", "han_only", "allow_key_prefixes"}, "gates.l10n_hygiene")

    th_en, th_tbl = _unpack_gate_section(raw, "ui_theme", default_enabled=False)
    _reject_unknown_keys(th_tbl, {"enabled", "scene_dirs", "theme_files", "max_inline_overrides", "min_font_size", "allowlist", "disabled_rules"}, "gates.ui_theme")

    ch_en, ch_tbl = _unpack_gate_section(raw, "ui_chrome", default_enabled=False)
    _reject_unknown_keys(
        ch_tbl,
        {
            "enabled",
            "resource_dirs",
            "config_path",
            "nine_slice_assets",
            "required_assets",
            "alpha_bleed_threshold",
            "spec_path",
            "out_dir",
            "manifest_path",
        },
        "gates.ui_chrome",
    )

    lay_en, lay_tbl = _unpack_gate_section(raw, "ui_layout", default_enabled=False)
    _reject_unknown_keys(lay_tbl, {"enabled", "scene_dirs", "source_dirs", "max_min_width", "max_min_height", "max_unwrapped_chars"}, "gates.ui_layout")

    aud_en, aud_tbl = _unpack_gate_section(raw, "audio", default_enabled=False)
    _reject_unknown_keys(aud_tbl, {"enabled", "audio_dirs", "manifest_path", "flag_orphans", "max_file_size_bytes"}, "gates.audio")

    return GatesConfig(
        file_size=_parse_file_size_gate(raw),
        localization=LocalizationGateConfig(
            enabled=loc_en,
            manifest=_expect_optional_str(loc_tbl.get("manifest"), "gates.localization.manifest"),
            ref_check=_expect_bool(loc_tbl.get("ref_check", True), "gates.localization.ref_check"),
            ref_config=_expect_optional_str(loc_tbl.get("ref_config"), "gates.localization.ref_config"),
            call_heads=_expect_str_tuple(loc_tbl["call_heads"], "gates.localization.call_heads") if "call_heads" in loc_tbl else (),
            check_unused_keys=_expect_bool(loc_tbl.get("check_unused_keys", False), "gates.localization.check_unused_keys"),
        ),
        l10n_hygiene=L10nHygieneGateConfig(
            enabled=hyg_en,
            source_dirs=_expect_str_tuple(hyg_tbl["source_dirs"], "gates.l10n_hygiene.source_dirs", allow_single_str=True) if "source_dirs" in hyg_tbl else (),
            manifest=_expect_optional_str(hyg_tbl.get("manifest"), "gates.l10n_hygiene.manifest"),
            han_only=_expect_bool(hyg_tbl.get("han_only", False), "gates.l10n_hygiene.han_only"),
            allow_key_prefixes=_expect_str_tuple(hyg_tbl["allow_key_prefixes"], "gates.l10n_hygiene.allow_key_prefixes") if "allow_key_prefixes" in hyg_tbl else (),
        ),
        ui_theme=UiThemeConfig(
            enabled=th_en,
            scene_dirs=_expect_str_tuple(th_tbl["scene_dirs"], "gates.ui_theme.scene_dirs", allow_single_str=True) if "scene_dirs" in th_tbl else (),
            theme_files=_expect_str_tuple(th_tbl["theme_files"], "gates.ui_theme.theme_files", allow_single_str=True) if "theme_files" in th_tbl else (),
            max_inline_overrides=_expect_int(th_tbl.get("max_inline_overrides", 0), "gates.ui_theme.max_inline_overrides", min_value=-1),
            min_font_size=_expect_int(th_tbl.get("min_font_size", 12), "gates.ui_theme.min_font_size", min_value=1),
            allowlist=_expect_str_tuple(th_tbl["allowlist"], "gates.ui_theme.allowlist") if "allowlist" in th_tbl else (),
            disabled_rules=_expect_str_tuple(th_tbl["disabled_rules"], "gates.ui_theme.disabled_rules") if "disabled_rules" in th_tbl else (),
        ),
        ui_chrome=UiChromeConfig(
            enabled=ch_en,
            resource_dirs=_expect_str_tuple(ch_tbl["resource_dirs"], "gates.ui_chrome.resource_dirs", allow_single_str=True) if "resource_dirs" in ch_tbl else (),
            config_path=_expect_optional_str(ch_tbl.get("config_path"), "gates.ui_chrome.config_path"),
            nine_slice_assets=_parse_nine_slice_assets(ch_tbl["nine_slice_assets"]) if "nine_slice_assets" in ch_tbl else (),
            required_assets=_expect_str_tuple(ch_tbl["required_assets"], "gates.ui_chrome.required_assets") if "required_assets" in ch_tbl else (),
            alpha_bleed_threshold=_expect_int(ch_tbl.get("alpha_bleed_threshold", 0), "gates.ui_chrome.alpha_bleed_threshold", min_value=0),
            alpha_bleed_threshold_explicit=("alpha_bleed_threshold" in ch_tbl),
            spec_path=_expect_optional_str(ch_tbl.get("spec_path"), "gates.ui_chrome.spec_path"),
            out_dir=_expect_optional_str(ch_tbl.get("out_dir"), "gates.ui_chrome.out_dir"),
            manifest_path=_expect_optional_str(ch_tbl.get("manifest_path"), "gates.ui_chrome.manifest_path"),
        ),
        ui_layout=UiLayoutConfig(
            enabled=lay_en,
            scene_dirs=_expect_str_tuple(lay_tbl["scene_dirs"], "gates.ui_layout.scene_dirs", allow_single_str=True) if "scene_dirs" in lay_tbl else (),
            source_dirs=_expect_str_tuple(lay_tbl["source_dirs"], "gates.ui_layout.source_dirs", allow_single_str=True) if "source_dirs" in lay_tbl else (),
            max_min_width=_expect_float(lay_tbl.get("max_min_width", 1280.0), "gates.ui_layout.max_min_width", min_value=1.0),
            max_min_height=_expect_float(lay_tbl.get("max_min_height", 720.0), "gates.ui_layout.max_min_height", min_value=1.0),
            max_unwrapped_chars=_expect_int(lay_tbl.get("max_unwrapped_chars", 48), "gates.ui_layout.max_unwrapped_chars", min_value=1),
        ),
        audio=AudioConfig(
            enabled=aud_en,
            audio_dirs=_expect_str_tuple(aud_tbl["audio_dirs"], "gates.audio.audio_dirs", allow_single_str=True) if "audio_dirs" in aud_tbl else (),
            manifest_path=_expect_optional_str(aud_tbl.get("manifest_path"), "gates.audio.manifest_path"),
            flag_orphans=_expect_bool(aud_tbl.get("flag_orphans", False), "gates.audio.flag_orphans"),
            max_file_size_bytes=_expect_int(aud_tbl["max_file_size_bytes"], "gates.audio.max_file_size_bytes", min_value=1) if "max_file_size_bytes" in aud_tbl else None,
        ),
        python_tests=_expect_bool(raw.get("python_tests", True), "gates.python_tests"),
        extra=_parse_extra_gates(raw),
    )


def _parse_export(raw: Mapping[str, Any]) -> ExportConfig:
    allowed = {
        "presets", "default_output_dir", "edition_strip_policy",
        "forbidden_suffixes", "forbidden_filenames", "forbidden_rel_suffixes",
        "verify_clean_output", "release_restore_runtimes",
    }
    _reject_unknown_keys(raw, allowed, "export")
    presets = {"win-x64": "Windows Desktop", "linux-x64": "Linux"}
    if "presets" in raw:
        presets = {
            _expect_str(k, "export.presets key"): _expect_str(v, f"export.presets.{k}")
            for k, v in _expect_table(raw["presets"], "export.presets").items()
        }
    return ExportConfig(
        presets=presets,
        default_output_dir=_expect_str(raw.get("default_output_dir", "artifacts/exports"), "export.default_output_dir"),
        edition_strip_policy=_expect_optional_str(raw.get("edition_strip_policy"), "export.edition_strip_policy"),
        forbidden_suffixes=_expect_str_tuple(raw["forbidden_suffixes"], "export.forbidden_suffixes") if "forbidden_suffixes" in raw else (".pdb", ".xml"),
        forbidden_filenames=_expect_str_tuple(raw["forbidden_filenames"], "export.forbidden_filenames") if "forbidden_filenames" in raw else ("steam_appid.txt", "art_manifest.json"),
        forbidden_rel_suffixes=_expect_str_tuple(raw["forbidden_rel_suffixes"], "export.forbidden_rel_suffixes") if "forbidden_rel_suffixes" in raw else ("assets/source.md",),
        verify_clean_output=_expect_bool(raw.get("verify_clean_output", True), "export.verify_clean_output"),
        release_restore_runtimes=_expect_str_tuple(raw["release_restore_runtimes"], "export.release_restore_runtimes") if "release_restore_runtimes" in raw else ("win-x64", "linux-x64"),
    )


def _parse_release(raw: Mapping[str, Any]) -> ReleaseConfig:
    allowed = {"pre_1_0", "tag_prefix", "provider", "baseline", "release_mode"}
    _reject_unknown_keys(raw, allowed, "release")
    provider = _expect_str(raw.get("provider", "github"), "release.provider")
    if provider not in _RELEASE_PROVIDERS:
        raise ConfigError(f"'release.provider' must be one of {sorted(_RELEASE_PROVIDERS)} (got {provider!r}).")
    release_mode = _expect_str(raw.get("release_mode", "auto"), "release.release_mode")
    if release_mode not in _RELEASE_MODES:
        raise ConfigError(f"'release.release_mode' must be one of {sorted(_RELEASE_MODES)} (got {release_mode!r}).")
    return ReleaseConfig(
        pre_1_0=_expect_bool(raw.get("pre_1_0", True), "release.pre_1_0"),
        tag_prefix=_expect_str(raw.get("tag_prefix", "v"), "release.tag_prefix"),
        provider=provider,
        baseline=_expect_optional_str(raw.get("baseline"), "release.baseline"),
        release_mode=release_mode,
    )


def parse_config_dict(
    data: Mapping[str, Any],
    *,
    root: Path,
    config_path: Path | None = None,
) -> GameToolsConfig:
    """Validate a parsed ``game_tools.toml`` mapping and construct a typed ``GameToolsConfig``."""
    _reject_unknown_keys(data, {"project", "paths", "gates", "export", "release"}, "root")
    if "project" not in data:
        raise ConfigError("game_tools.toml requires a [project] section.")
    project = _parse_project(_expect_table(data["project"], "project"))
    paths = _parse_paths(_expect_table(data.get("paths", {}), "paths"), project)
    gates = _parse_gates(_expect_table(data.get("gates", {}), "gates"))
    export_cfg = _parse_export(_expect_table(data.get("export", {}), "export"))
    release_cfg = _parse_release(_expect_table(data.get("release", {}), "release"))
    return GameToolsConfig(
        root=root.resolve(),
        config_path=config_path.resolve() if config_path is not None else None,
        project=project,
        paths=paths,
        gates=gates,
        export=export_cfg,
        release=release_cfg,
    )


def load_config(
    config_path: Path | None = None,
    *,
    start_dir: Path | None = None,
    root_override: Path | None = None,
) -> GameToolsConfig:
    """Discover, read, and strictly validate ``game_tools.toml``."""
    resolved_path = discover_config_path(start_dir=start_dir, explicit_path=config_path)
    try:
        raw = tomllib.loads(resolved_path.read_text(encoding="utf-8"))
    except (OSError, tomllib.TOMLDecodeError) as exc:
        raise ConfigError(f"Failed to parse {resolved_path}: {exc}") from exc
    root = root_override.expanduser().resolve() if root_override is not None else resolved_path.parent.resolve()
    return parse_config_dict(raw, root=root, config_path=resolved_path)
