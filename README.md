<p align="center"><img src="docs/images/banner.jpg" alt="Dracula's Castle - Transylvania Start: the castle by night in the mountains of Transylvania" width="100%"></p>

# Dracula's Castle - Transylvania Start

**English** | [Français](README.fr.md)

[![CI](https://github.com/LINDECKER-Charles/skyrim-dracula-castle-transylvania-start/actions/workflows/ci.yml/badge.svg)](https://github.com/LINDECKER-Charles/skyrim-dracula-castle-transylvania-start/actions/workflows/ci.yml)
[![License: GPL-3.0-or-later](https://img.shields.io/badge/license-GPL--3.0--or--later-blue.svg)](LICENSE)

An add-on for [Dracula's Castle](https://www.nexusmods.com/skyrimspecialedition/mods/53976) by ayrasci (v2b), for Skyrim
Special Edition and Anniversary Edition. The castle stands in Transylvania from the start, instead of off the Solitude
docks until the final boss is dead. Loot the spell tome from a vampire near Solitude or make it at a forge to travel there and back.

Download `DraculasCastleTransylvaniaStart-<version>.zip` from the
[releases](https://github.com/LINDECKER-Charles/skyrim-dracula-castle-transylvania-start/releases).

## Features

- **Two patrols at Solitude** roam the former castle site opposite the docks. Each has one vampire and two death
  hounds. The castle and its invisible walls are gone.
- **The whole castle is set up in Transylvania**: the original leaves 12 of the 15 outside doors there without destination.
  The bridges, their enemies, Leo Belmont and the castle guards are in place.
- **A way in and out**: the tome teaches *Passage to Transylvania*, a lesser power without cost.
- **Never stuck in Transylvania**: a stone in front of the castle, and the teleport spell given after the final boss, take
  you back to the shore of Solitude. Neither needs the tome.
- **Send the castle back if you like**: once the final boss is dead, the lever of the entrance hall moves it to the shore
  of Solitude, without its outside enemies. Pull it again to bring it back. With SkyUI, an option (MCM) turns this off.
- No SKSE needed. ESL-flagged plugin, a few small scripts, no asset or script of the original mod.
- Works with or without [Dracula's Castle Fix](https://www.nexusmods.com/skyrimspecialedition/mods/204680), in any order.

![Illustration: the shore of Solitude, with Dracula's Castle alone and with this add-on.](docs/images/solitude.jpg)
*Illustration: the shore of Solitude, with Dracula's Castle alone and with this add-on.*

![Illustration: the six bridges up to the Count, and who stands there.](docs/images/bridges.jpg)
*Illustration: the six bridges up to the Count, and who stands there.*

## Getting there

![A vampire with two death hounds opposite the Solitude docks.](docs/images/patrol.jpg)
*One of the two patrols added in 1.3.0. The vampire carries the tome.*

There are two ways to get *Spell Tome: Passage to Transylvania*.

- **On the shore opposite the Solitude docks**, loot either patrol's vampire. Each carries one copy.
- **At any forge**, combine 1 Daedra Heart, 1 Ebony Ingot and 2 Burned Books. No perk needed. The recipe appears
  when you have a Burned Book and neither the tome nor its power.

![Illustration: the tome and what it is made of.](docs/images/tome.jpg)
*Illustration: the tome and what it is made of.*

As soon as you get the tome, *A Horrible Night to Have a Curse* asks you to travel to Transylvania and meet
Leo Belmont. Read the tome, use the power and speak to Leo at the gates. Accepting or declining his request
completes this objective. If you have already answered Leo, getting the book leaves your progress alone.

The power is refused in combat.

![Travel to Transylvania and meet Leo Belmont at the castle gates.](docs/images/journal.jpg)
*The new objective in a reconstruction of the SkyUI journal. SkyUI is optional.*

## Getting back

![Illustration: the return stone, left of the bridge.](docs/images/stone.jpg)
*Illustration: the return stone, left of the bridge.*

| From the castle | Takes you to |
|---|---|
| The stone left of the bridge, in front of the door: *Return to the Shore of Solitude* | the shore of Solitude |
| *Teleport: Castle Dracula*, the spell the original mod gives after the final boss | the shore of Solitude |
| *Passage to Transylvania*, the power of the tome | where you used it, or the shore of Solitude |

The original spell only led to the castle: used in Transylvania, it left you there. Anywhere else, it still takes you to the
castle.

![Illustration: Leo Belmont waits by the front door.](docs/images/leo.jpg)
*Illustration: Leo Belmont waits by the front door.*

## Moving the castle

Once the Count is dead, pull the lever of the entrance hall: the castle leaves for the shore of Solitude, and every tower
door follows. The tome and the spell lead to it there. Another pull brings it back to Transylvania.

*Castle lever*, in the *Transylvania Start* page of the SkyUI menu (MCM), is on by default. Turn it off if you use a
Solitude overhaul and never want the castle there: the lever then only works to bring it back. SkyUI is optional: without
it, enter `set DCT_LeverEnabled to 0` in the console.

## Installation

1. Install [Dracula's Castle](https://www.nexusmods.com/skyrimspecialedition/mods/53976) v2b.
2. Install the archive as a new mod and enable `DraculasCastleTransylvaniaStart.esp`, after `DraculasCastle.esp`.
3. With a Solitude overhaul, load the overhaul **after both plugins**, see below.

MO2 and Vortex open a small installer with the banner of the mod and a single *Thanks* option, ticked and locked: there is
nothing to choose, just confirm.

Start a new game, or add it to a save in progress. Best before your first visit to the castle, or once the final boss is
dead: in between, the enemies of the bridges are back.

**Updating from 1.2.0** — Replace the previous version and keep the same load order. When you load your save,
the quest checks for the tome or the learned power. If you have already answered Leo, your progress stays intact.

### Recommended: Dracula's Castle Fix

[Dracula's Castle Fix](https://www.nexusmods.com/skyrimspecialedition/mods/204680) is optional, and works with this mod in any order. The original mod has bugs that have nothing
to do with where the castle stands, and that this add-on leaves alone:

- enemies that come back in a finished castle, and those of Transylvania that never leave;
- familiars and guards that cannot be dismissed or told to wait;
- castle music heard in every dungeon.

You would meet them without this add-on too. The Fix takes care of them.

## Solitude overhauls

This plugin takes every object of the castle away from Solitude. It cannot take back what `DraculasCastle.esp` changes in
the ground itself: about 25 vanilla navmeshes and 6 landscape records on the shore. Loaded after both plugins, an
overhaul brings its own ground and its own navmeshes. An overhaul flagged as a master (ESM) always loads earlier, so it
may need its own patch.

## Limitations

- The newly connected tower doors have no link on the navmeshes: an actor does not find its way through them alone.
  The same goes for the tower doors once the castle is back at Solitude.
- Made for Dracula's Castle **v2b** only. The build fails if the data differs.

Each change, its reason and its in-game check are in [docs/DESIGN.md](docs/DESIGN.md).

## Images

The illustrations combine Blender renders of Skyrim and Dracula's Castle with a reconstruction of the quest journal.
See the [sources and credits](docs/images/CREDITS.md).

## Building from source

The plugin is generated, never edited by hand: a C# console app reads `DraculasCastle.esp`, writes the plugin, verifies
it, and only then publishes it to `dist/`. Requirements: Windows, the .NET 10 SDK, a Mod Organizer 2 instance with
Dracula's Castle, and the Creation Kit's Papyrus compiler with `Data\Scripts.zip`.

```sh
dotnet run --project src/TransylvaniaStart -- env      # detected environment
dotnet run --project src/TransylvaniaStart -- stage    # copy the original plugin and the vanilla sources into work/
dotnet run --project src/TransylvaniaStart -- build    # plugin and compiled scripts into dist/, then verify
dotnet run --project src/TransylvaniaStart -- deploy   # copy into the MO2 mods folder (not enabled)
dotnet run --project src/TransylvaniaStart -- package  # release archive and SHA256SUMS.txt
dotnet test --solution TransylvaniaStart.slnx
```

| Path | Content |
|---|---|
| `src/TransylvaniaStart/` | the generator (C#): changes, geometry, verification, MO2 and game detection, packaging |
| `src/Papyrus/` | sources of the scripts |
| `tests/` | unit tests, on synthetic plugins (no game data needed) |
| `dist/` | the mod folder, as published |
| `docs/` | design notes, images, texts of the Nexus page |
| `tools/visuals/` | generator of the images |
| `tools/video/` | the presentation film |

See the [contributing guide](.github/CONTRIBUTING.md) and the [changelog](.github/CHANGELOG.md).

## Credits and license

- **ayrasci** (and thedarkone1047): [Dracula's Castle](https://www.nexusmods.com/skyrimspecialedition/mods/53976). The
  author's permission: "Feel free to make patches that require this file." This one requires `DraculasCastle.esp` and
  ships none of its files.
- **Bullseye55**: the idea, and the burned books of the recipe.

The generator and the `DCT_*` scripts are free software under the [GNU General Public License v3.0 or later](LICENSE).
The images are not: see their [credits](docs/images/CREDITS.md). Report a security issue privately: see
[SECURITY.md](SECURITY.md).
