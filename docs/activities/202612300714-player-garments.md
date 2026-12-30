# The engine chooses what the player wears

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer decides the player's garments.

- `WorldPlayerGarments` reads the variant, decides on the hood and the scarf, and picks the nearest complexion.
- The scene still loads the files and dresses the avatar.
- `WorldPlayerGarmentsChecks` adds 6 checks. No behaviour change is intended.

Not compiled when this record was written.
