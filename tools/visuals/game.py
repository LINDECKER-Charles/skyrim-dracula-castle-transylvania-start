"""Files of the installed Skyrim Special Edition, as extracted by build.py into work/game-assets/ (never versioned)."""
from functools import cached_property
from pathlib import Path

from PIL import Image

import swf

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "work" / "game-assets"

FONTS = "interface/fonts_en.swf"  # typefaces of the interface
GLOW_LINE = "interface/exported/hudmenu_i2e2.dds"  # white line under the quest notifications of the HUD
FILES = (FONTS, GLOW_LINE)


class Game:
    """The extracted game files under `root` (work/game-assets by default)."""

    def __init__(self, root=ASSETS):
        self.root = Path(root)

    def path(self, archive_path):
        p = self.root / archive_path
        if not p.exists():
            raise FileNotFoundError(f"{p} missing: rerun the extraction (python -I tools/visuals/build.py)")
        return p

    @cached_property
    def fonts(self):
        """{name: swf.Font} of the interface."""
        return swf.Movie(self.path(FONTS)).fonts()

    @cached_property
    def glow_line(self):
        """White glow line (256x64, alpha)."""
        return Image.open(self.path(GLOW_LINE)).convert("RGBA")
