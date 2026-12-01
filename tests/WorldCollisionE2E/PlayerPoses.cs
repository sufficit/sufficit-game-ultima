using Microsoft.Playwright;
using static BrowserTest;

// Authored crouch and dance on the dressed avatar, measured on the rendered skeleton.
internal static partial class PlayerPoses
{
    // Head and hands are actor-space positions in metres. headWorldY and foot heights are world heights.
    private const string Sample = """
        () => {
            const scene = BABYLON.EngineStore.LastCreatedScene;
            const player = scene.getTransformNodeByName('player');
            const rig = scene.skeletons.find(skeleton => skeleton.bones.length === 53);
            const inverse = player.computeWorldMatrix(true).clone().invert();
            const local = name => BABYLON.Vector3.TransformCoordinates(rig.bones.find(bone => bone.name === name)
                .getTransformNode().computeWorldMatrix(true).getTranslation(), inverse);
            const head = local('head'), left = local('hand_l'), right = local('hand_r');
            const points = side => ['lowerarm_', 'hand_', 'middle_01_'].map(name => local(name + side));
            const [a, b] = ['l', 'r'].map(points);
            let armGap = Infinity;
            for (let i = 0; i < 2; i++) for (let j = 0; j < 2; j++) {
                for (let u = 0; u <= 12; u++) for (let v = 0; v <= 12; v++) {
                    const p = BABYLON.Vector3.Lerp(a[i], a[i + 1], u / 12);
                    const q = BABYLON.Vector3.Lerp(b[j], b[j + 1], v / 12);
                    armGap = Math.min(armGap, BABYLON.Vector3.Distance(p, q));
                }
            }
            const feet = ['foot_l', 'foot_r'].map(name => rig.bones.find(bone => bone.name === name)
                .getTransformNode().computeWorldMatrix(true).getTranslation());
            const headWorld = rig.bones.find(bone => bone.name === 'head').getTransformNode().computeWorldMatrix(true).getTranslation();
            const knees = ['calf_l', 'calf_r'].map(name => rig.bones.find(bone => bone.name === name)
                .getTransformNode().computeWorldMatrix(true).getTranslation().y);
            return { headY: head.y, headZ: head.z, headWorldY: headWorld.y, kneeY: Math.min(...knees), leftHand: [left.x, left.y, left.z], rightHand: [right.x, right.y, right.z],
                footY: feet.map(foot => foot.y), armGap,
                kneeX: ['l', 'r'].map(side => local('calf_' + side).x),
                fingerY: ['l', 'r'].map(side => local('middle_03_' + side).y),
                ankleY: ['l', 'r'].map(side => local('foot_' + side).y) };
        }
        """;

