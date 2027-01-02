# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Config-driven quality gate, asset baking, edition-stripping, and auto-tag runners."""
from __future__ import annotations

from collections import defaultdict
import hashlib
import importlib
import importlib.util
import json
from pathlib import Path
import re
import sys
from typing import Any

from . import (
    audio_gate,
    auto_tag_cli,
    bake_ui_chrome,
    docs_gate,
    edition_strip,
    export_hygiene_gate,
    font_glyph_check,
    localization,
    localization_hygiene,
    localization_ref_check,
    quality,
    ui_chrome_gate,
    ui_layout_guards,
    ui_theme_gate,
)
from .config_models import GameToolsConfig
from .toolchain import ToolError

_MODULE_IDENT_RE = re.compile(r"^[A-Za-z_][A-Za-z0-9_]*(?:\.[A-Za-z_][A-Za-z0-9_]*)*$")
_ATTR_PATH_RE = re.compile(r"^[A-Za-z_][A-Za-z0-9_]*(?:\.[A-Za-z_][A-Za-z0-9_]*)*$")


def load_extra_rules(root: Path, specs: tuple[str, ...]) -> list[Any]:
    """Load declarative ``extra_rules`` hooks from ``module:callable`` or ``rel/path.py:callable`` specs."""
    if not specs:
        return []
    resolved_root = root.resolve()
    loaded: list[Any] = []
    for raw_spec in specs:
        spec = raw_spec.strip()
        if ":" not in spec:
            raise ToolError(
                f"Invalid extra_rules hook {raw_spec!r}: expected 'module.path:callable' or 'relative/script.py:callable'."
            )
        target, attr_path = spec.rsplit(":", 1)
        target = target.strip()
        attr_path = attr_path.strip()
        if not target or not _ATTR_PATH_RE.fullmatch(attr_path):
            raise ToolError(f"Invalid extra_rules hook {raw_spec!r}: malformed module/path or callable name.")

        if target.endswith(".py") or "/" in target or "\\" in target:
            norm_rel = target.replace("\\", "/")
            rel_path = Path(norm_rel)
            if rel_path.is_absolute() or (len(norm_rel) >= 2 and norm_rel[1] == ":") or ".." in rel_path.parts:
                raise ToolError(f"extra_rules script path {target!r} must be relative and stay within repository root.")
            script_path = (resolved_root / rel_path).resolve()
            if not script_path.is_relative_to(resolved_root):
                raise ToolError(f"extra_rules script path {target!r} escapes repository root '{resolved_root}'.")
            if not script_path.is_file():
                raise ToolError(f"extra_rules script not found: {script_path}")
            stat = script_path.stat()
            digest = hashlib.sha256(
                f"{script_path}:{stat.st_mtime_ns}:{stat.st_size}".encode("utf-8")
            ).hexdigest()[:16]
            mod_name = f"_gft_extra_rule_{digest}"
            mod_spec = importlib.util.spec_from_file_location(mod_name, script_path)
            if mod_spec is None or mod_spec.loader is None:
                raise ToolError(f"Failed to load Python module spec from {script_path}.")
            module = importlib.util.module_from_spec(mod_spec)
            sys.modules[mod_name] = module
            try:
                mod_spec.loader.exec_module(module)
            except Exception:
                sys.modules.pop(mod_name, None)
                raise
        else:
            if not _MODULE_IDENT_RE.fullmatch(target):
                raise ToolError(f"Invalid extra_rules Python module name: {target!r}.")
            try:
                module = importlib.import_module(target)
            except ImportError as exc:
                raise ToolError(f"Failed to import extra_rules module {target!r}: {exc}") from exc

        obj: Any = module
        for attr in attr_path.split("."):
            if not hasattr(obj, attr):
                raise ToolError(f"extra_rules callable {attr_path!r} not found in {target!r}.")
            obj = getattr(obj, attr)
        if not callable(obj):
            raise ToolError(f"extra_rules target {raw_spec!r} is not callable.")
        loaded.append(obj)
    return loaded


