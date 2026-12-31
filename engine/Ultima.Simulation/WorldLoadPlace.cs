using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// Where a load stands: turns points between the world and the load's own unscaled space. Engine (left-handed) coordinates.
/// </summary>
internal readonly record struct WorldLoadPlace(Vector3 Translation, Quaternion Rotation, Vector3 Scale)
{
    /// <summary>A world point in the load's own space.</summary>
    internal Vector3 Local(Vector3 point) => Vector3.Transform(point - Translation, Quaternion.Inverse(Rotation)) / Scale;

    /// <summary>A point of the load's own space, where the load stands now.</summary>
    internal Vector3 World(Vector3 point) => Vector3.Transform(point * Scale, Rotation) + Translation;
}
