using System.Text.Json;

namespace Ultima.Browser;

/// <summary>
/// The Sufficit.Graphics view (docs/PLAN-GRAPHICS-RENDERER.md): the session's world goes to the scene through
/// <paramref name="send"/> as (kind, JSON) — "edits", "placements" or "remotes" — directly on the main thread or posted to
/// the rendering worker. Jobs are not drawn yet.
/// </summary>
internal sealed class GraphicsWorldView(Func<string, string, ValueTask> send) : IWorldView
{
    public async ValueTask PaintMapAsync(LiveGame.WorldMap map, CancellationToken token)
    {
        await send("edits", Json(map.Edits));
        await send("placements", Json(map.Placements));
    }

    public ValueTask SetMapJobsAsync(JsonElement[] jobs, CancellationToken token) => ValueTask.CompletedTask;

    public ValueTask PaintCharactersAsync(LiveGame.Character[] characters, CancellationToken token) =>
        send("remotes", JsonSerializer.Serialize(characters.Where(c => c.Id is not null)
            .Select(c => new RemoteUpdate("pose", c.Id!, c.Name, c.X, c.Z, c.Yaw)).ToArray(), LiveJson.Default.RemoteUpdateArray));

    public ValueTask AddRemoteAsync(string id, string? name, CancellationToken token) =>
        send("remotes", JsonSerializer.Serialize([new RemoteUpdate("add", id, name, 0, 0, 0)], LiveJson.Default.RemoteUpdateArray));

    public ValueTask RemoveRemoteAsync(string id, CancellationToken token) =>
        send("remotes", JsonSerializer.Serialize([new RemoteUpdate("remove", id, null, 0, 0, 0)], LiveJson.Default.RemoteUpdateArray));

    // Placement ops change the scene's own list; any other op asks the session for the full map.
    public async ValueTask<bool> ApplyWorldOpAsync(JsonElement op, CancellationToken token)
    {
        if (op.ValueKind != JsonValueKind.Object || !op.TryGetProperty("kind", out var kind) ||
            kind.GetString() is not ("place" or "remove" or "customize")) return false;
        await send("op", op.GetRawText());
        return true;
    }

    private static string Json(JsonElement[]? items) => items is null ? "[]" : JsonSerializer.Serialize(items, LiveJson.Default.JsonElementArray);
}
