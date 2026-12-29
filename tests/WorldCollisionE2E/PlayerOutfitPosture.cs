using Microsoft.Playwright;
using static BrowserTest;

internal static partial class PlayerOutfitPosture
{
    private const string Sample = """
        () => {
            const scene = BABYLON.EngineStore.LastCreatedScene;
            const player = scene.getTransformNodeByName('player');
            const skin = scene.getTransformNodeByName('innerscene-player-preview');
            const rig = scene.skeletons.find(skeleton => skeleton.bones.length === 53);
            const joint = name => rig.bones.find(bone => bone.name === name).getTransformNode();
            const head = joint('head').computeWorldMatrix(true).getTranslation();
            const pelvis = joint('pelvis').computeWorldMatrix(true).getTranslation();
            return { x: player.position.x, y: player.position.y, z: player.position.z, pitch: skin.rotation.x,
                headY: head.y, pelvisY: pelvis.y,
                pelvisOffset: Math.hypot(pelvis.x - player.position.x, pelvis.z - player.position.z) };
        }
        """;

    private const string RestingSurfaceGaps = """
        () => {
            const scene = BABYLON.EngineStore.LastCreatedScene;
            const actor = scene.getTransformNodeByName('player');
            const rig = scene.skeletons.find(skeleton => skeleton.bones.length === 53);
            const inverse = actor.computeWorldMatrix(true).clone().invert();
            const point = new BABYLON.Vector3();
            const gaps = Object.fromEntries(['head', 'back', 'hips', 'leftHand', 'rightHand', 'leftHeel', 'rightHeel']
                .map(name => [name, Infinity]));
            const consider = (name, y) => gaps[name] = Math.min(gaps[name], y + .03);
            rig.prepare(true);
            for (const mesh of scene.meshes.filter(mesh => mesh.skeleton === rig)) {
                const positions = mesh.getPositionData(true, true);
                const toActor = mesh.computeWorldMatrix(true).multiply(inverse);
                for (const i of new Set(mesh.getIndices())) {
                    BABYLON.Vector3.TransformCoordinatesFromFloatsToRef(
                        positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2], toActor, point);
                    const { x, y, z } = point;
                    if (z < -.57) consider('head', y);
                    if (Math.abs(x) < .17 && z > -.48 && z < -.28) consider('back', y);
                    if (Math.abs(x) < .17 && Math.abs(z) < .14) consider('hips', y);
                    if (z > -.09 && z < .19 && x < -.25) consider('leftHand', y);
                    if (z > -.09 && z < .19 && x > .25) consider('rightHand', y);
                    if (z > .77) consider(x < 0 ? 'leftHeel' : 'rightHeel', y);
                }
            }
            return gaps;
        }
        """;

