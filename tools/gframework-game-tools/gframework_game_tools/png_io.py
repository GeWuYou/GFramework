# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Pure-Python (stdlib-only) PNG reader and writer supporting 8-bit PNG images."""
from __future__ import annotations

from dataclasses import dataclass
from pathlib import Path
import struct
import zlib

PNG_SIGNATURE = b"\x89PNG\r\n\x1a\n"
MAX_PNG_DIMENSION = 16384
MAX_PNG_PIXELS = 64 * 1024 * 1024
MAX_PNG_RAW_BYTES = 256 * 1024 * 1024
_CHANNELS_BY_COLOR_TYPE = {
    0: 1,  # Grayscale
    2: 3,  # Truecolor (RGB)
    3: 1,  # Indexed-color (palette)
    4: 2,  # Grayscale + Alpha
    6: 4,  # Truecolor + Alpha (RGBA)
}


@dataclass(frozen=True)
class PngImage:
    """Decoded 8-bit RGBA image in row-major order."""

    width: int
    height: int
    pixels: bytes

    def pixel_at(self, x: int, y: int) -> tuple[int, int, int, int]:
        """Return the ``(r, g, b, a)`` tuple at pixel coordinates ``(x, y)``."""
        if not (0 <= x < self.width and 0 <= y < self.height):
            raise IndexError(f"Pixel ({x}, {y}) out of bounds for {self.width}x{self.height}.")
        offset = ((y * self.width) + x) * 4
        return (
            self.pixels[offset],
            self.pixels[offset + 1],
            self.pixels[offset + 2],
            self.pixels[offset + 3],
        )


def _paeth(a: int, b: int, c: int) -> int:
    p = a + b - c
    pa = abs(p - a)
    pb = abs(p - b)
    pc = abs(p - c)
    if pa <= pb and pa <= pc:
        return a
    if pb <= pc:
        return b
    return c


def _unfilter_scanlines(raw: bytes, width: int, height: int, bpp: int) -> bytes:
    stride = width * bpp
    expected = height * (stride + 1)
    if len(raw) != expected:
        raise ValueError(f"Decompressed PNG payload length {len(raw)} does not match expected {expected}.")
    out = bytearray(height * stride)
    prev_row = bytearray(stride)
    pos = 0
    for y in range(height):
        ftype = raw[pos]
        pos += 1
        row = bytearray(raw[pos:pos + stride])
        pos += stride
        if ftype == 0:
            pass
        elif ftype == 1:
            for i in range(bpp, stride):
                row[i] = (row[i] + row[i - bpp]) & 0xFF
        elif ftype == 2:
            for i in range(stride):
                row[i] = (row[i] + prev_row[i]) & 0xFF
        elif ftype == 3:
            for i in range(stride):
                left = row[i - bpp] if i >= bpp else 0
                row[i] = (row[i] + ((left + prev_row[i]) >> 1)) & 0xFF
        elif ftype == 4:
            for i in range(stride):
                left = row[i - bpp] if i >= bpp else 0
                up = prev_row[i]
                up_left = prev_row[i - bpp] if i >= bpp else 0
                row[i] = (row[i] + _paeth(left, up, up_left)) & 0xFF
        else:
            raise ValueError(f"Unsupported PNG filter type {ftype} on row {y}.")
        row_start = y * stride
        out[row_start:row_start + stride] = row
        prev_row = row
    return bytes(out)


def _to_rgba8(
    unfiltered: bytes,
    width: int,
    height: int,
    color_type: int,
    palette: bytes | None,
    trns: bytes | None,
) -> bytes:
    count = width * height
    if color_type == 6:
        return unfiltered
    rgba = bytearray(count * 4)
    if color_type == 2:
        trans_rgb = struct.unpack(">HHH", trns[:6]) if trns and len(trns) >= 6 else None
        for idx in range(count):
            s = idx * 3
            d = idx * 4
            r, g, b = unfiltered[s], unfiltered[s + 1], unfiltered[s + 2]
            alpha = 0 if trans_rgb is not None and (r, g, b) == trans_rgb else 255
            rgba[d:d + 4] = bytes((r, g, b, alpha))
    elif color_type == 0:
        trans_gray = struct.unpack(">H", trns[:2])[0] if trns and len(trns) >= 2 else None
        for idx in range(count):
            g = unfiltered[idx]
            d = idx * 4
            alpha = 0 if trans_gray is not None and g == trans_gray else 255
            rgba[d:d + 4] = bytes((g, g, g, alpha))
    elif color_type == 4:
        for idx in range(count):
            s = idx * 2
            d = idx * 4
            g, a = unfiltered[s], unfiltered[s + 1]
            rgba[d:d + 4] = bytes((g, g, g, a))
    elif color_type == 3:
        if palette is None or len(palette) % 3 != 0:
            raise ValueError("Indexed PNG is missing a valid PLTE chunk.")
        num_entries = len(palette) // 3
        for idx in range(count):
            p_idx = unfiltered[idx]
            if p_idx >= num_entries:
                raise ValueError(f"Palette index {p_idx} out of range (entries={num_entries}).")
            p_off = p_idx * 3
            alpha = trns[p_idx] if trns is not None and p_idx < len(trns) else 255
            d = idx * 4
            rgba[d:d + 4] = bytes((palette[p_off], palette[p_off + 1], palette[p_off + 2], alpha))
    else:
        raise ValueError(f"Unsupported PNG color type {color_type}.")
    return bytes(rgba)


