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
    CheckConfig,
    ConfigError,
    DocsGateSectionConfig,
    ExportConfig,
    ExportHygieneGateConfig,
    ExtraGateConfig,
    FileSizeGateConfig,
    FontGlyphsGateConfig,
    GameToolsConfig,
    GatesConfig,
    L10nHygieneGateConfig,
    LocalizationGateConfig,
    PathsConfig,
    ProjectConfig,
    ReleaseConfig,
    SuiteConfig,
    UiChromeConfig,
    UiLayoutConfig,
    UiThemeConfig,
)
from .docs_gate import (
    DEFAULT_ENTRYPOINT_DOCS,
    DEFAULT_REPO_PATH_PREFIXES,
    DEFAULT_SKIP_DIR_SEGMENTS,
    DocsSsotRule,
    _normalize_skip_dir_segments,
)
from .localization_hygiene import BannedPatternRule
from .quality import DEFAULT_LIMITS, EXCLUDED_PREFIXES
from .ui_chrome_gate import NineSliceAssetSpec

__all__ = [
    "AudioConfig",
    "BannedPatternRule",
    "CONFIG_FILENAME",
    "CheckConfig",
    "ConfigError",
    "DocsGateSectionConfig",
    "DocsSsotRule",
    "ExportConfig",
    "ExportHygieneGateConfig",
    "ExtraGateConfig",
    "FileSizeGateConfig",
    "FontGlyphsGateConfig",
    "GameToolsConfig",
    "GatesConfig",
    "L10nHygieneGateConfig",
    "LocalizationGateConfig",
    "PathsConfig",
    "ProjectConfig",
    "ReleaseConfig",
    "SuiteConfig",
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


def _parse_docs_ssot_rules(raw: Any) -> tuple[DocsSsotRule, ...]:
    if not isinstance(raw, list):
        raise ConfigError("'gates.docs.ssot' must be an array of tables ([[gates.docs.ssot]]).")
    allowed = {"name", "source", "targets", "pattern", "json_path", "xml_tag", "doc_pattern", "use_regex"}
    rules: list[DocsSsotRule] = []
    for idx, item in enumerate(raw):
        label = f"gates.docs.ssot[{idx}]"
        tbl = _expect_table(item, label)
        _reject_unknown_keys(tbl, allowed, label)
        for req in ("name", "source", "targets"):
            if req not in tbl:
                raise ConfigError(f"{label} requires '{req}'.")
        pattern = _expect_str(tbl["pattern"], f"{label}.pattern", allow_empty=True) if "pattern" in tbl else ""
        json_path = _expect_optional_str(tbl.get("json_path"), f"{label}.json_path")
        xml_tag = _expect_optional_str(tbl.get("xml_tag"), f"{label}.xml_tag")
        if not (pattern or json_path or xml_tag):
            raise ConfigError(f"{label} requires one of 'pattern', 'json_path', or 'xml_tag'.")
        rules.append(
            DocsSsotRule(
                name=_expect_str(tbl["name"], f"{label}.name"),
                source=_expect_str(tbl["source"], f"{label}.source"),
                targets=_expect_str_tuple(tbl["targets"], f"{label}.targets", allow_single_str=True),
                pattern=pattern,
                json_path=json_path,
                xml_tag=xml_tag,
                doc_pattern=_expect_str(tbl.get("doc_pattern", "{value}"), f"{label}.doc_pattern"),
                use_regex=_expect_bool(tbl.get("use_regex", False), f"{label}.use_regex"),
            )
        )
    return tuple(rules)


def _expect_raw_str(value: Any, label: str, *, allow_empty: bool = False) -> str:
    if not isinstance(value, str):
        raise ConfigError(f"'{label}' must be a string.")
    if not allow_empty and not value:
        raise ConfigError(f"'{label}' must be a non-empty string.")
    return value


def _parse_banned_patterns(raw: Any) -> tuple[BannedPatternRule, ...]:
    rules: list[BannedPatternRule] = []
    allowed = {"name", "pattern", "locales", "domains", "ignore_case", "message"}
    if isinstance(raw, list):
        for idx, item in enumerate(raw):
            label = f"gates.l10n_hygiene.banned_patterns[{idx}]"
            tbl = _expect_table(item, label)
            _reject_unknown_keys(tbl, allowed, label)
            if "pattern" not in tbl:
                raise ConfigError(f"{label} requires 'pattern'.")
            name = _expect_str(tbl.get("name", f"rule-{idx + 1}"), f"{label}.name")
            pattern = _expect_raw_str(tbl["pattern"], f"{label}.pattern")
            try:
                re.compile(pattern)
            except re.error as exc:
                raise ConfigError(f"{label}.pattern is invalid regex: {exc}") from exc
            rules.append(BannedPatternRule(
                name=name,
                pattern=pattern,
                locales=_expect_str_tuple(tbl["locales"], f"{label}.locales", allow_single_str=True) if "locales" in tbl else (),
                domains=_expect_str_tuple(tbl["domains"], f"{label}.domains", allow_single_str=True) if "domains" in tbl else (),
                ignore_case=_expect_bool(tbl.get("ignore_case", False), f"{label}.ignore_case"),
                message=_expect_str(tbl.get("message", ""), f"{label}.message", allow_empty=True),
            ))
        return tuple(rules)
    if isinstance(raw, Mapping):
        for rule_key, val in raw.items():
            name = _expect_str(rule_key, "gates.l10n_hygiene.banned_patterns key")
            label = f"gates.l10n_hygiene.banned_patterns.{name}"
            if isinstance(val, str):
                pattern = _expect_raw_str(val, label)
                try:
                    re.compile(pattern)
                except re.error as exc:
                    raise ConfigError(f"{label} is invalid regex: {exc}") from exc
                rules.append(BannedPatternRule(name=name, pattern=pattern))
            elif isinstance(val, Mapping):
                _reject_unknown_keys(val, allowed - {"name"}, label)
                if "pattern" not in val:
                    raise ConfigError(f"{label} requires 'pattern'.")
                pattern = _expect_raw_str(val["pattern"], f"{label}.pattern")
                try:
                    re.compile(pattern)
                except re.error as exc:
                    raise ConfigError(f"{label}.pattern is invalid regex: {exc}") from exc
                rules.append(BannedPatternRule(
                    name=name,
                    pattern=pattern,
                    locales=_expect_str_tuple(val["locales"], f"{label}.locales", allow_single_str=True) if "locales" in val else (),
                    domains=_expect_str_tuple(val["domains"], f"{label}.domains", allow_single_str=True) if "domains" in val else (),
                    ignore_case=_expect_bool(val.get("ignore_case", False), f"{label}.ignore_case"),
                    message=_expect_str(val.get("message", ""), f"{label}.message", allow_empty=True),
                ))
            else:
                raise ConfigError(f"{label} must be a regex string or table.")
        return tuple(rules)
    raise ConfigError("'gates.l10n_hygiene.banned_patterns' must be a list of tables or a table.")


def _parse_int_tuple(value: Any, label: str, *, min_value: int = 1) -> tuple[int, ...]:
    if not isinstance(value, list):
        raise ConfigError(f"'{label}' must be a list of integers.")
    return tuple(_expect_int(item, f"{label}[{idx}]", min_value=min_value) for idx, item in enumerate(value))


def _parse_font_stacks(raw: Any) -> tuple[tuple[str, ...], ...]:
    if not isinstance(raw, list):
        raise ConfigError("'gates.font_glyphs.font_stacks' must be a list of lists of font paths.")
    stacks: list[tuple[str, ...]] = []
    for idx, item in enumerate(raw):
        stack = _expect_str_tuple(item, f"gates.font_glyphs.font_stacks[{idx}]", allow_single_str=True)
        if not stack:
            raise ConfigError(f"'gates.font_glyphs.font_stacks[{idx}]' must not be empty.")
        stacks.append(stack)
    return tuple(stacks)


def _parse_gates(raw: Mapping[str, Any]) -> GatesConfig:
    allowed = {
        "file_size", "localization", "l10n_hygiene", "ui_theme", "ui_chrome",
        "ui_layout", "audio", "font_glyphs", "export_hygiene", "docs",
        "python_tests", "extra",
    }
    _reject_unknown_keys(raw, allowed, "gates")

    loc_en, loc_tbl = _unpack_gate_section(raw, "localization", default_enabled=True)
    _reject_unknown_keys(
        loc_tbl,
        {"enabled", "manifest", "ref_check", "ref_config", "call_heads", "check_unused_keys", "extra_scan_dirs", "scan_scene_and_yaml"},
        "gates.localization",
    )

    hyg_en, hyg_tbl = _unpack_gate_section(raw, "l10n_hygiene", default_enabled=False)
    _reject_unknown_keys(
        hyg_tbl,
        {
            "enabled", "source_dirs", "manifest", "han_only", "allow_key_prefixes",
            "extra_rules", "check_orphan_po_keys", "dynamic_key_patterns",
            "check_hardcoded_cjk", "allowed_cjk_literals", "excluded_cjk_prefixes",
            "cjk_bridge_files", "scan_scene_and_yaml_for_orphans", "banned_patterns",
        },
        "gates.l10n_hygiene",
    )

    th_en, th_tbl = _unpack_gate_section(raw, "ui_theme", default_enabled=False)
    _reject_unknown_keys(
        th_tbl,
        {
            "enabled", "scene_dirs", "theme_files", "max_inline_overrides", "min_font_size",
            "allowlist", "disabled_rules", "extra_rules", "source_dirs", "tokens_file",
            "tokens_files", "theme_facade_files", "style_facade_files", "forbid_inline_colors",
            "color_allowlist", "color_allowlist_prefixes", "color_denylist",
            "check_cs_variations", "forbid_reduced_motion_false",
            "require_empty_panel_variation", "required_variations",
            "forbid_system_font", "forbid_nested_font_variation",
            "check_cjk_ttf_import_determinism", "font_import_dirs",
            "required_font_import_params", "min_bbcode_font_size_px",
            "min_canvas_draw_string_font_size_px",
        },
        "gates.ui_theme",
    )
    required_font_import_params: dict[str, str] = {}
    if "required_font_import_params" in th_tbl:
        for k, v in _expect_table(th_tbl["required_font_import_params"], "gates.ui_theme.required_font_import_params").items():
            required_font_import_params[_expect_str(k, "gates.ui_theme.required_font_import_params key")] = _expect_str(
                v, f"gates.ui_theme.required_font_import_params.{k}"
            )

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
            "extra_rules",
            "check_button_state_parity",
            "parity_theme_files",
            "button_variations",
            "min_scroll_right_padding",
            "forbid_flat_button_overrides",
            "source_dirs",
            "flat_button_allowlist",
            "min_edge_visibility_delta",
            "max_symmetry_diff",
            "min_ornament_clearance_px",
            "ornament_luma_delta_threshold",
            "min_stylebox_border_width",
            "check_png_import_no_mipmaps",
            "png_import_dirs",
        },
        "gates.ui_chrome",
    )

    lay_en, lay_tbl = _unpack_gate_section(raw, "ui_layout", default_enabled=False)
    _reject_unknown_keys(
        lay_tbl,
        {
            "enabled", "scene_dirs", "source_dirs", "max_min_width", "max_min_height",
            "max_unwrapped_chars", "extra_rules", "check_modal_input_guards",
            "modal_show_methods", "modal_signature_files", "modal_ticking_tokens",
            "escape_handler_excluded_prefixes", "escape_handler_allowlist",
            "escape_consumed_patterns", "min_cs_scroll_inner_right_padding",
            "forbid_raw_create_tween", "tween_facade_files",
            "forbid_raw_collapsible_clip_host", "collapsible_host_allowlist",
        },
        "gates.ui_layout",
    )

    aud_en, aud_tbl = _unpack_gate_section(raw, "audio", default_enabled=False)
    _reject_unknown_keys(
        aud_tbl,
        {
            "enabled", "audio_dirs", "manifest_path", "flag_orphans", "max_file_size_bytes", "extra_rules",
            "check_spectral_quality", "min_spectral_centroid_hz", "max_spectral_centroid_hz",
            "max_narrowband_ratio", "max_tail_click_delta", "max_loop_seam_rms_diff",
            "loop_path_patterns", "sha256_ledger_path", "require_all_in_ledger",
            "check_ffmpeg_lufs", "ffmpeg_bin", "lufs_target_extensions",
            "min_integrated_lufs", "max_integrated_lufs", "max_true_peak_dbtp",
            "ffmpeg_missing_behavior",
            "max_onset_ms", "onset_threshold_ratio", "onset_threshold_dbfs", "onset_skip_patterns",
            "check_variant_consistency", "max_variant_centroid_ratio", "max_variant_band_l1",
            "max_variant_rms_spread_db",
        },
        "gates.audio",
    )
    ffmpeg_missing_behavior = _expect_str(
        aud_tbl.get("ffmpeg_missing_behavior", "skip"), "gates.audio.ffmpeg_missing_behavior"
    )
    if ffmpeg_missing_behavior not in ("skip", "error"):
        raise ConfigError(
            f"'gates.audio.ffmpeg_missing_behavior' must be 'skip' or 'error' (got {ffmpeg_missing_behavior!r})."
        )

    fg_en, fg_tbl = _unpack_gate_section(raw, "font_glyphs", default_enabled=False)
    _reject_unknown_keys(fg_tbl, {"enabled", "font_stacks", "locale_dir", "reject_emoji"}, "gates.font_glyphs")

    eh_en, eh_tbl = _unpack_gate_section(raw, "export_hygiene", default_enabled=False)
    _reject_unknown_keys(
        eh_tbl,
        {
            "enabled", "presets_path", "required_presets", "required_exclude_tokens",
            "forbid_console_wrapper", "require_company_and_copyright", "artifact_dirs",
            "pck_paths", "forbidden_pck_markers", "forbidden_pck_path_patterns",
            "scan_artifact_pcks", "check_brand_icons", "ico_paths",
            "required_ico_sizes", "require_project_godot_icons", "forbid_default_icon_svg",
        },
        "gates.export_hygiene",
    )

    doc_en, doc_tbl = _unpack_gate_section(raw, "docs", default_enabled=False)
    _reject_unknown_keys(
        doc_tbl,
        {
            "enabled", "agents_file", "docs_dir", "archive_dir", "skills_dir",
            "entrypoint_docs", "repo_path_prefixes", "max_total_bytes",
            "max_handwritten_bytes", "max_lines", "max_nested_agents_bytes",
            "max_nested_agents_lines", "companion_files", "max_line_chars",
            "max_paragraph_chars", "max_binary_file_bytes", "archive_banner_marker",
            "ssot", "banned_stale_terms", "expected_gate_ranges",
            "check_ci_wheel_parity", "check_editorconfig_parity",
            "check_orphan_docs", "orphan_allowlist", "check_ai_index_offline",
            "fail_on_warnings", "disabled_rules", "skip_dir_segments",
        },
        "gates.docs",
    )
    expected_gate_ranges: dict[str, str] = {}
    if "expected_gate_ranges" in doc_tbl:
        for k, v in _expect_table(doc_tbl["expected_gate_ranges"], "gates.docs.expected_gate_ranges").items():
            expected_gate_ranges[_expect_str(k, "gates.docs.expected_gate_ranges key")] = _expect_str(
                v, f"gates.docs.expected_gate_ranges.{k}"
            )
    companion_files: dict[str, int] = {}
    if "companion_files" in doc_tbl:
        for k, v in _expect_table(doc_tbl["companion_files"], "gates.docs.companion_files").items():
            companion_files[_expect_str(k, "gates.docs.companion_files key")] = _expect_int(
                v, f"gates.docs.companion_files.{k}", min_value=1
            )

    return GatesConfig(
        file_size=_parse_file_size_gate(raw),
        localization=LocalizationGateConfig(
            enabled=loc_en,
            manifest=_expect_optional_str(loc_tbl.get("manifest"), "gates.localization.manifest"),
            ref_check=_expect_bool(loc_tbl.get("ref_check", True), "gates.localization.ref_check"),
            ref_config=_expect_optional_str(loc_tbl.get("ref_config"), "gates.localization.ref_config"),
            call_heads=_expect_str_tuple(loc_tbl["call_heads"], "gates.localization.call_heads") if "call_heads" in loc_tbl else (),
            check_unused_keys=_expect_bool(loc_tbl.get("check_unused_keys", False), "gates.localization.check_unused_keys"),
            extra_scan_dirs=_expect_str_tuple(loc_tbl["extra_scan_dirs"], "gates.localization.extra_scan_dirs", allow_single_str=True) if "extra_scan_dirs" in loc_tbl else (),
            scan_scene_and_yaml=_expect_bool(loc_tbl.get("scan_scene_and_yaml", True), "gates.localization.scan_scene_and_yaml"),
        ),
        l10n_hygiene=L10nHygieneGateConfig(
            enabled=hyg_en,
            source_dirs=_expect_str_tuple(hyg_tbl["source_dirs"], "gates.l10n_hygiene.source_dirs", allow_single_str=True) if "source_dirs" in hyg_tbl else (),
            manifest=_expect_optional_str(hyg_tbl.get("manifest"), "gates.l10n_hygiene.manifest"),
            han_only=_expect_bool(hyg_tbl.get("han_only", False), "gates.l10n_hygiene.han_only"),
            allow_key_prefixes=_expect_str_tuple(hyg_tbl["allow_key_prefixes"], "gates.l10n_hygiene.allow_key_prefixes") if "allow_key_prefixes" in hyg_tbl else (),
            extra_rules=_expect_str_tuple(hyg_tbl["extra_rules"], "gates.l10n_hygiene.extra_rules", allow_single_str=True) if "extra_rules" in hyg_tbl else (),
            check_orphan_po_keys=_expect_bool(hyg_tbl.get("check_orphan_po_keys", False), "gates.l10n_hygiene.check_orphan_po_keys"),
            dynamic_key_patterns=_expect_str_tuple(hyg_tbl["dynamic_key_patterns"], "gates.l10n_hygiene.dynamic_key_patterns") if "dynamic_key_patterns" in hyg_tbl else (),
            check_hardcoded_cjk=_expect_bool(hyg_tbl.get("check_hardcoded_cjk", False), "gates.l10n_hygiene.check_hardcoded_cjk"),
            allowed_cjk_literals=_expect_str_tuple(hyg_tbl["allowed_cjk_literals"], "gates.l10n_hygiene.allowed_cjk_literals") if "allowed_cjk_literals" in hyg_tbl else (),
            excluded_cjk_prefixes=_expect_str_tuple(hyg_tbl["excluded_cjk_prefixes"], "gates.l10n_hygiene.excluded_cjk_prefixes") if "excluded_cjk_prefixes" in hyg_tbl else (),
            cjk_bridge_files=_expect_str_tuple(hyg_tbl["cjk_bridge_files"], "gates.l10n_hygiene.cjk_bridge_files") if "cjk_bridge_files" in hyg_tbl else (),
            scan_scene_and_yaml_for_orphans=_expect_bool(hyg_tbl.get("scan_scene_and_yaml_for_orphans", True), "gates.l10n_hygiene.scan_scene_and_yaml_for_orphans"),
            banned_patterns=_parse_banned_patterns(hyg_tbl["banned_patterns"]) if "banned_patterns" in hyg_tbl else (),
        ),
        ui_theme=UiThemeConfig(
            enabled=th_en,
            scene_dirs=_expect_str_tuple(th_tbl["scene_dirs"], "gates.ui_theme.scene_dirs", allow_single_str=True) if "scene_dirs" in th_tbl else (),
            theme_files=_expect_str_tuple(th_tbl["theme_files"], "gates.ui_theme.theme_files", allow_single_str=True) if "theme_files" in th_tbl else (),
            max_inline_overrides=_expect_int(th_tbl.get("max_inline_overrides", 0), "gates.ui_theme.max_inline_overrides", min_value=-1),
            min_font_size=_expect_int(th_tbl.get("min_font_size", 12), "gates.ui_theme.min_font_size", min_value=1),
            allowlist=_expect_str_tuple(th_tbl["allowlist"], "gates.ui_theme.allowlist") if "allowlist" in th_tbl else (),
            disabled_rules=_expect_str_tuple(th_tbl["disabled_rules"], "gates.ui_theme.disabled_rules") if "disabled_rules" in th_tbl else (),
            extra_rules=_expect_str_tuple(th_tbl["extra_rules"], "gates.ui_theme.extra_rules", allow_single_str=True) if "extra_rules" in th_tbl else (),
            source_dirs=_expect_str_tuple(th_tbl["source_dirs"], "gates.ui_theme.source_dirs", allow_single_str=True) if "source_dirs" in th_tbl else (),
            tokens_file=_expect_optional_str(th_tbl.get("tokens_file"), "gates.ui_theme.tokens_file"),
            tokens_files=_expect_str_tuple(th_tbl["tokens_files"], "gates.ui_theme.tokens_files", allow_single_str=True) if "tokens_files" in th_tbl else (),
            theme_facade_files=_expect_str_tuple(th_tbl["theme_facade_files"], "gates.ui_theme.theme_facade_files", allow_single_str=True) if "theme_facade_files" in th_tbl else (),
            style_facade_files=_expect_str_tuple(th_tbl["style_facade_files"], "gates.ui_theme.style_facade_files", allow_single_str=True) if "style_facade_files" in th_tbl else (),
            forbid_inline_colors=_expect_bool(th_tbl.get("forbid_inline_colors", False), "gates.ui_theme.forbid_inline_colors"),
            color_allowlist=_expect_str_tuple(th_tbl["color_allowlist"], "gates.ui_theme.color_allowlist") if "color_allowlist" in th_tbl else (),
            color_allowlist_prefixes=_expect_str_tuple(th_tbl["color_allowlist_prefixes"], "gates.ui_theme.color_allowlist_prefixes") if "color_allowlist_prefixes" in th_tbl else (),
            color_denylist=_expect_str_tuple(th_tbl["color_denylist"], "gates.ui_theme.color_denylist") if "color_denylist" in th_tbl else (),
            check_cs_variations=_expect_bool(th_tbl.get("check_cs_variations", False), "gates.ui_theme.check_cs_variations"),
            forbid_reduced_motion_false=_expect_bool(th_tbl.get("forbid_reduced_motion_false", False), "gates.ui_theme.forbid_reduced_motion_false"),
            require_empty_panel_variation=_expect_bool(th_tbl.get("require_empty_panel_variation", False), "gates.ui_theme.require_empty_panel_variation"),
            required_variations=_expect_str_tuple(th_tbl["required_variations"], "gates.ui_theme.required_variations") if "required_variations" in th_tbl else (),
            forbid_system_font=_expect_bool(th_tbl.get("forbid_system_font", False), "gates.ui_theme.forbid_system_font"),
            forbid_nested_font_variation=_expect_bool(th_tbl.get("forbid_nested_font_variation", False), "gates.ui_theme.forbid_nested_font_variation"),
            check_cjk_ttf_import_determinism=_expect_bool(th_tbl.get("check_cjk_ttf_import_determinism", False), "gates.ui_theme.check_cjk_ttf_import_determinism"),
            font_import_dirs=_expect_str_tuple(th_tbl["font_import_dirs"], "gates.ui_theme.font_import_dirs", allow_single_str=True) if "font_import_dirs" in th_tbl else (),
            required_font_import_params=required_font_import_params,
            min_bbcode_font_size_px=_expect_int(th_tbl["min_bbcode_font_size_px"], "gates.ui_theme.min_bbcode_font_size_px", min_value=1) if "min_bbcode_font_size_px" in th_tbl else None,
            min_canvas_draw_string_font_size_px=_expect_int(th_tbl["min_canvas_draw_string_font_size_px"], "gates.ui_theme.min_canvas_draw_string_font_size_px", min_value=1) if "min_canvas_draw_string_font_size_px" in th_tbl else None,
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
            extra_rules=_expect_str_tuple(ch_tbl["extra_rules"], "gates.ui_chrome.extra_rules", allow_single_str=True) if "extra_rules" in ch_tbl else (),
            check_button_state_parity=_expect_bool(ch_tbl.get("check_button_state_parity", False), "gates.ui_chrome.check_button_state_parity"),
            parity_theme_files=_expect_str_tuple(ch_tbl["parity_theme_files"], "gates.ui_chrome.parity_theme_files", allow_single_str=True) if "parity_theme_files" in ch_tbl else (),
            button_variations=_expect_str_tuple(ch_tbl["button_variations"], "gates.ui_chrome.button_variations") if "button_variations" in ch_tbl else (),
            min_scroll_right_padding=_expect_float(ch_tbl["min_scroll_right_padding"], "gates.ui_chrome.min_scroll_right_padding", min_value=0.0) if "min_scroll_right_padding" in ch_tbl else None,
            forbid_flat_button_overrides=_expect_bool(ch_tbl.get("forbid_flat_button_overrides", False), "gates.ui_chrome.forbid_flat_button_overrides"),
            source_dirs=_expect_str_tuple(ch_tbl["source_dirs"], "gates.ui_chrome.source_dirs", allow_single_str=True) if "source_dirs" in ch_tbl else (),
            flat_button_allowlist=_expect_str_tuple(ch_tbl["flat_button_allowlist"], "gates.ui_chrome.flat_button_allowlist") if "flat_button_allowlist" in ch_tbl else (),
            min_edge_visibility_delta=_expect_float(ch_tbl["min_edge_visibility_delta"], "gates.ui_chrome.min_edge_visibility_delta", min_value=0.0) if "min_edge_visibility_delta" in ch_tbl else None,
            max_symmetry_diff=_expect_float(ch_tbl["max_symmetry_diff"], "gates.ui_chrome.max_symmetry_diff", min_value=0.0) if "max_symmetry_diff" in ch_tbl else None,
            min_ornament_clearance_px=_expect_int(ch_tbl["min_ornament_clearance_px"], "gates.ui_chrome.min_ornament_clearance_px", min_value=0) if "min_ornament_clearance_px" in ch_tbl else None,
            ornament_luma_delta_threshold=_expect_float(ch_tbl.get("ornament_luma_delta_threshold", 24.0), "gates.ui_chrome.ornament_luma_delta_threshold", min_value=0.0),
            min_stylebox_border_width=_expect_float(ch_tbl["min_stylebox_border_width"], "gates.ui_chrome.min_stylebox_border_width", min_value=0.0) if "min_stylebox_border_width" in ch_tbl else None,
            check_png_import_no_mipmaps=_expect_bool(ch_tbl.get("check_png_import_no_mipmaps", False), "gates.ui_chrome.check_png_import_no_mipmaps"),
            png_import_dirs=_expect_str_tuple(ch_tbl["png_import_dirs"], "gates.ui_chrome.png_import_dirs", allow_single_str=True) if "png_import_dirs" in ch_tbl else (),
        ),
        ui_layout=UiLayoutConfig(
            enabled=lay_en,
            scene_dirs=_expect_str_tuple(lay_tbl["scene_dirs"], "gates.ui_layout.scene_dirs", allow_single_str=True) if "scene_dirs" in lay_tbl else (),
            source_dirs=_expect_str_tuple(lay_tbl["source_dirs"], "gates.ui_layout.source_dirs", allow_single_str=True) if "source_dirs" in lay_tbl else (),
            max_min_width=_expect_float(lay_tbl.get("max_min_width", 1280.0), "gates.ui_layout.max_min_width", min_value=1.0),
            max_min_height=_expect_float(lay_tbl.get("max_min_height", 720.0), "gates.ui_layout.max_min_height", min_value=1.0),
            max_unwrapped_chars=_expect_int(lay_tbl.get("max_unwrapped_chars", 48), "gates.ui_layout.max_unwrapped_chars", min_value=1),
            extra_rules=_expect_str_tuple(lay_tbl["extra_rules"], "gates.ui_layout.extra_rules", allow_single_str=True) if "extra_rules" in lay_tbl else (),
            check_modal_input_guards=_expect_bool(lay_tbl.get("check_modal_input_guards", False), "gates.ui_layout.check_modal_input_guards"),
            modal_show_methods=_expect_str_tuple(lay_tbl["modal_show_methods"], "gates.ui_layout.modal_show_methods") if "modal_show_methods" in lay_tbl else ("ShowModalAnimated",),
            modal_signature_files=_expect_str_tuple(lay_tbl["modal_signature_files"], "gates.ui_layout.modal_signature_files") if "modal_signature_files" in lay_tbl else (),
            modal_ticking_tokens=_expect_str_tuple(lay_tbl["modal_ticking_tokens"], "gates.ui_layout.modal_ticking_tokens") if "modal_ticking_tokens" in lay_tbl else ("elapsed", "Elapsed", "Seconds", "Tick", "Rtt", "Ping"),
            escape_handler_excluded_prefixes=_expect_str_tuple(lay_tbl["escape_handler_excluded_prefixes"], "gates.ui_layout.escape_handler_excluded_prefixes") if "escape_handler_excluded_prefixes" in lay_tbl else (),
            escape_handler_allowlist=_expect_str_tuple(lay_tbl["escape_handler_allowlist"], "gates.ui_layout.escape_handler_allowlist") if "escape_handler_allowlist" in lay_tbl else (),
            escape_consumed_patterns=_expect_str_tuple(lay_tbl["escape_consumed_patterns"], "gates.ui_layout.escape_consumed_patterns") if "escape_consumed_patterns" in lay_tbl else ("SetInputAsHandled", "AcceptEvent"),
            min_cs_scroll_inner_right_padding=_expect_int(lay_tbl["min_cs_scroll_inner_right_padding"], "gates.ui_layout.min_cs_scroll_inner_right_padding", min_value=0) if "min_cs_scroll_inner_right_padding" in lay_tbl else None,
            forbid_raw_create_tween=_expect_bool(lay_tbl.get("forbid_raw_create_tween", False), "gates.ui_layout.forbid_raw_create_tween"),
            tween_facade_files=_expect_str_tuple(lay_tbl["tween_facade_files"], "gates.ui_layout.tween_facade_files", allow_single_str=True) if "tween_facade_files" in lay_tbl else (),
            forbid_raw_collapsible_clip_host=_expect_bool(lay_tbl.get("forbid_raw_collapsible_clip_host", False), "gates.ui_layout.forbid_raw_collapsible_clip_host"),
            collapsible_host_allowlist=_expect_str_tuple(lay_tbl["collapsible_host_allowlist"], "gates.ui_layout.collapsible_host_allowlist", allow_single_str=True) if "collapsible_host_allowlist" in lay_tbl else (),
        ),
        audio=AudioConfig(
            enabled=aud_en,
            audio_dirs=_expect_str_tuple(aud_tbl["audio_dirs"], "gates.audio.audio_dirs", allow_single_str=True) if "audio_dirs" in aud_tbl else (),
            manifest_path=_expect_optional_str(aud_tbl.get("manifest_path"), "gates.audio.manifest_path"),
            flag_orphans=_expect_bool(aud_tbl.get("flag_orphans", False), "gates.audio.flag_orphans"),
            max_file_size_bytes=_expect_int(aud_tbl["max_file_size_bytes"], "gates.audio.max_file_size_bytes", min_value=1) if "max_file_size_bytes" in aud_tbl else None,
            extra_rules=_expect_str_tuple(aud_tbl["extra_rules"], "gates.audio.extra_rules", allow_single_str=True) if "extra_rules" in aud_tbl else (),
            check_spectral_quality=_expect_bool(aud_tbl.get("check_spectral_quality", False), "gates.audio.check_spectral_quality"),
            min_spectral_centroid_hz=_expect_float(aud_tbl["min_spectral_centroid_hz"], "gates.audio.min_spectral_centroid_hz", min_value=0.0) if "min_spectral_centroid_hz" in aud_tbl else None,
            max_spectral_centroid_hz=_expect_float(aud_tbl["max_spectral_centroid_hz"], "gates.audio.max_spectral_centroid_hz", min_value=0.0) if "max_spectral_centroid_hz" in aud_tbl else None,
            max_narrowband_ratio=_expect_float(aud_tbl["max_narrowband_ratio"], "gates.audio.max_narrowband_ratio", min_value=0.0) if "max_narrowband_ratio" in aud_tbl else None,
            max_tail_click_delta=_expect_float(aud_tbl["max_tail_click_delta"], "gates.audio.max_tail_click_delta", min_value=0.0) if "max_tail_click_delta" in aud_tbl else None,
            max_loop_seam_rms_diff=_expect_float(aud_tbl["max_loop_seam_rms_diff"], "gates.audio.max_loop_seam_rms_diff", min_value=0.0) if "max_loop_seam_rms_diff" in aud_tbl else None,
            loop_path_patterns=_expect_str_tuple(aud_tbl["loop_path_patterns"], "gates.audio.loop_path_patterns") if "loop_path_patterns" in aud_tbl else (),
            sha256_ledger_path=_expect_optional_str(aud_tbl.get("sha256_ledger_path"), "gates.audio.sha256_ledger_path"),
            require_all_in_ledger=_expect_bool(aud_tbl.get("require_all_in_ledger", False), "gates.audio.require_all_in_ledger"),
            check_ffmpeg_lufs=_expect_bool(aud_tbl.get("check_ffmpeg_lufs", False), "gates.audio.check_ffmpeg_lufs"),
            ffmpeg_bin=_expect_str(aud_tbl.get("ffmpeg_bin", "ffmpeg"), "gates.audio.ffmpeg_bin"),
            lufs_target_extensions=_expect_str_tuple(aud_tbl["lufs_target_extensions"], "gates.audio.lufs_target_extensions") if "lufs_target_extensions" in aud_tbl else (".ogg", ".wav", ".mp3"),
            min_integrated_lufs=_expect_float(aud_tbl["min_integrated_lufs"], "gates.audio.min_integrated_lufs") if "min_integrated_lufs" in aud_tbl else None,
            max_integrated_lufs=_expect_float(aud_tbl["max_integrated_lufs"], "gates.audio.max_integrated_lufs") if "max_integrated_lufs" in aud_tbl else None,
            max_true_peak_dbtp=_expect_float(aud_tbl["max_true_peak_dbtp"], "gates.audio.max_true_peak_dbtp") if "max_true_peak_dbtp" in aud_tbl else None,
            ffmpeg_missing_behavior=ffmpeg_missing_behavior,
            max_onset_ms=_expect_float(aud_tbl["max_onset_ms"], "gates.audio.max_onset_ms", min_value=0.0) if "max_onset_ms" in aud_tbl else None,
            onset_threshold_ratio=_expect_float(aud_tbl.get("onset_threshold_ratio", 0.05), "gates.audio.onset_threshold_ratio", min_value=0.0),
            onset_threshold_dbfs=_expect_float(aud_tbl["onset_threshold_dbfs"], "gates.audio.onset_threshold_dbfs") if "onset_threshold_dbfs" in aud_tbl else None,
            onset_skip_patterns=_expect_str_tuple(aud_tbl["onset_skip_patterns"], "gates.audio.onset_skip_patterns", allow_single_str=True) if "onset_skip_patterns" in aud_tbl else (),
            check_variant_consistency=_expect_bool(aud_tbl.get("check_variant_consistency", False), "gates.audio.check_variant_consistency"),
            max_variant_centroid_ratio=_expect_float(aud_tbl["max_variant_centroid_ratio"], "gates.audio.max_variant_centroid_ratio", min_value=0.0) if "max_variant_centroid_ratio" in aud_tbl else 2.0,
            max_variant_band_l1=_expect_float(aud_tbl["max_variant_band_l1"], "gates.audio.max_variant_band_l1", min_value=0.0) if "max_variant_band_l1" in aud_tbl else 0.6,
            max_variant_rms_spread_db=_expect_float(aud_tbl["max_variant_rms_spread_db"], "gates.audio.max_variant_rms_spread_db", min_value=0.0) if "max_variant_rms_spread_db" in aud_tbl else 6.0,
        ),
        python_tests=_expect_bool(raw.get("python_tests", True), "gates.python_tests"),
        extra=_parse_extra_gates(raw),
        font_glyphs=FontGlyphsGateConfig(
            enabled=fg_en,
            font_stacks=_parse_font_stacks(fg_tbl["font_stacks"]) if "font_stacks" in fg_tbl else (),
            locale_dir=_expect_optional_str(fg_tbl.get("locale_dir"), "gates.font_glyphs.locale_dir"),
            reject_emoji=_expect_bool(fg_tbl.get("reject_emoji", True), "gates.font_glyphs.reject_emoji"),
        ),
        export_hygiene=ExportHygieneGateConfig(
            enabled=eh_en,
            presets_path=_expect_optional_str(eh_tbl.get("presets_path"), "gates.export_hygiene.presets_path"),
            required_presets=_expect_str_tuple(eh_tbl["required_presets"], "gates.export_hygiene.required_presets") if "required_presets" in eh_tbl else (),
            required_exclude_tokens=_expect_str_tuple(eh_tbl["required_exclude_tokens"], "gates.export_hygiene.required_exclude_tokens") if "required_exclude_tokens" in eh_tbl else (),
            forbid_console_wrapper=_expect_bool(eh_tbl.get("forbid_console_wrapper", False), "gates.export_hygiene.forbid_console_wrapper"),
            require_company_and_copyright=_expect_bool(eh_tbl.get("require_company_and_copyright", False), "gates.export_hygiene.require_company_and_copyright"),
            artifact_dirs=_expect_str_tuple(eh_tbl["artifact_dirs"], "gates.export_hygiene.artifact_dirs", allow_single_str=True) if "artifact_dirs" in eh_tbl else (),
            pck_paths=_expect_str_tuple(eh_tbl["pck_paths"], "gates.export_hygiene.pck_paths", allow_single_str=True) if "pck_paths" in eh_tbl else (),
            forbidden_pck_markers=_expect_str_tuple(eh_tbl["forbidden_pck_markers"], "gates.export_hygiene.forbidden_pck_markers") if "forbidden_pck_markers" in eh_tbl else (),
            forbidden_pck_path_patterns=_expect_str_tuple(eh_tbl["forbidden_pck_path_patterns"], "gates.export_hygiene.forbidden_pck_path_patterns") if "forbidden_pck_path_patterns" in eh_tbl else (),
            scan_artifact_pcks=_expect_bool(eh_tbl.get("scan_artifact_pcks", True), "gates.export_hygiene.scan_artifact_pcks"),
            check_brand_icons=_expect_bool(eh_tbl.get("check_brand_icons", False), "gates.export_hygiene.check_brand_icons"),
            ico_paths=_expect_str_tuple(eh_tbl["ico_paths"], "gates.export_hygiene.ico_paths", allow_single_str=True) if "ico_paths" in eh_tbl else (),
            required_ico_sizes=_parse_int_tuple(eh_tbl["required_ico_sizes"], "gates.export_hygiene.required_ico_sizes", min_value=1) if "required_ico_sizes" in eh_tbl else (16, 32, 48, 256),
            require_project_godot_icons=_expect_bool(eh_tbl.get("require_project_godot_icons", False), "gates.export_hygiene.require_project_godot_icons"),
            forbid_default_icon_svg=_expect_bool(eh_tbl.get("forbid_default_icon_svg", True), "gates.export_hygiene.forbid_default_icon_svg"),
        ),
        docs=DocsGateSectionConfig(
            enabled=doc_en,
            agents_file=_expect_str(doc_tbl.get("agents_file", "AGENTS.md"), "gates.docs.agents_file"),
            docs_dir=_expect_str(doc_tbl.get("docs_dir", "docs"), "gates.docs.docs_dir"),
            archive_dir=_expect_str(doc_tbl.get("archive_dir", "docs/archive"), "gates.docs.archive_dir", allow_empty=True),
            skills_dir=_expect_str(doc_tbl.get("skills_dir", ".agents/skills"), "gates.docs.skills_dir"),
            entrypoint_docs=_expect_str_tuple(doc_tbl["entrypoint_docs"], "gates.docs.entrypoint_docs") if "entrypoint_docs" in doc_tbl else DEFAULT_ENTRYPOINT_DOCS,
            repo_path_prefixes=_expect_str_tuple(doc_tbl["repo_path_prefixes"], "gates.docs.repo_path_prefixes") if "repo_path_prefixes" in doc_tbl else DEFAULT_REPO_PATH_PREFIXES,
            max_total_bytes=_expect_int(doc_tbl.get("max_total_bytes", 12288), "gates.docs.max_total_bytes", min_value=1),
            max_handwritten_bytes=_expect_int(doc_tbl.get("max_handwritten_bytes", 8192), "gates.docs.max_handwritten_bytes", min_value=1),
            max_lines=_expect_int(doc_tbl.get("max_lines", 0), "gates.docs.max_lines", min_value=0),
            max_nested_agents_bytes=_expect_int(doc_tbl.get("max_nested_agents_bytes", 0), "gates.docs.max_nested_agents_bytes", min_value=0),
            max_nested_agents_lines=_expect_int(doc_tbl.get("max_nested_agents_lines", 0), "gates.docs.max_nested_agents_lines", min_value=0),
            companion_files=companion_files,
            max_line_chars=_expect_int(doc_tbl.get("max_line_chars", 350), "gates.docs.max_line_chars", min_value=1),
            max_paragraph_chars=_expect_int(doc_tbl.get("max_paragraph_chars", 1600), "gates.docs.max_paragraph_chars", min_value=0),
            max_binary_file_bytes=_expect_int(doc_tbl.get("max_binary_file_bytes", 2 * 1024 * 1024), "gates.docs.max_binary_file_bytes", min_value=0),
            archive_banner_marker=_expect_str(doc_tbl.get("archive_banner_marker", ""), "gates.docs.archive_banner_marker", allow_empty=True),
            ssot=_parse_docs_ssot_rules(doc_tbl["ssot"]) if "ssot" in doc_tbl else (),
            banned_stale_terms=_expect_str_tuple(doc_tbl["banned_stale_terms"], "gates.docs.banned_stale_terms") if "banned_stale_terms" in doc_tbl else (),
            expected_gate_ranges=expected_gate_ranges,
            check_ci_wheel_parity=_expect_bool(doc_tbl.get("check_ci_wheel_parity", True), "gates.docs.check_ci_wheel_parity"),
            check_editorconfig_parity=_expect_bool(doc_tbl.get("check_editorconfig_parity", True), "gates.docs.check_editorconfig_parity"),
            check_orphan_docs=_expect_bool(doc_tbl.get("check_orphan_docs", True), "gates.docs.check_orphan_docs"),
            orphan_allowlist=_expect_str_tuple(doc_tbl["orphan_allowlist"], "gates.docs.orphan_allowlist") if "orphan_allowlist" in doc_tbl else (),
            check_ai_index_offline=_expect_bool(doc_tbl.get("check_ai_index_offline", True), "gates.docs.check_ai_index_offline"),
            fail_on_warnings=_expect_bool(doc_tbl.get("fail_on_warnings", False), "gates.docs.fail_on_warnings"),
            disabled_rules=_expect_str_tuple(doc_tbl["disabled_rules"], "gates.docs.disabled_rules") if "disabled_rules" in doc_tbl else (),
            skip_dir_segments=(
                _normalize_skip_dir_segments(
                    _expect_str_tuple(doc_tbl["skip_dir_segments"], "gates.docs.skip_dir_segments", allow_single_str=True)
                )
                if "skip_dir_segments" in doc_tbl
                else DEFAULT_SKIP_DIR_SEGMENTS
            ),
        ),
    )


