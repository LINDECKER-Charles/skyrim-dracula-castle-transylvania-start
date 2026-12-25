"""What the film shows of the interface of the game, drawn from its own files: letters, crosshair, key."""
from pathlib import Path

from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen
from PIL import Image

import swf

# The game draws its interface on 1280 x 720. The film shows it 1.8 times larger, a little more than a 1080p screen would.
SCALE = 1.8
LETTERS, HUD, KEY = "interface/fonts_en.swf", "interface/hudmenu.swf", "interface/exported/e.png.dds"
FILES = (LETTERS, HUD, KEY)
FONTS = {"light": ("Futura CondensedLight", False), "medium": ("Futura Condensed", False), "bold": ("Futura Condensed", True)}

CROSSHAIR = {523: (0.1, 9.55), 525: (-9.9, -0.45), 527: (0.1, -10.45), 529: (10.1, -0.45)}  # over a thing to use: shape, place
CROSSHAIR_SCALE, CROSSHAIR_REACH = 0.3132, 50


def write_font(source, name, bold, target):
    letters, ascent, descent = swf.font(source, name, bold)
    names = {character: f"u{ord(character):04X}" for character in letters}
    glyphs, metrics = {".notdef": TTGlyphPen(None).glyph()}, {".notdef": (600, 0)}
    for character, (advance, contours) in letters.items():
        pen = TTGlyphPen(None)
        for contour in contours:
            pen.moveTo(contour[0][0])
            for _, *points in contour:
                pen.lineTo(points[0]) if len(points) == 1 else pen.qCurveTo(*points)
            pen.closePath()
        glyphs[names[character]] = pen.glyph()
        metrics[names[character]] = (round(advance), 0)
    font = FontBuilder(2048, isTTF=True)
    font.setupGlyphOrder(list(glyphs))
    font.setupCharacterMap({ord(character): glyph for character, glyph in names.items()})
    font.setupGlyf(glyphs)
    font.setupHorizontalMetrics({glyph: (advance, font.font["glyf"][glyph].xMin if glyphs[glyph].numberOfContours else 0)
                                 for glyph, (advance, _) in metrics.items()})
    font.setupHorizontalHeader(ascent=round(ascent), descent=-round(descent))
    font.setupNameTable({"familyName": f"Game {target.stem}", "styleName": "Regular"})
    font.setupOS2(sTypoAscender=round(ascent), sTypoDescender=-round(descent), usWinAscent=round(ascent), usWinDescent=round(descent))
    font.setupPost()
    font.save(target)


def path(edges, fill, warp=lambda x, y: (x, y)):
    """What a fill covers, as the "d" of an SVG path."""
    lines = []
    for contour in swf.contours(edges, fill):
        steps = [f"M{'{:.2f} {:.2f}'.format(*warp(*contour[0][0]))}"]
        for _, *points in contour:
            steps.append(("L" if len(points) == 1 else "Q") + " ".join("{:.2f} {:.2f}".format(*warp(*p)) for p in points))
        lines.append("".join(steps) + "Z")
    return "".join(lines)


def paint(shape, warp=lambda x, y: (x, y), opacity=1.0):
    colours, edges = shape
    return "".join(
        f'<path fill="rgb({r},{g},{b})" fill-opacity="{(alpha[0] / 255 if alpha else 1) * opacity:.3f}" fill-rule="evenodd" d="{path(edges, i, warp)}"/>'
        for i, (r, g, b, *alpha) in enumerate(colours, 1))


def svg(width, height, content, left=0.0, top=0.0):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{width * SCALE:.1f}" height="{height * SCALE:.1f}" '
            f'viewBox="{left:.2f} {top:.2f} {width:.2f} {height:.2f}">{content}</svg>')


def crosshair(source):
    drawn = "".join(paint(swf.shape(source, number), lambda x, y, dx=dx, dy=dy: ((x + dx) * CROSSHAIR_SCALE, (y + dy) * CROSSHAIR_SCALE))
                    for number, (dx, dy) in CROSSHAIR.items())
    reach = CROSSHAIR_REACH * CROSSHAIR_SCALE
    return svg(2 * reach, 2 * reach, drawn, -reach, -reach)


def write(game, assets):
    """Everything the page needs, in its assets folder."""
    (assets / "fonts").mkdir(parents=True, exist_ok=True)
    for weight, (name, bold) in FONTS.items():
        write_font(game / LETTERS, name, bold, assets / "fonts" / f"{weight}.ttf")
    (assets / "crosshair.svg").write_text(crosshair(game / HUD), encoding="utf-8")
    with Image.open(game / KEY) as key:
        key.convert("RGBA").save(assets / "key.png")

