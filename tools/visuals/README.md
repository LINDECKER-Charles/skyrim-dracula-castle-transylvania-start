# Visuals

The images of `docs/images/` are renders: the castle in Transylvania, the shore of Solitude and its forge, assembled in Blender from the installed Skyrim
Special Edition and Dracula's Castle, then captioned. Two commands, from anywhere:

    python -I tools/visuals/scenes.py                          # export the place, assemble it, render the views
    python -I tools/visuals/build.py                           # compose docs/images/

`-I` because the scripts parse files read from the game. `--skip-extract`, `--skip-export` and `--skip-build` reuse what
is in `work/`, `--no-render` stops once the places are assembled, `--views FILE` tries another list of views, `--only a,b` limits the run to some images or shots, `--draft` renders small and quick into
`work/scenes/drafts/`, `--game DIR` names the game folder instead of detecting it.

Needs:

- the game and Dracula's Castle v2b installed (both read-only), and the built plugin in `dist/`;
- the .NET SDK of `global.json`; Python 3.13 with Pillow and numpy;
- Blender 5.1 (`BLENDER`: path of `blender.exe`) with an OptiX graphics card and about 3 GB of free video memory, and
  [PyNifly](https://github.com/BadDogSkyrim/PyNifly) (`PYNIFLY`: folder that holds `io_scene_nifly`).

| Image | Shot | Used by |
|---|---|---|
| `banner` | `castle-wide` | README header |
| `nexus-cover` | `castle` | Nexus main image and description |
| `nexus-header` | `castle-wide` | Nexus page header |
| `castle` | `castle` | README, Nexus gallery |
| `solitude` | `solitude-before`, `solitude-after` | README, Nexus gallery and description |
| `steps` | `tome`, `tome-made`, `entrance` | Nexus gallery and description |
| `bridges` | `towers` | Nexus gallery and description |
| `entrance`, `enemies`, `tome` | same name | Nexus gallery and description, README (`tome`) |

The view `solitude-calm` is for the film only (`../video/`), which starts each of its shots from one of these views.

## From the plugins to the views (`scenes.py`)

`shots.json` lists the places and their shots. A place: `cell` (EditorID of an interior cell or of a worldspace), `area`
("X,Y,RADIUS" in cells, worldspaces only), `enabled` (object IDs of `DraculasCastle.esp` counted as enabled), `props`
(items laid out for the picture: `form`, `position`, `rotation`, and `veil`, the name of the group they fade with),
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

One module per image in `images/`: `NAME`, `SIZE`, `STAMP` and `render(assets)`. `_scene.py` lays a caption over a view,
`kit.py` draws the text in the game's typefaces, `swf.py` reads them from the interface files that `GameAssets extract`
copies into `work/game-assets/`. Rules:

1. A caption quotes a sentence of `README.md` or `docs/DESIGN.md` (`assets.src`): when the document changes, the build
   stops.
2. `STAMP = True` on every image: it is a render, not a screenshot. No logo of the game, its publisher or Konami.
3. A new image gets its row in `docs/images/CREDITS.md` and in the table above.

`build.py` is byte-deterministic for given views. The renders are not: Cycles and its denoiser depend on the graphics
card and driver.
