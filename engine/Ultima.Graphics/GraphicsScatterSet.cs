using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>Draws a garden scatter with one stable renderer index per copy; the engine's set decides the rest.</summary>
internal sealed class GraphicsScatterSet(string idPrefix, string asset, Vector3[] translations, Quaternion[] rotations, Vector3[] scales,
    ObstacleShape? shape = null, double radius = 0, ObstacleShape? cameraShape = null, double foot = 0)
    : WorldScatterSet(idPrefix, asset, translations, rotations, scales, shape, radius, cameraShape, foot)
{
    internal NodeInstances Current { get; } = new(translations, rotations, scales);

    // Copies another node draws bent in their place (GraphicsShrubContact).
    private readonly HashSet<int> _bent = [];

    /// <summary>Leaves the drawing of a copy to its bent double, or takes it back.</summary>
    internal void Bend(int index, bool bent)
    {
        if (bent) _bent.Add(index);
        else _bent.Remove(index);
        OnShown(index);
    }

    protected override void OnPlaced(int index) => Current.Set(index, Translation(index), Rotation(index), Scale(index));

    // The renderer may already be encoding these indices when the shared map arrives.
    // Visibility applies to drawing, shadows and picking without replacing the instance buffer.
    protected override void OnShown(int index) => Current.SetVisible(index, IsShown(index) && !_bent.Contains(index));

    // Wide or lying objects would be buried on a slope if their whole length counted.
    private const float LargestFoot = .25f;

    /// <summary>
    /// How far a prototype reaches from its origin where it touches the ground (its lowest twentieth), up to 25 cm.
    /// </summary>
    internal static double FootOf(Mesh mesh)
    {
        float bottom = float.PositiveInfinity, top = float.NegativeInfinity, foot = 0;
        foreach (var primitive in mesh.Primitives)
            foreach (var point in primitive.Positions) (bottom, top) = (Math.Min(bottom, point.Y), Math.Max(top, point.Y));
        var limit = bottom + (top - bottom) * .05f;
        foreach (var primitive in mesh.Primitives)
            foreach (var point in primitive.Positions)
                if (point.Y <= limit) foot = Math.Max(foot, new Vector2(point.X, point.Z).Length());
        return Math.Min(foot, LargestFoot);
    }
}
