"""Drawing kit shared by the image modules of tools/visuals/images/.

An image module lays a `Canvas` over a rendered view (images/_scene.py), draws shades and text in the game's typefaces
on it, then returns it; build.py checks it, stamps it (`stamp`, when the module says STAMP = True) and writes it
(`save`). Coordinates are output pixels. Text anchors: first letter l / m / r (left, centre, right of the ink), second
s / m / t (baseline, middle of the capitals, top of the capitals). A character missing from a face is an error.
"""
import hashlib
import math
from functools import cached_property
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

import game as game_module
import swf

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "docs" / "images"

BOLD, LIGHT = "Futura Condensed Bold", "Futura CondensedLight"  # typefaces of the interface
WHITE, GREY, DARK = (236, 236, 232), (172, 174, 176), (8, 10, 12)
NOTICE = "Rendered in Blender from the files of the game and of Dracula's Castle — not an in-game screenshot"

class Sources:
    """The documents an image quotes: a claim that is no longer written there stops the build."""

    def readme(self, text):
        return self._quote("README.md", text)

    def design(self, text):
        return self._quote("docs/DESIGN.md", text)

    @staticmethod
    def _quote(path, text):
        content = " ".join((game_module.ROOT / path).read_text(encoding="utf-8").split())
        if text not in content:
            raise ValueError(f"{text!r} not found in {path}")
        return text


class Assets:
    """What `render(assets)` receives: the game files (`game`, from work/game-assets/) and the repository's documents (`src`)."""

    def __init__(self, root=game_module.ASSETS):
        self.root = Path(root)

    @cached_property
    def game(self):
        return game_module.Game(self.root)

    @cached_property
    def src(self):
        return Sources()


# ---------------------------------------------------------------- masks and backgrounds
def darken(img, mask, colour=DARK):
    """Lay `colour` over img through an L mask (255 = full colour)."""
    img.alpha_composite(Image.merge("RGBA", (*Image.new("RGB", img.size, colour[:3]).split(), mask)))


def ramp(size, stops, horizontal):
    """L mask interpolating (position 0..1, alpha 0..255) stops along one axis."""
    w, h = size
    n = w if horizontal else h
    v = np.interp(np.linspace(0, 1, n), [p for p, _ in stops], [a for _, a in stops]).round().astype(np.uint8)
    a = np.broadcast_to(v[None, :], (h, w)) if horizontal else np.broadcast_to(v[:, None], (h, w))
    return Image.fromarray(np.ascontiguousarray(a), "L")


def vignette(size, strength=200, inner=0.55):
    """L mask darkening the corners (0 in the middle)."""
    w, h = size
    ys, xs = np.mgrid[0:h, 0:w]
    d = np.hypot((xs - w / 2) / (w / 2), (ys - h / 2) / (h / 2)) / math.sqrt(2)
    a = np.clip((d - inner * 0.75) / (1 - inner * 0.75), 0, 1) ** 1.6 * strength
    return Image.fromarray(a.round().astype(np.uint8), "L")


# ---------------------------------------------------------------- the canvas
class Canvas:
    """Drawing on an RGBA image."""

    def __init__(self, assets, img):
        self.game, self.img = assets.game, img

    def finish(self):
        return self.img.convert("RGB")

    def font(self, face):
        return self.game.fonts[face]

    def measure(self, s, size, font=LIGHT, tracking=0.0):
        """Advance width of one line: glyph advances, kerning and tracking (fraction of the size)."""
        f = self.font(font)
        missing = sorted({ch for ch in s if ch not in f.glyphs})
        if missing:
            raise KeyError(f"font {font!r} has no glyph for {missing}")
        k = size / f.em
        width = sum(f.glyphs[ch][1] * k + tracking * size for ch in s)
        width += sum(f.kerning.get((a, b), 0) * k for a, b in zip(s, s[1:]))
        return width - (tracking * size if s else 0)

    def cap_height(self, size, font=LIGHT):
        return self.font(font).cap_height * size / self.font(font).em

    def text(self, xy, s, size, fill, font=LIGHT, anchor="ls", tracking=0.0, halo=None, upper=False):
        """Draw one line; returns its ink width. halo: (RGBA colour, radius px) behind the letters."""
        s = s.upper() if upper else s
        f = self.font(font)
        mask, base = swf.text_mask(f, s, size, tracking)
        bbox = mask.getbbox()
        if bbox is None:
            return 0
        ink_w = bbox[2] - bbox[0]
        x, y = xy
        x -= bbox[0] + {"l": 0, "m": ink_w / 2, "r": ink_w}[anchor[0]]
        cap = self.cap_height(size, font)
        y -= base - {"s": 0, "m": cap / 2, "t": cap}[anchor[1]]
        pos = (round(x), round(y))
        if halo:
            colour, r = halo
            spread = mask.filter(ImageFilter.MaxFilter(2 * math.ceil(r / 2) + 1)).filter(ImageFilter.GaussianBlur(r / 2))
            self._fill(spread, colour, pos)
        self._fill(mask, fill, pos)
        return ink_w

    def _fill(self, mask, colour, pos):
        layer = Image.new("RGBA", mask.size, tuple(colour[:3]) + (255,))
        alpha = mask if len(colour) == 3 else mask.point(lambda v: v * colour[3] // 255)
        layer.putalpha(alpha)
        self.img.alpha_composite(layer, (max(pos[0], 0), max(pos[1], 0)), (max(-pos[0], 0), max(-pos[1], 0)))

    def fit(self, s, width, size, font=LIGHT, tracking=0.0, minimum=8.0):
        """Largest size <= `size` (0.5 px steps) at which `s` fits `width`; an error below `minimum`."""
        while self.measure(s, size, font, tracking) > width:
            size -= 0.5
            if size < minimum:
                raise ValueError(f"{s!r} does not fit {width} px at {minimum} px or more")
        return size

    def glow_rule(self, cx, y, width, height=26):
        """The HUD's notification glow line (hudmenu_i2e2.dds), stretched and centred on cx."""
        line = self.game.glow_line.resize((round(width), round(height)), Image.Resampling.BICUBIC)
        self.img.alpha_composite(line, (round(cx - width / 2), round(y - height / 2)))

    def shade(self, mask, colour=DARK):
        """darken() on this canvas."""
        darken(self.img, mask, colour)


# ---------------------------------------------------------------- output
def stamp(img, assets, size=None):
    """The illustration notice, bottom right."""
    c = Canvas(assets, img if img.mode == "RGBA" else img.convert("RGBA"))
    size = size or max(15, round(img.width / 92))
    margin = round(size * 0.9)
    c.text((img.width - margin, img.height - margin), NOTICE, size, (205, 205, 200), LIGHT, "rs", 0.03,
           (DARK + (235,), 4))
    return c.img


def save(img, name, stamp_assets=None):
    """The only writer of docs/images/<name>.jpg (build.py calls it). Stamped when stamp_assets is given.
    Deterministic: same pixels, same bytes. Returns (path, sha256)."""
    if stamp_assets is not None:
        img = stamp(img, stamp_assets)
    OUT.mkdir(parents=True, exist_ok=True)
    path = OUT / f"{name}.jpg"
    img.convert("RGB").save(path, quality=92, subsampling=0, optimize=True, progressive=True)
    return path, hashlib.sha256(path.read_bytes()).hexdigest()
