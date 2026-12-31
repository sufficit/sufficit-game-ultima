# The engine builds the triangles of a dig's deposits

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer shapes the water and the deposits a dig exposes.

- `WorldDepositShape.Triangles` gives the points and normals of one kind, in engine axes.
- The scene mirrors them into its own axes and gives them a material. The picture should not change.
- 3 checks: the water sheet, the closed lump, and a kind that is absent.

Not compiled when this record was written.
