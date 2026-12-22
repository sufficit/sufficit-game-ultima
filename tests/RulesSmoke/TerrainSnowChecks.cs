using Ultima.Terrain;

// The snow line follows the land in broad drifts with a ragged edge, instead of one nearly level ring
// (decisions/snow-line.md).
internal static class TerrainSnowChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var surface = new TerrainSurface();
        var palette = new TerrainPalette(surface);
        const int snow = 4;
        // The first snowy altitude on each of 36 rays 36 m from the spawn.
        var lines = new double[36];
        for (var i = 0; i < lines.Length; i++)
        {
            var (x, z) = (36 * Math.Sin(i * Math.Tau / lines.Length), 36 * Math.Cos(i * Math.Tau / lines.Length));
            var y = 4.1;
            while (y < 16 && palette.MaterialIndex(x, y, z) != snow) y += .1;
            lines[i] = y;
        }
        check("the snow line around the rim rises and falls by 2.5 to 5 m", lines.Max() - lines.Min() is >= 2.5 and <= 5);
        // Along the rim at 9.5 m: snow in places, bare ground in others, alternating.
        var snowy = 0;
        var turns = 0;
        var previous = false;
        for (var i = 0; i < 72; i++)
        {
            var (x, z) = (36 * Math.Sin(i * Math.Tau / 72), 36 * Math.Cos(i * Math.Tau / 72));
            var here = palette.MaterialIndex(x, 9.5, z) == snow;
            if (here) snowy++;
            if (i > 0 && here != previous) turns++;
            previous = here;
        }
        check("at 9.5 m the rim is snow in places and bare ground in others", snowy is >= 25 and <= 70);
        check("the snow's edge alternates along the rim", turns >= 4);
        // The valley floor stays bare, nothing is snow at 4 m and everything is from 14 m up.
        var bare = true;
        var white = true;
        for (var x = -96.0; x <= 96; x += 12)
            for (var z = -96.0; z <= 96; z += 12)
            {
                // 13.9 m is above the rule's own bound (8.5 + 2.8 + 1.6 + 0.6) and below the full-snow shortcut at 14 m.
                bare &= palette.MaterialIndex(x, 4, z) != snow;
                white &= palette.MaterialIndex(x, 13.9, z) == snow;
            }
        check("nothing is snow at 4 m and everything is snow from 13.9 m up", bare && white);
        var valley = 0;
        for (var x = -22; x <= 22; x += 2)
            for (var z = -22; z <= 22; z += 2)
            {
                if (Math.Sqrt(x * x + z * z) > 23) continue;
                if (palette.MaterialIndex(x, surface.Height(x, z), z) == snow) valley++;
            }
        check("the valley floor stays bare", valley == 0);
    }
}
