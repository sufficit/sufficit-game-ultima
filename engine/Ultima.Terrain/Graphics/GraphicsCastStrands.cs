using System.Numerics;
using System.Runtime.CompilerServices;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

/// <summary>Procedural close-up ribbons sampled from the verified Innerscene scalp in bind-pose metres.</summary>
internal static class GraphicsCastStrands
{
    internal const int Count = 4096;
    private static readonly Vector3 HeadCenter = new(0, 1.598f, .052f);
    private static readonly ConditionalWeakTable<MeshPrimitive, ScalpFace[]> Tables = new();
    private readonly record struct ScalpFace(Vector3 Origin, Vector3 U, Vector3 V, Vector3 Normal, float AreaLimit);

    internal static Mesh? Build(MeshPrimitive scalp, string identity, bool bob, GraphicsCastFiber fiber, Vector3 color)
    {
        var faces = Tables.GetValue(scalp, SampleFaces);
        if (faces.Length == 0) return null;
        var (steps, reach, sway, turns) = fiber.Pattern switch
        {
            "wavy" => (6, .93f, .009f, 1.3f), "curly" => (10, .76f, .013f, 2.3f),
            "coily" => (12, .53f, .0048f, 3.3f), _ => (4, 1f, 0f, 0f),
        };
        var stride = (steps + 1) * 2;
        var positions = new Vector3[Count * stride];
        var normals = new Vector3[positions.Length];
        var colors = new Vector4[positions.Length];
        var indices = new uint[Count * steps * 6];
        Span<Vector3> points = stackalloc Vector3[steps + 1];
        uint seed = 2166136261;
        foreach (var rune in identity.EnumerateRunes()) seed = unchecked((seed ^ (uint)rune.Value) * 16777619);
        var diameter = fiber.Diameter > 0 ? fiber.Diameter : 56 + 38 * Random(seed);
        var index = 0;
        for (var strand = 0; strand < Count; strand++)
        {
            var face = Pick(faces, Fraction(strand, .61803398875));
            var r = MathF.Sqrt(Fraction(strand, .569840291));
            var s = Fraction(strand, .414213562);
            var root = face.Origin + face.U * (r * (1 - s)) + face.V * (r * s);
            var (angle, latitude) = Coordinates(root);
            var front = Math.Max(0, MathF.Cos(angle));
            var variation = Fraction(strand, .754877666);
            var rank = Fraction(strand, .732050808);
            var length = (bob ? .65f + .75f * (1 - front * front * front) : .53f) *
                (rank < .08f ? .10f + 3.2f * rank : .46f + .86f * rank) * reach;
            var comb = (.34f + .47f * variation) * MathF.Tanh(8 * MathF.Sin(angle - .27f));
            var layer = .0008f + .006f * variation * (1 - .62f * fiber.Oil);
            var phase = MathF.Sin(MathF.Round(angle * 5) * 1.4f + MathF.Round(latitude * 5) * 2.6f) * MathF.PI;
            var offset = root - Guide(angle, latitude, layer, bob);
            points[0] = root - face.Normal * .0007f;
            points[1] = root + face.Normal * .00125f;
            for (var step = 2; step <= steps; step++)
            {
                var t = (step - 1f) / (steps - 1);
                var direction = angle + comb * t;
                var wave = (sway + .004f * fiber.Dryness * t) * MathF.Sin(phase + MathF.Tau * turns * t + fiber.Dryness * t * 8);
                var bend = t * t;
                points[step] = Guide(direction, latitude + length * t, layer, bob) + offset * (1 - t) * (1 - t) * (1 - t) * (1 - t)
                    + new Vector3(MathF.Cos(direction) * wave, 0, -MathF.Sin(direction) * wave) * bend;
            }
            var hash = seed ^ unchecked((uint)(strand + 1) * 0x9e3779b1);
            var spread = Random(hash) + Random(hash ^ 0x85ebca6b) - 1;
            var hairline = Math.Clamp(1 - (Hairline(angle) - latitude) / .30f, 0, 1);
            var shaft = Math.Clamp(diameter * (1 - .06f * hairline + .23f * spread), 25, 125) * 1e-6f;
            for (var step = 0; step <= steps; step++)
            {
                var p = points[step];
                var tangent = Vector3.Normalize(points[Math.Min(steps, step + 1)] - points[Math.Max(0, step - 1)]);
                var side = Vector3.Cross(tangent, p - HeadCenter);
                if (side.LengthSquared() < 1e-10f) side = Vector3.Cross(tangent, Math.Abs(tangent.X) < .9f ? Vector3.UnitX : Vector3.UnitZ);
                side = Vector3.Normalize(side);
                var t = step / (float)steps;
                var v = strand * stride + step * 2;
                // Keep tapered tips visible under subpixel sampling without widening the root.
                var half = shaft * .5f * Math.Max(.12f, 1 - t * t);
                positions[v] = p - side * half;
                positions[v + 1] = p + side * half;
                normals[v] = normals[v + 1] = Vector3.Normalize(Vector3.Cross(side, tangent));
                colors[v] = colors[v + 1] = new Vector4(new Vector3((.82f + .28f * variation) * (1 - .15f * fiber.Oil * (1 - t))), 1);
                if (step == steps) continue;
                indices[index++] = (uint)v; indices[index++] = (uint)(v + 1); indices[index++] = (uint)(v + 2);
                indices[index++] = (uint)(v + 1); indices[index++] = (uint)(v + 3); indices[index++] = (uint)(v + 2);
            }
        }
        var material = new Material { Name = "cast-scalp-fibre", BaseColorFactor = new(color * 2.6f, 1),
            DoubleSided = true, RoughnessFactor = .65f - .31f * fiber.Oil + .15f * fiber.Dryness, MetallicFactor = 0 };
        var mesh = new Mesh { Name = "cast-scalp-strands" };
        mesh.Primitives.Add(new MeshPrimitive { Positions = positions, Normals = normals, Colors = colors, Indices = indices, Material = material });
        return mesh;
    }

