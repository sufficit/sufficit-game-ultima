using System.Numerics;

namespace Ultima.Terrain;

/// <summary>The rock slab over one closed excavation, centred on its translation (renderer axes, Z mirrored).</summary>
internal sealed class WorldCarveRoof(string id, float radius, Vector3 translation, ObstacleShape shape)
{
    /// <summary>Resource id: the roof leaves the garden once collected.</summary>
    internal string Id => id;
    internal float Radius => radius;
    internal Vector3 Translation => translation;
    internal ObstacleShape Shape => shape;
    internal bool Shown { get; set; } = true;
}
