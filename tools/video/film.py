"""The film as data: what each shot shows, when, and from where.

Pure Python: scene.py (Blender), sound.py, assemble.py and verify.py all read it. A shot takes its place, its sky, its lamps
and its framing from a view of ../visuals/shots.json, which is also a picture of the page, and moves around that camera.
Positions are in game units; the times of a shot count from its first picture, in seconds.
"""
import json
from dataclasses import dataclass, field
from pathlib import Path

FPS, SIZE, LENGTH = 30, (1920, 1080), 50.0
SCENES = Path(__file__).resolve().parents[2] / "work" / "scenes"  # the places that ../visuals/scenes.py assembles
PLACES = json.loads((Path(__file__).resolve().parents[1] / "visuals" / "shots.json").read_text(encoding="utf-8"))
VIEWS = {view["name"]: (place, view) for place, content in PLACES.items() for view in content["shots"]}

# The music is one track of the game in two takes: (second of the file, second of the film). Most cuts fall on its beats.
FIRST, SECOND, JOIN = 45.2, 55.34, 28.8


def beat(second):
    """A beat of the file, in seconds of the film."""
    return round(second - (FIRST if second < 74 else SECOND), 3)


AT = {"name": beat(46.50), "solitude": beat(51.19), "fading": beat(53.94), "gone": beat(57.88), "forge": beat(58.38), "tome": beat(63.13),
      "travel": beat(66.35), "enemies": beat(84.34), "towers": beat(88.84), "back": beat(95.34), "card": 45.0}


@dataclass(frozen=True)
class Shot:
    name: str
    view: str
    start: float  # second of the film
    end: float
    path: tuple  # camera: (second, eye, target, lens, pace towards this point)
    veils: dict = field(default_factory=dict)  # group: (second, level, second, level); it keeps the levels outside of them

    @property
    def place(self):
        return VIEWS[self.view][0]

    @property
    def light(self):
        return VIEWS[self.view][1]

    @property
    def first(self):
        return round(self.start * FPS)

    @property
    def count(self):
        return round(self.end * FPS) - self.first


PACES = {
    "even": lambda x: x,
    "smooth": lambda x: x * x * x * (x * (6 * x - 15) + 10),
    "stop": lambda x: 1 - (1 - x) ** 3,
}


def camera(shot, second):
    """Eye, target and lens at a second of the shot. Before and after the path, an even move keeps its speed: the motion
    blur looks one picture beyond each cut."""
    path = shot.path
    before, after = next(((a, b) for a, b in zip(path, path[1:]) if second <= b[0]), path[-2:])
    x = (second - before[0]) / (after[0] - before[0])
    if after[4] != "even":
        x = PACES[after[4]](min(1.0, max(0.0, x)))
    mix = lambda a, b: a + (b - a) * x  # noqa: E731
    return tuple(map(mix, before[1], after[1])), tuple(map(mix, before[2], after[2])), mix(before[3], after[3])


def levels(shot, second):
    """{group: how much of it shows}: what fades during the shot, over what its view hides."""
    shown = dict(shot.light.get("veils", {}))
    for name, (start, low, end, high) in shot.veils.items():
        shown[name] = low + (high - low) * PACES["smooth"](min(1.0, max(0.0, (second - start) / (end - start))))
    return shown


def seen_from(view):
    """The camera of a view: (eye, target, lens)."""
    shot = VIEWS[view][1]
    return tuple(shot["camera"]), tuple(shot["target"]), shot["lens"]


def since(start, name):
    """Seconds from a cut to a beat."""
    return round(AT[name] - AT[start], 3)


def length(start, end):
    return since(start, end)


TOME, MADE = seen_from("tome"), seen_from("tome-made")
SHOTS = (
    Shot("castle", "castle", 0, AT["solitude"], (
        (0, *seen_from("castle"), ""),
        (AT["solitude"], (-9100, 650, -25250), (3000, 3500, -25250), 13.9, "even"))),
    Shot("solitude", "solitude-before", AT["solitude"], AT["forge"], (
        (0, *seen_from("solitude-before"), ""),
        (length("solitude", "forge"), (-53600, 72900, -10400), (-58900, 98000, -10400), 16.6, "even")),
        veils={"castle": (since("solitude", "fading") - 0.3, 1.0, since("solitude", "gone"), 0.0)}),
    Shot("forge", "tome", AT["forge"], AT["travel"], (
        (0, *TOME, ""), (2.4, (-60921, 106768, -7803), TOME[1], 33.5, "even"), (5.9, *MADE, "smooth"),
        (length("forge", "travel"), (-60893, 106787, -7827), MADE[1], 41, "even")),
        veils={"ingredients": (2.7, 1.0, 4.2, 0.0), "tome": (since("forge", "tome") - 0.7, 0.0, since("forge", "tome") + 0.7, 1.0)}),
    Shot("door", "entrance", AT["travel"], AT["enemies"], (
        (0, *seen_from("entrance"), ""),
        (length("travel", "enemies"), (1120, -790, -26290), (2900, 250, -26290), 17, "stop"))),
    Shot("enemies", "enemies", AT["enemies"], AT["towers"], (
        (0, *seen_from("enemies"), ""),
        (length("enemies", "towers"), (7400, -1500, -16265), (7440, -1040, -16238), 25, "even"))),
    Shot("towers", "towers", AT["towers"], AT["back"], (
        (0, *seen_from("towers"), ""),
        (length("towers", "back"), (-4300, -8300, -18200), (4500, 1300, -14300), 20, "even"))),
    Shot("back", "solitude-calm", AT["back"], AT["card"], (
        (0, *seen_from("solitude-calm"), ""),
        (length("back", "card"), (-45400, 80200, -9300), (-60000, 98000, -9300), 19, "even"))),
)

# Words on the picture, by second of the film. The page lays them out.
TITLES = (
    ("name", AT["name"], AT["solitude"] - 0.1), ("solitude", AT["gone"] - 2.6, AT["forge"] - 0.1), ("forge", AT["forge"] + 0.5, AT["forge"] + 5.4),
    ("door", AT["travel"] + 1.0, AT["enemies"] - 0.2), ("climb", AT["towers"] + 0.4, AT["back"] - 0.15),
    ("back", AT["back"] + 0.6, AT["card"] - 0.1), ("end", AT["card"] + 0.15, LENGTH),
)
PROMPT = (AT["travel"] - 1.95, AT["travel"] - 0.45)  # "Read", then the player presses the key
FLASHES = (AT["travel"], AT["back"])  # the passage, there and back: the light covers the cut


def shot_at(frame):
    """The shot of a picture of the film, and the picture of the shot. The last one stays under the end card."""
    last = SHOTS[-1]
    if frame >= last.first + last.count:
        return last, last.count - 1
    shot = next(s for s in SHOTS if s.first <= frame < s.first + s.count)
    return shot, frame - shot.first


if __name__ == "__main__":
    for s in SHOTS:
        print(f"{s.name:10s} {s.start:6.2f} -> {s.end:6.2f} s  pictures {s.first:4d} + {s.count:3d}  {s.place}, {s.view}")
    print(f"{sum(s.count for s in SHOTS)} pictures to compute, {round(LENGTH * FPS)} in the film")
