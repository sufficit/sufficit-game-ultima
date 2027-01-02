# The engine keeps the task lines drawn

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer keeps the task lines shown over the characters' desks.

- `WorldCastTaskLayer` keeps each line, its task, its shown age and its desk.
- It decides when a line is drawn again, and whether it stays over the desk or follows the body.
- The scene draws, places and removes them. Another view can use the same layer.
- A new name or portrait no longer redraws the task line, which shows neither. 7 new checks.

Not compiled or seen in a browser when this record was written.
