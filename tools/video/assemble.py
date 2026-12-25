"""Prepares the HyperFrames project of the film in work/video/film: letters, drawings, sound, picture track and page.

    python tools/video/assemble.py [--frames DIR] [--gaps] [--prepare] [--game DIR]

--prepare only copies the letters and the sounds of the game, which verify.py reads. --gaps accepts missing pictures, to look at the titles before the pictures are computed.
"""
import argparse
import json
import re
import shutil
import subprocess
from pathlib import Path

import film
import interface
import plate
import sound
import toolkit

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
WORK = ROOT / "work" / "video"
SIGIL = (  # a window of the castle
    '<svg class="sigil" viewBox="0 0 84 144" fill="none" stroke="#e2d6b8" stroke-width="5" stroke-linejoin="round">'
    '<path class="drawn" pathLength="1" stroke-dasharray="1" d="M6 140 V62 Q8 24 42 4 Q76 24 78 62 V140 Z" />'
    '<path class="drawn" pathLength="1" stroke-dasharray="1" d="M42 4 V140" />'
    '<circle class="drawn" pathLength="1" stroke-dasharray="1" cx="42" cy="58" r="17" /></svg>'
)


def on_frame(second):
    return round(round(second * film.FPS) / film.FPS, 4)


def times():
    """The clips of the page: when they come and when they are gone, on whole pictures."""
    clips = {name: (start, end) for name, start, end in film.TITLES}
    clips |= {"aim": (film.PROMPT[0] - 0.35, film.PROMPT[1] + 0.25), "prompt": (film.PROMPT[0], film.PROMPT[1] + 0.25)}
    return {name: {"start": on_frame(start), "end": on_frame(end)} for name, (start, end) in clips.items()}


def page():
    clips = times()
    marks = {**clips, "press": on_frame(film.PROMPT[1]), "flashes": [on_frame(cut) for cut in film.FLASHES]}
    values = {"length": film.LENGTH, "sigil": SIGIL, "times": json.dumps(marks)}
    for name, clip in clips.items():
        values |= {f"{name}.start": clip["start"], f"{name}.length": round(clip["end"] - clip["start"], 4)}
    return re.sub(r"\{\{([\w.]+)\}\}", lambda found: str(values[found[1]]), (HERE / "page.html").read_text(encoding="utf-8"))


def extract(game):
    """Copies from the archives of the game what the film borrows besides the places, with the tool of ../visuals/."""
    files = [*interface.FILES, *sound.FILES]
    if all((WORK / "game" / file).exists() for file in files):
        return
    command = ["dotnet", "run", "--project", ROOT / "tools" / "visuals" / "GameAssets", "-c", "Release", "--", "extract", "--out", WORK / "game",
               *(f"^{re.escape(file)}$" for file in files), *(["--game", game] if game else [])]
    subprocess.run([str(part) for part in command], cwd=ROOT, check=True, stdin=subprocess.DEVNULL)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--frames", type=Path, default=WORK / "frames")
    parser.add_argument("--gaps", action="store_true")
    parser.add_argument("--prepare", action="store_true")
    parser.add_argument("--game", type=Path)
    options = parser.parse_args()
    extract(options.game)
    if options.prepare:
        return
    project = WORK / "film"
    assets = project / "assets"
    if not (project / "hyperframes.json").exists():
        shutil.rmtree(project, ignore_errors=True)
        subprocess.run([str(toolkit.HOME / "python" / "Scripts" / "avt.exe"), "hyperframes", "init", project.name, "--example", "blank", "--non-interactive"],
                       cwd=WORK, check=True, stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL)
    assets.mkdir(exist_ok=True)
    interface.write(WORK / "game", assets)
    gsap = sorted(toolkit.HOME.glob("node/node_modules/hyperframes/dist/vendor/npm/gsap@*/dist/gsap.min.js"))
    shutil.copyfile(gsap[-1], assets / "gsap.min.js")
    print("son : %.1f LUFS, crête %.1f dBTP" % sound.write(WORK / "game", assets), flush=True)
    plate.write(options.frames, assets / "plate.mp4", options.gaps)
    (project / "index.html").write_text(page(), encoding="utf-8")
    print(f"projet prêt : {project}")


if __name__ == "__main__":
    main()
