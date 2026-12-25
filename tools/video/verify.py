"""What can be told of the film without computing a picture: its times, its cameras, its words and the files that it borrows.

    python tools/video/verify.py

It needs work/video/game/, which assemble.py --prepare makes, and the places assembled in work/scenes/; render.ps1 runs both
first. The places themselves are checked by scene.py --check.
"""
import html
import json
import re
import sys

import assemble
import film
import interface
import sound
import swf

GAME = assemble.WORK / "game"
CELL, STEP = 4096, 128  # game units covered by a cell, and by one step of its heights
ABOVE = 40  # game units that the camera keeps above the ground
WIDTHS = {"title": ("bold", 128, 0.035), "words": ("medium", 88, 0.085), "detail": ("light", 46, 0.06), "facts": ("light", 46, 0.1),
          "thing": ("medium", 42, 0.04), "notice": ("light", 36, 0.05)}  # as page.html says: face, size, letter spacing


def times():
    shots = film.SHOTS
    if shots[0].start or shots[-1].end != film.AT["card"] or any(a.end != b.start for a, b in zip(shots, shots[1:])):
        yield "les plans ne se suivent pas"
    shown = sorted((start, end, name) for name, start, end in film.TITLES)
    for (_, end, one), (start, _, other) in zip(shown, shown[1:]):
        if end > start:
            yield f"« {one} » et « {other} » sont ensemble à l'écran"
    for start, end, name in (*shown, (*film.PROMPT, "prompt")):
        if name != "end" and not any(s.start <= start and end <= s.end for s in shots):
            yield f"« {name} » passe une coupe"
        if end - start < 1.4:
            yield f"« {name} » ne reste que {end - start:.1f} s"
    for shot in shots:
        for name, (start, _, end, _) in shot.veils.items():
            if not 0 <= start < end <= shot.end - shot.start:
                yield f"{shot.name} : « {name} » change hors du plan"


def cameras():
    lands = {}
    for shot in film.SHOTS:
        if film.camera(shot, 0)[:2] != film.seen_from(shot.view)[:2]:
            yield f"{shot.name} ne part pas de la vue {shot.view}"
        if shot.place not in lands:
            file = film.SCENES / shot.place / "scenes" / f"{film.PLACES[shot.place]['cell']}.json"
            lands[shot.place] = {(land["x"], land["y"]): land["heights"] for land in json.loads(file.read_text(encoding="utf-8"))["land"]}
        lowest = 1e9
        for i in range(shot.count):
            x, y, z = film.camera(shot, i / film.FPS)[0]
            heights = lands[shot.place].get((int(x // CELL), int(y // CELL)))
            if heights:
                lowest = min(lowest, z - heights[int(y % CELL // STEP)][int(x % CELL // STEP)])
        print(f"{shot.name} : {shot.count} images, au plus bas à {lowest:.0f} unités du terrain" if lowest < 1e9 else f"{shot.name} : {shot.count} images, hors du terrain chargé")
        if lowest < ABOVE:
            yield f"{shot.name} : la caméra passe à {lowest:.0f} unités du terrain"


def words(page):
    fonts = {weight: swf.font(GAME / interface.LETTERS, name, bold)[0] for weight, (name, bold) in interface.FONTS.items()}
    for kind, (weight, size, spacing) in WIDTHS.items():
        for text in re.findall(rf'<(?:h1|h2|p) class="{kind}(?: shadow)?">(.*?)</(?:h1|h2|p)>', page):
            for row in text.split("<br />"):
                line = html.unescape(re.sub(r"<[^>]+>", "", row)).replace("\xa0", " ")
                missing = {c for c in line if c not in fonts[weight]}
                if missing:
                    yield f"« {line} » : lettres absentes {sorted(missing)}"
                    continue
                width = sum(fonts[weight][c][0] for c in line) * size / 2048 + spacing * size * len(line)
                print(f"{kind} : « {line} », {width:.0f} px")
                if width > 1760:
                    yield f"« {line} » est trop large : {width:.0f} px"


def main():
    missing = [f"fichier du jeu absent : {file}" for file in (*interface.FILES, *sound.FILES) if not (GAME / file).exists()]
    missing += [f"lieu non assemblé : {place}" for place in {s.place for s in film.SHOTS} if not (film.SCENES / f"{place}.blend").exists()]
    page = assemble.page()
    wrong = missing or [*times(), *cameras(), *words(page)]
    print("\n".join(f"ERREUR {w}" for w in wrong) or "film : rien à signaler")
    sys.exit(1 if wrong else 0)


if __name__ == "__main__":
    main()
