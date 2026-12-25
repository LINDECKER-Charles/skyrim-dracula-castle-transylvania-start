#!/usr/bin/env python3
"""Draw the mark of the images: the silhouette of the bat of Dracula's Castle, from its mesh.

Usage (from anywhere), with the environment variable PYNIFLY (folder of io_scene_nifly):
    python -I tools/visuals/mark.py

GameAssets `copy` reads the mesh of the installed mod into work/scenes/mark/. Its triangles, seen from the front and
from above, fill work/scenes/frames/mark.png (gitignored): kit.py lays it on the images.
"""
import math
import os
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))  # -I leaves the script's folder off sys.path
import kit  # noqa: E402
import scenes  # noqa: E402

MESH = "meshes/halloween/actors/chaurus hunter/bat/mihailbat.nif"
WING, BODY = "Bat_-_Vamp009", "Bat_-_Vamp003"  # the other wing is the mirror of this one
PITCH = math.radians(40)
WIDTH = 2048


def shapes(path):
    """Vertices and triangles of each shape of a mesh."""
    folder = os.environ.get("PYNIFLY") or sys.exit("set PYNIFLY to the folder that holds io_scene_nifly")
    sys.path.insert(0, str(Path(folder) / "io_scene_nifly"))  # its __init__ needs Blender, its reader does not
    from pyn.pynifly import NifFile
    return {shape.name: (np.array(shape.verts), np.array(shape.tris)) for shape in NifFile(str(path)).shapes}


def silhouette(parts):
    """The parts filled in white, seen from the front and above, in a mask that they span."""
    seen = [(np.stack([v[:, 0], -v[:, 2] * math.cos(PITCH) - v[:, 1] * math.sin(PITCH)], 1), tris) for v, tris in parts]
    points = np.concatenate([v for v, _ in seen])
    low, span = points.min(0), np.ptp(points, 0)
    scale = WIDTH / span[0]
    image = Image.new("L", (WIDTH, round(span[1] * scale)))
    pen = ImageDraw.Draw(image)
    for v, tris in seen:
        for triangle in (v[tris] - low) * scale:
            pen.polygon([tuple(point) for point in triangle], fill=255)
    return image


def main():
    folder = scenes.WORK / "mark"
    scenes.run("dotnet build", ["dotnet", "build", str(scenes.EXPORTER), "-c", "Release", "--nologo", "-v", "q"])
    scenes.exporter("copy", "--out", str(folder), MESH)
    bat = shapes(folder / MESH)
    (wing, tris), (body, body_tris) = bat[WING], bat[BODY]
    body = body - ((body[:, 0].min() + body[:, 0].max()) / 2, 0, 0)
    kit.MARK.parent.mkdir(parents=True, exist_ok=True)
    silhouette([(wing, tris), (wing * (-1, 1, 1), tris), (body, body_tris)]).save(kit.MARK)
    print(f"drew {kit.MARK.relative_to(kit.ROOT)}")


if __name__ == "__main__":
    main()
