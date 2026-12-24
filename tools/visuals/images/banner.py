"""README header: the title beside the castle in Transylvania."""
import kit
from images import _scene
from kit import BOLD, DARK, GREY, LIGHT, WHITE

NAME = "banner"
SIZE = (1280, 400)
STAMP = True

LEFT = 56
HALO = (DARK + (220,), 6)


def render(assets):
    c = _scene.canvas(assets, "castle-wide", SIZE)
    c.shade(kit.ramp(SIZE, [(0, 200), (.38, 130), (.52, 0), (1, 0)], horizontal=True))
    c.text((LEFT, 112), "For Dracula's Castle by ayrasci", 22, GREY, BOLD, "ls", 0.2, HALO, upper=True)
    width = c.text((LEFT, 190), "Transylvania", 74, WHITE, BOLD, "ls", 0.03, HALO, upper=True)
    c.text((LEFT, 260), "Start", 74, WHITE, BOLD, "ls", 0.03, HALO, upper=True)
    c.glow_rule(LEFT + width / 2, 284, width + 40, 24)
    c.text((LEFT, 330), "The castle never stands at Solitude", 28, WHITE, LIGHT, "ls", 0.02, HALO)
    return c.finish()
