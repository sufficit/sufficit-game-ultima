namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    /// <summary>
    /// One entry point for the live world (GraphicsWorldView): "edits" (surface edit list), "placements" (placement list)
    /// or "remotes" (remote player updates), each as server JSON, "models" (one C# model descriptor) "weather" (an engine weather id) and "frozen" (true or false).
    /// </summary>
    internal Task ApplyWorldAsync(string kind, string json)
    {
        switch (kind)
        {
            case "edits": ApplyEdits(json); return Task.CompletedTask;
            case "placements": return SetPlacementsAsync(json);
            case "remotes": ApplyRemotes(json); return Task.CompletedTask;
            case "models": AddModel(json); return Task.CompletedTask;
            case "weather": SetWeather(json); return Task.CompletedTask;
            case "frozen": SetFrozen(json); return Task.CompletedTask;
            default: return Task.CompletedTask;
        }
    }
}
