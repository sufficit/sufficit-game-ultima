using System.Globalization;
using System.Text.Json;

namespace Ultima.Pages;

public sealed record LiveGraphicsSettings(int Resolution, string Density, bool Shadows, bool Fxaa)
{
    internal const string StorageKey = "ultima.graphics-live.v1";
    internal static LiveGraphicsSettings Default { get; } = new(0, "dense", true, false);
    private Dictionary<string, int> Levels { get; init; } = new Dictionary<string, int>();

    internal static LiveGraphicsSettings Read(string? saved, string? previousDensity)
    {
        var parts = saved?.Split('|', 5);
        if (parts is not { Length: >= 4 })
            return Default with { Density = NormalizeDensity(previousDensity) };

        var settings = new LiveGraphicsSettings(
            int.TryParse(parts[0], CultureInfo.InvariantCulture, out var value) && value is >= 50 and <= 100 ? value : 0,
            NormalizeDensity(parts[1]), parts[2] != "0", parts[3] == "1");
        if (parts.Length == 4) return settings;
        try
        {
            var levels = JsonSerializer.Deserialize(parts[4], LocalPreferencesJson.Default.DictionaryStringInt32);
            if (levels is null) return settings;
            foreach (var option in GraphicsLevel.All)
                if (levels.TryGetValue(option.Key, out var level)) settings = settings.WithLevel(option, level);
        }
        catch (JsonException) { }
        return settings;
    }

    internal int Level(GraphicsLevel option) => Levels.TryGetValue(option.Key, out var level) ? level : option.Key switch
    {
        "resolution" => Resolution == 0 ? option.Minimum : option.Normalize(Resolution),
        "density" => Density switch { "normal" => 25, "very-dense" => 75, _ => 50 },
        "shadowStrength" => Shadows ? 50 : 0,
        "fxaa" => Fxaa ? 1 : -1,
        "ibl" or "rain" or "graphicsGrassNear" or "graphicsAmbient" => 100,
        "graphicsGrassDensity" or "graphicsShadows" => 1,
        _ => option.Start ?? option.Minimum
    };

    internal LiveGraphicsSettings WithLevel(GraphicsLevel option, int value)
    {
        value = option.Normalize(value);
        if (option == GraphicsLevel.Resolution) return this with { Resolution = value == option.Minimum ? 0 : value };
        var updated = new Dictionary<string, int>(Levels) { [option.Key] = value };
        return this with { Levels = updated };
    }

    internal LiveGraphicsSettings ResetGraphicsRenderer()
    {
        var updated = new Dictionary<string, int>(Levels);
        foreach (var option in GraphicsLevel.GraphicsTerrain.Concat(GraphicsLevel.GraphicsLighting).Concat(GraphicsLevel.Switches).Append(GraphicsLevel.GraphicsSharpness).Append(GraphicsLevel.GraphicsBloomStrength).Append(GraphicsLevel.GraphicsDepthOfField))
            updated.Remove(option.Key);
        return this with { Resolution = 0, Levels = updated };
    }

    internal int[] GraphicsRendererLevels() =>
        [Level(GraphicsLevel.GraphicsGrassDensity), Level(GraphicsLevel.GraphicsGrassNear),
            Level(GraphicsLevel.GraphicsShadows), Level(GraphicsLevel.GraphicsAmbient), Level(GraphicsLevel.GraphicsOcclusion),
            GraphicsLevel.Switches.Select((option, bit) => Level(option) << bit).Sum(),
            Level(GraphicsLevel.GraphicsSharpness), Level(GraphicsLevel.GraphicsBloomStrength), Level(GraphicsLevel.GraphicsDepthOfField)];

    // The switches the renderer reads only when it starts.
    internal int ReloadSwitches => GraphicsLevel.GraphicsReload.Select((option, bit) => Level(option) << bit).Sum();

    private static string NormalizeDensity(string? density) => density is "normal" or "very-dense" ? density : "dense";

    // Zero selects the renderer default. Graphics then keeps the native viewport ratio inside the Standard pixel budget
    // (WorldSceneResolution); otherwise it draws at this share of the native ratio.
    internal double ViewportScale => Resolution == 0 ? 0 : Resolution / 100d;

    internal string[] ToInterop() =>
        [Resolution.ToString(CultureInfo.InvariantCulture), Density, Shadows ? "1" : "0", Fxaa ? "1" : "0", JsonSerializer.Serialize(Levels, LocalPreferencesJson.Default.DictionaryStringInt32)];

    internal string Encode() => string.Join('|', ToInterop());
}
