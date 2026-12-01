using System.Runtime.InteropServices;
using Ultima.Terrain;

// Ported from tests/grass-model.test.mjs when the ribbon builder moved to C#.
internal static partial class TerrainGrassModelChecks
{
    internal static void Run(Action<string, bool> check)
    {
        double[] sample = [8.2, .1, -3.7, .38, .6, .9];
        var budgets = new[] { (TerrainGrassModel.Tier.Far, 3, 1), (TerrainGrassModel.Tier.Compact, 17, 11), (TerrainGrassModel.Tier.Full, 25, 15) };
        var ok = true;
        foreach (var (tier, vertices, triangles) in budgets)
        {
            var bytes = TerrainGrassModel.Build(sample, tier, null);
            var mesh = Read(bytes);
            ok &= mesh.Positions.Length / 3 == vertices && mesh.Indices.Length / 3 == triangles &&
                mesh.Roots.Length == mesh.Positions.Length && mesh.Colors.Length / 4 == vertices &&
                bytes.AsSpan().SequenceEqual(TerrainGrassModel.Build(sample, tier, null)) &&
                mesh.Indices.All(i => i < vertices) && mesh.Positions.All(float.IsFinite);
            for (var i = 0; i < mesh.Normals.Length; i += 3)
                ok &= Math.Abs(Math.Sqrt(mesh.Normals[i] * mesh.Normals[i] + mesh.Normals[i + 1] * mesh.Normals[i + 1] +
                    mesh.Normals[i + 2] * mesh.Normals[i + 2]) - 1) < 1e-6;
        }
        var full = Read(TerrainGrassModel.Build(sample, TerrainGrassModel.Tier.Full, null));
        var roots = new HashSet<(float, float, float)>();
        for (var i = 0; i < full.Roots.Length; i += 3) roots.Add((full.Roots[i], full.Roots[i + 1], full.Roots[i + 2]));
        check("Grass clumps use deterministic, rooted leaves at three geometry budgets",
            ok && roots.Count == 5 && full.Positions[19] > full.Roots[19] && full.Positions[18] != full.Roots[18]);

        var samples = new double[24 * 24 * 6];
        for (var i = 0; i < 24 * 24; i++) (samples[i * 6], samples[i * 6 + 1], samples[i * 6 + 2], samples[i * 6 + 3], samples[i * 6 + 4], samples[i * 6 + 5]) = (i % 24, 0, i / 24, .3, 1, .8);
        var tile = Read(TerrainGrassModel.Build(samples, TerrainGrassModel.Tier.Full, null));
        check("A maximum density tile stays within a 16-bit index buffer",
            tile.Positions.Length / 3 == 14_400 && tile.Indices.All(i => i < 14_400) && tile.Indices[^1] == 14_399);

        static double Ground(double x, double z) => .1 * Math.Sin(x * 15) - .3 * z;
        var uneven = Read(TerrainGrassModel.Build(sample, TerrainGrassModel.Tier.Full, Ground));
        var rooted = true;
        for (var i = 0; i < uneven.Roots.Length; i += 3)
            rooted &= Math.Abs(uneven.Roots[i + 1] - Ground(uneven.Roots[i], uneven.Roots[i + 2]) + .012) < 1e-6 &&
                Math.Sqrt(Math.Pow(uneven.Positions[i] - uneven.Roots[i], 2) + Math.Pow(uneven.Positions[i + 2] - uneven.Roots[i + 2], 2)) < .15;
        check("Individual ribbon roots follow the visible surface over uneven ground", rooted);
    }

    private static Mesh Read(byte[] bytes)
    {
        var vertices = (int)BitConverter.ToUInt32(bytes, 0);
        var indices = (int)BitConverter.ToUInt32(bytes, 4);
        var floats = MemoryMarshal.Cast<byte, float>(bytes.AsSpan(8, vertices * 13 * 4));
        return new(floats[..(vertices * 3)].ToArray(), floats.Slice(vertices * 3, vertices * 3).ToArray(),
            floats.Slice(vertices * 6, vertices * 4).ToArray(), floats.Slice(vertices * 10, vertices * 3).ToArray(),
            MemoryMarshal.Cast<byte, ushort>(bytes.AsSpan(8 + vertices * 52, indices * 2)).ToArray());
    }
}
