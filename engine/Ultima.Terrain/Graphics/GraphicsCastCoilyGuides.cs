using System.Numerics;

namespace Ultima.Terrain.Graphics;

/// <summary>Coily groom control curves on the Innerscene scalp, with +Z toward the face.</summary>
internal static class GraphicsCastCoilyGuides
{
    private readonly record struct Guide(float Azimuth, float Latitude, float Reach, float Sweep, float Coil, float Phase);

    // Angles and phases are radians. Reach, sweep and coil radius are metres.
    // The crown overlaps the part; the temple and nape guides sit closer to the head.
    private static readonly Guide[] Guides =
    [
        new(-.72f, .36f, .062f, .018f, .0062f, .7f),
        new( .64f, .32f, .052f, .012f, .0043f, 3.1f),
        new(-1.97f, .40f, .057f, .009f, .0056f, 5.1f),
        new( 2.52f, .43f, .045f, .009f, .0049f, 2.4f),
        new(-.23f, .57f, .068f, .021f, .0064f, 2.9f),
        new( .45f, .67f, .046f, .013f, .0051f, 4.5f),
        new(-.83f, .78f, .056f, .010f, .0058f, 1.3f),
        new( .99f, .81f, .042f, .007f, .0040f, .8f),
        new(-1.50f, .84f, .049f, .013f, .0048f, 4.9f),
        new( 1.65f, .92f, .037f, .008f, .0050f, 2.3f),
        new(-2.28f, .89f, .048f, .012f, .0050f, 3.8f),
        new( 2.27f, 1.01f, .043f, .005f, .0046f, 3.7f),
        new( 3.06f, .96f, .040f, .010f, .0048f, 1.2f),
        new(-.32f, .95f, .043f, .014f, .0038f, 1.7f),
        new( .26f, .98f, .038f, .015f, .0044f, 5.4f),
        new(-.96f, 1.21f, .031f, .009f, .0040f, 2.9f),
        new( 1.10f, 1.25f, .030f, .006f, .0037f, 3.3f),
        new(-1.67f, 1.40f, .028f, .009f, .0038f, 5.4f),
        new( 1.72f, 1.40f, .025f, .005f, .0039f, 1.6f),
        new(-2.22f, 1.55f, .027f, .005f, .0034f, 2.5f),
        new( 2.42f, 1.54f, .030f, .004f, .0042f, 5.6f),
        new(-3.05f, 1.63f, .023f, .005f, .0036f, .3f)
    ];

    private static readonly Vector3[] Directions = Array.ConvertAll(Guides, guide => ScalpDirection(guide.Azimuth, guide.Latitude));

    internal static void Shape(Span<Vector3> points, ReadOnlySpan<float> stations, Vector3 root, Vector3 normal,
        float azimuth, float latitude, float variation, float grouping, float lengthScale, float setback, float oil, float dryness, bool bob, bool regrowth)
    {
        var radial = ScalpDirection(azimuth, latitude);
        int selected = 0, runnerUp = 0;
        float closest = -2, next = -2;
        for (var i = 0; i < Directions.Length; i++)
        {
            var match = Vector3.Dot(radial, Directions[i]);
            if (match > closest) (selected, runnerUp, closest, next) = (i, selected, match, closest);
            else if (match > next) (runnerUp, next) = (i, match);
        }

        var guide = Guides[selected];
        var neighbor = Guides[runnerUp];
        var blend = .5f * (1 - Math.Clamp((closest - next) / .038f, 0, 1));
        var reach = float.Lerp(guide.Reach, neighbor.Reach, blend);
        var sweep = float.Lerp(guide.Sweep, neighbor.Sweep, blend);
        var coil = float.Lerp(guide.Coil, neighbor.Coil, blend);
        var (_, front) = MathF.SinCos(azimuth);
        var perimeter = Math.Clamp((latitude - .95f) / .88f, 0, 1);
        var elongation = bob ? 1 + .36f * perimeter * (1 - Math.Max(0, front)) : 1;
        // Separate the main coils from a smaller population with a different cadence.
        // Only a few fibres escape their lock; the rest end together with slight variation.
        var stray = grouping > .93f - .07f * dryness;
        var smallCoil = grouping < .24f;
        var lift = stray ? .91f + .29f * variation : smallCoil ? .78f : .94f;
        var border = GraphicsCastCoilyScalp.Density(setback * .72f);
        var frontEdge = Math.Clamp((front - .34f) / .52f, 0, 1);
        var taper = float.Lerp(.32f + .25f * frontEdge, 1, border);
        reach *= elongation * lift * taper * (regrowth ? lengthScale : .77f + .25f * lengthScale);
        sweep *= (.78f + .32f * lengthScale) * (.32f + .68f * taper);
        coil *= (smallCoil ? .66f : 1.08f) * (.92f + .16f * variation) * (1 - .15f * oil) * (.48f + .52f * taper);

        // Smooth scalp directions keep neighbouring axes coherent even at triangle edges.
        var axis = Vector3.Normalize(radial * .80f + normal * .20f);
        var tangent = Vector3.Normalize(Vector3.UnitX - axis * axis.X + Vector3.UnitY * .001f);
        var across = Vector3.Normalize(Vector3.Cross(axis, tangent));
        var towardGuide = Directions[selected] - radial * closest;
        var phases = guide.Phase + (smallCoil ? 1.6f : 0) + (variation - .5f) * (stray ? 3.5f : .56f - .28f * oil);
        var turns = (smallCoil ? 3.65f : 2.55f) + .26f * variation + .38f * MathF.Sin(guide.Phase);
        if (regrowth) turns *= .40f;
        for (var i = 2; i < points.Length; i++)
        {
            var t = stations[i];
            var t2 = t * t;
            var envelope = Math.Min(t * 5, 1) * (1 - .46f * t2);
            var (wave, crest) = MathF.SinCos(phases + MathF.Tau * turns * t);
            var converge = stray ? .005f : smallCoil ? .028f : .050f + .020f * oil;
            var bend = tangent * (sweep * t2) + towardGuide * (converge * t2);
            var fall = Vector3.UnitY * (.018f * perimeter * t2 * elongation);
            var texture = coil * envelope * (tangent * wave + across * crest);
            var frizz = stray ? tangent * (dryness * (variation - .5f) * .008f * t2 * t * MathF.Sin(phases + 15 * t))
                : Vector3.Zero;
            points[i] = root + axis * (reach * t) + bend - fall + texture + frizz;
        }
    }

    private static Vector3 ScalpDirection(float azimuth, float latitude)
    {
        var (side, front) = MathF.SinCos(azimuth);
        var (width, high) = MathF.SinCos(latitude);
        return new Vector3(side * width, high, front * width);
    }
}
