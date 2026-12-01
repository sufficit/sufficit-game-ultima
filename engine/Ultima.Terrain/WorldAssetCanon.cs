namespace Ultima.Terrain;

// How a catalog asset enters the world (moved from game-core.js): every prototype is scaled uniformly so its largest
// dimension measures the asset's canonical size in metres, with the origin at the centre of its base. Placements then
// only move, turn and scale the prototype.
internal static class WorldAssetCanon
{
    private static readonly Dictionary<string, double> Sizes = new(StringComparer.Ordinal)
    {
        ["scenery.bush"] = .95, ["scenery.bush-lod2"] = .95, ["flora.flowers"] = .55, ["flora.mushroom"] = .32,
        ["flora.fern"] = 1.15, ["prop.log"] = 2.3, ["prop.stump"] = .75, ["flora.pine"] = 7.0, ["rock.boulder2"] = 1.9,
        ["scenery.grass2"] = .55,
    };

    /// <summary>Largest dimension of the prototype in metres; 1 for assets without a size of their own.</summary>
    internal static double Size(string id) => Sizes.GetValueOrDefault(id, 1);

    /// <summary>
    /// Uniform scale and offset that normalize bounds [min x, min y, min z, max x, max y, max z]: returns
    /// [scale, offset x, offset y, offset z] so that scale * p + offset centres the base on the origin.
    /// </summary>
    internal static double[] Normalize(double size, double minX, double minY, double minZ, double maxX, double maxY, double maxZ)
    {
        var largest = Math.Max(maxX - minX, Math.Max(maxY - minY, maxZ - minZ));
        var scale = size / (largest > 0 ? largest : 1);
        return [scale, -(minX + maxX) / 2 * scale, -minY * scale, -(minZ + maxZ) / 2 * scale];
    }
}
