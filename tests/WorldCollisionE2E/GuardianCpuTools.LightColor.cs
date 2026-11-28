using Microsoft.Playwright;
using static BrowserTest;

internal static partial class GuardianCpuTools
{
    private static async Task VerifyNamedLightColorAsync(IPage page, ILocator dialog, Func<string, Task> submit, Func<Task<Map>> readMap)
    {
        const string request = "troque a cor das luzes para verde claro";
        const int lightGreen = 0x90EE90;
        var before = (await readMap()).Placements.Where(p => p.Asset == "prop.lantern").ToArray();
        Check(before.Length == 2, "The disposable garden contains two lamps.");
        await submit(request);
        var line = dialog.Locator(".ultima-dialog__line");
        await WaitAsync(async () => await page.EvaluateAsync<int>("() => window.gardenToolTurns ?? 0") > 0 &&
            await line.InnerTextAsync() != "Pensando…", "The model returns a named-color response.", 125_000);
        var preview = await line.InnerTextAsync();
        var output = await page.EvaluateAsync<string?>("() => window.lastGardenToolOutput ?? null");
        Log(new { preview, output });
        var approve = dialog.GetByRole(AriaRole.Button, new() { Name = "Aplicar alteração", Exact = true });
        Check(preview.Contains("#90EE90", StringComparison.Ordinal) && await approve.IsVisibleAsync(),
            "The color request proposes the expected RGB value.", preview);
        Check((await readMap()).Placements.Where(p => p.Asset == "prop.lantern").SequenceEqual(before),
            "The proposal leaves both lamps unchanged.");
        await approve.ClickAsync();
        await line.GetByText("Apliquei as mudanças no jardim.", new() { Exact = false }).WaitForAsync();
        var after = (await readMap()).Placements.Where(p => p.Asset == "prop.lantern").ToArray();
        Check(after.Length == 2 && after.All(p => p.Parameters?.LightRgb == lightGreen) &&
            after.Select(p => p.Parameters?.LightIntensity).SequenceEqual(before.Select(p => p.Parameters?.LightIntensity)) &&
            after.Select(p => p.Parameters?.LightLumens).SequenceEqual(before.Select(p => p.Parameters?.LightLumens)) &&
            after.Select(p => p.Parameters?.PoleHeight).SequenceEqual(before.Select(p => p.Parameters?.PoleHeight)),
            "Both lights turn light green after confirmation and retain their height and brightness.");
        await WaitAsync(() => RenderAsync<bool>(page, """
            () => BABYLON.EngineStore.LastCreatedScene.lights.filter(light =>
                light.name.startsWith('garden-light-') && light.isEnabled() &&
                Math.abs(light.diffuse.r - 144 / 255) < 0.001 &&
                Math.abs(light.diffuse.g - 238 / 255) < 0.001 &&
                Math.abs(light.diffuse.b - 144 / 255) < 0.001).length === 2
            """), "Both rendered lights use the confirmed color.");
    }
}
