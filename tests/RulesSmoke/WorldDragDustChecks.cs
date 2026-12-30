using Ultima.Terrain;

// Which dust a pushed load raises is decided with no scene, page or graphics card.
internal static class WorldDragDustChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var dust = new WorldDragDust(new Random(5));
        var load = new PlayerDrag(0, 1, .5, .5, 0, []);
        var east = new WorldDrag.Point(1, 0);
        double[] Raise(bool burst, double dry, double dirt, double wind = 0) =>
            dust.Raise(load, east, burst, dry, (wind, 2 * wind), (_, _) => 2, (_, _, _) => dirt).ToArray();
        static bool All(double[] puffs, Func<double[], bool> test) => puffs.Chunk(6).All(test);

        check("Wet ground holds the dust of a load", Raise(false, .31, 1).Length == 0 && Raise(true, .31, 1).Length == 0);
        var slide = Raise(false, 1, 1);
        check("A sliding load raises two puffs on dry dirt", slide.Length == 12);
        check("Sliding dust stays behind the load and drifts back", All(slide, puff => puff[0] <= load.X + 1e-9 && puff[3] <= 1e-9));
        check("Dust starts just above the drawn ground", All(slide, puff => Math.Abs(puff[1] - 2.05) < 1e-9 && puff[4] == .22));
        var hit = Raise(true, 1, 1);
        check("A hit raises a burst of eight puffs", hit.Length == 48);
        check("The burst rises ahead of the load, faster", All(hit, puff => puff[0] >= load.X - 1e-9 && puff[3] >= -1e-9 && puff[4] == .42
            && Math.Abs(double.Hypot(puff[3], puff[5]) - .7) < 1e-9));
        check("The wind carries the dust", All(Raise(true, 1, 1, 10), puff => puff[3] >= 4.4 - 1e-9 && puff[5] >= 8.8 - .7 - 1e-9));
        var grass = 0;
        for (var i = 0; i < 200; i++) grass += Raise(true, 1, 0).Length / 6;
        check($"Grass lets less dust through ({grass} of 1600)", grass is > 480 and < 800);
    }
}
