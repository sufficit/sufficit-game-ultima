using Ultima.Terrain;

// The engine keeps the lanterns and decides their light with no scene, page or graphics card.
internal static class WorldLanternLayerChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var shown = new Dictionary<string, (bool Shines, float Candela)>();
        var layer = new WorldLanternLayer<string>((drawn, shines, candela) => shown[drawn] = (shines, candela));
        var settings = new double[WorldLanterns.SettingsSize];
        // A post that lights up with somebody within 2 m.
        WorldLanterns.Settings(1.4, double.NaN, 1, double.NaN, 2, 1, settings);
        layer.Add(WorldLantern.Stone(0, 0), "stone");
        layer.Add(new WorldLantern(settings, 10, 0), "sensor");
        check("A lantern gives no light before the first frame", layer.All.Count == 2 && layer.Lit == 0 && shown.Count == 0);

        double[] far = [50, 50], near = [11, 0];
        layer.Advance(true, 10, .2f, 0, far);
        check("With nobody near, only the lantern without a sensor shines",
            shown["stone"] is { Shines: true, Candela: > 0 } && shown["sensor"] == (false, 0f) && layer.Lit == 1);
        layer.Advance(true, 10, .2f, 0, near);
        check("A lantern with a sensor shines when somebody comes near",
            shown["sensor"] is { Shines: true, Candela: > 0 } && layer.Lit == 2);
        layer.Advance(false, 10, .2f, 0, near);
        check("Every lantern goes dark when the player turns their light off",
            shown.Values.All(light => light == (false, 0f)) && layer.Lit == 0);

        shown.Clear();
        layer.Clear();
        layer.Advance(true, 10, .2f, 0, near);
        check("Lanterns that left the map are no longer shown", shown.Count == 0 && layer.All.Count == 0);
    }
}