    internal static async Task RunAsync(IBrowser browser)
    {
        await using var context = await browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 800, Height = 600 }
        });
        await context.AddInitScriptAsync("""
            if (location.origin !== 'null' && !localStorage.getItem('ultima-player-uuid')) {
                localStorage.setItem('ultima-player-uuid', '00000000-d764-49ea-839c-5416eac532ec');
            }
            """);
        var page = await context.NewPageAsync();
        var errors = TrackErrors(page);
        await LightenSceneAsync(page);
        await page.GotoAsync(GameUrl(forceWebGl: !GraphicsRenderer));
        var build = await CheckBuildAsync(page);
        var outfit = await WaitForOutfitAsync(page);
        Check(outfit.Length == 4 && outfit.Take(3).All(color => color is > 0 and <= 0xffffff), "The default avatar has three outfit pieces.", outfit);
        var layers = GraphicsRenderer ? await ReadAsync<Dictionary<string, OutfitLayer>>(page, "() => game.probe('outfitLayers')")
            : await RenderAsync<Dictionary<string, OutfitLayer>>(page, """
            () => {
                const scene = BABYLON.EngineStore.LastCreatedScene;
                const skeleton = scene.skeletons.find(rig => rig.bones.length === 53);
                const layers = scene.meshes.filter(mesh => mesh.skeleton === skeleton);
                const body = layers.find(mesh => mesh.material?.name === 'avatar-skin');
                return Object.fromEntries(layers.map(mesh => [mesh.material.name, {
                    indices: mesh.getTotalIndices(),
                    sameGeometry: mesh.geometry === body.geometry,
                    opaque: !mesh.material.needAlphaBlending() && !mesh.material.needAlphaTesting(),
                    morph: mesh.morphTargetManager?.getTarget(0)?.name ?? ''
                }]));
            }
            """);
        var garmentNames = new[] { "outfit-shirt", "outfit-trousers", "outfit-boots" };
        // The body keeps every triangle except the 10,081 on the leg and toe bones, under trousers and boots.
        Check(layers.TryGetValue("avatar-skin", out var body) && body is { Indices: 65_757, Opaque: true } &&
            garmentNames.All(name => layers.TryGetValue(name, out var layer) && layer is { SameGeometry: false, Opaque: true }),
            "Opaque garments have independent geometry over the complete player skin.", layers);
        Check(garmentNames.Take(2).All(name => layers[name].Morph == "fabric-drape"),
            "The shirt and trousers have independent cloth deformation targets.", layers);
        await CheckShirtSeamsAsync(page);
        Check(outfit[3] == 1 && await (GraphicsRenderer ? ReadAsync<bool>(page, "async () => (await game.probe('outfitPose')).scarf") : RenderAsync<bool>(page, """
            () => !!BABYLON.EngineStore.LastCreatedScene.getMeshByName('outfit-scarf-tail')
            """)), "The seeded scarf was attached.");
        if (GraphicsRenderer) await page.Locator("#game-canvas").FocusAsync();
        var idle = await SampleAsync(page);

        var drape = await DrapeAsync(page);
        await page.EvaluateAsync("() => game.weather.set('heavy-rain')");
        await WaitAsync(async () => (await DrapeAsync(page))
            .Zip(drape, (current, rest) => current - rest).Count(change => change > .05) == 2,
            "Both fabric layers should move under airflow.");
        await page.EvaluateAsync("() => game.weather.set('clear')");

        var (apex, fabricJump) = GraphicsRenderer ? await StepJumpAsync(page, idle) : await WatchJumpAsync(page, idle);
        Check(apex - idle.Y > .34 && apex - idle.Y < .8, "Space starts a bounded jump.", new { idle, apex });
        Check(fabricJump.Length == 2 && fabricJump.All(peak => peak[0] > .23 && peak[1] > .27),
            "Both garment layers drop during takeoff and lift during descent.", fabricJump);

        await page.Keyboard.PressAsync("c");
        await WaitAsync(async () => (await SampleAsync(page)).HeadY < idle.HeadY - .16, "The player did not crouch.");
        await page.Keyboard.PressAsync("x");
        await WaitAsync(async () => (await SampleAsync(page)).Pitch > 1.45, "The player did not lower into a crawl.");
        var crawl = await SampleAsync(page);
        await page.Keyboard.DownAsync("w");
        try
        {
            await WaitAsync(async () => Distance(crawl, await SampleAsync(page)) > .12,
                "The player did not move while crawling.", timeoutMs: 6000);
        }
        finally { await page.Keyboard.UpAsync("w"); }
        var crawled = await SampleAsync(page);

        await page.Keyboard.PressAsync("z");
        await WaitAsync(async () => (await SampleAsync(page)).Pitch < -1.55, "The player did not roll onto their back.");
        var lying = await SampleAsync(page);
        await MoveAsync(page);
        Check(Distance(lying, await SampleAsync(page)) < .02, "The player lies in place.");
        Check(lying.PelvisOffset < .15 && lying.HeadY < idle.HeadY - 1 &&
            Math.Abs(lying.HeadY - lying.PelvisY) < .25,
            "The supine pose stays centered and low.", new { idle, lying });

        var gaps = await (GraphicsRenderer
            ? ReadAsync<Dictionary<string, double?>>(page, "() => game.probe('restingGaps')")
            : RenderAsync<Dictionary<string, double?>>(page, RestingSurfaceGaps));
        Check(gaps.Count == 7 && gaps.Values.All(gap => gap is > -.025 and < .045),
            "The skull, back, pelvis, hands and heels stay close to the floor.", gaps);

        await page.Keyboard.PressAsync("f");
        await WaitAsync(async () => (await SampleAsync(page)) is { Pitch: < .1 } sitting && sitting.HeadY < idle.HeadY - .40,
            "The player did not sit.");
        var seated = await SampleAsync(page);
        await MoveAsync(page);
        Check(Distance(seated, await SampleAsync(page)) < .02, "The seated player stays in place.");
        await page.Keyboard.PressAsync("f");
        await WaitAsync(async () => (await SampleAsync(page)).HeadY > idle.HeadY - .08, "The player did not stand up.");

        await page.ReloadAsync();
        var restoredOutfit = await WaitForOutfitAsync(page);
        Check(outfit.SequenceEqual(restoredOutfit), "The same identity keeps its outfit after reload.");
        Check(errors.IsEmpty, "Browser errors during outfit and posture checks.", errors);
        Log(new { build, mode = Mode, outfit, jumpHeight = apex - idle.Y, crawlDistance = Distance(crawl, crawled), lying, gaps });
    }

    private static async Task<(double Apex, double[][] Fabric)> WatchJumpAsync(IPage page, Pose idle)
    {
        await RenderAsync<bool>(page, CaptureJumpFabric);
        await page.Keyboard.PressAsync("Space");
        var apex = idle.Y;
        for (var i = 0; i < 14; i++)
        {
            await page.WaitForTimeoutAsync(52);
            apex = Math.Max(apex, (await SampleAsync(page)).Y);
        }
        // The crouch command is ignored during the jump. Wait for the actual
        // ground height, rather than accepting the last few centimetres of descent.
        await WaitAsync(async () => Math.Abs((await SampleAsync(page)).Y - idle.Y) < .002, "The jump did not land.");
        await page.WaitForTimeoutAsync(80);
        var fabricJump = await RenderAsync<double[][]>(page, """
            () => {
                const scene = BABYLON.EngineStore.LastCreatedScene;
                scene.onAfterRenderObservable.remove(scene.clothJumpObserver);
                return scene.clothJumpPeaks;
            }
            """);
        return (apex, fabricJump);
    }

    // The Graphics scene plays the jump at fixed 1/60 s frames, so its peaks do not depend on the drawing speed.
    private static async Task<(double Apex, double[][] Fabric)> StepJumpAsync(IPage page, Pose idle)
    {
        const string Frame = """
            async () => {
                await game.probe('step', 1);
                const pose = await game.probe('outfitPose');
                return [pose.y, ...pose.fabric.flatMap(weights => [weights[6], weights[5]])];
            }
            """;
        await ReadAsync<double[]>(page, Frame);
        await page.Keyboard.PressAsync("Space");
        var (apex, last) = (idle.Y, idle.Y);
        double[][] peaks = [[0, 0], [0, 0]];
        for (var frame = 0; frame < 120; frame++)
        {
            var sample = await ReadAsync<double[]>(page, Frame);
            (apex, last) = (Math.Max(apex, sample[0]), sample[0]);
            for (var i = 0; i < 4; i++) peaks[i / 2][i % 2] = Math.Max(peaks[i / 2][i % 2], sample[i + 1]);
        }
        await ReadAsync<bool>(page, "() => game.probe('step', 0)");
        Check(Math.Abs(last - idle.Y) < .002, "The jump did not land.", new { idle, apex, last });
        return (apex, peaks);
    }

    private const string CaptureJumpFabric = """
        () => {
            const scene = BABYLON.EngineStore.LastCreatedScene;
            const layers = scene.meshes.filter(mesh => ['outfit-shirt', 'outfit-trousers'].includes(mesh.material?.name))
                .map(mesh => mesh.morphTargetManager);
            scene.clothJumpPeaks = layers.map(() => [0, 0]);
            scene.clothJumpObserver = scene.onAfterRenderObservable.add(() => {
                layers.forEach((layer, index) => {
                    const peaks = scene.clothJumpPeaks[index];
                    peaks[0] = Math.max(peaks[0], layer.getTarget(6).influence);
                    peaks[1] = Math.max(peaks[1], layer.getTarget(5).influence);
                });
            });
            return true;
        }
        """;

    private static async Task<int[]> WaitForOutfitAsync(IPage page)
    {
        await WaitAsync(async () => await ReadAsync<string?>(page,
            "async () => (await globalThis.game?.models?.status())?.skinPreview") == "ready", "The default humanoid did not load.");
        return await ReadAsync<int[]>(page, "async () => (await game.models.status()).outfit");
    }

    private static Task<Pose> SampleAsync(IPage page) => GraphicsRenderer
        ? ReadAsync<Pose>(page, "() => game.probe('outfitPose')") : RenderAsync<Pose>(page, Sample);

    private static Task<double[]> DrapeAsync(IPage page) => GraphicsRenderer
        ? ReadAsync<double[]>(page, """
            async () => (await game.probe('outfitPose')).fabric.map(weights => [0, 2, 3, 4].reduce((sum, i) => sum + weights[i], 0))
            """)
        : RenderAsync<double[]>(page, DrapeInfluences);

    private static double Distance(Pose left, Pose right) => double.Hypot(left.X - right.X, left.Z - right.Z);

    private static async Task MoveAsync(IPage page)
    {
        await page.Keyboard.DownAsync("w");
        await page.WaitForTimeoutAsync(550);
        await page.Keyboard.UpAsync("w");
        await page.WaitForTimeoutAsync(300);
    }

    private const string DrapeInfluences = """
        () => BABYLON.EngineStore.LastCreatedScene.meshes
            .filter(mesh => ['outfit-shirt', 'outfit-trousers'].includes(mesh.material?.name))
            .map(mesh => [0, 2, 3, 4].reduce((sum, index) =>
                sum + mesh.morphTargetManager.getTarget(index).influence, 0))
        """;

}
