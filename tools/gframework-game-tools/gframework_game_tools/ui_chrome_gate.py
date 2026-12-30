# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Static & PNG-backed UI chrome/border safety gate (UIB001..UIB005, stdlib-only)."""
from __future__ import annotations

import argparse
from collections.abc import Callable, Iterable, Mapping, Sequence
from dataclasses import dataclass
import json
from pathlib import Path
import re
import sys

from .localization_ref_check import split_call_args, strip_cs_comments
from .png_io import read_png

GD_RESOURCE_RE = re.compile(r'^\[gd_resource\b[^\]]*\btype="(?P<type>[^"]+)"')
ROOT_RESOURCE_RE = re.compile(r"^\[resource\]\s*$")
SUB_RESOURCE_RE = re.compile(r'^\[sub_resource\s+type="(?P<type>[^"]+)"\s+id="(?P<id>[^"]+)"\]\s*$')
NODE_HEADER_RE = re.compile(r'^\[node\s+name="(?P<name>[^"]+)"(?:\s+type="(?P<type>[^"]+)")?')
FLOAT_PROP_RE = re.compile(r"^(?P<key>[a-z0-9_]+)\s*=\s*(?P<val>-?\d+(?:\.\d+)?)\s*$")
BOOL_PROP_RE = re.compile(r"^(?P<key>[a-z0-9_]+)\s*=\s*(?P<val>true|false)\s*$")
TEXTURE_PROP_RE = re.compile(r'^texture\s*=\s*ExtResource\("(?P<id>[^"]+)"\)\s*$')
STYLE_ASSIGN_RE = re.compile(
    r'^(?P<var>[A-Za-z0-9_]+)/styles/(?P<state>[a-z0-9_]+)\s*=\s*SubResource\("(?P<id>[^"]+)"\)\s*$'
)
_STYLEBOX_OVERRIDE_CALL_RE = re.compile(r"\bAddThemeStyleboxOverride\s*\(")
_BUTTON_STATE_ARG_RE = re.compile(r'^"(normal|hover|pressed|disabled|hover_pressed)"$')
_FLAT_STYLEBOX_EXPR_RE = re.compile(
    r"\bnew\s+StyleBoxFlat\b|\b(?:CreateFlatBox|CreateFlatCard|CreateBadgePill|CreateFloatingIsland)\s*\("
)
_CS_BORDER_WIDTH_ASSIGN_RE = re.compile(
    r"\bBorderWidth(?:Left|Top|Right|Bottom)\s*=\s*(\d(?:_?\d)*(?:\.\d(?:_?\d)*)?)(?=\s*(?:[,;}\)]|$))"
)
_CS_SET_BORDER_ALL_RE = re.compile(r"\bSetBorderWidthAll\s*\(\s*(\d(?:_?\d)*(?:\.\d(?:_?\d)*)?)\s*\)")
_MARGIN_EDGES = ("left", "top", "right", "bottom")
_BUTTON_STATES = ("normal", "hover", "pressed", "disabled")
_CHROME_IGNORE_MARKER = "ui-chrome:ignore"


@dataclass(frozen=True)
class UiChromeDiagnostic:
    """Single UI chrome/border safety diagnostic."""

    path: str
    line: int
    code: str
    message: str


@dataclass(frozen=True)
class NineSliceAssetSpec:
    """Expected 9-slice margin budget for a chrome PNG asset."""

    rel_path: str
    margin_left: int
    margin_top: int
    margin_right: int
    margin_bottom: int
    require_transparent_outer_border: bool = False


@dataclass(frozen=True)
class UiChromeGateConfig:
    """Configuration for UIB001..UIB008 chrome, container, and button-parity safety checks."""

    resource_dirs: tuple[str, ...] = ("game",)
    nine_slice_assets: tuple[NineSliceAssetSpec, ...] = ()
    required_assets: tuple[str, ...] = ()
    alpha_bleed_threshold: int = 16
    skip_dir_segments: tuple[str, ...] = ("/.godot/", "/addons/", "/bin/", "/obj/")
    check_button_state_parity: bool = False
    parity_theme_files: tuple[str, ...] = ()
    button_variations: tuple[str, ...] = ()
    min_scroll_right_padding: float | None = None
    forbid_flat_button_overrides: bool = False
    source_dirs: tuple[str, ...] = ()
    flat_button_allowlist: tuple[str, ...] = ()
    # Optional additive UIB009..UIB011 craft & import hygiene checks (all disabled by default)
    min_edge_visibility_delta: float | None = None
    max_symmetry_diff: float | None = None
    min_ornament_clearance_px: int | None = None
    ornament_luma_delta_threshold: float = 24.0
    min_stylebox_border_width: float | None = None
    check_png_import_no_mipmaps: bool = False
    png_import_dirs: tuple[str, ...] = ()


