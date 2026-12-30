using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Draws the flowers one kind of tree sheds, as instanced copies. WorldFallingFlowers moves them; here Z is mirrored.
/// </summary>
internal sealed class GraphicsFallingFlowers
{
    private const float Radius = .085f;
    private readonly NodeInstances _copies;
    private readonly int _capacity;

    internal GraphicsFallingFlowers(Scene scene, string name, Vector3 color, int capacity)
    {
        _capacity = capacity;
        World = new(capacity);
        _copies = new(capacity) { DrawDistance = 60, FadeDistance = 10, ShadowDistance = 12 };
        for (var i = 0; i < capacity; i++) _copies.SetVisible(i, false);
        scene.Add(new Node(name) { Mesh = Blossom(name, color), Instances = _copies });
    }

    /// <summary>The flowers the engine moves.</summary>
    internal WorldFallingFlowers World { get; }

    /// <summary>Copies to the renderer the flowers that changed.</summary>
    internal void Draw()
    {
        for (var i = 0; i < _capacity; i++)
        {
            if (!World.TakeChange(i)) continue;
            var visible = World.Visible(i);
            if (_copies.IsVisible(i) != visible) _copies.SetVisible(i, visible);
            if (!visible) continue;
            var position = World.Position(i);
            var rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, World.Spin(i)) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, World.Tilt(i));
            _copies.Set(i, new(position.X, position.Y + .02f, -position.Z), rotation, new(World.Size(i)));
        }
    }

    // Five petals around a slightly deeper centre, lit from above from both sides.
    private static Mesh Blossom(string name, Vector3 color)
    {
        const int rim = 10;
        var positions = new Vector3[rim + 1];
        var normals = new Vector3[rim + 1];
        var colors = new Vector4[rim + 1];
        var indices = new uint[rim * 3];
        Array.Fill(normals, Vector3.UnitY);
        colors[0] = new(.72f, .5f, .45f, 1);
        for (var i = 0; i < rim; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / rim);
            var tip = i % 2 == 0;
            var reach = Radius * (tip ? 1 : .55f);
            positions[i + 1] = new(cos * reach, Radius * (tip ? .3f : .16f), sin * reach);
            colors[i + 1] = tip ? Vector4.One : new(.88f, .85f, .85f, 1);
            // Counter-clockwise seen from above.
            (indices[i * 3], indices[i * 3 + 1], indices[i * 3 + 2]) = (0, (uint)((i + 1) % rim + 1), (uint)(i + 1));
        }
        var mesh = new Mesh { Name = name };
        mesh.Primitives.Add(new MeshPrimitive
        {
            Positions = positions, Normals = normals, Colors = colors, Indices = indices,
            Material = new Material { Name = name, BaseColorFactor = new(color, 1), MetallicFactor = 0, RoughnessFactor = .8f, DoubleSided = true },
        });
        return mesh;
    }
}
