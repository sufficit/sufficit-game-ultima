using System.Numerics;
using System.Text.Json;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The tunnel points chosen so far as an amber line; the engine chooses its pieces (WorldTunnelGuide). It leaves
    // with the last point or when the tool changes.
    private const float TunnelGuideRadius = .03f;
    private readonly List<Node> _tunnelGuide = [];
    private Material? _tunnelGuideGlow;

    private void DrawTunnelGuide(JsonElement points)
    {
        ClearTunnelGuide();
        var chosen = new List<WorldTunnelGuide.Point>();
        foreach (var point in points.EnumerateArray()) chosen.Add(new(Number(point, "x"), Number(point, "y"), Number(point, "z")));
        foreach (var (from, to) in WorldTunnelGuide.Segments(chosen))
        {
            Vector3 start = ToGraphics(from.X, from.Y, from.Z), end = ToGraphics(to.X, to.Y, to.Z);
            var step = end - start;
            var length = step.Length();
            _tunnelGuideGlow ??= new Material { Name = "tunnel-guide", BaseColorFactor = new(0, 0, 0, 1), EmissiveFactor = new(1, .8f, .33f), MetallicFactor = 0, RoughnessFactor = 1 };
            _tunnelGuide.Add(Scene.Add(new Node("tunnel-guide")
            {
                Mesh = MeshBuilder.ToMesh("tunnel-guide", GraphicsShapes.Cylinder(length, TunnelGuideRadius, TunnelGuideRadius, 6, _tunnelGuideGlow)),
                Translation = (start + end) / 2, Rotation = FromUp(step / length),
            }));
        }
    }

    private void ClearTunnelGuide()
    {
        foreach (var node in _tunnelGuide) Scene.Nodes.Remove(node);
        _tunnelGuide.Clear();
    }

    // The turn that takes the vertical axis to a unit direction.
    private static Quaternion FromUp(Vector3 direction) =>
        direction.Y < -.9999f
            ? Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI)
            : Quaternion.Normalize(new Quaternion(Vector3.Cross(Vector3.UnitY, direction), 1 + direction.Y));
}
