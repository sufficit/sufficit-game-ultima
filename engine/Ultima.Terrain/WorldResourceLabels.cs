namespace Ultima.Terrain;

/// <summary>The item name a collected garden object gives, by catalog asset or model; unknown assets keep their id.</summary>
internal static class WorldResourceLabels
{
    internal static string Label(string asset) => WorldItemCatalog.Current.Find(asset)?.Name ?? asset;
}
