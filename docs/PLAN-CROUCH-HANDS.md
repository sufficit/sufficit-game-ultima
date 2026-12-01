# Relaxed crouching hands

1. Verified — Identify the active crouch arm layers and the rig coordinate system.
2. Verified — Lower and separate the hands with a relaxed reach and a small walking swing.
3. Verified — Verify idle crouching, movement and return to standing on the avatar.
4. In progress — Publish and verify the game build.

Acceptance: resting hands point down beside the legs, with a small independent swing when walking. Knees, feet and movement retain their existing crouch behavior.

Next action: verify the Pages release in both render paths.

The visual reference is [Squat crouch, hands down](https://posesketch.com/app/?figure=male&pose=cmu-88_08-106&v=1).
Keep the crouch torso clips and leg contact, with relaxed arms from the
same driver that supplies walking swing. The arm blend is independent of
the torso, pelvis and legs. Gestures, gardening and getting up still
supply their existing arm poses.

The dressed-avatar browser checks passed in both renderer paths. They
measure idle fingertip position relative to the knees and ankles, check
walking arm separation and alternating swing, and exercise standing,
dance, talking, folded arms, lying down, getting up and digging.