UiChromeRuleFn = Callable[[Path, UiChromeGateConfig], Iterable[UiChromeDiagnostic]]
_REGISTERED_RULES: dict[str, UiChromeRuleFn] = {}


def register_rule(rule_id: str, fn: UiChromeRuleFn) -> UiChromeRuleFn:
    """Register a custom UI chrome rule callback under ``rule_id``."""
    if not isinstance(rule_id, str) or not rule_id.strip():
        raise ValueError("rule_id must be a non-empty string.")
    if not callable(fn):
        raise TypeError("Rule callback must be callable.")
    _REGISTERED_RULES[rule_id.strip()] = fn
    return fn


def unregister_rule(rule_id: str) -> bool:
    """Remove a previously registered UI chrome rule callback."""
    return _REGISTERED_RULES.pop(rule_id.strip(), None) is not None


def get_registered_rules() -> dict[str, UiChromeRuleFn]:
    """Return a shallow copy of globally registered UI chrome rule callbacks."""
    return dict(_REGISTERED_RULES)


def _iter_custom_rules(
    extra_rules: Mapping[str, UiChromeRuleFn] | Sequence[UiChromeRuleFn] | None,
) -> list[UiChromeRuleFn]:
    rules: list[UiChromeRuleFn] = [fn for _, fn in sorted(_REGISTERED_RULES.items())]
    if extra_rules is None:
        return rules
    if isinstance(extra_rules, Mapping):
        for _, fn in sorted(extra_rules.items()):
            rules.append(fn)
    else:
        rules.extend(extra_rules)
    return rules


def _has_opaque_outer_edge(image_pixels: bytes, width: int, height: int, threshold: int) -> bool:
    for x in range(width):
        if image_pixels[((0 * width) + x) * 4 + 3] > threshold:
            return True
        if image_pixels[(((height - 1) * width) + x) * 4 + 3] > threshold:
            return True
    for y in range(height):
        if image_pixels[((y * width) + 0) * 4 + 3] > threshold:
            return True
        if image_pixels[((y * width) + (width - 1)) * 4 + 3] > threshold:
            return True
    return False


def _pixel_luma(pixels: bytes, width: int, x: int, y: int) -> tuple[float, int]:
    off = ((y * width) + x) * 4
    r, g, b, a = pixels[off], pixels[off + 1], pixels[off + 2], pixels[off + 3]
    return 0.2126 * r + 0.7152 * g + 0.0722 * b, a


