using System.Numerics;

namespace Ultima.Terrain;

/// <summary>How the mark of what can be collected looks, whatever draws it: a golden glow, or a ring on the ground.</summary>
internal static class WorldCollectMark
{
    /// <summary>The light the mark gives.</summary>
    internal static Vector3 Glow { get; } = new(.95f, .75f, .20f);

    /// <summary>How opaque the mark is, from 0 to 1.</summary>
    internal const float Opacity = .45f;

    /// <summary>How thick the ring on the ground is, in metres.</summary>
    internal const float RingThickness = .06f;

    /// <summary>Sides of the ring on the ground.</summary>
    internal const int RingSides = 32;
}
