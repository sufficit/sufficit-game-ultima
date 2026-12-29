using System.Numerics;
using Ultima.Terrain;

internal static class WorldScatterCopiesChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var surface = new TerrainSurface(flatHeight: 0);
        var plan = new double[TerrainScatterPlan.PlanSize];
        TerrainScatterPlan.Fill(plan, "instances", "glb-flora.fern", 40, double.NaN, double.NaN, double.NaN, 1, 1.2, 0);
        var values = TerrainScatter.All(plan, surface, 0, 0);
        var copies = WorldScatterCopies.Plant(plan, surface, 0, 0);
        check("Every planned copy is planted without a renderer",
            copies.Count > 0 && copies.Count == values.Length / TerrainScatter.Channels &&
            copies.Rotations.Length == copies.Count && copies.Scales.Length == copies.Count);

        var same = true;
        for (var (copy, i) = (0, 0); copy < copies.Count; copy++, i += TerrainScatter.Channels)
            same &= copies.Translations[copy] == new Vector3((float)values[i], (float)values[i + 1], (float)-values[i + 2]) &&
                copies.Scales[copy] == new Vector3((float)values[i + 3], (float)values[i + 4], (float)values[i + 3]) &&
                copies.Rotations[copy] == Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-values[i + 5]);
        check("Planted copies keep the planned place, size and yaw with Z mirrored", same);
        check("The first copy is reported as planned",
            copies.First.AsSpan().SequenceEqual(values.AsSpan(0, TerrainScatter.Channels)));

        var set = WorldScatterCopies.Plant("instances", "glb-flora.fern", [40, 1, 1.2, double.NaN, double.NaN, 0, double.NaN], surface, 0, 0);
        check("Copies planted from an asset's settings match its plan", set.Count == copies.Count &&
            set.Translations.AsSpan().SequenceEqual(copies.Translations) && set.Scales.AsSpan().SequenceEqual(copies.Scales) &&
            set.Rotations.AsSpan().SequenceEqual(copies.Rotations));

        const double bottom = -.25;
        var resting = WorldScatterCopies.Plant(plan, surface, 0, 0, bottom);
        var rests = resting.Count == copies.Count;
        for (var copy = 0; rests && copy < copies.Count; copy++)
            rests = Math.Abs(resting.Translations[copy].Y + bottom * resting.Scales[copy].Y - copies.Translations[copy].Y) < 1e-4;
        check("Copies resting on their lowest point touch the planned height", rests);
    }
}
