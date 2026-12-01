using System.Text.Json;

namespace Ultima.Browser;

/// <summary>
/// The Sufficit.Graphics view (docs/PLAN-GRAPHICS-RENDERER.md): the surface edits go to the engine's journal through
/// <paramref name="applyEdits"/> and the catalog placements through <paramref name="applyPlacements"/> (directly on the
/// main thread, or posted to the rendering worker). Characters and jobs are not drawn yet, and placement updates ask for
/// the full map.
/// </summary>
internal sealed class GraphicsWorldView(Func<string, ValueTask> applyEdits, Func<string, ValueTask> applyPlacements) : IWorldView
{
    public async ValueTask PaintMapAsync(LiveGame.WorldMap map, CancellationToken token)
    {
        await applyEdits(Json(map.Edits));
        await applyPlacements(Json(map.Placements));
    }

    private static string Json(JsonElement[]? items) => items is null ? "[]" : JsonSerializer.Serialize(items, LiveJson.Default.JsonElementArray);

    public ValueTask SetMapJobsAsync(JsonElement[] jobs, CancellationToken token) => ValueTask.CompletedTask;

    public ValueTask PaintCharactersAsync(LiveGame.Character[] characters, CancellationToken token) => ValueTask.CompletedTask;

    public ValueTask AddRemoteAsync(string id, string? name, CancellationToken token) => ValueTask.CompletedTask;

    public ValueTask RemoveRemoteAsync(string id, CancellationToken token) => ValueTask.CompletedTask;

    public ValueTask<bool> ApplyWorldOpAsync(JsonElement op, CancellationToken token) => ValueTask.FromResult(false);
}
