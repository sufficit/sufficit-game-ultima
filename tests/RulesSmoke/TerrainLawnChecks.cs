using System.Runtime.InteropServices;
using Ultima.Terrain;

// Ported from tests/lawn-strip.test.mjs when the lawn builder moved to C#.
internal static class TerrainLawnChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var source = new TerrainLawnTemplate
        {
            Positions = [-.5, .4, -.5, .5, .4, -.5, 0, 1.4, .5],
            Anchors = [0, 0, 0],
            Uvs = [0, 0, 1, 0, .5f, 1],
            Indices = [0, 1, 2],
            Scale = [1.55, 1, 1.05],
            Center = [0, 0, 0],
        };
        static double Ground(double x, double z) => x * x * .15 + z * z * .25;
        double[] samples = [0, -.035, 0, .17, 0, .7, .75, Ground(.75, 0) - .035, 0, .46, Math.PI, 1];
        var bytes = TerrainLawn.Build(source, samples, Ground);
        var vertices = (int)BitConverter.ToUInt32(bytes, 0);
        var count = (int)BitConverter.ToUInt32(bytes, 4);
        var floats = MemoryMarshal.Cast<byte, float>(bytes.AsSpan(12, vertices * 15 * 4));
        var positions = floats[..(vertices * 3)];
        var colors = floats.Slice(vertices * 6, vertices * 4);
        var roots = floats.Slice(vertices * 10, vertices * 3);
        var uvs = floats.Slice(vertices * 13, vertices * 2);
        var indices = MemoryMarshal.Cast<byte, ushort>(bytes.AsSpan(12 + vertices * 60, count * 2)).ToArray();
        var rooted = true;
        for (var i = 0; i < roots.Length; i += 3) rooted &= Math.Abs(roots[i + 1] - Ground(roots[i], roots[i + 2]) + .012) < 1e-6;
        var finite = true;
        foreach (var c in colors) finite &= float.IsFinite(c);
        check("Overlapping lawn strips keep a seeded 5 to 10 cm height and follow the terrain",
            BitConverter.ToUInt32(bytes, 8) == 2 && indices.SequenceEqual(new ushort[] { 0, 1, 2, 3, 4, 5 }) && uvs[10] == .5f &&
            rooted && Math.Abs(positions[7] - roots[7] - .05) < 1e-6 && Math.Abs(positions[16] - roots[16] - .10) < 1e-6 &&
            Math.Abs(positions[3] - roots[3]) <= .141 && positions[1] == roots[1] && positions[10] == roots[10] && finite);

        var wide = TerrainLawn.Build(source, new double[21846 * 6], Ground);
        var wideVertices = (int)BitConverter.ToUInt32(wide, 0);
        var wideIndices = MemoryMarshal.Cast<byte, int>(wide.AsSpan(12 + wideVertices * 60));
        check("Lawn tiles preserve 32-bit indices past 65535 vertices",
            BitConverter.ToUInt32(wide, 8) == 4 && wideIndices[^1] == 65537);

        // Three indices leave two padding bytes, which a reused buffer must not leak.
        var single = samples[..6];
        var reused = new byte[TerrainLawn.ByteCount(source, 1)];
        Array.Fill(reused, (byte)0xA5);
        TerrainLawn.Write(source, single, Ground, reused);
        var reusedPair = new byte[TerrainLawn.ByteCount(source, 2)];
        Array.Fill(reusedPair, (byte)0xA5);
        TerrainLawn.Write(source, samples, Ground, reusedPair);
        check("A reused buffer yields the same lawn tile as a new one",
            reused.AsSpan().SequenceEqual(TerrainLawn.Build(source, single, Ground)) && reusedPair.AsSpan().SequenceEqual(bytes));

        var template = TerrainLawnTemplate.From([0, 0, 0, 1, 1, 1, 2, .9, 2, 0, 0, 0, 4, 4, 4, 5, 3, 5],
            [0, 0, .4, 0, .4, 1, 0, 0, .63, 0, .63, 1], [0, 1, 2, 3, 4, 5]);
        check("The pinned atlas keeps leaf blades and tightens them around their roots",
            template.Indices.SequenceEqual([0, 1, 2]) && Math.Abs(template.Positions[3] - .52) < 1e-7 &&
            template.Positions[4] == 1 && template.Scale[1] == 1);
    }
}
