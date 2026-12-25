using System.Text.Json;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private double _dustIntensity = WorldFootsteps.DefaultIntensity, _dustVariation = WorldFootsteps.DefaultVariation;

    /// <summary>The player's dust settings ({intensity, spread, variation}); a missing or invalid value is the default.</summary>
    private void SetDust(string json)
    {
        using var document = JsonDocument.Parse(json);
        var settings = document.RootElement;
        double Read(string name, double limit, double standard) =>
            settings.ValueKind == JsonValueKind.Object && settings.TryGetProperty(name, out var value)
                && value.ValueKind == JsonValueKind.Number ? Math.Clamp(value.GetDouble(), 0, limit) : standard;
        _dustIntensity = Read("intensity", 1, WorldFootsteps.DefaultIntensity);
        _dustVariation = Read("variation", 1, WorldFootsteps.DefaultVariation);
        _world.Footsteps.ConfigureDust(_dustIntensity, Read("spread", 1.5, WorldFootsteps.DefaultSpread), _dustVariation);
        _dust?.Configure(_dustIntensity, _dustVariation);
    }

    // The settings usually arrive before the first step builds the dust.
    private GraphicsStepDust NewDust()
    {
        var dust = new GraphicsStepDust(Scene);
        dust.Configure(_dustIntensity, _dustVariation);
        return dust;
    }
}
