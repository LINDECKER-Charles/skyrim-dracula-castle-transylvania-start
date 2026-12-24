"""The front door, where the passage arrives and Leo waits."""
from images import _scene

NAME = "entrance"
SIZE = (1920, 1080)
STAMP = True


def render(assets):
    assets.src.design("Leo waits at the front door in Transylvania.")
    return _scene.captioned(assets, "entrance", SIZE, "The front door",
                            "The passage arrives here, and Leo Belmont waits for you")
