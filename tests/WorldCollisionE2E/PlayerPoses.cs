using Microsoft.Playwright;
using static BrowserTest;

// Authored crouch and dance on the dressed avatar, measured on the rendered skeleton.
internal static partial class PlayerPoses
{
    // Head and hands are actor-space positions in metres. headWorldY and foot heights are world heights.
    // Both scenes answer joints as [x, y, z, worldY], so one set of measurements serves the two renderers.
    private const string Joints = """
        ['head', 'hand_l', 'hand_r', 'lowerarm_l', 'lowerarm_r', 'middle_01_l', 'middle_01_r', 'middle_03_l', 'middle_03_r',
            'foot_l', 'foot_r', 'calf_l', 'calf_r']
        """;

    private const string Measure = """
        joints => {
            const pair = name => ['l', 'r'].map(side => joints[name + '_' + side]);
            const lerp = (p, q, t) => [0, 1, 2].map(k => p[k] + (q[k] - p[k]) * t);
            const [a, b] = ['l', 'r'].map(side => ['lowerarm_', 'hand_', 'middle_01_'].map(name => joints[name + side]));
            let armGap = Infinity;
            for (let i = 0; i < 2; i++) for (let j = 0; j < 2; j++) {
                for (let u = 0; u <= 12; u++) for (let v = 0; v <= 12; v++) {
                    const p = lerp(a[i], a[i + 1], u / 12), q = lerp(b[j], b[j + 1], v / 12);
                    armGap = Math.min(armGap, Math.hypot(p[0] - q[0], p[1] - q[1], p[2] - q[2]));
                }
            }
            const [left, right] = pair('hand');
            return { headY: joints.head[1], headZ: joints.head[2], headWorldY: joints.head[3],
                kneeY: Math.min(...pair('calf').map(knee => knee[3])), leftHand: left.slice(0, 3), rightHand: right.slice(0, 3),
                footY: pair('foot').map(foot => foot[3]), armGap, kneeX: pair('calf').map(knee => knee[0]),
                fingerY: pair('middle_03').map(finger => finger[1]), ankleY: pair('foot').map(foot => foot[1]) };
        }
        """;

    private const string BabylonSample = $$"""
        () => {
            const scene = BABYLON.EngineStore.LastCreatedScene;
            const player = scene.getTransformNodeByName('player');
            const rig = scene.skeletons.find(skeleton => skeleton.bones.length === 53);
            const inverse = player.computeWorldMatrix(true).clone().invert();
            const joints = Object.fromEntries({{Joints}}.map(name => {
                const world = rig.bones.find(bone => bone.name === name).getTransformNode().computeWorldMatrix(true).getTranslation();
                const local = BABYLON.Vector3.TransformCoordinates(world, inverse);
                return [name, [local.x, local.y, local.z, world.y]];
            }));
            return ({{Measure}})(joints);
        }
        """;

    private const string GraphicsSample = $$"""
        async () => ({{Measure}})(await game.probe('skeleton', ...{{Joints}}))
        """;

    private static Task<Pose> SampleAsync(IPage page) =>
        GraphicsRenderer ? ReadAsync<Pose>(page, GraphicsSample) : RenderAsync<Pose>(page, BabylonSample);

