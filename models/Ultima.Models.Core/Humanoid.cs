namespace Ultima.Models.Core;

/// <summary>Species contract for resolving authoring overrides into measured humanoid bodies.</summary>
public abstract class Humanoid
{
    public abstract string Id { get; }

    public abstract HumanoidBody Resolve(HumanoidProfile profile);

    /// <summary>Resolves a catalog profile or the default human when no profile is supplied.</summary>
    public static HumanoidBody ResolveBody(HumanoidProfile? profile)
    {
        profile ??= new HumanoidProfile();
        return profile.Species switch
        {
            HomoSapiens.SpeciesId => HomoSapiens.Instance.Resolve(profile),
            _ => throw new ArgumentException("Unknown humanoid species.", nameof(profile))
        };
    }

    protected static double Read(double? value, double fallback, double min, double max, string name)
    {
        if (value is null) return fallback;
        if (!double.IsFinite(value.Value) || value.Value < min || value.Value > max)
            throw new ArgumentOutOfRangeException(name);
        return value.Value;
    }

    protected static BodyColor ReadColor(BodyColor? value, BodyColor fallback, string name)
    {
        if (value is not { } color) return fallback;
        if (!Valid(color.Red) || !Valid(color.Green) || !Valid(color.Blue))
            throw new ArgumentOutOfRangeException(name);
        return color;

        static bool Valid(double channel) => double.IsFinite(channel) && channel is >= 0 and <= 1;
    }
}
