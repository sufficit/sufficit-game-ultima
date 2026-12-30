using System.Numerics;

namespace Ultima.Terrain;

/// <summary>Turns hair roots into thin ribbons in bind-pose metres, with +Z toward the face.</summary>
internal static class WorldHairRibbons
{
    /// <summary>Builds the strands from <paramref name="first"/> on; the same strand is the same in any batch.</summary>
    internal static WorldHairRibbonMesh Build(WorldHairRoots roots, WorldCastStyle style, uint seed, int first, int count, int phases)
    {
        var (steps, reach, amplitude, turns, lift, cluster) = style.HairPattern switch
        {
            "wavy" => (9, .93f, .009f, 1.3f, .002f, .20f),
            "curly" => (15, .76f, .013f, 2.3f, .011f, .24f),
            "coily" => (21, .53f, .0048f, 3.3f, .023f, .14f),
            _ => (4, 1f, 0f, 0f, 0f, .20f)
        };
        var coily = style.HairPattern == "coily";
        var radial = turns > 2 ? amplitude * .82f : 0;
        var bob = style.Haircut == "bob";
        var stations = steps == 4 ? [0, .06f, .39f, .70f, 1] : new float[steps + 1];
        if (steps != 4)
            for (var step = 1; step <= steps; step++) stations[step] = .045f + .955f * (step - 1) / (steps - 1);
        var vertices = steps * 2 + 1;
        var positions = new Vector3[count * vertices];
        var normals = new Vector3[positions.Length];
        var tangents = coily ? new Vector4[positions.Length] : null;
        var colors = new Vector4[positions.Length];
        var strands = new (bool Left, int Phase)[count];
        var weights = new Vector4[positions.Length];
        var indices = new uint[count * (steps * 6 - 3)];
        Span<Vector3> points = stackalloc Vector3[steps + 1];
        var typical = style.Fiber.Diameter > 0 ? style.Fiber.Diameter : 56 + 38 * Random(seed);
        var written = 0;
        for (var i = first; i < first + count; i++)
        {
            var (root, rootNormal) = roots.At(i);
            var (angle, elevation) = WorldHairRoots.Coordinates(root);
            var front = Math.Max(0, MathF.Cos(angle));
            var variation = (float)Fraction((i + .5) * .754877666);
            var lengthRank = (float)Fraction((i + .5) * .732050808);
            var setback = coily ? WorldCoilyScalp.Setback(angle, elevation) : WorldHairRoots.Hairline(angle) - elevation;
            var fringe = Math.Clamp(1 - setback / .30f, 0, 1);
            var grouping = coily ? Random(seed ^ unchecked((uint)(i + 1) * 0x27d4eb2du)) : 0;
            var newGrowth = lengthRank < .08f;
            var lengthScale = newGrowth ? .10f + 3.2f * lengthRank : .46f + .86f * lengthRank;
            var diameter = Diameter(seed, i, typical, fringe);
            var clumpAngle = MathF.Round(angle / cluster) * cluster;
            var clumpLatitude = MathF.Round(elevation / cluster) * cluster;
            var clumpPhase = MathF.Sin(clumpAngle * 7 + clumpLatitude * 13) * MathF.PI;
            var lockLength = .93f + .31f * MathF.Sin(clumpAngle * 17 - clumpLatitude * 9);
            var lockReach = radial != 0 && !newGrowth ? .43f * lengthScale + .57f * lockLength : lengthScale;
            var clumping = turns != 0 ? .84f + .12f * style.HairOil : .68f * style.HairOil;
            var phase = clumpPhase + (variation - .5f) * (1.1f - .75f * style.HairOil);
            var fiberTurns = turns * (.92f + .11f * MathF.Sin(clumpPhase) + .11f * lengthRank);
            var flyaway = style.HairDryness * (variation - .5f) * .013f;
            var comb = (.34f + .47f * variation) * MathF.Tanh(8 * MathF.Sin(angle - .27f + (variation - .5f) * .12f));
            var clump = MathF.Tanh(8 * MathF.Sin(clumpAngle - .27f)) * .58f;
            comb += (clump - comb) * clumping * .72f;
            var clusterX = (clumpAngle - angle) * clumping;
            var clusterY = (clumpLatitude - elevation) * clumping;
            var layer = .0008f + .006f * variation * (1 - .62f * style.HairOil);
            var length = (bob ? .65f + .75f * (1 - Cube(front)) : .53f) * lockReach * reach;
            var offset = root - Guide(angle, elevation, layer, bob);

            // The buried root and first exposed vertex straddle the exact source triangle along its normal.
            points[0] = root - rootNormal * .0007f;
            points[1] = root + rootNormal * .00125f;
            if (coily)
                WorldCoilyGuides.Shape(points, stations, root, rootNormal, angle, elevation, variation,
                    grouping, lengthScale, setback,
                    style.HairOil, style.HairDryness, bob, newGrowth);
            else
            {
                for (var step = 2; step <= steps; step++)
                {
                    var t = stations[step];
                    var direction = angle + comb * t + clusterX * t * t;
                    var spread = elevation + length * t + clusterY * t * t;
                    var envelope = Math.Min(1, t * 5);
                    envelope *= envelope * (3 - 2 * envelope);
                    var (wave, crest) = MathF.SinCos(phase + MathF.Tau * fiberTurns * t);
                    var (side, forward) = MathF.SinCos(direction);
                    var height = lift + radial * (1 - crest);
                    var sway = amplitude * (.84f + .32f * variation) * wave + flyaway * Cube(t) * MathF.Sin(phase + 12 * t);
                    var curl = new Vector3(side * height + forward * sway, height * (.93f - .50f * Math.Min(1, elevation)),
                        forward * height - side * sway);
                    points[step] = Guide(direction, spread, layer, bob) + offset * Fourth(1 - t) + curl * envelope;
                }
            }
            float arclength = 0;
            for (var step = 1; step <= steps; step++) arclength += Vector3.Distance(points[step - 1], points[step]);

            var flexibility = Math.Clamp(arclength / .12f * MathF.Pow(.000075f / diameter, 1.3f), .08f, 1.35f);
            var flow = MathF.Sin(angle);
            strands[i - first] = (flow < 0, (int)MathF.Round(variation * phases) % phases);
            for (var step = 0; step <= steps; step++)
            {
                var t = stations[step];
                var point = points[step];
                var tangent = Vector3.Normalize(points[Math.Min(steps, step + 1)] - points[Math.Max(0, step - 1)]);
                var direction = point - WorldHairRoots.Center;
                direction.Y *= .75f;
                var side = Vector3.Cross(tangent, Vector3.Normalize(direction));
                if (side.LengthSquared() < 1e-10f) side = Vector3.Cross(tangent, Math.Abs(tangent.X) < .9f ? Vector3.UnitX : Vector3.UnitZ);
                side = Vector3.Normalize(side);
                var dryTip = style.HairDryness * t * t;
                var normal = Vector3.Normalize(Vector3.Cross(side, tangent) +
                    side * (dryTip * .38f * MathF.Sin(phase + t * 15)));
                var shade = (.88f + variation * .21f) * (1 - .19f * style.HairOil * (1 - t) * (1 - t) + .10f * dryTip);
                if (coily)
                {
                    // Keep the shorter coils in shadow under their neighbours. The visible outer fibres retain their tint.
                    var core = grouping < .24f ? .73f : .94f;
                    shade *= core * (.58f + .42f * t);
                }
                var width = diameter * .5f * (1 - (newGrowth ? .60f : .20f) * Fourth(t));
                // Nonnegative weights sum to one. The first two stations stay pinned; tip flex grows quadratically.
                var flex = step < 2 ? 0 : t * t;
                var w = new Vector3(flex * flexibility / 4.05f, flex * Math.Abs(flow) / 3, flex / 3);
                var row = (i - first) * vertices + step * 2;
                var tip = step == steps;
                for (var edge = 0; edge < (tip ? 1 : 2); edge++)
                {
                    var at = row + edge;
                    positions[at] = tip ? point : point + side * (edge == 0 ? width : -width);
                    normals[at] = normal;
                    if (tangents is not null) tangents[at] = new Vector4(tangent, 1);
                    colors[at] = new Vector4(shade, shade, shade, 1);
                    weights[at] = new Vector4(1 - w.X - w.Y - w.Z, w.X, w.Y, w.Z);
                }
                if (tip) continue;
                var a = (uint)row;
                indices[written++] = a; indices[written++] = a + 2; indices[written++] = a + 1;
                if (step + 1 == steps) continue;
                indices[written++] = a + 1; indices[written++] = a + 2; indices[written++] = a + 3;
            }
        }
        return new(positions, normals, tangents, colors, weights, indices, strands);
    }

