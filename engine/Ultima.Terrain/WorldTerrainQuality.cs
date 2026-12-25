namespace Ultima.Terrain;

/// <summary>Visual budgets for generated ground cover. World objects use their own model policies.</summary>
internal static class WorldTerrainQuality
{
    internal static (double NearRange, double Horizon, int NearDivisions, int FarDivisions,
        double LawnRange, int LawnDivisions, bool Compact) Grass(string species, string density,
        bool constrained, string graphicsStyle, int densityLevel = -1, int nearPercent = 100, int horizonPercent = 100)
    {
        var densityOffset = density switch { "normal" => 0, "very-dense" => 4, _ => 2 };
        if (densityLevel >= 0) densityOffset = (int)Math.Round(Math.Clamp(densityLevel, 0, 100) * .08) - 2;
        var ranges = WorldVision.DetailRanges(species, constrained);
        // Keep the near geometry, planted lawn and horizon. Only advance the crossfade to distant blades.
        var nearRange = !constrained && graphicsStyle == "terreno" ? ranges[0] * (2.0 / 3) : ranges[0];
        var horizon = ranges[1] * Math.Clamp(horizonPercent, 45, 150) / 100;
        var nearScale = Math.Clamp(nearPercent, 20, 150) / 100.0;
        return (Math.Min(nearRange * nearScale, horizon * .88), horizon,
            (constrained ? 15 : 20) + densityOffset, constrained ? 12 : 15,
            (constrained ? 5.5 : 8) * nearScale, (constrained ? 4 : 5) + densityOffset / 2, constrained);
    }

    // Near/horizon distances in metres, samples per tile edge, lawn range and samples, compact ribbon flag.
    internal static double[] GrassValues(string species, string density, bool constrained, string graphicsStyle,
        int densityLevel, int nearPercent, int horizonPercent)
    {
        var detail = Grass(species, density, constrained, graphicsStyle, densityLevel, nearPercent, horizonPercent);
        return [detail.NearRange, detail.Horizon, detail.NearDivisions, detail.FarDivisions,
            detail.LawnRange, detail.LawnDivisions, detail.Compact ? 1 : 0];
    }
}
