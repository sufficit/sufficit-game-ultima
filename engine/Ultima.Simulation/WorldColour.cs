using System.Globalization;
using System.Numerics;
using Ultima.Models.Core;

namespace Ultima.Terrain;

/// <summary>Converts packed sRGB colours to linear light and back, and gives hair its pigment, for every view.</summary>
public static class WorldColour
{
    /// <summary>The linear light of a packed 0xRRGGBB colour.</summary>
    public static Vector3 Linear(int rgb) => new(Channel(rgb >> 16), Channel(rgb >> 8), Channel(rgb));

    /// <summary>The packed 0xRRGGBB colour of a body, each channel held between 0 and 1.</summary>
    public static int Pack(BodyColor color) => (Byte(color.Red) << 16) | (Byte(color.Green) << 8) | Byte(color.Blue);

    /// <summary>The channels, from 0 to 1 and still sRGB, of a colour written as #RRGGBB.</summary>
    public static Vector3 Read(string hex)
    {
        var value = int.Parse(hex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new Vector3((value >> 16) & 255, (value >> 8) & 255, value & 255) / 255;
    }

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

    private static int Byte(double channel) => (int)Math.Round(Math.Clamp(channel, 0, 1) * 255);

    private static float Channel(int packed)
    {
        var srgb = (packed & 255) / 255f;
        return srgb <= .04045f ? srgb / 12.92f : MathF.Pow((srgb + .055f) / 1.055f, 2.4f);
    }
}
