using System.Text.Json.Nodes;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class SkinFootAlignment
{
    private const string BabylonSample = """
        () => {
            const scene = BABYLON.EngineStore.LastCreatedScene;
            const player = scene.getTransformNodeByName('player');
            const skin = scene.skeletons.find(skeleton => skeleton.bones.length === 53);
            const joint = name => skin.bones.find(bone => bone.name === name).getTransformNode();
            const position = node => node.computeWorldMatrix(true).getTranslation();
            const feet = ['left', 'right'].map((side, index) => {
                const suffix = index === 0 ? '_l' : '_r';
                const hip = position(joint('thigh' + suffix));
                const knee = position(joint('calf' + suffix));
                const ankle = position(joint('foot' + suffix));
                const target = position(scene.getTransformNodeByName('player-ankle-' + side));
                const toe = position(joint('ball' + suffix)).subtract(ankle);
                return {
                    error: Math.hypot(ankle.x - target.x, ankle.z - target.z),
                    heightDelta: ankle.y - target.y,
                    ankleY: ankle.y,
                    pitch: Math.atan2(-toe.y, Math.hypot(toe.x, toe.z)),
                    femur: BABYLON.Vector3.Distance(hip, knee),
                    tibia: BABYLON.Vector3.Distance(knee, ankle)
                };
            });
            const scale = scene.getTransformNodeByName('innerscene-player-preview').scaling.y;
            const inverse = player.computeWorldMatrix(true).clone().invert();
            const hands = ['hand_l', 'hand_r'].map(name =>
                BABYLON.Vector3.TransformCoordinates(position(joint(name)), inverse).z);
            const joints = ['pelvis', 'spine_03', 'clavicle_l', 'clavicle_r', 'lowerarm_l', 'lowerarm_r']
                .map(name => joint(name).rotationQuaternion.asArray());
            const headY = position(joint('head')).y;
            const arms = ['l', 'r'].map(side => {
                const elbow = position(joint('lowerarm_' + side));
                const hand = joint('hand_' + side);
                const upper = elbow.subtract(position(joint('upperarm_' + side))).normalize();
                const forearm = position(hand).subtract(elbow).normalize();
                const bend = Math.acos(Math.max(-1, Math.min(1, BABYLON.Vector3.Dot(upper, forearm))));
                const span = segment => BABYLON.Vector3.Distance(position(joint('index_' + segment + '_' + side)),
                    position(joint('pinky_' + segment + '_' + side)));
                return { bend, wrist: hand.rotationQuaternion.asArray(),
                    finger: joint('index_02_' + side).rotationQuaternion.asArray(), spread: span('03') / span('01'),
                    lateral: Math.abs(BABYLON.Vector3.TransformCoordinates(position(hand), inverse).x) };
            });
            return { x: player.position.x, z: player.position.z, yaw: player.rotation.y, feet, scale, hands, joints, headY, arms };
        }
        """;

    // The Graphics scene answers joints as [x, y, z, world height, rotation] in actor space (GraphicsGameScene.SkeletonProbe).
    private const string GraphicsSample = """
        async () => {
            const names = ['pelvis', 'spine_03', 'head', ...['l', 'r'].flatMap(side => ['thigh', 'calf', 'foot', 'ball', 'target',
                'clavicle', 'upperarm', 'lowerarm', 'hand', 'index_01', 'index_02', 'index_03', 'pinky_01', 'pinky_03']
                .map(name => name + '_' + side))];
            const joints = await game.probe('skeleton', ...names), player = await game.probe('playerState');
            const missing = names.filter(name => !joints?.[name]);
            if (missing.length) throw new Error('The skeleton lacks ' + missing);
            const at = name => joints[name].slice(0, 3), turn = name => joints[name].slice(4);
            const minus = (a, b) => a.map((value, k) => value - b[k]);
            const span = (a, b) => Math.hypot(...minus(at(a), at(b)));
            const feet = ['_l', '_r'].map(side => {
                const ankle = at('foot' + side), target = at('target' + side), toe = minus(at('ball' + side), ankle);
                const ankleY = joints['foot' + side][3];
                return { error: Math.hypot(ankle[0] - target[0], ankle[2] - target[2]),
                    heightDelta: ankleY - joints['target' + side][3], ankleY,
                    pitch: Math.atan2(ankleY - joints['ball' + side][3], Math.hypot(toe[0], toe[2])),
                    femur: span('thigh' + side, 'calf' + side), tibia: span('calf' + side, 'foot' + side) };
            });
            const arms = ['_l', '_r'].map(side => {
                const upper = minus(at('lowerarm' + side), at('upperarm' + side)), forearm = minus(at('hand' + side), at('lowerarm' + side));
                const dot = upper.reduce((sum, value, k) => sum + value * forearm[k], 0) / Math.hypot(...upper) / Math.hypot(...forearm);
                return { bend: Math.acos(Math.max(-1, Math.min(1, dot))), wrist: turn('hand' + side), finger: turn('index_02' + side),
                    spread: span('index_03' + side, 'pinky_03' + side) / span('index_01' + side, 'pinky_01' + side),
                    lateral: Math.abs(at('hand' + side)[0]) };
            });
            return { x: player.x, z: player.z, yaw: player.ry, feet, scale: joints.skinScale,
                hands: ['hand_l', 'hand_r'].map(name => at(name)[2]),
                joints: ['pelvis', 'spine_03', 'clavicle_l', 'clavicle_r', 'lowerarm_l', 'lowerarm_r'].map(turn),
                headY: joints.head[3], arms };
        }
        """;

    private static Task<Pose> SampleAsync(IPage page) =>
        GraphicsRenderer ? ReadAsync<Pose>(page, GraphicsSample) : RenderAsync<Pose>(page, BabylonSample);

    internal static async Task RunAsync(IBrowser browser)
    {
        foreach (var custom in new[] { false, true })
        {
            var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 800, Height = 600 } });
            try
            {
                await RunProfileAsync(page, custom);
            }
            finally
            {
                await page.CloseAsync();
            }
        }
    }

    private static async Task RunProfileAsync(IPage page, bool custom)
    {
        if (custom)
        {
            await page.RouteAsync("**/environments.json", async route =>
            {
                var response = await route.FetchAsync();
                var catalog = JsonNode.Parse(await response.TextAsync())!.AsObject();
                catalog["playerBody"] = new JsonObject { ["height"] = 1.9, ["legRatio"] = .48, ["femurRatio"] = .53 };
                await route.FulfillAsync(new() { Response = response, Body = catalog.ToJsonString() });
            });
        }

        var errors = TrackErrors(page);
        await LightenSceneAsync(page);
        await page.GotoAsync(GameUrl(forceWebGl: !GraphicsRenderer) + "&avatar=innerscene");
        var build = await CheckBuildAsync(page);
        await WaitAsync(async () => await ReadAsync<string?>(page,
            "async () => (await globalThis.game?.models?.status())?.skinPreview") == "ready", "The Innerscene skin did not load.");
        await WaitAsync(async () => await ReadAsync<bool>(page, """
            async () => (await game.models.status()).loaded.some(name => name === 'character.villager' || name.startsWith('character.villager v'))
            """), "The procedural player model did not load.");
        Check(await page.EvaluateAsync<string>("() => game.mode") == Mode, "Expected renderer mode", Mode);
        Check(GraphicsRenderer || await RenderAsync<bool>(page, """
            () => {
                const scene = BABYLON.EngineStore.LastCreatedScene;
                return ['player-brow--1', 'player-brow-1', 'player-mouth'].every(name =>
                    scene.getMeshByName(name)?.isEnabled() === false);
            }
            """), "The imported head hides the procedural eyebrows and mouth.");
        // Advance the simulation on a fixed 1/60 s step and sample by simulated frames, so a
        // loaded host renders fewer frames per second but still covers the same strides.
        if (!GraphicsRenderer) await RenderAsync<bool>(page, "() => (globalThis.ultimaFixedStep = 1 / 60) > 0");
        await FramesAsync(page, 15);
        var rest = await SampleAsync(page);
        var walk = await TravelAsync(page, "w");
        await FramesAsync(page, 42);
        var stop = await SampleAsync(page);
        await FramesAsync(page, 15);
        var settled = await SampleAsync(page);
        var reverse = await TravelAsync(page, "s");
        Check(Distance(rest, walk[^1]) > .2 && Math.Abs(reverse[^1].Yaw - rest.Yaw) > 2.8,
            "The player walked and reversed direction.");
        Check(Distance(stop, settled) < .005, "The player stopped after releasing movement.", new { stop, settled });

        Pose[] poses = [rest, .. walk, stop, settled, .. reverse];
        var peak = poses.Max(pose => pose.Feet.Max(foot => foot.Error));
        var heightError = poses.Max(pose => pose.Feet.Select((foot, i) => Math.Abs(foot.HeightDelta - rest.Feet[i].HeightDelta)).Max());
        var lengthError = poses.Max(pose => pose.Feet.Select((foot, i) =>
            Math.Max(Math.Abs(foot.Femur - rest.Feet[i].Femur), Math.Abs(foot.Tibia - rest.Feet[i].Tibia))).Max());
        var handTravel = Enumerable.Range(0, 2).Select(i => walk.Max(p => p.Hands[i]) - walk.Min(p => p.Hands[i])).ToArray();
        var jointMotion = rest.Joints.Select((joint, i) => walk.Max(pose => AngleBetween(joint, pose.Joints[i]))).ToArray();
        var handSeparation = walk.Select(pose => pose.Hands[0] - pose.Hands[1]).ToArray();
        // The opening samples cover the existing head-bob observation window;
        // the longer stride capture also reaches both elbow extrema on tall avatars.
        var levelTrail = walk.Take(24).Where(pose => pose.Z is > .55 and < 1.80).ToArray();
        var headRange = levelTrail.Length > 0 ? levelTrail.Max(pose => pose.HeadY) - levelTrail.Min(pose => pose.HeadY) : 0;
        var elbowRest = rest.Arms.Max(arm => arm.Bend);
        var elbowWalk = walk.Max(pose => pose.Arms.Max(arm => arm.Bend));
        var elbowTravel = Enumerable.Range(0, 2)
            .Select(i => walk.Max(pose => pose.Arms[i].Bend) - walk.Min(pose => pose.Arms[i].Bend)).ToArray();
        var wristMotion = rest.Arms.Select((arm, i) => walk.Max(pose => AngleBetween(arm.Wrist, pose.Arms[i].Wrist))).ToArray();
        var fingerMotion = rest.Arms.Select((arm, i) => walk.Max(pose => AngleBetween(arm.Finger, pose.Arms[i].Finger))).ToArray();
        var fingerSpread = poses.Max(pose => pose.Arms.Max(arm => arm.Spread));
        var wristOffset = rest.Arms.Max(arm => arm.Lateral) / rest.Scale;
        var ankleLift = Enumerable.Range(0, 2)
            .Select(i => walk.Max(pose => pose.Feet[i].AnkleY) - rest.Feet[i].AnkleY).ToArray();
        var footPitch = Enumerable.Range(0, 2)
            .Select(i => walk.Select(pose => pose.Feet[i].Pitch - rest.Feet[i].Pitch).ToArray()).ToArray();
        var pitchExtrema = footPitch.Select(angles => new[] { angles.Min(), angles.Max() }).ToArray();
        var evidence = new { build, mode = Mode, custom, rest.Scale, peak, heightError, lengthError, handTravel,
            jointMotion, headRange, elbowRest, elbowWalk, elbowTravel, wristMotion, fingerMotion, fingerSpread, wristOffset,
            ankleLift, pitchExtrema };
        // The tall profile measured an ankle lift of .141.
        Check(ankleLift.All(lift => lift is > .075 and < .15) &&
            pitchExtrema.All(pitch => pitch[0] < -.055 && pitch[1] > .10),
            "The rendered ankles gain clearance and both feet rock through opposite pitch angles.", evidence);
        // A walking body rises over the stance leg. A level head means the stance leg is collapsing instead.
        Check(levelTrail.Length >= 3 && headRange is > .030 and < .095,
            "The head rises over the stance leg and sinks between steps across the level trail.", evidence);
        Check(handTravel.All(distance => distance > .10) && handSeparation.Min() < -.06 && handSeparation.Max() > .06,
            "Both hands swing in opposite phases of the stride.", evidence);
        Check(jointMotion.All(angle => angle > .025), "Pelvis, thorax, clavicles and elbows participate in the gait.", evidence);
        Check(elbowTravel.All(angle => angle > .18),
            "Both elbows flex and extend relative to the upper arms during the stride.", evidence);
        Check(elbowRest < .35 && elbowWalk < .63 && wristMotion.All(angle => angle > .10) &&
            fingerMotion.All(angle => angle is > .004 and < .04), "Relaxed arms show wrist lag and subtle finger motion.", evidence);
        Check(fingerSpread < 1.15, "The relaxed fingers stay close together at rest and in motion.", evidence);
        Check(wristOffset is > .22 and < .28, "The arms hang closer to the sides at rest.", evidence);
        Check(!custom || Math.Abs(rest.Scale * 1.6803 - 1.9) < .001, "The custom profile scaled the skin.", evidence);
        Check(peak < .005 && heightError < .005 && lengthError < .001,
            "The skin tracks both ankle targets and preserves leg lengths.", evidence);
        Check(errors.IsEmpty, "Browser errors during skin IK", errors);
        Log(evidence);
    }

    private static async Task<Pose[]> TravelAsync(IPage page, string key)
    {
        // One sample every two frames: a swing lasts about 17 frames, and four samples of it missed the
        // ankle and pitch extremes on some runs.
        var frames = new Pose[44];
        await page.Keyboard.DownAsync(key);
        try
        {
            for (var frame = 0; frame < frames.Length; frame++)
            {
                await FramesAsync(page, 2);
                frames[frame] = await SampleAsync(page);
            }
        }
        finally
        {
            await page.Keyboard.UpAsync(key);
        }
        return frames;
    }

    // The Graphics scene advances the frames itself, at the same fixed step, and holds still in between.
    private static Task<bool> FramesAsync(IPage page, int count) => GraphicsRenderer
        ? ReadAsync<bool>(page, "count => game.probe('step', count)", count)
        : RenderAsync<bool>(page, """
        count => new Promise(resolve => {
            const scene = BABYLON.EngineStore.LastCreatedScene;
            let rendered = 0;
            const observer = scene.onAfterRenderObservable.add(() => {
                if (++rendered < count) return;
                scene.onAfterRenderObservable.remove(observer);
                resolve(true);
            });
        })
        """, count);

    private static double Distance(Pose a, Pose b) => double.Hypot(a.X - b.X, a.Z - b.Z);

    private static double AngleBetween(double[] a, double[] b)
        => 2 * Math.Acos(Math.Clamp(Math.Abs(a.Zip(b, (x, y) => x * y).Sum()), 0, 1));
}
