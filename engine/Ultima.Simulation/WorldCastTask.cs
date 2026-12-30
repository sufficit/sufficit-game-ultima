using System.Text.Json;

namespace Ultima.Terrain;

/// <summary>
/// What a scene character is doing: its state, the title of its task and when that task started. It uses no renderer type.
/// </summary>
internal readonly record struct WorldCastTask(string State, string Title, DateTimeOffset? Since)
{
    private const int MaxState = 16, MaxTitle = 40;

    /// <summary>The state and the title in one text, which changes when the label must be drawn again.</summary>
    internal string Caption => State + "|" + Title;

    /// <summary>Reads a character's entry; without a state it is idle, and without a task the title is empty.</summary>
    internal static WorldCastTask Read(JsonElement entry)
    {
        var state = WorldCastRoster.Line(entry, "state", MaxState);
        if (state.Length == 0) state = "idle";
        return entry.TryGetProperty("task", out var task) && task.ValueKind == JsonValueKind.Object
            ? new(state, WorldCastRoster.Line(task, "title", MaxTitle), WorldCastAge.Since(task))
            : new(state, "", null);
    }

    /// <summary>The colour (0xRRGGBB) that marks a state in every view; a state without its own colour looks idle.</summary>
    internal static uint Tone(string state) => state switch
    {
        "working" => 0x3fb37f, "waiting" => 0xe0a73a, "queued" => 0x6f9fd8, "failed" => 0xe0605a,
        "paused" or "away" => 0x6b7580, _ => 0x9aa5b1,
    };

    /// <summary>The line over the desk: the title, the age of the task (WorldCastAge.Shown), or both.</summary>
    internal static string Line(string title, int age)
    {
        var text = WorldCastAge.Text(age);
        return text.Length == 0 ? title : title.Length == 0 ? text : title + " - " + text;
    }
}
