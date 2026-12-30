using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsCastSkin
{
    private readonly List<(Material Material, Vector4 Color, float Roughness)> _hairMaterials = [];
    private readonly WorldHairWetness _hairWetness = new();
    internal float HairWetness => _hairWetness.Level;

    internal void UpdateHairWeather(float rain, double delta)
    {
        _hairWetness.Advance(rain, delta);
        var shown = WorldHairWetness.Shown(HairWetness);
        foreach (var (material, color, roughness) in _hairMaterials)
        {
            material.BaseColorFactor = WorldHairWetness.Colour(color, shown);
            material.RoughnessFactor = WorldHairWetness.Roughness(roughness, shown);
        }
    }

    private static Vector4[] HairColors(MeshPrimitive source, WorldCastStyle style)
    {
        var colors = new Vector4[source.VertexCount];
        for (var i = 0; i < colors.Length; i++)
        {
            var tone = WorldHairShape.Tone(source.Positions[i], style);
            colors[i] = (source.Colors?[i] ?? Vector4.One) * new Vector4(tone, tone, tone, 1);
        }
        return colors;
    }
}
