using System.Numerics;
using System.Text.Json.Nodes;

namespace Ultima.Tools;

internal static partial class PoseExport
{
    /// <summary>Node hierarchy with rest transforms and optional animated overrides.</summary>
    private sealed class Rig
    {
        private readonly JsonArray _nodes;
        private readonly Dictionary<int, int> _parents = [];

        internal Rig(JsonArray nodes)
        {
            _nodes = nodes;
            for (var i = 0; i < nodes.Count; i++)
                foreach (var child in nodes[i]!["children"]?.AsArray() ?? [])
                    _parents[child!.GetValue<int>()] = i;
        }

        // Joint names differ only in case between the supported rigs ("Head" and "head").
        internal int Find(string name)
        {
            for (var i = 0; i < _nodes.Count; i++)
                if (string.Equals(_nodes[i]!["name"]?.GetValue<string>(), name, StringComparison.OrdinalIgnoreCase)) return i;
            throw new InvalidDataException($"Joint {name} is missing.");
        }

        internal Matrix4x4 World(int node, IReadOnlyDictionary<(int Node, string Path), float[]>? pose)
        {
            var world = Local(node, pose);
            while (_parents.TryGetValue(node, out var parent))
            {
                world *= Local(parent, pose);
                node = parent;
            }
            return world;
        }

        // System.Numerics uses row vectors, so the local matrix is scale * rotation * translation.
        private Matrix4x4 Local(int node, IReadOnlyDictionary<(int Node, string Path), float[]>? pose)
        {
            var item = _nodes[node]!;
            var t = Pick(node, "translation", item["translation"], [0, 0, 0], pose);
            var r = Pick(node, "rotation", item["rotation"], [0, 0, 0, 1], pose);
            var s = Pick(node, "scale", item["scale"], [1, 1, 1], pose);
            return Matrix4x4.CreateScale(s[0], s[1], s[2]) *
                Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(new(r[0], r[1], r[2], r[3]))) *
                Matrix4x4.CreateTranslation(t[0], t[1], t[2]);
        }

        private static float[] Pick(int node, string path, JsonNode? rest, float[] fallback,
            IReadOnlyDictionary<(int Node, string Path), float[]>? pose)
        {
            if (pose is not null && pose.TryGetValue((node, path), out var animated)) return animated;
            return rest?.AsArray().Select(value => value!.GetValue<float>()).ToArray() ?? fallback;
        }
    }
}
