namespace Ultima.Models.Core;

/// <summary>Default transform contract, including imported models.</summary>
public class PlacementModel : IEditablePlacementModel
{
    protected static IReadOnlyList<PlacementParameter> CommonParameters { get; } = Array.AsReadOnly<PlacementParameter>(
    [
        new("scaleX", "Largura", "multiplicador", 0.05, 8, 1, "scale"),
        new("scaleY", "Altura", "multiplicador", 0.05, 8, 1, "scale"),
        new("scaleZ", "Profundidade", "multiplicador", 0.05, 8, 1, "scale"),
        new("rotationY", "Rotação horizontal", "rad", -2 * Math.PI, 2 * Math.PI, 0, "rot")
    ]);

    public virtual string? DisplayName => null;
    public virtual IReadOnlyList<PlacementParameter> Parameters => CommonParameters;

    public virtual double Read(PlacementParameter parameter, IReadOnlyDictionary<string, double> values, double scale, double rotation) =>
        values.TryGetValue(parameter.Key, out var value) ? value : parameter.Inherits switch
        {
            "scale" => scale,
            "rot" => rotation,
            _ => parameter.Default
        };

    public virtual IReadOnlyDictionary<string, double>? Apply(IReadOnlyDictionary<string, double> current,
        IReadOnlyDictionary<string, double> patch)
    {
        if (patch.Count == 0) return null;

        var next = new Dictionary<string, double>(current, StringComparer.Ordinal);
        foreach (var (key, value) in patch)
        {
            var parameter = Parameters.FirstOrDefault(p => p.Key == key);
            if (parameter is null || !double.IsFinite(value) || value < parameter.Min || value > parameter.Max ||
                (parameter.Integral && Math.Truncate(value) != value))
                return null;
            next[key] = Normalize(parameter, value);
        }
        return next;
    }

    protected virtual double Normalize(PlacementParameter parameter, double value) => value;
}
