using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Name labels above remote players: a small plate the engine paints (WorldLabelPlate). The engine keeps them and says
    // where each one stands and how it turns to the camera (WorldNameLabelLayer).
    private WorldNameLabelLayer<Node>? _nameLabelLayer;
    private WorldNameLabelLayer<Node> NameLabels => _nameLabelLayer ??= new(text => Scene.Add(Label(text)),
        serial => _remoteNodes[serial].Translation,
        serial => _castMembers.TryGetValue(serial, out var member) ? member.Pose.Drop : 0,
        PlaceLabel, label => Scene.Nodes.Remove(label));

    /// <summary>Name labels drawn, for the measurement probe.</summary>
    internal int LabelCount => NameLabels.Drawn.Count;

    private static void PlaceLabel(Node label, Vector3 position, float yaw)
    {
        label.Translation = position;
        label.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
    }

    private void PlaceLabels()
    {
        if (_renderer is not null) NameLabels.Place(_renderer.Camera.Position);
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
