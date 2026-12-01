using System.Text.Json;
using Microsoft.JSInterop;

namespace Ultima.Browser;

/// <summary>The Babylon.js game view: forwards the session's world to <c>game.*</c> in the browser.</summary>
internal sealed class JsWorldView(IJSRuntime js) : IWorldView
{
    public ValueTask PaintMapAsync(LiveGame.WorldMap map, CancellationToken token) => js.InvokeVoidAsync("game.live.paintMap", token, map);

    public ValueTask SetMapJobsAsync(JsonElement[] jobs, CancellationToken token) => js.InvokeVoidAsync("game.setMapJobs", token, (object)jobs);

    public ValueTask PaintCharactersAsync(LiveGame.Character[] characters, CancellationToken token) =>
        js.InvokeVoidAsync("game.live.paintCharacters", token, (object)characters);

    public ValueTask AddRemoteAsync(string id, string? name, CancellationToken token) => js.InvokeVoidAsync("game.addRemote", token, id, name);

    public ValueTask RemoveRemoteAsync(string id, CancellationToken token) => js.InvokeVoidAsync("game.removeRemote", token, id);

    public async ValueTask<bool> ApplyWorldOpAsync(JsonElement op, CancellationToken token)
    {
        try { return (await js.InvokeAsync<JsonElement>("game.applyWorldOp", token, op)).ValueKind == JsonValueKind.True; }
        catch (JSException) { return false; }
    }
}
