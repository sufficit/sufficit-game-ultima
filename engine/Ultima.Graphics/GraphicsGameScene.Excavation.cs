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
        Vector4[] colors = [new(.11f,.32f,.33f,.65f), new(.45f,.41f,.34f,1), new(.40f,.22f,.13f,1), new(.52f,.31f,.18f,1)];
        for (var kind = 0; kind < colors.Length; kind++)
        {
            List<Vector3> positions = [], normals = [];
            List<uint> indices = [];
            for (var i = 0; i < records.Length; i += 6)
            {
                if (records[i] != kind) continue;
                var center = ToGraphics(records[i+1], records[i+2], records[i+3]);
                var radius = (float)records[i+4];
                if (kind == 0)
                {
                    var right = Vector3.UnitX * (radius / 2);
                    var back = Vector3.UnitZ * ((float)records[i+5] / 2);
                    var corner = center - right - back;
                    Triangle(corner, center-right+back, center+right+back);
                    Triangle(corner, center+right+back, center+right-back);
                }
                else
                {
                    var angle = center.X - center.Z;
                    var side = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle)) * radius * 1.3f;
                    var front = new Vector3(-side.Z, 0, side.X) * .72f;
                    var top = center + Vector3.UnitY * radius * .74f;
                    var bottom = center - Vector3.UnitY * radius * .6f;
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
                Material = new Material { Name = $"excavation-{kind}", BaseColorFactor = colors[kind],
                    RoughnessFactor = kind == 0 ? .16f : .83f, MetallicFactor = 0,
                    AlphaMode = kind == 0 ? AlphaMode.Blend : AlphaMode.Opaque }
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
