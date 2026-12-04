using Microsoft.Playwright;
using static BrowserTest;

internal static partial class OfficeCast
{
    private static async Task CheckLinksAsync(IPage page)
    {
        Task<bool> Counts(int links, int titles) => page.EvaluateAsync<bool>("""
            async ([links, titles]) => {
                const stats = await ultimaGraphicsStats();
                return stats?.castLinks === links && stats?.castLinkTitles === titles;
            }
            """, new[] { links, titles });

        await page.EvaluateAsync("() => game.probe('setPlayerPose', 0, .03, 5)");
        await page.EvaluateAsync("""
            () => {
                const characters = officeCast.characters.map(member => ({ ...member, spot: 0 }));
                globalThis.castLinkFixture = { characters, exchanges: [
                    { from: 'host', to: 'desk', title: 'Old title' },
                    { from: 'host', to: 'desk', title: 'Revisar juntos' },
                    { from: 'host', to: 'host', title: 'Self' },
                    { from: 'desk', to: 'missing', title: 'Missing' }
                ] };
                game.setCast(castLinkFixture);
            }
            """);
        await WaitAsync(() => Counts(1, 0), "An assigned cast has one link for the valid pair and hides the title from afar.");
        await page.EvaluateAsync("() => game.probe('setPlayerPose', -4.21, .03, 6.65)");
        await WaitAsync(() => Counts(1, 1), "Approaching the reception reveals the exchange title.");
        var timing = Environment.GetEnvironmentVariable("ULTIMA_CAST_LINK_TIMING") == "1";
        if (timing)
        {
            await page.EvaluateAsync("() => game.cycleCameraView()");
            await page.WaitForFunctionAsync("async () => (await game.cameraState())?.view === 1");
        }
        var active = timing ? await SampleLinksAsync(page) : default;
        await page.EvaluateAsync("""
            () => game.setCast({ ...castLinkFixture, exchanges: [{ from: 'host', to: 'desk' }] })
            """);
        await WaitAsync(() => Counts(1, 0), "Removing the title keeps the link and removes the caption.");
        await page.EvaluateAsync("() => game.setCast({ ...castLinkFixture, exchanges: [] })");
        await WaitAsync(() => Counts(0, 0), "Ending the exchange removes its visual link.");
        if (timing)
        {
            var inactive = await SampleLinksAsync(page);
            Check(active.GetProperty("draws").GetInt32() > inactive.GetProperty("draws").GetInt32(),
                "The exchange adds visible draws at the fixed reception camera.");
            Log(new { scenario = "office-cast-links", inactive, active });
            foreach (var view in new[] { 2, 0 })
            {
                await page.EvaluateAsync("() => game.cycleCameraView()");
                await page.WaitForFunctionAsync("async view => (await game.cameraState())?.view === view", view);
            }
        }
        await page.EvaluateAsync("() => game.setCast({ ...officeCast, exchanges: [{ from: 'host', to: 'desk', title: 'Revisar juntos' }] })");
        await WaitAsync(() => Counts(1, 1), "Reopening the exchange recreates the link and its caption.");
        await WaitAsync(() => page.EvaluateAsync<bool>("""
            async () => {
                const desk = (await game.castStatus())?.find(actor => actor.id === 'desk');
                return desk && Math.hypot(desk.x + 6.8, desk.z + 3.52) > .35;
            }
            """), "The unassigned actor walks toward the reception while the link is active.");
        Check(await Counts(1, 1), "The link remains active while one endpoint moves.");
        await page.EvaluateAsync("() => game.setCast({ ...castLinkFixture, characters: castLinkFixture.characters.slice(0, 1) })");
        await WaitAsync(() => Counts(0, 0), "Removing an actor clears its link even if the exchange remains in the snapshot.");
        await page.EvaluateAsync("() => game.setCast(officeCast)");
        await WaitAsync(() => page.EvaluateAsync<bool>("async () => (await game.castStatus())?.length === 2"), "The original roster returns.");
    }

    private static async Task<System.Text.Json.JsonElement> SampleLinksAsync(IPage page)
    {
        await Task.Delay(650);
        return await ReadAsync<System.Text.Json.JsonElement>(page, """
            async () => {
                const samples = [];
                for (let i = 0; i < 15; i++) {
                    samples.push(await ultimaGraphicsStats());
                    await new Promise(resolve => setTimeout(resolve, 140));
                }
                const median = name => samples.map(row => row[name]).filter(Number.isFinite).sort((a, b) => a - b)[7] ?? null;
                return { adapter: samples[0].adapter, draws: median('draws'), gpuMs: median('gpuMs'), fps: median('fps') };
            }
            """);
    }
}
