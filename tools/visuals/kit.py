"""Drawing kit shared by the image modules of tools/visuals/images/.

A module opens a `Canvas` on a rendered view (`frame`), darkens it where text goes, writes on it and returns it; build.py
checks it, stamps it and writes it (`save`). Coordinates are output pixels, except the points of `locate`, in game units.
Text anchors: first letter l / m / r (left, centre, right), second s (baseline).
"""
import hashlib
import json
import math
from functools import cache
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageOps

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "docs" / "images"
FRAMES = ROOT / "work" / "scenes" / "frames"
FACE = Path("C:/Windows/Fonts/bahnschrift.ttf")  # shipped with Windows

LIGHT, BOLD = "Light Condensed", "SemiBold Condensed"
WHITE, GREY, INK = (238, 238, 232), (186, 190, 192), (8, 10, 12)
CREAM, ROSE = (226, 214, 184), (240, 148, 128)  # the mark; second lines, rules and leaders, after the rose windows
NOTICE = "Rendered in Blender from the files of the game and of Dracula's Castle, not an in-game screenshot"
MARGIN = 60


class Documents:
    """The texts an image quotes: a claim that is no longer written there stops the build."""

    def readme(self, text):
        self._quote("README.md", text)

    def design(self, text):
        self._quote("docs/DESIGN.md", text)

    @staticmethod
    def _quote(path, text):
        if text not in " ".join((ROOT / path).read_text(encoding="utf-8").split()):
            raise ValueError(f"{text!r} not found in {path}")


# ---------------------------------------------------------------- the views
@cache
def shots():
    places = json.loads((Path(__file__).parent / "shots.json").read_text(encoding="utf-8"))
    return {shot["name"]: shot for place in places.values() for shot in place["shots"]}


def frame(shot, size, centring=(0.5, 0.5)):
    """The rendered view `shot`, cropped and scaled to fill `size`."""
    path = FRAMES / f"{shot}.png"
    if not path.exists():
        raise FileNotFoundError(f"{path} missing: render it (python -I tools/visuals/scenes.py --only {shot})")
    with Image.open(path) as view:
        return ImageOps.fit(view.convert("RGB"), size, Image.Resampling.LANCZOS, centering=centring)


def locate(shot, point):
    """Where a point of the place (game units) falls on the whole view, in pixels of the view."""
    view = shots()[shot]
    eye, target = (np.array(view[key], float) for key in ("camera", "target"))
    ahead = (target - eye) / np.linalg.norm(target - eye)
    right = np.cross(ahead, (0, 0, 1))
    right /= np.linalg.norm(right)
    away = np.array(point, float) - eye
    (width, height), (shift_x, shift_y) = view.get("size", (1920, 1080)), view.get("shift", (0, 0))
    scale = view.get("lens", 24) / 36 / (away @ ahead)
    return (width * (0.5 - shift_x + away @ right * scale), height / 2 + width * (shift_y - away @ np.cross(right, ahead) * scale))


# ---------------------------------------------------------------- text
@cache
def font(size, style=LIGHT):
    face = ImageFont.truetype(str(FACE), size)
    face.set_variation_by_name(style)
    return face


def wrap(text, face, width):
    lines = [""]
    for word in text.split():
        longer = f"{lines[-1]} {word}".strip()
        if lines[-1] and face.getlength(longer) > width:
            lines.append(word)
        else:
            lines[-1] = longer
    return lines


