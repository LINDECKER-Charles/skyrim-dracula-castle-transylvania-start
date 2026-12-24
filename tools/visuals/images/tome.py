"""The tome and what it is made of."""
from images import _scene

NAME = "tome"
SIZE = (1920, 1080)
STAMP = True


def render(assets):
    assets.src.design("1 Daedra Heart, 1 Ebony Ingot, 2 Burned Books")
    return _scene.captioned(assets, "tome", SIZE, "Passage to Transylvania",
                            "Any forge, no perk: 1 Daedra Heart, 1 Ebony Ingot, 2 Burned Books")
