namespace Ultima.Terrain.Graphics;

/// <summary>Painted coily growth boundary in bind-scalp azimuth and latitude, in radians.</summary>
internal static class GraphicsCastCoilyScalp
{
    // A turn goes from the nape through the left temple, forehead and right temple back to the nape.
    // Adjacent samples near the forehead set the corners and the height of short curls independently.
    private static readonly (float Angle, float Edge)[] Profile =
    [
        (-MathF.PI, 1.83f), (-2.25f, 1.87f), (-1.63f, 1.78f), (-1.32f, 1.66f),
        (-1.06f, 1.54f), (-.81f, 1.31f), (-.59f, 1.13f), (-.40f, 1.19f),
        (-.22f, 1.24f), (-.06f, 1.16f), (.11f, 1.21f), (.29f, 1.15f),
        (.46f, 1.20f), (.65f, 1.17f), (.82f, 1.34f), (1.10f, 1.51f),
        (1.35f, 1.70f), (1.66f, 1.79f), (2.30f, 1.86f), (MathF.PI, 1.83f)
    ];

    internal static float Setback(float angle, float latitude)
    {
        for (var i = 1; i < Profile.Length; i++)
        {
            var (highAngle, highEdge) = Profile[i];
            if (angle > highAngle) continue;
            var (lowAngle, lowEdge) = Profile[i - 1];
            var t = Math.Clamp((angle - lowAngle) / (highAngle - lowAngle), 0, 1);
            var edge = float.Lerp(lowEdge, highEdge, t * t * (3 - 2 * t));
            return edge - latitude;
        }
        return Profile[^1].Edge - latitude;
    }

    internal static float Density(float setback)
    {
        var t = Math.Clamp(setback / .17f, 0, 1);
        return t * t * (3 - 2 * t);
    }
}