    internal static async Task RunAsync(IBrowser browser)
    {
        var page = await browser.NewPageAsync();
        var errors = TrackErrors(page);
        await page.GotoAsync(GameUrl(forceWebGl: !GraphicsRenderer));
        var build = await CheckBuildAsync(page);
        await WaitAsync(async () => await ReadAsync<string?>(page,
            "async () => (await globalThis.game?.models?.status())?.skinPreview") == "ready", "The dressed avatar did not load.");
        await page.Locator("#game-canvas").FocusAsync();
        var stand = await SettledAsync();

        await page.Keyboard.PressAsync("c");
        var crouch = await SettledAsync();
        Check(stand.HeadWorldY - crouch.HeadWorldY > .45 && crouch.HeadZ - stand.HeadZ > .03 &&
            crouch.FootY.All(y => Math.Abs(y - stand.FootY.Min()) < .03),
            "The authored crouch lowers and leans the upper body while both feet stay on the ground.", new { stand, crouch });
        Check(HandsDown(crouch) && crouch.LeftHand[0] < crouch.KneeX[0] - .035 &&
            crouch.RightHand[0] > crouch.KneeX[1] + .035 && crouch.FingerY.Zip(crouch.AnkleY, (finger, ankle) => finger - ankle)
            .All(clearance => clearance is > 0 and < .23),
            "The crouched hands hang outside the knees with fingertips directed down toward the floor.", crouch);
        await page.Keyboard.PressAsync("c");
        await SettledAsync();

        // Holding the touch wheel and dragging to Dançar, the second of seven actions clockwise from the top,
        // sends the same G key as the keyboard when the finger lifts.
        var wheel = page.Locator("#touch-wheel");
        await wheel.DispatchEventAsync("pointerdown", new { pointerId = 7, pointerType = "touch", bubbles = true, clientX = 300, clientY = 300 });
        await wheel.DispatchEventAsync("pointermove", new { pointerId = 7, pointerType = "touch", bubbles = true, clientX = 378, clientY = 238 });
        Check(await page.Locator(".touch-wheel__slice.is-selected").GetAttributeAsync("data-wheel-key") == "KeyG",
            "Dragging up and to the right selects Dançar on the action wheel.");
        await wheel.DispatchEventAsync("pointerup", new { pointerId = 7, pointerType = "touch", bubbles = true, clientX = 378, clientY = 238 });
        Check(await page.Locator("#touch-wheel-menu").IsHiddenAsync(), "The action wheel closes when the finger lifts.");
        await PlayAsync(1200);
        var first = await SampleAsync(page);
        var handTravel = 0d;
        var danceClearance = first.ArmGap;
        for (var i = 0; i < 8; i++)
        {
            await PlayAsync(120);
            var pose = await SampleAsync(page);
            danceClearance = Math.Min(danceClearance, pose.ArmGap);
            handTravel = Math.Max(handTravel, Distance(pose.LeftHand, first.LeftHand) + Distance(pose.RightHand, first.RightHand));
        }
        Check(handTravel > .08 && danceClearance > .045, "The dance moves the hands without crossing through the other arm.", new { handTravel, danceClearance });

        await page.Keyboard.DownAsync("w");
        await PlayAsync(600);
        await page.Keyboard.UpAsync("w");
        var after = await SettledAsync();
        Check(Math.Abs(after.HeadY - stand.HeadY) < .05, "Walking ends the dance and returns to a standing height.", new { stand, after });

        // H starts the first gesture, folded arms, which brings both hands toward the chest.
        await page.Keyboard.PressAsync("h");
        // The gesture loops and keeps moving the head: wait for its blend, not for a still head.
        await PlayAsync(1400);
        var folded = await SampleAsync(page);
        Check(Math.Abs(folded.LeftHand[0]) < Math.Abs(stand.LeftHand[0]) - .08 &&
            Math.Abs(folded.RightHand[0]) < Math.Abs(stand.RightHand[0]) - .08 && folded.LeftHand[1] > stand.LeftHand[1] + .15,
            "Folded arms bring both hands toward the chest.", new { stand, folded });
        Check(folded.ArmGap > .055 && folded.LeftHand[2] > .05 && folded.RightHand[2] > .05,
            "The folded arms stay in front of the chest with space between them.", folded);
        await page.Keyboard.PressAsync("h");
        await PlayAsync(950);
        var talking = await SampleAsync(page);
        Check(talking.ArmGap > .045, "Talking gestures keep the forearms and hands apart.", talking);
        await page.Keyboard.DownAsync("w");
        await PlayAsync(500);
        await page.Keyboard.UpAsync("w");
        var released = await SettledAsync();
        Check(Math.Abs(released.LeftHand[1] - stand.LeftHand[1]) < .06, "Walking ends the gesture.", new { stand, released });
        // Lying down and standing up: the get-up clip lifts the head from the ground to standing height.
        await page.Keyboard.PressAsync("z");
        var lying = await SettledAsync();
        await page.Keyboard.PressAsync("z");
        var lowest = double.PositiveInfinity;
        var rising = new List<double>();
        for (var i = 0; i < 30; i++)
        {
            await PlayAsync(100);
            var pose = await SampleAsync(page);
            rising.Add(pose.HeadWorldY);
            lowest = Math.Min(lowest, pose.HeadWorldY);
        }
        var stood = await SettledAsync();
        Check(lying.HeadWorldY < .4 && rising.Any(y => y is > .5 and < 1.2) && Math.Abs(stood.HeadWorldY - stand.HeadWorldY) < .05,
            "Standing up from lying passes through a seated rise and ends at standing height.", new { lying, lowest, rising, stood });

        // Digging kneels with the planting clip: one knee reaches the ground near the hit marker.
        // The Graphics scene has no direct call for it: a player digs there with a click in collect mode. The soil taken
        // leaves a pit, so heights are measured from the feet.
        if (GraphicsRenderer) await ClickToDigAsync();
        else await page.EvaluateAsync("async () => { const p = await game.playerState(); game.characterAction('dig', { x: p.x, z: p.z + 1 }); }");
        var lowestKnee = double.PositiveInfinity;
        var lowestHead = double.PositiveInfinity;
        for (var i = 0; i < 25; i++)
        {
            await PlayAsync(100);
            var pose = await SampleAsync(page);
            lowestKnee = Math.Min(lowestKnee, pose.KneeY - pose.FootY.Min());
            lowestHead = Math.Min(lowestHead, Height(pose));
        }
        var risen = await SettledAsync();
        Check(lowestKnee < .12 && Height(stand) - lowestHead > .35 && Math.Abs(Height(risen) - Height(stand)) < .05,
            "Digging kneels to the ground and stands up again.", new { lowestKnee, lowestHead, stand, risen });
        if (GraphicsRenderer) await page.EvaluateAsync("() => game.build.mode('off')");

        await page.Keyboard.PressAsync("c");
        await SettledAsync();
        await page.Keyboard.DownAsync("w");
        var swing = new double[10];
        for (var i = 0; i < swing.Length; i++)
        {
            await PlayAsync(130);
            var step = await SampleAsync(page);
            Check(HandsDown(step), "The arms stay down and apart while walking crouched.", step);
            swing[i] = step.LeftHand[2] - step.RightHand[2];
        }
        await page.Keyboard.UpAsync("w");
        Check(swing.Min() < -.06 && swing.Max() > .06, "The crouched arms swing independently with the steps.", swing);
        await page.Keyboard.PressAsync("c");
        var uncrouched = await SettledAsync();
        Check(Math.Abs(uncrouched.HeadY - stand.HeadY) < .05, "Leaving the walking crouch restores standing height.", uncrouched);
        Check(errors.IsEmpty, "Browser errors in the pose scenario.", errors);
        Log(new { build, mode = Mode, stand, crouch, handTravel, after, folded, released, lowestKnee, lowestHead, swing });

        async Task ClickToDigAsync()
        {
            await page.EvaluateAsync("() => game.build.mode('collect')");
            await WaitAsync(async () => await page.EvaluateAsync<string?>(
                "async () => (await globalThis.ultimaGraphicsStats?.())?.buildMode") == "collect", "Collect mode did not reach the scene.", 15_000);
            var box = await page.Locator("#game-canvas").BoundingBoxAsync();
            await page.Mouse.ClickAsync((float)(box!.X + box.Width * .5), (float)(box.Y + box.Height * .66));
        }

        // Lets the game play for the given time. A frame advances the animation by at most 50 ms, so a slow
        // software renderer also has to draw enough frames to cover it.
        async Task PlayAsync(int milliseconds)
        {
            var target = GraphicsRenderer ? await FramesAsync() + (milliseconds + 49) / 50 : 0;
            await page.WaitForTimeoutAsync(milliseconds);
            if (GraphicsRenderer)
                await WaitAsync(async () => await FramesAsync() >= target, "The scene stopped drawing frames.", 30_000, 50);
        }

        Task<double> FramesAsync() =>
            page.EvaluateAsync<double>("async () => (await globalThis.ultimaGraphicsStats?.())?.frameTotal ?? 0");

        // Waits until the head stops moving between two samples.
        async Task<Pose> SettledAsync()
        {
            // Software WebGPU may take seconds to draw a frame: each interval also waits for new frames, and the
            // head must hold still over three intervals, or two readings of one frame would pass for a settled pose.
            Pose pose = await SampleAsync(page);
            var still = 0;
            await WaitAsync(async () =>
            {
                var before = pose;
                await PlayAsync(200);
                pose = await SampleAsync(page);
                still = Math.Abs(pose.HeadY - before.HeadY) < .004 ? still + 1 : 0;
                return still >= (WaitScale > 1 ? 3 : 1);
            }, "The avatar did not settle.", 15_000, 50);
            await LogGraphicsStatsAsync(page, "settled");
            return pose;
        }
    }

    private static double Height(Pose pose) => pose.HeadWorldY - pose.FootY.Min();

    private static bool HandsDown(Pose pose) => pose.ArmGap > .16 &&
        pose.LeftHand[0] < -.10 && pose.RightHand[0] > .10 &&
        pose.FingerY[0] < pose.LeftHand[1] - .09 && pose.FingerY[1] < pose.RightHand[1] - .09;

    private static double Distance(double[] a, double[] b) => Math.Sqrt(a.Zip(b, (x, y) => (x - y) * (x - y)).Sum());
}