def run_check_file_size(
    cfg: GameToolsConfig | None,
    *,
    root: Path,
    report: bool = False,
    as_json: bool = False,
    baseline: str | None = None,
    no_baseline: bool = False,
    write_baseline: bool = False,
    tighten: bool = False,
    check_monotonicity: bool = False,
    base_ref: str | None = None,
) -> int:
    """Run non-C# file-size ceiling checks honoring ``[gates.file_size]`` overrides."""
    fs_cfg = cfg.gates.file_size if cfg is not None else None
    effective_root = cfg.root if cfg is not None else root.resolve()
    excluded = fs_cfg.excluded_prefixes if fs_cfg is not None else quality.EXCLUDED_PREFIXES
    allowlist = fs_cfg.allowlist if fs_cfg is not None else ()
    limits = dict(fs_cfg.limits) if fs_cfg is not None else dict(quality.DEFAULT_LIMITS)
    if no_baseline and baseline is not None:
        raise ToolError("--no-baseline cannot be combined with --baseline")
    if write_baseline and (check_monotonicity or tighten):
        raise ToolError("--write-baseline cannot be combined with --check-monotonicity or --tighten")
    if no_baseline and (write_baseline or tighten or check_monotonicity):
        raise ToolError("--no-baseline cannot be combined with --write-baseline, --tighten, or --check-monotonicity")

    effective_baseline = baseline if baseline is not None else (fs_cfg.baseline if fs_cfg is not None else None)
    config_no_baseline = fs_cfg.no_baseline if fs_cfg is not None else True
    use_no_baseline = (
        no_baseline
        or (baseline is None and config_no_baseline and not (write_baseline or tighten or check_monotonicity))
    )

    baseline_path = Path(effective_baseline or quality.DEFAULT_BASELINE_REL)
    if not baseline_path.is_absolute():
        baseline_path = effective_root / baseline_path

    scan = quality.scan_repository(effective_root, excluded_prefixes=excluded, allowlist=allowlist)
    if write_baseline:
        if scan["policy_diagnostics"]:
            for rel, line, code, msg in scan["policy_diagnostics"]:
                print(f"{rel}:{line}:1: {code} {msg}")
            return 1
        initial = quality.build_initial_baseline(scan, limits=limits)
        quality.write_baseline_file(baseline_path, initial)
        print(f"Wrote {len(initial['files'])} file-size baseline entries to {baseline_path}.")
        return 0

    if use_no_baseline:
        baseline_data: dict[str, Any] = {"schema_version": quality.SCHEMA_VERSION, "limits": limits, "files": {}}
    else:
        if not baseline_path.is_file():
            print(f"{quality.DEFAULT_BASELINE_REL}:1:1: SIZE004 Missing baseline file '{baseline_path}'.", file=sys.stderr)
            return 2
        baseline_data = quality.load_baseline(baseline_path)
        if fs_cfg is not None and fs_cfg.limit_overrides:
            baseline_data["limits"] = {**baseline_data["limits"], **fs_cfg.limit_overrides}

    if tighten:
        baseline_data = quality.tighten_baseline(scan, baseline_data)

    diagnostics = quality.evaluate_budget(scan, baseline_data)
    monotonicity_status = "skipped"
    if check_monotonicity:
        baseline_rel = baseline_path.resolve().relative_to(effective_root).as_posix()
        resolved_ref = base_ref or quality.resolve_default_base_ref(effective_root)
        base_data = quality.load_baseline_from_git(effective_root, resolved_ref, baseline_rel)
        if base_data is None:
            monotonicity_status = "bootstrap"
        else:
            mono = quality.compare_monotonicity(base_data, baseline_data)
            diagnostics = sorted(diagnostics + mono, key=lambda item: (item[0], item[1], item[2], item[3]))
            monotonicity_status = "failed" if mono else "passed"

    if tighten and monotonicity_status != "failed":
        quality.write_baseline_file(baseline_path, baseline_data)

    by_category: dict[str, int] = defaultdict(int)
    for info in scan["measured"].values():
        by_category[info["category"]] += 1

    if as_json:
        payload = {
            "schema_version": quality.SCHEMA_VERSION,
            "verdict": "pass" if not diagnostics else "fail",
            "monotonicity": monotonicity_status,
            "scanned_files": len(scan["measured"]),
            "by_category": dict(sorted(by_category.items())),
            "baseline_entries": len(baseline_data["files"]),
            "exemptions": scan["exemptions"],
            "diagnostics": [
                {"path": rel, "line": line, "code": code, "message": msg}
                for rel, line, code, msg in diagnostics
            ],
        }
        print(json.dumps(payload, indent=2, ensure_ascii=False))
        return 0 if not diagnostics else 1

    for rel, line, code, msg in diagnostics:
        print(f"{rel}:{line}:1: {code} {msg}", file=sys.stderr)
    if report:
        print("Category breakdown:")
        for cat in quality.DEFAULT_LIMITS:
            print(f"  {cat:14s}: {by_category.get(cat, 0):4d} files (ceiling {baseline_data['limits'][cat]})")
    print(
        f"FileSize: {len(scan['measured'])} files scanned, {len(baseline_data['files'])} baselined, "
        f"{len(scan['exemptions'])} exempt, monotonicity={monotonicity_status}, {len(diagnostics)} violation(s)."
    )
    return 0 if not diagnostics else 1


