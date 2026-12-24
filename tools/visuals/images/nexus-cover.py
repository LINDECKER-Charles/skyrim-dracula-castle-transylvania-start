"""Nexus main image: the castle in Transylvania, with the title."""
import kit
from images import _scene
from kit import BOLD, DARK, GREY, LIGHT, WHITE

NAME = "nexus-cover"
SIZE = (1920, 1080)
STAMP = True

LEFT = 84
HALO = (DARK + (220,), 9)


def render(assets):
    assets.src.readme("No SKSE needed.")
    c = _scene.canvas(assets, "castle", SIZE)
    c.shade(kit.ramp(SIZE, [(0, 200), (.3, 130), (.44, 0), (1, 0)], horizontal=True))
    c.shade(kit.vignette(SIZE, 110, 0.6))
    c.text((LEFT, 268), "Dracula's Castle", 40, GREY, BOLD, "ls", 0.2, HALO, upper=True)
    width = c.text((LEFT, 380), "Transylvania", 104, WHITE, BOLD, "ls", 0.03, HALO, upper=True)
    c.text((LEFT, 484), "Start", 104, WHITE, BOLD, "ls", 0.03, HALO, upper=True)
    c.glow_rule(LEFT + width / 2, 522, width + 80, 30)
    for y, line in ((604, "Nothing of the castle at Solitude"), (656, "A tome made at the forge to get there"), (708, "No SKSE needed")):
        c.text((LEFT, y), line, 38, WHITE if y == 604 else GREY, LIGHT, "ls", 0.01, HALO)
    return c.finish()
