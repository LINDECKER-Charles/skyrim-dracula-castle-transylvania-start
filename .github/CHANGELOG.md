# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog 1.1.0](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.4.0] - 2026-12-30

### Added

- Once the final boss is dead, the lever of the entrance hall sends the castle to the shore of Solitude. Pull it again
  to bring the castle back to Transylvania. Every tower door follows, the two friendly guards too, and the outside
  enemies stay away.
- *Castle lever*, in the SkyUI menu (MCM, optional) or with the global `DCT_LeverEnabled`, on by default. Off, the
  castle cannot leave Transylvania. If it is at Solitude, the lever still brings it back.

### Changed

- *Passage to Transylvania* and *Teleport: Castle Dracula* lead to the castle wherever it stands.

## [1.3.1] - 2026-12-29

### Fixed

- The game no longer stays on the loading screen before the main menu with 1.3.0. The patrol stops of the two shore
  patrols lacked the empty topic data that the game expects, which the Creation Kit always writes.
- The quest that watches for the tome now has the alias flags that the Creation Kit writes for every alias.

## [1.3.0] - 2026-12-28

### Added

- Two vampires patrol the former castle site opposite the Solitude docks. Each travels with two death hounds and
  carries one copy of *Spell Tome: Passage to Transylvania*.
- Crafting or picking up the tome opens *A Horrible Night to Have a Curse* with a new objective to travel to
  Transylvania and meet Leo Belmont. Both replies to Leo complete the introduction.

### Changed

- Leo waits by the gate until you answer him. His journal entries now refer to the castle in Transylvania.
- On existing saves, the new introduction checks for an unread tome or a learned power when you load.
  If you have already answered Leo, your quest progress stays intact.

## [1.2.0] - 2026-12-27

### Added

- A stone in front of the castle, left of the bridge, takes you back to the shore of Solitude. It needs neither the
  tome nor any spell.

### Changed

- *Teleport: Castle Dracula*, the spell the original mod gives after the final boss, takes you to the shore of
  Solitude when you use it in Transylvania or inside the castle. It only led to the castle, and left you there.
  Anywhere else, it works as before.
- *Passage to Transylvania* takes you to the shore of Solitude, instead of the city, when you did not come with it.

### Fixed

- The outside enemies no longer come back after the final boss, or on the empty shore of Solitude, when the game
  resets their cell.
- The plugin can be added to a save where the final boss is already dead.

## [1.1.1] - 2026-12-25

### Fixed

- The installer names HexAnti as the author of the mod. The installed files are unchanged.

## [1.1.0] - 2026-12-25

### Added

- An installer for MO2 and Vortex: the banner of the mod and a single "Thanks" option, ticked and locked. The installed
  files are unchanged.

## [1.0.0] - 2026-12-24

### Added

- Dracula's Castle stands in Transylvania from the start. Its building, enemies, triggers and invisible walls are gone
  from Solitude.
- *Spell Tome: Passage to Transylvania*, made at any forge without perk (1 Daedra Heart, 1 Ebony Ingot, 2 Burned Books):
  a lesser power that travels to the castle, and back to where you left.
- The outside doors of the Transylvania castle lead to the same towers as at Solitude, both ways: 12 of the 15 led
  nowhere.
- The enemies of the bridges, their triggers, the two friendly guards and Leo Belmont are in Transylvania.
- A small statue named *Stairs* on the Count's terrace leads down to the hall once he is dead.

[1.4.0]: https://github.com/LINDECKER-Charles/skyrim-dracula-castle-transylvania-start/releases/tag/v1.4.0
[1.3.1]: https://github.com/LINDECKER-Charles/skyrim-dracula-castle-transylvania-start/releases/tag/v1.3.1
[1.3.0]: https://github.com/LINDECKER-Charles/skyrim-dracula-castle-transylvania-start/releases/tag/v1.3.0
[1.2.0]: https://github.com/LINDECKER-Charles/skyrim-dracula-castle-transylvania-start/releases/tag/v1.2.0
[1.1.1]: https://github.com/LINDECKER-Charles/skyrim-dracula-castle-transylvania-start/releases/tag/v1.1.1
[1.1.0]: https://github.com/LINDECKER-Charles/skyrim-dracula-castle-transylvania-start/releases/tag/v1.1.0
[1.0.0]: https://github.com/LINDECKER-Charles/skyrim-dracula-castle-transylvania-start/releases/tag/v1.0.0
