using Microsoft.Playwright;
using static BrowserTest;

internal static partial class OfficeCast
{
    private static async Task CheckHairColorAsync(IPage page)
    {
        var capture = Environment.GetEnvironmentVariable("ULTIMA_CAST_HAIR_COMPARISON");
        var motion = GraphicsRenderer ? Environment.GetEnvironmentVariable("ULTIMA_CAST_HAIR_SWEEP") : null;
        if (!GraphicsRenderer || !string.IsNullOrEmpty(capture))
        {
            await page.EvaluateAsync("() => game.probe('setPlayerPose', -4.21, .14, 5.85)");
            if (!GraphicsRenderer) await page.EvaluateAsync("() => game.cycleCameraView()");
        }
        foreach (var tint in new[] { 0x9e5130, 0x5b3924 })
        {
            var oil = tint == 0x9e5130 ? .25 : .26;
            await page.EvaluateAsync("""
                ({ hairColor, oil }) => {
                    const [host, desk] = officeCast.characters;
                    game.setCast({ characters: [{ ...host, profile: { ...host.profile, hairColor,
                        hairPattern: 'coily', hairOil: oil, hairDryness: .20, hairDiameter: 78 } }, desk] });
                }
                """, new { hairColor = tint, oil });
            await WaitAsync(async () => await page.EvaluateAsync<bool>("""
                async ({ tint, oil, graphics }) => {
                    const [host] = await game.castStatus();
                    return host?.hairStrands === 100000 &&
                        (graphics ? host.hairPattern === "coily" && Math.abs(host.hairOil - oil) < .001 &&
                            castToWorker.characters[0].profile.hairColor === tint : host.hairColor === tint);
                }
                """, new { tint, oil, graphics = GraphicsRenderer }), "The explicit tint overrides the portrait on live groom updates.");
            if (!string.IsNullOrEmpty(capture) && tint == (motion is null ? 0x9e5130 : 0x5b3924))
            {
                // Cast status is sampled before the worker submits the rendered frame.
                await page.WaitForTimeoutAsync(500);
                await page.ScreenshotAsync(new() { Path = capture });
                if (GraphicsRenderer)
                {
                    var timings = await page.EvaluateAsync<double[]>("""
                        async () => {
                            const gpu = [];
                            for (let i = 0; i < 12; i++) {
                                const stats = await ultimaGraphicsStats();
                                if (typeof stats?.gpuMs === 'number') gpu.push(stats.gpuMs);
                                await new Promise(resolve => setTimeout(resolve, 120));
                            }
                            return gpu.sort((a, b) => a - b);
                        }
                        """);
                    if (timings.Length > 0) Log(new { capture, medianGpuMs = timings[timings.Length / 2] });
                    await page.EvaluateAsync("() => game.probe('setPlayerPose', -4.74, .14, 5.82)");
                    await page.WaitForTimeoutAsync(500);
                    var angle = Path.Combine(Path.GetDirectoryName(capture) ?? "",
                        Path.GetFileNameWithoutExtension(capture) + "-oblique" + Path.GetExtension(capture));
                    await page.ScreenshotAsync(new() { Path = angle });
                    await page.EvaluateAsync("() => game.probe('setPlayerPose', -4.21, .14, 5.85)");
                    if (motion is not null) await CaptureHairSweepAsync(page, motion);
                }
            }
        }
    }
}
