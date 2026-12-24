"""The bridges between the towers."""
from images import _scene

NAME = "bridges"
SIZE = (1920, 1080)
STAMP = True


def render(assets):
    assets.src.design("13 outside doors get their destination, both ways")
    return _scene.captioned(assets, "bridges", SIZE, "The climb",
                            "Every tower door now leads to the next bridge, up to the Count")
