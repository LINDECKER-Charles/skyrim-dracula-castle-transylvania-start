#!/usr/bin/env python3
"""Render the views of shots.json: places of the castle and of its surroundings, as the game's files describe them.

Usage (from anywhere), with the environment variables BLENDER (blender.exe, 5.1) and PYNIFLY (folder of io_scene_nifly):
    python -I tools/visuals/scenes.py                       # every place: export, assemble, render
    python -I tools/visuals/scenes.py --only castle,tome --skip-export --draft

For each place of shots.json: GameAssets `scene` exports it (read-only) into work/scenes/<place>/, castle3d.py assembles
it in Blender (work/scenes/<place>.blend), then renders its shots into work/scenes/frames/<shot>.png. Everything stays
in work/ (gitignored); images/*.py turn the frames into docs/images/.
"""
import argparse
import json
import os
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
WORK = ROOT / "work" / "scenes"
FRAMES = WORK / "frames"
EXPORTER = HERE / "GameAssets"


def run(what, cmd):
    result = subprocess.run(cmd, cwd=ROOT, capture_output=True, text=True, encoding="utf-8", errors="replace")
    if result.returncode:
        sys.exit(f"{what} failed (exit {result.returncode})\n{result.stdout[-3000:]}\n{result.stderr[-3000:]}")
    return result.stdout


def exporter(*args, game_dir=None):
    out = run(f"GameAssets {args[0]}", ["dotnet", "run", "--no-build", "--project", str(EXPORTER), "-c", "Release", "--",
                                        *args, *(["--game", str(game_dir)] if game_dir else [])])
    print(out.strip())


def blender(*args):
    program = os.environ.get("BLENDER") or sys.exit("set BLENDER to the path of blender.exe")
    if not os.environ.get("PYNIFLY"):
        sys.exit("set PYNIFLY to the folder that holds io_scene_nifly")
    out = run("Blender", [program, "-b", "--factory-startup", "--python-exit-code", "3", "--python",
                          str(HERE / "castle3d.py"), "--", *map(str, args)])
    print("\n".join(line for line in out.splitlines() if line.startswith(("built", "  unread", "rendered"))))


def prepare(name, place, game_dir, skip_export):
    """Export and assemble one place."""
    folder = WORK / name
    other = [WORK / f"{name}-after"] if "without" in place else []
    if not skip_export:
        area = ["--area", place["area"]] if "area" in place else []
        props = WORK / f"{name}.props.json"
        props.parent.mkdir(parents=True, exist_ok=True)
        props.write_text(json.dumps(place.get("props", [])), encoding="utf-8")
        if other:  # the same place without some markers: both states share the files, each has its scene
            kept = [marker for marker in place["enabled"] if marker not in place["without"]]
            exporter("scene", "--out", str(folder), "--place", place["cell"], *area, *kept, game_dir=game_dir)
            scene = Path("scenes") / f"{place['cell']}.json"
            (other[0] / scene).parent.mkdir(parents=True, exist_ok=True)
            os.replace(folder / scene, other[0] / scene)
        exporter("scene", "--out", str(folder), "--place", place["cell"], *area, "--props", str(props), *place.get("enabled", []), game_dir=game_dir)
        if area:
            exporter("extract", "--out", str(folder / "data"), r"^textures/sky/masser_full\.dds$", game_dir=game_dir)
    blender("build", folder, place["cell"], WORK / f"{name}.blend", *other)


def main():
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--game", type=Path, help="Skyrim Special Edition folder (default: detected like the patcher's env)")
    ap.add_argument("--views", type=Path, default=HERE / "shots.json", help="list of places and shots (default: shots.json)")
    ap.add_argument("--only", help="comma-separated shot names")
    ap.add_argument("--skip-export", action="store_true", help="reuse the exported places")
    ap.add_argument("--skip-build", action="store_true", help="reuse the assembled places too")
    ap.add_argument("--no-render", action="store_true", help="export and assemble the places only")
    ap.add_argument("--draft", action="store_true", help="small and quick, into work/scenes/drafts/")
    args = ap.parse_args()

    places = json.loads(args.views.read_text(encoding="utf-8"))
    shots = {s["name"]: name for name, p in places.items() for s in p["shots"]}
    wanted = set(args.only.split(",")) if args.only else set(shots)
    if wanted - set(shots):
        sys.exit(f"no shot {sorted(wanted - set(shots))} (shots: {', '.join(shots)})")
    chosen = {name: p for name, p in places.items() if any(shots[w] == name for w in wanted)}

    if not (args.skip_export or args.skip_build):
        run("dotnet build", ["dotnet", "build", str(EXPORTER), "-c", "Release", "--nologo", "-v", "q"])
    if not args.skip_build:
        with ThreadPoolExecutor(4) as pool:
            list(pool.map(lambda item: prepare(*item, args.game, args.skip_export), chosen.items()))
    for name, place in () if args.no_render else chosen.items():  # one at a time: they share the graphics card
        listing = WORK / f"{name}.shots.json"
        listing.write_text(json.dumps([s for s in place["shots"] if s["name"] in wanted]), encoding="utf-8")
        blender("shoot", WORK / name, WORK / f"{name}.blend", listing, WORK / "drafts" if args.draft else FRAMES,
                *(["--draft"] if args.draft else []))


if __name__ == "__main__":
    main()
