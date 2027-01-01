using System.Text.Json;
using Ultima.Terrain;

// A lantern decides its light with no scene or graphics card.
internal static class WorldLanternLightChecks
{
    internal static void Run(Action<string, bool> check)
    {
        double[] near = [11, 20], far = [30, 20];
        var plain = Lantern(3, 0, 1);
        check("A lantern is dark until its first moment", !plain.Shines && plain.Candela == 0);
        plain.Advance(true, 10, .3f, 0, far);
        var night = plain.Candela;
        check("A lantern without a sensor shines with nobody near", plain.Shines && Math.Abs(night - 10.5) < 1e-4);
        plain.Advance(true, 10, .3f, 1, far);
        check("By day a lantern gives the day's share of its light", plain.Shines && Math.Abs(plain.Candela - night * .3) < 1e-4);
        plain.Advance(false, 10, .3f, 0, near);
        check("Turning lantern light off darkens every lantern", !plain.Shines && plain.Candela == 0);

        var sensor = Lantern(3, 2, 1);
        sensor.Advance(true, 10, .3f, 0, far);
        var alone = sensor.Shines;
        sensor.Advance(true, 10, .3f, 0, near);
        var visited = sensor.Shines;
        sensor.Advance(true, 10, .3f, 0, far);
        check("A lantern with a sensor follows who is near it", !alone && visited && !sensor.Shines && sensor.Candela == 0);

        var off = Lantern(3, 0, 0);
        off.Advance(true, 10, .3f, 0, near);
        check("A lantern switched off stays dark", !off.Shines && off.Candela == 0);

        var stone = WorldLantern.Stone(10, 20);
        stone.Advance(true, 10, .3f, 0, far);
        check("The stone lantern always burns", stone.Shines && stone.Candela > 0);
        check("The stone lantern's light is warm", WorldLantern.StoneColour is { X: 1, Y: .72f, Z: .4f });
        Placed(check);
    }

    // What the server's map says, read with no model loaded.
    private static void Placed(Action<string, bool> check)
    {
        using var json = JsonDocument.Parse("""{"x":10,"z":20,"parameters":{"poleHeight":2,"lightRgb":65280,"activationDistance":2}}""");
        var placement = json.RootElement;
        var garden = WorldLantern.Of("prop.lantern", placement)!;
        check("A placed lantern keeps its post and colour",
            garden is { Pole: 2, Rgb: 65280, Colour: { X: 0, Y: 1, Z: 0 } });
        check("A placed lantern's light hangs inside its glass", garden.LightHeight == WorldLanternShape.GlassCenter(2));
        garden.Advance(true, 10, .3f, 0, [11, 20]);
        var near = garden.Shines;
        garden.Advance(true, 10, .3f, 0, [30, 20]);
        check("A placed lantern's sensor watches its own place", near && !garden.Shines);
        var stone = WorldLantern.Of("prop.stone-lantern", placement)!;
        check("A placed stone lantern keeps its own flame, whatever the settings say",
            stone.Colour == WorldLantern.StoneColour && stone.LightHeight == WorldLantern.StoneFlameHeight);
        check("Other placed objects give no light", WorldLantern.Of("prop.bench", placement) is null);
    }

    // A lantern at (10, 20) with the model's default output, 1.05.
    private static WorldLantern Lantern(double pole, double activation, double enabled)
    {
        Span<double> settings = stackalloc double[WorldLanterns.SettingsSize];
        WorldLanterns.Settings(pole, double.NaN, double.NaN, double.NaN, activation, enabled, settings);
        return new(settings, 10, 20);
    }
}
