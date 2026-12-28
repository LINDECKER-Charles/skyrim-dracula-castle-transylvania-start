# Image credits

The images of this folder are **renders, not in-game screenshots**. [`tools/visuals/`](../../tools/visuals/README.md)
reads an installed copy of **The Elder Scrolls V: Skyrim Special Edition** and of **Dracula's Castle** by ayrasci on the
maintainer's machine, assembles the castle, the shore of Solitude and its forge in Blender at the positions the game, `DraculasCastle.esp` and
`DraculasCastleTransylvaniaStart.esp` set, and lays the captions over them. Each image says so in a corner.

No file of the game or of Dracula's Castle is in this repository, not even in extracted or converted form: the tools
copy what they need into the gitignored `work/` folder, and only the rendered images are versioned. The mod archive
contains none of these images.

| File | Size | Content |
|---|---|---|
| `banner.jpg` | 1280x400 | the castle in Transylvania, title |
| `nexus-cover.jpg` | 1920x1080 | the castle and its mountains, title |
| `nexus-header.jpg` | 1300x372 | the view of the banner, no title |
| `castle.jpg` | 1920x1080 | the castle in its mountains |
| `solitude.jpg` | 1920x1080 | the shore of Solitude with the castle of the original, and without it |
| `patrol.jpg` | 1920x1080 | a vampire with two Dawnguard death hounds opposite the docks |
| `journal.jpg` | 1920x1080 | the first quest objective in a reconstructed SkyUI journal over the shore render |
| `steps.jpg` | 1920x1080 | the tome with its ingredients, the tome, the front door |
| `tome.jpg` | 1920x1080 | the tome and its ingredients, laid on the table of the forge of Solitude for the picture |
| `power.jpg` | 1920x1080 | the tome, and the text of the power, which the plugin holds, in a drawn frame |
| `entrance.jpg` | 1920x1080 | the front door |
| `stone.jpg` | 1920x1080 | the return stone, left of the bridge |
| `leo.jpg` | 1920x1080 | Leo Belmont by the front door |
| `bridges.jpg` | 1920x1080 | the towers, each bridge and its enemies |
| `enemies.jpg` | 1920x1080 | two enemies in front of a tower door |
| `count.jpg` | 1920x1080 | the Count's door and its two guards |
| `emblem.png` | 900x900 | the emblem of the add-on, transparent background |

**What differs from the game.** The renderer is Blender's Cycles, not the game's engine: light bounces, materials are
approximated, and there are no particles, animated effects or weather. The night sky, the mist, the sea and some
fill lights are added. The castle lights use adjusted strengths. Castle actors hold the first frame of their idle
animation. The patrol is posed in motion. The vampire's red armour illustrates one possible outfit.

## Dracula's Castle (ayrasci and thedarkone1047)

[Dracula's Castle](https://www.nexusmods.com/skyrimspecialedition/mods/53976) v2b: the architecture, furniture,
creatures and layout the images show are the mod's. Its author writes that most of its assets "belong to Bethesda,
Konami or modders resources", many of them retextured or altered: the original page credits each resource, and that
credit list applies to what these images show.

The original page credits these authors for its visual resources. The images may show the work of any of them:

- Konami, Zardalu and thedarkone1047 (Dark Lord's Fortress), Zardalu (Vampire Castle), OldSaltyCroc (Dawnguard Castle
  Floor), badgremlin, InsanitySorrow, Mihail (Rustic Weapons Pack, Necromaster Robes, Enemy Bats, Foglings), LWatson95
  (Liam's Clutter Resource), Oaristys (Modder's Resource Pack), Elianora (Extra Resources);
- Prometheus (Beast Skeletons), bfadragon (Resource extra food), Blary, jet4571 (Jets Resources), Stoverjm (Open Books
  Library), Runspect (Resources for modders), Ochinsama (Witch Hat), JadeRoyale (Pottery Recolor), BrettM (FPI Experiment
  Pack 1), Leodoidao, mmccarthy4 (The DoomStryke);
- Deserter X, dianka33, Hanaisse and docteure (DX Staff of Necromancy), cryptoporus (Kinoko Headgear), MyFirstPony
  (Spriggan Mask), ARYANtheAG (Beast Masks of Skyrim), ghosu (Helmets Bone Shield and Staff), Vicn (Creature Pack),
  dogtown1 (Skyrim Monster Mod), Skinnytecboy (Be a Skeleton Ghost Pirate), Misuzu (MSZ Goods), DeadMerc0610
  (Darksiders 2 Death mask);
- BurntBiscuit and Tyf-E (HD Jack of Blades Armour), MoicoM (Guy Fawkes Mask), Gendundrup (Nexus Creature Resource),
  XvomTheMad (The Spider's Leg), Neighgoth (Draugr Cat Resource), Kelretu (Modders Resources), opusGlass (Cannibal
  Draugrs), jerminator (Skeleton Textures), PraedythXVI (Unique Skulls HD), Aipex8 (Fangs and Eyes), patobek (Crimson
  Ranger Armor).

The author allows patches that require the mod ("Feel free to make patches that require this file."). That sentence
covers the patch, not pictures of the mod. The images are here to show what this add-on changes, on a page that
requires and links the original; they will be changed or removed if ayrasci, or the author of a resource they show, asks for it.

## Skyrim Special Edition (ZeniMax Media / Bethesda Softworks)

| Game file | Used for |
|---|---|
| `Skyrim - Meshes*.bsa`, `Skyrim - Textures*.bsa`, `Skyrim - Animations.bsa`, `Dawnguard.bsa`, `HearthFires.bsa`, `Dragonborn.bsa` | the vanilla meshes, textures, skeletons and idle animations the castle's cells place |
| `Skyrim.esm` and the other masters of `DraculasCastle.esp` | placed references, landscape |
| `textures/sky/masser_full.dds` | the moon |

Skyrim, The Elder Scrolls and Bethesda are trademarks of ZeniMax Media Inc. and its affiliates. This project is not
affiliated with them, nor with Konami; none of their logos appears in any image.

**Journal.** The preview recreates the [SkyUI](https://www.nexusmods.com/skyrimspecialedition/mods/12604)
journal from a local installation. Its quest entry and objective come from the generated plugin. The time and
neighbouring quests are illustrative. SkyUI is optional and the patch makes no interface changes.

**Typeface.** The captions use Bahnschrift from Windows. The journal preview uses Futura Condensed from the
local game interface. No font or interface file is distributed.

**Emblem.** The castle in a crescent moon was modelled for this add-on by [`emblem.py`](../../tools/visuals/emblem.py), without
any file of the game or of the mods. It is not a logo of Dracula's Castle.

## License

The generator (`tools/visuals/`) is under the repository's [GPL-3.0-or-later license](../../LICENSE), like the rest of
it. The images are **not**: they show content of Skyrim Special Edition, which belongs to ZeniMax Media / Bethesda
Softworks, and of Dracula's Castle, which belongs to ayrasci and to the authors of the resources the mod credits. Do not
reuse them outside this add-on's pages.
