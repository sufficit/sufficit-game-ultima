using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Batch each deposit material into the owning terrain chunk so streaming also removes it.
    private void AddExcavation(Mesh mesh, int cx, int cz, double[]? heights)
    {
        var records = _world.Ground.Palette.ExcavationFeatures(cx, cz, heights);
        if (records.Length == 0) return;
        for (var kind = 0; kind < WorldDepositShape.Kinds; kind++)
        {
            List<Vector3> positions = [], normals = [];
            List<uint> indices = [];
            for (var i = 0; i < records.Length; i += 6)
            {
                if (records[i] != kind) continue;
                var center = ToGraphics(records[i+1], records[i+2], records[i+3]);
                var radius = (float)records[i+4];
                if (kind == WorldDepositShape.Water)
                {
                    var right = Vector3.UnitX * (radius / 2);
                    var back = Vector3.UnitZ * ((float)records[i+5] / 2);
                    var corner = center - right - back;
                    Triangle(corner, center-right+back, center+right+back);
                    Triangle(corner, center+right+back, center+right-back);
                }
                else
                {
                    var (side, front, rise, sink) = WorldDepositShape.Lump(center.X - center.Z, radius);
                    var top = center + Vector3.UnitY * rise;
                    var bottom = center - Vector3.UnitY * sink;
                    Face(side, front);
                    Face(front, -side);
                    Face(-side, -front);
                    Face(-front, side);
                    void Face(Vector3 a, Vector3 b)
                    {
                        Triangle(center+b, center+a, top);
                        Triangle(center+a, center+b, bottom);
                    }
                }
            }
            if (indices.Count == 0) continue;
            mesh.Primitives.Add(new MeshPrimitive
            {
                Positions = positions.ToArray(), Normals = normals.ToArray(), Indices = indices.ToArray(),
                Material = new Material { Name = $"excavation-{kind}", BaseColorFactor = WorldDepositShape.Color(kind),
                    RoughnessFactor = WorldDepositShape.Roughness(kind), MetallicFactor = 0,
                    AlphaMode = kind == WorldDepositShape.Water ? AlphaMode.Blend : AlphaMode.Opaque }
            });
            void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                var offset = (uint)positions.Count;
                var n = Vector3.Normalize(Vector3.Cross(b-a, c-a));
                positions.AddRange([a,b,c]);
                normals.AddRange([n,n,n]);
                indices.AddRange([offset,offset+1,offset+2]);
            }
        }
    }
}
