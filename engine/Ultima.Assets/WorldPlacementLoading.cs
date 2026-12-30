using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Loads the models of the server's map and stands each object in the garden, solid from then on. It needs no view:
/// one only draws what it is told.
/// </summary>
internal static class WorldPlacementLoading
{
    internal const string Lantern = "prop.lantern";

    /// <summary>
    /// Places a map (server JSON array). The first map fills the garden as each model arrives; a later one replaces it
    /// at once when all have arrived. <paramref name="replace"/> runs before the lanterns and tells whether the former
    /// objects left; <paramref name="show"/> receives each object. Returns false when a newer map took over.
    /// </summary>
    internal static async Task<bool> RunAsync<TSet>(string json, WorldModelLibrary library, WorldGardenObjects<TSet> garden,
        double playerX, double playerZ, Func<double, double, double> height, Action<bool> replace, Action<WorldPlacementModel> show)
        where TSet : WorldScatterSet
    {
        var turn = garden.Placed.Begin();
        var wanted = WorldPlacementRequest.Read(json, playerX, playerZ);
        foreach (var request in wanted)
            if (request.Asset != Lantern) _ = library.LoadAsync(request.Asset);
        var waiting = new List<WorldPlacementModel>();
        foreach (var request in wanted)
        {
            if (request.Asset == Lantern) continue;
            var source = await library.LoadAsync(request.Asset);
            // A newer map arrived while the models loaded: it replaces this one.
            if (!garden.Placed.IsCurrent(turn)) return false;
            if (source is null) continue;
            var model = FromModel(request, source, library, height);
            if (turn.Filling) Stand(model);
            else waiting.Add(model);
        }
        garden.Placed.Finish(turn);
        replace(!turn.Filling);
        foreach (var model in waiting) Stand(model);
        foreach (var request in wanted)
            if (request.Asset == Lantern) Stand(FromLantern(request, height));
        return true;

        void Stand(WorldPlacementModel model)
        {
            garden.Place(model.Request.Uid, model.Placed, height);
            show(model);
        }
    }

    // The prototype is normalized as in the Babylon.js game: largest side = canonical size, base centred.
    private static WorldPlacementModel FromModel(WorldPlacementRequest request, Scene source, WorldModelLibrary library,
        Func<double, double, double> height)
    {
        var asset = request.Asset;
        var bounds = source.ComputeBounds();
        var canon = WorldAssetCanon.Normalize(library.Size(asset), bounds.Min.X, bounds.Min.Y, bounds.Min.Z,
            bounds.Max.X, bounds.Max.Y, bounds.Max.Z);
        var pose = WorldPlacementPose.Read(request.Placement, (bounds.Max.Y - bounds.Min.Y) * canon[0], height);
        return new(request, Object(request, pose, request.OwnHeight ? 0 : library.Foot(asset), () => library.Shape(asset)), pose.Tint, source, canon);
    }

    private static WorldPlacementModel FromLantern(WorldPlacementRequest request, Func<double, double, double> height)
    {
        Span<double> settings = stackalloc double[WorldLanterns.SettingsSize];
        WorldLanterns.Settings(request.Placement, settings);
        var pole = (float)settings[0];
        var pose = WorldPlacementPose.Read(request.Placement, double.NaN, height);
        return new(request, Object(request, pose, WorldLanternShape.BaseRadius, () => WorldLanternShape.Create(pole)), pose.Tint, null, null);
    }

    private static WorldPlacedObject Object(WorldPlacementRequest request, WorldPlacementPose pose, double foot,
        Func<ObstacleShape?> shape) =>
        new(request.Asset, pose.Translation, pose.Rotation, pose.Scale, request.OwnHeight, foot, shape);
}
