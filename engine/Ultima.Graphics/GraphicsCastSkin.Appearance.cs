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
            var material = PaintedEyes(source.Material);
            var slot = material?.Name switch
            {
                "outfit-shirt" or "outfit-hood" => 0, "outfit-trousers" => 1, "outfit-boots" => 2, "avatar-skin" => 3,
                "avatar-hair" or "avatar-brows" => 4, _ => -1,
            };
            var shape = slot == 3 && (style.Jaw != 0 || style.Nose != 0 || style.NoseWidth != 0 || style.Lips != 0);
            var accent = Accent(material?.Name, style);
            var hair = material?.Name == "avatar-hair";
            var styledHair = hair && (style.Haircut is not null || style.HairPattern is not null || style.HairOil != 0 || style.HairDryness != 0);
            if (slot >= 0 && material is not null)
            {
                material = material.Clone();
                var color = LinearRgb(slot switch { 3 => style.Complexion ?? _colors[3], 4 => style.HairColor ?? _colors[4], _ => _colors[slot] });
                if (slot == 3)
                {
                    color = Vector3.Min(new(1.35f), color / SkinImage.Reference);
                    if (SkinImage.Image is { } image && material.BaseColorTexture is { } texture)
                        material.BaseColorTexture = new TextureReference { Texture = image, TexCoord = texture.TexCoord, Transform = texture.Transform };
                }
                if (slot == 4) color *= style.HairColor is null ? 1.9f : 2.6f;
                material.BaseColorFactor = new(color, material.BaseColorFactor.W);
                if (hair)
                {
                    material.RoughnessFactor = Math.Clamp(material.RoughnessFactor - .30f * style.HairOil + .30f * style.HairDryness, .12f, .96f);
                    _hairMaterials.Add((material, material.BaseColorFactor, material.RoughnessFactor));
                }
            }
            var primitive = new MeshPrimitive
            {
                Topology = source.Topology, Positions = shape ? Array.ConvertAll(source.Positions, point => Shape(point, style))
                    : styledHair ? Array.ConvertAll(source.Positions, point => ShapeHair(point, style))
                    : accent is not null ? Array.ConvertAll(source.Positions, accent) : source.Positions,
                Normals = source.Normals, Tangents = source.Tangents, Colors = styledHair && (style.HairOil != 0 || style.HairDryness != 0) ? HairColors(source, style) : source.Colors, Joints = source.Joints,
                Weights = source.Weights, Indices = source.Indices, Material = material,
            };
            primitive.TexCoords.AddRange(source.TexCoords);
            // The garment morph targets travel with the clone; the player's avatar weighs them every frame.
            primitive.Targets.AddRange(source.Targets);
            // The face moves by millimetres: it keeps the authored normals, which stay smooth across the UV seams.
            if (styledHair && (style.HairPattern is not null || style.HairOil != 0 || style.HairDryness != 0))
            {
                primitive.ComputeNormals();
                primitive.Tangents = null;
            }
            mesh.Primitives.Add(primitive);
            if (hair) _hairCards.Add((mesh, primitive));
        }
        return mesh;
    }

    private static Vector3 LinearRgb(int rgb) => new(Channel(rgb >> 16), Channel(rgb >> 8), Channel(rgb));

    private static float Channel(int packed)
    {
        var srgb = (packed & 255) / 255f;
        return srgb <= .04045f ? srgb / 12.92f : MathF.Pow((srgb + .055f) / 1.055f, 2.4f);
    }

    // The eyes, brows and lashes are separate meshes: they move whole, and the lashes grow away from the lid.
    private static Converter<Vector3, Vector3>? Accent(string? material, GraphicsCastStyle style) => material switch
    {
        "avatar-eyes" when style.Eyes != 0 => point => point with { Z = point.Z + .0018f * style.Eyes },
        "avatar-brows" when style.Brows != 0 => point => point with { Y = point.Y + .003f * style.Brows },
        "avatar-lashes" when style.Lashes != 0 => point => point + style.Lashes * new Vector3(0, (point.Y - 1.574f) * .12f, (point.Z - .128f) * .15f),
        _ => null,
    };

    // Soft masks in the asset's bind space (metres, face toward +Z), leaving the neck and surrounding face fixed.
    private static Vector3 Shape(Vector3 point, GraphicsCastStyle style)
    {
        if (point.Z < .024f || point.Y < 1.45f || point.Y > 1.58f) return point;
        var jaw = Falloff((point.Y - 1.493f) / .04f) * Math.Clamp((point.Z - .024f) / .070f, 0, 1);
        var nose = point.Z > .12f ? Falloff(point.X / .019f, (point.Y - 1.54f) / .018f) : 0;
        var lips = point.Z > .12f ? Falloff(point.X / .031f, (point.Y - 1.508f) / .015f) : 0;
        var nostrils = point.Z > .12f ? Falloff(point.X / .019f, (point.Y - 1.541f) / .015f) : 0;
        return point + new Vector3(point.X * (.18f * style.Jaw * jaw + .22f * style.NoseWidth * nostrils), (point.Y - 1.508f) * .18f * style.Lips * lips,
            .006f * style.Nose * nose + .004f * style.Lips * lips);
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
