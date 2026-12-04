using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsCastSkin
{
    // The template owns the index cuts. They remove skin under the trousers and boots before any actor clones a mesh.
    internal static void Prepare(Scene template)
    {
        foreach (var node in template.Traverse())
        {
            if (node.Mesh is not { } mesh || node.Skin is not { } skin) continue;
            var legs = skin.Joints.Select(joint => joint.Name?.Split('_')[0] is "ball" or "foot" or "calf" or "thigh").ToArray();
            var toes = skin.Joints.Select(joint => joint.Name is "ball_l" or "ball_r").ToArray();
            foreach (var primitive in mesh.Primitives)
            {
                if (primitive.Material?.Name != "avatar-skin" || primitive.Joints is not { } joints || primitive.Weights is not { } weights ||
                    primitive.Indices is not { } indices) continue;
                var kept = new List<uint>(indices.Length);
                for (var i = 0; i < indices.Length; i += 3)
                {
                    var a = Lead(indices[i]); var b = Lead(indices[i + 1]); var c = Lead(indices[i + 2]);
                    if (toes[a] || toes[b] || toes[c] || legs[a] && legs[b] && legs[c]) continue;
                    kept.Add(indices[i]); kept.Add(indices[i + 1]); kept.Add(indices[i + 2]);
                }
                primitive.Indices = kept.ToArray();

                int Lead(uint i)
                {
                    var w = weights[i]; var j = joints[i];
                    if (w.X >= w.Y && w.X >= w.Z && w.X >= w.W) return j.J0;
                    if (w.Y >= w.Z && w.Y >= w.W) return j.J1;
                    return w.Z >= w.W ? j.J2 : j.J3;
                }
            }
        }
    }

    private Mesh StyleMesh(Mesh original, GraphicsCastStyle style)
    {
        var mesh = new Mesh { Name = original.Name };
        foreach (var source in original.Primitives)
        {
            var material = source.Material;
            var slot = material?.Name switch
            {
                "outfit-shirt" => 0, "outfit-trousers" => 1, "outfit-boots" => 2, "avatar-skin" => 3,
                "avatar-hair" or "avatar-brows" => 4, _ => -1,
            };
            var shape = slot == 3 && (style.Jaw != 0 || style.Nose != 0 || style.Lips != 0);
            var hair = material?.Name == "avatar-hair" && style.Haircut is not null;
            if (slot >= 0 && material is not null)
            {
                material = material.Clone();
                var color = LinearRgb(slot switch { 3 => style.Complexion ?? _colors[3], 4 => style.HairColor ?? _colors[4], _ => _colors[slot] });
                if (slot == 3) color = Vector3.Min(new(1.35f), color / LinearRgb(0xd99d81));
                if (slot == 4) color *= style.HairColor is null ? 1.9f : 2.6f;
                material.BaseColorFactor = new(color, material.BaseColorFactor.W);
            }
            var primitive = new MeshPrimitive
            {
                Topology = source.Topology, Positions = shape ? Array.ConvertAll(source.Positions, point => Shape(point, style))
                    : hair ? Array.ConvertAll(source.Positions, point => ShapeHair(point, style.Haircut == "bob")) : source.Positions,
                Normals = source.Normals, Tangents = source.Tangents, Colors = source.Colors, Joints = source.Joints,
                Weights = source.Weights, Indices = source.Indices, Material = material,
            };
            primitive.TexCoords.AddRange(source.TexCoords);
            if (shape)
            {
                primitive.ComputeNormals();
                primitive.Tangents = null;
            }
            mesh.Primitives.Add(primitive);
        }
        return mesh;
    }

    private static Vector3 LinearRgb(int rgb) => new(Channel(rgb >> 16), Channel(rgb >> 8), Channel(rgb));

    private static float Channel(int packed)
    {
        var srgb = (packed & 255) / 255f;
        return srgb <= .04045f ? srgb / 12.92f : MathF.Pow((srgb + .055f) / 1.055f, 2.4f);
    }

    // Soft masks in the asset's bind space (metres, face toward +Z), leaving the neck and surrounding face fixed.
    private static Vector3 Shape(Vector3 point, GraphicsCastStyle style)
    {
        if (point.Z < .024f || point.Y < 1.45f || point.Y > 1.58f) return point;
        var jaw = Falloff((point.Y - 1.493f) / .04f) * Math.Clamp((point.Z - .024f) / .070f, 0, 1);
        var nose = point.Z > .12f ? Falloff(point.X / .019f, (point.Y - 1.54f) / .018f) : 0;
        var lips = point.Z > .12f ? Falloff(point.X / .031f, (point.Y - 1.508f) / .015f) : 0;
        return point + new Vector3(point.X * .18f * style.Jaw * jaw, (point.Y - 1.508f) * .18f * style.Lips * lips,
            .006f * style.Nose * nose + .004f * style.Lips * lips);
    }

    // Deform the authored locks in bind-space metres, preserving UVs, strand normals and skin weights.
    private static Vector3 ShapeHair(Vector3 point, bool bob)
    {
        var (x, y, z) = (point.X, point.Y, point.Z);
        var crown = Smooth(1.60f, 1.70f, y);
        var fringe = Smooth(.065f, .148f, z) * Smooth(1.54f, 1.61f, y);
        var locks = bob ? (1 - Smooth(1.553f, 1.648f, y)) *
            Math.Max(Smooth(.04f, .071f, Math.Abs(x)), 1 - Smooth(.035f, .095f, z)) : 0;
        return point + new Vector3(.004f * crown + .020f * locks * Math.Sign(x),
            -.16f * Math.Max(0, y - 1.60f) * crown + .004f * fringe - .079f * locks, -.003f * fringe - .008f * locks);
    }

    private static float Smooth(float start, float end, float value)
    {
        var t = Math.Clamp((value - start) / (end - start), 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static float Falloff(float x, float y = 0)
    {
        var value = Math.Max(0, 1 - x * x - y * y);
        return value * value;
    }
}
