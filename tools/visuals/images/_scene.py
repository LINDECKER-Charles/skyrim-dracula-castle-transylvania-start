"""Views rendered by scenes.py (work/scenes/frames/<shot>.png) as image backgrounds, with what is laid over them: a
caption in the HUD's typeface."""
from PIL import Image, ImageOps

import game
import kit
from kit import BOLD, DARK, GREY, LIGHT, WHITE

FRAMES = game.ROOT / "work" / "scenes" / "frames"
MARGIN = 72


def frame(shot, size, centring=(0.5, 0.5)):
    """The rendered view `shot`, cropped and scaled to fill `size` (RGBA)."""
    path = FRAMES / f"{shot}.png"
    if not path.exists():
        raise FileNotFoundError(f"{path} missing: render it (python -I tools/visuals/scenes.py --only {shot})")
    with Image.open(path) as img:
        return ImageOps.fit(img.convert("RGBA"), size, Image.Resampling.LANCZOS, centering=centring)


def canvas(assets, shot, size):
    return kit.Canvas(assets, frame(shot, size))


def captioned(assets, shot, size, title, line):
    """The view with a title and one line under it, bottom left, over a shade."""
    c = canvas(assets, shot, size)
    w, h = size
    c.shade(kit.ramp(size, [(0, 0), (.68, 0), (1, 225)], horizontal=False))
    c.text((MARGIN, h - 122), title, 58, WHITE, BOLD, "ls", 0.04, (DARK + (230,), 7), upper=True)
    c.text((MARGIN, h - 72), line, c.fit(line, w - 2 * MARGIN, 32, LIGHT, 0.01), GREY, LIGHT, "ls", 0.01, (DARK + (230,), 5))
    return c.finish()

