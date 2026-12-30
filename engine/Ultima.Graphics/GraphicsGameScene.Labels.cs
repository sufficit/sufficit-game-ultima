using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Name labels above remote players: a small plate the engine paints (WorldLabelPlate), turned to the
    // camera every frame, at the height the engine gives (WorldLabelHeight).
    private const int LabelLimit = 24;
    private readonly Dictionary<Node, Node> _labels = [];

    /// <summary>Name labels drawn, for the measurement probe.</summary>
    internal int LabelCount => _labels.Count;

    private void SetLabel(Node body, string? name)
    {
        RemoveLabel(body);
        var text = WorldLabelFont.Plain(name ?? "", LabelLimit).Trim();
        if (text.Length > 0) _labels[body] = Scene.Add(Label(text));
    }

    private void RemoveLabel(Node body)
    {
        if (_labels.Remove(body, out var label)) Scene.Nodes.Remove(label);
    }

    // A body replaced by another (the stand-in giving way to the model) keeps its label.
    private void MoveLabel(Node from, Node to)
    {
        if (_labels.Remove(from, out var label)) _labels[to] = label;
    }

    // Each frame: every label stands above its body and faces the camera.
    private void PlaceLabels()
    {
        if (_renderer is null || _labels.Count == 0) return;
        var eye = _renderer.Camera.Position;
        foreach (var (body, label) in _labels)
        {
            var position = body.Translation + new Vector3(0, WorldLabelHeight.Name(CastLabelDrop(body)), 0);
            label.Translation = position;
            label.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, WorldLabelTurn.Yaw(eye.X, eye.Z, position.X, position.Z));
        }
    }

    private static Node Label(string text, float? worldWidth = null, float tall = .22f, uint? stateTone = null)
    {
        var plate = WorldLabelPlate.Paint(text, stateTone);
        var image = Image.FromPixels(plate.Width, plate.Height, plate.Pixels, name: "label-" + text);
        return LabelPlane(image, worldWidth ?? tall * plate.Width / plate.Height, tall);
    }

    private static Node LabelPlane(Image image, float width, float tall)
    {
        var texture = new TextureReference { Texture = new Texture { Name = image.Name, Image = image } };
        var material = new Material
        {
            Name = image.Name, BaseColorTexture = texture, EmissiveTexture = texture, EmissiveFactor = Vector3.One, MetallicFactor = 0, RoughnessFactor = 1,
            AlphaMode = AlphaMode.Blend, DoubleSided = true,
        };
        // 22 cm tall, centred above the head; the texture's first row is the top of the plate.
        var half = width / 2;
        var primitive = new MeshPrimitive
        {
            Positions = [new(-half, 0, 0), new(half, 0, 0), new(half, tall, 0), new(-half, tall, 0)],
            Normals = [Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitZ],
            Indices = [0, 1, 2, 0, 2, 3],
            Material = material,
        };
        primitive.TexCoords.Add([new(0, 1), new(1, 1), new(1, 0), new(0, 0)]);
        var mesh = new Mesh { Name = image.Name };
        mesh.Primitives.Add(primitive);
        return new Node(image.Name) { Mesh = mesh };
    }
}
