# Single-leg balance at a table edge

## Investigation

The office avatar could stand with one boot beyond the table. Elevated landing used the torso collision radius and the balance solver treated both nominal sole positions as planted.

## Changes

C# samples the centre, heel and toe of each shoe against authored landing boxes at the current feet height. On a single standing contact it eases the pelvis toward the bearing foot, flexes the opposite knee and removes the free foot from the support polygon. Losing both contacts releases the elevated posture. The existing balance diagnostic also exposes the airborne state for the walking-off replay.

## Validation and delivery

RulesSmoke covers both lateral edges, two feet on the top and both shoes beyond the edge. JavaScript unit tests, the Release client publish and terrain WebAssembly build passed. A local WebGL2 replay jumped onto the 0.416 m office coffee table and sampled the deformed vertices of each boot on both edges in main-thread and worker mode. The bearing sole measured 0.416 m and the free sole 0.529–0.530 m. Jumping again and walking off to floor height passed in both modes. The local browser replay used an isolated untrimmed client publish after a mixed incremental interpreter build failed during startup.

See the [rendered table regression](../../tests/WorldCollisionE2E/OfficeTableJump.cs) and [physics checks](../../tests/RulesSmoke/SceneCollisionChecks.cs).

## Walking off the edge

A rendered replay exposed an ankle moving 0.46 m in actor space in a single frame as the player changed input during descent. The walking cycle was still using world-space stance contacts in the air. C# now carries each ankle's departing position, lift and rotation into the passive fall. The free knee extends progressively, and ground contacts take over during the first 0.18 seconds after touchdown. The dressed rig continues following these ankle targets throughout the descent.

The regression measures the skinned knee and ankle nodes during the office walk-off. In the final local WebGL2 replay, the largest frame-to-frame displacement was 0.085 m on the main thread and 0.097 m in the worker, across 43 sampled frames each. The mirrored single-leg stance, second jump, horizontal momentum and return to floor height passed in both modes.

## Ground contact after the fall

The descent replay originally stopped measuring joint discontinuities 7 cm above the floor. Tracking a vertex on the boot outsole in world space showed a 12.7 cm horizontal slip on touchdown in the previous main-thread build. The standing and walking contact solver still remembered the gait from the air, while the displayed ankles followed separate fall targets.

The passive fall now records its displayed sole targets in the gait contact history. On impact, C# uses the lower sole as support, seeds standing placement from both impact points, and starts the next swing with the other foot. A moving-body regression verifies both possible supporting feet stay anchored during the first 100 ms of resumed gait. The browser test tracks both deformed boot soles through the first 180 ms of touchdown while vertices are in contact. Peak horizontal drift measured 1.8 cm on the main thread and 2.6 cm in the worker on the office walk-off with a lateral input during descent. RulesSmoke, JavaScript tests, the Release client and terrain WebAssembly builds passed.

## Jumping onto the table

On the incoming jump, the previous main-thread replay measured 0.657 m of world-space travel by a skinned joint in one rendered frame near the tabletop. The knees were extending relative to the room floor, and a powered jump switched back to ground gait without passing its in-flight soles to the contact solver.

Powered flight now uses continuous ankle targets and the same dressed-leg solver into contact. During descent the knees open according to the clearance above the landing surface. For the first 0.20 s after impact, the gait approaches its next footholds from the actual world-space boot positions, including when the player changes direction.

The office regression tracks the pelvis, both knees and both feet from the final approach through settling. Maximum joint travel between rendered frames measured 0.100 m in 58 samples on the main thread and 0.074 m in 59 samples in the worker. Both runs also passed the mirrored edge stance, second jump and subsequent return to the floor. The physics suite checks that the knees extend before contact with the elevated surface.

## Standing jump stance

On the flat office floor the original stationary jump kept the rendered ankle spacing at 0.182 m throughout flight, even as the knees flexed. C# now widens the stance in proportion to the character's hip spacing near the apex and gathers the feet during descent. The widening fades with approach speed. Height is measured from takeoff support on ascent and from the receiving surface on descent. The ground gait inherits the final sole contacts.

