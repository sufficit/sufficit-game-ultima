# Lantern shapes without the 3D scene

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the engine builds what a garden lantern blocks from its post height.

- `WorldLanternShape` holds the lantern's measurements. The 3D scene draws with them and no longer supplies the shape.
- No behaviour change is intended.
- `WorldLanternShapeChecks` compares the shape with the drawn lantern for the shortest, default and tallest posts:
  the player's collision circles and camera rays.

Still in the scene: choosing when to load models, and the shapes of models generated in C#. Not compiled when this
record was written.
