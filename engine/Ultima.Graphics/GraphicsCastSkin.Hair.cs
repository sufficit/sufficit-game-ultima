using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsCastSkin
{
    private static readonly Vector3 ScalpCenter = new(0, 1.599f, .050f);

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

    // Work in the GLB's bind space. The gradient holds the hair near the scalp
    // and lets the distal parts of the authored locks curl or splay.
    private static float TipWeight(Vector3 p)
    {
        var v = p - ScalpCenter;
        var radius = new Vector3(v.X / .075f, v.Y / .087f, v.Z / (v.Z > 0 ? .103f : .084f)).Length();
        return MathF.Max(Smooth(.89f, 1.12f, radius),
            (1 - Smooth(1.555f, 1.61f, p.Y)) * Smooth(.04f, .072f, MathF.Abs(p.X)));
    }

    private static Vector3 ShapeHair(Vector3 point, GraphicsCastStyle style)
    {
        var (x, y, z) = (point.X, point.Y, point.Z);
        var crown = Smooth(1.60f, 1.70f, y);
        var fringe = Smooth(.065f, .148f, z) * Smooth(1.54f, 1.61f, y);
        var locks = style.Haircut == "bob" ? (1 - Smooth(1.553f, 1.648f, y)) *
            MathF.Max(Smooth(.04f, .071f, MathF.Abs(x)), 1 - Smooth(.035f, .095f, z)) : 0;
        var (amplitude, frequency, lift, bobLength) = style.HairPattern switch
        {
            "wavy" => (.006f, 90f, .003f, .94f),
            "curly" => (.010f, 145f, .015f, .72f),
            "coily" => (.005f, 235f, .026f, .48f),
            _ => (0f, 0f, 0f, 1f)
        };
        var fitted = point + new Vector3(.004f * crown + .020f * locks * Math.Sign(x),
            -.16f * MathF.Max(0, y - 1.60f) * crown + .004f * fringe - .079f * locks * bobLength,
            -.003f * fringe - .008f * locks);
        var direction = point - ScalpCenter;
        if (direction.LengthSquared() < 1e-10f) return fitted;
        var outward = Vector3.Normalize(direction);
        var across = new Vector3(outward.Z, 0, -outward.X);
        var angle = MathF.Atan2(x, z - ScalpCenter.Z);
        var tip = TipWeight(point);
        var (wave, crest) = MathF.SinCos(frequency * (1.67f - y) + 5 * angle);
        var volume = lift + amplitude * .50f * crest;
        var splay = style.HairDryness * tip * tip * (.004f + .004f * MathF.Sin(23 * angle + y * 151));
        return fitted + outward * (tip * volume * (1 - .33f * style.HairOil) + splay - .003f * style.HairOil * tip)
                      + across * (tip * amplitude * wave);
    }

    private static Vector4[] HairColors(MeshPrimitive source, GraphicsCastStyle style)
    {
        var colors = new Vector4[source.VertexCount];
        for (var i = 0; i < colors.Length; i++)
        {
            var tip = TipWeight(source.Positions[i]);
            var tone = 1 - .20f * style.HairOil * (1 - tip) + .09f * style.HairDryness * tip * tip;
            colors[i] = (source.Colors?[i] ?? Vector4.One) * new Vector4(tone, tone, tone, 1);
        }
        return colors;
    }
}
