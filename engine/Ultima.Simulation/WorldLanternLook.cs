using System.Numerics;

namespace Ultima.Terrain;

/// <summary>How the metal, the glass and the light of a garden lantern look, for every view.</summary>
internal static class WorldLanternLook
{
    /// <summary>How metallic and how rough the base, post and roof are, from 0 to 1.</summary>
    internal const float Metallic = .2f, MetalRoughness = .7f;

    /// <summary>How rough the glass is, from 0 (mirror) to 1, lit and unlit.</summary>
    internal const float LitRoughness = .3f, UnlitRoughness = .4f;

    /// <summary>How many times its own colour the lit glass gives off.</summary>
    internal const float GlowStrength = 2;

    /// <summary>
    /// What the light keeps by day: 3 cd per unit of intensity keeps the 2000 lm lantern's pool (0.11 at the foot of
    /// its post, 0.06 at 2 m) near the ground's share of the low winter sun (0.06) and under the summer sun's (0.20),
    /// so by day the lanterns read as path lights and never outshine the sun. The night keeps the full figure; the
    /// engine's daylight level blends the two.
    /// </summary>
    internal const float DayRatio = .3f;

    /// <summary>The colour of the base, post and roof.</summary>
    internal static Vector3 Metal { get; } = new(.16f, .13f, .09f);

    /// <summary>The colour of the glass while the lantern is off.</summary>
    internal static Vector3 UnlitGlass { get; } = new(.30f, .27f, .21f);

    /// <summary>The colour of the light and the lit glass, from the packed 0xRRGGBB setting, used as written.</summary>
    internal static Vector3 Light(int rgb) =>
        new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
}
