namespace Ultima.Models.Core;

/// <summary>Lantern properties in addition to the shared transform.</summary>
public sealed class LanternPlacementModel : PlacementModel
{
    public const string AssetId = "prop.lantern";
    public override string DisplayName => "Luminária";
    public static PlacementParameter PoleHeight { get; } = new("poleHeight", "Altura da haste", "m", 0.5, 5, 1.4);
    public static PlacementParameter LightIntensity { get; } = new("lightIntensity", "Intensidade da luz", "intensidade", 0, 3, 1.05);
    public static PlacementParameter LightLumens { get; } = new("lightLumens", "Fluxo luminoso", "lm", 0, 5000, 1.05 * 4 * Math.PI);
    public static PlacementParameter LightColor { get; } = new("lightRgb", "Cor da luz", "sRGB24", 0, 0xffffff, 0xffab4d, Integral: true);
    public override IReadOnlyList<PlacementParameter> Parameters { get; } =
        Array.AsReadOnly<PlacementParameter>([.. CommonParameters, PoleHeight, LightLumens, LightColor, LightIntensity]);

    public override double Read(PlacementParameter parameter, IReadOnlyDictionary<string, double> values, double scale, double rotation) =>
        parameter == LightLumens && !values.ContainsKey(LightLumens.Key)
            ? LightIntensity.Read(values) * 4 * Math.PI
            : base.Read(parameter, values, scale, rotation);

    public override IReadOnlyDictionary<string, double>? Apply(IReadOnlyDictionary<string, double> current,
        IReadOnlyDictionary<string, double> patch)
    {
        if (patch.ContainsKey(LightLumens.Key))
        {
            current = current.Where(entry => entry.Key != LightIntensity.Key).ToDictionary();
            if (patch.ContainsKey(LightIntensity.Key))
                patch = patch.Where(entry => entry.Key != LightIntensity.Key).ToDictionary();
        }
        else if (patch.ContainsKey(LightIntensity.Key))
            current = current.Where(entry => entry.Key != LightLumens.Key).ToDictionary();
        return base.Apply(current, patch);
    }

    // Pole geometry shares prototypes at centimetre precision.
    protected override double Normalize(PlacementParameter parameter, double value) =>
        parameter == PoleHeight || parameter == LightIntensity ? Math.Round(value, 2) : value;
}
