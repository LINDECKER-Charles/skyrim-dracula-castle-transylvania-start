# Visuals

The images of `docs/images/` are renders: the castle in Transylvania, the shore of Solitude and its forge, assembled in Blender from the installed Skyrim
Special Edition and Dracula's Castle, then captioned. Two commands, from anywhere:

    python -I tools/visuals/scenes.py                          # export the place, assemble it, render the views
    python -I tools/visuals/build.py                           # compose docs/images/

`-I` because the scripts parse files read from the game. `scenes.py`: `--skip-export` and `--skip-build` reuse what is in
`work/`, `--no-render` stops once the places are assembled, `--views FILE` tries another list of views, `--draft` renders
small and quick into `work/scenes/drafts/`, `--game DIR` names the game folder instead of detecting it. `--only a,b`
limits `scenes.py` to some shots, `build.py` to some images.

The two 1.3.0 previews are separate from the batch above. Prepare the shore scene and run
[`patrol.py`](patrol.py) from the repository root to render the two patrols into `work/renders/`.

    python -I tools/visuals/scenes.py --only solitude-after --no-render
    blender -b --factory-startup --python-exit-code 3 --python tools/visuals/patrol.py -- work/scenes --extract --final

The published `patrol.jpg` uses the east patrol view with a caption. The `journal.jpg` composite places the quest
entry and objective from `PassageQuestChange.cs` in a reconstruction of the SkyUI journal over the wider view.
Only the finished journal illustration is versioned. See the [credits](../../docs/images/CREDITS.md).

The emblem on them is modelled apart, and its render is in the repository. Only when it changes:

    blender -b --factory-startup --python-exit-code 3 --python tools/visuals/emblem.py -- docs/images

Needs:

- the game and Dracula's Castle v2b installed (both read-only), and the built plugin in `dist/`;
- the .NET SDK of `global.json`; Python 3.13 with Pillow and numpy; Windows, for its Bahnschrift font;
- Blender 5.1 (`BLENDER`: path of `blender.exe`) with an OptiX graphics card and about 3 GB of free video memory, and
  [PyNifly](https://github.com/BadDogSkyrim/PyNifly) (`PYNIFLY`: folder that holds `io_scene_nifly`).

| Image | Shot | Used by |
|---|---|---|
| `banner` | `castle-wide` | README header |
| `nexus-cover` | `cover` | Nexus main image and description |
| `nexus-header` | `castle-wide` | Nexus page header |
| `solitude` | `solitude-before`, `solitude-after` | README, Nexus gallery and description |
| `castle`, `entrance` | same name | Nexus gallery |
| `stone` | `stone` | README, Nexus gallery and description |
| `steps` | `recipe`, `tome-made`, `entrance` | Nexus gallery and description |
| `tome` | `recipe` | README, Nexus gallery and description |
| `power` | `power` | Nexus gallery and description |
| `leo` | `leo` | README, Nexus gallery and description |
| `bridges` | `towers` | README, Nexus gallery and description |
| `enemies` | `witchblades` | Nexus gallery and description |
| `count` | `count` | Nexus gallery and description |

The film (`../video/`) starts each of its shots from a view of the list: `solitude-calm`, `tome` and `enemies` are there for it.

## From the plugins to the views (`scenes.py`)

`shots.json` lists the places and their shots. A place: `cell` (EditorID of an interior cell or of a worldspace), `area`
("X,Y,RADIUS" in cells, worldspaces only), `enabled` (object IDs of `DraculasCastle.esp` counted as enabled), `props`
(what is laid out for the picture: `form`, an item or the reference of an actor, `position`, `rotation`, and `veil`, the
name of the group an item fades with),
`without` (those of the `enabled` markers that the other state of the place lacks: what differs is the group `castle`).

1. `GameAssets scene` (C# + Mutagen, built by CI) resolves the place over the load order: enabled references, texture
   swaps, lights, actors, landscape. It writes `work/scenes/<place>/scenes/<cell>.json` and copies the files it names, the
   mod's loose files first, then the vanilla archives. What is missing is listed.
2. `castle3d.py build`, run by Blender, turns that into `work/scenes/<place>.blend`: meshes through PyNifly, materials
   from the shader properties, actors on the first frame of their idle, landscape layers, sea.
3. `castle3d.py shoot` renders the shots with Cycles into `work/scenes/frames/<shot>.png`.

A shot: `name`, `camera` and `target` (game units), `lens` (mm, 36 mm sensor), `size` (default 1920x1080), `shift` (view
camera shift: keeps verticals vertical), `exposure`, `samples`, `lights` (factor on the lights of the plugin), `fill`
(`[position, watts, colour]` lamps added for the picture), `ambient` (interiors), `sky` (exteriors: moon, clouds,
horizon and zenith colours, moonlights, mist), `veils` (how much of each group shows, from 0 to 1: `veil.py`).

## From the views to the images (`build.py`)

One module per image in `images/`: `SIZE` and `render(docs)`, which lays shades, a caption or notes over a view with
`kit.py`. The look is the one of
[Thieves Guild Trophy Placeholders](https://github.com/LINDECKER-Charles/skyrim-thief-guilde-placeholder): one view, one
title, one line, the emblem, a single colour for what is secondary. Rules:

1. A caption quotes a sentence of `README.md` or `docs/DESIGN.md` (`docs.readme`, `docs.design`): when the document
   changes, the build stops. The text of the power is read from the class that writes it in the plugin.
2. A note points at a place of the game (`kit.locate`), given in game units: it follows the camera of `shots.json`.
3. `kit.save` writes on every image that it is a render, not a screenshot. No logo of the game, its publisher or Konami.
4. A new image gets its row in `docs/images/CREDITS.md` and in the table above.

`build.py` is byte-deterministic for given views. The renders are not: Cycles and its denoiser depend on the graphics
card and driver.
