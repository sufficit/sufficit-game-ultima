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

        check("Ground nobody dug has no stone grain", !TerrainGroundSplat.HasCuts(planes, samples));
        for (var i = 0; i < 4; i++) planes[plane + i * 4 + 2] = 255;
        var dug = TerrainGroundSplat.Weights(planes, samples, lawn: true, grain: true);
        check("Dug ground gets the stone grain where neither dirt nor lawn covers it", TerrainGroundSplat.HasCuts(planes, samples)
            && dug[0] == 255 && dug[1] == 255 && dug[5] == 18 && dug[4] == 18);
        check("The stone grain stays out of the sum of the ground weights", Enumerable.Range(0, 4).All(i =>
            dug[i * 4] + dug[i * 4 + 2] + dug[i * 4 + 3] == 255));
        check("The stone grain multiplies the ground by .68 to 1.68",
            TerrainGroundSplat.GrainTile([0, 0, 0, 255, 255, 255, 255, 255]).SequenceEqual(
                new byte[] { 103, 103, 103, 255, 255, 255, 255, 255 }));

        // Uneven steps over varied masks must give the bytes of the whole chunk at once.
        const int side = 7;
        var varied = new byte[side * side * 12];
        new Random(5).NextBytes(varied);
        check("Ground weights spread over frames match the ones made at once", new[] { false, true }.All(lawnTile =>
            new[] { false, true }.All(grain =>
            {
                var blend = new TerrainGroundBlend(varied, side, lawnTile, grain);
                var steps = 1;
                while (!blend.Advance(3)) steps++;
                return steps == 3 && blend.Data.SequenceEqual(TerrainGroundSplat.Weights(varied, side, lawnTile, grain));
            })));

        check("The ground is rough", TerrainGroundSplat.Roughness == .92f);
        check("The stone grain gets back in linear light what its tile was divided by",
            Math.Abs(TerrainGroundSplat.GrainStrength - Math.Pow((1.68 + .055) / 1.055, 2.4)) < .2);
        check("The lawn surface is tinted green", TerrainGroundSplat.LawnTint is { X: .893f, Y: 1.283f, Z: .873f });

        var (shiftU, shiftV) = TerrainGroundSplat.GrainShift(2);
        check("The stone grain moves .57 by .83 metres for each metre of height",
            Math.Abs(shiftU * TerrainSurface.Chunk - 1.14) < 1e-9 && Math.Abs(shiftV * TerrainSurface.Chunk - 1.66) < 1e-9
            && TerrainGroundSplat.GrainShift(0) == (0, 0));

        // The pattern at a chunk's far edge must be the one its neighbour starts with.
        check("The ground tiles continue across chunks", Enumerable.Range(-40, 80).All(chunk =>
            new[] { TerrainGroundSplat.GrainMetres, TerrainGroundSplat.LawnMetres, TerrainGroundSplat.StonyMetres, TerrainGroundSplat.TileMetres }.All(metres =>
            {
                var end = TerrainGroundSplat.Phase(chunk, metres) + TerrainSurface.Chunk / metres;
                var gap = end - TerrainGroundSplat.Phase(chunk + 1, metres);
                return Math.Abs(gap - Math.Round(gap)) < 1e-9;
            })));
    }
}
