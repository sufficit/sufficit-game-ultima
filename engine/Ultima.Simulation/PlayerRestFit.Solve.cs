using System.Numerics;

namespace Ultima.Terrain;

internal static partial class PlayerRestFit
{
    internal static void Solve(ReadOnlySpan<double> input, Span<double> output)
    {
        var count = Joints.Length;
        Span<Vector3> points = stackalloc Vector3[count];
        for (var i = 0; i < count; i++)
            points[i] = new((float)input[i * 3], (float)input[i * 3 + 1], (float)input[i * 3 + 2]);
        var extras = input[(count * 3)..];
        var (yaw, weight) = (extras[0], (float)extras[1]);
        var actor = new Vector3((float)extras[2], (float)extras[3], (float)extras[4]);
        var (facing, support, scale) = ((float)extras[5], extras[6], extras[7]);
        var axes = Matrix4x4.CreateRotationY((float)yaw);

        var o = 0;
        foreach (var (node, child, direction) in Segments)
        {
            var current = Vector3.Normalize(points[child] - points[node]);
            var target = Vector3.Normalize(Vector3.TransformNormal(direction, axes));
            var turn = Quaternion.Slerp(Quaternion.Identity, FromUnitVectors(current, target), weight);
            RotateSubtree(points, node, turn);
            Write(output, ref o, turn);
        }
        Write(output, ref o, Quaternion.CreateFromAxisAngle(Vector3.TransformNormal(Vector3.UnitZ, axes), (float)(HeadRoll * weight)));
        Write(output, ref o, RelaxHand(points, 8, 9, 10, 11, 1, weight));
        Write(output, ref o, RelaxHand(points, 14, 15, 16, 17, -1, weight));

        // Centre the pelvis over the actor and rest it on the support.
        var pelvis = points[0];
        var local = Vector3.Transform(pelvis - actor, Matrix4x4.CreateRotationY(-facing));
        output[o++] = -local.X * weight;
        output[o++] = (support + PelvisRise * scale - pelvis.Y) * weight;
        output[o] = -local.Z * weight;
    }

    // Rolls the hand around its length to put its back on the ground.
    private static Quaternion RelaxHand(Span<Vector3> points, int hand, int middle, int index, int pinky, float palmSign, float weight)
    {
        var length = Vector3.Normalize(points[middle] - points[hand]);
        var across = points[index] - points[pinky];
        var normal = Vector3.Normalize(Vector3.Cross(across, length)) * palmSign;
        var target = Vector3.Normalize(Vector3.UnitY - length * length.Y);
        var side = Vector3.Cross(normal, target);
        var angle = MathF.Atan2(Vector3.Dot(side, length), Vector3.Dot(normal, target));
        return Quaternion.CreateFromAxisAngle(length, angle * weight);
    }

    // Rotates every listed descendant of a joint around it.
    private static void RotateSubtree(Span<Vector3> points, int root, Quaternion turn)
    {
        var pivot = points[root];
        for (var i = 0; i < points.Length; i++)
            if (IsDescendant(i, root)) points[i] = pivot + Vector3.Transform(points[i] - pivot, turn);
    }

    private static bool IsDescendant(int joint, int ancestor)
    {
        for (var parent = Parents[joint]; parent >= 0; parent = Parents[parent])
            if (parent == ancestor) return true;
        return false;
    }

    // The shortest rotation taking one unit vector onto another, in the renderer's convention.
    internal static Quaternion FromUnitVectors(Vector3 from, Vector3 to)
    {
        var r = Vector3.Dot(from, to) + 1;
        Vector3 axis;
        if (r < 1e-6f)
        {
            r = 0;
            axis = MathF.Abs(from.X) > MathF.Abs(from.Z) ? new(-from.Y, from.X, 0) : new(0, -from.Z, from.Y);
        }
        else axis = Vector3.Cross(from, to);
        return Quaternion.Normalize(new(axis, r));
    }

    private static void Write(Span<double> output, ref int o, Quaternion q)
    {
        (output[o], output[o + 1], output[o + 2], output[o + 3]) = (q.X, q.Y, q.Z, q.W);
        o += 4;
    }
}
