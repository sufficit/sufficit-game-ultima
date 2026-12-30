using Ultima.Models.Core;

namespace Ultima.Terrain;

/// <summary>Gives the iris of an eye image the eye colour of the body, for every view.</summary>
public static class WorldIris
{
    /// <summary>Tints decoded RGBA pixels in place; the pupil, the white and the opacity stay as they are.</summary>
    public static void Tint(Span<byte> rgba, BodyColor eyes)
    {
        if (rgba.Length % 4 != 0) throw new ArgumentException("Expected complete RGBA pixels.", nameof(rgba));
        for (var i = 0; i < rgba.Length; i += 4)
        {
            var r = rgba[i] / 255d;
            var g = rgba[i + 1] / 255d;
            var b = rgba[i + 2] / 255d;
            var peak = Math.Max(r, Math.Max(g, b));
            if (peak < .08) continue;
            var saturation = (peak - Math.Min(r, Math.Min(g, b))) / peak;
            var weight = Math.Clamp((saturation - .35) / .25, 0, 1);
            if (weight == 0) continue;
            var light = (.2126 * r + .7152 * g + .0722 * b) / .30;
            rgba[i] = Mix(r, eyes.Red);
            rgba[i + 1] = Mix(g, eyes.Green);
            rgba[i + 2] = Mix(b, eyes.Blue);

            byte Mix(double old, double target) => (byte)Math.Round(
                255 * Math.Clamp(old + (target * light - old) * weight, 0, 1), MidpointRounding.AwayFromZero);
        }
    }
}
