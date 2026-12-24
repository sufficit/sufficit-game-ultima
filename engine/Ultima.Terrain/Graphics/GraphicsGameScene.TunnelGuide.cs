using System.Numerics;
using System.Text.Json;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The tunnel points chosen so far, as the Babylon.js game shows them: an amber line just above the ground, or a
    // short post while there is a single point. It leaves with the last point or when the tool changes.
    private const float TunnelGuideLift = .2f, TunnelGuidePost = .35f, TunnelGuideRadius = .03f;
    private readonly List<Node> _tunnelGuide = [];
    private Material? _tunnelGuideGlow;

    private void DrawTunnelGuide(JsonElement points)
    {
        ClearTunnelGuide();
        var path = new List<Vector3>();
        foreach (var point in points.EnumerateArray())
            path.Add(ToGraphics(Number(point, "x"), Number(point, "y") + TunnelGuideLift, Number(point, "z")));
        if (path.Count == 1) path.Add(path[0] + new Vector3(0, TunnelGuidePost, 0));
        for (var i = 1; i < path.Count; i++)
        {
            var step = path[i] - path[i - 1];
            var length = step.Length();
            if (length < .001f) continue;
            _tunnelGuideGlow ??= new Material { Name = "tunnel-guide", BaseColorFactor = new(0, 0, 0, 1), EmissiveFactor = new(1, .8f, .33f), MetallicFactor = 0, RoughnessFactor = 1 };
            _tunnelGuide.Add(Scene.Add(new Node("tunnel-guide")
            {
                Mesh = MeshBuilder.ToMesh("tunnel-guide", GraphicsShapes.Cylinder(length, TunnelGuideRadius, TunnelGuideRadius, 6, _tunnelGuideGlow)),
                Translation = (path[i] + path[i - 1]) / 2, Rotation = FromUp(step / length),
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
