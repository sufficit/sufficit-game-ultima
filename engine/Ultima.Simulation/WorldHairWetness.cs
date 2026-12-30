using System.Numerics;

namespace Ultima.Terrain;

/// <summary>How wet a character's hair is, and how that darkens and smooths it, for every view.</summary>
public sealed class WorldHairWetness
{
    private const double SoakSeconds = 1.75;
    private const double DrySeconds = 6;

    /// <summary>The wetness, from 0 (dry) to 1 (soaked).</summary>
    public float Level { get; private set; }

    /// <summary>Follows the rain that reaches the hair: it soaks faster than it dries.</summary>
    public void Advance(float rain, double delta)
    {
        var rate = rain > Level ? SoakSeconds : DrySeconds;
        Level += (rain - Level) * (float)(1 - Math.Exp(-Math.Max(0, delta) / rate));
    }

    /// <summary>
    /// Wetness as the hair materials show it, in eighths: every material edit makes the renderer rebuild its part table
    /// and redraw the shadow maps, so a continuous value would do that on each frame while hair soaks or dries.
    /// </summary>
    public static float Shown(float wetness) => MathF.Round(wetness * 8) / 8;

    /// <summary>The colour of wet hair, darker than the dry one. The opacity does not change.</summary>
    public static Vector4 Colour(Vector4 dry, float shown)
    {
        var brightness = 1 - .22f * shown;
        return dry * new Vector4(brightness, brightness, brightness, 1);
    }

    /// <summary>The roughness of wet hair, smoother than the dry one.</summary>
    public static float Roughness(float dry, float shown) => Limit(dry - .23f * shown);

    /// <summary>The roughness of dry hair after its oil and dryness.</summary>
    public static float Groomed(float authored, float oil, float dryness) => Limit(authored - .30f * oil + .30f * dryness);

    private static float Limit(float roughness) => Math.Clamp(roughness, .12f, .96f);
}
