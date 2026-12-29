using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// Where a scatter plan plants its copies on the ground, without a view (renderer axes, Z mirrored).
/// </summary>
internal sealed class WorldScatterCopies
{
    private WorldScatterCopies(int count) =>
        (Translations, Rotations, Scales) = (new Vector3[count], new Quaternion[count], new Vector3[count]);

    internal Vector3[] Translations { get; }
    internal Quaternion[] Rotations { get; }
    internal Vector3[] Scales { get; }
    internal int Count => Translations.Length;

    /// <summary>The first copy as planned (x, y, z, scale, scale y, yaw in engine axes), or empty without copies.</summary>
    internal double[] First { get; private init; } = [];

    /// <summary>
    /// Plants a scatter of <paramref name="kind"/> (see <see cref="TerrainScatterPlan.Fill"/>). settings is [count, min scale,
    /// max scale, max altitude, max slope, sink, min radius], NaN where the kind's default applies.
    /// </summary>
    internal static WorldScatterCopies Plant(string kind, string seedId, double[] settings, TerrainSurface surface,
        double guideX, double guideZ)
    {
        Span<double> plan = stackalloc double[TerrainScatterPlan.PlanSize];
        TerrainScatterPlan.Fill(plan, kind, seedId, settings[0], settings[6], settings[3], settings[4], settings[1], settings[2], settings[5]);
        return Plant(plan, surface, guideX, guideZ);
    }

    /// <summary>
    /// Plants every copy of a plan. <paramref name="bottom"/> is the mesh's lowest point when the copies rest on it,
    /// or 0 to stand them on their origin.
    /// </summary>
    internal static WorldScatterCopies Plant(ReadOnlySpan<double> plan, TerrainSurface surface, double guideX, double guideZ,
        double bottom = 0)
    {
        var values = TerrainScatter.All(plan, surface, guideX, guideZ);
        var count = values.Length / TerrainScatter.Channels;
        var copies = new WorldScatterCopies(count) { First = count > 0 ? values[..TerrainScatter.Channels] : [] };
        for (var (copy, i) = (0, 0); copy < count; copy++, i += TerrainScatter.Channels)
        {
            copies.Translations[copy] = new((float)values[i], (float)(values[i + 1] - bottom * values[i + 4]), (float)-values[i + 2]);
            copies.Scales[copy] = new((float)values[i + 3], (float)values[i + 4], (float)values[i + 3]);
            copies.Rotations[copy] = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-values[i + 5]);
        }
        return copies;
    }
}