def run_check_localization(
    cfg: GameToolsConfig,
    *,
    as_json: bool = False,
    manifest: Path | None = None,
    check_unused_keys: bool = False,
) -> int:
    """Validate multi-domain PO catalogs and (when enabled) static C#/JSON localization references."""
    loc_cfg = cfg.gates.localization
    manifest_path = (
        (manifest if manifest.is_absolute() else cfg.root / manifest).resolve()
        if manifest is not None
        else cfg.resolve_path(loc_cfg.manifest or cfg.paths.localization_manifest)
    )
    cat_diags, counts = localization.check_catalogs(cfg.root, manifest_path)
    ref_diags: list[Any] = []
    ref_stats: dict[str, int] = {}
    if loc_cfg.ref_check:
        ref_kwargs: dict[str, Any] = {}
        if loc_cfg.ref_config:
            ref_kwargs = localization_ref_check._load_ref_check_config(cfg.resolve_path(loc_cfg.ref_config))
        if loc_cfg.call_heads:
            ref_kwargs["call_heads"] = loc_cfg.call_heads
        if check_unused_keys or loc_cfg.check_unused_keys:
            ref_kwargs["check_unused_keys"] = True
        if loc_cfg.extra_scan_dirs:
            ref_kwargs["extra_scan_dirs"] = loc_cfg.extra_scan_dirs
        ref_kwargs.setdefault("scan_scene_and_yaml", loc_cfg.scan_scene_and_yaml)
        ref_diags, ref_stats = localization_ref_check.check_localization_references(
            cfg.root, manifest_path, localization_ref_check.LocalizationRefCheckConfig(**ref_kwargs)
        )
    all_diags = sorted(set(cat_diags) | set(ref_diags))
    report = {
        "ok": not all_diags,
        "counts": counts,
        "catalogViolations": [d.format_line() for d in cat_diags],
        "referenceViolations": [d.format_line() for d in ref_diags],
        "violations": [d.format_line() for d in all_diags],
        "referenceStats": ref_stats,
    }
    if as_json:
        print(json.dumps(report, ensure_ascii=False, indent=2))
    else:
        for line in report["violations"]:
            print(line, file=sys.stderr)
        summary = ", ".join(f"{code}={count}" for code, count in counts.items())
        print(
            f"Localization check ({summary}): "
            f"{len(cat_diags)} catalog violation(s), {len(ref_diags)} reference violation(s)."
        )
    return 0 if report["ok"] else 1


def run_format_localization(
    cfg: GameToolsConfig,
    *,
    check_only: bool = False,
    migrate_flat: bool = False,
    as_json: bool = False,
    manifest: Path | None = None,
) -> int:
    """Format multi-domain PO catalogs and synchronize ``project.godot``."""
    loc_cfg = cfg.gates.localization
    manifest_path = (
        (manifest if manifest.is_absolute() else cfg.root / manifest).resolve()
        if manifest is not None
        else cfg.resolve_path(loc_cfg.manifest or cfg.paths.localization_manifest)
    )
    argv = ["format", "--root", str(cfg.root), "--manifest", str(manifest_path)]
    if check_only:
        argv.append("--check")
    if migrate_flat:
        argv.append("--migrate-flat")
    if as_json:
        argv.append("--json")
    return localization.cli_main(argv)


def run_check_l10n_hygiene(
    cfg: GameToolsConfig,
    *,
    as_json: bool = False,
    manifest: Path | None = None,
    han_only: bool = False,
) -> int:
    """Run static C# UI hardcoded text and PO whitespace hygiene checks."""
    hyg = cfg.gates.l10n_hygiene
    source_dirs = hyg.source_dirs or (cfg.project.godot_project_dir,)
    manifest_str = hyg.manifest or cfg.gates.localization.manifest or cfg.paths.localization_manifest
    explicit_manifest = (
        manifest is not None
        or bool(hyg.manifest)
        or bool(cfg.gates.localization.manifest)
        or cfg.paths.localization_manifest_explicit
        or hyg.check_orphan_po_keys
        or bool(hyg.banned_patterns)
    )
    manifest_path = (
        (manifest if manifest.is_absolute() else cfg.root / manifest).resolve()
        if manifest is not None
        else (cfg.resolve_path(manifest_str) if manifest_str else None)
    )
    if manifest_path is not None and not manifest_path.is_file():
        if explicit_manifest:
            raise ToolError(f"Localization manifest not found: {manifest_path}")
        effective_manifest: Path | None = None
    else:
        effective_manifest = manifest_path
    kwargs: dict[str, Any] = {
        "source_dirs": source_dirs,
        "check_ascii_words": not (han_only or hyg.han_only),
        "check_orphan_po_keys": hyg.check_orphan_po_keys,
        "dynamic_key_patterns": hyg.dynamic_key_patterns,
        "check_hardcoded_cjk": hyg.check_hardcoded_cjk,
        "allowed_cjk_literals": hyg.allowed_cjk_literals,
        "excluded_cjk_prefixes": hyg.excluded_cjk_prefixes,
        "cjk_bridge_files": hyg.cjk_bridge_files,
        "scan_scene_and_yaml_for_orphans": hyg.scan_scene_and_yaml_for_orphans,
        "banned_patterns": hyg.banned_patterns,
    }
    if hyg.allow_key_prefixes:
        kwargs["allow_key_prefixes"] = hyg.allow_key_prefixes
    extra_rule_fns = load_extra_rules(cfg.root, hyg.extra_rules)
    diags, stats = localization_hygiene.check_localization_hygiene(
        cfg.root,
        effective_manifest,
        localization_hygiene.LocalizationHygieneConfig(**kwargs),
        extra_rules=extra_rule_fns or None,
    )
    if as_json:
        print(json.dumps({
            "verdict": "pass" if not diags else "fail",
            "stats": stats,
            "diagnostics": [
                {"path": d.file, "line": d.line, "column": d.column, "code": d.code, "message": d.message}
                for d in diags
            ],
        }, indent=2, ensure_ascii=False))
    else:
        for d in diags:
            print(d.format_line(), file=sys.stderr)
        print(f"LocalizationHygiene: {stats['csFiles']} C# files, {stats['poEntries']} .po entries, {len(diags)} violation(s).")
    return 0 if not diags else 1


