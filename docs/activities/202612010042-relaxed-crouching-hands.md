# Relaxed crouching hands

## Investigation

The dressed avatar used the sneaking clips for its arms and torso. Retargeting
kept the clip's forearms in front of the body after reducing its torso flexion.
The [hands-down squat reference](https://posesketch.com/app/?figure=male&pose=cmu-88_08-106&v=1)
gave a silhouette with hands down alongside the legs.

## Changes

- Give the authored arm layer a separate blend weight from the torso,
  pelvis and legs. The crouch keeps the torso motion and the existing
  leg contact solve. The calibrated rig lowers the arms and supplies
  alternating swing from the gait.
- Preserve the authored arm layer for gardening, dance, gestures and
  getting up. A gesture fading into crouch still blends its own arm
  target without pulling in the old sneaking hand pose.
- The default crouch points the fingers toward the ground, just outside
  the shins. The feet remain the contact points.

## Validation and delivery

- Release build, terrain worker build, RulesSmoke, repository tools,
  33 JavaScript tests and the world collision test build passed.
- The dressed avatar passed the poses scenario in WebGL 2 on the
  main thread and worker. It tested idle and moving crouch, rising,
  gestures, dance, lying down, getting up and digging.
- The middle-finger joints remained 10.6–11.0 cm above the ankle
  joints while crouched. The walking test confirmed that the hands
  stayed apart and alternated from ahead to behind. The rendered
  pose was inspected from the front and side.
- The input scenario passed for keyboard, touch and gamepad.
- The public game served build `c7b70b42eabcd69bfce3314c4067f73de283ce44`
  after [the Pages release](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46569322683).
  The full poses scenario passed on the public URL with both renderer paths.
