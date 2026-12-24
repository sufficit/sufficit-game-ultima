using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// The measured geometry of a blocking object in its own space (renderer axes, Z mirrored). It turns each drawn copy
/// into the engine's collision circles (WorldObstacleRules) and, for low objects, into the triangles the feet stand on
/// (PlayerStepSurfaces).
/// </summary>
internal sealed class GraphicsObstacleShape
{
    /// <summary>Taller objects, in metres, cannot be stepped on and upload no triangles.</summary>
    internal const double StepHeight = 1.5;
    private readonly Vector3[] _triangles;
    private readonly Vector3 _min, _max;

    private GraphicsObstacleShape(List<Vector3> triangles)
    {
        _triangles = [.. triangles];
        (_min, _max) = (new(float.PositiveInfinity), new(float.NegativeInfinity));
        foreach (var point in _triangles) (_min, _max) = (Vector3.Min(_min, point), Vector3.Max(_max, point));
    }

    internal static GraphicsObstacleShape From(Mesh mesh)
    {
        var triangles = new List<Vector3>();
        Collect(mesh, Matrix4x4.Identity, triangles);
        return new(triangles);
    }

    /// <summary>Every mesh under a node, relative to the node's own transform.</summary>
    internal static GraphicsObstacleShape From(Node root)
    {
        var triangles = new List<Vector3>();
        if (Matrix4x4.Invert(root.WorldMatrix, out var toLocal))
            foreach (var part in root.Traverse())
                if (part.Mesh is { } mesh) Collect(mesh, part.WorldMatrix * toLocal, triangles);
        return new(triangles);
    }

    private static void Collect(Mesh mesh, Matrix4x4 matrix, List<Vector3> triangles)
    {
        foreach (var primitive in mesh.Primitives)
        {
            if (primitive.Topology is not (PrimitiveTopology.Triangles or PrimitiveTopology.TriangleStrip or PrimitiveTopology.TriangleFan)) continue;
            foreach (var index in primitive.GetTriangleIndices()) triangles.Add(Vector3.Transform(primitive.Positions[index], matrix));
        }
    }

    /// <summary>
    /// Adds one copy: six values per circle to <paramref name="colliders"/> (x, z, radius, bottom, top, label) and one
    /// block to <paramref name="steps"/>. <paramref name="radius"/> above 0 makes one circle and
    /// <paramref name="trunk"/> above 0 replaces the footprint, both per unit of scale. Returns whether it blocks.
    /// </summary>
    internal bool Append(List<double> colliders, List<double> steps, Vector3 translation, Quaternion rotation, Vector3 scale,
        double radius, double trunk, int label)
    {
        if (_triangles.Length == 0) return false;
        double scaleX = Math.Abs(scale.X), scaleZ = Math.Abs(scale.Z);
        var halfX = trunk > 0 ? trunk * scaleX : (_max.X - _min.X) / 2 * scaleX;
        var halfZ = trunk > 0 ? trunk * scaleZ : (_max.Z - _min.Z) / 2 * scaleZ;
        double minY = translation.Y + _min.Y * scale.Y, maxY = translation.Y + _max.Y * scale.Y;
        // Copies only turn around Y; the renderer's turn is the engine's yaw mirrored.
        var yaw = -2 * Math.Atan2(rotation.Y, rotation.W);
        var circles = WorldObstacleRules.Circles(translation.X, -translation.Z, yaw, halfX, halfZ, minY, maxY, radius * scaleX);
        if (circles.Length == 0) return false;
        for (var i = 0; i < circles.Length; i += 3)
            colliders.AddRange([circles[i], circles[i + 1], circles[i + 2], minY, maxY, label]);
        if (maxY - minY <= StepHeight) AppendSteps(steps, translation, rotation, scale, minY, maxY);
        return true;
    }

    /// <summary>Axis-aligned bounds of the turned box of one copy, in renderer axes.</summary>
    internal (Vector3 Min, Vector3 Max) WorldBounds(Vector3 translation, Quaternion rotation, Vector3 scale)
    {
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        for (var corner = 0; corner < 8; corner++)
        {
            var local = new Vector3((corner & 1) == 0 ? _min.X : _max.X, (corner & 2) == 0 ? _min.Y : _max.Y, (corner & 4) == 0 ? _min.Z : _max.Z);
            var world = Vector3.Transform(local * scale, rotation) + translation;
            (min, max) = (Vector3.Min(min, world), Vector3.Max(max, world));
        }
        return (min, max);
    }

    /// <summary>
    /// Distance along a unit ray to the nearest triangle of one copy, from either side, or <paramref name="length"/>
    /// when none is nearer.
    /// </summary>
    internal float Hit(Vector3 origin, Vector3 direction, float length, Vector3 translation, Quaternion rotation, Vector3 scale)
    {
        if (scale.X == 0 || scale.Y == 0 || scale.Z == 0) return length;
        // The ray in the copy's own space. Its direction keeps the scale, so distances stay in metres.
        var back = Quaternion.Conjugate(rotation);
        var from = Vector3.Transform(origin - translation, back) / scale;
        var along = Vector3.Transform(direction, back) / scale;
        for (var i = 0; i + 2 < _triangles.Length; i += 3)
        {
            var corner = _triangles[i];
            Vector3 first = _triangles[i + 1] - corner, second = _triangles[i + 2] - corner;
            var p = Vector3.Cross(along, second);
            var determinant = Vector3.Dot(first, p);
            if (determinant == 0) continue;
            var offset = from - corner;
            var u = Vector3.Dot(offset, p) / determinant;
            if (u is < 0 or > 1) continue;
            var q = Vector3.Cross(offset, first);
            var v = Vector3.Dot(along, q) / determinant;
            if (v < 0 || u + v > 1) continue;
            var distance = Vector3.Dot(second, q) / determinant;
            if (distance >= 0 && distance < length) length = distance;
        }
        return length;
    }

    private void AppendSteps(List<double> steps, Vector3 translation, Quaternion rotation, Vector3 scale, double minY, double maxY)
    {
        var start = steps.Count;
        steps.AddRange([0, 0, 0, 0, minY, maxY, _triangles.Length / 3]);
        double minX = double.PositiveInfinity, maxX = double.NegativeInfinity, minZ = minX, maxZ = maxX;
        foreach (var point in _triangles)
        {
            var world = Vector3.Transform(point * scale, rotation) + translation;
            double x = world.X, z = -world.Z;
            (minX, maxX, minZ, maxZ) = (Math.Min(minX, x), Math.Max(maxX, x), Math.Min(minZ, z), Math.Max(maxZ, z));
            steps.Add(x);
            steps.Add(world.Y);
            steps.Add(z);
        }
        (steps[start], steps[start + 1], steps[start + 2], steps[start + 3]) = (minX, maxX, minZ, maxZ);
    }
}
