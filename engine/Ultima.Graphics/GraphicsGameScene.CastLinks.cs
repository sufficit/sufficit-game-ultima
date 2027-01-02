using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The engine says which lines and titles to draw and remove (WorldCastLinkLayer).
    private WorldCastLinkLayer<Node>? _castLinkLayer;
    private WorldCastLinkLayer<Node> CastLinks => _castLinkLayer ??= new(DrawCastLine, DrawCastTitle, DropCastLink);
    private static readonly Mesh CastLinkMesh = CreateCastLinkMesh();

    private static Mesh CreateCastLinkMesh()
    {
        var mesh = new Mesh { Name = "cast-exchange" };
        mesh.Primitives.Add(new MeshPrimitive
        {
            Positions = [Vector3.Zero, Vector3.UnitZ],
            Topology = PrimitiveTopology.Lines,
            Material = new Material { Name = mesh.Name, Unlit = true, DoubleSided = true,
                AlphaMode = AlphaMode.Blend, BaseColorFactor = WorldCastExchange.LineColour },
        });
        return mesh;
    }

    private Node DrawCastLine() => Scene.Add(new Node("cast-exchange") { Mesh = CastLinkMesh, Visible = false });

    private Node DrawCastTitle(string text)
    {
        var title = Scene.Add(Label(text, tall: WorldCastExchange.TitleTall, stateTone: WorldCastExchange.TitleTone));
        title.Visible = false;
        return title;
    }

    private void DropCastLink(Node node) => Scene.Nodes.Remove(node);

    private void PlaceCastLinks()
    {
        if (_renderer is null || CastLinks.Drawn.Count == 0) return;
        var player = ToGraphics(_sim.X, 0, _sim.Z);
        var eye = _renderer.Camera.Position;
        foreach (var (key, (line, caption, _)) in CastLinks.Drawn)
        {
            var a = _remoteNodes[key.From].Translation;
            var b = _remoteNodes[key.To].Translation;
            var span = WorldCastExchange.Line(a, b);
            line.Visible = span is not null;
            if (span is var (start, direction, length))
            {
                // The unit line runs along +Z. Scale to the current distance and aim it between the torso anchors.
                var up = MathF.Abs(direction.Y) > .99f ? Vector3.UnitX : Vector3.UnitY;
                line.LocalMatrix = Matrix4x4.CreateScale(1, 1, length) *
                    Matrix4x4.CreateWorld(start, -direction, up);
            }
            if (caption is null) continue;
            caption.Visible = WorldCastExchange.Readable(player.X, player.Z, a.X, a.Z, b.X, b.Z);
            if (!caption.Visible) continue;
            var center = WorldCastExchange.TitlePlace(a, b);
            caption.Translation = center;
            caption.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, WorldLabelTurn.Yaw(eye.X, eye.Z, center.X, center.Z));
        }
    }
}
