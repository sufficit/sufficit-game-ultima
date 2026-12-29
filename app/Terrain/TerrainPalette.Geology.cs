namespace Ultima.Terrain;

internal sealed partial class TerrainPalette
{
    // The garden aquifer is level in world metres. Hills therefore need deeper excavations.
    internal const double GardenWaterLevel = -3.5;

    // Six doubles per entry: kind (0 water, 1 stone, 2 iron, 3 copper), x, y, z,
    // water width/depth or deposit radius/stratum. Coordinates are stable across chunk reloads.
    // A caller that already sampled the chunk passes its heights: a grid every TerrainSurface.Step with one sample of
    // border, whose points are the ones the water test reads.
    internal double[] ExcavationFeatures(int cx, int cz, double[]? heights = null)
    {
        if (!surface.HasExcavation) return [];
        var x0 = cx * TerrainSurface.Chunk - TerrainSurface.Chunk / 2;
        var z0 = cz * TerrainSurface.Chunk - TerrainSurface.Chunk / 2;
        var edits = surface.NearbyEdits(x0, z0).Where(b =>
            b.X + b.Radius >= x0 && b.X - b.Radius <= x0 + TerrainSurface.Chunk &&
            b.Z + b.Radius >= z0 && b.Z - b.Radius <= z0 + TerrainSurface.Chunk).ToArray();
        if (edits.Length == 0) return [];

        List<double> result = [];
        for (var z = z0; z < z0 + TerrainSurface.Chunk; z++)
        for (var x = x0; x < x0 + TerrainSurface.Chunk; x++)
        {
            if (!edits.Any(b => Math.Abs(b.X - x - .5) <= b.Radius + .5 &&
                                Math.Abs(b.Z - z - .5) <= b.Radius + .5)) continue;
            // Cover edited cells with a horizontal sheet. The terrain depth buffer clips the shoreline.
            if (ReachesWater(x, z))
                result.AddRange([0, x + .5, GardenWaterLevel, z + .5, 1, 1]);

            var px = x + .1 + .8 * GrassRandom(x, z, 41);
            var pz = z + .1 + .8 * GrassRandom(x, z, 42);
            var py = surface.Height(px, pz);
            var depth = surface.NaturalHeight(px, pz) - py;
            if (depth < .22) continue;
            var layer = (int)Math.Floor(depth / 1.25);
            var roll = GrassRandom(x, z, 43 + layer);
            if (roll > .30) continue;
            var kind = depth >= 2.4 && roll < .075 ? 3 : depth >= 1.25 && roll < .15 ? 2 : 1;
            result.AddRange([kind, px, py, pz, .09 + .12 * GrassRandom(x, z, 49), layer]);
        }
        return result.ToArray();

        bool ReachesWater(int x, int z)
        {
            for (var j = 0; j <= 2; j++)
            for (var i = 0; i <= 2; i++)
            {
                var px = x + i * .5;
                var pz = z + j * .5;
                if (GridHeight(px, pz) < GardenWaterLevel && surface.NaturalHeight(px, pz) > GardenWaterLevel)
                    return true;
            }
            return false;
        }

        double GridHeight(double x, double z)
        {
            if (heights is null) return surface.Height(x, z);
            var column = (int)((x - x0) / TerrainSurface.Step) + 1;
            var row = (int)((z - z0) / TerrainSurface.Step) + 1;
            return heights[row * (TerrainSurface.Cells + 3) + column];
        }
    }
}
