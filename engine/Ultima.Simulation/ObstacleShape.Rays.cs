using System.Numerics;

namespace Ultima.Terrain;

// A tree of boxes over the triangles, so a camera ray tests a few of them instead of all: a detailed tree has 29,000.
internal sealed partial class ObstacleShape
{
    private const int LeafTriangles = 8;

    // A leaf has Count triangles from Start in _rayOrder; a branch has Count 0 and its children at Start and Start + 1.
    private struct RayBox
    {
        internal Vector3 Min, Max;
        internal int Start, Count;
    }

    private RayBox[]? _rayBoxes;
    private int[] _rayOrder = [];

    /// <summary>Distance in units of <paramref name="along"/> to the nearest triangle, or <paramref name="length"/>.</summary>
    private float Nearest(Vector3 from, Vector3 along, float length)
    {
        if (_triangles.Length < 3) return length;
        // Built on the first ray that comes near this object.
        var boxes = _rayBoxes ??= BuildRayBoxes();
        var inverse = new Vector3(Inverse(along.X), Inverse(along.Y), Inverse(along.Z));
        // Each branch halves its triangles or splits them in space at most MaxDepth deep.
        Span<int> pending = stackalloc int[MaxDepth + 2];
        var count = 1;
        pending[0] = 0;
        while (count > 0)
        {
            ref readonly var box = ref boxes[pending[--count]];
            Vector3 a = (box.Min - from) * inverse, b = (box.Max - from) * inverse;
            Vector3 near = Vector3.Min(a, b), far = Vector3.Max(a, b);
            var enter = Math.Max(0, Math.Max(near.X, Math.Max(near.Y, near.Z)));
            if (enter > Math.Min(length, Math.Min(far.X, Math.Min(far.Y, far.Z)))) continue;
            if (box.Count == 0)
            {
                pending[count++] = box.Start;
                pending[count++] = box.Start + 1;
                continue;
            }
            for (var i = box.Start; i < box.Start + box.Count; i++) length = HitTriangle(_rayOrder[i] * 3, from, along, length);
        }
        return length;
    }

    private const int MaxDepth = 40;

    // A finite stand-in for the axes the ray does not move along, so no product is NaN.
    private static float Inverse(float value) => MathF.Abs(value) < 1e-20f ? 1e20f : 1 / value;

    private float HitTriangle(int i, Vector3 from, Vector3 along, float length)
    {
        var corner = _triangles[i];
        Vector3 first = _triangles[i + 1] - corner, second = _triangles[i + 2] - corner;
        var p = Vector3.Cross(along, second);
        var determinant = Vector3.Dot(first, p);
        if (determinant == 0) return length;
        var offset = from - corner;
        var u = Vector3.Dot(offset, p) / determinant;
        if (u is < 0 or > 1) return length;
        var q = Vector3.Cross(offset, first);
        var v = Vector3.Dot(along, q) / determinant;
        if (v < 0 || u + v > 1) return length;
        var distance = Vector3.Dot(second, q) / determinant;
        return distance >= 0 && distance < length ? distance : length;
    }

    private RayBox[] BuildRayBoxes()
    {
        var total = _triangles.Length / 3;
        var order = new int[total];
        var centers = new Vector3[total];
        for (var i = 0; i < total; i++)
        {
            order[i] = i;
            centers[i] = (_triangles[i * 3] + _triangles[i * 3 + 1] + _triangles[i * 3 + 2]) / 3;
        }
        var boxes = new List<RayBox> { default };
        var work = new Stack<(int Box, int Start, int Count, int Depth)>();
        work.Push((0, 0, total, 0));
        while (work.TryPop(out var item))
        {
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity), low = min, high = max;
            for (var i = item.Start; i < item.Start + item.Count; i++)
            {
                var t = order[i] * 3;
                min = Vector3.Min(min, Vector3.Min(_triangles[t], Vector3.Min(_triangles[t + 1], _triangles[t + 2])));
                max = Vector3.Max(max, Vector3.Max(_triangles[t], Vector3.Max(_triangles[t + 1], _triangles[t + 2])));
                low = Vector3.Min(low, centers[order[i]]);
                high = Vector3.Max(high, centers[order[i]]);
            }
            // Room for rounding, also around flat boxes.
            var margin = new Vector3(1e-4f + (max - min).Length() * 1e-5f);
            var box = new RayBox { Min = min - margin, Max = max + margin, Start = item.Start, Count = item.Count };
            var middle = item.Count > LeafTriangles && item.Depth < MaxDepth ? Split(order, centers, item.Start, item.Count, low, high) : item.Start;
            if (middle > item.Start && middle < item.Start + item.Count)
            {
                (box.Start, box.Count) = (boxes.Count, 0);
                boxes.Add(default);
                boxes.Add(default);
                work.Push((box.Start, item.Start, middle - item.Start, item.Depth + 1));
                work.Push((box.Start + 1, middle, item.Start + item.Count - middle, item.Depth + 1));
            }
            boxes[item.Box] = box;
        }
        _rayOrder = order;
        return [.. boxes];
    }

    // Moves the triangles below the middle of the longest axis first and returns where the others start.
    private static int Split(int[] order, Vector3[] centers, int start, int count, Vector3 low, Vector3 high)
    {
        var size = high - low;
        var axis = size.X >= size.Y && size.X >= size.Z ? Vector3.UnitX : size.Y >= size.Z ? Vector3.UnitY : Vector3.UnitZ;
        var limit = Vector3.Dot((low + high) / 2, axis);
        var next = start;
        for (var i = start; i < start + count; i++)
            if (Vector3.Dot(centers[order[i]], axis) < limit)
            {
                (order[i], order[next]) = (order[next], order[i]);
                next++;
            }
        return next;
    }
}
