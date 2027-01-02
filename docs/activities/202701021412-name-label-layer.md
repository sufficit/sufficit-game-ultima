# The engine keeps the name labels drawn

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer keeps the names shown above other players and characters.

- `WorldNameLabelLayer` keeps what the view drew for each body and says where it stands and how it turns each frame.
- Labels belong to the player's serial, not to the drawn body, so a body replaced by another needs no extra step.
- The scene draws, places and removes them. Another view can use the same layer.
- No behaviour change is intended. 6 new checks.

Not compiled or seen in a browser when this record was written.
