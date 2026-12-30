# Copyright (c) 2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Deterministic 4x-supersampled procedural 9-slice UI chrome PNG baker (stdlib-only)."""
from __future__ import annotations

import argparse
from collections.abc import Sequence
from dataclasses import dataclass
import json
import math
from pathlib import Path
import sys

from .png_io import PngImage, write_png

RgbaColor = tuple[int, int, int, int]


@dataclass(frozen=True)
class NineSliceBakeSpec:
    """Geometry, shading, and output budget for a procedural 9-slice chrome PNG."""

    name: str
    width: int = 64
    height: int = 64
    corner_radius: float = 8.0
    border_width: float = 2.0
    outer_padding: int = 1
    supersample: int = 4
    fill_top: RgbaColor = (26, 32, 46, 245)
    fill_bottom: RgbaColor = (18, 22, 34, 248)
    border_color: RgbaColor = (96, 118, 152, 255)
    inner_highlight: RgbaColor = (168, 194, 232, 72)
    shadow_color: RgbaColor = (0, 0, 0, 96)
    shadow_offset_y: float = 1.5

    def recommended_margins(self) -> tuple[int, int, int, int]:
        """Return safe 9-slice ``(left, top, right, bottom)`` texture margins compatible with UIB001."""
        side = max(1, int(math.ceil(self.outer_padding + self.corner_radius + self.border_width)))
        max_h = max(1, (self.width - 1) // 2)
        max_v = max(1, (self.height - 1) // 2)
        lr = min(side, max_h)
        tb = min(side, max_v)
        return (lr, tb, lr, tb)


def _validate_spec(spec: NineSliceBakeSpec) -> None:
    if not spec.name.strip():
        raise ValueError("NineSliceBakeSpec.name must be non-empty.")
    if spec.width < 8 or spec.height < 8:
        raise ValueError(f"Chrome dimensions must be at least 8x8 (got {spec.width}x{spec.height}).")
    if spec.supersample < 1 or spec.supersample > 8:
        raise ValueError(f"supersample must be within [1, 8] (got {spec.supersample}).")
    if spec.outer_padding < 0:
        raise ValueError("outer_padding must be >= 0.")
    if spec.outer_padding * 2 >= min(spec.width, spec.height):
        raise ValueError("outer_padding leaves no interior drawable area.")
    if spec.corner_radius < 0.0 or spec.border_width < 0.0:
        raise ValueError("corner_radius and border_width must be non-negative.")


def _rounded_rect_sdf(px: float, py: float, cx: float, cy: float, half_w: float, half_h: float, radius: float) -> float:
    r = min(radius, half_w, half_h)
    dx = abs(px - cx) - (half_w - r)
    dy = abs(py - cy) - (half_h - r)
    outside = math.hypot(max(dx, 0.0), max(dy, 0.0))
    inside = min(max(dx, dy), 0.0)
    return outside + inside - r


def _blend_over(dst: tuple[float, float, float, float], src: RgbaColor) -> tuple[float, float, float, float]:
    sa = src[3] / 255.0
    if sa <= 0.0:
        return dst
    da = dst[3]
    out_a = sa + da * (1.0 - sa)
    if out_a <= 0.0:
        return (0.0, 0.0, 0.0, 0.0)
    r = (src[0] * sa + dst[0] * da * (1.0 - sa)) / out_a
    g = (src[1] * sa + dst[1] * da * (1.0 - sa)) / out_a
    b = (src[2] * sa + dst[2] * da * (1.0 - sa)) / out_a
    return (r, g, b, out_a)


def _lerp_color(top: RgbaColor, bottom: RgbaColor, t: float) -> RgbaColor:
    clamped = max(0.0, min(1.0, t))
    return (
        int(round(top[0] + (bottom[0] - top[0]) * clamped)),
        int(round(top[1] + (bottom[1] - top[1]) * clamped)),
        int(round(top[2] + (bottom[2] - top[2]) * clamped)),
        int(round(top[3] + (bottom[3] - top[3]) * clamped)),
    )


def _sample_pixel(spec: NineSliceBakeSpec, sx: float, sy: float) -> tuple[float, float, float, float]:
    pad = float(spec.outer_padding)
    # Keep the outer padding strictly transparent so UIB002 alpha-bleed checks pass.
    if sx < pad or sy < pad or sx > (spec.width - pad) or sy > (spec.height - pad):
        return (0.0, 0.0, 0.0, 0.0)

    cx = spec.width * 0.5
    cy = spec.height * 0.5
    half_w = (spec.width * 0.5) - pad
    half_h = (spec.height * 0.5) - pad - max(0.0, spec.shadow_offset_y * 0.5)
    body_cy = cy - max(0.0, spec.shadow_offset_y * 0.25)

    acc: tuple[float, float, float, float] = (0.0, 0.0, 0.0, 0.0)

    if spec.shadow_color[3] > 0 and spec.shadow_offset_y > 0.0:
        shadow_d = _rounded_rect_sdf(sx, sy - spec.shadow_offset_y, cx, body_cy, half_w, half_h, spec.corner_radius)
        if shadow_d <= 0.0:
            acc = _blend_over(acc, spec.shadow_color)

    dist = _rounded_rect_sdf(sx, sy, cx, body_cy, half_w, half_h, spec.corner_radius)
    if dist > 0.0:
        return acc

    if dist >= -spec.border_width:
        return _blend_over(acc, spec.border_color)

    grad_t = (sy - (body_cy - half_h)) / max(1e-6, 2.0 * half_h)
    fill = _lerp_color(spec.fill_top, spec.fill_bottom, grad_t)
    acc = _blend_over(acc, fill)

    # Subtle top inner bevel highlight for non-flat sculpted depth.
    inner_edge = dist + spec.border_width
    if spec.inner_highlight[3] > 0 and inner_edge >= -1.25 and sy < body_cy:
        acc = _blend_over(acc, spec.inner_highlight)

    return acc


def bake_nine_slice(spec: NineSliceBakeSpec) -> PngImage:
    """Render a deterministic supersampled 9-slice chrome asset into an RGBA8 :class:`PngImage`."""
    _validate_spec(spec)
    ss = spec.supersample
    inv_samples = 1.0 / (ss * ss)
    pixels = bytearray(spec.width * spec.height * 4)

    for y in range(spec.height):
        for x in range(spec.width):
            sum_r = sum_g = sum_b = sum_a = 0.0
            for sy_i in range(ss):
                sy = y + (sy_i + 0.5) / ss
                for sx_i in range(ss):
                    sx = x + (sx_i + 0.5) / ss
                    r, g, b, a = _sample_pixel(spec, sx, sy)
                    sum_r += r * a
                    sum_g += g * a
                    sum_b += b * a
                    sum_a += a

            avg_a = sum_a * inv_samples
            off = ((y * spec.width) + x) * 4
            if avg_a <= 1e-6:
                pixels[off:off + 4] = b"\x00\x00\x00\x00"
            else:
                out_r = max(0, min(255, int(round((sum_r * inv_samples) / avg_a))))
                out_g = max(0, min(255, int(round((sum_g * inv_samples) / avg_a))))
                out_b = max(0, min(255, int(round((sum_b * inv_samples) / avg_a))))
                out_a = max(0, min(255, int(round(avg_a * 255.0))))
                pixels[off] = out_r
                pixels[off + 1] = out_g
                pixels[off + 2] = out_b
                pixels[off + 3] = out_a

    return PngImage(width=spec.width, height=spec.height, pixels=bytes(pixels))


def _resolve_output_path(output_dir: Path, asset_name: str) -> tuple[str, Path]:
    if not isinstance(asset_name, str) or not asset_name.strip():
        raise ValueError("NineSliceBakeSpec.name must be a non-empty relative asset name.")
    normalized = asset_name.strip().replace("\\", "/")
    filename = normalized if normalized.endswith(".png") else f"{normalized}.png"
    raw_path = Path(filename)
    if raw_path.is_absolute() or (len(filename) >= 2 and filename[1] == ":"):
        raise ValueError(f"Asset name '{asset_name}' must be relative, not absolute.")
    if any(part in ("..", "") for part in raw_path.parts):
        raise ValueError(f"Asset name '{asset_name}' cannot contain parent directory traversal ('..').")
    resolved_out = output_dir.resolve()
    resolved_dest = (resolved_out / raw_path).resolve()
    try:
        resolved_dest.relative_to(resolved_out)
    except ValueError as exc:
        raise ValueError(f"Asset name '{asset_name}' escapes output directory '{resolved_out}'.") from exc
    if resolved_dest == resolved_out:
        raise ValueError(f"Asset name '{asset_name}' must resolve to a file inside '{resolved_out}'.")
    return raw_path.as_posix(), resolved_dest


def bake_chrome_batch(
    specs: Sequence[NineSliceBakeSpec],
    output_dir: Path,
    *,
    manifest_path: Path | None = None,
    root: Path | None = None,
) -> list[dict[str, object]]:
    """Bake a sequence of 9-slice chrome PNGs into ``output_dir`` and optionally emit a JSON margin manifest."""
    resolved_out = output_dir.resolve()
    resolved_root = root.resolve() if root is not None else None
    resolved_out.mkdir(parents=True, exist_ok=True)
    planned = [(spec, *_resolve_output_path(resolved_out, spec.name)) for spec in specs]
    records: list[dict[str, object]] = []
    for spec, filename, dest in planned:
        image = bake_nine_slice(spec)
        dest.parent.mkdir(parents=True, exist_ok=True)
        write_png(dest, image, include_alpha=True)
        ml, mt, mr, mb = spec.recommended_margins()
        rel_path = filename
        if resolved_root is not None:
            try:
                rel_path = dest.relative_to(resolved_root).as_posix()
            except ValueError:
                rel_path = filename
        records.append({
            "name": spec.name,
            "rel_path": rel_path,
            "file": filename,
            "width": image.width,
            "height": image.height,
            "supersample": spec.supersample,
            "margin_left": ml,
            "margin_top": mt,
            "margin_right": mr,
            "margin_bottom": mb,
            "require_transparent_outer_border": spec.outer_padding >= 1,
        })

    if manifest_path is not None:
        manifest_path.parent.mkdir(parents=True, exist_ok=True)
        manifest_path.write_text(
            json.dumps({"schemaVersion": 1, "nine_slice_assets": records}, indent=2, ensure_ascii=False) + "\n",
            encoding="utf-8",
            newline="\n",
        )
    return records


def _parse_color(raw: object, default: RgbaColor) -> RgbaColor:
    if raw is None:
        return default
    if isinstance(raw, (list, tuple)) and len(raw) == 4:
        values = tuple(int(v) for v in raw)
        if any(v < 0 or v > 255 for v in values):
            raise ValueError(f"RGBA channel out of range [0, 255]: {values}")
        return values  # type: ignore[return-value]
    raise ValueError(f"Color must be a 4-element [r, g, b, a] list, got {raw!r}.")


def cli_main(argv: list[str] | None = None) -> int:
    """CLI entrypoint for baking procedural 4x-supersampled 9-slice UI chrome PNGs from a JSON spec."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--spec", type=Path, required=True, help="JSON spec file listing 9-slice chrome assets.")
    parser.add_argument("--out-dir", type=Path, required=True, help="Output directory for baked PNGs.")
    parser.add_argument("--manifest", type=Path, default=None, help="Optional output JSON margin manifest path.")
    parser.add_argument("--root", type=Path, default=None, help="Optional repository root used to compute repo-relative rel_path in manifest.")
    parser.add_argument("--json", action="store_true", help="Emit structured JSON summary.")
    args = parser.parse_args(argv)

    try:
        raw = json.loads(args.spec.read_text(encoding="utf-8"))
        items = raw.get("assets") if isinstance(raw, dict) else raw
        if not isinstance(items, list):
            raise ValueError("Spec JSON must be a list of asset definitions or an object containing an 'assets' list.")
        defaults = NineSliceBakeSpec(name="default")
        specs: list[NineSliceBakeSpec] = []
        for entry in items:
            if not isinstance(entry, dict) or "name" not in entry:
                raise ValueError("Each asset entry must be an object containing 'name'.")
            specs.append(NineSliceBakeSpec(
                name=str(entry["name"]),
                width=int(entry.get("width", defaults.width)),
                height=int(entry.get("height", defaults.height)),
                corner_radius=float(entry.get("corner_radius", defaults.corner_radius)),
                border_width=float(entry.get("border_width", defaults.border_width)),
                outer_padding=int(entry.get("outer_padding", defaults.outer_padding)),
                supersample=int(entry.get("supersample", defaults.supersample)),
                fill_top=_parse_color(entry.get("fill_top"), defaults.fill_top),
                fill_bottom=_parse_color(entry.get("fill_bottom"), defaults.fill_bottom),
                border_color=_parse_color(entry.get("border_color"), defaults.border_color),
                inner_highlight=_parse_color(entry.get("inner_highlight"), defaults.inner_highlight),
                shadow_color=_parse_color(entry.get("shadow_color"), defaults.shadow_color),
                shadow_offset_y=float(entry.get("shadow_offset_y", defaults.shadow_offset_y)),
            ))
        records = bake_chrome_batch(specs, args.out_dir, manifest_path=args.manifest, root=args.root)
    except (FileNotFoundError, OSError, TypeError, ValueError, json.JSONDecodeError) as exc:
        if args.json:
            print(json.dumps({"verdict": "fail", "error": str(exc), "assets": []}, indent=2, ensure_ascii=False))
        else:
            print(f"BakeUiChrome error: {exc}", file=sys.stderr)
        return 1

    if args.json:
        print(json.dumps({"verdict": "pass", "assets": records}, indent=2, ensure_ascii=False))
    else:
        print(f"BakeUiChrome: baked {len(records)} 9-slice chrome asset(s) to {args.out_dir}.")
    return 0
