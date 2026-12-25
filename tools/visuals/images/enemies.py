"""Two of the enemies that guard the way up."""
from images import _scene

NAME = "enemies"
SIZE = (1920, 1080)
STAMP = True


def render(assets):
    assets.src.design("19 outside enemies and 3 triggers are copied to the same place of the Transylvania castle.")
    return _scene.captioned(assets, "enemies", SIZE, "The way up is guarded",
                            "The enemies of the bridges stand in Transylvania too")
