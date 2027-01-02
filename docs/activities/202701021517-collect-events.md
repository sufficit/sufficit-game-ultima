# The engine keeps what the player is collecting

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer keeps the target of a collection.

- `PlayerSession.Collect` takes what the ray met, keeps its target and tells the page a refusal.
- `PlayerSession.AdvanceAction` tells the page the markers the action crossed, with that target.
- The scene only casts the ray. What the page receives is meant to stay the same.
- 5 new checks.

Not compiled or seen in a browser when this record was written.
