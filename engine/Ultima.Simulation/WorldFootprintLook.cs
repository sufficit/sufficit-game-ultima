namespace Ultima.Terrain;

/// <summary>How boot prints look, whatever draws them. TerrainTrackMasks paints their picture and WorldFootprints fades them.</summary>
internal static class WorldFootprintLook
{
    /// <summary>Most prints on the ground at once.</summary>
    internal const int Capacity = 48;

    /// <summary>Steps of opacity a print fades through.</summary>
    internal const int Levels = 8;

    /// <summary>How opaque a print is at a step, from 0 (faintest).</summary>
    internal static float Opacity(int level) => (level + 1f) / Levels;

    /// <summary>The part of the picture, from left to right, that holds one variant of the print.</summary>
    internal static (float Left, float Right) Span(int variant)
    {
        var left = variant / (float)TerrainTrackMasks.Variants;
        return (left, left + 1f / TerrainTrackMasks.Variants);
    }
}
