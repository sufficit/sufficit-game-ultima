# Base garden on the hosted backend

## Investigation

The site already served the base garden's models and the ipês, but the hosted API on Sufficit Run still ran the
release of 1 December, which does not know them or the `garden_replace` operation. The published world kept the
objects that stood in the garden's area.

The deployment mounts the `world-data` claim at `/data` with a custom mount the standard publisher would
reconcile away, as recorded in the [first publication](202611232303-publicacao-do-backend-no-run.md).

## Changes

- The backend was updated on 29 December with `app/` at `fc97f29`, promoted in the cluster as in the
  [previous update](202612012300-relocate-backend-on-run.md).
- Active release: `8fbf23d8f468e034f66ca1693ef31a6ba56980541135c397f4b10bbab216346d`. Previous release:
  `196bbb303bbfa506e34eacffe73f225016add968aad269432b2b403d96d5eabf`.
- `ULTIMA_BASE_GARDEN=replace` was added to the deployment. It cleared the area within 30 m of (0, -12) and planted
  the garden. The owner authorized the removal without a backup.
- Removed inside the area: 22 objects, 17 edits (6 of them objects moved by players) and 2 tiles.
- The deployment strategy was restored to RollingUpdate.

## Validation and delivery

Reported by the operator who made the switch:

- The `world-data` claim is still mounted at `/data` with the same UID, `0027accb-562e-4989-bd17-7d0b45673cb4`.
- The map went from revision 156 to 235. The 11 objects and 25 edits outside the area are identical.

Checked afterwards from outside the cluster, around 22:00 UTC:

- `/health` reports `ok`. The public map is at revision 235, with 47 objects whose uid starts with `base` and 11
  others.
- The [published game](https://sufficit.github.io/sufficit-game-ultima/), build `120ba1e`, joined the garden room and
  drew the garden with WebGPU: stone lanterns, both ponds, lotus, cranes, a deer, fruit trees and fallen ipê flowers.

## Limitations

- Do not use the standard publisher or `reconcile` on this workspace: they undo the `/data` mount.
- `ULTIMA_BASE_GARDEN=replace` remains set. It does not clear this world again, but it acts if the volume is replaced
  or restored to an earlier state.
- Do not return to the previous release without assessing the world: it does not know `garden_replace`.
- The browser check covered a few still views. Frame rate, collisions, swimming koi and falling flowers were not
  measured on the published game.
