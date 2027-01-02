using System.Numerics;
using System.Text.Json;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The tunnel points chosen so far as an amber line; the engine chooses its pieces and look (WorldTunnelGuide), keeps
    // them and says which to draw and remove (WorldTunnelGuideLayer). It leaves with the last point or when the tool changes.
    private WorldTunnelGuideLayer<Node>? _tunnelGuideLayer;
    private WorldTunnelGuideLayer<Node> TunnelGuide => _tunnelGuideLayer ??= new(DrawTunnelPiece, node => Scene.Nodes.Remove(node));
    private Material? _tunnelGuideGlow;

    private void ShowTunnelGuide(JsonElement points)
    {
        var chosen = new List<WorldTunnelGuide.Point>();
        foreach (var point in points.EnumerateArray()) chosen.Add(new(Number(point, "x"), Number(point, "y"), Number(point, "z")));
        TunnelGuide.Show(chosen);
    }

    private Node DrawTunnelPiece(WorldTunnelGuide.Segment piece)
    {
        Vector3 start = ToGraphics(piece.From.X, piece.From.Y, piece.From.Z), end = ToGraphics(piece.To.X, piece.To.Y, piece.To.Z);
        var step = end - start;
        var length = step.Length();
        _tunnelGuideGlow ??= new Material { Name = "tunnel-guide", BaseColorFactor = new(0, 0, 0, 1), EmissiveFactor = WorldTunnelGuide.Glow, MetallicFactor = 0, RoughnessFactor = 1 };
        return Scene.Add(new Node("tunnel-guide")
        {
            Mesh = MeshBuilder.ToMesh("tunnel-guide", GraphicsShapes.Cylinder(length, WorldTunnelGuide.Radius, WorldTunnelGuide.Radius, WorldTunnelGuide.Sides, _tunnelGuideGlow)),
            Translation = (start + end) / 2, Rotation = FromUp(step / length),
        });
    }

    // The turn that takes the vertical axis to a unit direction.
    private static Quaternion FromUp(Vector3 direction) =>
        direction.Y < -.9999f
            ? Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI)
            : Quaternion.Normalize(new Quaternion(Vector3.Cross(Vector3.UnitY, direction), 1 + direction.Y));
}