    private static Vector3 Guide(float angle, float spread, float layer, bool bob)
    {
        var (side, forward) = MathF.SinCos(angle);
        var front = Math.Max(0, forward);
        var edge = WorldHairRoots.Hairline(angle);
        var (r, y) = MathF.SinCos(Math.Min(spread, edge));
        var hang = Math.Max(0, spread - edge);
        return WorldHairRoots.Center + new Vector3(side * r * (.081f + layer),
            y * (.093f + layer) - hang * (bob ? .021f + .094f * (1 - Cube(front)) : .021f),
            forward * r * (.096f + layer + .027f * front));
    }

    private static float Cube(float t) => t * t * t;
    private static float Fourth(float t) => t * t * t * t;
    private static double Fraction(double value) => value - Math.Floor(value);

    private static float Random(uint key)
    {
        key = unchecked((key ^ (key >> 16)) * 0x7feb352du);
        key = unchecked((key ^ (key >> 15)) * 0x846ca68bu);
        return (float)((key ^ (key >> 16)) / 4294967296d);
    }

    private static float Diameter(uint seed, int strand, float typical, float fringe)
    {
        var key = seed ^ unchecked((uint)(strand + 1) * 0x9e3779b1u);
        var sample = Random(key) + Random(key ^ 0x85ebca6bu) - 1;
        var center = typical * (1 - .06f * fringe);
        var spread = Math.Min(.26f * typical, sample < 0 ? center - 25 : 125 - center);
        return (center + sample * spread) * 1e-6f;
    }
}