The browser regression measures both skinned ankles on every rendered frame from a stationary takeoff through impact. It checks intermediate widths during descent, a near-neutral stance before contact and the return to resting width under load.

## Orbit camera during the moving jump

The office replay measured a 0.271 m camera displacement in one frame while approaching the wall behind the orbit eye. The collision ray first hit the wall when the desired eye reached it and applied the full clearance at once. At touchdown, the vertical lag limit also introduced a 0.170 m camera step.

The mesh and ground probe now includes the clearance beyond the desired eye. As the eye approaches the wall, the orbit shortens continuously. The C# height follower eases the full rise to the tabletop and keeps its descent lag limit. The replay checks the active camera's world position from takeoff through settling, alongside the existing boot and skeleton measurements.
In the corrected replay the largest eye displacement was 0.032 m on both the main thread and the worker.

## Straight running jump in the garden

A Shift+W and Space replay measured the dressed ankles near the apex. Initially the mean separation along the direction of travel was below 4 mm. Both in-flight ankle targets relaxed toward the same neutral position while both knees received the same tuck.

For a running approach the pose now carries the leading foot from takeoff into a split stride sized to the leg length. Above the support, the leading knee rises, the trailing foot stays behind, and the opposite arm comes forward. The stride fades on descent before ground gait resumes. In the corrected replay the average forward separation near the apex was 0.369 m on the main thread and 0.379 m in the worker, with about 0.07 m of height difference. Both replays verified alternating feet after landing. The office running approach, standing jump and tabletop exit replay passed in both modes.

## Running jump from apex to first ground stride

The previous running stance reached full strength at 0.42 m and held a fixed pair of offsets around the apex. The running jump now advances its leg pose from takeoff velocity, vertical speed and remaining clearance. The pushing heel folds and its knee comes through while the leading shin extends and draws back. The leading ankle descends first. Ground gait receives the two resulting contacts, and the opposing shoulder drive fades into the running arm swing during descent.

Motion references were [London Parkour's side-view strides](https://londonparkour.com/tutorials/strides-side-view/), [Southend Parkour's slow-motion running jump](https://www.youtube.com/watch?v=X4on3IJaD7U) and [Nicolle Shannon Watters' body-mechanics study](https://blogs.ulster.ac.uk/nicolleshannonwatters/2024/01/19/assignment-2-body-mechanics/). The motion is procedural. The garden replay compared the two skinned ankle heights during ascent and late descent. The leading ankle went from about 0.135 m above the other ankle to 0.101 m below it. Both main and worker recovered alternating steps. The office tabletop regression passed in both modes.

## Shoulder and knee continuity on impact

The running replay sampled each rendered upper arm's local quaternion and both ankles' world positions. Over the 120 ms beginning on descent below 0.10 m above the starting root height, peak shoulder speed reached 23.0 rad/s in both modes. Resetting the gait phase to the supporting foot could change the shoulder targets in one update.

C# now carries the displayed shoulder pitches through contact and gradually releases them to the new stride over 0.24 s at running pace. The running knee-compression curve peaks at 0.105 s with a continuous slope through maximum flexion. The final garden replay measured peak shoulder speeds of 14.4 rad/s (main) and 14.0 rad/s (worker). The leading foot still descended below the recovering heel before landing and both feet resumed alternating support. Peak ankle speeds varied with stride phase; these runs establish a reduction in shoulder speed only.

## Frontal sprint in the garden

A front-facing capture of a straight sprint showed both shoes pointing within about two degrees of the travel direction on average. The revised foot targets angle outward, trace a small lateral arc during recovery and retain their heading while planted. Heel lift carries through toe-off. The pelvis shifts earlier over the supporting leg and the chest follows with a slight delay. Measured lateral pelvis travel fell from about 3.5 cm to 2.1 cm across the sampled strides.

The Chromium running-jump replay checks each shoe's mean heading and angular excursion before takeoff, alongside the existing flight and landing checks. The final main-thread and worker runs measured mean headings of roughly nine degrees outward on each side. The foot-rig checks also passed for the default and customized proportions in both modes.
