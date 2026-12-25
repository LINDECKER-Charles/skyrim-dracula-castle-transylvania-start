# Film

A 50-second film that presents the mod: 1920 x 1080, 30 pictures a second, H.264. The places are those of the images of the
page (`../visuals/`); the letters, the sounds and the music come from the installed game. Nothing of the game nor of
Dracula's Castle enters the repository: everything is written to the git-ignored `work/`.

```
tools\video\render.ps1 -Check     # goes through every picture and computes none
tools\video\render.ps1 -Draft     # film-draft.mp4: the same film, small and rough, to judge its rhythm
tools\video\render.ps1            # film.mp4
```

It checks everything before it computes a picture. A stopped run goes on where it was: start the same command again. It
waits while the game runs and for ten minutes after, and while two other Blender are at work. To compute one shot again,
delete its pictures in `work/video/frames/`; `python tools/video/film.py` tells their numbers.

## The film

| Seconds | Picture | Title |
|---|---|---|
| 0 - 6 | The castle in Transylvania | the name of the mod |
| 6 - 13.2 | The castle off the docks of Solitude fades away, the city stays | No castle at Solitude |
| 13.2 - 21.2 | At the forge of Solitude, the ingredients become the tome, and the player reads it | Make the tome at a forge |
| 21.2 - 29 | A flash, then the front door | Travel to the front door |
| 29 - 33.5 | Two of the enemies on the way up | |
| 33.5 - 40 | The towers and their bridges | The whole castle awaits |
| 40 - 45 | A flash, then Solitude without the castle | And back again |
| 45 - 50 | End card | the name, what it needs, how it was made |

## How it is made

| File | What it does |
|---|---|
| `film.py` | The film as data: shots, cameras, what fades, when each title comes. Change the film here |
| `scene.py` | Blender: opens a place assembled by `../visuals/scenes.py`, moves it, computes the pictures |
| `swf.py`, `interface.py` | Read the interface files of the game, and turn them into fonts and drawings |
| `sound.py` | Mixes `music.wav` and `effects.wav`, together at -14 LUFS |
| `plate.py` | The picture track: vignette, end card |
| `page.html`, `assemble.py` | The titles, as a HyperFrames page, and all that it needs |
| `verify.py` | Checks the times, the cameras, the words and the borrowed files, without Blender |
| `render.ps1` | Runs everything in order |

Each shot starts from a view of `../visuals/shots.json`, with its sky and its lamps: change the light there, for the image
and for the film. Most cuts fall on beats of the music that the vampires' castle of Dawnguard plays (`AT` in `film.py`).

To put another music, replace `work/video/film/assets/music.wav` by a 50-second file, then run
`avt hyperframes render work/video/film -o work/video/film.mp4 --quality delivery --video-frame-format png`.

## Needs

What `../visuals/` needs, and FFmpeg, HyperFrames and Python with fontTools. The script finds the programs where the local
toolkits put them; `BLENDER` and `PYNIFLY` name other places.

This is a render, and the film says so. The castle that fades away, the tome that waits on the table and the flash of the
passage belong to the film: in the game, the castle was never there, a forge puts the tome in the inventory, and the power is
used once the tome is read.
