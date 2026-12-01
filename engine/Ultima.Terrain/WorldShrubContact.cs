namespace Ultima.Terrain;

// Body contact with shrubs (ported from game-shrub-contact.js): the nearest actor within reach presses a shrub, the
// pressure eases in fast and out slowly, and the contact point is kept in shrub-local metres so the shared prototype
// never moves. Each pressed shrub keeps [local x, local z, pressure, phase] for the vertex shader.
internal sealed class WorldShrubContact
{
    internal const int ShrubStride = 8;
    internal const int OutputStride = 5;
    private const double Turn = 2 * Math.PI;
    private readonly Dictionary<int, double[]> _states = [];

    /// <summary>
    /// Advances every shrub by <paramref name="dt"/> seconds. <paramref name="actors"/> are [x, y, z] per body;
    /// <paramref name="shrubs"/> are [id, x, y, z, yaw, scale x, scale y, scale z] per enabled instance; the extents are
    /// the prototype half sizes. Returns [shrub index, x, z, pressure, phase] for every shrub with a contact state.
    /// </summary>
    internal double[] Update(ReadOnlySpan<double> actors, ReadOnlySpan<double> shrubs, double extentX, double extentY,
        double extentZ, double dt)
    {
        var output = new List<double>();
        for (var s = 0; s + ShrubStride <= shrubs.Length; s += ShrubStride)
        {
            var id = (int)shrubs[s];
            double x = shrubs[s + 1], y = shrubs[s + 2], z = shrubs[s + 3], yaw = shrubs[s + 4];
            double scaleX = shrubs[s + 5], scaleY = shrubs[s + 6], scaleZ = shrubs[s + 7];
            var contactRadius = Math.Max(extentX * scaleX, extentZ * scaleZ) + .26;
            var top = y + extentY * 2 * scaleY;
            var nearest = -1;
            var distance = contactRadius;
            for (var a = 0; a + 2 < actors.Length; a += 3)
            {
                if (actors[a + 1] > top + .12 || actors[a + 1] + 1.25 < y) continue;
                var d = Math.Sqrt((actors[a] - x) * (actors[a] - x) + (actors[a + 2] - z) * (actors[a + 2] - z));
                if (d < distance) (distance, nearest) = (d, a);
            }
            if (!_states.TryGetValue(id, out var state))
            {
                if (nearest < 0) continue;
                // [x, z, pressure, phase, touching]
                state = [0, 0, 0, (x * 2.36 + z * 7.05) % Turn, 0];
                _states[id] = state;
            }
            var blend = 1 - Math.Exp(-dt * (nearest >= 0 ? 18 : 3.6));
            var pressure = nearest >= 0 ? Math.Min(1, (contactRadius - distance) / .29) : 0;
            if (nearest >= 0)
            {
                double sin = Math.Sin(yaw), cos = Math.Cos(yaw);
                double dx = actors[nearest] - x, dz = actors[nearest + 2] - z;
                var localX = (dx * cos - dz * sin) / scaleX;
                var localZ = (dx * sin + dz * cos) / scaleZ;
                if (state[4] == 0 && state[2] < .12)
                {
                    state[0] = localX;
                    state[1] = localZ;
                    state[3] = (state[3] + 2.399963) % Turn;
                }
                else
                {
                    state[0] += (localX - state[0]) * blend;
                    state[1] += (localZ - state[1]) * blend;
                }
            }
            state[4] = nearest >= 0 ? 1 : 0;
            state[2] += (pressure - state[2]) * blend;
            if (nearest < 0 && state[2] < .002) state[2] = 0;
            output.AddRange([s / ShrubStride, state[0], state[1], state[2], state[3]]);
        }
        return [.. output];
    }

    /// <summary>
    /// Stem attachment of every leaf vertex: the leaf cards of the pinned atlas (V of at least 0.125; the first eighth is
    /// stems and berries) share the average of their bottom edge, other vertices keep their own position.
    /// </summary>
    internal static float[] LeafAnchors(ReadOnlySpan<double> positions, ReadOnlySpan<double> uvs, ReadOnlySpan<int> triangles)
    {
        var anchors = new float[positions.Length];
        for (var i = 0; i < positions.Length; i++) anchors[i] = (float)positions[i];
        if (uvs.IsEmpty) return anchors;
        var parents = new int[positions.Length / 3];
        for (var i = 0; i < parents.Length; i++) parents[i] = i;
        int Find(int i)
        {
            while (parents[i] != i)
            {
                parents[i] = parents[parents[i]];
                i = parents[i];
            }
            return i;
        }
        var leaves = new List<int>();
        var seen = new HashSet<int>();
        for (var i = 0; i + 2 < triangles.Length; i += 3)
        {
            int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
            if (Math.Min(uvs[a * 2 + 1], Math.Min(uvs[b * 2 + 1], uvs[c * 2 + 1])) < .125) continue;
            parents[Find(b)] = Find(a);
            parents[Find(c)] = Find(a);
            foreach (var v in (ReadOnlySpan<int>)[a, b, c]) if (seen.Add(v)) leaves.Add(v);
        }
        var bases = new Dictionary<int, (double V, double X, double Y, double Z, int Count)>();
        foreach (var index in leaves)
        {
            var group = Find(index);
            var v = uvs[index * 2 + 1];
            if (!bases.TryGetValue(group, out var origin) || v > origin.V) origin = (v, 0, 0, 0, 0);
            // The bottom edge of the card meets the stem: average its corners.
            if (v == origin.V)
                origin = (v, origin.X + positions[index * 3], origin.Y + positions[index * 3 + 1], origin.Z + positions[index * 3 + 2], origin.Count + 1);
            bases[group] = origin;
        }
        foreach (var index in leaves)
        {
            var origin = bases[Find(index)];
            anchors[index * 3] = (float)(origin.X / origin.Count);
            anchors[index * 3 + 1] = (float)(origin.Y / origin.Count);
            anchors[index * 3 + 2] = (float)(origin.Z / origin.Count);
        }
        return anchors;
    }
}
