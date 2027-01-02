namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    /// <summary>
    /// One entry point for the live world (GraphicsWorldView): "edits" (surface edit list), "placements" (placement list), "op" (one world op)
    /// or "remotes" (remote player updates), each as server JSON, "models" (one C# model descriptor) "weather" (an engine weather id), "dust" (the step dust settings) and the game page's calls: "frozen" ([frozen, speaker]), "speech" ([speaker, length]), "reset", "spawn" ({x, z, ry}), "view" (next camera view), "profile" (the player's body profile), "collected" (resources already given), "build" ({mode, asset, r, dh, mat}) and "time" (Unix ms).
    /// </summary>
    internal Task ApplyWorldAsync(string kind, string json)
    {
        switch (kind)
        {
            case "edits": ApplyEdits(json); return Task.CompletedTask;
            case "placements": return SetPlacementsAsync(json);
            case "tiles": MapMarks.SyncTiles(json); return Task.CompletedTask;
            case "jobs": MapMarks.SyncJobs(json); return Task.CompletedTask;
            case "remotes": ApplyRemotes(json); return Task.CompletedTask;
            case "op": return ApplyOpAsync(json);
            case "models": AddModel(json); return Task.CompletedTask;
            case "weather": SetWeather(json); return Task.CompletedTask;
            case "dust": SetDust(json); return Task.CompletedTask;
            case "crowd": SetCrowd(json); return Task.CompletedTask;
            case "debugView": ShowDebugView(json); return Task.CompletedTask;
            case "frozen": SetFrozen(json); return Task.CompletedTask;
            case "speech": Speak(json); return Task.CompletedTask;
            case "reset": ResetPlayer(); return Task.CompletedTask;
            case "spawn": Spawn(json); return Task.CompletedTask;
            case "cast": SetCast(json); return Task.CompletedTask;
            case "station": SelectInteriorStation(json); return Task.CompletedTask;
            case "view": CycleView(); return Task.CompletedTask;
            case "profile": SetProfile(json); return Task.CompletedTask;
            case "identity": SetIdentity(json); return Task.CompletedTask;
            case "outfit": SetOutfit(json); return Task.CompletedTask;
            case "collected": SetCollected(json); return Task.CompletedTask;
            case "build": SetBuildMode(json); return Task.CompletedTask;
            case "time": SyncWorldTime(json); return Task.CompletedTask;
            default: return Task.CompletedTask;
        }
    }
}
