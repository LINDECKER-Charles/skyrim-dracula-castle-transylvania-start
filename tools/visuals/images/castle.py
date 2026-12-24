"""The castle in its mountains."""
from images import _scene

NAME = "castle"
SIZE = (1920, 1080)
STAMP = True


def render(assets):
    assets.src.design("the Transylvania ones enabled")
    return _scene.captioned(assets, "castle", SIZE, "Transylvania from the start",
                            "The castle stands here on the first day, not off the Solitude docks")
