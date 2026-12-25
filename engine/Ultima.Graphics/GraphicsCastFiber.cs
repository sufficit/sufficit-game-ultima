using System.Text.Json;

namespace Ultima.Terrain.Graphics;

/// <summary>The dominant shaft diameter in micrometres and the profile's strand shape and finish.</summary>
internal readonly record struct GraphicsCastFiber(float Diameter, string? Pattern, float Oil, float Dryness)
{
    internal static GraphicsCastFiber Read(JsonElement profile)
    {
        var pattern = profile.TryGetProperty("hairPattern", out var shape) && shape.ValueKind == JsonValueKind.String
            ? shape.GetString() : null;
        return new(Bounded(profile, "hairDiameter", 35, 115), pattern is "wavy" or "curly" or "coily" ? pattern : null,
            Bounded(profile, "hairOil", 0, 1), Bounded(profile, "hairDryness", 0, 1));
    }

    private static float Bounded(JsonElement profile, string key, float min, float max) =>
        profile.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetSingle(out var amount) && float.IsFinite(amount) ? Math.Clamp(amount, min, max) : 0;
}
