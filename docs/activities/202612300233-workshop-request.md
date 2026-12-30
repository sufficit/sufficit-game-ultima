# The engine reads the request to scatter a workshop model

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer interprets this request.

- `WorldWorkshopScatter.Plant` takes the request, finds the model and its options, and refuses unknown models.
- The scene only draws the planted copies.
- `WorldWorkshopScatterChecks` gains three checks. No behaviour change is intended.

Not compiled when this record was written.
