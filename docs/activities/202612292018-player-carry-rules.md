# Lifting, dropping and palm goals in the engine

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the decisions left the Graphics scene, so another view can share them.

- `PlayerSession.BeginLift` turns an object's measures into grip, span and effort.
- `PlayerSession.PutDown` finds the site in front of the player, asks the view for the solids there and frees the hands.
- `PlayerCarry.CloseHands` and `Hold` take measured shoulders and palms in engine space.
- `PlayerDrag.PalmGoal` chooses where each palm wants to rest; `Settle` rounds a released load to whole millimetres.

The scene still selects the object in reach, measures the drawn body and shows the result. Behaviour is meant to be
unchanged. `PlayerCarryChecks` and `PlayerSessionChecks` cover the new rules without a renderer.
