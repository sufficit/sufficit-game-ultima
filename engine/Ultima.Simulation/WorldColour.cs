using System.Numerics;

namespace Ultima.Terrain;

/// <summary>Converts packed sRGB colours to linear light and back, and gives hair its pigment, for every view.</summary>
public static class WorldColour
{
    /// <summary>The linear light of a packed 0xRRGGBB colour.</summary>
    public static Vector3 Linear(int rgb) => new(Channel(rgb >> 16), Channel(rgb >> 8), Channel(rgb));

    /// <summary>The sRGB value, from 0 to 1, of one linear channel.</summary>
    public static float Encode(float linear) =>
        linear <= .0031308f ? 12.92f * linear : 1.055f * MathF.Pow(linear, 1 / 2.4f) - .055f;

    /// <summary>
    /// The linear pigment of the hair, with the reference groom's lifted diffuse midtones under the office light. The
    /// compensation stays on the pigment so shading and wetness still respond to lighting.
    /// </summary>
    public static Vector3 Hair(int rgb, bool profileColor)
    {
        var pigment = Vector3.Min(Vector3.One, Linear(rgb) * (.52f * (profileColor ? 2.6f : 1.9f)));
        var lifted = new Vector3(Encode(pigment.X), Encode(pigment.Y), Encode(pigment.Z));
        return Vector3.Lerp(pigment, lifted, .55f);
    }

    private static float Channel(int packed)
    {
        var srgb = (packed & 255) / 255f;
        return srgb <= .04045f ? srgb / 12.92f : MathF.Pow((srgb + .055f) / 1.055f, 2.4f);
    }
}
