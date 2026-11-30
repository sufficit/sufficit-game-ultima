namespace Ultima.Terrain;

/// <summary>
/// Camera placement against the ground: how far a camera may sit along a ray before the drawn terrain
/// or a tunnel wall comes within <see cref="Clearance"/>, and the close and first-person views.
/// </summary>
internal static class PlayerCameraTrace
{
    /// <summary>Space kept between the camera and any surface, in metres.</summary>
    internal const double Clearance = .28;
    /// <summary>Spacing of the ground samples along the ray, in metres.</summary>
    internal const double SampleStep = .25;
    /// <summary>Shortest camera distance allowed by a blocked ray.</summary>
    internal const double MinimumDistance = .12;
    /// <summary>A close camera nearer than this to its target hides the player's own body.</summary>
    internal const double HideBodyDistance = .38;
    /// <summary>Lowest first-person eye height above the root, reached while lying.</summary>
    internal const double LowestEye = .23;

    /// <summary>
    /// Camera distance allowed along a unit direction of the given length. <paramref name="hit"/> is the
    /// nearest mesh hit already found (or the length); <paramref name="volumes"/> holds one tunnel sample
    /// per step (1 open, 2 blocked) or is empty; <paramref name="ground"/> gives the drawn ground height.
    /// </summary>
    internal static double Limit(double x, double y, double z, double dx, double dy, double dz, double length,
        double hit, ReadOnlySpan<byte> volumes, ITerrainGround ground)
    {
        var distance = hit;
        var intervals = (int)Math.Ceiling(distance / SampleStep);
        for (var interval = 1; interval <= intervals; interval++)
        {
            var t = Math.Min(interval * SampleStep, distance);
            var volume = interval - 1 < volumes.Length ? volumes[interval - 1] : (byte)0;
            var blocked = volume != 0
                ? volume == 2
                : y + dy * t < ground.Height(x + dx * t, z + dz * t) + Clearance;
            if (!blocked) continue;
            distance = t;
            break;
        }
        return distance < length ? Math.Max(MinimumDistance, distance - Clearance) : length;
    }

    /// <summary>First-person eye height above the root, lowered by the prone and sitting posture weights.</summary>
    internal static double EyeOffset(double eyeHeight, double prone, double sit)
        => Math.Max(LowestEye, eyeHeight - prone * 1.35 - sit * .6);

    /// <summary>First-person yaw that looks where the orbit camera at <paramref name="alpha"/> looks.</summary>
    internal static double FirstPersonYaw(double alpha) => Math.Atan2(-Math.Cos(alpha), -Math.Sin(alpha));
}
