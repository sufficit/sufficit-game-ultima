namespace Ultima.Models.Core;

/// <summary>Instance properties supported by the corresponding vegetation renderer.</summary>
public sealed class VegetationPlacementModel(string displayName, double? baseHeightM, double maxHeightM) : PlacementModel
{
    public override string DisplayName => displayName;

    private static readonly PlacementParameter Tint = new("tintRgb", "Cor da vegetação", "sRGB24",
        0, 0xffffff, 0xffffff, Integral: true);

    public override IReadOnlyList<PlacementParameter> Parameters { get; } = Array.AsReadOnly<PlacementParameter>(baseHeightM is { } height
        ? [.. CommonParameters, Tint, new("heightM", "Altura", "m", 0.1, maxHeightM, height)]
        : [.. CommonParameters, Tint]);

    public override IReadOnlyDictionary<string, double>? Apply(IReadOnlyDictionary<string, double> current,
        IReadOnlyDictionary<string, double> patch)
    {
        if (patch.ContainsKey("scaleY") && !patch.ContainsKey("heightM"))
            current = current.Where(entry => entry.Key != "heightM").ToDictionary();
        return base.Apply(current, patch);
    }

    public override double Read(PlacementParameter parameter, IReadOnlyDictionary<string, double> values, double scale, double rotation) =>
        (parameter.Key, baseHeightM) switch
        {
            ("heightM", _) when !values.ContainsKey(parameter.Key) =>
                parameter.Default * (values.TryGetValue("scaleY", out var vertical) ? vertical : scale),
            ("scaleY", { } height) when values.TryGetValue("heightM", out var metres) => metres / height,
            _ => base.Read(parameter, values, scale, rotation)
        };
}