def run_check_ui_theme(cfg: GameToolsConfig, *, as_json: bool = False) -> int:
    """Run Godot UI theme discipline checks honoring allowlists, disabled rules, C# UIT* rules, and extra_rules."""
    th = cfg.gates.ui_theme
    scene_dirs = th.scene_dirs or cfg.paths.ui_scenes or (cfg.project.godot_project_dir,)
    theme_files = th.theme_files or ((cfg.paths.ui_theme_path,) if cfg.paths.ui_theme_path else ())
    theme_cfg = ui_theme_gate.UiThemeGateConfig(
        scene_dirs=scene_dirs,
        theme_files=theme_files,
        max_inline_overrides_per_scene=th.max_inline_overrides,
        min_font_size_px=th.min_font_size,
        source_dirs=th.source_dirs,
        tokens_file=th.tokens_file,
        tokens_files=th.tokens_files,
        theme_facade_files=th.theme_facade_files,
        style_facade_files=th.style_facade_files,
        forbid_inline_colors=th.forbid_inline_colors,
        color_allowlist=th.color_allowlist,
        color_allowlist_prefixes=th.color_allowlist_prefixes,
        color_denylist=th.color_denylist,
        check_cs_variations=th.check_cs_variations,
        forbid_reduced_motion_false=th.forbid_reduced_motion_false,
        require_empty_panel_variation=th.require_empty_panel_variation,
        required_variations=th.required_variations,
        forbid_system_font=th.forbid_system_font,
        forbid_nested_font_variation=th.forbid_nested_font_variation,
        check_cjk_ttf_import_determinism=th.check_cjk_ttf_import_determinism,
        font_import_dirs=th.font_import_dirs,
        required_font_import_params=th.required_font_import_params,
        min_bbcode_font_size_px=th.min_bbcode_font_size_px,
        min_canvas_draw_string_font_size_px=th.min_canvas_draw_string_font_size_px,
    )
    extra_rule_fns = load_extra_rules(cfg.root, th.extra_rules)
    diags, stats = ui_theme_gate.check_ui_theme_gate(cfg.root, theme_cfg, extra_rules=extra_rule_fns or None)
    allowset = set(th.allowlist)
    disabled = set(th.disabled_rules)
    if allowset or disabled:
        diags = [d for d in diags if d.path not in allowset and d.code not in disabled]
    if as_json:
        print(json.dumps({
            "verdict": "pass" if not diags else "fail",
            "stats": stats,
            "diagnostics": [
                {"path": d.path, "line": d.line, "code": d.code, "message": d.message}
                for d in diags
            ],
        }, indent=2, ensure_ascii=False))
    else:
        for d in diags:
            print(f"{d.path}:{d.line}:1: {d.code} {d.message}", file=sys.stderr)
        print(f"UiThemeGate: {stats['scenesScanned']} scenes, {stats['themeFilesScanned']} theme(s), {len(diags)} violation(s).")
    return 0 if not diags else 1


def run_check_ui_chrome(cfg: GameToolsConfig, *, as_json: bool = False) -> int:
    """Run UIB001..UIB005 UI chrome and 9-slice safety checks, merging TOML and JSON config fields."""
    ch = cfg.gates.ui_chrome
    try:
        file_cfg: dict[str, Any] = {}
        if ch.config_path:
            file_cfg = ui_chrome_gate.load_chrome_gate_config(cfg.resolve_path(ch.config_path), root=cfg.root)

        resource_dirs = (
            ch.resource_dirs
            or file_cfg.get("resource_dirs")
            or ((cfg.paths.ui_chrome_dir,) if cfg.paths.ui_chrome_dir else (cfg.project.godot_project_dir,))
        )
        file_nine_slice: tuple[ui_chrome_gate.NineSliceAssetSpec, ...] = file_cfg.get("nine_slice_assets", ())
        merged_nine_slice_by_path: dict[str, ui_chrome_gate.NineSliceAssetSpec] = {
            spec.rel_path: spec for spec in file_nine_slice
        }
        for spec in ch.nine_slice_assets:
            merged_nine_slice_by_path[spec.rel_path] = spec
        nine_slice_assets = tuple(merged_nine_slice_by_path.values())

        file_required: tuple[str, ...] = file_cfg.get("required_assets", ())
        required_assets = tuple(dict.fromkeys((*file_required, *ch.required_assets)))

        if ch.alpha_bleed_threshold_explicit:
            alpha_bleed_threshold = ch.alpha_bleed_threshold
        elif "alpha_bleed_threshold" in file_cfg:
            alpha_bleed_threshold = int(file_cfg["alpha_bleed_threshold"])
        elif ch.config_path:
            alpha_bleed_threshold = ui_chrome_gate.UiChromeGateConfig.alpha_bleed_threshold
        else:
            alpha_bleed_threshold = ch.alpha_bleed_threshold

        gate_cfg = ui_chrome_gate.UiChromeGateConfig(
            resource_dirs=tuple(resource_dirs),
            nine_slice_assets=nine_slice_assets,
            required_assets=required_assets,
            alpha_bleed_threshold=alpha_bleed_threshold,
            check_button_state_parity=ch.check_button_state_parity,
            parity_theme_files=ch.parity_theme_files,
            button_variations=ch.button_variations,
            min_scroll_right_padding=ch.min_scroll_right_padding,
            forbid_flat_button_overrides=ch.forbid_flat_button_overrides,
            source_dirs=ch.source_dirs,
            flat_button_allowlist=ch.flat_button_allowlist,
            min_edge_visibility_delta=ch.min_edge_visibility_delta,
            max_symmetry_diff=ch.max_symmetry_diff,
            min_ornament_clearance_px=ch.min_ornament_clearance_px,
            ornament_luma_delta_threshold=ch.ornament_luma_delta_threshold,
            min_stylebox_border_width=ch.min_stylebox_border_width,
            check_png_import_no_mipmaps=ch.check_png_import_no_mipmaps,
            png_import_dirs=ch.png_import_dirs,
        )
        extra_rule_fns = load_extra_rules(cfg.root, ch.extra_rules)
        diags, stats = ui_chrome_gate.check_ui_chrome_gate(cfg.root, gate_cfg, extra_rules=extra_rule_fns or None)
    except (FileNotFoundError, OSError, TypeError, ValueError, json.JSONDecodeError) as exc:
        if as_json:
            print(json.dumps({"verdict": "fail", "error": str(exc), "stats": {}, "diagnostics": []}, indent=2, ensure_ascii=False))
        else:
            print(f"UiChromeGate error: {exc}", file=sys.stderr)
        return 1

    if as_json:
        print(json.dumps({
            "verdict": "pass" if not diags else "fail",
            "stats": stats,
            "diagnostics": [
                {"path": d.path, "line": d.line, "code": d.code, "message": d.message}
                for d in diags
            ],
        }, indent=2, ensure_ascii=False))
    else:
        for d in diags:
            print(f"{d.path}:{d.line}:1: {d.code} {d.message}", file=sys.stderr)
        print(f"UiChromeGate: {stats['resourcesScanned']} resources, {stats['nineSliceAssetsChecked']} 9-slice asset(s), {len(diags)} violation(s).")
    return 0 if not diags else 1


