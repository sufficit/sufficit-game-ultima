using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The objects around the player: collision circles and steppable triangles for the movement solver, and the shapes
/// the camera must not look through. It uses no renderer type; a view adds each copy it shows (renderer axes, Z
/// mirrored).
/// </summary>
internal sealed class PlayerObstacles
{
    // One blocking copy, with a sphere around it to skip distant ones.
    private readonly record struct CameraBlocker(ObstacleShape Shape, Vector3 Translation, Quaternion Rotation, Vector3 Scale,
        Vector3 Center, float Radius);

    private readonly List<double> _colliders = [];
    private readonly List<double> _steps = [];
    private readonly List<CameraBlocker> _cameraBlockers = [];

    /// <summary>Objects blocking the player.</summary>
    internal int Count { get; private set; }

    /// <summary>Six values per circle, for PlayerMovement.</summary>
    internal double[] Colliders => [.. _colliders];

    /// <summary>The blocks of low objects, for PlayerStepSurfaces.</summary>
    internal double[] Steps => [.. _steps];

    internal void Clear()
    {
        _colliders.Clear();
        _steps.Clear();
        _cameraBlockers.Clear();
        Count = 0;
    }

    /// <summary>Adds one copy. The camera meets <paramref name="cameraShape"/> when given, else the same shape.</summary>
    internal void Add(string asset, ObstacleShape shape, ObstacleShape? cameraShape, double radius,
        Vector3 translation, Quaternion rotation, Vector3 scale)
    {
        if (!shape.Append(_colliders, _steps, translation, rotation, scale, radius, WorldObstacleRules.TrunkScale(asset), Count)) return;
        AddCameraBlocker(cameraShape ?? shape, translation, rotation, scale);
        Count++;
    }

    /// <summary>Adds the copies of a scatter that are in the garden, except the one being carried (-1 for none).</summary>
    internal void Add(WorldScatterSet set, int carried)
    {
        if (set.Shape is not { } shape) return;
        for (var i = 0; i < set.Count; i++)
            if (i != carried && set.IsShown(i))
                Add(set.Asset, shape, set.CameraShape, set.Radius, set.Translation(i), set.Rotation(i), set.Scale(i));
    }

    /// <summary>Adds a copy that stops the camera and not the player.</summary>
    internal void AddCameraBlocker(ObstacleShape shape, Vector3 translation, Quaternion rotation, Vector3 scale)
    {
        var (min, max) = shape.WorldBounds(translation, rotation, scale);
        _cameraBlockers.Add(new(shape, translation, rotation, scale, (min + max) / 2, (max - min).Length() / 2));
    }

    /// <summary>Distance along a unit ray to the nearest camera blocker, or <paramref name="length"/> when none is nearer.</summary>
    internal float CameraHit(Vector3 origin, Vector3 direction, float length)
    {
        foreach (var blocker in _cameraBlockers)
        {
            var toCenter = blocker.Center - origin;
            var nearest = origin + direction * Math.Clamp(Vector3.Dot(toCenter, direction), 0, length);
            if (Vector3.DistanceSquared(nearest, blocker.Center) > blocker.Radius * blocker.Radius) continue;
            length = blocker.Shape.Hit(origin, direction, length, blocker.Translation, blocker.Rotation, blocker.Scale);
        }
        return length;
    }
}
