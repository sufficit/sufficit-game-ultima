using Microsoft.Playwright;
using static BrowserTest;

internal static partial class GuardianCpuTools
{
    private static async Task VerifyNamedLightColorAsync(IPage page, ILocator dialog, Func<string, Task> submit, Func<Task<Map>> readMap)
    {
        await VerifyColorAsync("troque a cor das luzes para verde claro", 0x90EE90);
        if (Environment.GetEnvironmentVariable("ULTIMA_GUARDIAN_COLOR_FOLLOWUP") == "1")
            await VerifyColorAsync("mudei de ideia, deixe as luzes azuis", 0x0000FF);

        async Task VerifyColorAsync(string request, int expectedColor)
        {
            var before = (await readMap()).Placements.Where(p => p.Asset == "prop.lantern").ToArray();
            Check(before.Length == 2, "The disposable garden contains two lamps.");
            var priorTurns = await page.EvaluateAsync<int>("() => window.gardenToolTurns ?? 0");
            var clock = System.Diagnostics.Stopwatch.StartNew();
            await submit(request);
            var line = dialog.Locator(".ultima-dialog__line");
            await WaitAsync(async () => await page.EvaluateAsync<int>("() => window.gardenToolTurns ?? 0") > priorTurns &&
                await line.InnerTextAsync() != "Pensando…", "The model returns a named-color response.", 125_000);
            var preview = await line.InnerTextAsync();
            var output = await page.EvaluateAsync<string?>("() => window.lastGardenToolOutput ?? null");
            var hex = $"#{expectedColor:X6}";
            Log(new { request, expected = hex, preview, output, latencyMs = clock.ElapsedMilliseconds });
            var approve = dialog.GetByRole(AriaRole.Button, new() { Name = "Aplicar alteração", Exact = true });
            Check((await readMap()).Placements.Where(p => p.Asset == "prop.lantern").SequenceEqual(before),
                "The model response leaves both lamps unchanged before approval.");
            Check(preview.Contains(hex, StringComparison.Ordinal) && await approve.IsVisibleAsync(),
                "The color request proposes the expected RGB value.", preview);
            await approve.ClickAsync();
            await line.GetByText("Apliquei as mudanças no jardim.", new() { Exact = false }).WaitForAsync();
            var after = (await readMap()).Placements.Where(p => p.Asset == "prop.lantern").ToArray();
            Check(after.Length == 2 && after.All(p => p.Parameters?.LightRgb == expectedColor) &&
                after.Select(p => p.Parameters?.LightIntensity).SequenceEqual(before.Select(p => p.Parameters?.LightIntensity)) &&
                after.Select(p => p.Parameters?.LightLumens).SequenceEqual(before.Select(p => p.Parameters?.LightLumens)) &&
                after.Select(p => p.Parameters?.PoleHeight).SequenceEqual(before.Select(p => p.Parameters?.PoleHeight)),
                "Both lights change to the proposed color after confirmation and retain their height and brightness.");
            var renderer = MainThread ? null : page.Workers.Single(worker =>
                new Uri(worker.Url).AbsolutePath.EndsWith("/js/game-worker.js", StringComparison.Ordinal));
            int[] rgb = [expectedColor >> 16, (expectedColor >> 8) & 255, expectedColor & 255];
            await WaitAsync(() => ReadAsync<bool>(page, """
                rgb => BABYLON.EngineStore.LastCreatedScene.lights.filter(light =>
                    light.name.startsWith('garden-light-') && light.isEnabled() &&
                    Math.abs(light.diffuse.r - rgb[0] / 255) < 0.001 &&
                    Math.abs(light.diffuse.g - rgb[1] / 255) < 0.001 &&
                    Math.abs(light.diffuse.b - rgb[2] / 255) < 0.001).length === 2
                """, rgb, renderer), "Both rendered lights use the confirmed color.");
            Log(new { request, applied = hex, lamps = after.Length });
        }
    }
}
