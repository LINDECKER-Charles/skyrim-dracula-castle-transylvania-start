# Design notes

What the plugin changes, why, and how the generator proves it. FormIDs are object IDs: `4FE88B` is `xx4FE88B` of
`DraculasCastle.esp`, `0x800` to `0x835` are records of `DraculasCastleTransylvaniaStart.esp`.

## The original mechanism

Dracula's Castle v2b builds its exterior twice: once off the Solitude docks, in Tamriel, and once in the worldspace
`aaaHO20TransylvaniaWorld`. The marker `HO20_CastleTransportMarker01` (`4FE88B`) is the enable parent of the Solitude
copy and of the interior doors that lead to it. After the Count's death, a lever in the castle disables that marker and
enables the Transylvania doors.

The Transylvania copy was only meant to be visited once the story is over. Starting there needs more than flipping the
marker:

- 12 of its 15 outside doors lead nowhere, and a 13th is a shortcut from the entrance hall to the Count's terrace;
- the enemies of the bridges, and the triggers of their encounters, exist at Solitude only;
- Leo waits for the player at Solitude;
- some references near Solitude do not depend on the marker, and stay behind;
- no spell or road leads to Transylvania before the Count's death.

## Changes

Each one is a class of `src/TransylvaniaStart/Changes/`, applied in this order by `ChangeCatalog`.

| Id | What it does |
|---|---|
| `initial-state` | The marker `4FE88B` and the Solitude interior doors start disabled, the Transylvania ones enabled. The lever that moves the castle is off: it would bring it back over Solitude. |
| `tower-doors` | 13 outside doors get their destination, both ways, so the climb goes through the same towers in the same order as at Solitude. |
| `terrace-shortcut` | A small statue named *Stairs*, by the tower door of the Count's terrace, leads down to the hall through a hidden trapdoor. It appears when the Count dies, and replaces the shortcut of the original. |
| `encounters` | 19 outside enemies and 3 triggers are copied to the same place of the Transylvania castle. The originals follow the marker. |
| `solitude-cleanup` | 25 other references near Solitude (collision, spiders, effects, rock, chain, stairs, guards) follow the marker too. |
| `castle-guards` | The two friendly guards stand at the Transylvania entrance once the Count is dead. |
| `leo` | Leo waits at the front door in Transylvania. A script takes him through the trips he cannot walk. |
| `passage-spell` | The tome, its forge recipe, and the power it teaches. |
| `setup-quest` | Runs once: moves Leo, and brings an existing save to the same state. |

### Doors

The outside doors of both copies share the same rotations and relative positions, which pairs them (`DoorTable`).
Arrival points are computed from the door, then checked against the navmesh: all of them are on walkable ground. The
formula reproduces, within about 80 units, the arrival points of the pairs the author had wired.

### Passage to Transylvania

A lesser power, without cost, refused in combat. Outside the castle, it drops a marker at the player's feet and travels
to the front door in Transylvania. From the castle, inside or outside, it travels back to that marker, or to Solitude
if the player never came through the passage. The script calls `FastTravel`, which moves followers with the player, then
`MoveTo` if the player is still in the same place.

The recipe is listed at any forge while the player holds a burned book, until they hold the tome or know the power:
1 Daedra Heart, 1 Ebony Ingot, 2 Burned Books. No perk is needed.

The teleport spell that the original mod gives after the Count's death is untouched.

### What is left alone

- **Landscape and navmeshes.** The plugin contains no `LAND`, `NAVM` or `NAVI` record, see [Limits](#limits).
- **Scripts of the original.** No `HO20_*` script is edited or shipped, so the plugin does not compete with
  [Dracula's Castle Fix](https://github.com/LINDECKER-Charles/Skyrim-Dracula-Castle-fix): apart from the cells that carry
  the references, the two plugins share no record.
- **Quest texts.** The journal entries of stages 5 and 50 and one objective of Leo's quest still mention the marsh near
  Solitude.

## Limits

- `DraculasCastle.esp` itself edits the ground near Solitude: about 25 vanilla navmeshes, one of them deleted, and 6
  landscape records. Compared with the game's files, 103 vertices of the terrain differ, by 136 units at most. A
  plugin loaded after it can only restore them by shipping its own version, which would then override the Solitude
  overhaul it is meant to help. **Load the Solitude overhaul after both plugins**: its landscape and its navmeshes
  win. An overhaul flagged as a master (ESM) always loads earlier, and cannot win this way.
- The newly wired doors have no door triangle on their navmesh: an actor does not find its way through them alone.
- The painting that sends the player to a random place can still pick the spot above the Solitude site, as the original
  does once its castle has moved.

## Verification

`verify` rebuilds the state of the world from the load order (`WorldState`) and fails on any of these:

- a visible door of the castle without destination, or whose destination does not lead back;
- an arrival point or an actor that is not on a walkable triangle of its navmesh;
- anything of the castle still active near Solitude, before or after the Count's death (exceptions are listed with
  their reason in `SolitudeLeftovers.Kept`);
- an override that changes a field its change does not declare, or changes nothing (ITM);
- a missing or outdated compiled script, a wrong master, a FormID outside `0x800`-`0xFFF`.

## In-game checks

On a new game, or with `coc` from the main menu. `xx` is the index of `DraculasCastle.esp`.

1. **Solitude.** Walk along the shore opposite the docks: no castle, no invisible wall, no enemy of the castle.
2. **Tome.** `player.additem 0e3cb7 2`, `player.additem 03ad5b 1`, `player.additem 05ad9d 1`, then use a forge: the
   tome is under its own name. Read it, equip the power.
3. **Passage.** Use the power outdoors: arrival in front of the castle. Use it again: back to the departure point. Try
   once from an interior, and once with a follower.
4. **Leo.** On first arrival, he waits by the front door. Accept, then cross the first bridge: he follows. On another
   save, refuse: he leaves for the Winking Skeever.
5. **Climb.** Go through the six bridges up to the Count: every door opens on the next tower, and the enemies stand on
   the bridges.
6. **After the Count's death.** The statue named *Stairs* on the terrace leads down to the hall, the enemies are gone, and the two
   guards stand at the entrance.
