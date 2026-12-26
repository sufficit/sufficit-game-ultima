using Ultima.Terrain;

internal static class TerrainGroundSplatChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // Four texels: bare, full grass, full dirt over grass, half grass.
        const int samples = 2, plane = samples * samples * 4;
        var planes = new byte[plane * 3];
        byte[] grass = [0, 255, 255, 128], dirt = [0, 0, 255, 0];
        for (var i = 0; i < 4; i++) (planes[plane + i * 4 + 3], planes[2 * plane + i * 4 + 3]) = (grass[i], dirt[i]);

        var plain = TerrainGroundSplat.Weights(planes, samples, lawn: false);
        check("Bare ground keeps the palette and full masks show their tile", plain.AsSpan(0, 12).SequenceEqual(
            (ReadOnlySpan<byte>)[255, 0, 0, 0, 0, 255, 0, 0, 0, 0, 255, 0]));
        check("A half mask mixes the palette and the tile", plain[12] == 127 && plain[13] == 128);

        planes[2 * plane + 3] = 128;
        var path = TerrainGroundSplat.Weights(planes, samples, lawn: false);
        check("A half dirt mask shows mostly stones, as in the Babylon.js game", path[2] is > 205 and < 218 && path[0] + path[2] == 255);
        planes[2 * plane + 3] = 0;

        var lawn = TerrainGroundSplat.Weights(planes, samples, lawn: true);
        check("The lawn follows the grass coverage and leaves bare ground alone",
            lawn[3] == 0 && lawn[7] == 237 && lawn[15] is > 140 and < 170);
        check("The ground weights always add up to one", Enumerable.Range(0, 4).All(i =>
            plain.Skip(i * 4).Take(4).Sum(w => w) == 255 && lawn.Skip(i * 4).Take(4).Sum(w => w) == 255));

        // The pattern at a chunk's far edge must be the one its neighbour starts with.
        check("The ground tiles continue across chunks", Enumerable.Range(-40, 80).All(chunk =>
            new[] { TerrainGroundSplat.LawnMetres, TerrainGroundSplat.StonyMetres, TerrainGroundSplat.TileMetres }.All(metres =>
            {
                var end = TerrainGroundSplat.Phase(chunk, metres) + TerrainSurface.Chunk / metres;
                var gap = end - TerrainGroundSplat.Phase(chunk + 1, metres);
                return Math.Abs(gap - Math.Round(gap)) < 1e-9;
            })));
    }
}
