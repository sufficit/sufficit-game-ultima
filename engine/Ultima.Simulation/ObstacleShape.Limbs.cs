using System.Numerics;

namespace Ultima.Terrain;

// An asset that blocks at its trunk (WorldItem.TrunkRadius) has limbs the trunk circle leaves out. Each limb becomes small
// circles with their own height span, so the player stops at a low branch, and passes under a high one or beside it.
internal sealed partial class ObstacleShape
{
    /// <summary>Side of the cells that split a limb, in metres at scale 1. Narrower than the player's body.</summary>
    private const float LimbCell = .2f;
    /// <summary>Limbs starting higher above the base than this, in metres, never meet a player.</summary>
    private const double LimbReach = 2.5;
    private readonly Vector3[] _wood;
    private List<(Vector3 Min, Vector3 Max)>? _limbs;

    private void AppendLimbs(List<double> colliders, Vector3 translation, Quaternion rotation, Vector3 scale, int label)
    {
        foreach (var (min, max) in _limbs ??= Limbs())
        {
            if ((min.Y - _min.Y) * scale.Y > LimbReach) continue;
            var center = Vector3.Transform((min + max) / 2 * scale, rotation) + translation;
            var radius = Math.Max(WorldObstacleRules.MinimumRadius,
                Math.Min((max.X - min.X) * Math.Abs(scale.X), (max.Z - min.Z) * Math.Abs(scale.Z)) / 2);
            colliders.AddRange([center.X, -center.Z, radius, translation.Y + min.Y * scale.Y, translation.Y + max.Y * scale.Y, label + PlayerMovement.LimbMark]);
        }
    }

    // The wood without its trunk (the tallest connected piece), as the bounds of what each cell holds.
    private List<(Vector3 Min, Vector3 Max)> Limbs()
    {
        var ids = new Dictionary<Vector3, int>();
        var parents = new List<int>();
        var corners = new int[_wood.Length];
        for (var i = 0; i < _wood.Length; i++)
        {
            if (!ids.TryGetValue(_wood[i], out var id))
            {
                ids[_wood[i]] = id = parents.Count;
                parents.Add(id);
            }
            corners[i] = id;
        }
        for (var i = 0; i + 2 < corners.Length; i += 3)
        {
            parents[Root(corners[i + 1])] = Root(corners[i]);
            parents[Root(corners[i + 2])] = Root(corners[i]);
        }

        var spans = new Dictionary<int, (float Min, float Max)>();
        foreach (var (point, id) in ids)
        {
            var root = Root(id);
            var span = spans.GetValueOrDefault(root, (point.Y, point.Y));
            spans[root] = (Math.Min(span.Item1, point.Y), Math.Max(span.Item2, point.Y));
        }
        if (spans.Count < 2) return [];
        var trunk = spans.MaxBy(span => span.Value.Max - span.Value.Min).Key;

        var cells = new Dictionary<(int, int, int), (Vector3 Min, Vector3 Max)>();
        for (var i = 0; i + 2 < corners.Length; i += 3)
        {
            if (Root(corners[i]) == trunk) continue;
            Vector3 a = _wood[i], ab = _wood[i + 1] - a, ac = _wood[i + 2] - a;
            // Long triangles are sampled so no cell along the limb is skipped.
            var longest = Math.Max(ab.Length(), Math.Max(ac.Length(), (ac - ab).Length()));
            var steps = Math.Max(1, (int)MathF.Ceiling(longest / (LimbCell / 2)));
            for (var u = 0; u <= steps; u++)
                for (var v = 0; u + v <= steps; v++)
                {
                    var point = a + ab * ((float)u / steps) + ac * ((float)v / steps);
                    var key = ((int)MathF.Floor(point.X / LimbCell), (int)MathF.Floor(point.Y / LimbCell), (int)MathF.Floor(point.Z / LimbCell));
                    cells[key] = cells.TryGetValue(key, out var cell) ? (Vector3.Min(cell.Min, point), Vector3.Max(cell.Max, point)) : (point, point);
                }
        }
        return [.. cells.Values];

        int Root(int id)
        {
            while (parents[id] != id) id = parents[id] = parents[parents[id]];
            return id;
        }
    }
}