    private static ScalpFace[] SampleFaces(MeshPrimitive mesh)
    {
        var indices = mesh.GetTriangleIndices();
        var positions = mesh.Positions;
        var faces = new List<ScalpFace>();
        var area = 0f;
        for (var i = 0; i < indices.Length; i += 3)
        {
            var a = positions[indices[i]];
            var b = positions[indices[i + 1]];
            var c = positions[indices[i + 2]];
            if (Math.Min(a.Y, Math.Min(b.Y, c.Y)) < 1.53f ||
                Math.Max(Math.Abs(a.X), Math.Max(Math.Abs(b.X), Math.Abs(c.X))) > .074f) continue;
            var center = (a + b + c) / 3;
            var (angle, latitude) = Coordinates(center);
            if (latitude > Hairline(angle) - .035f) continue;
            var u = b - a;
            var v = c - a;
            var cross = Vector3.Cross(u, v);
            var size = cross.Length();
            if (size < 2e-9f) continue;
            var normal = cross / size;
            if (Vector3.Dot(normal, center - HeadCenter) < 0) normal = -normal;
            area += size * .5f;
            faces.Add(new(a, u, v, normal, area));
        }
        return faces.ToArray();
    }

    private static ScalpFace Pick(ScalpFace[] faces, float fraction)
    {
        var value = fraction * faces[^1].AreaLimit;
        int low = 0, high = faces.Length - 1;
        while (low < high)
        {
            var mid = (low + high) / 2;
            if (value < faces[mid].AreaLimit) high = mid;
            else low = mid + 1;
        }
        return faces[low];
    }

    private static (float Angle, float Latitude) Coordinates(Vector3 point)
    {
        var p = (point - HeadCenter) / new Vector3(.081f, .093f, .103f);
        return (MathF.Atan2(p.X, p.Z), MathF.Atan2(MathF.Sqrt(p.X * p.X + p.Z * p.Z), p.Y));
    }

    private static float Hairline(float angle)
    {
        var f = Math.Max(0, MathF.Cos(angle));
        return 1.89f - .85f * f * f * f;
    }

    private static Vector3 Guide(float angle, float spread, float layer, bool bob)
    {
        var (sin, cos) = MathF.SinCos(angle);
        var front = Math.Max(0, cos);
        var edge = Hairline(angle);
        var (a, b) = MathF.SinCos(Math.Min(spread, edge));
        return HeadCenter + new Vector3(sin * a * (.081f + layer),
            b * (.093f + layer) - Math.Max(0, spread - edge) * (bob ? .021f + .094f * (1 - front * front * front) : .021f),
            cos * a * (.096f + layer + .027f * front));
    }

    private static float Fraction(int i, double factor)
    {
        var value = (i + .5) * factor;
        return (float)(value - Math.Floor(value));
    }

    private static float Random(uint key)
    {
        key = unchecked((key ^ (key >> 16)) * 0x7feb352d);
        key = unchecked((key ^ (key >> 15)) * 0x846ca68b);
        return (key ^ (key >> 16)) / 4294967296f;
    }
}
