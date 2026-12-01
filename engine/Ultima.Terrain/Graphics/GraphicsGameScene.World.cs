namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    /// <summary>
    /// One entry point for the live world (GraphicsWorldView): "edits" (surface edit list), "placements" (placement list)
    /// or "remotes" (remote player updates), each as server JSON.
    /// </summary>
    internal Task ApplyWorldAsync(string kind, string json)
    {
        switch (kind)
        {
            case "edits": ApplyEdits(json); return Task.CompletedTask;
            case "placements": return SetPlacementsAsync(json);
            case "remotes": ApplyRemotes(json); return Task.CompletedTask;
            default: return Task.CompletedTask;
        }
    }
}
