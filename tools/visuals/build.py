#!/usr/bin/env python3
"""Compose the images of docs/images/ from the views rendered by scenes.py.

Usage (from anywhere; -I because the scripts parse files read from the game):
    python -I tools/visuals/build.py                          # extract, then compose every image
    python -I tools/visuals/build.py --skip-extract --only banner,tome
    python -I tools/visuals/build.py --game "F:\\SteamLibrary\\steamapps\\common\\Skyrim Special Edition"

1. Unless --skip-extract, GameAssets (tools/visuals/GameAssets, C# + Mutagen) copies the interface files the images use
   (game.FILES) into work/game-assets/ (gitignored). Files are only rewritten when they change.
2. Each image module tools/visuals/images/<name>.py (names starting with "_" are helpers) composes one image:
   NAME (file stem), SIZE (w, h), STAMP (bool: the "not an in-game screenshot" notice) and render(assets) -> PIL.Image.
   Only the modules selected are imported. The image is checked, stamped if STAMP, and written to
   docs/images/<NAME>.jpg.
Nothing read from the game or the mod is written to the repository: only the composed images are.
"""
import argparse
import importlib
import os
import re
import shutil
import subprocess
import sys
import time
import traceback
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))  # -I leaves the script's folder off sys.path: core modules and the images package
import game  # noqa: E402
import kit  # noqa: E402

ROOT = HERE.parents[1]
PROJECT = HERE / "GameAssets"
IMAGES = HERE / "images"


def game_assets(*args, game_dir=None):
    dotnet = shutil.which("dotnet") or sys.exit("dotnet not found: the .NET SDK is needed to read the game files")
    cmd = [dotnet, "run", "--project", str(PROJECT), "-c", "Release", "--", *args]
    if game_dir:
        cmd += ["--game", str(game_dir)]
    result = subprocess.run(cmd, cwd=ROOT, env={**os.environ, "DOTNET_CLI_TELEMETRY_OPTOUT": "1", "DOTNET_NOLOGO": "1"})
    if result.returncode:
        sys.exit(f"GameAssets {args[0]} failed (exit {result.returncode})")


def extract(assets, game_dir):
    game_assets("extract", "--out", str(assets), *(f"^{re.escape(f)}$" for f in game.FILES), game_dir=game_dir)


def image_names():
    return sorted(p.stem for p in IMAGES.glob("*.py") if not p.stem.startswith("_"))


def render(name, assets):
    """Import images/<name>.py, render it, check it against its declarations, write it. Returns the image path."""
    module = importlib.import_module(f"images.{name}")
    for attr in ("NAME", "SIZE", "STAMP", "render"):
        if not hasattr(module, attr):
            raise TypeError(f"images/{name}.py has no {attr} (see tools/visuals/README.md, image modules)")
    if module.NAME != name:
        raise ValueError(f"images/{name}.py declares NAME = {module.NAME!r}: it must be its file name, {name!r}")
    if not isinstance(module.STAMP, bool):
        raise TypeError(f"images/{name}.py: STAMP must be True or False")
    img = module.render(assets)
    if img is None or not hasattr(img, "size"):
        raise TypeError(f"images/{name}.py: render() returned {type(img).__name__}, not a PIL image")
    if tuple(img.size) != tuple(module.SIZE):
        raise ValueError(f"images/{name}.py: rendered {img.size[0]}x{img.size[1]}, declared SIZE {module.SIZE}")
    return kit.save(img, name, assets if module.STAMP else None)


def main():
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--game", type=Path, help="Skyrim Special Edition folder (default: detected like the patcher's env)")
    ap.add_argument("--skip-extract", action="store_true", help="reuse work/game-assets/ as it is")
    ap.add_argument("--only", help="comma-separated image names (file stems of tools/visuals/images/)")
    args = ap.parse_args()

    names = image_names()
    if args.only:
        wanted = [n.strip() for n in args.only.split(",") if n.strip()]
        unknown = [n for n in wanted if n not in names]
        if unknown:
            sys.exit(f"no image module {unknown} in {IMAGES} (images: {', '.join(names)})")
        names = wanted

    if not args.skip_extract:
        extract(game.ASSETS, args.game)
    assets = kit.Assets(game.ASSETS)
    for name in names:
        start = time.perf_counter()
        try:
            path, digest = render(name, assets)
        except Exception:  # noqa: BLE001 - any failure of an image stops the build with its traceback
            traceback.print_exc()
            sys.exit(f"\nimage {name!r} failed: nothing written for it (tools/visuals/images/{name}.py)")
        print(f"wrote {path.relative_to(ROOT)} {digest} ({time.perf_counter() - start:.1f} s)")


if __name__ == "__main__":
    main()
