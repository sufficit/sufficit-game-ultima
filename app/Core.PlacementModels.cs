namespace Ultima.Models.Core;

/// <summary>Public numeric parameter of a placed model instance.</summary>
public sealed record PlacementParameter(string Key, string Label, string Unit,
    double Min, double Max, double Default, string? Inherits = null, bool Integral = false)
{
    public double Read(IReadOnlyDictionary<string, double> values) =>
        values.TryGetValue(Key, out var value) ? value : Default;
}

/// <summary>A model declares and validates its own instance parameters.</summary>
public interface IEditablePlacementModel
{
    string? DisplayName { get; }
    IReadOnlyList<PlacementParameter> Parameters { get; }

    /// <summary>Resolves a parameter against persisted overrides and the placement transform.</summary>
    double Read(PlacementParameter parameter, IReadOnlyDictionary<string, double> values, double scale, double rotation);

    /// <summary>Accepts the requested patch and preserves omitted values.</summary>
    IReadOnlyDictionary<string, double>? Apply(IReadOnlyDictionary<string, double> current,
        IReadOnlyDictionary<string, double> patch);
}
