using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Wind on the plants of the catalog. Their files carry no wind response, so the leaf materials game-canopy.js bends get
/// the one of the generated foliage; the library then sways every copy in the vertex shader, with no work per frame here.
/// </summary>
internal static class GraphicsFoliageWind
{
    /// <summary>Wind response of leaves, shared with the generated models (GraphicsModelBuilder).</summary>
    internal const float Leaves = .6f;

    /// <summary>Lets the leaves of a catalog plant follow the wind; any other asset stays rigid.</summary>
    internal static void Apply(string asset, Scene source)
    {
        var leaves = asset switch
        {
            "scenery.bush" => "bilberry_lod1",
            "flora.pine" => "Leaves_Pine",
            "flora.fern" or "flora.peach" or "flora.persimmon" => "Leaves",
            "flora.flowers" or "flora.ipe-yellow" or "flora.ipe-pink" => "Flowers",
            _ => null,
        };
        if (leaves is null) return;
        foreach (var node in source.Traverse())
            foreach (var primitive in node.Mesh?.Primitives ?? [])
                if (primitive.Material is { } material && material.Name == leaves) material.WindResponse = Leaves;
    }
}
