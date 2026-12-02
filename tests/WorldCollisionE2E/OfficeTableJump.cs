using Microsoft.Playwright;
using static BrowserTest;

internal static class OfficeTableJump
{
    private const string Position = """
        () => BABYLON.EngineStore.LastCreatedScene.getTransformNodeByName('player').position.asArray()
        """;

    internal static async Task RunAsync(IBrowser browser)
    {
        var url = new UriBuilder(GameUrl(forceWebGl: true));
        url.Path = url.Path.TrimEnd('/') + "/environments/";
        url.Query = url.Query.TrimStart('?') + "&id=office";
        await using var context = await browser.NewContextAsync(new() { ViewportSize = new() { Width = 800, Height = 600 } });
        await context.AddInitScriptAsync("""
            localStorage.setItem('ultima.posicao.v1:office:http://127.0.0.1:19999',
                JSON.stringify({ x: 6.65, z: 4.50, ry: Math.PI }));
            """);
        var page = await context.NewPageAsync();
        var errors = TrackErrors(page);
        await page.GotoAsync(url.Uri.AbsoluteUri);
        var build = await CheckBuildAsync(page);
        await WaitAsync(async () =>
            await ReadAsync<bool>(page, """
                async () => {
                    const models = await game.models.status();
                    return models?.skinPreview === 'ready' && models.queue === 0 &&
                        models.loaded.some(name => name.startsWith('character.villager v'));
                }
                """), "The avatar skin and its rig are ready for the table test.");
        await page.Locator("#game-canvas").FocusAsync();
        var start = await RenderAsync<double[]>(page, Position);
        await StandingJump.CheckLandingAsync(page);
        Check(Math.Abs(start[0] - 6.65) < .01 && Math.Abs(start[2] - 4.50) < .01, "The approach starts in front of the coffee table.", start);

        await page.Keyboard.DownAsync("s");
        try
        {
            await WaitAsync(async () => (await RenderAsync<double[]>(page, Position))[2] > 4.53,
                "Movement reaches the edge of the tabletop.", timeoutMs: 5000, intervalMs: 40);
            await page.WaitForTimeoutAsync(250);
        }
        finally { await page.Keyboard.UpAsync("s"); }
        var beforeJump = await RenderAsync<double[]>(page, Position);
        Check(beforeJump[2] is > 4.53 and < 4.62, "Walking into the tabletop still stops at the side.", beforeJump);

        await page.Keyboard.DownAsync("w");
        try
        {
            await WaitAsync(async () => (await RenderAsync<double[]>(page, Position))[2] < 3.45,
                "The player backs away to build momentum before jumping.", timeoutMs: 4000, intervalMs: 20);
        }
        finally { await page.Keyboard.UpAsync("w"); }

        await RenderAsync<bool>(page, """
            () => {
                const scene = BABYLON.EngineStore.LastCreatedScene, actor = scene.getTransformNodeByName('player');
                const skeleton = scene.meshes.find(m => m.material?.name === 'outfit-boots').skeleton;
                const joints = ['pelvis', 'calf_l', 'foot_l', 'calf_r', 'foot_r'].map(name =>
                    skeleton.bones.find(b => b.name === name).getTransformNode());
                let previous, over = false;
                const data = globalThis.tableArrival = { frames: 0, max: 0, eyeStep: 0 };
                const observer = scene.onAfterRenderObservable.add(() => {
                    const eye = scene.activeCamera.globalPosition;
                    if (data.lastEye && actor.position.z >= 4.20)
                        data.eyeStep = Math.max(data.eyeStep, BABYLON.Vector3.Distance(eye, data.lastEye));
                    (data.lastEye ??= BABYLON.Vector3.Zero()).copyFrom(eye);
                    const points = joints.map(j => j.computeWorldMatrix(true).getTranslation());
                    if (actor.position.y > .55) over = true;
                    if (over && previous && actor.position.z > 4.81 && actor.position.y < .54) {
                        data.frames++;
                        for (let i = 0; i < points.length; i++)
                            data.max = Math.max(data.max, BABYLON.Vector3.Distance(previous[i], points[i]));
                    }
                    previous = points;
                });
                data.stop = () => scene.onAfterRenderObservable.remove(observer);
                return true;
            }
            """);
        var frames = new List<double[]>();
        await page.Keyboard.DownAsync("s");
        try
        {
            await WaitAsync(async () => (await RenderAsync<double[]>(page, Position))[2] >= 3.92,
                "The player approaches the table before takeoff.", timeoutMs: 5000, intervalMs: 20);
            await page.Keyboard.PressAsync("Space");
            await WaitAsync(async () =>
            {
                frames.Add(await RenderAsync<double[]>(page, Position));
                return frames[^1][1] > .18;
            }, "The moving player leaves the ground.", timeoutMs: 3000, intervalMs: 20);
        }
        finally { await page.Keyboard.UpAsync("s"); }
        await page.Keyboard.DownAsync("d");
        try
        {
            await WaitAsync(async () =>
            {
                frames.Add(await RenderAsync<double[]>(page, Position));
                return frames[^1][2] >= 5;
            }, "Launch momentum carries the player over the table.", timeoutMs: 3500, intervalMs: 20);
        }
        finally { await page.Keyboard.UpAsync("d"); }
        Check(Math.Abs(frames[^1][0] - start[0]) < .04,
            "A sideways command during flight cannot steer the player off the approach.", frames[^1]);
        await WaitAsync(async () =>
        {
            var y = (await RenderAsync<double[]>(page, Position))[1];
            return y is > .395 and < .445;
        }, "The avatar descends to tabletop height.", timeoutMs: 4000, intervalMs: 40);
        const double tabletop = .416;
        var landed = await SettledAsync(tabletop);
        var arrival = await RenderAsync<double[]>(page, "() => { tableArrival.stop(); return [tableArrival.frames, tableArrival.max, tableArrival.eyeStep]; }");
        Log(new { mode = Mode, arrival });
        Check(arrival[0] > 2 && arrival[1] < .15, "The skinned pelvis, knees and feet arrive continuously on the tabletop.", arrival);
        Check(arrival[2] < .13, "The orbit eye moves continuously past the wall and onto the tabletop.", arrival);
        var apex = frames.Max(frame => frame[1]);
        Log(new { build, mode = Mode, start, apex, landed });
        Check(apex > tabletop + .10 && landed[2] is > 4.9 and < 5.5 &&
            landed[1] is > tabletop - .035 and < tabletop + .04,
            "The jump settles on the coffee tabletop.", new { apex, landed });

        var sole = await RenderAsync<double>(page, """
            () => {
                const scene = BABYLON.EngineStore.LastCreatedScene;
                const boots = scene.meshes.find(mesh => mesh.material?.name === 'outfit-boots');
                boots.skeleton.prepare(true);
                const vertices = boots.getPositionData(true, false);
                const matrix = boots.computeWorldMatrix(true), point = BABYLON.Vector3.Zero();
                let lowest = Infinity;
                for (let i = 0; i < vertices.length; i += 3) {
                    BABYLON.Vector3.TransformCoordinatesFromFloatsToRef(vertices[i], vertices[i+1], vertices[i+2], matrix, point);
                    lowest = Math.min(lowest, point.y);
                }
                return lowest;
            }
            """);
        Check(Math.Abs(sole - tabletop) < .025, "The rendered boots rest at the tabletop.", sole);

        // Place the already grounded avatar at the two lateral edges, preserving the
        // physics state of the jump. Measure the deformed vertices of each boot.
        foreach (var x in new[] { 5.675, 7.625 })
        {
            await RenderAsync<double>(page, "x => BABYLON.EngineStore.LastCreatedScene.getTransformNodeByName('player').position.x = x", x);
            await page.WaitForTimeoutAsync(850);
            var boots = await RenderAsync<double[]>(page, """
                () => {
                    const mesh = BABYLON.EngineStore.LastCreatedScene.meshes.find(m => m.material?.name === 'outfit-boots');
                    mesh.skeleton.prepare(true);
                    const rest = mesh.getVerticesData('position'), posed = mesh.getPositionData(true, false);
                    const point = BABYLON.Vector3.Zero(), world = mesh.computeWorldMatrix(true);
                    const soles = [Infinity, Infinity];
                    for (let i = 0; i < posed.length; i += 3) {
                        BABYLON.Vector3.TransformCoordinatesFromFloatsToRef(posed[i], posed[i+1], posed[i+2], world, point);
                        const side = rest[i] < 0 ? 0 : 1;
                        soles[side] = Math.min(soles[side], point.y);
                    }
                    return soles;
                }
                """);
            Log(new { x, boots });
            Check(Math.Abs(Math.Min(boots[0], boots[1]) - tabletop) < .035 &&
                (x < landed[0] ? boots[1] - boots[0] : boots[0] - boots[1]) > .04, "Exactly one rendered sole bears weight at the edge.", boots);
        }
        await RenderAsync<double>(page, "x => BABYLON.EngineStore.LastCreatedScene.getTransformNodeByName('player').position.x = x", landed[0]);
        await SettledAsync(tabletop);

        await page.Keyboard.PressAsync("Space");
        var secondApex = landed[1];
        await WaitAsync(async () =>
        {
            secondApex = Math.Max(secondApex, (await RenderAsync<double[]>(page, Position))[1]);
            return secondApex > landed[1] + .45;
        }, "The second jump rises from the tabletop.", timeoutMs: 4000, intervalMs: 25);
        await WaitAsync(async () =>
        {
            var y = (await RenderAsync<double[]>(page, Position))[1];
            secondApex = Math.Max(secondApex, y);
            return Math.Abs(y - landed[1]) < .015;
        }, "The second jump descends to the tabletop.", timeoutMs: 4000, intervalMs: 25);
        var secondLanding = await SettledAsync(tabletop);
        Check(secondApex > landed[1] + .45 && Math.Abs(secondLanding[1] - landed[1]) < .02,
            "The avatar can jump again from the tabletop and land at the same height.", new { secondApex, secondLanding });

        // Measure rendered knee and ankle displacement relative to the actor during descent.
        await RenderAsync<bool>(page, """
            () => {
                const scene = BABYLON.EngineStore.LastCreatedScene;
                const actor = scene.getTransformNodeByName('player');
                const boots = scene.meshes.find(m => m.material?.name === 'outfit-boots');
                const rig = boots.skeleton;
                const joints = ['calf_l', 'foot_l', 'calf_r', 'foot_r'].map(name =>
                    rig.bones.find(bone => bone.name === name).getTransformNode());
                const sample = globalThis.tableExit = { maxDelta: 0, frames: 0, contactFrames: 0, slip: 0 };
                let contactAt;
                const contacts = [null, null], rest = boots.getVerticesData('position');
                const point = BABYLON.Vector3.Zero();
                let previous;
                scene.onAfterRenderObservable.add(() => {
                    const inverse = actor.computeWorldMatrix(true).clone().invert();
                    const points = joints.map(j => BABYLON.Vector3.TransformCoordinates(
                        j.computeWorldMatrix(true).getTranslation(), inverse));
                    if (previous && actor.position.y < .415 && actor.position.y > .07) {
                        sample.frames++;
                        for (let i = 0; i < points.length; i++)
                            sample.maxDelta = Math.max(sample.maxDelta, BABYLON.Vector3.Distance(previous[i], points[i]));
                    }
                    if (actor.position.y < .10 && (contactAt === undefined || performance.now() - contactAt < 180)) {
                        const positions = boots.getPositionData(true, false), world = boots.computeWorldMatrix(true);
                        const read = i => BABYLON.Vector3.TransformCoordinatesFromFloatsToRef(
                            positions[i], positions[i+1], positions[i+2], world, point);
                        const lowest = [Infinity, Infinity], vertex = [-1, -1];
                        for (let i = 0; i < positions.length; i += 3) {
                            read(i);
                            const side = rest[i] < 0 ? 0 : 1;
                            if (point.y < lowest[side]) { lowest[side] = point.y; vertex[side] = i; }
                        }
                        for (let side = 0; side < 2; side++) {
                            const saved = contacts[side];
                            if (saved) {
                                read(saved.index);
                                if (point.y <= .015) {
                                    sample.contactFrames++;
                                    sample.slip = Math.max(sample.slip, Math.hypot(point.x-saved.x,point.z-saved.z));
                                    continue;
                                }
                                contacts[side] = null;
                            }
                            if (lowest[side] <= .008) {
                                read(vertex[side]);
                                contacts[side] = { index: vertex[side], x: point.x, z: point.z };
                                contactAt ??= performance.now();
                            }
                        }
                    }
                    previous = points;
                });
                return true;
            }
            """);
        double[] drop = [], below = [];
        await page.Keyboard.DownAsync("w");
        try
        {
            await WaitAsync(async () =>
            {
                drop = await RenderAsync<double[]>(page, Position);
                return drop[1] < tabletop - .025 &&
                    await ReadAsync<bool>(page, "async () => (await game.balance.state()).airborne");
            }, "The player begins falling after walking off the table.", timeoutMs: 3500, intervalMs: 10);
        }
        finally { await page.Keyboard.UpAsync("w"); }
        await page.Keyboard.DownAsync("d");
        try
        {
            await WaitAsync(async () =>
            {
                below = await RenderAsync<double[]>(page, Position);
                return below[1] < .17;
            }, "The player continues falling after a lateral command.", timeoutMs: 3500, intervalMs: 10);
        }
        finally { await page.Keyboard.UpAsync("d"); }
        Check(Math.Abs(below[0] - drop[0]) < .04 && below[2] < drop[2] - .05,
            "A lateral command cannot redirect a fall already in progress.", new { drop, below });
        await WaitAsync(async () => Math.Abs((await RenderAsync<double[]>(page, Position))[1] - start[1]) < .025,
            "The avatar settles at ground height after leaving the table.", timeoutMs: 4000, intervalMs: 30);
        var floor = await SettledAsync(start[1]);
        Check(Math.Abs(floor[1] - start[1]) < .025 && errors.IsEmpty, "The player returns to floor height.", new { floor, errors });
        var exit = await RenderAsync<double[]>(page, "() => [tableExit.frames, tableExit.maxDelta, tableExit.contactFrames, tableExit.slip]");
        Log(new { build, mode = Mode, secondApex, secondLanding, sole, floor, exit });
        Check(exit[0] > 0 && exit[1] < .18, "Knees and ankles remain continuous while descending the table.", exit);

        Check(exit[2] >= 2 && exit[3] < .035, "Grounded boot contact patches hold their world positions through touchdown.", exit);

        // The knees flex after touchdown and lower the root for a moment.
        // Sample the height once it stops changing.
        async Task<double[]> SettledAsync(double support)
        {
            double[] pose = [];
            await WaitAsync(async () =>
            {
                var before = await RenderAsync<double[]>(page, Position);
                await page.WaitForTimeoutAsync(150);
                pose = await RenderAsync<double[]>(page, Position);
                return Math.Abs(pose[1] - before[1]) < .001 && Math.Abs(pose[1] - support) < .018;
            }, "The avatar settles after landing.", timeoutMs: 6000, intervalMs: 30);
            return pose;
        }
    }
}
