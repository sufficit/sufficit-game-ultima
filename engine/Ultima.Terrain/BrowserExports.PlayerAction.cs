using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    /// <summary>
    /// Starts a player action and returns its clip as JSON ({ duration, bend, reach, markers }),
    /// or an empty string for an unknown action. <paramref name="modelClip"/> is the villager
    /// model's clip as JSON, or empty. The dressed avatar also selects its authored pose.
    /// </summary>
    [JSExport]
    internal static string BeginPlayerAction(string name, string modelClip, bool dressed)
    {
        var model = string.IsNullOrEmpty(modelClip) ? null
            : JsonSerializer.Deserialize(modelClip, PlayerActionJson.Default.ActionClip);
        var authored = dressed ? _player.AuthoredLayers.BeginAction(name, _player.Movement.NaturalGait) : 0;
        return PlayerActions.Resolve(name, model, authored) is { } clip
            ? JsonSerializer.Serialize(clip, PlayerActionJson.Default.ActionClip) : "";
    }
}
