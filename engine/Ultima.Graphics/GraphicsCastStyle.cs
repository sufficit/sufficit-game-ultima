using System.Text.Json;

namespace Ultima.Terrain.Graphics;

/// <summary>Complexion, facial shape and accessories from an office cast profile.</summary>
internal readonly record struct GraphicsCastStyle(int? Complexion, float Jaw, float Nose, float Lips,
    string? Haircut, int? HairColor, bool Glasses, GraphicsCastFiber Fiber, float NoseWidth, float Eyes, float Brows, float Lashes)
{
    internal string? HairPattern => Fiber.Pattern;
    internal float HairOil => Fiber.Oil;
    internal float HairDryness => Fiber.Dryness;

    /// <summary>Reads a roster entry. Controls it omits get a small variation that stays the same for the actor's name.</summary>
    internal static GraphicsCastStyle Read(JsonElement member, string actor)
    {
        var known = member.TryGetProperty("profile", out var profile) && profile.ValueKind == JsonValueKind.Object;
        JsonElement features = default;
        if (known) profile.TryGetProperty("features", out features);
        var feminine = known && Text(profile, "faceStyle") == "feminine";
        var face = new GraphicsCastStyle
        {
            Jaw = Amount(features, "jawWidth") ?? (feminine ? -.6f : 0),
            NoseWidth = Amount(features, "noseWidth") ?? (feminine ? -.3f : 0),
            Nose = Trait("noseProjection", 0), Lips = Trait("lipFullness", .35f), Eyes = Trait("eyeDepth", 0),
            Brows = Trait("browLift", .35f), Lashes = Trait("lashLength", .6f),
        };
        if (!known) return face;
        var haircut = Text(profile, "hairStyle");
        return face with
        {
            Complexion = Color(profile, "skin"), Haircut = haircut is "short" or "bob" ? haircut : null,
            HairColor = Color(profile, "hairColor"), Glasses = Text(profile, "eyewear") == "glasses", Fiber = GraphicsCastFiber.Read(profile),
        };

        float Trait(string control, float lift) => Amount(features, control) ?? Math.Clamp(Variation(actor, control) + (feminine ? lift : 0), -1, 1);
    }

    // FNV-1a over the UTF-16 units, as cast-portrait.js, so an actor keeps the same face in both renderers.
    private static float Variation(string actor, string control)
    {
        var hash = 2166136261;
        foreach (var unit in $"{actor}|{control}") hash = unchecked((hash ^ unit) * 16777619);
        return (float)((hash / 4294967295d - .5) * .85);
    }

    private static string? Text(JsonElement profile, string key) =>
        profile.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static int? Color(JsonElement profile, string key) =>
        profile.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetInt32(out var rgb) && rgb is >= 0 and <= 0xffffff ? rgb : null;

    private static float? Amount(JsonElement features, string name) =>
        features.ValueKind == JsonValueKind.Object && features.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetSingle(out var amount) && float.IsFinite(amount) ? Math.Clamp(amount, -1, 1) : null;
}
