namespace Ultima.Terrain;

/// <summary>What Ultima's garden scatters (content of the game, not of the engine; moved from game-core.js).</summary>
internal static class WorldGardenScenery
{
    // [count, minimum scale, maximum scale, maximum altitude, maximum slope, sink, minimum radius from the clearing]
    internal static WorldScenery Create() => new(
        ["flora.fern", "flora.flowers", "flora.mushroom", "prop.log", "prop.stump", "scenery.bush"],
        new(StringComparer.Ordinal)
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
    },
        // Pines keep clear of the clearing and the summits, with a single scale; the count comes from the caller.
        Pines: new(double.NaN, 6.5, 17, .5, .75, .75, 0), PineAttempts: 2400,
        // Hand-sized stones, 20 to 35 cm across.
        LooseStones: new(20, 5, 12, .55, .20, .35, 0),
        // Catalog items placed from the workshop: a few, mid-sized, slightly sunk.
        Workshop: new(3, 6, 16, .55, .85, 1.25, .02));
}
