# The engine keeps the collection mark

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer keeps what the pointer marks for collection.

- `WorldCollectMarkLayer` keeps the drawn mark, the name of its object or the place of its ring, and removes the former one.
- The scene only finds what is under the pointer and draws the mark.
- What the player sees is meant to stay the same.
- 4 new checks.

Not compiled or seen in a browser when this record was written.
