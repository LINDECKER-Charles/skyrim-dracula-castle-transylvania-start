"""Nexus page header: the castle in Transylvania, without a title (Nexus prints the mod's name over it)."""
import kit
from images import _scene

NAME = "nexus-header"
SIZE = (1300, 372)
STAMP = True


def render(assets):
    c = _scene.canvas(assets, "castle-wide", SIZE)
    c.shade(kit.ramp(SIZE, [(0, 90), (.5, 0), (1, 0)], horizontal=True))
    return c.finish()
