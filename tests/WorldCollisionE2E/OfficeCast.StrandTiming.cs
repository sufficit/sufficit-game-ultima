using Microsoft.Playwright;
using static BrowserTest;

internal static partial class OfficeCast
{
    private static async Task CheckStrandsAsync(IPage page, bool exposed)
    {
        Task<int> Count() => page.EvaluateAsync<int>("() => game.probe('castStrands')");
        Task Set(bool value) => page.EvaluateAsync("value => game.probe('castStrands', value)", value);
        Check(await Count() == 0, "The groom is hidden at the office spawn.");
        await page.EvaluateAsync("() => game.probe('setPlayerPose', -4.21, .03, 6.65)");
        await page.EvaluateAsync("() => game.cycleCameraView()");
        await page.WaitForFunctionAsync("async () => (await game.cameraState())?.view === 1");
        await WaitAsync(async () => await Count() == 100000, "One head shows its 100,000 detailed strands up close.");

        await WaitAsync(async () => await page.EvaluateAsync<bool>("async () => (await game.castStatus())[0]?.hairMotion > .0005"),
            "Graphics bends the near strands in the world wind.");
        await page.EvaluateAsync("() => game.weather.set('heavy-rain')");
        await WaitAsync(async () => await page.EvaluateAsync<bool>("async () => (await game.weather.status())?.rain > .9"),
            "The Graphics weather system registers heavy rain.");
        if (exposed)
        {
            await WaitAsync(async () => await page.EvaluateAsync<bool>("async () => (await game.castStatus())[0]?.hairWetness > .20"),
                "The exposed groom wets in the rain.");
            await page.EvaluateAsync("() => game.weather.set('clear')");
            await WaitAsync(async () => await page.EvaluateAsync<bool>("async () => (await game.castStatus())[0]?.hairWetness < .20"),
                "The exposed groom dries after rain.");
        }
        else
        {
            Check(await page.EvaluateAsync<bool>("async () => (await game.castStatus()).every(member => member.hairWetness === 0)"),
                "The office roof keeps the cast's hair dry.");
            await page.EvaluateAsync("() => game.weather.set('clear')");
        }

        if (Environment.GetEnvironmentVariable("ULTIMA_CAST_CAPTURE") is { Length: > 0 } capture)
            await page.ScreenshotAsync(new() { Path = capture });

        if (Environment.GetEnvironmentVariable("ULTIMA_CAST_TIMING") == "1")
        {
            for (var run = 1; run <= 3; run++)
            {
                foreach (var enabled in run % 2 == 0 ? new[] { true, false } : new[] { false, true })
                {
                    await Set(enabled);
                    await WaitAsync(async () => await Count() == (enabled ? 100000 : 0), "The timed scene uses the expected strand count.");
                    await Task.Delay(700);
                    var readings = await ReadAsync<System.Text.Json.JsonElement[]>(page, """
                        async () => {
                            const samples = [];
                            for (let i = 0; i < 16; i++) {
                                samples.push(await ultimaGraphicsStats());
                                await new Promise(resolve => setTimeout(resolve, 150));
                            }
                            return samples;
                        }
                        """);
                    Log(new
                    {
                        scenario = "office-cast-strands", run, enabled, adapter = readings[^1].GetProperty("adapter").GetString(),
                        draws = readings[^1].GetProperty("draws").GetInt32(), gpuMs = Summary("gpuMs"),
                        csharpMs = Summary("csharpMs"), encodeMs = Summary("encodeMs"), fps = Summary("fps"),
                    });
                    double?[] Summary(string key)
                    {
                        var values = readings.Select(reading => reading.GetProperty(key)).Where(value => value.ValueKind == System.Text.Json.JsonValueKind.Number)
                            .Select(value => value.GetDouble()).Order().ToArray();
                        return values.Length == 0 ? [null, null] : [values[values.Length / 2], values[(int)Math.Ceiling(values.Length * .95) - 1]];
                    }
                }
            }
        }

        await Set(true);
        await page.EvaluateAsync("() => game.probe('setPlayerPose', 0, .03, 5)");
        await WaitAsync(async () => await Count() == 0, "Returning to the aisle hides the strand geometry.");
        await page.EvaluateAsync("() => game.cycleCameraView()");
        await page.WaitForFunctionAsync("async () => (await game.cameraState())?.view === 2");
        await page.EvaluateAsync("() => game.cycleCameraView()");
        await page.WaitForFunctionAsync("async () => (await game.cameraState())?.view === 0");
    }
}
