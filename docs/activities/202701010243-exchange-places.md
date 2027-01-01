# The engine says where the line and title of a conversation are

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer works out the line between two characters that talk.

- `WorldCastExchange.Line` gives where the line starts, its direction and its length, or nothing when both stand on the same place.
- `WorldCastExchange.TitlePlace` gives where the title stands, above the middle of the two.
- The numbers are the same as before, so nothing should look different.
- 3 new checks.

Not compiled or seen in a browser when this record was written.
