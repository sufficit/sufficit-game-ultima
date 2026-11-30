namespace Ultima.Terrain;

/// <summary>Outdoor detail ranges in metres for the current viewer.</summary>
internal static class WorldVision
{
    // Elf is a vision profile reserved for that species when the player catalog supports it.
    internal static double[] DetailRanges(string species, bool economical)
    {
        var scale = species == "elf" ? 1.4 : 1;
        return [(economical ? 20 : 30) * scale, (economical ? 52 : 72) * scale, 32 * scale];
    }
}
