using Microsoft.Playwright;
using static BrowserTest;

internal static class StandingJump
{
    internal static async Task CheckLandingAsync(IPage page)
    {
        await RenderAsync<bool>(page, """
            () => {
                const scene = BABYLON.EngineStore.LastCreatedScene;
                const player = scene.getTransformNodeByName('player');
                const skeleton = scene.meshes.find(m => m.material?.name === 'outfit-boots').skeleton;
                const nodes = ['foot_l','foot_r','calf_l','calf_r'].map(name =>
                    skeleton.bones.find(b => b.name === name).getTransformNode());
                const rows = globalThis.standingJump = [];
                const floor = player.position.y;
                let rose = false;
                const observer = scene.onAfterRenderObservable.add(() => {
                    const [l,r,kl,kr] = nodes.map(n => n.computeWorldMatrix(true).getTranslation());
                    const y = player.position.y - floor;
                    rows.push([y, Math.hypot(l.x-r.x,l.z-r.z), Math.hypot(kl.x-kr.x,kl.z-kr.z)]);
                    if (y > .25) rose = true;
                    if (rose && y < -.02) rows.landed = true;
                });
                rows.stop = () => scene.onAfterRenderObservable.remove(observer);
                return true;
            }
            """);
        await page.Keyboard.PressAsync("Space");
        await WaitAsync(async () => await RenderAsync<bool>(page, "() => !!standingJump.landed"),
            "The stationary jump returns to the floor.", timeoutMs: 5000, intervalMs: 30);
        var frames = await RenderAsync<double[][]>(page, "() => { standingJump.stop(); return standingJump; }");
        var rest = frames[0][1];
        var apex = frames.Max(row => row[0]);
        var peak = Array.FindIndex(frames, f => f[0] == apex);
        var descent = frames.Skip(peak).ToArray();
        var widest = descent.Max(row => row[1]);
        var nearFloor = descent.First(row => row[0] <= .065);
        var middle = descent.Count(row => row[1] > rest + .015 && row[1] < widest - .015);
        var largestChange = descent.Zip(descent.Skip(1), (a, b) => Math.Abs(a[1] - b[1])).Max();
        Log(new { mode = Mode, rest, widest, nearFloor, middle, largestChange });
        Check(widest > rest + .045 && middle >= 2 && largestChange < .035 &&
            Math.Abs(nearFloor[1] - rest) < .018 && Math.Abs(descent[^1][1] - rest) < .008,
            "Boots spread in flight and gather progressively before bearing weight.", new { rest, widest, middle, largestChange, nearFloor });
    }
}
