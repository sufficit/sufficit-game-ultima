# Hands on the carried object and grass regrowth

## Investigation

A carried mushroom looked held by the air. Measured on the drawn body in the settled carry pose, each hand
was 26 cm from the body axis while the stem at hand height is 5.8 cm in radius: about 20 cm of empty space
per side. The arms only pitched forward; nothing brought the hands in to the object's width, and the object
was placed ahead of the wrists instead of between the palms.

The bare disc left where a plant was uprooted never changed.

## Changes

- `WorldCarry.GripRadius` picks the radius the hands close on: the model's horizontal reach at hand height,
  capped at 10 cm for a plant (its stems are gathered into the hands) and at the narrow half extent and 24 cm
  for a loose object. The renderer measures the reach once per model from its vertices.
- `WorldCarry.GripClosure` solves the shoulder yaw that puts a palm at that radius plus the palm depth. The
  palm centre and shoulder are read from the drawn body (`rig.skinHands`), with the rig's forearm line as fallback.
- The carry pose gained two values: closure blend (complete when the object leaves the ground) and the palm
  distance from the body axis. Fingers curl further around a thin stem.
- The object sits between the palms. Only an object deeper than 22 cm is pushed forward to clear the chest.
- A second lift of the same object no longer reuses the previous settled pose.
- `WorldAssetPhysics.BarePatchRadius`: turf takes bare soil back from the edge after a 7 day lag at 2.5 cm a
  week of world time, which is real time. The hollow shrinks and is removed when closed.

## Validation

- RulesSmoke: all checks pass, including grip radius, closure, closed hands at attachment and regrowth.
- `node --test tests/*.test.mjs`: 33 pass.
- Local build, main renderer, measured on the drawn body: palm centres 2.2 cm from the surface of a mushroom
  stem (was about 20 cm), a bush and a log. Bare patch of a mushroom: 8.6 cm, 3.6 cm after 21 days, closed
  after 31; of a bush: 15 cm, closed after 49 days.
- E2E `poses` (main) and `outfit-preview` (worker) pass.

## Limitations

- Uprooted plants and their hollows are local to the session: a reload puts the plant back and removes the
  hollow, so regrowth over weeks is only visible when the world clock is moved. Keeping it across sessions
  needs the uprooted state in the world journal.
- A bush is gripped inside its foliage, about 10 cm behind its stem axis, because it is pushed out to clear the chest.
- Long logs are still held with the hands inside the trunk rather than under it.
