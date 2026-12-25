"""Nexus page header: the castle in Transylvania, without a title (Nexus writes the mod's name over the lower left)."""
import kit

SIZE = (1300, 372)


def render(docs):
    c = kit.Canvas(kit.frame("castle-wide", SIZE))
    c.shade([(0, 150), (0.4, 0), (1, 0)], horizontal=True)
    return c
