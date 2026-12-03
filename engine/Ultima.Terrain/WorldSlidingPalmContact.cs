using System.Numerics;

namespace Ultima.Terrain;

/// <summary>Both hands advance along the held mesh in scaled local metres.</summary>
internal sealed class WorldSlidingPalmContact(double[] vertices, int[] indices, Vector3 scale, double[] start)
{
    private const float MaxGap = .15f, CacheTravel = .10f;
    private Vector3 _travel;
    private readonly Vector3[] _centers = [new(float.PositiveInfinity), new(float.PositiveInfinity)];
    private readonly List<int>[] _faces = [[], []];

    private ReadOnlySpan<int> NearbyFaces(int side, Vector3 goal)
    {
        var faces = _faces[side];
        if (Vector3.DistanceSquared(goal, _centers[side]) > CacheTravel * CacheTravel)
        {
            faces.Clear();
            _centers[side] = goal;
            var radius = new Vector3(MaxGap + CacheTravel);
            var min = goal - radius;
            var max = goal + radius;
            for (var i = 0; i + 2 < indices.Length; i += 3)
            {
                var a = Vertex(indices[i]);
                var b = Vertex(indices[i + 1]);
                var c = Vertex(indices[i + 2]);
                var lo = Vector3.Min(a, Vector3.Min(b, c));
                var hi = Vector3.Max(a, Vector3.Max(b, c));
                if (lo.X > max.X || lo.Y > max.Y || lo.Z > max.Z ||
                    hi.X < min.X || hi.Y < min.Y || hi.Z < min.Z) continue;
                faces.Add(indices[i]);
                faces.Add(indices[i + 1]);
                faces.Add(indices[i + 2]);
            }
        }
        return System.Runtime.InteropServices.CollectionsMarshal.AsSpan(faces);
    }

    private Vector3 Vertex(int index) =>
        new Vector3((float)vertices[index * 3], (float)vertices[index * 3 + 1], (float)vertices[index * 3 + 2]) * scale;

    internal bool TrySlide(WorldDrag.Point step, Span<double> result)
    {
        var travel = _travel + new Vector3((float)step.X, 0, (float)step.Z);
        var distance = travel.Length();
        // Shift the leading and trailing palms out of phase, continuously through reversal.
        const float stride = .24f;
        var phase = distance > 0 ? MathF.Sin(distance * MathF.Tau / stride) * stride / (MathF.Tau * distance) : 0;
        for (var side = 0; side < 2; side++)
        {
            var i = side * 3;
            var origin = new Vector3((float)start[i], (float)start[i + 1], (float)start[i + 2]);
            var goal = origin * scale + travel * (1 + (side == 0 ? phase : -phase));
            var anchor = WorldPalmContact.Anchor(goal, vertices, NearbyFaces(side, goal), scale);
            var error = anchor * scale - goal;
            if (!(error.LengthSquared() <= MaxGap * MaxGap)) return false;
            (result[i], result[i + 1], result[i + 2]) = (anchor.X, anchor.Y, anchor.Z);
        }
        _travel = travel;
        return true;
    }
}
