# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Config-driven quality gate, asset baking, edition-stripping, and auto-tag runners."""
from __future__ import annotations

from collections import defaultdict
import json
from pathlib import Path
import sys
from typing import Any

from . import (
    audio_gate,
    auto_tag_cli,
    bake_ui_chrome,
    edition_strip,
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
    }
    if hyg.allow_key_prefixes:
        kwargs["allow_key_prefixes"] = hyg.allow_key_prefixes
    diags, stats = localization_hygiene.check_localization_hygiene(
        cfg.root,
        effective_manifest,
        localization_hygiene.LocalizationHygieneConfig(**kwargs),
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
    """Run Godot UI theme discipline checks honoring allowlists and disabled rule codes."""
    th = cfg.gates.ui_theme
    scene_dirs = th.scene_dirs or cfg.paths.ui_scenes or (cfg.project.godot_project_dir,)
    theme_files = th.theme_files or ((cfg.paths.ui_theme_path,) if cfg.paths.ui_theme_path else ())
    theme_cfg = ui_theme_gate.UiThemeGateConfig(
        scene_dirs=scene_dirs,
        theme_files=theme_files,
        max_inline_overrides_per_scene=th.max_inline_overrides,
        min_font_size_px=th.min_font_size,
    )
    diags, stats = ui_theme_gate.check_ui_theme_gate(cfg.root, theme_cfg)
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
        )
        diags, stats = ui_chrome_gate.check_ui_chrome_gate(cfg.root, gate_cfg)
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
    """Run UIL001..UIL004 static Godot scene and C# layout safety guards."""
    lay = cfg.gates.ui_layout
    scene_dirs = lay.scene_dirs or cfg.paths.ui_scenes or (cfg.project.godot_project_dir,)
    source_dirs = lay.source_dirs or (cfg.project.godot_project_dir,)
    argv = [
        "--root", str(cfg.root),
        "--max-min-width", str(lay.max_min_width),
        "--max-min-height", str(lay.max_min_height),
        "--max-unwrapped-chars", str(lay.max_unwrapped_chars),
    ]
    for s in scene_dirs:
        argv.extend(["--scene-dir", s])
    for s in source_dirs:
        argv.extend(["--source-dir", s])
    if as_json:
        argv.append("--json")
    return ui_layout_guards.cli_main(argv)


def run_check_audio(cfg: GameToolsConfig, *, as_json: bool = False) -> int:
    """Run AUD001..AUD006 WAV/compressed audio quality and cue manifest checks."""
    aud = cfg.gates.audio
    audio_dirs = aud.audio_dirs or (cfg.paths.audio_dir,)
    kwargs: dict[str, Any] = {
        "audio_dirs": audio_dirs,
        "godot_project_dir": cfg.project.godot_project_dir,
        "manifest_path": aud.manifest_path,
        "flag_orphan_files": aud.flag_orphans,
    }
    if aud.max_file_size_bytes is not None:
        kwargs["max_file_size_bytes"] = aud.max_file_size_bytes
    diags, stats = audio_gate.check_audio_gate(cfg.root, audio_gate.AudioGateConfig(**kwargs))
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
