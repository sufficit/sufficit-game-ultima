# Handoff: avatar, carried objects, touch wheel and scene cast

One working session, 30 November to 2 December 2026. This record lists what was delivered, where each
record is, what is live, and what is open. It adds no change of its own.

## Delivered, with records

| Area | Result | Record |
| --- | --- | --- |
| Movement | Hip vault, heel-off, hip lead, first step, run and jump arms, run flight, fists | [review](202611302200-player-motion-and-clothing-review.md) and the fixes listed in the [index](../README.md) |
| Garments | Scarf and hem, toes under boots, trousers and hem fitted to the body | [scarf and hem](202612010530-scarf-and-hem.md), [toes](202612010800-toes-through-boots.md), [fit](202612010930-garment-fit.md) |
| Carrying | Root ball on uprooted plants; hands closed on the object; bare patch that grass takes back | [root ball](202612011130-root-ball.md), [grip and regrowth](202612011400-carry-grip-and-regrowth.md) |
| Shared world | `relocate` command: a carried object and its bare patch are seen by every player | [shared carried objects](202612011530-shared-carried-objects.md), [backend rollout](202612012300-relocate-backend-on-run.md) |
| Avatar | Closed 32,000-triangle body, skin image, eyes, eyebrows, eyelashes, hair, profile colours, cloth surface, three complexions | [skin and eyes](202612011700-avatar-skin-and-eyes.md), [hair and colours](202612011900-avatar-hair-and-colours.md), [cloth](202612012000-avatar-cloth-surface.md), [complexions](202612012100-avatar-complexions.md) |
| Touch | One **Ações** button with a radial wheel of seven actions | [touch action wheel](202612012200-touch-action-wheel.md) |
| Engine for other games | Scene cast: characters, seats and meetings from outside data, walked around furniture | [scene cast](202612020330-scene-cast.md), [engine plan](../PLAN-ENGINE-FOR-OTHER-GAMES.md) |

## Live

- Client on GitHub Pages includes all of the above (`game-cast.js` and `scene-embed.js` answer 200).
- Backend on Sufficit Run runs release `196bbb30…` with `relocate`; the world was identical before and
  after the switch (revision 99).
- The second game, the operator's office, is a separate private application that frames this engine and
  hands it a cast. Its repository holds its own plan and records.

## Open

1. **Cast characters**: they use the simple avatar of other players and only stand. Next: the skinned avatar
   for them, a posture per state (sitting at the desk), a visible link between two in an exchange, and
   keeping them out of the remote player count.
2. **Avatar**: one hairstyle; male, young skin images only (the profile has no sex or age); rigid face;
   hair is not hidden under a raised hood; the dark complexion reads very dark in forest shade.
3. **Graphics renderer**: none of the avatar, cloth, cast or carry work was checked on the Sufficit.Graphics path.
4. **Carrying**: the relocation is shared when the object is put down, not while it is carried; long logs are
   held with the hands inside the trunk.
5. **Touch wheel**: checked in an emulated phone only; the gamepad has no wheel; Gesto still cycles.
6. **Engine plan**: checkpoints 1 (boundary), 3 (split), 4 (entry points), 5 (distribution) and 7 (API) are pending.
7. **Tests**: the `office` and `garden` browser scenarios were not run locally (one needs an `/environments`
   route the local file server lacks, the other a test API). The contact part of `collision` failed on main
   before this session.

## Working notes for whoever continues

- Work in `.worktrees/<name>`; another session edits this repository at the same time.
- `game-core.js`, `game.js`, `environments.json` and other files above 400 lines cannot grow: their ceiling
  is their size on main. `docs/README.md` and `BrowserExports.Player.cs` are at 400 lines.
- RulesSmoke compiles only `Player*`, `World*` and `Terrain*` engine files; name new engine types accordingly.
- No Python sources in the repository. Asset steps done by hand are documented in
  [assets/characters/README.md](../../assets/characters/README.md).
- A push to main deploys the client (about 15 minutes). Documentation-only commits use `[skip ci]`.
- The backend is not deployed by a push; the [rollout record](202612012300-relocate-backend-on-run.md) has the steps.
