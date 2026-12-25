"""The sound of the film, from the files of the game: music.wav, which can be replaced, and effects.wav.

The music is the one that the vampires' castle of Dawnguard plays, in two takes, then the sting of a place that has just been
found. The effects follow the times of film.py. Both files are levelled together: the loudness and the peaks are those of
their sum.
"""
import numpy as np

import film
import toolkit

RATE, LOUDNESS, CEILING = 48000, -14.0, -1.8  # samples per second, LUFS, dB
FX, CUE = "sound/fx", "music/dlc01/dungeon/mus_dungeon_dlc_vampirecastle_01.xwm"

# (file, second of the film, second of the file, decibels, seconds to come in, second of the film it is gone by, seconds to go)
SCORE = (
    (CUE, 0.0, film.FIRST, 6.0, 0.8, film.JOIN + 0.6, 1.2),
    (CUE, film.JOIN - 0.6, film.JOIN - 0.6 + film.SECOND, 6.0, 1.2, 46.5, 2.0),
    ("music/dread/mus_discover_dread_03.xwm", film.AT["card"] - 0.05, 0.0, 0.0, 0.0, film.LENGTH, 1.2),
)
WIND = f"{FX}/amb/dungeon/fort/windradius/amb_dungeon_fort_windradius_02_2dlp.wav"
FIRE = f"{FX}/obj/obj_blacksmithforge.wav"
# What each place sounds like: (file, decibels). The files loop.
PLACES = {"transylvania": ((WIND, -8.0),), "solitude": ((WIND, -12.0),), "forge": ((FIRE, -20.0),)}
# What happens, by second of the film: (file, second, decibels, side from -1, left, to 1, right).
PASSAGE, PASSAGE_PEAK = f"{FX}/mag/conjure/mag_conjure_portal.wav", 2.72  # it grows until then, where the light covers the cut
HAMMER = [f"{FX}/npc/human/blacksmithhammer/npc_human_blacksmith_hammer_0{n}.wav" for n in (1, 2, 3)]
EFFECTS = (
    (f"{FX}/ui/ui_quest_new.wav", film.AT["name"] - 0.3, -13.0, 0.0),
    (f"{FX}/dlc01/qst/soulcairnportal/qst_soul_cairn_portal_open_01.wav", film.AT["fading"] - 0.3, -9.0, -0.2),
    *((name, film.AT["forge"] + 0.5 + 0.62 * n, -9.0, 0.4) for n, name in enumerate(HAMMER)),
    (f"{FX}/ui/enchanting/ui_enchanting_itemdestroy_01.wav", film.AT["forge"] + 2.9, -12.0, 0.0),
    (f"{FX}/ui/smithing/ui_smithing_creategeneric_01.wav", film.AT["tome"] - 0.1, -3.0, 0.0),
    (f"{FX}/itm/book/open/itm_book_open_01.wav", film.PROMPT[1], 4.0, 0.0),
    *((PASSAGE, second - PASSAGE_PEAK, -6.0, 0.0) for second in film.FLASHES),
)
FILES = sorted({CUE, WIND, FIRE, *(name for name, *_ in SCORE), *(name for name, *_ in EFFECTS)})


def gain(decibels):
    return 10 ** (decibels / 20)


class Sounds:
    """The files of the game, as (samples, 2) arrays."""

    def __init__(self, game):
        self.game, self.read = game, {}

    def __call__(self, name):
        if name not in self.read:
            raw = toolkit.run("-i", self.game / name, "-ac", 2, "-ar", RATE, "-f", "f32le", "-", capture_output=True).stdout
            self.read[name] = np.frombuffer(raw, np.float32).reshape(-1, 2)
        return self.read[name]


def lay(track, sound, second, decibels=0.0, side=0.0):
    """Adds a sound to a track; side goes from -1, left, to 1, right."""
    start = round(second * RATE)
    sound = sound[max(0, -start):][:len(track) - max(0, start)]
    start = max(0, start)
    track[start:start + len(sound)] += sound * gain(decibels) * (np.sqrt([1 - side, 1 + side]))


def score(sounds, track):
    for name, second, skip, decibels, into, end, leave in SCORE:
        sound = sounds(name)[round(skip * RATE):][:round((end - second) * RATE)].copy()
        for length, part in ((into, slice(None, None)), (leave, slice(None, None, -1))):
            if length:
                ramp = np.sin(np.linspace(0, np.pi / 2, round(length * RATE)))[:, None] ** 2
                view = sound[part]
                view[:len(ramp)] *= ramp[:len(view)]
        lay(track, sound, second, decibels)


def places(sounds, track):
    """The background of each place, crossfaded where the film goes from one to the other."""
    fade = 0.04
    for shot in film.SHOTS:
        end = film.LENGTH if shot is film.SHOTS[-1] else shot.end
        for name, decibels in PLACES[shot.place]:
            loop, length = sounds(name), round((end - shot.start + fade) * RATE)
            first = round(shot.start * RATE)  # the same place of the loop on both sides of a cut in one place
            piece = loop[(np.arange(length) + first) % len(loop)].copy()
            ramp = np.linspace(0, 1, round(fade * RATE))[:, None]
            piece[:len(ramp)] *= ramp
            piece[-len(ramp):] *= ramp[::-1]
            lay(track, piece, shot.start, decibels)


def effects(sounds, track):
    for name, second, decibels, side in EFFECTS:
        lay(track, sounds(name), second, decibels, side)


def holding(mix):
    """The gain that keeps a sound under the ceiling: it falls 5 ms ahead of a peak and comes back in 120 ms."""
    step = RATE // 1000
    peaks = np.abs(mix[:len(mix) // step * step]).reshape(-1, step, 2).max((1, 2))
    needed = np.minimum(1, gain(CEILING) / np.maximum(peaks, 1e-9))
    ahead = np.min([np.roll(needed, -k) for k in range(6)], 0)
    kept, level = np.empty_like(ahead), 1.0
    for i, wanted in enumerate(ahead):
        level = wanted if wanted < level else level + (wanted - level) * (1 - np.exp(-1 / 120))
        kept[i] = level
    smooth = np.convolve(np.pad(kept, 2, "edge"), np.ones(5) / 5, "valid")
    return np.interp(np.arange(len(mix)) / step, np.arange(len(smooth)) + 0.5, np.minimum(smooth, ahead))[:, None]


def write(game, assets):
    """Returns the loudness and the true peak of the film."""
    sounds, length = Sounds(game), round(film.LENGTH * RATE)
    music, others = np.zeros((length, 2)), np.zeros((length, 2))
    score(sounds, music)
    places(sounds, others)
    effects(sounds, others)
    whole, level = assets / "whole.wav", 0.0

    def save(file, samples):
        toolkit.run("-f", "f32le", "-ar", RATE, "-ac", 2, "-i", "pipe:0", "-c:a", "pcm_s24le", file, data=samples.astype(np.float32).tobytes())

    for _ in range(4):  # the ceiling takes some loudness away: a few turns give it back
        louder = gain(level)
        hold = holding((music + others) * louder)
        save(whole, (music + others) * louder * hold)
        loud, peak = toolkit.loudness(whole)
        if abs(loud - LOUDNESS) < 0.15:
            break
        level += LOUDNESS - loud
    save(assets / "music.wav", music * louder * hold)
    save(assets / "effects.wav", others * louder * hold)
    whole.unlink()
    return loud, peak

