# Design notes

What the plugin changes, why, and how the generator proves it. FormIDs are object IDs: `4FE88B` is `xx4FE88B` of
`DraculasCastle.esp`. The add-on assigns fixed IDs in the ranges `0x800–0x835` and `0x900–0x926`.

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
| `encounters` | 19 outside enemies and 3 triggers are copied to the same place of the Transylvania castle. The originals follow the marker. Each enemy leaves by itself if it shows up when it should be gone, see [Enemies](#enemies-of-the-outside). |
| `solitude-cleanup` | 25 other references near Solitude (collision, spiders, effects, rock, chain, stairs, guards) follow the marker too. |
| `castle-guards` | The two friendly guards stand at the Transylvania entrance once the Count is dead. |
| `leo` | Leo waits at the front door in Transylvania. A script takes him through the trips he cannot walk. |
| `passage-spell` | The tome, its forge recipe, and the power it teaches. |
| `way-out` | The teleport spell of the original leads out of Transylvania, and a stone in front of the castle does too. See [Ways out](#ways-out). |
| `setup-quest` | Runs once: moves Leo, and brings an existing save to the same state. |
| `passage-quest` | A player inventory event opens the first objective of Leo's original quest. Either answer at the gate completes it. |
| `shore-patrols` | Two vampires patrol the former castle site with two death hounds each. Only their leaders carry the tome. |

### The patrols and Leo's introduction

The two leaders follow separate loops of four linked patrol markers on the dry part of navmesh `258718` in
Tamriel. Each hound follows its own leader and switches to a local sandbox package when she dies. The six new
references use three local actor bases with inherited traits. Only the two vampire bases receive the extra inventory
item `803`. They keep the game's respawn rules. The encounters remain independent of the Count's death.

The forge and both inventories use the same book. A filtered player alias on a separate start-enabled quest
(`807`) handles acquisition before reading. On load it also checks for an existing tome or learned power.
The listener retires once the introduction is displayed or the player has already advanced.

The starting dialogue of `HO20_KatsenbergFollowQuest` checks for stage 1 exactly. That stage now has a journal
entry and objective 1 pointing at Leo through a dedicated alias, leaving the follower alias untouched. His waiting
package covers stages 0 and 1. Stage fragments at 5 (decline) and 10 (accept) complete the introduction while
the original dialogue handles the inn and recruitment. The journal entries at 5 and 50 reflect the new location.

### Doors

The outside doors of both copies share the same rotations and relative positions, which pairs them (`DoorTable`).
Arrival points are computed from the door, then checked against the navmesh: all of them are on walkable ground. The
formula reproduces, within about 80 units, the arrival points of the pairs the author had wired.

### Passage to Transylvania

A lesser power, without cost, refused in combat. Outside the castle, it drops a marker at the player's feet and travels
to the front door in Transylvania. From the castle, inside or outside, it travels back to that marker, or to the shore of
Solitude if the player never came through the passage. The script (`DCT_Travel`, shared by every way in and out) calls `FastTravel`, which moves followers with the player, then
`MoveTo` if the player is still in the same place.

The recipe is listed at any forge while the player holds a burned book, until they hold the tome or know the power:
1 Daedra Heart, 1 Ebony Ingot, 2 Burned Books. No perk is needed.

### Ways out

A player who comes with the spell of the original, or who finished the castle before adding this plugin, has no tome.

- **The spell given after the Count's death** (`HO20_TeleportSpellEffect` [1DE944]) only led to the front door, even when
  used there. Its effect now runs `DCT_TeleportEffectScript`: from Transylvania or from inside the castle, to the shore of
  Solitude; from anywhere else, to the castle as before. The script of the original is neither edited nor shipped.
- **The stone** stands on the raised edge of the arrival platform, left of the bridge: in sight on arrival, off the
  navmesh so that no actor walks into it. It works at any time, in combat too.
- **The shore marker** is on the ground, 128 units above the sea. The arrival point of the castle's own map marker would not
  do: it stands on a platform that leaves with the castle, 270 units higher.

None of them depends on the one-shot setup quest, so they work whenever the plugin is added.

### Enemies of the outside

The enable parent of an enemy is not enough: when its cell resets, the game can turn it back on although its parent says
otherwise. The 19 copies and the 19 originals carry `DCT_CastleEnemy`. Whenever one is loaded, it checks whether it
should be gone: the Count dead for a copy, the castle in Transylvania for an original. If so, it leaves for a closed cell.

### What is left alone

- **Landscape and navmeshes.** The plugin contains no `LAND`, `NAVM` or `NAVI` record, see [Limits](#limits).
- **Scripts of the original.** No `HO20_*` script is edited or shipped, so the plugin does not compete with
  [Dracula's Castle Fix](https://github.com/LINDECKER-Charles/Skyrim-Dracula-Castle-fix). The two plugins share the cells
  that carry the references, and the 19 outside enemies of Solitude: whichever loads last, those stay away.
- **The bugs of the original that have nothing to do with where the castle stands**: enemies back in the finished castle,
  Transylvania's own enemies, familiars, guards, music. Dracula's Castle Fix takes care of them.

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
- a shore marker outside Tamriel or under the sea, a return stone on the way of the actors or far from the arrival;
- a misplaced patrol, a broken link between a hound, its leader or a patrol stop, or an incorrect tome count;
- a patrol without topic data (`PDTO`) or a quest alias without flags (`FNAM`). The Creation Kit always writes both,
  even empty, and Mutagen omits them when unset. xEdit accepts both shapes, but the game does not: the patrol stops
  of 1.3.0 kept it on the loading screen before the main menu (`EngineShape`);
- anything of the castle still active near Solitude, before or after the Count's death (exceptions are listed with
  their reason in `SolitudeLeftovers.Kept`);
- an override that changes a field its change does not declare, or changes nothing (ITM);
- a missing or outdated compiled script, a wrong master, a FormID outside `0x800`-`0xFFF`.

## In-game checks

On a new game, or with `coc` from the main menu. `xx` is the index of `DraculasCastle.esp`.

1. **Solitude.** Walk along the shore opposite the docks. Look for two distinct groups of one vampire and two
   death hounds. Watch a full circuit, kill one vampire, check that her hounds stay local after combat, then loot
   one tome from her and none from the hounds. Check objective 1 before reading. Take the other copy and reload
   to check that the objective appears only once.
2. **Tome.** `player.additem 0e3cb7 2`, `player.additem 03ad5b 1`, `player.additem 05ad9d 1`, then use a forge: the
   tome is under its own name. Use a separate save without the tome or power. Check objective 1 before reading.
   Read the tome, then equip the power.
3. **Passage.** Use the power outdoors: arrival in front of the castle. Use it again: back to the departure point. Try
   once from an interior, and once with a follower.
4. **Leo.** On first arrival, he waits by the front door. Accept, then cross the first bridge: he follows. On another
   save, refuse: he leaves for the Winking Skeever. Both replies must complete objective 1. Taking another tome
   after either reply must leave the quest alone. Also try upgrading with an unread tome or the power already learned.
5. **Climb.** Go through the six bridges up to the Count: every door opens on the next tower, and the enemies stand on
   the bridges.
6. **After the Count's death.** The statue named *Stairs* on the terrace leads down to the hall, the enemies are gone, and the two
   guards stand at the entrance.
7. **Stone.** On arrival in Transylvania, the stone is left of the bridge, in a blue light. Its prompt reads *Return to the
   Shore of Solitude*: activate it, arrival on dry land across from the docks.
8. **Original spell.** `player.addspell xx1DE945`. In Skyrim, it leads to the front door; there, and inside the castle, to
   the shore. Try it on a save where the Count is dead before the plugin is added.
9. **Enemies.** With the Count dead, spend 31 days elsewhere, then go through the bridges again: nobody attacks.
