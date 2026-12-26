using System.Numerics;
using System.Runtime.InteropServices;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;
using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

// Builds Sufficit.Graphics meshes and materials from the C# model descriptors (Ultima.Models.Core), as the Babylon.js
// game's generic model renderer does: each group merges its parts into one mesh, takes the group's modifiers from the
// engine (TerrainMeshEffects) and a material with the engine's procedural texture.
internal static class GraphicsModelBuilder
{
    // The finest noise of the bark, leaves and rock has about a hundred cells around the texture: 128 texels alias it.
    internal const int TextureSize = 256;
    private const int ReliefBaseSize = 128;
    private const float ReliefLevel = 1.1f;

    internal static MeshPrimitive Group(PartGroup group, Material? material, bool coarse = false)
    {
        var positions = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var indices = new List<uint>();
        foreach (var part in group.Parts)
        {
            var shape = Shape(part, coarse);
            var scale = new Vector3((float)Unit(part.ScaleX), (float)Unit(part.ScaleY), (float)Unit(part.ScaleZ));
            // The descriptor positions a part by its base; a vertical scale keeps the centre and lowers the base.
            var offset = new Vector3((float)part.X, (float)(part.BaseY + part.Height / 2 * scale.Y), (float)part.Z);
            var start = (uint)positions.Count;
            var partUvs = shape.TexCoords.Count > 0 ? shape.TexCoords[0] : null;
            for (var i = 0; i < shape.Positions.Length; i++)
            {
                positions.Add(shape.Positions[i] * scale + offset);
                normals.Add(Vector3.Normalize((shape.Normals?[i] ?? Vector3.UnitY) / scale));
                uvs.Add(partUvs?[i] ?? Vector2.Zero);
            }
            foreach (var index in shape.Indices ?? []) indices.Add(start + index);
        }

        var effects = new List<double>();
        foreach (var modifier in group.Modifiers)
        {
            var kind = modifier.Kind switch { "jitter" => 0, "flute" => 1, "ao" => 2, _ => -1 };
            if (kind >= 0) effects.AddRange([kind, modifier.Amount, modifier.Seed]);
        }
        var points = positions.ToArray();
        Vector4[]? colors = null;
        if (effects.Count > 0)
        {
            var prepared = TerrainMeshEffects.Prepare(MemoryMarshal.AsBytes(points.AsSpan()), [.. effects]);
            var bytes = points.Length * 12;
            MemoryMarshal.Cast<byte, Vector3>(prepared.AsSpan(0, bytes)).CopyTo(points);
            if (prepared.Length > bytes) colors = MemoryMarshal.Cast<byte, Vector4>(prepared.AsSpan(bytes)).ToArray();
        }

        // The model is built in the engine's left-handed space; mirroring Z for the renderer flips the winding.
        for (var i = 0; i < points.Length; i++)
        {
            points[i].Z = -points[i].Z;
            normals[i] = normals[i] with { Z = -normals[i].Z };
        }
        for (var i = 0; i + 2 < indices.Count; i += 3) (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
        var primitive = new MeshPrimitive { Positions = points, Normals = [.. normals], Colors = colors, Indices = [.. indices], Material = material };
        primitive.TexCoords.Add([.. uvs]);
        return primitive;
    }

    private static MeshPrimitive Shape(PartDef part, bool coarse)
    {
        // Coarse shapes serve the distant walkers of a crowd.
        var (sides, subdivisions) = coarse ? (4, 1) : (part.Tessellation, part.Subdivisions);
        var height = (float)part.Height;
        switch (part.Shape)
        {
            case "cylinder":
                return GraphicsShapes.SmoothCylinder(height, (float)part.DiameterBottom / 2, (float)part.DiameterTop / 2, Math.Max(3, sides), null);
            case "sphere":
                return MeshBuilder.Sphere((float)part.Diameter / 2, Math.Max(6, sides), Math.Max(4, sides / 2));
            case "icosphere":
                // The library has no icosphere; a UV sphere of similar density takes the same jitter.
                return MeshBuilder.Sphere((float)part.Diameter / 2, 6 * Math.Max(1, subdivisions), 4 * Math.Max(1, subdivisions));
            case "capsule":
                var capsule = MeshBuilder.Capsule((float)(part.DiameterBottom > 0 ? part.DiameterBottom : part.Diameter) / 2, height, coarse ? 6 : 12, coarse ? 2 : 4);
                capsule.Positions = Array.ConvertAll(capsule.Positions, p => p - new Vector3(0, height / 2, 0));
                return capsule;
            default:
                return MeshBuilder.Box(new Vector3((float)Unit(part.Width), height, (float)Unit(part.Depth)));
        }
    }

    private static double Unit(double value) => value == 0 ? 1 : value;

    internal static Material Material(MaterialDef def)
    {
        var emissive = new Vector3((float)def.Emissive[0], (float)def.Emissive[1], (float)def.Emissive[2]);
        // The same discreet fill the Babylon.js materials add so needles stay readable in shadow.
        if (def.Texture is "foliage" or "grass") emissive += new Vector3(.035f, .065f, .025f);
        var material = new Material
        {
            Name = def.Id,
            BaseColorFactor = new((float)def.Color[0], (float)def.Color[1], (float)def.Color[2], 1),
            EmissiveFactor = emissive,
            MetallicFactor = 0,
            RoughnessFactor = .9f,
            // Crowns sway with the scene wind and trunks barely move, as the library suggests.
            WindResponse = def.Texture switch { "foliage" or "grass" => GraphicsFoliageWind.Leaves, "bark" => .15f, _ => 0 },
        };
        byte[]? pixels = def.Texture switch
        {
            "bark" => TerrainSceneryTextures.Bark(TextureSize),
            "foliage" => TerrainSceneryTextures.Foliage(TextureSize),
            "rock" => TerrainPalette.RockTexture(TextureSize),
            _ => null,
        };
        if (pixels is null) return material;
        // Bark and rock carry their height map after the colours; it becomes the relief below.
        const int colourBytes = TextureSize * TextureSize * 4;
        TextureTransform? transform = def.UScale is not (0 or 1) ? new TextureTransform(Vector2.Zero, 0, new Vector2((float)def.UScale, 1)) : null;
        material.BaseColorTexture = Reference(def.Texture, pixels.AsSpan(0, colourBytes), transform);
        if (def.BumpStrength > 0 && pixels.Length > colourBytes)
        {
            material.NormalTexture = Reference($"{def.Texture}-relief", Relief(pixels.AsSpan(colourBytes), def.BumpStrength), transform);
            material.NormalTexture.Scale = ReliefLevel;
        }
        return material;
    }

    private static TextureReference Reference(string name, ReadOnlySpan<byte> pixels, TextureTransform? transform) => new()
    {
        Texture = new Texture { Name = name, Image = Image.FromPixels(TextureSize, TextureSize, pixels, name: name) },
        Transform = transform,
    };

    // The engine measures the slope per texel, so a larger texture needs a proportionally larger strength for the same
    // relief. Its green channel follows the rows downwards and the renderer, like glTF, expects it to point up.
    internal static byte[] Relief(ReadOnlySpan<byte> heights, double strength)
    {
        var normals = TerrainSceneryTextures.Bump(MemoryMarshal.Cast<byte, float>(heights), TextureSize, strength * TextureSize / ReliefBaseSize);
        for (var i = 1; i < normals.Length; i += 4) normals[i] = (byte)(255 - normals[i]);
        return normals;
    }
}
