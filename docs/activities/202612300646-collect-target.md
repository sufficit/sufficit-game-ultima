# The engine writes the target of a collection

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer writes these messages.

- `WorldCollectTarget` writes the soil, object or water being collected, and the action markers that carry it.
- The scene still finds what is under the pointer and queues the messages.
- `WorldCollectTargetChecks` adds 6 checks. No behaviour change is intended.

Not compiled when this record was written.
