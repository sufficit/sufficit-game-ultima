using System.Globalization;

namespace Ultima.Pages;

public sealed record LiveGraphicsSettings(int Resolution, string Density, bool Shadows, bool Fxaa)
{
    internal const string StorageKey = "ultima.graphics-live.v1";
    internal static LiveGraphicsSettings Default { get; } = new(0, "dense", true, false);

    internal static LiveGraphicsSettings Read(string? saved, string? previousDensity)
    {
        if (saved?.Split('|') is not [var scale, var density, var shadows, var fxaa])
            return Default with { Density = NormalizeDensity(previousDensity) };

        return new(int.TryParse(scale, CultureInfo.InvariantCulture, out var value) && value is >= 50 and <= 100
            ? value : 0, NormalizeDensity(density), shadows != "0", fxaa == "1");
    }

    private static string NormalizeDensity(string? density) => density is "normal" or "very-dense" ? density : "dense";

    internal string[] ToInterop() => [Resolution.ToString(CultureInfo.InvariantCulture), Density, Shadows ? "1" : "0", Fxaa ? "1" : "0"];

    internal string Encode() => string.Join('|', ToInterop());
}
