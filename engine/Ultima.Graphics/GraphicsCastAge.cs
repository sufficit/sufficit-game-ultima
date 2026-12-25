using System.Globalization;
using System.Text.Json;

namespace Ultima.Terrain.Graphics;

/// <summary>How long a scene character has been on its task, in the largest unit that still tells something.</summary>
internal static class GraphicsCastAge
{
    /// <summary>When the task started, from an ISO 8601 text or Unix milliseconds; null when absent or not a time.</summary>
    internal static DateTimeOffset? Since(JsonElement task)
    {
        if (task.ValueKind != JsonValueKind.Object || !task.TryGetProperty("since", out var value)) return null;
        if (value.ValueKind == JsonValueKind.Number)
            return value.TryGetInt64(out var ms) && ms is > 0 and < 253_402_300_800_000 ? DateTimeOffset.FromUnixTimeMilliseconds(ms) : null;
        return value.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(value.GetString(), CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal, out var time) ? time : null;
    }

    /// <summary>Whole minutes since the start; a start slightly ahead of this clock counts as now, and none is -1.</summary>
    internal static int Minutes(DateTimeOffset? since, DateTimeOffset now) =>
        since is { } start ? (int)Math.Clamp((now - start).TotalMinutes, 0, int.MaxValue) : -1;

    /// <summary>The minutes as the label shows them, rounded down to the shown unit, so it is redrawn only when it changes.</summary>
    internal static int Shown(int minutes) => minutes < 60 ? minutes : minutes < 2880 ? minutes / 60 * 60 : minutes / 1440 * 1440;

    internal static string Text(int shown) => shown < 0 ? "" : shown < 60 ? $"{shown} min" : shown < 2880 ? $"{shown / 60} h" : $"{shown / 1440} d";
}
