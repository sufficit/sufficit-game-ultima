using Microsoft.Playwright;
using static BrowserTest;

internal static partial class OfficeCast
{
    private static async Task CheckHairColorAsync(IPage page)
    {
        var capture = Environment.GetEnvironmentVariable("ULTIMA_CAST_HAIR_COMPARISON");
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
            if (!string.IsNullOrEmpty(capture) && tint == 0x9e5130)
            {
                // Cast status is sampled before the worker submits the rendered frame.
                await page.WaitForTimeoutAsync(500);
                await page.ScreenshotAsync(new() { Path = capture });
            }
        }
    }
}
