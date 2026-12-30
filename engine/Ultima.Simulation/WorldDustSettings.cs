using System.Text.Json;

namespace Ultima.Terrain;

/// <summary>How much dust steps and pushed loads raise, as the player set it. It uses no renderer type.</summary>
internal readonly record struct WorldDustSettings(double Intensity, double Spread, double Variation)
{
    private const double MaximumIntensity = 1, MaximumSpread = 1.5, MaximumVariation = 1;

    /// <summary>The dust before the player changes anything.</summary>
    internal static WorldDustSettings Standard { get; } =
        new(WorldFootsteps.DefaultIntensity, WorldFootsteps.DefaultSpread, WorldFootsteps.DefaultVariation);

    /// <summary>Reads {intensity, spread, variation}; a missing or invalid value is the default.</summary>
    internal static WorldDustSettings Read(string json)
    {
        using var document = JsonDocument.Parse(json);
        var settings = document.RootElement;
        return new(Value("intensity", MaximumIntensity, Standard.Intensity), Value("spread", MaximumSpread, Standard.Spread),
            Value("variation", MaximumVariation, Standard.Variation));

        double Value(string name, double limit, double standard) =>
            settings.ValueKind == JsonValueKind.Object && settings.TryGetProperty(name, out var value)
                && value.ValueKind == JsonValueKind.Number ? Math.Clamp(value.GetDouble(), 0, limit) : standard;
    }
}