def run_check_ui_layout(cfg: GameToolsConfig, *, as_json: bool = False) -> int:
    """Run UIL001..UIL004, optional UIM001..UIM003 modal/input guards, and configured extra_rules."""
    lay = cfg.gates.ui_layout
    scene_dirs = lay.scene_dirs or cfg.paths.ui_scenes or (cfg.project.godot_project_dir,)
    source_dirs = lay.source_dirs or (cfg.project.godot_project_dir,)
    layout_cfg = ui_layout_guards.UiLayoutGuardConfig(
        scene_dirs=scene_dirs,
        source_dirs=source_dirs,
        max_custom_min_width=lay.max_min_width,
        max_custom_min_height=lay.max_min_height,
        max_unwrapped_label_chars=lay.max_unwrapped_chars,
        check_modal_input_guards=lay.check_modal_input_guards,
        modal_show_methods=lay.modal_show_methods,
        modal_signature_files=lay.modal_signature_files,
        modal_ticking_tokens=lay.modal_ticking_tokens,
        escape_handler_excluded_prefixes=lay.escape_handler_excluded_prefixes,
        escape_handler_allowlist=lay.escape_handler_allowlist,
        escape_consumed_patterns=lay.escape_consumed_patterns,
        min_cs_scroll_inner_right_padding=lay.min_cs_scroll_inner_right_padding,
        forbid_raw_create_tween=lay.forbid_raw_create_tween,
        tween_facade_files=lay.tween_facade_files,
        forbid_raw_collapsible_clip_host=lay.forbid_raw_collapsible_clip_host,
        collapsible_host_allowlist=lay.collapsible_host_allowlist,
    )
    extra_rule_fns = load_extra_rules(cfg.root, lay.extra_rules)
    diags, stats = ui_layout_guards.check_ui_layout_guards(cfg.root, layout_cfg, extra_rules=extra_rule_fns or None)
    if as_json:
        print(json.dumps({
            "verdict": "pass" if not diags else "fail",
            "stats": stats,
            "diagnostics": [
                {"path": d.path, "line": d.line, "code": d.code, "message": d.message}
                for d in diags
            ],
        }, indent=2, ensure_ascii=False))
    else:
        for d in diags:
            print(f"{d.path}:{d.line}:1: {d.code} {d.message}", file=sys.stderr)
        print(
            f"UiLayoutGuards: {stats['scenesScanned']} scenes, {stats['csFilesScanned']} C# files, "
            f"{len(diags)} violation(s)."
        )
    return 0 if not diags else 1


