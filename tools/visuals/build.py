#!/usr/bin/env python3
"""Compose the images of docs/images/ from the views rendered by scenes.py.

Usage (from anywhere):
    python -I tools/visuals/build.py                          # every image
    python -I tools/visuals/build.py --only banner,tome

Each module tools/visuals/images/<name>.py composes one image: SIZE (w, h) and render(docs) -> kit.Canvas. The image is
checked, stamped as a render and written to docs/images/<name>.jpg. Nothing read from the game or the mod is written to
the repository: only the composed images are.
"""
import argparse
import importlib
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))  # -I leaves the script's folder off sys.path
import kit  # noqa: E402

IMAGES = HERE / "images"


def render(name):
    """Import images/<name>.py, render it, check its size, write it. Returns the image path and its hash."""
    module = importlib.import_module(f"images.{name}")
    canvas = module.render(kit.Documents())
    if tuple(canvas.size) != tuple(module.SIZE):
        raise ValueError(f"images/{name}.py: rendered {canvas.size}, declared SIZE {module.SIZE}")
    return kit.save(canvas, name)


def main():
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--only", help="comma-separated image names (file stems of tools/visuals/images/)")
    args = ap.parse_args()

    names = sorted(p.stem for p in IMAGES.glob("*.py") if not p.stem.startswith("_"))
    if args.only:
        wanted = [n.strip() for n in args.only.split(",") if n.strip()]
        if unknown := sorted(set(wanted) - set(names)):
            sys.exit(f"no image module {unknown} in {IMAGES} (images: {', '.join(names)})")
        names = wanted
    with ProcessPoolExecutor(4) as pool:
        for path, digest in pool.map(render, names):
            print(f"wrote {path.relative_to(kit.ROOT)} {digest}")


if __name__ == "__main__":
    main()
