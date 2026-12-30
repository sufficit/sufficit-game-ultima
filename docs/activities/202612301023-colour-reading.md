# The engine reads body and room colours

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene packed the skin and hair colours of the player and read the written colours of a room.

- `WorldColour.Pack` packs a body colour and `WorldColour.Read` reads a `#RRGGBB` colour.
- The scene still builds the materials and the light.
- `WorldColourChecks` gains 2 checks.

No behaviour change is intended. Not compiled when this record was written.
