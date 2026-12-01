namespace Ultima.Terrain;

// How many copies of each catalog asset the garden scatters and within which limits (moved from game-core.js). The
// positions come from TerrainScatter with the seed of the prototype name, so every client and renderer agrees.
internal static class WorldSceneryPlan
{
    internal const int SettingsSize = 7;

    // [count, minimum scale, maximum scale, maximum altitude, maximum slope, sink, minimum radius from the clearing]
    private static readonly Dictionary<string, double[]> Instances = new(StringComparer.Ordinal)
    {
        ["scenery.bush"] = [120, .7, 1.5, 15, .55, .02, 5],
        ["flora.flowers"] = [160, .7, 1.3, 12, .5, .01, 4.5],
        ["flora.mushroom"] = [60, .7, 1.6, 12, .5, .01, 5],
        ["flora.fern"] = [80, .7, 1.4, 14, .55, .02, 5],
        ["prop.log"] = [14, .8, 1.3, 15, .4, .06, 6],
        ["prop.stump"] = [16, .8, 1.4, 16, .45, .04, 6],
        // Procedural models from the C# descriptors: boulders per stone group, grass tufts (collection targets) and
        // pines, whose other limits come from the tree scatter kind.
        ["rock.boulder"] = [26, .6, 2.2, 26, .9, -.25, 6],
        ["scenery.grass"] = [420, .7, 1.5, 14, .55, 0, 4.5],
        ["tree.pine"] = [64, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN],
        // Low-poly alternatives, scattered only in the low-poly scenery style.
        ["rock.boulder2"] = [26, .6, 2.2, 26, .9, -.18, 6],
        ["scenery.grass2"] = [420, .7, 1.5, 14, .55, 0, 4.5],
    };

    /// <summary>Assets the standard scenery style scatters, in catalog order.</summary>
    internal static readonly string[] Standard = ["flora.fern", "flora.flowers", "flora.mushroom", "prop.log", "prop.stump", "scenery.bush"];

    /// <summary>Scatter settings of an asset, empty when it is not scattered.</summary>
    internal static double[] Settings(string id) => Instances.GetValueOrDefault(id, []);

    /// <summary>Seed id of an asset's scatter: the prototype name the Babylon.js game gave it.</summary>
    internal static string SeedId(string id) => "glb-" + id;
}
