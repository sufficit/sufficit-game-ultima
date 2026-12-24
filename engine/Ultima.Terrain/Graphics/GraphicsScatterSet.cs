using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>A garden scatter with one stable renderer index and resource id per copy.</summary>
internal sealed class GraphicsScatterSet(string idPrefix, string asset, Vector3[] translations, Quaternion[] rotations, Vector3[] scales,
    GraphicsObstacleShape? shape = null, double radius = 0)
{
    internal string Asset { get; } = asset;
    internal NodeInstances Current { get; } = new(translations, rotations, scales);
    internal int Hidden { get; private set; }

    /// <summary>What blocks the player at each copy, or null when the copies are walked through.</summary>
    internal GraphicsObstacleShape? Shape { get; } = shape;

    /// <summary>Radius of a round blocker per unit of scale, or 0 to follow the shape's footprint.</summary>
    internal double Radius { get; } = radius;

    internal string ResourceId(int index) => idPrefix + index;

    // The renderer may already be encoding these indices when the shared map arrives.
    // Visibility applies to drawing, shadows and picking without replacing the instance buffer.
    internal void Refresh(Func<double, double, string, bool> hidden)
    {
        var count = 0;
        for (var i = 0; i < Current.Count; i++)
        {
            var position = Current.Translation(i);
            var hide = hidden(position.X, -position.Z, ResourceId(i));
            Current.SetVisible(i, !hide);
            if (hide) count++;
        }
        Hidden = count;
    }
}
