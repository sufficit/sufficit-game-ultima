using System.Numerics;

namespace Ultima.Terrain;

/// <summary>What one puff of dust looks like and how it turns to the camera. WorldStepDust moves the puffs.</summary>
internal static class WorldDustPuff
{
    /// <summary>Most puffs in the air at once, and the steps of opacity each fades through.</summary>
    internal const int Capacity = 36, Levels = 5;

    /// <summary>The picture's width and height in pixels.</summary>
    internal const int Side = 32;

    /// <summary>The dry dirt's colour, which tints the white picture.</summary>
    internal static Vector3 Colour { get; } = new(.68f, .565f, .42f);

    /// <summary>Paints three soft overlapping discs: white RGBA pixels, row by row, with the shape in the alpha.</summary>
    internal static byte[] Paint()
    {
        var pixels = new byte[Side * Side * 4];
        for (var y = 0; y < Side; y++)
            for (var x = 0; x < Side; x++)
            {
                var clear = 1f;
                foreach (var (cx, cy, radius) in (ReadOnlySpan<(float, float, float)>)[(15, 16, 14), (11, 12, 9), (21, 18, 9)])
                {
                    var t = MathF.Min(1, Vector2.Distance(new(x + .5f, y + .5f), new(cx, cy)) / radius);
                    clear *= 1 - (t < .55f ? float.Lerp(.5f, .18f, t / .55f) : float.Lerp(.18f, 0, (t - .55f) / .45f));
                }
                var at = (y * Side + x) * 4;
                pixels[at] = pixels[at + 1] = pixels[at + 2] = 255;
                pixels[at + 3] = (byte)MathF.Round((1 - clear) * 255);
            }
        return pixels;
    }

    /// <summary>
    /// Turns a puff so its +Z looks at the orbit camera at these angles. The right axis comes from alpha alone, so
    /// looking straight down stays defined.
    /// </summary>
    internal static Quaternion Facing(float alpha, float beta)
    {
        var back = new Vector3(MathF.Sin(beta) * MathF.Cos(alpha), MathF.Cos(beta), MathF.Sin(beta) * MathF.Sin(alpha));
        var right = new Vector3(MathF.Sin(alpha), 0, -MathF.Cos(alpha));
        var up = Vector3.Cross(back, right);
        return Quaternion.CreateFromRotationMatrix(new Matrix4x4(
            right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, back.X, back.Y, back.Z, 0, 0, 0, 0, 1));
    }
}
