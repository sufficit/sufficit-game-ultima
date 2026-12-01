# Carried objects and bare patches shared between players

## Investigation

Carried scenery was local to the session: the object returned to its origin on reload, other players never saw
it moved, and the bare patch a plant left existed only for the player who uprooted it. The owner's rule is that
every change to the world is seen by everyone.

Scattered scenery already has deterministic ids (`scenery:<seed>:<index>`), identical on every client, and the
server already journals surface edits, replays them in `/v1/game/map` and emits `world_edited`.

## Changes

- Server command `relocate` (`app/WorldEdits.Relocate.cs`): validates the scattered id, asset name, bounds and a
  6 m reach from the character, and keeps one record per object among the world edits. The bare patch
  (`hollow`: position, radius up to 30 cm) is kept from the first relocation with the time the plant came out.
  At most 2000 relocated objects.
- Journal replay handles `relocate`: the latest record replaces the previous one for the same id.
- `game-carry.js` sends the relocation when an object is put down, with coordinates rounded to millimetres as the
  journal stores them. Relocations from the map and from `world_edited` move the object, give a plant its root
  ball, mark it as loose and draw the bare patch with the server's time, including objects whose scenery loads
  after the map.
- The client engine ignores the new record kind in the surface edit journal, as it does for unknown kinds.

## Validation

- `tests/ServerIntegration -- world`: refusals (id, distance, bare patch size), one record per object with the
  first bare patch kept, two `world_edited` events for the other player, and identical edits after a restart.
- Two browsers against a local server and site (main renderer): player A uprooted and dropped a mushroom;
  player B saw it at the same millimetre position with the root ball and one bare patch; a third session opened
  afterwards loaded the same state from the map.
- RulesSmoke and `node --test tests/*.test.mjs` pass.

## Limitations

- The relocation is shared when the object is put down. While it is carried, other players still see it at its
  previous place, and the bare patch appears for them at the drop.
- Without the game server the object moves only in the local session.
- A closed bare patch stays in its record; clients stop drawing it.
