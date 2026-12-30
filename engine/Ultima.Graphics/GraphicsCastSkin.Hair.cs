using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsCastSkin
{
    private readonly List<(Material Material, Vector4 Color, float Roughness)> _hairMaterials = [];
    internal float HairWetness { get; private set; }

    /// <summary>
    /// Wetness as the hair materials show it, in eighths: every material edit makes the renderer rebuild its part table
    /// and redraw the shadow maps, so a continuous value would do that on each frame while hair soaks or dries.
    /// </summary>
    internal static float MaterialWetness(float wetness) => MathF.Round(wetness * 8) / 8;

    internal void UpdateHairWeather(float rain, double delta)
    {
        var rate = rain > HairWetness ? 1.75 : 6;
        HairWetness += (rain - HairWetness) * (float)(1 - Math.Exp(-Math.Max(0, delta) / rate));
        var shown = MaterialWetness(HairWetness);
        foreach (var (material, color, roughness) in _hairMaterials)
        {
            var brightness = 1 - .22f * shown;
            material.BaseColorFactor = color * new Vector4(brightness, brightness, brightness, 1);
            material.RoughnessFactor = Math.Clamp(roughness - .23f * shown, .12f, .96f);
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