def run_check_audio(cfg: GameToolsConfig, *, as_json: bool = False) -> int:
    """Run AUD001..AUD011 WAV/compressed audio quality, onset, variant consistency, manifest checks, and configured extra_rules."""
    aud = cfg.gates.audio
    audio_dirs = aud.audio_dirs or (cfg.paths.audio_dir,)
    kwargs: dict[str, Any] = {
        "audio_dirs": audio_dirs,
        "godot_project_dir": cfg.project.godot_project_dir,
        "manifest_path": aud.manifest_path,
        "flag_orphan_files": aud.flag_orphans,
        "check_spectral_quality": aud.check_spectral_quality,
        "min_spectral_centroid_hz": aud.min_spectral_centroid_hz,
        "max_spectral_centroid_hz": aud.max_spectral_centroid_hz,
        "max_narrowband_ratio": aud.max_narrowband_ratio,
        "max_tail_click_delta": aud.max_tail_click_delta,
        "max_loop_seam_rms_diff": aud.max_loop_seam_rms_diff,
        "loop_path_patterns": aud.loop_path_patterns,
        "sha256_ledger_path": aud.sha256_ledger_path,
        "require_all_in_ledger": aud.require_all_in_ledger,
        "check_ffmpeg_lufs": aud.check_ffmpeg_lufs,
        "ffmpeg_bin": aud.ffmpeg_bin,
        "lufs_target_extensions": aud.lufs_target_extensions,
        "min_integrated_lufs": aud.min_integrated_lufs,
        "max_integrated_lufs": aud.max_integrated_lufs,
        "max_true_peak_dbtp": aud.max_true_peak_dbtp,
        "ffmpeg_missing_behavior": aud.ffmpeg_missing_behavior,
        "max_onset_ms": aud.max_onset_ms,
        "onset_threshold_ratio": aud.onset_threshold_ratio,
        "onset_threshold_dbfs": aud.onset_threshold_dbfs,
        "onset_skip_patterns": aud.onset_skip_patterns,
        "check_variant_consistency": aud.check_variant_consistency,
        "max_variant_centroid_ratio": aud.max_variant_centroid_ratio,
        "max_variant_band_l1": aud.max_variant_band_l1,
        "max_variant_rms_spread_db": aud.max_variant_rms_spread_db,
    }
    if aud.max_file_size_bytes is not None:
        kwargs["max_file_size_bytes"] = aud.max_file_size_bytes
    extra_rule_fns = load_extra_rules(cfg.root, aud.extra_rules)
    diags, stats = audio_gate.check_audio_gate(
        cfg.root,
        audio_gate.AudioGateConfig(**kwargs),
        extra_rules=extra_rule_fns or None,
    )
    if as_json:
        print(json.dumps({
            "verdict": "pass" if not diags else "fail",
            "stats": stats,
            "diagnostics": [{"path": d.path, "code": d.code, "message": d.message} for d in diags],
        }, indent=2, ensure_ascii=False))
    else:
        for d in diags:
            print(f"{d.path}:1:1: {d.code} {d.message}", file=sys.stderr)
        print(f"AudioGate: {stats['audioFilesScanned']} file(s), {stats['wavFilesAnalyzed']} WAV analyzed, {len(diags)} violation(s).")
    return 0 if not diags else 1


def run_check_font_glyphs(
    cfg: GameToolsConfig | None,
    *,
    root: Path,
    locale_dir: Path | None = None,
    font_stacks: tuple[tuple[str, ...], ...] = (),
    reject_emoji: bool | None = None,
    as_json: bool = False,
) -> int:
    """Run pure-Python font cmap glyph coverage and emoji checks on .po localization catalogs."""
    effective_root = cfg.root if cfg is not None else root.resolve()
    fg = cfg.gates.font_glyphs if cfg is not None else None
    effective_stacks = font_stacks or (fg.font_stacks if fg is not None else ())
    if not effective_stacks:
        raise ToolError(
            "check-font-glyphs requires --font-stack (comma-separated font paths) or [gates.font_glyphs].font_stacks."
        )
    if locale_dir is not None:
        resolved_loc = locale_dir if locale_dir.is_absolute() else (effective_root / locale_dir)
    elif fg is not None and fg.locale_dir:
        resolved_loc = effective_root / fg.locale_dir
    elif cfg is not None:
        resolved_loc = cfg.resolve_path(cfg.paths.locale_dir)
    else:
        resolved_loc = effective_root / "game/localization"
    effective_reject_emoji = (
        reject_emoji if reject_emoji is not None else (fg.reject_emoji if fg is not None else True)
    )
    diags = font_glyph_check.check_font_glyph_coverage(
        effective_root,
        resolved_loc,
        effective_stacks,
        reject_emoji=effective_reject_emoji,
    )
    if as_json:
        print(json.dumps({
            "verdict": "pass" if not diags else "fail",
            "stats": {"fontStacks": len(effective_stacks), "violations": len(diags)},
            "diagnostics": [
                {"path": d.file, "line": d.line, "column": d.column, "code": d.code, "message": d.message}
                for d in diags
            ],
        }, indent=2, ensure_ascii=False))
    else:
        for d in diags:
            print(d.format_line(), file=sys.stderr)
        print(f"FontGlyphCheck: {len(effective_stacks)} stack(s), {len(diags)} violation(s).")
    return 0 if not diags else 1


