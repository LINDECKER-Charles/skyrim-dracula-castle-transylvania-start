"""The shore of Solitude, as the original leaves it until the final boss and as this add-on does."""
from PIL import Image

import kit
from images import _scene
from kit import BOLD, DARK, GREY, LIGHT, WHITE

NAME = "solitude"
SIZE = (1920, 1080)
STAMP = True

HALF, GAP = 957, 6
HALO = (DARK + (230,), 7)


def render(assets):
    assets.src.readme("**Nothing of the castle at Solitude**: no building, enemy, trigger or invisible wall, before or after the final boss.")
    img = Image.new("RGBA", SIZE, DARK + (255,))
    for x, shot in ((0, "solitude-before"), (HALF + GAP, "solitude-after")):
        img.alpha_composite(_scene.frame(shot, (HALF, SIZE[1]), (0.44, 0.5)), (x, 0))
    c = kit.Canvas(assets, img)
    c.shade(kit.ramp(SIZE, [(0, 0), (.68, 0), (1, 235)], horizontal=False))
    for x, title, line in ((0, "Dracula's Castle alone", "Off the docks until the final boss is dead"),
                           (HALF + GAP, "With this add-on", "Nothing of the castle, before or after the boss")):
        c.text((x + 56, SIZE[1] - 122), title, 52, WHITE, BOLD, "ls", 0.04, HALO, upper=True)
        c.text((x + 56, SIZE[1] - 72), line, 32, GREY, LIGHT, "ls", 0.01, HALO)
    return c.finish()
