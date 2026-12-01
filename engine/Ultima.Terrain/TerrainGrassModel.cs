namespace Ultima.Terrain;

// Procedural grass ribbons in world metres (ported from game-grass-model.js). A tile of clumps becomes one mesh:
// each clump has one to five leaves made of a strip of quads ending in a tip triangle, coloured by vertex and rooted
// on the visible ground when a ground function is given.
internal static class TerrainGrassModel
{
    internal const int SampleStride = 6;
    private const double GoldenAngle = 2.399963229728653;
    private static readonly double[] FineStrip = [0, .33, .69, 1], ShortStrip = [0, .52, 1], FarStrip = [0, 1];

    internal enum Tier { Far, Compact, Full }

    private static (int Leaves, int Vertices, int Indices) Profile(Tier tier) => tier switch
    {
        Tier.Far => (1, 3, 3),
        Tier.Compact => (3, 17, 33),
        _ => (5, 25, 45),
    };

    internal static Tier ParseTier(string tier) => tier switch { "far" => Tier.Far, "compact" => Tier.Compact, _ => Tier.Full };

    // Same hash as the JavaScript version (Math.imul and unsigned shifts), in [0, 1).
    internal static double Random(int seed, int salt)
    {
        unchecked
        {
            var bits = seed ^ salt * (int)0x9e3779b9;
            bits = (bits ^ (int)((uint)bits >> 16)) * 0x7feb352d;
            bits = (bits ^ (int)((uint)bits >> 15)) * (int)0x846ca68b;
            return (uint)(bits ^ (int)((uint)bits >> 16)) / 4294967296.0;
        }
    }

    /// <summary>
    /// Builds the ribbons of <paramref name="samples"/> ([x, y, z, height, yaw, shade] per clump). Returns the mesh in one
    /// buffer: vertex and index counts (uint32), then positions, normals, colours (RGBA), roots (float32) and the indices
    /// (uint16, padded to four bytes).
    /// </summary>
    internal static byte[] Build(ReadOnlySpan<double> samples, Tier tier, Func<double, double, double>? groundAt)
    {
        var profile = Profile(tier);
        var clumps = samples.Length / SampleStride;
        var mesh = new TerrainGrassMeshWriter(clumps * profile.Vertices, clumps * profile.Indices);
        for (var i = 0; i + SampleStride <= samples.Length; i += SampleStride)
        {
            double x = samples[i], y = samples[i + 1], z = samples[i + 2];
            double height = samples[i + 3], yaw = samples[i + 4], shade = samples[i + 5];
            int seed;
            unchecked { seed = Round(x * 4096) * 4181 ^ Round(z * 4096) * 7283; }
            var tint = Random(seed, 1);
            if (tier == Tier.Far)
            {
                mesh.Leaf(x, y + .025, z, height * .72, yaw, .35, height * .47, tint, shade, FarStrip, 0, true, groundAt);
                continue;
            }
            for (var j = 0; j < profile.Leaves; j++)
            {
                var azimuth = yaw + GoldenAngle * j + (Random(seed, j + 7) - .5) * .7;
                var start = j == 0 ? 0 : .036 + Random(seed, j + 12) * .10;
                var length = height * (.49 + .46 * Random(seed, j + 19));
                var spread = .31 + .79 * Random(seed, j + 31);
                var dry = j > 1 && Random(seed, j + 42) > .91 ? 1 : 0;
                var strip = j == 0 ? FineStrip : j == 4 ? FarStrip : ShortStrip;
                mesh.Leaf(x - Math.Sin(azimuth) * start, y + .025, z + Math.Cos(azimuth) * start, length, azimuth, spread,
                    length * (.051 + Random(seed, j + 51) * .034), tint, shade * (.88 + Random(seed, j + 63) * .16), strip, dry, false,
                    groundAt);
            }
        }
        return mesh.ToBytes();
    }

    // JavaScript Math.round, then ToInt32 as Math.imul applies it.
    private static int Round(double value) => unchecked((int)(long)Math.Floor(value + .5));
}