def run_check_export_hygiene(
    cfg: GameToolsConfig | None,
    *,
    root: Path,
    presets: str | None = None,
    required_presets: tuple[str, ...] = (),
    required_exclude_tokens: tuple[str, ...] = (),
    forbid_console_wrapper: bool | None = None,
    require_company_and_copyright: bool | None = None,
    artifact_dirs: tuple[str, ...] = (),
    pck_paths: tuple[str, ...] = (),
    forbidden_pck_markers: tuple[str, ...] = (),
    forbidden_pck_path_patterns: tuple[str, ...] = (),
    as_json: bool = False,
) -> int:
    """Run EXP001..EXP003 export_presets.cfg, artifact leak, and GDPC .pck forensic checks."""
    effective_root = cfg.root if cfg is not None else root.resolve()
    eh = cfg.gates.export_hygiene if cfg is not None else None
    gate_cfg = export_hygiene_gate.ExportHygieneConfig(
        godot_project_dir=cfg.project.godot_project_dir if cfg is not None else "game",
        presets_path=presets if presets is not None else (eh.presets_path if eh is not None else None),
        required_presets=required_presets or (eh.required_presets if eh is not None else ()),
        required_exclude_tokens=required_exclude_tokens or (eh.required_exclude_tokens if eh is not None else ()),
        forbid_console_wrapper=(
            forbid_console_wrapper
            if forbid_console_wrapper is not None
            else (eh.forbid_console_wrapper if eh is not None else False)
        ),
        require_company_and_copyright=(
            require_company_and_copyright
            if require_company_and_copyright is not None
            else (eh.require_company_and_copyright if eh is not None else False)
        ),
        artifact_dirs=artifact_dirs or (eh.artifact_dirs if eh is not None else ()),
        forbidden_suffixes=cfg.export.forbidden_suffixes if cfg is not None else (".pdb", ".xml"),
        forbidden_filenames=(
            cfg.export.forbidden_filenames
            if cfg is not None
            else ("steam_appid.txt", "art_manifest.json", "SOURCE.md")
        ),
        forbidden_rel_suffixes=cfg.export.forbidden_rel_suffixes if cfg is not None else ("assets/source.md",),
        pck_paths=pck_paths or (eh.pck_paths if eh is not None else ()),
        forbidden_pck_markers=forbidden_pck_markers or (eh.forbidden_pck_markers if eh is not None else ()),
        forbidden_pck_path_patterns=(
            forbidden_pck_path_patterns or (eh.forbidden_pck_path_patterns if eh is not None else ())
        ),
        scan_artifact_pcks=eh.scan_artifact_pcks if eh is not None else True,
        check_brand_icons=eh.check_brand_icons if eh is not None else False,
        ico_paths=eh.ico_paths if eh is not None else (),
        required_ico_sizes=eh.required_ico_sizes if eh is not None else (16, 32, 48, 256),
        require_project_godot_icons=eh.require_project_godot_icons if eh is not None else False,
        forbid_default_icon_svg=eh.forbid_default_icon_svg if eh is not None else True,
    )
    diags, stats = export_hygiene_gate.check_export_hygiene(effective_root, gate_cfg)
    if as_json:
        print(json.dumps({
            "verdict": "pass" if not diags else "fail",
            "stats": stats,
            "diagnostics": [
                {"path": d.path, "line": d.line, "code": d.code, "message": d.message}
                for d in diags
            ],
        }, indent=2, ensure_ascii=False))
    else:
        for d in diags:
            print(f"{d.path}:{d.line}:1: {d.code} {d.message}", file=sys.stderr)
        print(
            f"ExportHygiene: {stats['presetsChecked']} preset(s), {stats['artifactDirsScanned']} artifact dir(s), "
            f"{stats['pckArchivesScanned']} .pck archive(s), {len(diags)} violation(s)."
        )
    return 0 if not diags else 1


