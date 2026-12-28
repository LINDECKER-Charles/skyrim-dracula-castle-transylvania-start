"""The tome and what it is made of."""
import json

import kit

SIZE = (1920, 1080)
VIEW = "recipe"


def render(docs):
    docs.readme("The recipe appears when you have a Burned Book and neither the tome nor its power.")
    docs.readme("1 Daedra Heart, 1 Ebony Ingot and 2 Burned Books. No perk needed.")
    props = json.loads((kit.ROOT / "tools" / "visuals" / "shots.json").read_text(encoding="utf-8"))["forge"]["props"]
    tome, _, books, heart, ingot = (kit.locate(VIEW, prop["position"]) for prop in props)
    c = kit.Canvas(kit.frame(VIEW, SIZE))
    c.shade([(0, 225), (0.24, 190), (0.34, 0), (0.67, 0), (0.77, 190), (1, 225)], horizontal=True)
    c.caption("What the tome is made of", "Any forge, no perk needed")
    c.note((kit.MARGIN, 300), tome, "Passage to Transylvania", "The spell tome", "Read it to learn the power, then use it outside combat.")
    c.note((kit.MARGIN, 610), books, "Burned Book", "Two of them", "One reveals the recipe unless you have the tome or already know the power.")
    c.note((1500, 360), ingot, "Ebony Ingot", "One", right=True)
    c.note((1500, 660), heart, "Daedra Heart", "One", right=True)
    return c
