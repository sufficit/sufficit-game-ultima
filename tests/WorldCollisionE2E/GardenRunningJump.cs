using Microsoft.Playwright;
using static BrowserTest;

internal static class GardenRunningJump
{
    internal static async Task RunAsync(IBrowser browser)
    {
        await using var page = await browser.NewPageAsync();
        await page.GotoAsync(GameUrl(forceWebGl: true));
        await page.Locator("#world-hud").WaitForAsync(new() { Timeout = 90000 });
        await WaitAsync(() => ReadAsync<bool>(page, "async () => { const s = await game.models.status(); return s?.skinPreview === 'ready' && s.queue === 0; }"), "The dressed garden avatar is ready.");
        await page.Locator("#game-canvas").FocusAsync();
        await page.Keyboard.DownAsync("Shift");
        await page.Keyboard.DownAsync("w");
        try
        {
            await page.WaitForTimeoutAsync(900);
            await RenderAsync<bool>(page, """
                () => {
                    const scene = BABYLON.EngineStore.LastCreatedScene;
                    const actor = scene.getTransformNodeByName('player');
                    const rig = scene.meshes.find(m => m.material?.name === 'outfit-boots').skeleton;
                    const [left,right,armL,armR] = ['foot_l','foot_r','upperarm_l','upperarm_r'].map(n => rig.bones.find(b => b.name === n).getTransformNode());
                    const toe = ['ball_l','ball_r'].map(n => rig.bones.find(b => b.name === n).getTransformNode());
                    const rows = globalThis.jumpSamples = [];
                    let previous;
                    const origin = actor.position.clone();
                    const observer = scene.onAfterRenderObservable.add(() => {
                        const a = left.computeWorldMatrix(true).getTranslation(), b = right.computeWorldMatrix(true).getTranslation();
                        const yaw = actor.rotation.y;
                        const arms = [armL.rotationQuaternion.clone(),armR.rotationQuaternion.clone()];
                        const time = performance.now();
                        const dt = previous ? Math.max(.001,(time-previous.time)/1000) : 1;
                        const armSpeed = previous ? Math.max(...arms.map((q,i) =>
                            2*Math.acos(Math.min(1,Math.abs(BABYLON.Quaternion.Dot(q,previous.arms[i]))))/dt)) : 0;
                        const footSpeed = previous ? Math.max(BABYLON.Vector3.Distance(a,previous.a),BABYLON.Vector3.Distance(b,previous.b))/dt : 0;
                        previous = {arms,time,a,b};
                        const heading = toe.map((ball,i) => {
                            const axis = ball.computeWorldMatrix(true).getTranslation().subtract(i === 0 ? a : b);
                            return Math.atan2(axis.x*Math.cos(yaw)-axis.z*Math.sin(yaw),axis.x*Math.sin(yaw)+axis.z*Math.cos(yaw));
                        });
                        rows.push([actor.position.y-origin.y, Math.hypot(actor.position.x-origin.x,actor.position.z-origin.z),
                            (a.x-b.x)*Math.sin(yaw)+(a.z-b.z)*Math.cos(yaw), a.y-b.y,time,armSpeed,footSpeed,...heading]);
                    });
                    rows.stop = () => scene.onAfterRenderObservable.remove(observer);
                    return true;
                }
                """);
            await page.WaitForTimeoutAsync(550);
            var approach = await RenderAsync<double[][]>(page, "() => jumpSamples.slice()");
            var left = approach.Average(r => r[7]);
            var right = approach.Average(r => r[8]);
            Check(left < -.06 && right > .06 && Enumerable.Range(7, 2).All(i =>
                approach.Max(r => r[i]) - approach.Min(r => r[i]) > .035),
                "The rendered shoes open to either side and change heading through recovery.", new { left, right });
            Log(new { mode = Mode, left, right });
            await page.Keyboard.PressAsync("Space");
            await page.WaitForTimeoutAsync(1850);
            var rows = await RenderAsync<double[][]>(page, "() => { jumpSamples.stop(); return jumpSamples; }");
            var peak = rows.Max(r => r[0]);
            var crown = rows.Where(r => r[0] > peak - .1).ToArray();
            var split = crown.Average(r => Math.Abs(r[2]));
            var lift = crown.Average(r => Math.Abs(r[3]));
            var apex = Array.FindIndex(rows, r => r[0] == peak);
            var landing = Array.FindIndex(rows, apex, r => r[0] < .10);
            Check(landing > apex, "The avatar lands after the apex.");
            var leadSign = Math.Sign(rows[apex][2]);
            var rise = rows.Take(apex).Where(r => r[0] > peak * .6 && r[0] < peak * .9).ToArray();
            var fall = rows.Skip(apex).Take(landing - apex).Where(r => r[0] < peak * .5).ToArray();
            var riseLift = rise.Average(r => leadSign * r[3]);
            var fallLift = fall.Average(r => leadSign * r[3]);
            Check(riseLift > .035 && fallLift < -.025, "The drive knee rises, then its boot drops below the recovering heel before impact.", new { riseLift, fallLift });
            var recovery = rows.Skip(landing).ToArray();
            Check(crown.Length >= 3 && split > .15 && lift > .025 &&
                crown.All(r => Math.Sign(r[2]) == Math.Sign(crown[0][2])),
                "The same knee leads through the airborne stride.", new { split, lift });
            Check(recovery.Min(r => r[2]) < -.10 && recovery.Max(r => r[2]) > .10,
                "Both feet resume their alternating stride after landing.");
            var impact = rows.Skip(landing).TakeWhile(r => r[4]-rows[landing][4] < 120).ToArray();
            var shoulderSpeed = impact.Max(r => r[5]);
            var footSpeed = impact.Max(r => r[6]);
            Check(shoulderSpeed < 20, "Ground gait blends in without snapping the rendered shoulders.", shoulderSpeed);
            Log(new { shoulderSpeed, footSpeed, mode = Mode, peak, split, lift, riseLift, fallLift, travel = rows[^1][1] });
            Check(peak > .4 && rows[^1][1] > 3, "A sprinting jump crosses the garden.", rows[^1]);
        }
        finally
        {
            await page.Keyboard.UpAsync("w");
            await page.Keyboard.UpAsync("Shift");
        }
    }
}