def run_check_docs(
    cfg: GameToolsConfig | None,
    *,
    root: Path,
    max_total_bytes: int | None = None,
    max_handwritten_bytes: int | None = None,
    max_line_chars: int | None = None,
    max_paragraph_chars: int | None = None,
    fail_on_warnings: bool | None = None,
    as_json: bool = False,
) -> int:
    """Run pure-stdlib DOC001..DOC006 documentation hygiene, link/anchor, budget, SSOT, and topology checks."""
    effective_root = cfg.root if cfg is not None else root.resolve()
    dc = cfg.gates.docs if cfg is not None else None
    gate_cfg = docs_gate.DocsGateConfig(
        agents_file=dc.agents_file if dc is not None else "AGENTS.md",
        docs_dir=dc.docs_dir if dc is not None else "docs",
        archive_dir=dc.archive_dir if dc is not None else "docs/archive",
        skills_dir=dc.skills_dir if dc is not None else ".agents/skills",
        entrypoint_docs=dc.entrypoint_docs if dc is not None else docs_gate.DEFAULT_ENTRYPOINT_DOCS,
        repo_path_prefixes=dc.repo_path_prefixes if dc is not None else docs_gate.DEFAULT_REPO_PATH_PREFIXES,
        max_total_bytes=max_total_bytes if max_total_bytes is not None else (dc.max_total_bytes if dc is not None else 12288),
        max_handwritten_bytes=(
            max_handwritten_bytes
            if max_handwritten_bytes is not None
            else (dc.max_handwritten_bytes if dc is not None else 8192)
        ),
        max_lines=dc.max_lines if dc is not None else 0,
        max_nested_agents_bytes=dc.max_nested_agents_bytes if dc is not None else 0,
        max_nested_agents_lines=dc.max_nested_agents_lines if dc is not None else 0,
        companion_files=dc.companion_files if dc is not None else {},
        max_line_chars=max_line_chars if max_line_chars is not None else (dc.max_line_chars if dc is not None else 350),
        max_paragraph_chars=(
            max_paragraph_chars
            if max_paragraph_chars is not None
            else (dc.max_paragraph_chars if dc is not None else 1600)
        ),
        max_binary_file_bytes=dc.max_binary_file_bytes if dc is not None else (2 * 1024 * 1024),
        archive_banner_marker=dc.archive_banner_marker if dc is not None else "",
        ssot=dc.ssot if dc is not None else (),
        banned_stale_terms=dc.banned_stale_terms if dc is not None else (),
        expected_gate_ranges=dc.expected_gate_ranges if dc is not None else {},
        check_ci_wheel_parity=dc.check_ci_wheel_parity if dc is not None else True,
        check_editorconfig_parity=dc.check_editorconfig_parity if dc is not None else True,
        check_orphan_docs=dc.check_orphan_docs if dc is not None else True,
        orphan_allowlist=dc.orphan_allowlist if dc is not None else (),
        check_ai_index_offline=dc.check_ai_index_offline if dc is not None else True,
        fail_on_warnings=fail_on_warnings if fail_on_warnings is not None else (dc.fail_on_warnings if dc is not None else False),
        disabled_rules=dc.disabled_rules if dc is not None else (),
        skip_dir_segments=dc.skip_dir_segments if dc is not None else docs_gate.DEFAULT_SKIP_DIR_SEGMENTS,
    )
    diags, stats = docs_gate.check_docs_gate(effective_root, gate_cfg)
    failed = stats["errors"] > 0 or (gate_cfg.fail_on_warnings and stats["warnings"] > 0)
    if as_json:
        print(json.dumps({
            "verdict": "fail" if failed else "pass",
            "stats": stats,
            "diagnostics": [
                {
                    "path": d.path,
                    "line": d.line,
                    "code": d.code,
                    "severity": d.severity,
                    "message": d.message,
                }
                for d in diags
            ],
        }, indent=2, ensure_ascii=False))
    else:
        for d in diags:
            stream = sys.stderr if d.severity == "error" else sys.stdout
            print(f"{d.path}:{d.line}:1: {d.code} [{d.severity}] {d.message}", file=stream)
        print(
            f"DocsGate: {stats['markdownFilesScanned']} markdown file(s), "
            f"{stats['errors']} error(s), {stats['warnings']} warning(s)."
        )
    return 1 if failed else 0


def run_bake_ui_chrome(
    cfg: GameToolsConfig | None,
    *,
    spec: Path | None,
    out_dir: Path | None,
    manifest: Path | None,
    as_json: bool = False,
) -> int:
    """Bake 4x-supersampled procedural 9-slice UI chrome PNGs from spec JSON."""
    ch = cfg.gates.ui_chrome if cfg is not None else None
    resolved_spec = spec or (cfg.resolve_path(ch.spec_path) if (cfg and ch and ch.spec_path) else None)
    resolved_out = out_dir or (cfg.resolve_path(ch.out_dir) if (cfg and ch and ch.out_dir) else None)
    resolved_manifest = manifest or (cfg.resolve_path(ch.manifest_path) if (cfg and ch and ch.manifest_path) else None)
    if resolved_spec is None or resolved_out is None:
        raise ToolError("bake-ui-chrome requires --spec and --out-dir (or [gates.ui_chrome] spec_path/out_dir).")
    argv = ["--spec", str(resolved_spec), "--out-dir", str(resolved_out)]
    if cfg is not None:
        argv.extend(["--root", str(cfg.root)])
    if resolved_manifest is not None:
        argv.extend(["--manifest", str(resolved_manifest)])
    if as_json:
        argv.append("--json")
    return bake_ui_chrome.cli_main(argv)


def run_edition_strip(
    cfg: GameToolsConfig | None,
    *,
    root: Path,
    out_dir: Path,
    policy: Path | None,
    as_json: bool = False,
) -> int:
    """Strip JSON, PO, and PCK artifacts using an explicit or configured edition strip policy."""
    effective_root = cfg.root if cfg is not None else root.resolve()
    resolved_policy = policy
    if resolved_policy is None and cfg is not None and cfg.export.edition_strip_policy:
        resolved_policy = cfg.resolve_path(cfg.export.edition_strip_policy)
    if resolved_policy is None:
        raise ToolError("edition-strip requires --config/--policy (or [export].edition_strip_policy).")
    argv = ["--root", str(effective_root), "--out-dir", str(out_dir), "--config", str(resolved_policy)]
    if as_json:
        argv.append("--json")
    return edition_strip.cli_main(argv)


def run_auto_tag(cfg: GameToolsConfig | None, argv: list[str]) -> int:
    """Run Conventional Commits SemVer auto-tagging with optional ``[release]`` defaults."""
    return auto_tag_cli.cli_main(
        argv,
        default_root=cfg.root if cfg is not None else Path.cwd(),
        default_mode=cfg.release.release_mode if cfg is not None else "auto",
        default_baseline=cfg.release.baseline if cfg is not None else None,
        default_tag_prefix=cfg.release.tag_prefix if cfg is not None else "v",
        default_pre_1_0=cfg.release.pre_1_0 if cfg is not None else True,
        default_provider=cfg.release.provider if cfg is not None else "github",
    )
