using Microsoft.Playwright;
using static BrowserTest;

/// <summary>The garden scenario's readings of the Sufficit.Graphics scene (game.probe('placement')).</summary>
internal static partial class Garden
{
    private sealed record DrawnLight(double Height, double Output, double[] Color);
    private sealed record Drawn(bool Visible, double[] Scale, double Yaw, double? Height, double[][] Colors, DrawnLight? Light);

    private static Task<Drawn?> DrawnAsync(IPage page, string uid) =>
        ReadAsync<Drawn?>(page, "uid => game.probe('placement', uid)", uid);

    private static bool Near(double value, double expected, double tolerance = .001) => Math.Abs(value - expected) < tolerance;

    private static async Task<bool> LanternsLitAsync(IPage page, string[] ids)
    {
        foreach (var id in ids)
            if (await DrawnAsync(page, id) is not { Visible: true, Light.Output: > 0 }) return false;
        return true;
    }

    private static async Task<bool> LanternsCustomizedAsync(IPage page, string[] ids)
    {
        foreach (var id in ids)
            if (await DrawnAsync(page, id) is not { Visible: true, Light: { Output: > 1.05 and < 3 } light } ||
                !Near(light.Height, 2.57) || !Near(light.Color[0], 35 / 255d) || !Near(light.Color[2], 1)) return false;
        return true;
    }

    private static async Task<bool> PlanDrawnAsync(IPage page, string lantern, string flowers) =>
        await LanternsLitAsync(page, [lantern]) && await DrawnAsync(page, flowers) is { Visible: true };

    private static async Task<bool> PlantsCustomizedAsync(IPage page, string tree, string flowers) =>
        await DrawnAsync(page, tree) is { Height: { } height } && Near(height, 9, .01) &&
        await DrawnAsync(page, flowers) is { Colors: { Length: > 0 } colors } &&
        colors.All(color => Near(color[0], 170 / 255d) && Near(color[1], 0) && Near(color[2], 1));

    private static async Task<bool> FernsCoexistAsync(IPage page, string changed, string original) =>
        await DrawnAsync(page, changed) is { Visible: true } fern && Near(fern.Scale[0], 1) && Near(fern.Scale[1], 2) &&
        Near(fern.Scale[2], 1) && Near(fern.Yaw, 1.2) &&
        await DrawnAsync(page, original) is { Visible: true } other && Near(other.Scale[1], 1) && Near(other.Yaw, 0);
}
