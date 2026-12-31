using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Batch each deposit material into the owning terrain chunk so streaming also removes it. The engine shapes the
    // triangles (WorldDepositShape); the scene mirrors them into its axes.
    private void AddExcavation(Mesh mesh, int cx, int cz, double[]? heights)
    {
        var records = _world.Ground.Palette.ExcavationFeatures(cx, cz, heights);
        if (records.Length == 0) return;
        for (var kind = 0; kind < WorldDepositShape.Kinds; kind++)
        {
            var (points, normals) = WorldDepositShape.Triangles(records, kind);
            if (points.Length == 0) continue;
            mesh.Primitives.Add(new MeshPrimitive
            {
                Positions = Array.ConvertAll(points, Mirrored), Normals = Array.ConvertAll(normals, Mirrored),
                Indices = [.. Enumerable.Range(0, points.Length).Select(index => (uint)index)],
                Material = new Material { Name = $"excavation-{kind}", BaseColorFactor = WorldDepositShape.Color(kind),
                    RoughnessFactor = WorldDepositShape.Roughness(kind), MetallicFactor = 0,
                    AlphaMode = kind == WorldDepositShape.Water ? AlphaMode.Blend : AlphaMode.Opaque }
            });
        }

        static Vector3 Mirrored(Vector3 value) => ToGraphics(value.X, value.Y, value.Z);
    }
}
