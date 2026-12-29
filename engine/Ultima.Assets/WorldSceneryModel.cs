using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// A catalog model of the garden's standard scenery with its copies already planted, ready for a view to draw.
/// </summary>
internal sealed record WorldSceneryModel(string Id, Mesh Mesh, WorldScatterCopies Copies, ObstacleShape? Shape, double Foot)
{
    /// <summary>What precedes a copy's index in its resource id, for collecting.</summary>
    internal string IdPrefix => $"catalog:{WorldSceneryPlan.SeedId(Id)}:";

    /// <summary>
    /// Loads the standard scenery in catalog order and plants each model as soon as its file arrives, before asking
    /// for the next one. A model that is unknown or refused is skipped.
    /// </summary>
    internal static async Task PlantStandardAsync(WorldModelLibrary library, TerrainSurface surface, Action<WorldSceneryModel> planted)
    {
        foreach (var id in WorldSceneryPlan.Standard)
        {
            if (await library.LoadAsync(id) is null) continue;
            var seedId = WorldSceneryPlan.SeedId(id);
            if (library.Scattered(id, seedId) is not var (mesh, shape, foot)) continue;
            var cast = WorldCast.Current;
            planted(new(id, mesh, WorldScatterCopies.Plant("instances", seedId, WorldSceneryPlan.Settings(id), surface,
                cast.GuideX, cast.GuideZ), shape, foot));
        }
    }
}
