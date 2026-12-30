using System.Text.Json;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// A model registered while the game runs with its copies already planted in the garden, ready for a view to draw.
/// </summary>
internal sealed record WorldWorkshopScatter(string Id, Mesh Mesh, WorldScatterCopies Copies, ObstacleShape? Shape, double Foot)
{
    /// <summary>What precedes a copy's index in its resource id, for collecting.</summary>
    internal string IdPrefix => $"catalog:glb-{Id}:";

    /// <summary>
    /// Plants the model a request names: a JSON array with its id and, optionally, the options below. Null when the
    /// request has no id or the game did not receive the model.
    /// </summary>
    internal static WorldWorkshopScatter? Plant(WorldModelLibrary library, JsonElement request, TerrainSurface surface) =>
        request.GetArrayLength() > 0 && request[0].GetString() is { } id
            ? Plant(library, id, request.GetArrayLength() > 1 ? request[1] : default, surface)
            : null;

    /// <summary>
    /// Plants a registered model; null for any other. <paramref name="options"/> may give count, minScale, maxScale and
    /// sink; what it leaves out takes the game's limits for workshop items.
    /// </summary>
    internal static WorldWorkshopScatter? Plant(WorldModelLibrary library, string id, JsonElement options, TerrainSurface surface)
    {
        if (!library.IsRegistered(id) || library.Scattered(id, id) is not var (mesh, shape, foot)) return null;
        var sink = Number(options, "sink");
        var cast = WorldCast.Current;
        var copies = WorldScatterCopies.Plant("workshop", id, [Number(options, "count"), Number(options, "minScale"),
            Number(options, "maxScale"), double.NaN, double.NaN, sink, double.NaN], surface, cast.GuideX, cast.GuideZ);
        // A negative sink raises the copies on purpose: those keep their height.
        return new(id, mesh, copies, shape, sink < 0 ? 0 : foot);
    }

    private static double Number(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) &&
        value.ValueKind == JsonValueKind.Number ? value.GetDouble() : double.NaN;
}
