namespace Ultima.Terrain;

/// <summary>The item name a collected garden object gives, by catalog asset or model; unknown assets keep their id.</summary>
internal static class WorldResourceLabels
{
    private static readonly Dictionary<string, string> Labels = new(StringComparer.Ordinal)
    {
        ["tree.pine"] = "Pinheiro", ["flora.pine"] = "Pinheiro", ["rock.boulder"] = "Pedra", ["rock.boulder2"] = "Pedra",
        ["scenery.grass"] = "Tufo de grama", ["scenery.grass2"] = "Tufo de grama", ["scenery.bush"] = "Arbusto",
        ["flora.flowers"] = "Flores", ["flora.mushroom"] = "Cogumelo", ["flora.fern"] = "Samambaia", ["prop.lantern"] = "Luminária",
        ["ore.iron"] = "Minério de ferro", ["ore.copper"] = "Minério de cobre", ["stone.pebble"] = "Pedra",
        ["prop.log"] = "Tronco caído", ["prop.stump"] = "Toco", ["material.water"] = "Água", ["material.rock"] = "Rocha",
    };

    internal static string Label(string asset) => Labels.GetValueOrDefault(asset, asset);
}
