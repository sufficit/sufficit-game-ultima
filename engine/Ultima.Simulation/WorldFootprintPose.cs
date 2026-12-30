using System.Numerics;

namespace Ultima.Terrain;

/// <summary>Where a shoe touches the ground and how the print it leaves lies there, for a view whose north is -Z.</summary>
internal static class WorldFootprintPose
{
    /// <summary>Lowest point (engine coordinates) and heading of a shoe ellipsoid with these half sizes: [x, y, z, east, north].</summary>
    internal static double[] Sole(Matrix4x4 world, Vector3 half)
    {
        var x = new Vector3(world.M11, world.M12, world.M13) * half.X;
        var y = new Vector3(world.M21, world.M22, world.M23) * half.Y;
        var z = new Vector3(world.M31, world.M32, world.M33) * half.Z;
        var down = MathF.Max(1e-6f, MathF.Sqrt(x.Y * x.Y + y.Y * y.Y + z.Y * z.Y));
        var point = world.Translation - (x * x.Y + y * y.Y + z * z.Y) / down;
        double heading = Math.Max(1e-6, double.Hypot(z.X, z.Z));
        // The shoe points to the engine's +Z, which is -Z here.
        return [point.X, point.Y, -point.Z, -z.X / heading, z.Z / heading];
    }

    /// <summary>How a unit quad, toes to -Z, covers a print: opacity, then four corners as x, y, z in engine coordinates.</summary>
    internal static (Vector3 Translation, Quaternion Rotation, Vector3 Scale) Place(ReadOnlySpan<double> print)
    {
        Span<Vector3> corners = stackalloc Vector3[4];
        for (var i = 0; i < 4; i++) corners[i] = new((float)print[1 + i * 3], (float)print[2 + i * 3], -(float)print[3 + i * 3]);
        var forward = (corners[0] + corners[1] - corners[2] - corners[3]) / 2;
        var right = (corners[1] + corners[2] - corners[0] - corners[3]) / 2;
        var ahead = Vector3.Normalize(forward);
        var across = Vector3.Normalize(right - ahead * Vector3.Dot(right, ahead));
        var up = Vector3.Cross(across, ahead);
        var rotation = Quaternion.CreateFromRotationMatrix(new Matrix4x4(
            across.X, across.Y, across.Z, 0, up.X, up.Y, up.Z, 0, -ahead.X, -ahead.Y, -ahead.Z, 0, 0, 0, 0, 1));
        return ((corners[0] + corners[1] + corners[2] + corners[3]) / 4, rotation, new(right.Length(), 1, forward.Length()));
    }
}
