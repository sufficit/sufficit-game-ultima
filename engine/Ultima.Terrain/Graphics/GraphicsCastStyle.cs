using System.Text.Json;

namespace Ultima.Terrain.Graphics;

/// <summary>Optional complexion and signed facial shape controls from an office cast profile.</summary>
internal readonly record struct GraphicsCastStyle(int? Complexion, float Jaw, float Nose, float Lips)
{
    internal static GraphicsCastStyle Read(JsonElement member)
    {
        if (!member.TryGetProperty("profile", out var profile) || profile.ValueKind != JsonValueKind.Object) return default;
        int? skin = profile.TryGetProperty("skin", out var color) && color.ValueKind == JsonValueKind.Number &&
            color.TryGetInt32(out var packed) && packed is >= 0 and <= 0xffffff ? packed : null;
        if (!profile.TryGetProperty("features", out var features) || features.ValueKind != JsonValueKind.Object)
            return new(skin, 0, 0, 0);
        return new(skin, Amount(features, "jawWidth"), Amount(features, "noseProjection"), Amount(features, "lipFullness"));
    }

    private static float Amount(JsonElement features, string name) =>
        features.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetSingle(out var amount) && float.IsFinite(amount) ? Math.Clamp(amount, -1, 1) : 0;
}
