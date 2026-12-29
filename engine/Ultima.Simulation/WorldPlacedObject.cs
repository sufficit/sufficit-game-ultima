using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// One object placed on the map (renderer axes, Z mirrored). <paramref name="foot"/> is how far it reaches where it
/// touches the ground, at scale 1; an object with a height of its own does not follow the ground.
/// </summary>
internal sealed class WorldPlacedObject(string asset, Vector3 translation, Quaternion rotation, Vector3 scale,
    bool ownHeight, double foot, Func<ObstacleShape?> readShape)
{
    internal string Asset { get; } = asset;
    internal Vector3 Translation { get; private set; } = translation;
    internal Quaternion Rotation { get; } = rotation;
    internal Vector3 Scale { get; } = scale;

    /// <summary>Whether the object is in the garden: a collected one stays in the map until the server removes it.</summary>
    internal bool Shown { get; set; } = true;

    /// <summary>What the object blocks, read once, or null when it does not block.</summary>
    internal ObstacleShape? Shape => _shape ??= WorldObstacleRules.Label(Asset, true) is null ? null : readShape();
    private ObstacleShape? _shape;

    /// <summary>
    /// Rests the object on the lowest ground under its foot, so a slope shows no gap on its low side. Returns whether
    /// it moved.
    /// </summary>
    internal bool Ground(Func<double, double, double> height)
    {
        if (ownHeight) return false;
        var reach = foot * Math.Max(Scale.X, Scale.Z);
        var grounded = Translation with
        {
            Y = (float)(WorldScatterSet.Lowest(height, Translation.X, -Translation.Z, reach) - .02),
        };
        if (grounded == Translation) return false;
        Translation = grounded;
        return true;
    }
}
