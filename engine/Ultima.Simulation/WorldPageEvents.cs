using System.Text;
using System.Text.Encodings.Web;

namespace Ultima.Terrain;

/// <summary>
/// What the world tells the page, kept in order until the page asks: notices, action markers, the camera view, the
/// gamepad buttons and the objects a player moved. It uses no renderer type.
/// </summary>
internal sealed class WorldPageEvents
{
    private readonly Queue<string> _waiting = new();

    /// <summary>Action markers told since the start.</summary>
    internal int Markers { get; private set; }

    /// <summary>A text the player reads.</summary>
    internal void Notice(string text) => Add($"{{\"status\":\"{JavaScriptEncoder.Default.Encode(text)}\"}}");

    /// <summary>The gamepad is the device in use.</summary>
    internal void Gamepad() => Add("{\"inputMode\":\"gamepad\"}");

    /// <summary>The player asked to interact.</summary>
    internal void Interact() => Add("{\"interact\":true}");

    /// <summary>The player asked to close what is open.</summary>
    internal void Close() => Add("{\"close\":true}");

    /// <summary>The camera changed view; <paramref name="capture"/> asks the page to capture the pointer when the view needs it.</summary>
    internal void CameraView(int view, bool capture) =>
        Add($"{{\"cameraView\":{{\"view\":{view},\"capture\":{(capture ? "true" : "false")}}}}}");

    /// <summary>A marker the action crossed; <paramref name="target"/> is JSON written by WorldCollectTarget.</summary>
    internal void Marker(string name, string payload, string target)
    {
        Add(WorldCollectTarget.Marker(name, payload, target));
        Markers++;
    }

    /// <summary>An event already written as JSON by the engine.</summary>
    internal void Add(string json) => _waiting.Enqueue(json);

    /// <summary>The events since the last call as a JSON array, or "".</summary>
    internal string Drain()
    {
        if (_waiting.Count == 0) return "";
        var json = new StringBuilder("[").AppendJoin(',', _waiting).Append(']').ToString();
        _waiting.Clear();
        return json;
    }
}
