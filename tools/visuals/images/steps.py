"""The way to the castle in three pictures."""
from PIL import Image

import kit
from images import _scene
from kit import BOLD, DARK, GREY, LIGHT, WHITE

NAME = "steps"
SIZE = (1920, 1080)
STAMP = True

WIDTH, GAP = 636, 6
HALO = (DARK + (230,), 7)
STEPS = (  # view, part of it that stays, title, line
    ("tome", (0.6, 0.5), "Make the tome", "At any forge, no perk needed"),
    ("tome-made", (0.52, 0.5), "Read it", "It teaches a lesser power"),
    ("entrance", (0.53, 0.5), "Travel", "To the front door, and back again"),
)


def render(assets):
    assets.src.readme("the tome teaches *Passage to Transylvania*, a lesser power without cost.")
    assets.src.readme("you arrive at the front door. Used at the castle, it takes you back to where you left.")
    img = Image.new("RGBA", SIZE, DARK + (255,))
    for i, (shot, centring, *_) in enumerate(STEPS):
        img.alpha_composite(_scene.frame(shot, (WIDTH, SIZE[1]), centring), (i * (WIDTH + GAP), 0))
    c = kit.Canvas(assets, img)
    c.shade(kit.ramp(SIZE, [(0, 0), (.6, 0), (1, 240)], horizontal=False))
    for i, (*_, title, line) in enumerate(STEPS):
        x = i * (WIDTH + GAP) + 44
        c.text((x, SIZE[1] - 204), str(i + 1), 92, WHITE, BOLD, "ls", 0, HALO)
        c.text((x, SIZE[1] - 132), title, 52, WHITE, BOLD, "ls", 0.04, HALO, upper=True)
        c.text((x, SIZE[1] - 82), line, 32, GREY, LIGHT, "ls", 0.01, HALO)
    return c.finish()