    internal static async Task RunAsync(IBrowser browser)
    {
        var page = await browser.NewPageAsync();
        var errors = TrackErrors(page);
        await page.GotoAsync(GameUrl(forceWebGl: true));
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
        await page.WaitForTimeoutAsync(1200);
        var first = await RenderAsync<Pose>(page, Sample);
        var handTravel = 0d;
        var danceClearance = first.ArmGap;
        for (var i = 0; i < 8; i++)
        {
            await page.WaitForTimeoutAsync(120);
            var pose = await RenderAsync<Pose>(page, Sample);
            danceClearance = Math.Min(danceClearance, pose.ArmGap);
            handTravel = Math.Max(handTravel, Distance(pose.LeftHand, first.LeftHand) + Distance(pose.RightHand, first.RightHand));
        }
        Check(handTravel > .08 && danceClearance > .045, "The dance moves the hands without crossing through the other arm.", new { handTravel, danceClearance });

        await page.Keyboard.DownAsync("w");
        await page.WaitForTimeoutAsync(600);
        await page.Keyboard.UpAsync("w");
        var after = await SettledAsync();
        Check(Math.Abs(after.HeadY - stand.HeadY) < .05, "Walking ends the dance and returns to a standing height.", new { stand, after });

        // H starts the first gesture, folded arms, which brings both hands toward the chest.
        await page.Keyboard.PressAsync("h");
        await page.WaitForTimeoutAsync(1000);
        var folded = await SettledAsync();
        Check(Math.Abs(folded.LeftHand[0]) < Math.Abs(stand.LeftHand[0]) - .08 &&
            Math.Abs(folded.RightHand[0]) < Math.Abs(stand.RightHand[0]) - .08 && folded.LeftHand[1] > stand.LeftHand[1] + .15,
            "Folded arms bring both hands toward the chest.", new { stand, folded });
        Check(folded.ArmGap > .055 && folded.LeftHand[2] > .05 && folded.RightHand[2] > .05,
            "The folded arms stay in front of the chest with space between them.", folded);
        await page.Keyboard.PressAsync("h");
        await page.WaitForTimeoutAsync(950);
        var talking = await RenderAsync<Pose>(page, Sample);
        Check(talking.ArmGap > .045, "Talking gestures keep the forearms and hands apart.", talking);
        await page.Keyboard.DownAsync("w");
        await page.WaitForTimeoutAsync(500);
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
            await page.WaitForTimeoutAsync(100);
            var pose = await RenderAsync<Pose>(page, Sample);
            rising.Add(pose.HeadWorldY);
            lowest = Math.Min(lowest, pose.HeadWorldY);
        }
        var stood = await SettledAsync();
        Check(lying.HeadWorldY < .4 && rising.Any(y => y is > .5 and < 1.2) && Math.Abs(stood.HeadWorldY - stand.HeadWorldY) < .05,
            "Standing up from lying passes through a seated rise and ends at standing height.", new { lying, lowest, rising, stood });

        // Digging kneels with the planting clip: one knee reaches the ground near the hit marker.
        await page.EvaluateAsync("async () => { const p = await game.playerState(); game.characterAction('dig', { x: p.x, z: p.z + 1 }); }");
        var lowestKnee = double.PositiveInfinity;
        var lowestHead = double.PositiveInfinity;
        for (var i = 0; i < 25; i++)
        {
            await page.WaitForTimeoutAsync(100);
            var pose = await RenderAsync<Pose>(page, Sample);
            lowestKnee = Math.Min(lowestKnee, pose.KneeY - pose.FootY.Min());
            lowestHead = Math.Min(lowestHead, pose.HeadWorldY);
        }
        var risen = await SettledAsync();
        Check(lowestKnee < .12 && stand.HeadWorldY - lowestHead > .35 && Math.Abs(risen.HeadWorldY - stand.HeadWorldY) < .05,
            "Digging kneels to the ground and stands up again.", new { lowestKnee, lowestHead, stand, risen });

        await page.Keyboard.PressAsync("c");
        await SettledAsync();
        await page.Keyboard.DownAsync("w");
        var swing = new double[10];
        for (var i = 0; i < swing.Length; i++)
        {
            await page.WaitForTimeoutAsync(130);
            var step = await RenderAsync<Pose>(page, Sample);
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

        // Waits until the head stops moving between two samples.
        async Task<Pose> SettledAsync()
        {
            Pose pose = await RenderAsync<Pose>(page, Sample);
            await WaitAsync(async () =>
            {
                var before = pose;
                await page.WaitForTimeoutAsync(200);
                pose = await RenderAsync<Pose>(page, Sample);
                return Math.Abs(pose.HeadY - before.HeadY) < .004;
            }, "The avatar did not settle.", 15_000, 50);
            return pose;
        }
    }

    private static bool HandsDown(Pose pose) => pose.ArmGap > .16 &&
        pose.LeftHand[0] < -.10 && pose.RightHand[0] > .10 &&
        pose.FingerY[0] < pose.LeftHand[1] - .09 && pose.FingerY[1] < pose.RightHand[1] - .09;

    private static double Distance(double[] a, double[] b) => Math.Sqrt(a.Zip(b, (x, y) => (x - y) * (x - y)).Sum());
}
