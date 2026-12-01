namespace Ultima.Terrain;

/// <summary>Physical declarations for loose objects and gatherable plants in the garden.</summary>
internal static class WorldAssetPhysics
{
    // Density in kg/m³ times the fraction of the model bounds occupied by the material.
    // The deadfall model includes hollow wood, projecting branches and empty space around them.
    private static readonly Dictionary<string, (int Kind, double Density, double Fill)> Assets = new(StringComparer.Ordinal)
    {
        ["prop.log"] = (1, 380, .065),
        ["prop.stump"] = (1, 360, .39),
        ["rock.boulder"] = (1, 2500, .44),
        ["rock.boulder2"] = (1, 2500, .44),
        ["scenery.bush"] = (2, 580, .012),
        ["flora.fern"] = (2, 380, .014),
        ["flora.flowers"] = (2, 450, .025),
        ["flora.mushroom"] = (2, 450, .10)
    };

    internal static int Kind(string id) => Assets.GetValueOrDefault(id).Kind;

    /// <summary>Estimated kilograms from the scaled local bounds in metres, before rotation.</summary>
    internal static double Mass(string id, double width, double height, double depth)
    {
        var volume = width * height * depth;
        if (width <= 0 || height <= 0 || depth <= 0 || !double.IsFinite(volume)
            || !Assets.TryGetValue(id, out var asset)) return 0;
        return volume * asset.Density * asset.Fill;
    }

    internal static double Weight(double mass) => PlayerSegmentMass.Gravity * mass;
}