# ---------------------------------------------------------------- the canvas
class Canvas:
    """A view on which shades, lines and text are laid."""

    def __init__(self, image):
        self.image, self.size, self.grounded = image, image.size, False

    def _lay(self, mask, colour, halo=0.0):
        """Fills `mask` with a colour, over a soft dark halo of that radius."""
        if halo:
            self.image.paste(INK, (0, 0, *self.size), mask.filter(ImageFilter.GaussianBlur(halo)))
        self.image.paste(colour, (0, 0, *self.size), mask)

    def _drawn(self, draw, box, scale=4):
        """What `draw(pen, scale)` paints in a box, drawn large then reduced: PIL does not smooth its lines."""
        left, top, right, bottom = map(round, box)
        large = Image.new("L", ((right - left) * scale, (bottom - top) * scale))
        draw(ImageDraw.Draw(large), scale)
        mask = Image.new("L", self.size)
        mask.paste(large.resize((right - left, bottom - top), Image.Resampling.LANCZOS), (left, top))
        return mask

    def shade(self, stops, horizontal=False):
        """Darkens along one axis: (position 0..1, strength 0..255) stops."""
        width, height = self.size
        length = width if horizontal else height
        line = np.interp(np.linspace(0, 1, length), *zip(*stops)).round().astype(np.uint8)
        mask = np.broadcast_to(line[None, :] if horizontal else line[:, None], (height, width))
        self.image.paste(INK, (0, 0, *self.size), Image.fromarray(np.ascontiguousarray(mask)))

    def ground(self):
        """Darkens the lower edge, once, for the notice that every image carries."""
        if not self.grounded:
            self.shade([(0, 0), (0.92, 0), (1, 170)])
            self.grounded = True

    def text(self, at, words, size, colour=WHITE, style=LIGHT, anchor="l", spacing=0.0):
        """One line, its letters `spacing` ems apart. Returns its width."""
        face, (x, y) = font(size, style), at
        parts = list(words) if spacing else [words]
        widths = [face.getlength(part) + size * spacing for part in parts]
        total = sum(widths) - size * spacing
        x -= {"l": 0, "m": total / 2, "r": total}[anchor]
        mask = Image.new("L", self.size)
        pen = ImageDraw.Draw(mask)
        for part, width in zip(parts, widths):
            pen.text((x, y), part, 255, face, anchor="ls")
            x += width
        self._lay(mask, colour, max(2, size / 9))
        return total

    def mark(self, middle, height):
        """The mark of the add-on: a door under a pointed arch, with its rose window."""
        def draw(pen, scale):
            tall, stroke = height * scale, max(3, round(height * scale * 0.036))
            half, foot, wide = tall * 0.55, tall * 1.05, tall * 0.56
            left, right, spring = half - wide / 2, half + wide / 2, tall * 0.05 + wide * math.sqrt(3) / 2
            turns = [math.radians(60 * i / 48) for i in range(49)]
            arch = [(right - wide * math.cos(a), spring - wide * math.sin(a)) for a in turns]
            arch += [(left + wide * math.cos(a), spring - wide * math.sin(a)) for a in reversed(turns)]
            pen.line([(left, spring), (left, foot), (right, foot), (right, spring)], fill=255, width=stroke, joint="curve")
            pen.line(arch, fill=255, width=stroke, joint="curve")
            ring, centre, lintel = tall * 0.115, spring - tall * 0.09, spring + tall * 0.11
            pen.ellipse([half - ring, centre - ring, half + ring, centre + ring], outline=255, width=stroke)
            pen.line([(left, lintel), (right, lintel)], fill=255, width=stroke)
            pen.line([(half, lintel), (half, foot)], fill=255, width=stroke)

        x, y, reach = *middle, height * 0.55
        self._lay(self._drawn(draw, (x - reach, y - reach, x + reach, y + reach)), CREAM, max(2, height / 16))

    def leader(self, points):
        """A line that ends in a dot."""
        def draw(pen, scale):
            path = [(x * scale, y * scale) for x, y in points]
            pen.line(path, fill=255, width=2 * scale, joint="curve")
            (x, y), dot = path[-1], 6.5 * scale
            pen.ellipse([x - dot, y - dot, x + dot, y + dot], fill=255)

        self._lay(self._drawn(draw, (0, 0, *self.size), 3), ROSE, 3)

    def rule(self, x, y, width):
        """A thin line that fades at its right end."""
        fade = np.linspace(255, 0, round(width)).astype(np.uint8)
        self.image.paste(ROSE, (round(x), round(y), round(x) + len(fade), round(y) + 3), Image.fromarray(np.tile(fade, (3, 1))))

    # ------------------------------------------------------------ what the images share
    def caption(self, title, line):
        """The mark, a title and one line under it, bottom left."""
        height = self.size[1]
        self.ground()
        self.shade([(0, 0), (0.7, 0), (1, 225)])
        self.mark((112, height - 108), 124)
        self.text((172, height - 118), title, 60, style=BOLD, spacing=0.02)
        self.text((172, height - 66), line, 34, GREY)

    def title(self, scale, top, lines, mark=0):
        """The name of the add-on on the left, over a shade."""
        self.shade([(0, 215), (0.3, 150), (0.56, 0), (1, 0)], horizontal=True)
        left, y = round(76 * scale), top
        if mark:
            self.mark((left + mark * 0.28, y - mark * 0.78), mark)
        self.text((left, y), "SKYRIM SPECIAL EDITION", round(27 * scale), GREY, spacing=0.22)
        for words in ("Dracula's Castle", "Transylvania Start"):
            y += round(104 * scale)
            width = self.text((left, y), words, round(100 * scale), style=BOLD, spacing=0.01)
        y += round(34 * scale)
        self.rule(left, y, width)
        for i, line in enumerate(lines):
            y += round(54 * scale)
            self.text((left, y), line, round(38 * scale), GREY if i else WHITE)

    def heading(self, x, title, line):
        """What one of the panels side by side shows, centred at its top."""
        self.text((x, 84), title, 46, style=BOLD, anchor="m", spacing=0.01)
        self.text((x, 126), line, 30, ROSE, anchor="m")

    def note(self, at, place, title, line, text="", width=400, right=False):
        """A note on the left or on the right of the view, tied to a place of it."""
        x, y = at
        self.text((x, y), title, 42, style=BOLD, spacing=0.01)
        self.text((x, y + 36), line, 28, ROSE)
        for i, words in enumerate(wrap(text, font(29), width)):
            self.text((x, y + 74 + 36 * i), words, 29)
        end = (x - 24 if right else x + width, y - 13)
        self.leader([end, (end[0] + (place[0] - end[0]) * 0.25, end[1]), place])

    def panel(self, box):
        """A dark frame, like the ones of the game's messages."""
        behind = self.image.crop(box).filter(ImageFilter.GaussianBlur(6))
        self.image.paste(Image.blend(behind, Image.new("RGB", behind.size, INK), 0.82), box[:2])
        pen, (left, top, right, bottom) = ImageDraw.Draw(self.image), box
        pen.rectangle(box, outline=(150, 152, 150), width=2)
        pen.rectangle([left + 7, top + 7, right - 7, bottom - 7], outline=(80, 82, 82), width=1)


def side_by_side(size, views, gap=6):
    """Views (shot, centring) next to each other, and the centre of each."""
    width = (size[0] - gap * (len(views) - 1)) // len(views)
    image = Image.new("RGB", size, INK)
    for i, (shot, centring) in enumerate(views):
        image.paste(frame(shot, (width, size[1]), centring), (i * (width + gap), 0))
    return Canvas(image), [i * (width + gap) + width // 2 for i in range(len(views))]


# ---------------------------------------------------------------- output
def save(canvas, name):
    """The only writer of docs/images/<name>.jpg (build.py calls it): every image says that it is a render.
    Deterministic: same pixels, same bytes. Returns (path, sha256)."""
    width, height = canvas.size
    canvas.ground()
    canvas.text((width - 20, height - 14), NOTICE, max(13, round(height / 62)), GREY, anchor="r")
    OUT.mkdir(parents=True, exist_ok=True)
    path = OUT / f"{name}.jpg"
    canvas.image.save(path, quality=90, optimize=True, progressive=True)
    return path, hashlib.sha256(path.read_bytes()).hexdigest()
