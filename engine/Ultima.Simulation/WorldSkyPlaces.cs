using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// Where the sun, the moon and the painted sky stand around the eye, which of them show and how light the sky is. The
/// view calls <see cref="Place"/> once per drawn frame, after the camera. Places use the view's axes, where Z points
/// against the world's.
/// </summary>
internal sealed class WorldSkyPlaces
{
    private double _level = -1;

    /// <summary>The place of the disc.</summary>
    internal Vector3 Sun { get; private set; }

    /// <summary>The place of the disc.</summary>
    internal Vector3 Moon { get; private set; }

    /// <summary>The rotation that turns the lit face of the moon to the sun.</summary>
    internal Quaternion MoonFacing { get; private set; } = Quaternion.Identity;

    /// <summary>Whether the disc is bright enough to show.</summary>
    internal bool SunShows { get; private set; }

    /// <summary>Whether the disc is bright enough to show.</summary>
    internal bool MoonShows { get; private set; }

    /// <summary>Whether the painted sky shows: the first frame has no light yet.</summary>
    internal bool PaintShows => _level > 0;

    /// <summary>The linear base colour of the painted sky.</summary>
    internal Vector4 Tint => WorldSkyPaint.Tint(_level);

    /// <summary>Places the sky around the eye and returns whether the light of the painted sky changed.</summary>
    /// <param name="light">The frame <see cref="WorldLighting"/> wrote.</param>
    /// <param name="eye">The place of the camera, in the view's axes.</param>
    internal bool Place(ReadOnlySpan<double> light, Vector3 eye)
    {
        var sun = Direction(light[WorldLighting.Sky..]);
        Sun = eye + sun * WorldSkyDisc.Distance;
        Moon = eye + Direction(light[(WorldLighting.Sky + 3)..]) * WorldSkyDisc.Distance;
        MoonFacing = WorldMoonPhase.Facing(sun);
        SunShows = WorldSkyDisc.Shows(light[WorldLighting.SunDisc]);
        MoonShows = WorldSkyDisc.Shows(light[WorldLighting.Moon]);
        if (_level == light[WorldLighting.SkyLevel]) return false;
        _level = light[WorldLighting.SkyLevel];
        return true;
    }

    private static Vector3 Direction(ReadOnlySpan<double> sky) => new((float)sky[0], (float)sky[1], (float)-sky[2]);
}
