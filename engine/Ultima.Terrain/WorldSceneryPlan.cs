namespace Ultima.Terrain;

// How many copies of each asset the game scatters and within which limits. The positions come from TerrainScatter with
// the seed of the prototype name, so every client and renderer agrees.
internal static class WorldSceneryPlan
{
    internal const int SettingsSize = 7;

    // The engine's only reference to the garden's scenery: it goes away when the game becomes a project of its own.
    private static readonly WorldScenery Current = WorldGardenScenery.Create();

    /// <summary>Assets the standard scenery style scatters, in catalog order.</summary>
    internal static string[] Standard => Current.Standard;

    /// <summary>The game's limits for pines, loose stones and workshop items (see <see cref="TerrainScatterPlan"/>).</summary>
    internal static WorldScenery Limits => Current;

    /// <summary>Scatter settings of an asset, empty when it is not scattered.</summary>
    internal static double[] Settings(string id) => Current.Instances.GetValueOrDefault(id, []);

    /// <summary>Seed id of an asset's scatter: the prototype name the Babylon.js game gave it.</summary>
    internal static string SeedId(string id) => "glb-" + id;
}