def _parse_check(raw: Mapping[str, Any]) -> CheckConfig:
    allowed = {
        "parallel",
        "max_cpu",
        "fast_skip_steps",
        "skip_analyzers_on_debug_preflight",
        "verify_trx_executed",
    }
    _reject_unknown_keys(raw, allowed, "check")
    return CheckConfig(
        parallel=_expect_bool(raw.get("parallel", False), "check.parallel"),
        max_cpu=_expect_int(raw["max_cpu"], "check.max_cpu", min_value=1) if "max_cpu" in raw else None,
        fast_skip_steps=_expect_str_tuple(raw["fast_skip_steps"], "check.fast_skip_steps") if "fast_skip_steps" in raw else ("import", "smoke"),
        skip_analyzers_on_debug_preflight=_expect_bool(
            raw.get("skip_analyzers_on_debug_preflight", True),
            "check.skip_analyzers_on_debug_preflight",
        ),
        verify_trx_executed=_expect_bool(
            raw.get("verify_trx_executed", True),
            "check.verify_trx_executed",
        ),
    )


def _parse_export(raw: Mapping[str, Any]) -> ExportConfig:
    allowed = {
        "presets", "default_output_dir", "edition_strip_policy",
        "forbidden_suffixes", "forbidden_filenames", "forbidden_rel_suffixes",
        "verify_clean_output", "release_restore_runtimes",
        "windows_pe_icon", "windows_pe_icon_rcedit",
        "windows_pe_icon_on_missing", "windows_pe_icon_required_sizes",
    }
    _reject_unknown_keys(raw, allowed, "export")
    presets = {"win-x64": "Windows Desktop", "linux-x64": "Linux"}
    if "presets" in raw:
        presets = {
            _expect_str(k, "export.presets key"): _expect_str(v, f"export.presets.{k}")
            for k, v in _expect_table(raw["presets"], "export.presets").items()
        }
    on_missing = _expect_str(raw.get("windows_pe_icon_on_missing", "warn"), "export.windows_pe_icon_on_missing")
    if on_missing not in ("warn", "skip", "error"):
        raise ConfigError(
            f"'export.windows_pe_icon_on_missing' must be 'warn', 'skip', or 'error' (got {on_missing!r})."
        )
    return ExportConfig(
        presets=presets,
        default_output_dir=_expect_str(raw.get("default_output_dir", "artifacts/exports"), "export.default_output_dir"),
        edition_strip_policy=_expect_optional_str(raw.get("edition_strip_policy"), "export.edition_strip_policy"),
        forbidden_suffixes=_expect_str_tuple(raw["forbidden_suffixes"], "export.forbidden_suffixes") if "forbidden_suffixes" in raw else (".pdb", ".xml"),
        forbidden_filenames=_expect_str_tuple(raw["forbidden_filenames"], "export.forbidden_filenames") if "forbidden_filenames" in raw else ("steam_appid.txt", "art_manifest.json"),
        forbidden_rel_suffixes=_expect_str_tuple(raw["forbidden_rel_suffixes"], "export.forbidden_rel_suffixes") if "forbidden_rel_suffixes" in raw else ("assets/source.md",),
        verify_clean_output=_expect_bool(raw.get("verify_clean_output", True), "export.verify_clean_output"),
        release_restore_runtimes=_expect_str_tuple(raw["release_restore_runtimes"], "export.release_restore_runtimes") if "release_restore_runtimes" in raw else ("win-x64", "linux-x64"),
        windows_pe_icon=_expect_optional_str(raw.get("windows_pe_icon"), "export.windows_pe_icon"),
        windows_pe_icon_rcedit=_expect_str(raw.get("windows_pe_icon_rcedit", "rcedit"), "export.windows_pe_icon_rcedit"),
        windows_pe_icon_on_missing=on_missing,
        windows_pe_icon_required_sizes=(
            _parse_int_tuple(raw["windows_pe_icon_required_sizes"], "export.windows_pe_icon_required_sizes", min_value=1)
            if "windows_pe_icon_required_sizes" in raw
            else (16, 32, 48, 256)
        ),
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


def _parse_suites(raw: Mapping[str, Any]) -> dict[str, SuiteConfig]:
    suites: dict[str, SuiteConfig] = {}
    allowed = {
        "category", "filter", "project", "command", "configuration", "no_build",
        "env", "out_dir", "report_dir_env", "expected_files", "timeout",
        "verify_trx", "description",
    }
    for suite_key, suite_raw in raw.items():
        name = _expect_str(suite_key, "suites key")
        label = f"suites.{name}"
        tbl = _expect_table(suite_raw, label)
        _reject_unknown_keys(tbl, allowed, label)
        category = _expect_str(tbl.get("category", ""), f"{label}.category", allow_empty=True)
        filter_expr = _expect_str(tbl.get("filter", ""), f"{label}.filter", allow_empty=True)
        command = _expect_command_argv(tbl["command"], f"{label}.command") if "command" in tbl else ()
        if not (category or filter_expr or command):
            raise ConfigError(f"[{label}] requires at least one of 'category', 'filter', or 'command'.")
        if command and (category or filter_expr):
            raise ConfigError(f"[{label}] cannot combine 'command' with 'category' or 'filter'.")
        env_map: dict[str, str] = {}
        if "env" in tbl:
            for ek, ev in _expect_table(tbl["env"], f"{label}.env").items():
                env_map[_expect_str(ek, f"{label}.env key")] = _expect_raw_str(ev, f"{label}.env.{ek}", allow_empty=True)
        expected_files = (
            _expect_str_tuple(tbl["expected_files"], f"{label}.expected_files", allow_single_str=True)
            if "expected_files" in tbl
            else ()
        )
        for ef_idx, ef_raw in enumerate(expected_files):
            ef_norm = ef_raw.replace("\\", "/")
            ef_path = Path(ef_norm)
            if ef_path.is_absolute() or ef_norm.startswith("/") or ".." in ef_path.parts or not ef_norm.strip():
                raise ConfigError(
                    f"[{label}.expected_files[{ef_idx}]] must be a contained relative path inside out_dir (got {ef_raw!r})."
                )
        suites[name] = SuiteConfig(
            name=name,
            category=category,
            filter=filter_expr,
            project=_expect_optional_str(tbl.get("project"), f"{label}.project"),
            command=command,
            configuration=_expect_str(tbl.get("configuration", "Release"), f"{label}.configuration"),
            no_build=_expect_bool(tbl.get("no_build", False), f"{label}.no_build"),
            env=env_map,
            out_dir=_expect_optional_str(tbl.get("out_dir"), f"{label}.out_dir"),
            report_dir_env=_expect_optional_str(tbl.get("report_dir_env"), f"{label}.report_dir_env"),
            expected_files=expected_files,
            timeout=_expect_int(tbl.get("timeout", 300), f"{label}.timeout", min_value=1),
            verify_trx=_expect_bool(tbl.get("verify_trx", True), f"{label}.verify_trx"),
            description=_expect_str(tbl.get("description", ""), f"{label}.description", allow_empty=True),
        )
    return suites


def parse_config_dict(
    data: Mapping[str, Any],
    *,
    root: Path,
    config_path: Path | None = None,
) -> GameToolsConfig:
    """Validate a parsed ``game_tools.toml`` mapping and construct a typed ``GameToolsConfig``."""
    _reject_unknown_keys(data, {"project", "paths", "gates", "export", "release", "check", "suites"}, "root")
    if "project" not in data:
        raise ConfigError("game_tools.toml requires a [project] section.")
    project = _parse_project(_expect_table(data["project"], "project"))
    paths = _parse_paths(_expect_table(data.get("paths", {}), "paths"), project)
    gates = _parse_gates(_expect_table(data.get("gates", {}), "gates"))
    export_cfg = _parse_export(_expect_table(data.get("export", {}), "export"))
    release_cfg = _parse_release(_expect_table(data.get("release", {}), "release"))
    check_cfg = _parse_check(_expect_table(data.get("check", {}), "check"))
    suites = _parse_suites(_expect_table(data.get("suites", {}), "suites"))
    return GameToolsConfig(
        root=root.resolve(),
        config_path=config_path.resolve() if config_path is not None else None,
        project=project,
        paths=paths,
        gates=gates,
        export=export_cfg,
        release=release_cfg,
        check=check_cfg,
        suites=suites,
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
