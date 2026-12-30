# The look of drawn faces and the scarf, in the engine

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene decided the colour, glow and roughness of the ink that
draws a simple character's face, and how the scarf's cloth takes the shirt's colour.

- `WorldFaceShape` holds the ink and `WorldPlayerGarments` the scarf. Same values.
- `GraphicsGameScene` and `GraphicsPlayerScarf` only draw them.
- `WorldFaceShapeChecks` and `WorldPlayerGarmentsChecks` add 1 check each.

No behaviour change is intended. Not compiled when this record was written.
