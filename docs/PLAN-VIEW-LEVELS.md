# Plan: one engine, three views

Status: step 1 in progress: [player state](activities/202612250001-player-simulation-state.md),
[walking step and jump](activities/202612250005-player-simulation-step.md) and
[obstacles](activities/202612250019-player-obstacles.md) and
[dragging](activities/202612250035-player-drag.md) moved, and so did the
[player's frame order](activities/202612291659-player-frame-order.md). [Lifting, dropping and the palm goals](activities/202612292018-player-carry-rules.md)
followed, then the
[scattered copies](activities/202612292040-scatter-copies.md).
Requested by the owner on 2026-12-24.

## Goal

The product is the engine. Players and companies create their own stories, worlds and offices on it.
The same world runs in three views, and the first priority is response time on a weak computer.

| View | Look | Intended for |
|---|---|---|
| High | Best textures and lighting | Players with a dedicated graphics card |
| Medium | Vector look: flat colours, clean shapes, few or no textures | Ordinary computers, offices |
| Simple | Almost 2D, simulated depth | Weak computers and browsers without WebGPU |

Rules, map, collision, network and characters are the same in all three. People in different views share
one room.

## What exists

- `src/Browser/IWorldView.cs` already separates the live session from the drawing: map, characters,
  remotes and placement updates. Babylon.js and Sufficit.Graphics both implement it.
- `PlayerSimulation` holds the player's state, and `PlayerSession.AdvanceFrame` runs the player's whole frame:
  step, new place, gait, support and jump. `PlayerObstacles` builds the collision.

## What is missing

- The 3D scene still casts the ray to the pointed object, measures the drawn palms and shows the held object.
- The engine holds the scattered copies (`WorldScatterSet`) and the [objects placed on the map](activities/202612292050-placed-objects.md)
  (`WorldPlacedObjects`), and `Ultima.Assets` turns a model file into its
  [collision shape](activities/202612292108-model-shapes.md) without a view and
  [loads the model files](activities/202612292123-model-library.md) (`WorldModelLibrary`), which also gives
  [scattered models](activities/202612292130-scatter-shapes.md) and
  [placed objects](activities/202612292137-placed-shapes.md) their shape. `WorldCarveRoofs` holds the
  [roofs of excavations](activities/202612292145-carve-roofs.md) and `WorldLanternShape` the measurements and
  shape of [lanterns](activities/202612292242-lantern-shapes.md). `WorldGeneratedModel`
  builds the pine and boulder [generated in C#](activities/202612292253-generated-shapes.md) with their shapes, and
  `WorldScatterCopies` [plants the scattered copies](activities/202612292258-scatter-planting.md),
  [with their plan and the size of loose stones](activities/202612292313-scatter-plans.md).
  `WorldScatters` [lists those copies](activities/202612292322-scatter-list.md) and what was collected or moved.
  It also [remembers the first copy of each model](activities/202701021545-scatter-first.md) for the parity tests.
  `WorldGardenObjects` [joins them all](activities/202612292340-garden-objects.md) and decides when to build the collision again.
  It also [lists the solids around a carried object](activities/202612300103-garden-solids.md).
  `WorldCarryChoice` [chooses the object to lift](activities/202612300106-carry-choice.md) and `WorldCarryItem` measures it.
  `WorldScatterSet.CarryShape` [keeps the measures of each model](activities/202701021250-carry-measure.md).
  `PlayerSession.Grab` [decides whether it is lifted, dragged or left](activities/202612300121-player-grab.md).
  `WorldCarryChoice.Sight` gives [the way that must be clear](activities/202612300801-carry-sight.md) between the eyes and that object,
  and `Blocks` [which objects can stand in it](activities/202612311645-carry-sight-blockers.md).
  `PlayerSession.CarryAction` [decides what the carry button does](activities/202612300220-carry-action.md)
  and `CarryReady` [when it works](activities/202612300726-carry-ready.md).
  `CarryClick` [decides what a click does for the hands](activities/202612311702-carry-click.md).
  `WorldCarryItem.Rooted` [tells a plant still in the ground](activities/202612311720-carry-rooted.md).
  `WorldCarryItem.BeginDrag` and `PlayerSession.AimGrip` [start a drag and move its grip](activities/202612311739-drag-item.md).
  `WorldCarryItem.Place` [tells where the object stands in engine axes](activities/202612311756-carry-place.md).
  `WorldCarryOrigin` [returns an interrupted object to its place](activities/202612300127-carry-origin.md).
  `PlayerCarry.Return` [also replants a plant that lift uprooted](activities/202612311814-carry-return.md).
  `PlayerCarry.TakeWhenReady` [opens the soil where a lifted plant stood](activities/202612311832-carry-uproot.md).
  `WorldRelocation.Of` [records what the other players are told](activities/202612311851-carry-share.md) about a released object.
  `PlayerCarry.Hold` and `PlayerDrag.Lead` [move the garden's copy with the hands](activities/202612311904-carry-follow.md).
  `PlayerDrag.RestPalms` and `PalmAt` [keep where the palms rest](activities/202612311921-drag-palm-rest.md) on a dragged object.
  `WorldLoadSurface` [joins the parts of a load](activities/202612312040-load-surface.md) into the surface the palms rest on.
  `PlayerHeld` [keeps which object is in the hands](activities/202612311938-held-object.md), lifted or dragged,
  and [which pose the arms follow](activities/202612312012-held-pose.md).
  `WorldScatters` [records where a released object rests](activities/202612300155-carry-settle.md).
  `WorldSceneryModel` [loads and plants the standard scenery](activities/202612292357-scenery-loading.md).
  `WorldGeneratedScatter` [plants the generated pines and boulders](activities/202612300014-generated-scatter.md).
  `WorldPlacementPose` [reads where each placed object stands](activities/202612300024-placement-pose.md).
  `WorldPlacementRequest` [reads and orders the map's objects](activities/202612300034-placement-order.md).
  `WorldPlacementTurn` [decides how one map replaces another](activities/202612300040-placement-swap.md).
  `WorldGardenObjects.Place` [stands each one, solid from then on](activities/202612300151-placement-stand.md).
  `WorldWorkshopScatter` [plants the models received in the game](activities/202612300050-workshop-scatter.md).
  `WorldPlacementLoading` [loads the map's models and places them](activities/202612300208-placement-loading.md).
  `WorldPlacementLayer` [keeps the placed objects drawn](activities/202701021406-placement-layer.md) and decides which to hide, move or drop.
  `WorldPlacementList` [keeps the list and tells when to place it again](activities/202612300226-placement-list.md).
  `WorldWorkshopScatter` also [reads the request to scatter](activities/202612300233-workshop-request.md) a received model.
  `PlayerActionRun` [plays the action of digging or gathering](activities/202612300245-player-action-run.md).
  `PlayerSession.BodyStep` [gathers what the body follows in a frame](activities/202612300916-body-step.md).
  `PlayerSession.Freeze` [holds the player still during a conversation](activities/202612300920-player-freeze.md).
  `PlayerSession.Collect` [decides what a collection click does](activities/202612300255-player-collect.md).
  `WorldCastPlaces` [chooses where each character of a scene stands](activities/202612300304-cast-places.md)
  and [where the line of a task stands](activities/202701010212-scene-homes.md).
  `PlayerSession.JoinRemote` [lists the other players](activities/202612300326-remote-players.md) and tells where they wait.
  `WorldCastPose` [decides who sits or shows a state](activities/202612300334-cast-pose.md) in a scene.
  It also [says how a seated body bends its legs and arms](activities/202701010121-seated-pose.md).
  `WorldCastStance.Over` [adds a state's stance to the idle pose](activities/202701010146-stance-joints.md).
  `PlayerSession.Collectable` [decides what the pointer marks](activities/202612300343-collect-preview.md) for collection.
  `PlayerSession.MarkScale` and `MarkLift` [say how large and how high that mark is](activities/202612300810-collect-mark.md).
  `PlayerAuthoredLayers.WeightOf` [says which weight turns each joint](activities/202612300812-pose-weights.md) toward an authored pose.
  `WorldRelocation` [reads the copies players moved](activities/202612300348-relocation-records.md) from the map.
  `WorldMapTile` and `WorldMapJob` [read the map's finished cells and running jobs](activities/202612300358-map-marks.md),
  and `WorldMarkList` [says which changed or left](activities/202612300702-mark-changes.md).
  They also say [how high each mark is](activities/202612300805-mark-height.md) above the ground.
  `WorldMapMarks` [places them and says which lines to write again](activities/202701010020-map-places.md).
  `WorldMapMarkLayer` [keeps them drawn](activities/202701021339-map-mark-layer.md) and decides which to draw, place or drop.
  `WorldPalmContact` [says how arms and back rest on a load](activities/202612300705-arm-rest.md).
  `PlayerDrag.PalmQuery` [says where the palms ask to rest on it](activities/202612311612-drag-palm-points.md).
  `WorldRoomSolids` [holds what stops the player and the camera](activities/202612300405-room-solids.md) in a room.
  `PlayerCameraRig.EnterRoom` [says where the camera starts](activities/202612300751-room-camera.md) in a room.
  `WorldChunkQueue` [decides which ground chunk comes next](activities/202612300413-chunk-queue.md).
  `WorldWaters` [holds the map's painted water](activities/202612300427-water-surfaces.md): height, current and what floats.
  `WorldWaterLayer` [keeps the waters drawn](activities/202701021319-water-layer.md) and decides which to draw, move or drop.
  `WorldWater.Drift` [moves the ripples with the current](activities/202612300736-water-drift.md).
  `WorldKoiSwim.Place` [tells where each placed koi swims](activities/202701010318-koi-place.md).
  `WorldCastTask.Tone` [picks the colour of a character's state](activities/202612300738-cast-tone.md).
  `WorldCastExchange.Readable` [says when the title of a conversation shows](activities/202612300740-cast-exchange.md).
  `WorldCastLinkLayer` [keeps the conversations drawn](activities/202701021335-cast-link-layer.md) and decides which to draw or drop.
  `WorldCoverRing` [decides which tiles of grass surround the player](activities/202612300433-cover-rings.md).
  `WorldCoverRing.LawnFirst` [says which layer of grass builds first](activities/202612300734-cover-turns.md) in a frame.
  `WorldRootHollows` [keeps the bare soil uprooted plants leave](activities/202612300443-root-hollows.md).
  `WorldRootHollows.ClodHeight` [hangs the clod under an uprooted plant](activities/202612300743-root-clod.md)
  and `WorldCarryItem.Clod` [says which plants carry one and its size](activities/202612312214-root-clod-place.md).
  `WorldRootSoilLayer` [keeps the soil and clods drawn](activities/202701021400-root-soil-layer.md).
  `WorldFootprints` [keeps the boot prints and fades them](activities/202612300450-footprints.md).
  `WorldFootprints.Follows` [decides whose steps mark the ground and the shrubs](activities/202612312352-step-actors.md).
  `WorldFootprintPose` [lays each print on the ground](activities/202612300907-footprint-pose.md).
  `WorldGrassPress` [bends the grass under a shoe and lets it rise](activities/202612300825-grass-press.md).
  `WorldLabelPlate` [paints the labels above bodies and marks](activities/202612300827-label-plate.md).
  `WorldCoilyGuides` and `WorldCoilyScalp` [shape coily hair](activities/202612300830-coily-curls.md).
  `WorldHairSway` [leans, sags and flutters hair](activities/202612300832-hair-sway.md).
  `WorldEyewearShape` [shapes the glasses](activities/202612300835-eyewear-shape.md).
  `WorldHairRoots` [finds where each hair leaves the scalp](activities/202612300838-hair-roots.md).
  `WorldHairShape` [gives the authored locks their haircut](activities/202612300841-hair-shape.md).
  `WorldHairRibbons` [builds the loose strands](activities/202612300844-hair-ribbons.md).
  `WorldFaceShape` [gives each face its features](activities/202612300857-face-shape.md).
  `WorldColour` [converts the colours and gives hair its pigment](activities/202612300859-linear-colour.md).
  `WorldHairWetness` [soaks and dries the hair](activities/202612300902-hair-wetness.md).
  `WorldHairFibre` [says how loose strands reflect light](activities/202612301232-hair-fibre.md).
  `WorldIris` [colours the iris](activities/202612300904-iris-tint.md).
  `PlayerFingerCurl` [bends the fingers toward the palm](activities/202612300855-finger-curl.md).
  `WorldSkyPaint` and `WorldMoonPhase` [paint the sky and the phase of the moon](activities/202612300847-sky-paint.md).
  `WorldSkyPaint` also [says how far the painted sky stays](activities/202612301301-sky-radius.md).
  `WorldShrubTouch` [chooses the shrubs that give way to a body](activities/202612300502-shrub-touch.md).
  `WorldShrubTouch.Branch` [says how far each branch gives way](activities/202612300746-shrub-bend.md).
  It also [says how many shrubs bend at once and the room they need](activities/202612301259-shrub-room.md).
  `WorldShrubLayer` [keeps which shrub each bent double stands for](activities/202701021459-shrub-layer.md).
  `WorldShrubGrid` [ties each leaf to the points that bend it](activities/202612300910-shrub-grid.md).
  `WorldCrowdWalk` [reads how a crowd's limbs swing](activities/202612300913-crowd-walk.md).
  `WorldStepDust` [moves, grows and fades the dust of steps](activities/202612300510-step-dust.md).
  `WorldDustPuff` [paints a puff and turns it to the camera](activities/202612300851-dust-puff.md).
  It also [says how many puffs the air holds and how they fade](activities/202612301256-dust-pool.md).
  `WorldDragDust` [chooses the dust a pushed load raises](activities/202612300520-drag-dust.md).
  `WorldFallingFlowers` [sheds, drifts and rests the flowers of the ipe trees](activities/202612300524-falling-flowers.md).
  `WorldTunnelGuide` [chooses the line that shows the tunnel points](activities/202612300534-tunnel-guide.md).
  `WorldCompanion` [walks the companion and makes it listen](activities/202612300543-companion-walk.md).
  `WorldTalk` and `WorldGuide` [choose the conversation partner and turn the guide](activities/202612300550-talk-partner.md).
  `WorldGuide.RingHeight` [says how high the guide's ring lies](activities/202612300807-guide-ring.md).
  `WorldDragFeel.Follow` [decides when a pushed load shakes the view or raises dust](activities/202612300606-drag-effects.md).
  `CameraShake.Offset` [says how far a hit moves the view](activities/202612300748-shake-reach.md).
  `WorldCastRoster` [reads who is in a scene and who talks to whom](activities/202612300612-cast-roster.md).
  `WorldBuildTool` [reads the page's request for a tool](activities/202612300711-build-request.md).
  `WorldCastPortrait` [accepts the portrait of a character](activities/202612300707-cast-portrait.md).
  `WorldCastLabel` [chooses what the label of a character shows](activities/202612300729-cast-label.md).
  `WorldLabelHeight` [says how high names and tasks stand](activities/202612300754-label-height.md).
  `WorldNameLabelLayer` [keeps the names drawn](activities/202701021412-name-label-layer.md) and says where each one stands.
  `WorldCastTaskLayer` [keeps the task lines drawn](activities/202701021422-cast-task-layer.md) and says when to redraw one.
  `WorldCastMembers` [keeps the characters of a scene](activities/202701021429-cast-members.md) and applies each roster.
  `WorldCarveRoofLayer` [keeps the rock roofs drawn](activities/202701021437-carve-roof-layer.md) and redraws only those that changed.
  `WorldRemoteLayer` [keeps the other players drawn](activities/202701021444-remote-layer.md) and applies what the live session tells.
  `WorldTunnelGuideLayer` [keeps the tunnel line drawn](activities/202701021453-tunnel-guide-layer.md) and draws only the new pieces.
  `WorldLabelTurn` [turns every label to the camera](activities/202612300948-label-turn.md).
  `WorldLabelText` [says how much of a name, task or sign a label shows](activities/202612301254-label-text.md).
  `WorldWeatherAir` [turns the weather levels into rain, fog and wind](activities/202612300954-weather-air.md).
  `WorldWeatherNow` [holds the weather and says what a frame draws of it](activities/202701021229-weather-now.md).
  `WorldHairDetail` [chooses the head drawn hair by hair](activities/202612301003-hair-detail.md).
  `WorldHairFocus` [keeps that head and says which one lost the detail](activities/202701021526-hair-focus.md).
  `WorldDustSettings` [reads the player's dust settings](activities/202612301012-dust-settings.md).
  `WorldMapTile` [says which map cells leave a mark and how it looks](activities/202612301021-map-tile-look.md).
  `WorldColour` [packs body colours and reads written ones](activities/202612301023-colour-reading.md).
  `PlayerCameraRig` [gives the solved view as an orbit](activities/202612301025-camera-orbit.md).
  `WorldDepositShape` [says how the water and deposits of a dig look](activities/202612301029-deposit-shape.md)
  and [builds their triangles](activities/202612312143-deposit-triangles.md).
  `CameraShake` [gives the shake in world axes](activities/202612301038-shake-shift.md).
  `WorldFramePace` [limits the step of a frame](activities/202612301043-frame-step.md).
  `WorldCrowdBody` [says what a crowd walker shows and which limb carries it](activities/202612301053-crowd-body.md).
  `WorldStepClock` [says how often the shoes are looked at](activities/202612301100-step-clock.md).
  `WorldBounds` [holds the edge of the world](activities/202612301109-world-bounds.md).
  `WorldGrassBlade` [says how a blade gives way to wind and shoes](activities/202612301117-grass-blade.md).
  `WorldJointTurn` [turns a leg or arm joint to its goal](activities/202612301126-joint-turn.md).
  `WorldCameraReach` [says how far the camera may sit](activities/202612301132-camera-reach.md).
  `WorldRoomFinish` [says how a room's surfaces look](activities/202612301141-room-finish.md).
  `WorldRoomSurfaces` [joins a room's boxes and marks the chosen station](activities/202701010353-room-surfaces.md).
  `WorldRoom` [builds the whole room from its boxes](activities/202701021214-room-build.md).
  `WorldWaterLook` [says how painted water looks](activities/202612301145-water-look.md).
  `WorldWaterShape` [holds the shape of painted water](activities/202612301248-water-shape.md).
  `WorldFootprintLook` [says how boot prints look](activities/202612301250-footprint-look.md).
  `WorldSkyDisc` [says how the sun and the moon look](activities/202612301155-sky-discs.md).
  `WorldSkyPlaces` [places them and the painted sky around the eye](activities/202701021540-sky-places.md) and says which ones show.
  `WorldMapJob` [says how a running job's mark looks](activities/202612301157-map-job-look.md).
  `WorldFlowerLook` [says how a fallen flower looks](activities/202612301200-flower-look.md).
  `WorldSplashLook` [says how a rain splash looks](activities/202612301201-splash-look.md)
  and [which leaves it breaks on](activities/202612301253-splash-leaves.md).
  `WorldTunnelGuide` and `WorldDustPuff` [say how the tunnel line and the step dust look](activities/202612301203-guide-look.md).
  `WorldGuide` and `WorldLantern` [say how the guide's ring and the stone lantern's light look](activities/202612301205-guide-ring-look.md).
  `WorldCastExchange` also [says how that line and title look](activities/202612301207-exchange-look.md).
  `WorldGrassBlade` and `WorldCollectMark` [say how grass and the collection mark look](activities/202612301210-grass-look.md).
  `WorldRootHollows` also [says how turned soil looks](activities/202612301213-root-soil-look.md).
  `WorldGrassBlade` and `WorldShrubTouch` also [say how the planted lawn and shaded shrubs look](activities/202612301215-lawn-look.md).
  `TerrainGroundSplat` also [says how the ground looks](activities/202612301217-ground-look.md).
  `WorldLanternLook` [says how garden lanterns look](activities/202612301220-lantern-look.md).
  `WorldFaceShape` and `WorldPlayerGarments` also [say how drawn faces and the scarf look](activities/202612301222-face-scarf-look.md).
  `WorldEyewearShape` and `WorldCrowdBody` also [say how glasses and crowd walkers look](activities/202612301224-eyewear-look.md).
  `WorldRoomLight` and `WorldSky` [say how rooms are lit and what tints the outdoor light](activities/202612301227-room-light.md).
  `WorldLightScale` [says how strong the outdoor light is](activities/202612301235-light-scale.md).
  It also [says how strong the glow is](activities/202612301303-bloom-strength.md).
  `WorldGrassBlade` also [says how far the wind leans a blade](activities/202612301237-grass-lean.md).
  `WorldCastFrame` [holds the measurements of a character](activities/202612301239-cast-frame.md).
  `WorldScarfShape` [holds the measurements of the scarf](activities/202612301241-scarf-shape.md).
  `WorldStandIn` [builds the body shown before the models arrive](activities/202612301245-stand-in.md).
  `WorldCastStance` [says how a character stands for each state](activities/202612301230-cast-stance.md).
  `WorldCastExchange` [says how high the line and title of a conversation stand](activities/202612300758-exchange-height.md)
  and [where each one is](activities/202701010243-exchange-places.md).
  `PlayerDrag` [says how far around a dragged object solids matter](activities/202612300756-drag-reach.md).
  `WorldPlayerGarments` [chooses what the player wears](activities/202612300714-player-garments.md)
  and [how the scarf's loose end hangs](activities/202612300815-scarf-end.md).
  `PlayerRemoteRow` [names what each remote avatar's frame carries](activities/202612300819-remote-rows.md).
  Its `Y` [puts each body where its feet reach the ground](activities/202701010050-remote-height.md).
  `PlayerSession.AvatarPositions` [tells the lanterns where everyone stands](activities/202612300935-avatar-positions.md).
  `WorldCoverRing` [says which tiles of far grass show](activities/202612300940-far-grass-shown.md).
  `WorldCoverLayer` [keeps the tiles of each layer of grass](activities/202701021302-cover-layers.md).
  `WorldCoverTurns` and `WorldCoverOptions` [give each layer its turn and read the grass options](activities/202701021850-cover-turns.md).
  `WorldChunkLayer` [keeps the ground chunks](activities/202701021306-chunk-layer.md) and decides which to build, paint or drop.
  `WorldCastStyle` [reads the look of each scene character](activities/202612300821-cast-style.md).
  `WorldChunkPainter` [paints a ground chunk over several frames](activities/202612300622-chunk-painter.md).
  `WorldRainSplashes` [chooses where raindrops break on plants](activities/202612300635-rain-splashes.md).
  `WorldLantern` [decides when a lantern shines and how strongly](activities/202612300637-lantern-lights.md)
  and [which placed objects are lanterns](activities/202701010428-placed-lanterns.md).
  `WorldLanternLayer` [keeps them and lights them each frame](activities/202701021350-lantern-layer.md).
  `WorldCarryNotices` [writes what the player reads about a carried object](activities/202612300641-carry-notices.md).
  `WorldCollectTarget` [writes what the page is told about a collection](activities/202612300646-collect-target.md).
  `WorldCollectPick` [decides what a collection takes](activities/202612312115-collect-pick.md): a copy, an object, water or soil.
  `PlayerSession.AdvanceAction` [tells the page what the hit collects](activities/202701021517-collect-events.md).
  `WorldCollectPreview` [decides what the pointer marks](activities/202612312240-collect-marked.md): the object, a ring on the soil or nothing.
  `WorldCollectMarkLayer` [keeps that mark](activities/202701021530-collect-mark-layer.md) until the pointer or the tool changes.
  `WorldTreeFlowers` [decides which trees shed flowers](activities/202612312310-tree-flowers.md), in which colour and how often.
  `WorldCollected` [applies what the world already gave](activities/202612300717-collected-resources.md).
  `PlayerSession.ReadSpawn` and `PlaceBody` [put the player back at a place](activities/202612300720-player-spawn.md).
  `PlayerSession.PlaceCharacters` [stands the characters that block the player](activities/202612300723-character-places.md).
  `PlayerCameraRig` [limits the zoom and says when the lens has a subject](activities/202612300732-camera-limits.md).
  `WorldPageEvents` [keeps what the world tells the page](activities/202701021509-page-events.md) until the page asks.
  `WorldHudSample` [writes the compass, radar and weather sample](activities/202612300644-hud-sample.md) of the HUD.

## Steps

1. Move player state, input step, jump and obstacles out of the scene into an engine simulation that
   needs no renderer. The current scene only reads the result. Behaviour must not change.
2. High view: ground layers repeated on the graphics card (`TerrainLayers`), then bark, foliage, rock
   and characters. Measure card time before and after each one.
3. Simple view: a new small view over the same simulation. Compare WebGL2 with Canvas 2D by
   measurement before choosing.
4. Medium view: flat materials, simple shadows, no volumetric fog.
5. Choose the view at start from measured frame time, and let the player change it in the Graphics menu.

## Acceptance

- Budget: 16.7 ms per frame (60 FPS) for each view on its reference computer. High uses the owner's
  Dell G3 (GTX 1050 Ti). The reference computers for Medium and Simple are still to be chosen.
- The same recorded input ends at the same position in all three views.
- A test fails when an effect makes the scene rebuild every frame, as footprints did.
  [Covered so far](activities/202612301306-effect-rebuild-checks.md): boot prints, step dust, rain splashes, falling
  flowers and bent shrubs.
