using System.Numerics;

namespace Ultima.Terrain;

/// <summary>Where loose hair leaves the scalp, in bind-pose metres with +Z toward the face.</summary>
public sealed class WorldHairRoots
{
    /// <summary>The middle of the skull the hair is combed around.</summary>
    public static readonly Vector3 Center = new(0, 1.598f, .052f);

    // Limit is the running total of area times density, so a larger or denser face takes more roots.
    private readonly (Vector3 Origin, Vector3 U, Vector3 V, Vector3 Normal, double Limit)[] _faces;

    private WorldHairRoots((Vector3, Vector3, Vector3, Vector3, double)[] faces) => _faces = faces;

    /// <summary>Reads the triangles of the skin that grow hair; null when none does.</summary>
    public static WorldHairRoots? Find(Vector3[] positions, uint[] indices, bool coily)
    {
        var faces = new List<(Vector3, Vector3, Vector3, Vector3, double)>();
        double total = 0;
        for (var i = 0; i + 2 < indices.Length; i += 3)
        {
            var a = positions[indices[i]];
            var b = positions[indices[i + 1]];
            var c = positions[indices[i + 2]];
            if (!InScalp(a) || !InScalp(b) || !InScalp(c)) continue;
            var center = (a + b + c) / 3;
            var (angle, latitude) = Coordinates(center);
            var density = coily ? WorldCoilyScalp.Density(WorldCoilyScalp.Setback(angle, latitude))
                : latitude <= Hairline(angle) - .035f ? 1 : 0;
            if (density == 0) continue;
            var u = b - a;
            var v = c - a;
            var cross = Vector3.Cross(u, v);
            var area = cross.Length() * .5f;
            if (area < 1e-9f) continue;
            var normal = cross / (2 * area);
            if (Vector3.Dot(normal, center - Center) < 0) normal = -normal;
            total += area * density;
            faces.Add((a, u, v, normal, total));
        }
        return faces.Count == 0 ? null : new WorldHairRoots(faces.ToArray());

        static bool InScalp(Vector3 p) => p.Y >= 1.53f && Math.Abs(p.X) <= .074f;
    }

    /// <summary>The root of one strand and the outward direction of the skin there; the same strand always gives the same root.</summary>
    public (Vector3 Root, Vector3 Normal) At(int strand)
    {
        var rank = strand + .5;
        var area = Fraction(rank * .61803398875) * _faces[^1].Limit;
        var low = 0;
        var high = _faces.Length - 1;
        while (low < high)
        {
            var mid = (low + high) / 2;
            if (area < _faces[mid].Limit) high = mid;
            else low = mid + 1;
        }
        var (origin, u, v, normal, _) = _faces[low];
        var radial = MathF.Sqrt((float)Fraction(rank * .569840291));
        var along = (float)Fraction(rank * .414213562);
        return (origin + u * (radial * (1 - along)) + v * (radial * along), normal);
    }

    /// <summary>The direction around the skull, zero at the face, and the angle down from the crown, in radians.</summary>
    public static (float Angle, float Latitude) Coordinates(Vector3 point)
    {
        var u = point.X / .081f;
        var v = (point.Z - Center.Z) / .103f;
        return (MathF.Atan2(u, v), MathF.Atan2(MathF.Sqrt(u * u + v * v), (point.Y - Center.Y) / .093f));
    }

    /// <summary>How far down from the crown hair grows in one direction, in radians.</summary>
    public static float Hairline(float angle)
    {
        var front = Math.Max(0, MathF.Cos(angle));
        return 1.89f - .85f * (front * front * front);
    }

    private static double Fraction(double value) => value - Math.Floor(value);
}