def _check_nine_slice_pixel_craft(
    spec: NineSliceAssetSpec,
    img,
    cfg: UiChromeGateConfig,
    diags: list[UiChromeDiagnostic],
) -> None:
    w, h, px = img.width, img.height, img.pixels
    ml, mt, mr, mb = spec.margin_left, spec.margin_top, spec.margin_right, spec.margin_bottom
    if ml < 0 or mt < 0 or mr < 0 or mb < 0 or ml + mr >= w or mt + mb >= h:
        return

    # 1. Edge visibility delta (4-edge border contrast vs center fill)
    if cfg.min_edge_visibility_delta is not None or cfg.min_ornament_clearance_px is not None:
        center_lumas: list[float] = []
        for y in range(mt, h - mb):
            for x in range(ml, w - mr):
                luma, alpha = _pixel_luma(px, w, x, y)
                if alpha > cfg.alpha_bleed_threshold:
                    center_lumas.append(luma)
        center_mean = sum(center_lumas) / len(center_lumas) if center_lumas else 0.0

        if cfg.min_edge_visibility_delta is not None:
            pad = 1 if spec.require_transparent_outer_border else 0
            edge_regions = {
                "left": (range(pad, min(w, max(pad + 1, ml))), range(mt, h - mb)),
                "right": (range(max(0, min(w - pad - 1, w - mr)), max(0, w - pad)), range(mt, h - mb)),
                "top": (range(ml, w - mr), range(pad, min(h, max(pad + 1, mt)))),
                "bottom": (range(ml, w - mr), range(max(0, min(h - pad - 1, h - mb)), max(0, h - pad))),
            }
            for edge_name, (xs, ys) in edge_regions.items():
                max_delta = 0.0
                for y in ys:
                    for x in xs:
                        luma, alpha = _pixel_luma(px, w, x, y)
                        if alpha > cfg.alpha_bleed_threshold:
                            delta = abs(luma - center_mean)
                            if delta > max_delta:
                                max_delta = delta
                if max_delta < cfg.min_edge_visibility_delta:
                    diags.append(UiChromeDiagnostic(
                        spec.rel_path,
                        1,
                        "UIB009",
                        f"9-slice {edge_name} border visibility delta {max_delta:.1f} is below minimum {cfg.min_edge_visibility_delta:.1f}.",
                    ))

        # 3. Ornament clearance inside center stretch box
        if cfg.min_ornament_clearance_px is not None and cfg.min_ornament_clearance_px > 0:
            clr = cfg.min_ornament_clearance_px
            inner_w = (w - mr) - ml
            inner_h = (h - mb) - mt
            if inner_w > 0 and inner_h > 0:
                band = min(clr, inner_w, inner_h)
                intruding = 0
                for y in range(mt, h - mb):
                    for x in range(ml, w - mr):
                        in_ring = (
                            (x - ml) < band
                            or (w - mr - 1 - x) < band
                            or (y - mt) < band
                            or (h - mb - 1 - y) < band
                        )
                        if not in_ring:
                            continue
                        luma, alpha = _pixel_luma(px, w, x, y)
                        if alpha > cfg.alpha_bleed_threshold and abs(luma - center_mean) > cfg.ornament_luma_delta_threshold:
                            intruding += 1
                if intruding > 0:
                    diags.append(UiChromeDiagnostic(
                        spec.rel_path,
                        1,
                        "UIB009",
                        f"9-slice interior clearance band ({clr}px) has {intruding} high-contrast ornament pixel(s) bleeding into stretchable center.",
                    ))

    # 2. Horizontal & vertical symmetry diff across the 9-slice frame (O(1) accumulator memory)
    if cfg.max_symmetry_diff is not None:
        h_sum = 0.0
        h_count = 0
        for y in range(h):
            for x in range(w // 2):
                mx = w - 1 - x
                o1 = (y * w + x) * 4
                o2 = (y * w + mx) * 4
                h_sum += (
                    abs(px[o1] - px[o2])
                    + abs(px[o1 + 1] - px[o2 + 1])
                    + abs(px[o1 + 2] - px[o2 + 2])
                    + abs(px[o1 + 3] - px[o2 + 3])
                ) / 4.0
                h_count += 1
        v_sum = 0.0
        v_count = 0
        for y in range(h // 2):
            my = h - 1 - y
            for x in range(w):
                o1 = (y * w + x) * 4
                o2 = (my * w + x) * 4
                v_sum += (
                    abs(px[o1] - px[o2])
                    + abs(px[o1 + 1] - px[o2 + 1])
                    + abs(px[o1 + 2] - px[o2 + 2])
                    + abs(px[o1 + 3] - px[o2 + 3])
                ) / 4.0
                v_count += 1
        mean_h = h_sum / h_count if h_count else 0.0
        mean_v = v_sum / v_count if v_count else 0.0
        if mean_h > cfg.max_symmetry_diff or mean_v > cfg.max_symmetry_diff:
            diags.append(UiChromeDiagnostic(
                spec.rel_path,
                1,
                "UIB009",
                f"9-slice symmetry diff (H={mean_h:.1f}, V={mean_v:.1f}) exceeds maximum {cfg.max_symmetry_diff:.1f}.",
            ))


def _check_nine_slice_assets(
    root: Path,
    cfg: UiChromeGateConfig,
    diags: list[UiChromeDiagnostic],
) -> int:
    checked = 0
    for spec in cfg.nine_slice_assets:
        path = root / spec.rel_path
        if not path.is_file():
            diags.append(UiChromeDiagnostic(
                spec.rel_path,
                1,
                "UIB005",
                f"Required 9-slice chrome asset is missing: '{spec.rel_path}'.",
            ))
            continue
        checked += 1
        try:
            img = read_png(path)
        except ValueError as exc:
            diags.append(UiChromeDiagnostic(spec.rel_path, 1, "UIB001", f"Invalid PNG asset: {exc}"))
            continue
        margins_invalid = (
            spec.margin_left < 0
            or spec.margin_top < 0
            or spec.margin_right < 0
            or spec.margin_bottom < 0
            or spec.margin_left + spec.margin_right >= img.width
            or spec.margin_top + spec.margin_bottom >= img.height
        )
        if margins_invalid:
            diags.append(UiChromeDiagnostic(
                spec.rel_path,
                1,
                "UIB001",
                f"9-slice margins (L={spec.margin_left}, R={spec.margin_right}, T={spec.margin_top}, B={spec.margin_bottom}) exceed image dimensions {img.width}x{img.height}.",
            ))
        if spec.require_transparent_outer_border and _has_opaque_outer_edge(img.pixels, img.width, img.height, cfg.alpha_bleed_threshold):
            diags.append(UiChromeDiagnostic(
                spec.rel_path,
                1,
                "UIB002",
                f"Outer 1px border contains opaque pixels (alpha > {cfg.alpha_bleed_threshold}); add 1px transparent padding to avoid edge clipping.",
            ))
        if not margins_invalid:
            _check_nine_slice_pixel_craft(spec, img, cfg, diags)
    return checked


def _flush_stylebox(
    rel: str,
    header_line: int,
    style_type: str,
    props: dict[str, float],
    diags: list[UiChromeDiagnostic],
    min_border_width: float | None = None,
) -> None:
    if style_type == "StyleBoxFlat":
        sides = (
            ("left", "border_width_left", "content_margin_left"),
            ("top", "border_width_top", "content_margin_top"),
            ("right", "border_width_right", "content_margin_right"),
            ("bottom", "border_width_bottom", "content_margin_bottom"),
        )
        for side, border_key, content_key in sides:
            border = props.get(border_key, 0.0)
            content = props.get(content_key)
            if border > 0.0 and content is not None and 0.0 <= content < border:
                diags.append(UiChromeDiagnostic(
                    rel,
                    header_line,
                    "UIB003",
                    f"StyleBoxFlat {content_key} ({content:g}) is smaller than {border_key} ({border:g}); content may overlap border on {side} edge.",
                ))
            if min_border_width is not None and 0.0 < border < min_border_width:
                diags.append(UiChromeDiagnostic(
                    rel,
                    header_line,
                    "UIB010",
                    f"StyleBoxFlat {border_key} ({border:g}px) is below minimum visible border floor {min_border_width:g}px.",
                ))
    elif style_type == "StyleBoxTexture":
        sides = (
            ("left", "texture_margin_left", "content_margin_left"),
            ("top", "texture_margin_top", "content_margin_top"),
            ("right", "texture_margin_right", "content_margin_right"),
            ("bottom", "texture_margin_bottom", "content_margin_bottom"),
        )
        for side, tex_key, content_key in sides:
            tex = props.get(tex_key, 0.0)
            content = props.get(content_key)
            if tex > 0.0 and content is not None and 0.0 <= content < tex:
                diags.append(UiChromeDiagnostic(
                    rel,
                    header_line,
                    "UIB003",
                    f"StyleBoxTexture {content_key} ({content:g}) is smaller than {tex_key} ({tex:g}); content may overlap 9-slice frame on {side} edge.",
                ))


def _scan_resource_file(
    rel: str,
    text: str,
    diags: list[UiChromeDiagnostic],
    min_border_width: float | None = None,
) -> None:
    root_resource_type: str | None = None
    current_style: tuple[int, str] | None = None
    style_props: dict[str, float] = {}
    current_scroll: tuple[int, str] | None = None
    scroll_bools: dict[str, bool] = {}

    def flush_all() -> None:
        nonlocal current_style, style_props, current_scroll, scroll_bools
        if current_style is not None:
            _flush_stylebox(rel, current_style[0], current_style[1], style_props, diags, min_border_width=min_border_width)
            current_style = None
            style_props = {}
        if current_scroll is not None:
            if scroll_bools.get("clip_contents") is False:
                diags.append(UiChromeDiagnostic(
                    rel,
                    current_scroll[0],
                    "UIB004",
                    f"ScrollContainer '{current_scroll[1]}' sets clip_contents = false, allowing child content to bleed outside viewport bounds.",
                ))
            current_scroll = None
            scroll_bools = {}

    for line_no, raw in enumerate(text.splitlines(), start=1):
        stripped = raw.strip()
        if stripped.startswith("["):
            flush_all()
            gd_res = GD_RESOURCE_RE.match(stripped)
            if gd_res:
                root_resource_type = gd_res.group("type")
                continue
            if ROOT_RESOURCE_RE.match(stripped) and root_resource_type in ("StyleBoxFlat", "StyleBoxTexture"):
                current_style = (line_no, root_resource_type)
                continue
            sub = SUB_RESOURCE_RE.match(stripped)
            if sub and sub.group("type") in ("StyleBoxFlat", "StyleBoxTexture"):
                current_style = (line_no, sub.group("type"))
                continue
            node = NODE_HEADER_RE.match(stripped)
            if node and node.group("type") == "ScrollContainer":
                current_scroll = (line_no, node.group("name"))
            continue

        if current_style is not None:
            fm = FLOAT_PROP_RE.match(stripped)
            if fm:
                style_props[fm.group("key")] = float(fm.group("val"))
        elif current_scroll is not None:
            bm = BOOL_PROP_RE.match(stripped)
            if bm:
                scroll_bools[bm.group("key")] = bm.group("val") == "true"

    flush_all()


def _parse_theme_subresources(
    text: str,
) -> tuple[dict[str, dict[str, object]], dict[str, dict[str, tuple[int, str]]]]:
    sub_resources: dict[str, dict[str, object]] = {}
    variation_styles: dict[str, dict[str, tuple[int, str]]] = {}
    current_sub_id: str | None = None
    in_resource = False
    for line_no, raw in enumerate(text.splitlines(), start=1):
        line = raw.strip()
        if not line:
            continue
        if line.startswith("["):
            current_sub_id = None
            in_resource = line == "[resource]"
            sub_m = SUB_RESOURCE_RE.match(line)
            if sub_m:
                current_sub_id = sub_m.group("id")
                sub_resources[current_sub_id] = {
                    "type": sub_m.group("type"),
                    "line": line_no,
                    "texture": None,
                    "props": {},
                }
            continue
        if current_sub_id is not None:
            entry = sub_resources[current_sub_id]
            tex_m = TEXTURE_PROP_RE.match(line)
            if tex_m:
                entry["texture"] = tex_m.group("id")
                continue
            float_m = FLOAT_PROP_RE.match(line)
            if float_m:
                props = entry["props"]
                assert isinstance(props, dict)
                props[float_m.group("key")] = float(float_m.group("val"))
        elif in_resource:
            assign_m = STYLE_ASSIGN_RE.match(line)
            if assign_m:
                variation_styles.setdefault(assign_m.group("var"), {})[assign_m.group("state")] = (
                    line_no,
                    assign_m.group("id"),
                )
    return sub_resources, variation_styles


def _check_theme_button_parity_and_scroll_padding(
    rel: str,
    text: str,
    cfg: UiChromeGateConfig,
    diags: list[UiChromeDiagnostic],
) -> None:
    sub_resources, variation_styles = _parse_theme_subresources(text)
    if cfg.check_button_state_parity:
        if cfg.button_variations:
            target_vars = list(cfg.button_variations)
        else:
            target_vars = [
                var_name
                for var_name, styles in sorted(variation_styles.items())
                if sum(
                    1
                    for st in _BUTTON_STATES
                    if st in styles and sub_resources.get(styles[st][1], {}).get("type") == "StyleBoxTexture"
                )
                >= 2
            ]
        for var_name in target_vars:
            styles = variation_styles.get(var_name, {})
            states = list(_BUTTON_STATES) + (["hover_pressed"] if "hover_pressed" in styles else [])
            ref_tex: tuple[float, ...] | None = None
            ref_cnt: tuple[float, ...] | None = None
            ref_state: str | None = None
            for state in states:
                entry_ref = styles.get(state)
                if entry_ref is None:
                    if cfg.button_variations:
                        diags.append(UiChromeDiagnostic(rel, 1, "UIB006", f"{var_name}/styles/{state} is missing StyleBoxTexture."))
                    continue
                line_no, sub_id = entry_ref
                sub = sub_resources.get(sub_id)
                if sub is None or sub["type"] != "StyleBoxTexture" or not sub["texture"]:
                    diags.append(UiChromeDiagnostic(rel, line_no, "UIB006", f"{var_name}/styles/{state} must be a textured StyleBoxTexture."))
                    continue
                props = sub["props"]
                assert isinstance(props, dict)
                tex_m = tuple(float(props.get(f"texture_margin_{e}", 0.0)) for e in _MARGIN_EDGES)
                cnt_m = tuple(float(props.get(f"content_margin_{e}", 0.0)) for e in _MARGIN_EDGES)
                for edge, tm, cm in zip(_MARGIN_EDGES, tex_m, cnt_m):
                    if tm <= 0.0 or cm < tm:
                        diags.append(
                            UiChromeDiagnostic(
                                rel,
                                line_no,
                                "UIB006",
                                f"{var_name}/styles/{state} invalid {edge} margins (texture_margin={tm:g}, content_margin={cm:g}).",
                            )
                        )
                if ref_tex is None:
                    ref_tex, ref_cnt, ref_state = tex_m, cnt_m, state
                elif tex_m != ref_tex or cnt_m != ref_cnt:
                    diags.append(
                        UiChromeDiagnostic(
                            rel,
                            line_no,
                            "UIB006",
                            f"{var_name}/styles/{state} 9-slice margins mismatch '{ref_state}' state.",
                        )
                    )

    if cfg.min_scroll_right_padding is not None:
        scroll_styles = variation_styles.get("ScrollContainer", {})
        panel_ref = scroll_styles.get("panel")
        if panel_ref is not None:
            line_no, sub_id = panel_ref
            sub = sub_resources.get(sub_id)
            if sub is not None:
                props = sub["props"]
                assert isinstance(props, dict)
                right_pad = float(props.get("content_margin_right", 0.0))
                if right_pad < cfg.min_scroll_right_padding:
                    diags.append(
                        UiChromeDiagnostic(
                            rel,
                            line_no,
                            "UIB007",
                            f"ScrollContainer/styles/panel content_margin_right ({right_pad:g}) is below minimum {cfg.min_scroll_right_padding:g}px.",
                        )
                    )


def _check_flat_button_overrides(
    root: Path,
    cfg: UiChromeGateConfig,
    diags: list[UiChromeDiagnostic],
) -> None:
    if not cfg.forbid_flat_button_overrides:
        return
    allow = set(cfg.flat_button_allowlist)
    scan_dirs = cfg.source_dirs or cfg.resource_dirs
    for base in scan_dirs:
        base_dir = root / base
        if not base_dir.is_dir():
            continue
        for cs_path in sorted(base_dir.rglob("*.cs")):
            rel = cs_path.relative_to(root).as_posix()
            rel_slash = "/" + rel
            if any(seg in rel_slash for seg in cfg.skip_dir_segments) or rel in allow:
                continue
            raw = cs_path.read_text(encoding="utf-8", errors="replace")
            raw_lines = raw.splitlines()
            clean = strip_cs_comments(raw)
            for m in _STYLEBOX_OVERRIDE_CALL_RE.finditer(clean):
                args = split_call_args(clean, m.end())
                if not args or len(args) < 2:
                    continue
                sm = _BUTTON_STATE_ARG_RE.match(args[0].strip())
                if sm and _FLAT_STYLEBOX_EXPR_RE.search(args[1]):
                    line_no = clean.count("\n", 0, m.start()) + 1
                    if 1 <= line_no <= len(raw_lines) and _CHROME_IGNORE_MARKER in raw_lines[line_no - 1]:
                        continue
                    diags.append(
                        UiChromeDiagnostic(
                            rel,
                            line_no,
                            "UIB008",
                            f"Overrides button state '{sm.group(1)}' with a flat StyleBox; use a 9-slice ThemeTypeVariation.",
                        )
                    )


def _check_cs_border_floor(
    root: Path,
    cfg: UiChromeGateConfig,
    diags: list[UiChromeDiagnostic],
) -> None:
    if cfg.min_stylebox_border_width is None:
        return
    scan_dirs = cfg.source_dirs or cfg.resource_dirs
    for base in scan_dirs:
        base_dir = root / base
        if not base_dir.is_dir():
            continue
        for cs_path in sorted(base_dir.rglob("*.cs")):
            rel = cs_path.relative_to(root).as_posix()
            rel_slash = "/" + rel
            if any(seg in rel_slash for seg in cfg.skip_dir_segments):
                continue
            raw = cs_path.read_text(encoding="utf-8", errors="replace")
            raw_lines = raw.splitlines()
            clean = strip_cs_comments(raw)
            for rx in (_CS_BORDER_WIDTH_ASSIGN_RE, _CS_SET_BORDER_ALL_RE):
                for m in rx.finditer(clean):
                    val = float(m.group(1).replace("_", ""))
                    if 0.0 < val < cfg.min_stylebox_border_width:
                        ln = clean.count("\n", 0, m.start()) + 1
                        if 1 <= ln <= len(raw_lines) and _CHROME_IGNORE_MARKER in raw_lines[ln - 1]:
                            continue
                        diags.append(UiChromeDiagnostic(
                            rel,
                            ln,
                            "UIB010",
                            f"StyleBoxFlat border width {val:g}px is below minimum visible border floor {cfg.min_stylebox_border_width:g}px.",
                        ))


def _check_png_import_mipmaps(
    root: Path,
    cfg: UiChromeGateConfig,
    diags: list[UiChromeDiagnostic],
) -> None:
    if not cfg.check_png_import_no_mipmaps:
        return
    scan_dirs = cfg.png_import_dirs or cfg.resource_dirs
    for base in scan_dirs:
        base_dir = root / base
        if not base_dir.is_dir():
            continue
        for imp_path in sorted(base_dir.rglob("*.png.import")):
            rel = imp_path.relative_to(root).as_posix()
            rel_slash = "/" + rel
            if any(seg in rel_slash for seg in cfg.skip_dir_segments):
                continue
            in_params = False
            for line_no, raw in enumerate(imp_path.read_text(encoding="utf-8", errors="replace").splitlines(), start=1):
                s = raw.strip()
                if s.startswith("["):
                    in_params = s == "[params]"
                    continue
                if in_params and re.match(r"^mipmaps/generate\s*=\s*true\b", s, re.IGNORECASE):
                    diags.append(UiChromeDiagnostic(
                        rel,
                        line_no,
                        "UIB011",
                        f"UI texture import '{rel}' enables mipmaps/generate=true; set mipmaps/generate=false for crisp UI chrome.",
                    ))


def check_ui_chrome_gate(
    root: Path,
    config: UiChromeGateConfig | None = None,
    *,
    extra_rules: Mapping[str, UiChromeRuleFn] | Sequence[UiChromeRuleFn] | None = None,
) -> tuple[list[UiChromeDiagnostic], dict[str, int]]:
    """Run UIB001..UIB011 checks plus any registered or per-call custom rules."""
    cfg = config or UiChromeGateConfig()
    diags: list[UiChromeDiagnostic] = []
    assets_checked = _check_nine_slice_assets(root, cfg, diags)

    for rel in cfg.required_assets:
        if not (root / rel).is_file():
            diags.append(UiChromeDiagnostic(rel, 1, "UIB005", f"Required UI chrome asset is missing: '{rel}'."))

    resources_scanned = 0
    parity_targets = set(cfg.parity_theme_files)
    checked_parity: set[str] = set()
    for base in cfg.resource_dirs:
        base_dir = root / base
        if not base_dir.is_dir():
            continue
        for suffix in ("*.tres", "*.tscn"):
            for path in sorted(base_dir.rglob(suffix)):
                rel_slash = "/" + path.relative_to(root).as_posix()
                if any(seg in rel_slash for seg in cfg.skip_dir_segments):
                    continue
                resources_scanned += 1
                rel = path.relative_to(root).as_posix()
                text = path.read_text(encoding="utf-8", errors="replace")
                _scan_resource_file(rel, text, diags, min_border_width=cfg.min_stylebox_border_width)
                if path.suffix == ".tres" and (
                    (cfg.check_button_state_parity and (not parity_targets or rel in parity_targets))
                    or cfg.min_scroll_right_padding is not None
                ):
                    checked_parity.add(rel)
                    _check_theme_button_parity_and_scroll_padding(rel, text, cfg, diags)

    for rel in sorted(parity_targets - checked_parity):
        p = root / rel
        if not p.is_file():
            diags.append(UiChromeDiagnostic(rel, 1, "UIB006", f"Configured parity theme file not found: '{rel}'."))
        else:
            _check_theme_button_parity_and_scroll_padding(rel, p.read_text(encoding="utf-8", errors="replace"), cfg, diags)

    _check_flat_button_overrides(root, cfg, diags)
    _check_cs_border_floor(root, cfg, diags)
    _check_png_import_mipmaps(root, cfg, diags)

    custom_rules = _iter_custom_rules(extra_rules)
    for rule_fn in custom_rules:
        diags.extend(rule_fn(root, cfg))

    diags = sorted(set(diags), key=lambda d: (d.path, d.line, d.code, d.message))
    stats = {
        "resourcesScanned": resources_scanned,
        "nineSliceAssetsChecked": assets_checked,
        "customRulesExecuted": len(custom_rules),
    }
    return diags, stats


_CONFIG_ALLOWED_KEYS = frozenset({
    "schemaVersion",
    "resource_dirs",
    "required_assets",
    "alpha_bleed_threshold",
    "nine_slice_assets",
    "assets",
})
_ASSET_SPEC_ALLOWED_KEYS = frozenset({
    "rel_path",
    "file",
    "name",
    "width",
    "height",
    "supersample",
    "margin_left",
    "margin_top",
    "margin_right",
    "margin_bottom",
    "require_transparent_outer_border",
})


def parse_nine_slice_asset_spec(
    item: object,
    *,
    root: Path | None = None,
    config_dir: Path | None = None,
) -> NineSliceAssetSpec:
    """Parse one 9-slice manifest entry, supporting canonical ``rel_path`` and legacy ``file`` keys."""
    if not isinstance(item, Mapping):
        raise ValueError("Each nine_slice_assets entry must be a JSON object.")
    unknown = set(item) - _ASSET_SPEC_ALLOWED_KEYS
    if unknown:
        raise ValueError(f"Unsupported NineSliceAssetSpec field(s): {', '.join(sorted(unknown))}.")
    raw_rel = item.get("rel_path") if "rel_path" in item else item.get("file")
    if not isinstance(raw_rel, str) or not raw_rel.strip():
        raise ValueError("NineSliceAssetSpec entry requires a non-empty 'rel_path' (or legacy 'file') string.")
    rel_path = raw_rel.strip().replace("\\", "/")
    if root is not None and config_dir is not None and not (root / rel_path).is_file():
        candidate = (config_dir / rel_path).resolve()
        resolved_root = root.resolve()
        if candidate.is_file() and candidate.is_relative_to(resolved_root):
            rel_path = candidate.relative_to(resolved_root).as_posix()

    margins: dict[str, int] = {}
    for key in ("margin_left", "margin_top", "margin_right", "margin_bottom"):
        if key not in item:
            raise ValueError(f"NineSliceAssetSpec '{rel_path}' is missing required field '{key}'.")
        val = item[key]
        if isinstance(val, bool) or not isinstance(val, int):
            raise ValueError(f"NineSliceAssetSpec '{rel_path}' field '{key}' must be an integer.")
        margins[key] = val

    req_border = item.get("require_transparent_outer_border", False)
    if not isinstance(req_border, bool):
        raise ValueError(f"NineSliceAssetSpec '{rel_path}' field 'require_transparent_outer_border' must be a boolean.")

    return NineSliceAssetSpec(
        rel_path=rel_path,
        margin_left=margins["margin_left"],
        margin_top=margins["margin_top"],
        margin_right=margins["margin_right"],
        margin_bottom=margins["margin_bottom"],
        require_transparent_outer_border=req_border,
    )


def load_chrome_gate_config(config_path: Path, *, root: Path) -> dict[str, object]:
    """Load a UI chrome gate JSON config or baked manifest, preserving backward compat for ``assets``/``file``."""
    resolved_cfg = config_path if config_path.is_absolute() else root / config_path
    raw = json.loads(resolved_cfg.read_text(encoding="utf-8"))
    if not isinstance(raw, dict):
        raise ValueError("UiChromeGateConfig JSON root must be an object.")
    unknown = set(raw) - _CONFIG_ALLOWED_KEYS
    if unknown:
        raise ValueError(f"Unsupported UiChromeGateConfig field(s): {', '.join(sorted(unknown))}.")
    if "nine_slice_assets" in raw and "assets" in raw:
        raise ValueError("UiChromeGateConfig cannot specify both 'nine_slice_assets' and legacy 'assets'.")

    cfg_kwargs: dict[str, object] = {}
    if "resource_dirs" in raw:
        if not isinstance(raw["resource_dirs"], list):
            raise ValueError("UiChromeGateConfig field 'resource_dirs' must be a list.")
        cfg_kwargs["resource_dirs"] = tuple(raw["resource_dirs"])
    if "required_assets" in raw:
        if not isinstance(raw["required_assets"], list):
            raise ValueError("UiChromeGateConfig field 'required_assets' must be a list.")
        cfg_kwargs["required_assets"] = tuple(raw["required_assets"])
    if "alpha_bleed_threshold" in raw:
        val = raw["alpha_bleed_threshold"]
        if isinstance(val, bool) or not isinstance(val, int):
            raise ValueError("UiChromeGateConfig field 'alpha_bleed_threshold' must be an integer.")
        cfg_kwargs["alpha_bleed_threshold"] = val

    raw_assets = raw.get("nine_slice_assets") if "nine_slice_assets" in raw else raw.get("assets")
    if raw_assets is not None:
        if not isinstance(raw_assets, list):
            raise ValueError("UiChromeGateConfig 'nine_slice_assets' must be a list.")
        cfg_kwargs["nine_slice_assets"] = tuple(
            parse_nine_slice_asset_spec(item, root=root, config_dir=resolved_cfg.resolve().parent)
            for item in raw_assets
        )
    return cfg_kwargs


def cli_main(argv: list[str] | None = None) -> int:
    """CLI entrypoint for UIB001..UIB005 UI chrome safety checks."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path.cwd(), help="Repository root directory.")
    parser.add_argument("--config", type=Path, default=None, help="Optional JSON config file specifying nine_slice_assets, required_assets, and resource_dirs.")
    parser.add_argument("--resource-dir", action="append", dest="resource_dirs", default=None, help="Directory to scan for .tres/.tscn files.")
    parser.add_argument("--json", action="store_true", help="Emit JSON output.")
    args = parser.parse_args(argv)

    root = args.root.resolve()
    try:
        cfg_kwargs: dict[str, object] = {}
        if args.config is not None:
            cfg_kwargs.update(load_chrome_gate_config(args.config, root=root))
        if args.resource_dirs:
            cfg_kwargs["resource_dirs"] = tuple(args.resource_dirs)

        diags, stats = check_ui_chrome_gate(root, UiChromeGateConfig(**cfg_kwargs))  # type: ignore[arg-type]
    except (FileNotFoundError, OSError, TypeError, ValueError, json.JSONDecodeError) as exc:
        if args.json:
            print(json.dumps({"verdict": "fail", "error": str(exc), "stats": {}, "diagnostics": []}, indent=2, ensure_ascii=False))
        else:
            print(f"UiChromeGate error: {exc}", file=sys.stderr)
        return 1
    if args.json:
        payload = {
            "verdict": "pass" if not diags else "fail",
            "stats": stats,
            "diagnostics": [
                {"path": d.path, "line": d.line, "code": d.code, "message": d.message}
                for d in diags
            ],
        }
        print(json.dumps(payload, indent=2, ensure_ascii=False))
    else:
        for d in diags:
            print(f"{d.path}:{d.line}:1: {d.code} {d.message}", file=sys.stderr)
        print(f"UiChromeGate: {stats['resourcesScanned']} resources, {stats['nineSliceAssetsChecked']} 9-slice asset(s), {len(diags)} violation(s).")
    return 0 if not diags else 1
