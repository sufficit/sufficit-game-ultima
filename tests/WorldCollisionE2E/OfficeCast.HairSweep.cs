using Microsoft.Playwright;
using static BrowserTest;

internal static partial class OfficeCast
{
    private static async Task CaptureHairSweepAsync(IPage page, string directory)
    {
        Directory.CreateDirectory(directory);
        const int frameCount = 26;
        const int staticFrames = 6;
        await page.WaitForTimeoutAsync(400);
        for (var frame = 0; frame < frameCount; frame++)
        {
            // Start with a fixed camera, then dolly laterally at equal pose increments.
            // Ask for the full strand count at each position so the sequence cannot cross a detail transition.
            if (frame >= staticFrames)
            {
                var t = (frame - staticFrames + 1d) / (frameCount - staticFrames);
                await page.EvaluateAsync("x => game.probe('setPlayerPose', x, .14, 5.85)", -4.21 - .53 * t);
            }
            await page.WaitForTimeoutAsync(100);
            Check(await page.EvaluateAsync<int>("async () => (await game.castStatus())[0]?.hairStrands") == 100000,
                "The comparison stays within the full-density range throughout the camera sweep.");
            await page.ScreenshotAsync(new() { Path = Path.Combine(directory, $"frame-{frame:D3}.png") });
        }
        await page.EvaluateAsync("() => game.probe('setPlayerPose', -4.21, .14, 5.85)");
    }
}