def read_png(source: Path | bytes) -> PngImage:
    """Decode an 8-bit non-interlaced PNG file or byte payload into an RGBA8 :class:`PngImage`."""
    data = source.read_bytes() if isinstance(source, Path) else bytes(source)
    if len(data) < len(PNG_SIGNATURE) or data[:8] != PNG_SIGNATURE:
        raise ValueError("Input does not start with a valid PNG signature.")

    pos = 8
    width = height = 0
    bit_depth = color_type = interlace = -1
    ihdr_seen = False
    iend_seen = False
    palette: bytes | None = None
    trns: bytes | None = None
    idat_parts: list[bytes] = []

    while pos + 8 <= len(data):
        length, chunk_type = struct.unpack(">I4s", data[pos:pos + 8])
        pos += 8
        chunk_end = pos + length
        if chunk_end + 4 > len(data):
            raise ValueError(f"Truncated PNG chunk {chunk_type!r}.")
        payload = data[pos:chunk_end]
        expected_crc = struct.unpack(">I", data[chunk_end:chunk_end + 4])[0]
        actual_crc = zlib.crc32(chunk_type + payload) & 0xFFFFFFFF
        if actual_crc != expected_crc:
            raise ValueError(f"CRC mismatch in PNG chunk {chunk_type!r}.")
        pos = chunk_end + 4

        if chunk_type == b"IHDR":
            if ihdr_seen or length != 13:
                raise ValueError("Invalid or duplicate IHDR chunk.")
            width, height, bit_depth, color_type, compression, flt, interlace = struct.unpack(">IIBBBBB", payload)
            if width <= 0 or height <= 0:
                raise ValueError(f"Invalid PNG dimensions {width}x{height}.")
            if compression != 0 or flt != 0:
                raise ValueError("Unsupported PNG compression or filter method.")
            if bit_depth != 8:
                raise ValueError(f"Only 8-bit PNG images are supported (got bit_depth={bit_depth}).")
            if interlace != 0:
                raise ValueError("Interlaced PNG images are not supported.")
            if color_type not in _CHANNELS_BY_COLOR_TYPE:
                raise ValueError(f"Unsupported PNG color type {color_type}.")
            ihdr_seen = True
        elif chunk_type == b"PLTE":
            palette = payload
        elif chunk_type == b"tRNS":
            trns = payload
        elif chunk_type == b"IDAT":
            idat_parts.append(payload)
        elif chunk_type == b"IEND":
            iend_seen = True
            break

    if not ihdr_seen or not iend_seen or not idat_parts:
        raise ValueError("PNG image is missing required IHDR, IDAT, or IEND chunks.")

    if width > MAX_PNG_DIMENSION or height > MAX_PNG_DIMENSION:
        raise ValueError(
            f"PNG dimensions {width}x{height} exceed maximum allowed {MAX_PNG_DIMENSION}x{MAX_PNG_DIMENSION}."
        )
    if width * height > MAX_PNG_PIXELS:
        raise ValueError(f"PNG pixel count {width * height} exceeds maximum allowed {MAX_PNG_PIXELS}.")
    bpp = _CHANNELS_BY_COLOR_TYPE[color_type]
    expected_raw = height * (width * bpp + 1)
    if expected_raw > MAX_PNG_RAW_BYTES:
        raise ValueError(f"PNG uncompressed payload size {expected_raw} exceeds maximum allowed {MAX_PNG_RAW_BYTES}.")

    decompressor = zlib.decompressobj()
    try:
        raw = decompressor.decompress(b"".join(idat_parts), expected_raw + 1)
        if len(raw) <= expected_raw:
            raw += decompressor.flush(expected_raw + 1 - len(raw))
    except zlib.error as exc:
        raise ValueError(f"Invalid PNG compressed IDAT payload: {exc}") from exc
    if len(raw) > expected_raw or decompressor.unconsumed_tail or not decompressor.eof:
        raise ValueError(f"Decompressed PNG payload exceeds expected length {expected_raw}.")

    unfiltered = _unfilter_scanlines(raw, width, height, bpp)
    rgba = _to_rgba8(unfiltered, width, height, color_type, palette, trns)
    return PngImage(width=width, height=height, pixels=rgba)


def _pack_chunk(chunk_type: bytes, payload: bytes) -> bytes:
    crc = zlib.crc32(chunk_type + payload) & 0xFFFFFFFF
    return struct.pack(">I", len(payload)) + chunk_type + payload + struct.pack(">I", crc)


def write_png(path: Path | None, image: PngImage, *, include_alpha: bool = True) -> bytes:
    """Encode an RGBA8 :class:`PngImage` as an 8-bit PNG and optionally write it to ``path``."""
    expected = image.width * image.height * 4
    if image.width <= 0 or image.height <= 0 or len(image.pixels) != expected:
        raise ValueError(f"Invalid PngImage buffer for {image.width}x{image.height} RGBA8.")
    color_type = 6 if include_alpha else 2
    ihdr = struct.pack(">IIBBBBB", image.width, image.height, 8, color_type, 0, 0, 0)
    raw = bytearray()
    row_bytes = image.width * 4
    for y in range(image.height):
        raw.append(0)  # Filter type 0 (None)
        row_start = y * row_bytes
        if include_alpha:
            raw.extend(image.pixels[row_start:row_start + row_bytes])
        else:
            for x in range(image.width):
                off = row_start + (x * 4)
                raw.extend(image.pixels[off:off + 3])
    compressed = zlib.compress(bytes(raw), level=6)
    encoded = (
        PNG_SIGNATURE
        + _pack_chunk(b"IHDR", ihdr)
        + _pack_chunk(b"IDAT", compressed)
        + _pack_chunk(b"IEND", b"")
    )
    if path is not None:
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(encoded)
    return encoded
