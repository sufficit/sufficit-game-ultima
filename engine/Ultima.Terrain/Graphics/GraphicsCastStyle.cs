using System.Text.Json;

namespace Ultima.Terrain.Graphics;

/// <summary>Complexion, facial shape and accessories from an office cast profile.</summary>
internal readonly record struct GraphicsCastStyle(int? Complexion, float Jaw, float Nose, float Lips,
    string? Haircut, int? HairColor, bool Glasses, string? HairPattern, float HairOil, float HairDryness)
{
    internal static GraphicsCastStyle Read(JsonElement member)
    {
        if (!member.TryGetProperty("profile", out var profile) || profile.ValueKind != JsonValueKind.Object) return default;
        profile.TryGetProperty("features", out var features);
        var haircut = Text(profile, "hairStyle");
        var pattern = Text(profile, "hairPattern");
        return new(Color(profile, "skin"), Amount(features, "jawWidth"), Amount(features, "noseProjection"),
            Amount(features, "lipFullness"), haircut is "short" or "bob" ? haircut : null,
            Color(profile, "hairColor"), Text(profile, "eyewear") == "glasses",
            pattern is "wavy" or "curly" or "coily" ? pattern : null,
            Amount(profile, "hairOil", min: 0), Amount(profile, "hairDryness", min: 0));
    }

    private static string? Text(JsonElement profile, string key) =>
        profile.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static int? Color(JsonElement profile, string key) =>
        profile.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetInt32(out var rgb) && rgb is >= 0 and <= 0xffffff ? rgb : null;

    private static float Amount(JsonElement features, string name, float min = -1) =>
        features.ValueKind == JsonValueKind.Object && features.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetSingle(out var amount) && float.IsFinite(amount) ? Math.Clamp(amount, min, 1) : 0;
}
