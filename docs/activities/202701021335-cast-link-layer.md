# The engine keeps the conversations drawn

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer keeps the list of conversations between characters.

- `WorldCastLinkLayer` keeps the lines and titles and says which to draw or remove.
- The scene draws, places and removes them. Another view can use the same layer.
- No behaviour change is intended. 5 new checks.

Not compiled or seen in a browser when this record was written.
