using System.Text.Json;

namespace Ultima.Browser;

/// <summary>
/// The Sufficit.Graphics view (docs/PLAN-GRAPHICS-RENDERER.md): the surface edits go to the engine's journal through
/// <paramref name="applyEdits"/> (directly on the main thread, or posted to the rendering worker). Characters,
/// jobs and placements are not drawn yet, so placement updates ask for the full map.
/// </summary>
internal sealed class GraphicsWorldView(Func<string, ValueTask> applyEdits) : IWorldView
{
    public ValueTask PaintMapAsync(LiveGame.WorldMap map, CancellationToken token) =>
        applyEdits(map.Edits is { } edits ? JsonSerializer.Serialize(edits, LiveJson.Default.JsonElementArray) : "[]");

    public ValueTask SetMapJobsAsync(JsonElement[] jobs, CancellationToken token) => ValueTask.CompletedTask;

    public ValueTask PaintCharactersAsync(LiveGame.Character[] characters, CancellationToken token) => ValueTask.CompletedTask;

    public ValueTask AddRemoteAsync(string id, string? name, CancellationToken token) => ValueTask.CompletedTask;

    public ValueTask RemoveRemoteAsync(string id, CancellationToken token) => ValueTask.CompletedTask;

    public ValueTask<bool> ApplyWorldOpAsync(JsonElement op, CancellationToken token) => ValueTask.FromResult(false);
}
