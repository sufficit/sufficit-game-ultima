using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// Placed koi swim in slow circles around the point where they were placed. The movement is only visual: every player
/// sees their own phase, and the server keeps the placement's position. Engine coordinates.
/// </summary>
internal static class WorldKoiSwim
{
    internal const string Asset = "fauna.koi";

    /// <summary>Radius of the circle and how far the fish rises and sinks, in metres.</summary>
    internal const double Circle = .75, Rise = .04;

    /// <summary>Mean speed in metres per second and the widest wag of the body in radians.</summary>
    internal const double Speed = .35, Wag = .12;

    /// <summary>
    /// Offset from the home and turn about the vertical axis at a time in milliseconds; at turn zero the fish faces -X.
    /// </summary>
    internal static (double X, double Y, double Z, double Turn) At(double homeX, double homeZ, double milliseconds)
    {
        // Each home gives its own phase and pace, so a shoal does not move as one.
        var pace = 1 + .3 * Math.Sin(homeX * 5 - homeZ * 3);
        var angle = milliseconds / 1000 * Speed / Circle * pace + homeX * 2 - homeZ;
        var (sin, cos) = Math.SinCos(angle);
        // Turned along the circle, with a slight wag.
        var turn = -(Math.Atan2(cos, sin) + Wag * Math.Sin(milliseconds / 180 + homeX));
        return (cos * Circle, Math.Sin(angle * 1.7) * Rise, -sin * Circle, turn);
    }

    /// <summary>
    /// Where a placed object swims at a time (renderer axes, as the object's own place), or null when it is not a koi.
    /// Its home is the object's place, also after the ground under it is reshaped.
    /// </summary>
    internal static (Vector3 Translation, Quaternion Rotation)? Place(WorldPlacedObject placed, double milliseconds)
    {
        if (placed.Asset != Asset) return null;
        var home = placed.Translation;
        var swim = At(home.X, -home.Z, milliseconds);
        // Mirroring Z for the renderer reverses the turn.
        return (home + new Vector3((float)swim.X, (float)swim.Y, (float)-swim.Z),
            Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-swim.Turn));
    }
}
