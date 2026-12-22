using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Name labels above remote players: a small plate with the name in the scene's own pixel font, turned to the
    // camera every frame, at the height the Babylon.js game puts them.
    private const double LabelHeight = 1.925;
    private const int LabelScale = 4, LabelPadding = 3, LabelLimit = 24;
    private readonly Dictionary<Node, Node> _labels = [];

    /// <summary>Name labels drawn, for the measurement probe.</summary>
    internal int LabelCount => _labels.Count;

    private void SetLabel(Node body, string? name)
    {
        RemoveLabel(body);
        var text = GraphicsLabelFont.Plain(name ?? "", LabelLimit).Trim();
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
            var position = body.Translation + new Vector3(0, (float)LabelHeight - CastLabelDrop(body), 0);
            label.Translation = position;
            label.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(eye.X - position.X, eye.Z - position.Z));
        }
    }

    private static Node Label(string text, float? worldWidth = null, float tall = .22f, uint? stateTone = null)
    {
        int cell = GraphicsLabelFont.GlyphWidth + 1;
        var dotWidth = stateTone is null ? 0 : cell;
        int width = (text.Length * cell - 1 + LabelPadding * 2 + dotWidth) * LabelScale, height = (GraphicsLabelFont.GlyphHeight + LabelPadding * 2) * LabelScale;
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                int column = x / LabelScale - LabelPadding - dotWidth, row = y / LabelScale - LabelPadding;
                var ink = column >= 0 && row is >= 0 and < GraphicsLabelFont.GlyphHeight && column % cell < GraphicsLabelFont.GlyphWidth &&
                    column / cell < text.Length && GraphicsLabelFont.Ink(text[column / cell], column % cell, row);
                var i = (y * width + x) * 4;
                // White ink on a dark translucent plate.
                (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = ink ? ((byte)255, (byte)255, (byte)255, (byte)255) : ((byte)12, (byte)18, (byte)16, (byte)150);
                if (stateTone is uint rgb && (column + 4) * (column + 4) + (row - 3) * (row - 3) <= 4)
                    (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = ((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            }
        }
        var image = new Image { Name = "label-" + text, MimeType = "image/png", Data = TerrainPng.Encode(pixels, width, height) };
        return LabelPlane(image, worldWidth ?? tall * width / height, tall);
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
