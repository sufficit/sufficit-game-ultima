namespace Ultima.Terrain;

/// <summary>Visual budgets for generated ground cover. World objects use their own model policies.</summary>
internal static class WorldTerrainQuality
{
    internal static (double NearRange, double Horizon, int NearDivisions, int FarDivisions,
        double LawnRange, int LawnDivisions, bool Compact) Grass(string species, string density,
        bool constrained, string graphicsStyle)
    {
        var densityOffset = density switch { "normal" => 0, "very-dense" => 4, _ => 2 };
        var ranges = WorldVision.DetailRanges(species, constrained);
        // Keep the near geometry, planted lawn and horizon. Only advance the crossfade to distant blades.
        var nearRange = !constrained && graphicsStyle == "terreno" ? ranges[0] * (2.0 / 3) : ranges[0];
        return (nearRange, ranges[1], (constrained ? 15 : 20) + densityOffset, constrained ? 12 : 15,
            constrained ? 5.5 : 8, (constrained ? 4 : 5) + densityOffset / 2, constrained);
    }
}
