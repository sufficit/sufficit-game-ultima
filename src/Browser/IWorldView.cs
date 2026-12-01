using System.Text.Json;

namespace Ultima.Browser;

/// <summary>
/// Where the live session shows the shared world: the Babylon.js game through its browser bridge (<see cref="JsWorldView"/>)
/// or the Sufficit.Graphics scene (<see cref="GraphicsWorldView"/>). The session decides what and when; the view draws.
/// </summary>
internal interface IWorldView
{
    ValueTask PaintMapAsync(LiveGame.WorldMap map, CancellationToken token);

    ValueTask SetMapJobsAsync(JsonElement[] jobs, CancellationToken token);

    ValueTask PaintCharactersAsync(LiveGame.Character[] characters, CancellationToken token);

    ValueTask AddRemoteAsync(string id, string? name, CancellationToken token);

    ValueTask RemoveRemoteAsync(string id, CancellationToken token);

    /// <summary>Applies one placement update; false makes the session reload the full map.</summary>
    ValueTask<bool> ApplyWorldOpAsync(JsonElement op, CancellationToken token);
}
