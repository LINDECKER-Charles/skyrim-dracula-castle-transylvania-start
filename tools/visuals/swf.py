"""Reader of the typefaces embedded in the Scaleform SWF files of the Skyrim interface, and rasterizer of their text.

Covers compressed (CWS) movies and DefineFont3 (glyph outlines, advances, kerning). Glyphs are rasterized with a
nonzero-winding scanline fill, supersampled for anti-aliasing: deterministic, numpy only.
"""
import math
import struct
import zlib
from dataclasses import dataclass

import numpy as np
from PIL import Image

DEFINE_FONT3 = 75
GLYPH_EM = 1024 * 20.0  # glyph units per em of DefineFont3
SUPERSAMPLE = 4
CURVE_STEPS = 12


# ---------------------------------------------------------------- reading
class Bits:
    def __init__(self, buf, pos=0):
        self.buf, self.bit = buf, pos * 8

    def ub(self, n):
        v = 0
        for _ in range(n):
            v = (v << 1) | ((self.buf[self.bit >> 3] >> (7 - (self.bit & 7))) & 1)
            self.bit += 1
        return v

    def sb(self, n):
        v = self.ub(n)
        return v - (1 << n) if n and v & (1 << (n - 1)) else v

    def fb(self, n):
        return self.sb(n) / 65536.0

    def align(self):
        self.bit = (self.bit + 7) & ~7

    @property
    def pos(self):
        self.align()
        return self.bit >> 3

    def u8(self):
        p = self.pos
        self.bit += 8
        return self.buf[p]

    def u16(self):
        p = self.pos
        self.bit += 16
        return struct.unpack_from("<H", self.buf, p)[0]

    def s16(self):
        p = self.pos
        self.bit += 16
        return struct.unpack_from("<h", self.buf, p)[0]

    def string(self):
        p = self.pos
        end = self.buf.index(b"\0", p)
        self.bit = (end + 1) * 8
        return self.buf[p:end].decode("utf-8", "replace")


@dataclass
class Font:
    name: str
    bold: bool
    em: float  # glyph units per em
    ascent: float
    descent: float
    glyphs: dict  # char -> (closed polylines, advance)
    kerning: dict

    @property
    def cap_height(self):
        """Height of the capitals (glyph units)."""
        polys, _advance = self.glyphs["H"]
        return -min(y for poly in polys for _x, y in poly)


def tags(buf, pos, end):
    while pos < end:
        head = struct.unpack_from("<H", buf, pos)[0]
        pos += 2
        code, length = head >> 6, head & 0x3F
        if length == 0x3F:
            length = struct.unpack_from("<I", buf, pos)[0]
            pos += 4
        yield code, pos, length
        pos += length
        if code == 0:
            return


class Movie:
    def __init__(self, path):
        raw = open(path, "rb").read()
        if raw[:3] == b"CWS":
            self.body = zlib.decompress(raw[8:])
        elif raw[:3] == b"FWS":
            self.body = raw[8:]
        else:
            raise ValueError(f"{path}: not an SWF (signature {raw[:3]!r})")
        bits = Bits(self.body)
        n = bits.ub(5)
        _ = [bits.sb(n) for _ in range(4)]
        self._start = bits.pos + 4

    def fonts(self):
        """{name: Font}. When a regular and a bold face share a name (Futura Condensed), the bold one is
        "<name> Bold"."""
        faces = [self._font(p) for code, p, _length in tags(self.body, self._start, len(self.body)) if code == DEFINE_FONT3]
        names = [f.name for f in faces]
        return {(f"{f.name} Bold" if f.bold and names.count(f.name) > 1 else f.name): f for f in faces}

    def _font(self, p):
        b = Bits(self.body, p + 2)
        flags = b.u8()
        b.u8()  # language
        name_len = b.u8()
        q = b.pos
        name = self.body[q:q + name_len].decode("utf-8", "replace").rstrip("\0")
        b.bit = (q + name_len) * 8
        count = b.u16()
        wide_offsets, wide_codes, has_layout = flags & 0x08, flags & 0x04, flags & 0x80
        table = b.pos
        offsets = [struct.unpack_from("<I" if wide_offsets else "<H", self.body, table + i * (4 if wide_offsets else 2))[0]
                   for i in range(count + 1)]
        shapes = []
        for i in range(count):
            gb = Bits(self.body, table + offsets[i])
            shapes.append(read_glyph(gb))
        b.bit = (table + offsets[count]) * 8
        codes = [b.u16() if wide_codes else b.u8() for _ in range(count)]
        ascent = descent = 0
        advances = [0] * count
        kerning = {}
        if has_layout:
            ascent, descent, _leading = b.s16(), b.s16(), b.s16()
            advances = [b.s16() for _ in range(count)]
            for _ in range(count):  # bounds
                b.align()
                nb = b.ub(5)
                _ = [b.sb(nb) for _ in range(4)]
            for _ in range(b.u16()):
                c1 = b.u16() if wide_codes else b.u8()
                c2 = b.u16() if wide_codes else b.u8()
                kerning[(chr(c1), chr(c2))] = b.s16()
        glyphs = {chr(cp): (shapes[i], advances[i]) for i, cp in enumerate(codes)}
        return Font(name, bool(flags & 0x01), GLYPH_EM, ascent, descent, glyphs, kerning)


