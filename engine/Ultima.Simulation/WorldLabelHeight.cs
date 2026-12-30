namespace Ultima.Terrain;

/// <summary>
/// How high above the feet the labels of a body stand, in metres. A seated body lowers them by the same drop as its
/// pose. It uses no renderer type.
/// </summary>
internal static class WorldLabelHeight
{
    private const float Standing = 1.925f, TaskGap = .19f;

    /// <summary>The name plate of a player or scene character.</summary>
    internal static float Name(float drop) => Standing - drop;

    /// <summary>The task line of a scene character, just under its name.</summary>
    internal static float Task(float drop) => Standing - TaskGap - drop;
}
