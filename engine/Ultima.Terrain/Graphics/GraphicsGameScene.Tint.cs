using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // A placement's tint (tintRgb parameter) replaces the base colour of the asset's materials, as the Babylon.js
    // game does with a tinted copy of the prototype; each mesh and colour pair is built once and shared.
    private readonly Dictionary<(Mesh Mesh, int Rgb), Mesh> _tinted = [];

    /// <summary>Tinted mesh variants built, for the measurement probe.</summary>
    internal int TintedCount => _tinted.Count;

    private Mesh Tinted(Mesh mesh, int rgb)
    {
        if (_tinted.TryGetValue((mesh, rgb), out var tinted)) return tinted;
        tinted = new Mesh { Name = $"{mesh.Name}:{rgb}" };
        foreach (var primitive in mesh.Primitives)
        {
            var material = primitive.Material?.Clone();
            if (material is not null)
                material.BaseColorFactor = new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, material.BaseColorFactor.W);
            var copy = new MeshPrimitive
            {
                Topology = primitive.Topology, Positions = primitive.Positions, Normals = primitive.Normals, Tangents = primitive.Tangents,
                Colors = primitive.Colors, Indices = primitive.Indices, Material = material,
            };
            copy.TexCoords.AddRange(primitive.TexCoords);
            tinted.Primitives.Add(copy);
        }
        return _tinted[(mesh, rgb)] = tinted;
    }
}
