using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private readonly Dictionary<(int From, int To), (Node Line, Node? Caption, string Title)> _castLinks = [];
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

    private void SyncCastLinks(Dictionary<(int From, int To), string> active)
    {
        foreach (var key in _castLinks.Keys.Where(key => !active.ContainsKey(key)).ToArray())
        {
            var (line, caption, _) = _castLinks[key];
            Scene.Nodes.Remove(line);
            if (caption is not null) Scene.Nodes.Remove(caption);
            _castLinks.Remove(key);
        }
        foreach (var (key, title) in active)
        {
            var text = WorldLabelFont.Plain(title, WorldCastExchange.TitleLetters).Trim();
            var (line, caption, previous) = _castLinks.GetValueOrDefault(key);
            line ??= Scene.Add(new Node("cast-exchange") { Mesh = CastLinkMesh, Visible = false });
            if (previous != text)
            {
                if (caption is not null) Scene.Nodes.Remove(caption);
                caption = text.Length == 0 ? null : Scene.Add(Label(text, tall: WorldCastExchange.TitleTall, stateTone: WorldCastExchange.TitleTone));
                if (caption is not null) caption.Visible = false;
            }
            _castLinks[key] = (line, caption, text);
        }
    }

    private void PlaceCastLinks()
    {
        if (_renderer is null || _castLinks.Count == 0) return;
        var player = ToGraphics(_sim.X, 0, _sim.Z);
        var eye = _renderer.Camera.Position;
        foreach (var (key, (line, caption, _)) in _castLinks)
        {
            var a = _remoteNodes[key.From].Translation;
            var b = _remoteNodes[key.To].Translation;
            var offset = b - a;
            var length = offset.Length();
            line.Visible = length > .001f;
            if (line.Visible)
            {
                // The unit line runs along +Z. Scale to the current distance and aim it between the torso anchors.
                var direction = offset / length;
                var up = MathF.Abs(direction.Y) > .99f ? Vector3.UnitX : Vector3.UnitY;
                line.LocalMatrix = Matrix4x4.CreateScale(1, 1, length) *
                    Matrix4x4.CreateWorld(a + Vector3.UnitY * WorldCastExchange.LineHeight, -direction, up);
            }
            if (caption is null) continue;
            caption.Visible = WorldCastExchange.Readable(player.X, player.Z, a.X, a.Z, b.X, b.Z);
            if (!caption.Visible) continue;
            var center = (a + b) * .5f + Vector3.UnitY * WorldCastExchange.TitleHeight;
            caption.Translation = center;
            caption.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, WorldLabelTurn.Yaw(eye.X, eye.Z, center.X, center.Z));
        }
    }
}