def read_glyph(b):
    """Closed polylines of a glyph (SHAPE without styles)."""
    nfill, nline = b.ub(4), b.ub(4)
    x = y = 0
    current, out = [(0, 0)], []
    while True:
        if b.ub(1) == 0:
            flags = b.ub(5)
            if len(current) > 1:
                out.append(current)
            if flags == 0:
                return out
            if flags & 0x01:
                n = b.ub(5)
                x, y = b.sb(n), b.sb(n)
            for flag, width in ((0x02, nfill), (0x04, nfill), (0x08, nline)):  # styles: a glyph has a single fill
                if flags & flag:
                    b.ub(width)
            current = [(x, y)]
        elif b.ub(1):  # straight
            n = b.ub(4) + 2
            if b.ub(1):
                x, y = x + b.sb(n), y + b.sb(n)
            elif b.ub(1):
                y += b.sb(n)
            else:
                x += b.sb(n)
            current.append((x, y))
        else:  # quadratic curve
            n = b.ub(4) + 2
            cx, cy = x + b.sb(n), y + b.sb(n)
            ax, ay = cx + b.sb(n), cy + b.sb(n)
            for i in range(1, CURVE_STEPS + 1):
                t = i / CURVE_STEPS
                current.append(((1 - t) ** 2 * x + 2 * (1 - t) * t * cx + t * t * ax,
                                (1 - t) ** 2 * y + 2 * (1 - t) * t * cy + t * t * ay))
            x, y = ax, ay


# ---------------------------------------------------------------- rasterizing
def coverage(polys, size, scale, origin):
    """Nonzero-winding coverage (0..1 float array, h x w) of closed polylines, scaled then moved to `origin` (px)."""
    w, h = size
    ss = SUPERSAMPLE
    acc = np.zeros((h * ss, w * ss + 1), dtype=np.int32)
    for poly in polys:
        pts = np.array([(x * scale + origin[0], y * scale + origin[1]) for x, y in poly], dtype=np.float64) * ss
        x0, y0, x1, y1 = pts[:-1, 0], pts[:-1, 1], pts[1:, 0], pts[1:, 1]
        for xa, ya, xb, yb in zip(x0, y0, x1, y1):
            if ya == yb:
                continue
            direction = 1 if yb > ya else -1
            lo, hi = (ya, yb) if ya < yb else (yb, ya)
            r0, r1 = max(0, math.ceil(lo - 0.5)), min(h * ss - 1, math.ceil(hi - 0.5) - 1)
            if r1 < r0:
                continue
            rows = np.arange(r0, r1 + 1)
            xs = xa + (rows + 0.5 - ya) * (xb - xa) / (yb - ya)
            cols = np.clip(np.ceil(xs - 0.5).astype(np.int64), 0, w * ss)
            np.add.at(acc, (rows, cols), direction)
    inside = (np.cumsum(acc, axis=1)[:, :w * ss] != 0).astype(np.float32)
    return inside.reshape(h, ss, w, ss).mean(axis=(1, 3))


def text_mask(font, text, size_px, tracking=0.0):
    """L-mode coverage of one line of text in a SWF font, and its baseline y. Missing glyphs are an error."""
    missing = sorted({ch for ch in text if ch not in font.glyphs})
    if missing:
        raise KeyError(f"font {font.name!r} has no glyph for {missing}")
    s = size_px / font.em
    pen, placed = 0.0, []
    for i, ch in enumerate(text):
        polys, adv = font.glyphs[ch]
        placed.append((polys, pen))
        kern = font.kerning.get((ch, text[i + 1]), 0) if i + 1 < len(text) else 0
        pen += (adv + kern) * s + tracking * size_px
    pad = math.ceil(size_px * 0.2)
    asc = (font.ascent or font.em * 0.8) * s
    desc = (font.descent or font.em * 0.25) * s
    w, h = math.ceil(pen + 2 * pad), math.ceil(asc + desc + 2 * pad)
    acc = np.zeros((h, w), dtype=np.float32)
    for polys, x in placed:
        if not polys:
            continue
        gx0 = math.floor(pad + x + min(px for poly in polys for px, _ in poly) * s) - 1
        gx1 = math.ceil(pad + x + max(px for poly in polys for px, _ in poly) * s) + 1
        gx0, gx1 = max(gx0, 0), min(gx1, w)
        cov = coverage(polys, (gx1 - gx0, h), s, (pad + x - gx0, pad + asc))
        acc[:, gx0:gx1] = np.maximum(acc[:, gx0:gx1], cov)
    return Image.fromarray((acc * 255).round().astype(np.uint8), "L"), pad + asc
