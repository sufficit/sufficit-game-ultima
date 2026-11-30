using Ultima.Terrain;

internal static class WorldWaterFlowChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var ground = new TerrainSurface(flatHeight: 0);
        check("A flat painted water surface has no channel current", WorldWaterFlow.At(ground, 0, 0, 2) == (0, 0));

        ground.SetEdits([0, 2, 0, 5, 1, 0, 0, 2, 5, 1]);
        var downhill = WorldWaterFlow.At(ground, 0, 0, 2);
        check("Water flows away from higher east and north ground",
            downhill.East < -.05 && downhill.North < -.05);

        ground.SetEdits([0, -2, 0, 5, 1, 0, 0, -2, 5, 1]);
        var reversed = WorldWaterFlow.At(ground, 0, 0, 2);
        check("Water turns when the slope reverses",
            Math.Abs(reversed.East + downhill.East) < 1e-9 && Math.Abs(reversed.North + downhill.North) < 1e-9);
    }
}
