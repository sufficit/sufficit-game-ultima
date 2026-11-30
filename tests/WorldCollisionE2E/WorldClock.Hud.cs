using Microsoft.Playwright;
using static BrowserTest;

internal sealed partial class WorldClock
{
    private sealed record HudReadings(string Sun, string Wind, string Range, bool Hidden, int Painted);

    // The engine (WorldHud) produces the HUD readings and the radar tile; the page only draws them.
    private static async Task CheckHudAsync(IPage page)
    {
        const string read = """
            () => {
                const hud = document.getElementById('world-hud');
                const text = key => hud?.querySelector(`[data-hud="${key}"]`)?.textContent ?? '';
                const canvas = hud?.querySelector('canvas');
                const pixels = canvas ? canvas.getContext('2d').getImageData(0, 0, canvas.width, canvas.height).data : [];
                let painted = 0;
                for (let i = 3; i < pixels.length; i += 4) if (pixels[i] > 0) painted++;
                return { sun: text('sun'), wind: text('wind'), range: text('range'), hidden: !hud || hud.hidden, painted };
            }
            """;
        HudReadings? hud = null;
        await WaitAsync(async () => (hud = await ReadAsync<HudReadings>(page, read)) is { Hidden: false, Painted: > 1000 },
            "HUD do mundo desenhado");
        Check(System.Text.RegularExpressions.Regex.IsMatch(hud!.Sun, @"^(N|NE|L|SE|S|SO|O|NO) \+\d{2}°$"),
            "o HUD mostra o rumo e a altura do Sol alto", hud);
        Check(System.Text.RegularExpressions.Regex.IsMatch(hud.Wind, @"^(Calmo|\d+,\d m/s (N|NE|L|SE|S|SO|O|NO))$"),
            "o HUD mostra o vento com ponto cardeal", hud);
        Check(hud.Range == "↔ 72 m", "o radar do jardim cobre 72 m", hud);
    }
}
